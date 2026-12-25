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
    private int left, top;
    android.view.View fallback(android.content.Context c) { view = new android.widget.ImageView(c); view.setLayoutParams(new android.widget.FrameLayout.LayoutParams(-2, -2)); view.setVisibility(android.view.View.GONE); return view; }
    void origin(Rect windows) { left = windows.left; top = windows.top; }
    private static final int SIZE = 128;
    private final Rect src = new Rect(0, 0, SIZE, SIZE), dst = new Rect();
    private SurfaceControl layer;
    private Surface surface;
    private Bitmap shape;
    private int hx, hy, x, y;
    private boolean shown;

    /** Se llama cuando el video tiene superficie nueva (al abrir y al girar). */
    synchronized void attach(SurfaceView video) {
        detach();
        if (OLD) return;
        layer = new SurfaceControl.Builder().setParent(video.getSurfaceControl()).setName("cursor")
                .setBufferSize(SIZE, SIZE).setFormat(PixelFormat.TRANSLUCENT).build();
        surface = new Surface(layer);
        draw();
        place();
    }

    synchronized void detach() {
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

    private void place() {
        if (OLD) {
            final int px = left + x - hx, py = top + y - hy; final boolean on = shown && shape != null;
            view.post(new Runnable() { public void run() { view.setTranslationX(px); view.setTranslationY(py); view.setVisibility(on ? android.view.View.VISIBLE : android.view.View.GONE); } });
            return;
        }
        if (layer == null) return;
        dst.set(x - hx, y - hy, x - hx + SIZE, y - hy + SIZE);
        SurfaceControl.Transaction t = new SurfaceControl.Transaction();
        t.setLayer(layer, 10).setVisibility(layer, shown && shape != null);
        t.setGeometry(layer, src, dst, Surface.ROTATION_0).apply();
        t.close();
    }
}
