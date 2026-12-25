package local.monitortablet;

import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.PixelFormat;
import android.graphics.PorterDuff;
import android.graphics.Rect;
import android.util.Base64;
import android.view.Surface;
import android.view.SurfaceControl;
import android.view.SurfaceView;

/**
 * Cursor de Windows como capa propia del compositor, encima del video. Moverlo no redibuja nada:
 * el cambio de posicion va directo a la siguiente composicion de la pantalla.
 */
class CursorLayer {
    /** Antes de Android 10 no hay capas propias: el cursor es una vista normal encima del video. */
    private static final boolean OLD = android.os.Build.VERSION.SDK_INT < 29;
    private android.widget.ImageView view;
    private int left, top, zoneW = 1, zoneH = 1;
    private volatile int videoW, videoH;
    /** Medida del monitor de Windows, para llevar el cursor a pixeles de la tablet. */
    void video(int w, int h) { videoW = w; videoH = h; place(); }
    android.view.View fallback(android.content.Context c) { view = new android.widget.ImageView(c); view.setLayoutParams(new android.widget.FrameLayout.LayoutParams(-2, -2)); view.setVisibility(android.view.View.GONE); return view; }
    synchronized void origin(Rect windows) { left = windows.left; top = windows.top; zoneW = windows.width(); zoneH = windows.height(); }
    private static final int SIZE = 128;
    private final Rect src = new Rect(0, 0, SIZE, SIZE), dst = new Rect();
    private SurfaceControl layer;
    private Surface surface;
    private Bitmap shape;
    private int hx, hy, x, y;
    private boolean shown;

    /**
     * Superficie transparente encima del video, solo para colgar de ella el cursor. No puede colgar del propio video:
     * Android escala las capas hijas segun el bufer del decodificador, que cada chip redondea a su manera, y el cursor se desviaba.
     */
    SurfaceView host(android.content.Context c) {
        final SurfaceView v = new SurfaceView(c);
        v.setZOrderMediaOverlay(true); v.getHolder().setFormat(PixelFormat.TRANSLUCENT);
        v.getHolder().addCallback(new android.view.SurfaceHolder.Callback2() {
            public void surfaceCreated(android.view.SurfaceHolder h) { attach(v); }
            public void surfaceChanged(android.view.SurfaceHolder h, int f, int w, int hh) { attach(v); }      // al girar puede ser otra
            public void surfaceRedrawNeeded(android.view.SurfaceHolder h) { attach(v); }
            public void surfaceDestroyed(android.view.SurfaceHolder h) { detach(); }
        });
        return v;
    }

    private synchronized void attach(SurfaceView video) {
        detach();
        if (OLD) return;
        layer = new SurfaceControl.Builder().setParent(video.getSurfaceControl()).setName("cursor")
                .setBufferSize(SIZE, SIZE).setFormat(PixelFormat.TRANSLUCENT).build();
        surface = new Surface(layer);
        draw();
        place();
    }

    private synchronized void detach() {
        if (layer == null) return;
        surface.release();
        new SurfaceControl.Transaction().reparent(layer, null).apply();
        layer.release();
        layer = null;
    }

    /** "C x y" posicion, "C-" fuera de este monitor, "S px py ancho alto datos" forma. */
    synchronized void command(String s) {
        if (s.charAt(0) == 'C') {
            shown = s.charAt(1) != '-';
            if (shown) { int k = s.indexOf(' '); x = Integer.parseInt(s.substring(1, k)); y = Integer.parseInt(s.substring(k + 1)); }
        } else {
            String[] p = s.substring(1).split(" ");
            int w = Integer.parseInt(p[2]), h = Integer.parseInt(p[3]);
            byte[] b = Base64.decode(p[4], Base64.DEFAULT);
            int[] c = new int[w * h];
            for (int i = 0, j = 0; i < c.length; i++, j += 4)
                c[i] = (b[j] & 255) << 24 | (b[j + 1] & 255) << 16 | (b[j + 2] & 255) << 8 | (b[j + 3] & 255);
            hx = Integer.parseInt(p[0]); hy = Integer.parseInt(p[1]);
            shape = Bitmap.createBitmap(c, w, h, Bitmap.Config.ARGB_8888);
            draw();
        }
        place();
    }

    synchronized void hide() { shown = false; place(); }

    private void draw() {
        if (OLD && shape != null) { final Bitmap b = shape; view.post(new Runnable() { public void run() { view.setImageBitmap(b); } }); }
        if (layer == null || shape == null) return;
        Canvas c = surface.lockCanvas(null);
        c.drawColor(0, PorterDuff.Mode.CLEAR);
        c.drawBitmap(shape, 0, 0, null);
        surface.unlockCanvasAndPost(c);
    }

    private synchronized void place() {
        final float kx = videoW > 0 ? zoneW / (float) videoW : 1, ky = videoH > 0 ? zoneH / (float) videoH : 1;
        if (OLD) {
            final float px = left + (x - hx) * kx, py = top + (y - hy) * ky; final boolean on = shown && shape != null;
            view.post(new Runnable() { public void run() { view.setPivotX(0); view.setPivotY(0); view.setScaleX(kx); view.setScaleY(ky); view.setTranslationX(px); view.setTranslationY(py); view.setVisibility(on ? android.view.View.VISIBLE : android.view.View.GONE); } });
            return;
        }
        if (layer == null) return;
        int l = Math.round((x - hx) * kx), t0 = Math.round((y - hy) * ky);
        dst.set(l, t0, l + Math.round(SIZE * kx), t0 + Math.round(SIZE * ky));
        SurfaceControl.Transaction t = new SurfaceControl.Transaction();
        t.setLayer(layer, 10).setVisibility(layer, shown && shape != null);
        t.setGeometry(layer, src, dst, Surface.ROTATION_0).apply();
        t.close();
    }
}
