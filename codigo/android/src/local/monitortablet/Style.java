package local.monitortablet;

import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.Typeface;
import android.text.TextPaint;
import android.text.TextUtils;
import java.util.Locale;

/** Base de los estilos del panel. La esquina superior derecha queda libre para los botones: 130x74 y, para el de audifonos, 60 mas a la izquierda (acostada) o 54 mas abajo (vertical). */
abstract class Style {
    static final Typeface THIN = Typeface.create("sans-serif-thin", 0), LIGHT = Typeface.create("sans-serif-light", 0),
            REGULAR = Typeface.create("sans-serif", 0), MEDIUM = Typeface.create("sans-serif-medium", 0),
            BLACK = Typeface.create("sans-serif-black", 0), COND = Typeface.create("sans-serif-condensed", 1), MONO = Typeface.MONOSPACE;
    static final Paint.Align L = Paint.Align.LEFT, C = Paint.Align.CENTER, R = Paint.Align.RIGHT;
    final TextPaint p = new TextPaint(Paint.ANTI_ALIAS_FLAG);
    final String name;
    int ink = 0xFFF4F4F2, dim = 0xFF8E9096, line = 0xFF26272B, accent = 0xFFB9F27C, alert = 0xFFFF7A5C;
    Dashboard ui;

    Style(String n) { name = n; }
    abstract void draw(Canvas c, Data d, int w, int h, boolean wide);

    float text(Canvas c, String s, float x, float y, float size, int color, Typeface t, Paint.Align a) {
        p.setShader(null); p.setStyle(Paint.Style.FILL); p.setTypeface(t); p.setTextSize(size); p.setColor(color); p.setTextAlign(a);
        c.drawText(s, x, y, p);
        return p.measureText(s);
    }
    float width(String s, float size, Typeface t) { p.setTypeface(t); p.setTextSize(size); return p.measureText(s); }
    String fit(String s, float w, float size, Typeface t) {
        p.setTypeface(t); p.setTextSize(size);
        return TextUtils.ellipsize(s, p, Math.max(20, w), TextUtils.TruncateAt.END).toString();
    }
    void rect(Canvas c, float l, float t, float r, float b, int color) { p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(color); c.drawRect(l, t, r, b, p); }
    void round(Canvas c, float l, float t, float r, float b, float k, int color) { p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(color); c.drawRoundRect(l, t, r, b, k, k, p); }
    void arc(Canvas c, float x, float y, float r, float from, float sweep, float stroke, int color, boolean soft) {
        p.setShader(null); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(stroke); p.setStrokeCap(soft ? Paint.Cap.ROUND : Paint.Cap.BUTT); p.setColor(color);
        c.drawArc(x - r, y - r, x + r, y + r, from, sweep, false, p); p.setStrokeCap(Paint.Cap.BUTT);
    }
    int hot(int v, int color) { return v >= 90 ? alert : color; }
    static String deg(int t) { return t < 1 ? "" : t + "\u00b0"; }
    static String gb(Data d) { return String.format(Locale.US, "%.1f GB", d.ramGb); }
    static String speed(double b) { return b >= 1048576 ? String.format(Locale.US, "%.1f MB/s", b / 1048576) : Math.round(b / 1024) + " KB/s"; }
    static String net(Data d) { return d.ping < 0 ? "Sin internet" : d.net; }
    static String ping(Data d) { return d.ping < 0 ? "" : d.ping + " ms"; }
    /** Musica si suena algo; si no, el programa que mas procesador usa. */
    static String extra(Data d) { return !d.song.isEmpty() ? (d.playing ? "\u25B6 " : "\u2759\u2759 ") + d.song + (d.artist.isEmpty() ? "" : " \u00b7 " + d.artist) : d.top.isEmpty() ? "" : d.top + "  " + d.topV + " %"; }

    void extra(Canvas c, Data d, float l, float r, float y, float size, int color, Typeface t) {
        text(c, fit(extra(d), r - l, size, t), l, y, size, color, t, L);
        if (!d.song.isEmpty()) ui.musicHit.set(l - 20, y - 36, r + 10, y + 20);
    }
    EcgView.Look ecg(float l, float t, float r, float b, int color, float stroke) {
        EcgView.Look k = new EcgView.Look();
        k.l = Math.round(l); k.t = Math.round(t); k.r = Math.round(r); k.b = Math.round(b); k.color = color; k.stroke = stroke; k.alert = alert;
        ui.ecg(k); return k;
    }
    /** Fila de internet: nombre, electrocardiograma y ping. */
    void netRow(Canvas c, Data d, float l, float r, float y, float size, Typeface t, int color) {
        float a = text(c, net(d), l, y, size, d.ping < 0 ? alert : ink, t, L), b = text(c, ping(d), r, y, size, dim, t, R);
        ecg(l + a + 12, y - 32, r - b - 12, y + 10, color, 2.2f);
    }
    void battery(Canvas c, Data d, float l, float y, float size, Typeface t, int color) {
        p.setShader(null); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(2); p.setColor(dim);
        c.drawRoundRect(l, y - 14, l + 26, y, 3, 3, p);
        rect(c, l + 27, y - 10, l + 30, y - 4, dim);
        rect(c, l + 3, y - 11, l + 3 + 20 * d.battery / 100f, y - 3, d.battery <= 15 ? alert : color);
        float w = text(c, d.battery + " %", l + 40, y, size, ink, t, L);
        if (d.charging) bolt(c, l + 48 + w, y, color);
    }
    void bolt(Canvas c, float x, float y, int color) {
        Path b = new Path();
        b.moveTo(x + 7, y - 17); b.lineTo(x, y - 6); b.lineTo(x + 5, y - 6); b.lineTo(x + 3, y + 2); b.lineTo(x + 11, y - 9); b.lineTo(x + 6, y - 9); b.close();
        p.setStyle(Paint.Style.FILL); p.setColor(color); c.drawPath(b, p);
    }
    void batteryRow(Canvas c, Data d, float l, float r, float y, float size, Typeface t, int color) {
        battery(c, d, l, y, size, t, color);
        text(c, "\u2193 " + speed(d.down), r, y, size, dim, t, R);
    }
}
