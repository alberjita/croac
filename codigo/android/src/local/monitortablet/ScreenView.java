package local.monitortablet;

import android.content.Context;
import android.media.MediaCodec;
import android.media.MediaFormat;
import android.view.MotionEvent;
import android.view.Surface;
import android.view.SurfaceHolder;
import android.view.SurfaceView;
import java.io.BufferedInputStream;
import java.io.DataInputStream;
import java.net.Socket;
import java.nio.ByteBuffer;

/** Monitor de Windows: decodifica el video H.264 de la PC con el chip y envia los toques. */
class ScreenView extends SurfaceView implements SurfaceHolder.Callback2 {
    private final Link link;
    private final CursorLayer cursor;
    private Worker worker;
    private Position position;

    ScreenView(Context c, Link l, CursorLayer k) { super(c); link = l; cursor = k; getHolder().addCallback(this); }

    void setPosition(Position p) {
        stopWorker();
        position = p;
        getHolder().setFixedSize(p.windows.width(), p.windows.height());
        startWorker();
    }

    public void surfaceCreated(SurfaceHolder h) { startWorker(); }
    public void surfaceChanged(SurfaceHolder h, int f, int w, int hh) {
        if (worker == null) startWorker();
        else cursor.attach(this);   // al girar, Android puede sustituir la superficie del video
    }
    public void surfaceRedrawNeeded(SurfaceHolder h) { if (worker != null) cursor.attach(this); }
    public void surfaceDestroyed(SurfaceHolder h) { stopWorker(); cursor.detach(); }

    /** Solo arranca cuando la superficie ya tiene el tamano de la posicion actual. */
    private void startWorker() {
        android.graphics.Rect s = getHolder().getSurfaceFrame();
        if (worker != null || position == null || !getHolder().getSurface().isValid()
                || s.width() != position.windows.width() || s.height() != position.windows.height()) return;
        cursor.attach(this);
        worker = new Worker(getHolder().getSurface(), position);
        worker.start();
    }

    private void stopWorker() {
        Worker w = worker; worker = null;
        if (w != null) { w.end(); try { w.join(1500); } catch (InterruptedException e) { } }
    }

    @Override public boolean onTouchEvent(MotionEvent e) {
        int i = e.getActionIndex();
        switch (e.getActionMasked()) {
            case MotionEvent.ACTION_DOWN:
                requestUnbufferedDispatch(e);   // sin esto Android agrupa los movimientos por cuadro
            case MotionEvent.ACTION_POINTER_DOWN: send(0, e, i); break;
            case MotionEvent.ACTION_MOVE:
                for (int k = 0; k < e.getPointerCount(); k++) send(1, e, k);
                break;
            case MotionEvent.ACTION_UP:
            case MotionEvent.ACTION_POINTER_UP: send(2, e, i); break;
            case MotionEvent.ACTION_CANCEL: link.touch(3, 0, 0, 0); break;
        }
        return true;
    }

    private void send(int a, MotionEvent e, int i) {
        link.touch(a, e.getPointerId(i), e.getX(i) / getWidth(), e.getY(i) / getHeight());
    }

    private class Worker extends Thread {
        private final Surface surface;
        private final Position pos;
        private volatile boolean run = true;
        private volatile Socket sock;

        Worker(Surface s, Position p) { super("video"); surface = s; pos = p; }
        void end() { run = false; Link.close(sock); interrupt(); }

        @Override public void run() {
            android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_URGENT_DISPLAY);
            int wait = 1000;
            while (run) {
                long began = System.currentTimeMillis();
                try { session(); } catch (Exception e) { android.util.Log.i("MonitorTablet", "video: " + e); }
                Link.close(sock);
                if (run) wait = Link.pause(wait, began);
            }
        }

        private void session() throws Exception {
            sock = Link.connect(Link.VIDEO);
            int zw = pos.windows.width(), zh = pos.windows.height();      // la PC ajusta el monitor a esta posicion y a este tamano
            sock.getOutputStream().write(new byte[] {(byte) pos.index, (byte) (zw >> 8), (byte) zw, (byte) (zh >> 8), (byte) zh});
            DataInputStream in = new DataInputStream(new BufferedInputStream(sock.getInputStream(), 1 << 17));
            int size = in.readInt(), n = in.readInt();   // tamano de la imagen; despues espera al primer cuadro antes de abrir el decodificador
            MediaFormat f = MediaFormat.createVideoFormat("video/avc", size >>> 16, size & 0xffff);
            f.setInteger("vdec-lowlatency", 1);   // clave de MediaTek; otros la ignoran
            f.setInteger(MediaFormat.KEY_PRIORITY, 0);
            f.setInteger(MediaFormat.KEY_MAX_INPUT_SIZE, 1 << 20);
            final java.io.OutputStream acks = sock.getOutputStream();
            final MediaCodec c = MediaCodec.createDecoderByType("video/avc");
            final boolean[] live = {true};
            Thread out = null;
            try {
                c.configure(f, surface, null, 0);
                c.start();
                out = new Thread("salida") {
                    long sum, max; int n;
                    public void run() {
                        android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_URGENT_DISPLAY);
                        MediaCodec.BufferInfo b = new MediaCodec.BufferInfo();
                        try {
                            while (live[0]) {
                                int i = c.dequeueOutputBuffer(b, 50000);
                                if (i < 0) continue;
                                // Si hay varios listos, solo interesa el mas reciente.
                                for (int j; ; i = j) {
                                    long ms10 = (System.nanoTime() / 1000 - b.presentationTimeUs) / 100;
                                    sum += ms10; max = Math.max(max, ms10); n++;
                                    acks.write(1);   // la PC manda el siguiente
                                    j = c.dequeueOutputBuffer(b, 0);
                                    if (j < 0) break;
                                    c.releaseOutputBuffer(i, false);
                                }
                                c.releaseOutputBuffer(i, System.nanoTime());
                                if (n >= 200) { link.number(20, (int) (sum / n) << 16 | (int) (max / 10) & 0xffff); sum = max = 0; n = 0; }
                            }
                        } catch (IllegalStateException e) { live[0] = false; }
                        catch (java.io.IOException e) { live[0] = false; }
                    }
                };
                out.start();
                byte[] buf = new byte[1 << 18];
                while (run && live[0]) {
                    if (n <= 0 || n > (1 << 20)) throw new java.io.IOException("tamano " + n);
                    if (n > buf.length) buf = new byte[n];
                    in.readFully(buf, 0, n);
                    int i = -1;
                    while (run && live[0] && (i = c.dequeueInputBuffer(20000)) < 0) { }
                    if (i < 0) break;
                    ByteBuffer bb = c.getInputBuffer(i);
                    bb.clear();
                    bb.put(buf, 0, n);
                    c.queueInputBuffer(i, 0, n, System.nanoTime() / 1000, 0);
                    n = in.readInt();
                }
            } finally {
                live[0] = false;
                // Al girar llega una interrupcion: hay que soltar el decodificador igualmente.
                Thread.interrupted();
                if (out != null) try { out.join(500); } catch (InterruptedException e) { }
                try { c.stop(); } catch (IllegalStateException e) { }
                c.release();
            }
        }
    }
}
