package local.monitortablet;

import android.os.ParcelFileDescriptor;
import android.system.ErrnoException;
import android.system.Os;
import android.system.OsConstants;
import java.io.BufferedReader;
import java.io.DataOutputStream;
import java.io.FileDescriptor;
import java.io.IOException;
import java.io.InputStreamReader;
import java.net.InetSocketAddress;
import java.net.Socket;
import java.util.concurrent.ArrayBlockingQueue;
import org.json.JSONObject;

/** Canal de control por USB: recibe los datos de la PC y envia los toques. */
class Link {
    static final int VIDEO = 27510, CONTROL = 27511;
    private final Dashboard dash;
    private final CursorLayer cursor;
    private final ArrayBlockingQueue<byte[]> out = new ArrayBlockingQueue<byte[]>(256);
    private volatile boolean run;
    private volatile Socket sock;
    interface Orders { void order(String name, int value); void connected(); void lost(); void pulse(); void zones(String s); }
    private final Orders orders;

    Link(Dashboard d, CursorLayer c, Orders o) { dash = d; cursor = c; orders = o; }

    static Socket connect(int port) throws IOException {
        Socket s = new Socket();
        s.setTcpNoDelay(true);
        s.connect(new InetSocketAddress("127.0.0.1", port), 2000);
        return s;
    }

    /**
     * Confirma lo recibido al instante. Linux espera hasta 40 ms por si puede agrupar confirmaciones, y mientras tanto adb retiene
     * los paquetes pequenos (sonido, cursor). La opcion se apaga sola: hay que repetirla antes de cada lectura.
     */
    static void quick(FileDescriptor f) {
        try { if (f != null) Os.setsockoptInt(f, OsConstants.IPPROTO_TCP, 12 /* TCP_QUICKACK */, 1); } catch (ErrnoException e) { }
    }

    /** accion: 0 abajo, 1 mover, 2 arriba, 3 cancelar todo. Posicion de 0 a 65535. */
    void touch(int action, int id, float x, float y) {
        int px = clamp(x), py = clamp(y);
        byte[] m = {(byte) action, (byte) id, (byte) (px >> 8), (byte) px, (byte) (py >> 8), (byte) py};
        if (action == 1) out.offer(m);              // un movimiento perdido no importa
        else while (!out.offer(m)) out.poll();      // un inicio o fin, si
    }

    private int count;
    void number(int type, int v) { out.offer(new byte[] {(byte) type, 0, (byte) (v >> 24), (byte) (v >> 16), (byte) (v >> 8), (byte) v}); }

    /** Texto para la PC, con su largo y despues los bytes. 30: audifonos en uso. 31: estado del Bluetooth. */
    void text(int type, String s) {
        byte[] t = s.getBytes(java.nio.charset.StandardCharsets.UTF_8), m = new byte[6 + t.length];
        m[0] = (byte) type; m[2] = (byte) (t.length >> 8); m[3] = (byte) t.length; System.arraycopy(t, 0, m, 6, t.length);
        out.offer(m);
    }

    /** Pausa o reanuda la musica de la PC. */
    void playPause() { out.offer(new byte[] {10, 0, 0, 0, 0, 0}); }

    private static int clamp(float v) { return Math.max(0, Math.min(65535, Math.round(v * 65535))); }

    void start() {
        run = true;
        new Thread("control") { public void run() { loop(); } }.start();
    }

    void stop() { run = false; close(sock); }

    static void close(Socket s) { if (s != null) try { s.close(); } catch (IOException e) { } }

    private void loop() {
        int wait = 1000;
        long alive = System.currentTimeMillis();
        while (run) {
            Socket s = null;
            long began = System.currentTimeMillis();
            Thread writer = null; ParcelFileDescriptor pfd = null;
            try {
                s = sock = connect(CONTROL);
                s.setSoTimeout(6000);
                out.clear();
                final DataOutputStream o = new DataOutputStream(s.getOutputStream());
                writer = new Thread("toques") {
                    public void run() {
                        try { while (!isInterrupted()) { o.write(out.take()); o.flush(); } }
                        catch (InterruptedException e) { } catch (IOException e) { }
                    }
                };
                writer.start();
                orders.connected();
                pfd = ParcelFileDescriptor.fromSocket(s); FileDescriptor fd = pfd.getFileDescriptor();
                BufferedReader r = new BufferedReader(new InputStreamReader(s.getInputStream(), "UTF-8"));
                String line; quick(fd);
                while (run && (line = r.readLine()) != null) {
                    alive = System.currentTimeMillis(); quick(fd);
                    char k = line.isEmpty() ? ' ' : line.charAt(0);
                    if (k == 'C' || k == 'S') cursor.command(line);
                    else if (k == 'Z') orders.zones(line.substring(1).trim());    // reparto de la pantalla
                    else if (k == 'K') {                    // "K nombre valor": ajuste cambiado desde la PC
                        String[] q = line.split(" ");
                        orders.order(q[1], Integer.parseInt(q[2]));
                    } else if (k == 'E') {
                        int dt = (int) (System.nanoTime() / 100000) - Integer.parseInt(line.substring(1));
                        number(22, Math.max(0, dt) << 16);
                    } else if (k == ' ') {                  // senal de vida, cada 2 s
                        if (count % 2 == 0) orders.pulse();
                        if (count++ % 5 == 0) number(21, (int) (System.nanoTime() / 100000));   // mide el cable
                    } else if (k == '{') {
                        dash.update(new JSONObject(line));
                    }
                }
            } catch (Exception e) { /* PC apagada o cable suelto: se reintenta */ }
            if (writer != null) writer.interrupt();
            if (pfd != null) try { pfd.close(); } catch (IOException e) { }
            close(s);
            dash.offline();
            cursor.hide();
            if (run && System.currentTimeMillis() - alive > 120000) { orders.lost(); return; }   // la PC se apago sin avisar
            wait = pause(wait, began);
        }
    }

    /** Espera antes de reintentar. Crece hasta 8 s: reintentar sin pausa bloquea adb cuando la PC no escucha. */
    static int pause(int wait, long began) {
        if (System.currentTimeMillis() - began > 5000) wait = 1000;
        try { Thread.sleep(wait); } catch (InterruptedException e) { }
        return Math.min(8000, wait * 2);
    }
}
