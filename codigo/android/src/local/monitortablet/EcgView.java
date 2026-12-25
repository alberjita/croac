package local.monitortablet;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.os.SystemClock;
import android.view.View;

/**
 * Electrocardiograma de la conexion a internet. El pulso se acelera cuando sube el ping y la linea queda
 * plana sin internet. Es una vista aparte para que animarla no obligue a redibujar todo el panel.
 */
class EcgView extends View {
    static class Look {
        int l, t, r, b, color = 0xFFB9F27C, alert = 0xFFFF7A5C, grid;
        float stroke = 2.5f, step;   // step > 0: trazo escalonado, para los estilos de pixeles
        boolean same(Look o) { return o != null && l == o.l && t == o.t && r == o.r && b == o.b && color == o.color && grid == o.grid && stroke == o.stroke && step == o.step; }
    }

    private static final float SPEED = 78;   // pixeles por segundo
    private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path path = new Path();
    private Look look = new Look();
    private float[] ys = new float[0];
    private float head, phase;
    private long last;
    private volatile int ping = -1;

    EcgView(Context c) { super(c); p.setStyle(Paint.Style.STROKE); p.setStrokeJoin(Paint.Join.ROUND); }

    private boolean moving = true;
    void setPing(int v) { boolean flip = (v < 0) != (ping < 0); ping = v; if (!moving && flip) postInvalidate(); }
    /** Quieto: dibuja un trazo completo y no vuelve a animarse. */
    void setMoving(boolean v) { moving = v; invalidate(); }
    void setLook(Look k) { look = k; ys = new float[Math.max(1, k.r - k.l)]; head = 0; invalidate(); }

    private static float bump(float x, float at, float width) { float d = (x - at) / width; return (float) Math.exp(-d * d / 2); }
    private static float wave(float x) {
        return 0.13f * bump(x, 0.16f, 0.028f) - 0.16f * bump(x, 0.265f, 0.010f) + bump(x, 0.30f, 0.014f)
                - 0.32f * bump(x, 0.335f, 0.012f) + 0.24f * bump(x, 0.54f, 0.045f);
    }

    @Override protected void onDraw(Canvas c) {
        int w = ys.length, h = getHeight();
        long now = SystemClock.uptimeMillis();
        float dt = Math.min(0.1f, (now - last) / 1000f);
        last = now;
        int ms = ping;
        float beats = ms < 0 ? 0 : Math.min(170, 58 + ms * 0.7f) / 60;
        float run = moving ? SPEED * dt : w;
        if (!moving) { phase = 0; head = 0; if (ms >= 0) beats = 1.1f; }
        for (float done = 0; done < run; done++) {
            phase = (phase + beats / SPEED) % 1;
            head = (head + 1) % w;
            ys[(int) head] = ms < 0 ? 0 : wave(phase);
        }
        if (look.grid != 0) {
            p.setColor(look.grid); p.setStrokeWidth(1);
            for (int x = 0; x <= w; x += 14) c.drawLine(x, 0, x, h, p);
            for (int y = 0; y <= h; y += 14) c.drawLine(0, y, w, y, p);
        }
        int color = ms < 0 ? look.alert : look.color, bands = 5;
        float base = h * 0.70f, amp = h * 0.64f;
        p.setStrokeWidth(look.stroke);
        // Del trazo reciente al antiguo, cada vez mas tenue; delante del punto queda un hueco, como en un monitor.
        for (int k = 0; k < bands; k++) {
            int from = k * (w - 16) / bands, to = (k + 1) * (w - 16) / bands, inc = look.step > 0 ? (int) look.step : 1;
            path.rewind();
            boolean pen = false; float px = 0;
            for (int age = from; age <= to; age += inc) {
                float x = ((int) head - age + w) % w, y = base - amp * peak((int) x, inc);
                if (look.step > 0) { y = Math.round(y / look.step) * look.step; x = (float) Math.floor(x / look.step) * look.step; }
                if (!pen || x > px) path.moveTo(x, y);
                else { if (look.step > 0) path.lineTo(px, y); path.lineTo(x, y); }
                pen = true; px = x;
            }
            p.setColor(color & 0xFFFFFF | (255 - k * 48) << 24);
            c.drawPath(path, p);
        }
        p.setStyle(Paint.Style.FILL); p.setColor(color);
        float hx = head, hy = base - amp * ys[(int) head];
        if (look.step > 0) c.drawRect(hx - look.step, hy - look.step, hx + look.step, hy + look.step, p);
        else c.drawCircle(hx, hy, look.stroke * 1.5f, p);
        p.setStyle(Paint.Style.STROKE);
        if (moving) postInvalidateDelayed(50)     /* 20 por segundo: a este tamano no se nota, y cada redibujo despierta la pantalla entera */;
    }

    /** En trazo escalonado, el valor mas extremo del tramo, para no saltarse el pico. */
    private float peak(int x, int n) {
        float v = ys[x];
        for (int i = 1; i < n; i++) { float o = ys[(x + i) % ys.length]; if (Math.abs(o) > Math.abs(v)) v = o; }
        return v;
    }
}
