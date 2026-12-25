package local.monitortablet;

import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.RectF;
import android.os.BatteryManager;
import android.os.SystemClock;
import android.view.MotionEvent;
import android.widget.FrameLayout;
import org.json.JSONObject;

/** Panel de datos: 400x640 en vertical, 640x400 acostada. El dibujo lo hace el estilo elegido. */
class Dashboard extends FrameLayout {
    interface Actions { void rotate(); void playPause(); void styleChanged(int i); void headphones(boolean list); void letterLimit(int percent); }
    /** Bluetooth: 0 apagado, 1 encendido, 2 con audifonos. */
    private volatile int blue;
    void setBlue(int v) { if (v != blue) { blue = v; postInvalidate(); } }
    Style look() { return styles[style]; }

    private final RectF rotateHit = new RectF(), styleHit = new RectF(), blueHit = new RectF();
    final RectF musicHit = new RectF();
    private final Actions actions;
    private final Data d = new Data();
    private final Style[] styles = Styles.all();
    private final EcgView ecg;
    private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
    private EcgView.Look placed, wanted;
    private int style;
    private long named;

    Dashboard(Context c, Actions a, int first) {
        super(c);
        actions = a;
        style = Math.max(0, Math.min(styles.length - 1, first));
        setWillNotDraw(false);
        ecg = new EcgView(c);
        ecg.setVisibility(INVISIBLE);
        addView(ecg, new LayoutParams(1, 1));
    }

    private boolean demo;
    /** Datos inventados y fijos, para hacer capturas sin mostrar nada del usuario. */
    void demo(String s) {
        demo = false;
        try { if (!s.isEmpty()) { update(new JSONObject(s)); synchronized (this) { d.sample(); } demo = true; } } catch (org.json.JSONException e) { }
        postInvalidate();
    }
    void update(JSONObject o) { if (demo) return; synchronized (this) { d.read(o); } ecg.setPing(d.ping); postInvalidate(); }
    void offline() { synchronized (this) { d.on = false; } postInvalidate(); }

    private boolean held;
    private final Runnable hold = new Runnable() { public void run() { held = true; actions.headphones(true); } };

    @Override public boolean onTouchEvent(MotionEvent e) {
        if (e.getActionMasked() == MotionEvent.ACTION_DOWN) {
            held = false;
            if (blueHit.contains(e.getX(), e.getY())) postDelayed(hold, 600);     // mantener el de Bluetooth: siempre la lista
        } else if (e.getActionMasked() == MotionEvent.ACTION_CANCEL) removeCallbacks(hold);
        if (e.getActionMasked() == MotionEvent.ACTION_UP) {
            float x = e.getX(), y = e.getY();
            removeCallbacks(hold);
            if (held) held = false;                         // ya abrio la lista
            else if (rotateHit.contains(x, y)) actions.rotate();
            else if (blueHit.contains(x, y)) actions.headphones(false);
            else if (styleHit.contains(x, y)) {
                style = (style + 1) % styles.length;
                named = SystemClock.uptimeMillis();
                actions.styleChanged(style);
                invalidate();
                postInvalidateDelayed(1700);
            } else if (musicHit.contains(x, y)) actions.playPause();
        }
        return true;
    }

    int style() { return style; }
    // Tamano de la letra: el que se pide, en porcentaje, y el mayor que cabe en cada estilo (en vertical y acostada).
    private int letter = 100, told;
    private final int[][] limits = new int[styles.length][2];
    void setLetter(int v) { letter = v; invalidate(); }
    int letterLimit() { return told; }
    private int limit(int i, boolean wide) {
        int k = wide ? 1 : 0;
        if (limits[i][k] == 0) { String[] why = {""}; styles[i].ui = this; limits[i][k] = styles[i].limit(wide ? 640 : 400, wide ? 400 : 640, wide, why); android.util.Log.i("MonitorTablet", "letra " + styles[i].name + (wide ? " acostada " : " vertical ") + limits[i][k] + " %: " + why[0]); }
        return limits[i][k];
    }
    /** Pruebas: mide todos los estilos y lo deja en el registro. Con carpeta, guarda ademas dibujos al 100 % y al maximo. */
    void measure(java.io.File dir) {
        for (int i = 0; i < styles.length; i++) for (int k = 0; k < 2; k++) {
            limits[i][k] = 0; int top = limit(i, k == 1); if (dir == null) continue;
            Style s = styles[i]; float z = s.z; EcgView.Look saved = wanted;
            for (int v : new int[] {100, top}) for (int n = 0; n < Data.CASES; n++) {
                android.graphics.Bitmap b = android.graphics.Bitmap.createBitmap(k == 1 ? 640 : 400, k == 1 ? 400 : 640, android.graphics.Bitmap.Config.ARGB_8888); Canvas c = new Canvas(b); c.drawColor(0xFF000000);
                s.z = v / 100f; wanted = null; s.draw(c, Data.widest(n), b.getWidth(), b.getHeight(), k == 1); buttons(c, b.getWidth(), k == 1, s);
                if (wanted != null) { p.setStyle(Paint.Style.STROKE); p.setColor(0xFF808080); p.setStrokeWidth(1); c.drawRect(wanted.l, wanted.t, wanted.r, wanted.b, p); }
                try (java.io.FileOutputStream o = new java.io.FileOutputStream(new java.io.File(dir, (i + 1) + (k == 1 ? "a" : "v") + n + (v == top ? "max" : "100") + ".png"))) { b.compress(android.graphics.Bitmap.CompressFormat.PNG, 100, o); } catch (java.io.IOException e) { android.util.Log.i("MonitorTablet", "" + e); }
            }
            s.z = z; wanted = saved;
        }
        invalidate();
    }
    void setStyle(int i) {
        i = Math.max(0, Math.min(styles.length - 1, i));
        if (i == style) return;
        style = i; actions.styleChanged(i); invalidate();
    }
    void setPulse(boolean v) { ecg.setMoving(v); }

