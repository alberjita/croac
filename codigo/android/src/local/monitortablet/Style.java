package local.monitortablet;

import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.Rect;
import android.graphics.RectF;
import android.graphics.Typeface;
import android.text.TextPaint;
import android.text.TextUtils;
import java.util.ArrayList;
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

    /** Ampliacion de la letra. La aplica text() a los tamanos de hasta 30; las cifras grandes ya lo son. */
    float z = 1;
    float o() { return Math.max(0, z - 1); }
    float real(float size) { return size <= 30 ? size * z : size; }

    float text(Canvas c, String s, float x, float y, float size, int color, Typeface t, Paint.Align a) { return raw(c, s, x, y, real(size), color, t, a); }
    /** Texto que no crece, como los numeros de una esfera. */
    float raw(Canvas c, String s, float x, float y, float size, int color, Typeface t, Paint.Align a) {
        p.setShader(null); p.setStyle(Paint.Style.FILL); p.setTypeface(t); p.setTextSize(size); p.setColor(color); p.setTextAlign(a);
        c.drawText(s, x, y, p);
        float w = p.measureText(s);
        if (words != null && !s.trim().isEmpty()) {
            Rect b = new Rect(); p.getTextBounds(s, 0, s.length(), b);
            float l = a == R ? x - w : a == C ? x - w / 2 : x;
            word(s, l + b.left, y + b.top, l + b.right, y + b.bottom);
        }
        return w;
    }
    float width(String s, float size, Typeface t) { p.setTypeface(t); p.setTextSize(real(size)); return p.measureText(s); }
    /** Recorta nombres largos con puntos suspensivos. */
    String fit(String s, float w, float size, Typeface t) {
        p.setTypeface(t); p.setTextSize(real(size));
        String q = TextUtils.ellipsize(s, p, Math.max(20, w), TextUtils.TruncateAt.END).toString();
        if (!q.equals(s) && q.length() < 8) fail("recorta " + s);
        return q;
    }
    /** El primero que quepa. */
    String pick(float w, float size, Typeface t, String... options) {
        for (String s : options) if (width(s, size, t) <= w) return s;
        fail("no cabe " + options[options.length - 1]);
        return fit(options[options.length - 1], w, size, t);
    }
    /** "Miercoles 30 de septiembre" o, si no cabe, "Miercoles 30 sep" o "Mie 30 sep". */
    String date(String s, float w, float size, Typeface t) {
        String[] q = s.split(" ");
        if (q.length < 4) return fit(s, w, size, t);
        String m = " " + q[1] + " " + q[3].substring(0, Math.min(3, q[3].length()));
        return pick(w, size, t, s, q[0] + m, q[0].substring(0, Math.min(3, q[0].length())) + m);
    }
    /** Memoria usada, sin decimales si no hay sitio. Se decide con la cifra mas ancha, para que no cambie sola. */
    String gb(Data d, float w, float size, Typeface t) {
        if (width("88.8 GB", size, t) <= w) return gb(d);
        if (width("88 GB", size, t) > w) fail("no cabe la memoria");
        return Math.round(d.ramGb) + " GB";
    }

    // ---- medida del tamano maximo: dibuja sin pantalla, con los datos mas anchos, y comprueba que nada se toque
    private ArrayList<RectF> words, solids; private ArrayList<String> names;
    private String fault;
    void fail(String s) { if (words != null && fault == null) fault = s; }
    void word(String s, float l, float t, float r, float b) { if (words != null) { words.add(new RectF(l, t, r, b)); names.add(s); } }
    void solid(float l, float t, float r, float b) { if (solids != null) solids.add(new RectF(l, t, r, b)); }

    /** Porcentaje mas alto en el que todo cabe. why recibe que fue lo primero en chocar. */
    int limit(int w, int h, boolean wide, String[] why) {
        float saved = z; int best = 100;
        for (int k = 105; k <= 200; k += 5) {
            z = k / 100f; String f = null;
            for (int i = 0; i < Data.CASES && f == null; i++) f = check(Data.widest(i), w, h, wide);
            if (f != null) { if (why != null) why[0] = f; break; }
            best = k;
        }
        z = saved; return best;
    }
    private String check(Data d, int w, int h, boolean wide) {
        words = new ArrayList<RectF>(); solids = new ArrayList<RectF>(); names = new ArrayList<String>(); fault = null;
        draw(new Canvas(), d, w, h, wide);
        solid(w - (wide ? 184 : 126), 8, w, 68);
        if (!wide) solid(w - 70, 68, w, 116);
        for (int i = 0; i < words.size() && fault == null; i++) {
            RectF a = words.get(i);
            if (a.left < 6 || a.top < 2 || a.right > w - 6 || a.bottom > h - 3) fault = "se sale " + names.get(i);
            RectF m = new RectF(a.left - 5, a.top - 3, a.right + 5, a.bottom + 3);
            for (int j = i + 1; j < words.size(); j++) if (RectF.intersects(m, words.get(j))) fault = names.get(i) + " toca " + names.get(j);
            for (RectF b : solids) if (RectF.intersects(a, b)) fault = names.get(i) + " toca un dibujo en " + b;
        }
        String f = fault; words = solids = null; names = null; fault = null;
        return f;
    }

    void rect(Canvas c, float l, float t, float r, float b, int color) { p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(color); c.drawRect(l, t, r, b, p); solid(l, t, r, b); }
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
        if (words == null) ui.ecg(k);
        if (k.r - k.l < 40) fail("sin sitio para el pulso");
        solid(l, t + 7, r, b); return k;
    }
    /** Fila de internet: nombre, electrocardiograma y ping. */
    void netRow(Canvas c, Data d, float l, float r, float y, float size, Typeface t, int color) {
        float b = text(c, ping(d), r, y, size, dim, t, R);
        float a = text(c, fit(net(d), r - l - b - 24 - 46, size, t), l, y, size, d.ping < 0 ? alert : ink, t, L);
        ecg(l + a + 12, y - 32, r - b - 12, y + 10, color, 2.2f);
    }
    void battery(Canvas c, Data d, float l, float y, float size, Typeface t, int color, boolean icon) {
        if (icon) {
            p.setShader(null); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(2); p.setColor(dim);
            c.drawRoundRect(l, y - 14 * z, l + 26 * z, y, 3, 3, p);
            rect(c, l + 27 * z, y - 10 * z, l + 30 * z, y - 4 * z, dim);
            rect(c, l + 3, y - 14 * z + 3, l + 3 + (26 * z - 6) * d.battery / 100f, y - 3, d.battery <= 15 ? alert : color);
            l += 40 * z;
        }
        float w = text(c, d.battery + " %", l, y, size, ink, t, L);
        if (d.charging) bolt(c, l + 8 + w, y, color, z);
    }
    void bolt(Canvas c, float x, float y, int color, float k) {
        Path b = new Path();
        b.moveTo(x + 7 * k, y - 17 * k); b.lineTo(x, y - 6 * k); b.lineTo(x + 5 * k, y - 6 * k); b.lineTo(x + 3 * k, y + 2 * k); b.lineTo(x + 11 * k, y - 9 * k); b.lineTo(x + 6 * k, y - 9 * k); b.close();
        p.setStyle(Paint.Style.FILL); p.setColor(color); c.drawPath(b, p);
    }
    /** Bateria de la tablet y descarga. Si falta sitio, primero se va el decimal y luego el dibujo de la pila. */
    void batteryRow(Canvas c, Data d, float l, float r, float y, float size, Typeface t, int color) {
        float w = r - l - width("100 %", size, t) - 8 - 11 * z - 12, pile = 40 * z, full = width("\u2193 888.8 MB/s", size, t), brief = width("\u2193 888 MB/s", size, t);
        boolean icon = brief <= w - pile;
        if (brief > w) fail("no cabe la descarga");
        battery(c, d, l, y, size, t, color, icon);
        text(c, "\u2193 " + (full <= (icon ? w - pile : w) ? speed(d.down) : brief(d.down)), r, y, size, dim, t, R);
    }
    static String brief(double b) { return b >= 1000 * 1024 ? Math.round(b / 1048576) + " MB/s" : Math.round(b / 1024) + " KB/s"; }
}