    /** Los estilos lo llaman al dibujar para decir donde va el electrocardiograma. */
    void ecg(EcgView.Look k) { wanted = k; }

    @Override protected synchronized void onDraw(Canvas c) {
        c.drawColor(0xFF000000);
        int w = getWidth(), h = getHeight();
        Style s = styles[style];
        s.ui = this;
        final int top = limit(style, w > h);
        s.z = Math.min(letter, top) / 100f;
        if (top != told) { told = top; post(new Runnable() { public void run() { actions.letterLimit(top); } }); }
        musicHit.setEmpty();
        wanted = null;
        Intent i = getContext().registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED));
        if (i != null) {
            d.battery = i.getIntExtra(BatteryManager.EXTRA_LEVEL, 0);
            d.charging = i.getIntExtra(BatteryManager.EXTRA_STATUS, 0) == BatteryManager.BATTERY_STATUS_CHARGING;
        }
        if (d.on) s.draw(c, d, w, h, w > h);
        else {
            s.text(c, "Sin conexi\u00f3n", 28, h / 2f, 34, s.ink, Style.LIGHT, Paint.Align.LEFT);
            float t = Math.min(19 * s.z, 19 * (w - 56) / s.width("Esperando a la PC por USB", 19, Style.REGULAR) * s.z);
            s.raw(c, "Esperando a la PC por USB", 28, h / 2f + 16 + 18 * s.z, t, s.dim, Style.REGULAR, Paint.Align.LEFT);
        }
        buttons(c, w, w > h, s);
        if (named != 0 && SystemClock.uptimeMillis() - named < 1600) {
            String t = (style + 1) + "/" + styles.length + "  " + s.name;
            p.setTextSize(19); p.setTypeface(Style.REGULAR); p.setStyle(Paint.Style.FILL);
            float tw = p.measureText(t);
            float e = w > h ? w - 12 : w - 68;      // en vertical, a la izquierda del boton de Bluetooth
            p.setColor(0xFFF4F4F2); c.drawRoundRect(e - tw - 28, 76, e, 110, 17, 17, p);
            p.setColor(0xFF101113); c.drawText(t, e - tw - 14, 100, p);
        }
        if (wanted == null ? placed != null : !wanted.same(placed)) { placed = wanted; post(new Runnable() { public void run() { place(); } }); }
    }

    private void place() {
        EcgView.Look k = placed;
        if (k == null) { ecg.setVisibility(INVISIBLE); return; }
        LayoutParams l = new LayoutParams(k.r - k.l, k.b - k.t);
        l.leftMargin = k.l; l.topMargin = k.t;
        ecg.setLayoutParams(l); ecg.setLook(k); ecg.setVisibility(VISIBLE);
    }

    /** Girar, cambiar de estilo y audifonos: en la esquina superior derecha. El de audifonos va en fila si hay ancho, y si no, debajo. */
    private void buttons(Canvas c, int w, boolean wide, Style s) {
        float x = w - 40, y = 40, q = w - 96;
        rotateHit.set(w - 68, 0, w, 74); styleHit.set(w - 130, 0, w - 68, 74);
        p.setColor(s.ink); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(2.5f); p.setStrokeCap(Paint.Cap.ROUND);
        c.drawArc(x - 14, y - 14, x + 14, y + 14, 0, 285, false, p);
        double end = Math.toRadians(285), dir = end + Math.PI / 2;
        float ex = x + 14 * (float) Math.cos(end), ey = y + 14 * (float) Math.sin(end);
        Path a = new Path();
        a.moveTo(ex + 11 * (float) Math.cos(dir), ey + 11 * (float) Math.sin(dir));
        a.lineTo(ex + 7 * (float) Math.cos(end), ey + 7 * (float) Math.sin(end));
        a.lineTo(ex - 7 * (float) Math.cos(end), ey - 7 * (float) Math.sin(end));
        a.close();
        p.setStyle(Paint.Style.FILL);
        c.drawPath(a, p);
        for (int k = 0; k < 4; k++) {
            float l = q - 13 + (k % 2) * 15, t = y - 13 + (k / 2) * 15;
            p.setStyle(k == 1 ? Paint.Style.FILL : Paint.Style.STROKE); p.setStrokeWidth(2.2f);
            c.drawRoundRect(l, t, l + 11, t + 11, 2.5f, 2.5f, p);
        }
        float bx = wide ? w - 152 : x, by = wide ? y : 94;
        blueHit.set(wide ? w - 190 : w - 74, wide ? 0 : 68, wide ? w - 130 : w, wide ? 74 : 128);
        int on = blue;
        if (on == 2) { p.setStyle(Paint.Style.FILL); p.setColor(s.accent); c.drawCircle(bx, by, 19, p); }
        p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(2.5f); p.setStrokeJoin(Paint.Join.ROUND); p.setStrokeCap(Paint.Cap.ROUND);
        p.setColor(on == 2 ? 0xFF101113 : on == 1 ? s.ink : s.dim);
        Path b = new Path();
        b.moveTo(bx - 7, by - 6.5f); b.lineTo(bx + 6.5f, by + 6.5f); b.lineTo(bx, by + 13); b.lineTo(bx, by - 13); b.lineTo(bx + 6.5f, by - 6.5f); b.lineTo(bx - 7, by + 6.5f);
        c.drawPath(b, p);
        p.setStrokeCap(Paint.Cap.BUTT); p.setStrokeJoin(Paint.Join.MITER);
    }
}
