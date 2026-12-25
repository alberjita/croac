package local.monitortablet;

import android.graphics.Canvas;
import android.graphics.LinearGradient;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.Shader;
import java.text.Normalizer;
import java.util.Locale;

/** Los diez estilos del panel, en el orden del boton. */
final class Styles {
    static Style[] all() {
        return new Style[] {new Minimal(), new Rings(), new Terminal(), new Analog(), new Equalizer(), new Graphs(), new Bento(), new Lcd(), new Speedo(), new Pixel()};
    }

    // 1 ---------------------------------------------------------------- numeros grandes y lineas finas
    static class Minimal extends Style {
        Minimal() { super("Minimalista"); }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            int l = 28, r = w - 28, m = wide ? 292 : r;
            text(c, d.time, l - 4, 86, 92, ink, THIN, L);
            text(c, date(d.date, wide ? m - l : 296, 19, REGULAR), l, 120 + 3 * o(), 19, dim, REGULAR, L);
            int x = wide ? 344 : l, y = wide ? 132 : 186, s = 65;
            row(c, x, r, y, "CPU", d.cpu, deg(d.cpuT), d.cpuT >= 85);
            row(c, x, r, y + s, "GPU", d.gpu, deg(d.gpuT), d.gpuT >= 83);
            row(c, x, r, y + 2 * s, "RAM", d.ram, null, false, d);
            int f = wide ? 352 : 420;
            float n = text(c, "" + d.fps, x - 2, f, 72, d.fps == 0 ? dim : accent, THIN, L);
            text(c, "FPS", x + n + 10, f - 28 - 4 * o(), 19, dim, REGULAR, L);
            text(c, fit(d.app, r - x - n - 10, 20, REGULAR), x + n + 10, f - 2 + 4 * o(), 20, ink, REGULAR, L);
            extra(c, d, l, m, wide ? 210 - 14 * o() : 486 - 10 * o(), 20, ink, REGULAR);
            if (!extra(d).isEmpty()) text(c, d.song.isEmpty() ? pick(m - l, 18, REGULAR, "Mayor uso de procesador", "M\u00e1s uso de CPU") : pick(m - l, 18, REGULAR, "Toca para pausar o seguir", "Toca para pausar"), l, wide ? 235 + 10 * o() : 511 + 14 * o(), 18, dim, REGULAR, L);
            netRow(c, d, l, m, wide ? 316 : 566, 19, REGULAR, accent);
            batteryRow(c, d, l, m, wide ? 360 : 608, 19, REGULAR, accent);
        }
        private void row(Canvas c, int l, int r, int y, String n, int v, String e, boolean warn) { row(c, l, r, y, n, v, e, warn, null); }
        private void row(Canvas c, int l, int r, int y, String n, int v, String e, boolean warn, Data ram) {
            float x = l + 20 + 46 * z;
            if (ram != null) e = gb(ram, r - x - width("%", 19, REGULAR) - width("100", 40, LIGHT) - 16, 19, REGULAR);
            text(c, n, l, y, 19, dim, REGULAR, L);
            float u = text(c, "%", r, y, 19, dim, REGULAR, R);
            text(c, "" + v, r - u - 6, y, 40, ink, LIGHT, R);
            text(c, e, x, y, 19, warn ? alert : ink, REGULAR, L);
            rect(c, l, y + 14, r, y + 16, line);
            rect(c, l, y + 13, l + (r - l) * v / 100f, y + 17, hot(v, accent));
        }
    }

    // 2 ---------------------------------------------------------------- medidores circulares
    static class Rings extends Style {
        static final int A = 0xFFFFB454, B = 0xFF5CCFB8, V = 0xFF9DB2FF;
        Rings() { super("Anillos"); accent = B; line = 0xFF24262C; }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            text(c, d.time, 24, 84, 78, ink, LIGHT, L);
            text(c, date(d.date, 296, 19, REGULAR), 28, 116 + 3 * o(), 19, dim, REGULAR, L);
            if (wide) {
                ring(c, 88, 214, 56, d.cpu, "CPU", deg(d.cpuT), A); ring(c, 236, 214, 56, d.gpu, "GPU", deg(d.gpuT), B); ring(c, 384, 214, 56, d.ram, "RAM", gb(d), V);
                fps(c, d, 540, 214, 170);
                extra(c, d, 28, 300, 330 + 4 * o(), 19, ink, REGULAR);
                netRow(c, d, 330, 612, 330 + 4 * o(), 19, REGULAR, B);
                batteryRow(c, d, 28, 612, 370 + 4 * o(), 19, REGULAR, B);
            } else {
                ring(c, 106, 214, 64, d.cpu, "CPU", deg(d.cpuT), A); ring(c, 294, 214, 64, d.gpu, "GPU", deg(d.gpuT), B);
                float q = 376 + 14 * o();
                ring(c, 106, q, 64, d.ram, "RAM", gb(d), V); fps(c, d, 294, q, 170);
                extra(c, d, 28, 372, 502 + 6 * o(), 19, ink, REGULAR);
                netRow(c, d, 28, 372, 560 + 4 * o(), 19, REGULAR, B);
                batteryRow(c, d, 28, 372, 606 + 4 * o(), 19, REGULAR, B);
            }
        }
        private void ring(Canvas c, float x, float y, float r, int v, String n, String s, int color) {
            arc(c, x, y, r, 135, 270, 10, line, true);
            if (v > 0) arc(c, x, y, r, 135, 2.7f * v, 10, hot(v, color), true);
            text(c, "" + v, x, y + 14 - 14 * o(), r * 0.74f, ink, LIGHT, C);
            text(c, n, x, y + 38 + 8 * o(), 18, ink, MEDIUM, C);
            text(c, s, x, y + r + 16 + 10 * o(), 18, dim, REGULAR, C);
        }
        private void fps(Canvas c, Data d, float x, float y, float w) {
            text(c, "" + d.fps, x, y + 14 - 10 * o(), 68, d.fps == 0 ? dim : ink, LIGHT, C);
            text(c, "FPS", x, y + 40 + 6 * o(), 18, ink, MEDIUM, C);
            text(c, fit(d.app, w, 18, REGULAR), x, y + 72 + 10 * o(), 18, dim, REGULAR, C);
        }
    }

    // 3 ---------------------------------------------------------------- consola de texto
    static class Terminal extends Style {
        Terminal() { super("Terminal"); ink = 0xFF7CFF9B; dim = 0xFF3FA65A; accent = 0xFF7CFF9B; line = 0xFF123A1E; }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            int l = 24, r = wide ? 326 : w - 24, x = wide ? 356 : l, cells = wide ? 11 : 15;
            text(c, "pc:~$ estado", l, 40, 19, dim, MONO, L);
            text(c, d.time, l - 2, 112, 66, ink, MONO, L);
            text(c, date(d.date.toLowerCase(Locale.ROOT), 300, 18, MONO), l, 144 + 4 * o(), 18, dim, MONO, L);
            int y = wide ? 188 : 194;
            bar(c, l, r, y, cells, "cpu", d.cpu, deg(d.cpuT)); bar(c, l, r, y + 32, cells, "gpu", d.gpu, deg(d.gpuT)); bar(c, l, r, y + 64, cells, "ram", d.ram, Math.round(d.ramGb) + "G");
            int f = wide ? 296 : 306;
            pair(c, l, r, f, "fps", d.fps + " " + d.app);
            pair(c, l, r, f + 32, d.song.isEmpty() ? "top" : "mus", extra(d));
            if (!d.song.isEmpty()) ui.musicHit.set(l - 10, f + 4, r, f + 48);
            int n = wide ? 124 : 382;
            boolean two = width("wi-fi 5 ghz 888 ms", 19, MONO) > w - 24 - x - 46 * z;      // con letra grande, el ping baja a otra linea
            float u = w - 24 - x - 46 * z - (two ? 0 : width(" " + ping(d), 19, MONO));
            pair(c, x, w - 24, n, "net", (d.ping < 0 ? pick(u, 19, MONO, "sin internet", "sin red") : fit(net(d).toLowerCase(Locale.ROOT), u, 19, MONO)) + (two ? "" : " " + ping(d)));
            if (two) pair(c, x, w - 24, n + Math.round(8 + 20 * z), "", ping(d));
            ecg(x, n + 8 + 6 * z + (two ? 8 + 20 * z : 0), w - 24, n + 14 + (wide ? 112 : 98), accent, 2.2f).grid = line;
            int b = wide ? 286 : 530;
            pair(c, x, w - 24, b, "bat", d.battery + "%" + (!d.charging ? "" : pick(w - 24 - x - 46 * z - width("100%", 19, MONO), 19, MONO, " cargando", " +")));
            boolean full = width("888.8 MB/s", 19, MONO) <= w - 24 - x - 46 * z;
            pair(c, x, w - 24, b + 32, "rx ", full ? speed(d.down) : brief(d.down));
            if (wide) pair(c, x, w - 24, b + 64, "tx ", full ? speed(d.up) : brief(d.up));
            int e = wide ? 372 : 608;
            float k = text(c, "pc:~$ ", l, e, 19, dim, MONO, L);
            if (System.currentTimeMillis() / 1000 % 2 == 0) rect(c, l + k, e - 16, l + k + 11, e + 4, ink);
        }
        private void bar(Canvas c, int l, int r, int y, int n, String t, int v, String e) {
            text(c, t, l, y, 19, dim, MONO, L);
            float x = l + 46 * z, s = r - 104 * z - x;
            n = Math.min(n, (int) (s / 11)); if (n < 4) { n = 4; fail("sin sitio para la barra"); }
            s /= n;
            for (int i = 0; i < n; i++) rect(c, x + i * s, y - 14 * z, x + i * s + s - 3, y + 1, (i + 0.5f) * 100 / n < v ? hot(v, ink) : line);
            text(c, v + "%", r - 58 * z + 10, y, 19, ink, MONO, R);
            text(c, e, r, y, 19, dim, MONO, R);
        }
        private void pair(Canvas c, int l, int r, int y, String k, String v) {
            text(c, k, l, y, 19, dim, MONO, L);
            text(c, fit(v, r - l - 46 * z, 19, MONO), l + 46 * z, y, 19, ink, MONO, L);
        }
    }

    // 4 ---------------------------------------------------------------- reloj de agujas
    static class Analog extends Style {
        static final int A = 0xFFE8C07A, B = 0xFF8FC1E3, V = 0xFFD98E8E;
        Analog() { super("Reloj"); accent = A; line = 0xFF25262A; }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            float k = wide ? 148 - 44 * o() : 134, x = wide ? k + 24 : 158, y = wide ? 206 : 182;   // acostada, la esfera cede sitio a la letra
            for (int i = 0; i < 60; i++) {
                double a = Math.PI * i / 30; float in = i % 5 == 0 ? k - 12 : k - 5;
                p.setShader(null); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(i % 5 == 0 ? 3 : 1.4f); p.setColor(i % 5 == 0 ? ink : dim);
                c.drawLine(x + in * (float) Math.sin(a), y - in * (float) Math.cos(a), x + k * (float) Math.sin(a), y - k * (float) Math.cos(a), p);
            }
            ringOf(c, x, y, k - 24, d.cpu, A); ringOf(c, x, y, k - 34, d.gpu, B); ringOf(c, x, y, k - 44, d.ram, V);
            String[] q = d.date.split(" ");
            if (q.length > 1) text(c, q[0].substring(0, Math.min(3, q[0].length())) + " " + q[1], x, y + 46, 19, dim, REGULAR, C);
            int hh = 0, mm = 0;
            if (d.time.length() == 5) { hh = Integer.parseInt(d.time.substring(0, 2)); mm = Integer.parseInt(d.time.substring(3)); }
            hand(c, x, y, k * 0.50f, (hh % 12 + mm / 60f) / 12, 7, ink); hand(c, x, y, k * 0.80f, mm / 60f, 4, ink);
            p.setStyle(Paint.Style.FILL); p.setColor(A); c.drawCircle(x, y, 6, p);
            if (wide) {
                int l = Math.round(x + k + 36);
                item(c, l, 112, "CPU", d.cpu, deg(d.cpuT), A, 612, null); item(c, l, 150, "GPU", d.gpu, deg(d.gpuT), B, 612, null); item(c, l, 188, "RAM", d.ram, null, V, 612, d);
                fps(c, d, l, 612, 256);
                extra(c, d, l, 612, 290, 18, dim, REGULAR);
                netRow(c, d, l, 612, 336, 19, REGULAR, A); batteryRow(c, d, l, 612, 376, 19, REGULAR, A);
            } else {
                item(c, 28, 366, "CPU", d.cpu, deg(d.cpuT), A, 372, null); item(c, 28, 400, "GPU", d.gpu, deg(d.gpuT), B, 372, null); item(c, 28, 434, "RAM", d.ram, null, V, 372, d);
                fps(c, d, 28, 372, 492);
                extra(c, d, 28, 372, 524, 18, dim, REGULAR);
                netRow(c, d, 28, 372, 570, 19, REGULAR, A); batteryRow(c, d, 28, 372, 612, 19, REGULAR, A);
            }
        }
        private void ringOf(Canvas c, float x, float y, float r, int v, int color) { arc(c, x, y, r, 0, 360, 5, line, false); arc(c, x, y, r, -90, 3.6f * v, 5, color, true); }
        private void hand(Canvas c, float x, float y, float n, float turn, float s, int color) {
            double a = 2 * Math.PI * turn; p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(s); p.setStrokeCap(Paint.Cap.ROUND); p.setColor(color);
            c.drawLine(x - 14 * (float) Math.sin(a), y + 14 * (float) Math.cos(a), x + n * (float) Math.sin(a), y - n * (float) Math.cos(a), p); p.setStrokeCap(Paint.Cap.BUTT);
        }
        private void item(Canvas c, int l, int y, String n, int v, String e, int color, int r, Data ram) {
            float x = l + 40 + 50 * z;
            if (ram != null) e = gb(ram, r - x - width("100 %", 24, MEDIUM) - 10, 20, REGULAR);
            p.setStyle(Paint.Style.FILL); p.setColor(color); c.drawCircle(l + 6, y - 7 * z, 6, p);
            text(c, n, l + 24, y, 20, ink, REGULAR, L); text(c, e, x, y, 20, dim, REGULAR, L); text(c, v + " %", r, y, 24, ink, MEDIUM, R);
        }
        private void fps(Canvas c, Data d, int l, int r, int y) {
            float n = text(c, "" + d.fps, l, y, 46, d.fps == 0 ? dim : A, LIGHT, L);
            text(c, fit("FPS  " + d.app, r - l - n - 12, 19, REGULAR), l + n + 12, y - 2, 19, ink, REGULAR, L);
        }
    }

    // 5 ---------------------------------------------------------------- columnas de luces
    static class Equalizer extends Style {
        Equalizer() { super("Ecualizador"); accent = 0xFF3DDC84; line = 0xFF17191D; }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            text(c, d.time, 26, 78, 66, ink, MEDIUM, L);
            text(c, date(d.date, wide ? 280 : 296, 19, REGULAR), 28, 110 + 3 * o(), 19, dim, REGULAR, L);
            float x = wide ? 316 : 28, bw = wide ? 58 : 70, g = wide ? 21.3f : 21.3f, t = wide ? 96 : 138, b = wide ? 318 : 372;
            col(c, x, t, bw, b, d.cpu, "CPU", deg(d.cpuT)); col(c, x + bw + g, t, bw, b, d.gpu, "GPU", deg(d.gpuT));
            col(c, x + 2 * (bw + g), t, bw, b, d.ram, "RAM", ""); col(c, x + 3 * (bw + g), t, bw, b, d.disk, "Disco", "");
            int l = 28, r = wide ? 284 : 372, f = wide ? 184 : 484;
            float n = text(c, "" + d.fps, l, f, 48, d.fps == 0 ? dim : ink, MEDIUM, L);
            text(c, fit("FPS  " + d.app, r - l - n - 12, 19, REGULAR), l + n + 12, f - 2, 19, dim, REGULAR, L);
            extra(c, d, l, r, wide ? 232 : 520, 19, ink, REGULAR);
            netRow(c, d, l, r, wide ? 300 : 568, 19, REGULAR, accent); batteryRow(c, d, l, r, wide ? 356 : 610, 19, REGULAR, accent);
        }
        private void col(Canvas c, float x, float t, float w, float b, int v, String n, String e) {
            boolean split = z > 1 && width("GPU 100\u00b0", 18, REGULAR) > w + 14;      // sin sitio para la temperatura al lado: va debajo
            if (split) b -= 70 * o();
            int k = 18; float s = (b - t) / k;
            for (int i = 0; i < k; i++) {
                float f = (i + 1f) / k; int on = f > 0.84f ? 0xFFFF5B4A : f > 0.62f ? 0xFFFFC53D : accent;
                round(c, x, b - (i + 1) * s + 3, x + w, b - i * s, 2, (i + 0.5f) * 100 / k < v ? on : line);
            }
            solid(x, t, x + w, b);
            float y = b + 9 + 19 * z;
            text(c, "" + v, x + w / 2, y, 26, ink, MEDIUM, C);
            y += 9 + 14 * z;
            if (split) text(c, e, x + w / 2, y + 8 + 14 * z, 18, dim, REGULAR, C);
            text(c, e.isEmpty() || split ? n : n + " " + e, x + w / 2, y, 18, dim, REGULAR, C);
        }
    }

    // 6 ---------------------------------------------------------------- historial de dos minutos
    static class Graphs extends Style {
        static final int A = 0xFFFF9F6B, B = 0xFF6FD3FF, V = 0xFFC9A0FF, G = 0xFF8FE388;
        Graphs() { super("Gr\u00e1ficas"); accent = B; line = 0xFF1C1E23; }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            text(c, d.time, 26, 68, 58, ink, LIGHT, L);
            text(c, date(d.date, wide ? 420 : 296, 19, REGULAR), 28, 98 + 2 * o(), 19, dim, REGULAR, L);
            float m = 100; for (float v : d.hFps) m = Math.max(m, v);
            if (wide) {
                chart(c, 28, 116, 312, 204, d.hCpu, 100, "CPU", d.cpu + " %  " + deg(d.cpuT), A); chart(c, 328, 116, 612, 204, d.hGpu, 100, "GPU", d.gpu + " %  " + deg(d.gpuT), B);
                chart(c, 28, 216, 312, 304, d.hRam, 100, "RAM", d.ram + " %  " + gb(d), V); chart(c, 328, 216, 612, 304, d.hFps, m, d.app, d.fps + " FPS", G);
                extra(c, d, 28, 312, 340, 19, ink, REGULAR); batteryRow(c, d, 28, 312, 376, 19, REGULAR, G); netRow(c, d, 328, 612, 360, 19, REGULAR, B);
            } else {
                chart(c, 28, 116, 372, 202, d.hCpu, 100, "CPU", d.cpu + " %  " + deg(d.cpuT), A); chart(c, 28, 214, 372, 300, d.hGpu, 100, "GPU", d.gpu + " %  " + deg(d.gpuT), B);
                chart(c, 28, 312, 372, 398, d.hRam, 100, "RAM", d.ram + " %  " + gb(d), V); chart(c, 28, 410, 372, 496, d.hFps, m, d.app, d.fps + " FPS", G);
                extra(c, d, 28, 372, 528, 19, ink, REGULAR); netRow(c, d, 28, 372, 572, 19, REGULAR, B); batteryRow(c, d, 28, 372, 612, 19, REGULAR, G);
            }
        }
        private void chart(Canvas c, float l, float t, float r, float b, float[] v, float max, String n, String e, int color) {
            rect(c, l, b, r, b + 1.5f, 0xFF3A3D44); rect(c, l, (t + b) / 2 + 12, r, (t + b) / 2 + 13, line);
            Path k = new Path(); float top = t + 10 + 18 * z;
            for (int i = 0; i < v.length; i++) { float x = l + (r - l) * i / (v.length - 1), y = b - (b - top) * Math.min(1, v[i] / max); if (i == 0) k.moveTo(x, y); else k.lineTo(x, y); }
            Path f = new Path(k); f.lineTo(r, b); f.lineTo(l, b); f.close();
            p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setShader(new LinearGradient(0, top, 0, b, color & 0xFFFFFF | 0x66000000, color & 0xFFFFFF, Shader.TileMode.CLAMP)); c.drawPath(f, p);
            p.setShader(null); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(2.4f); p.setColor(color); c.drawPath(k, p);
            float q = text(c, e, r, t + 4 + 14 * z, 20, ink, MEDIUM, R); text(c, fit(n, r - l - q - 14, 18, REGULAR), l, t + 4 + 14 * z, 18, dim, REGULAR, L);
        }
    }

    // 7 ---------------------------------------------------------------- mosaico de colores
    static class Bento extends Style {
        static final int K = 0xFF17181A;
        Bento() { super("Mosaico"); accent = 0xFFFF8A73; alert = 0xFFFF5B4A; }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            int e = wide ? 438 : 262;
            round(c, 14, 14, e, 124, 18, 0xFFF3E9D8);
            text(c, d.time, 28, 80, wide ? 66 : 64, K, BLACK, L);
            text(c, date(d.date, e - 44, 18, MEDIUM), 30, 110 + 4 * o(), 18, 0xFF5E5649, MEDIUM, L);
            if (wide) {
                tile(c, 14, 134, 161, 256, 0xFFFF8A73, "CPU", d.cpu + "%", deg(d.cpuT)); tile(c, 171, 134, 318, 256, 0xFF7FD8BE, "GPU", d.gpu + "%", deg(d.gpuT));
                tile(c, 328, 134, 475, 256, 0xFFB9A7F0, "RAM", d.ram + "%", gb(d, 117, 18, MEDIUM)); tile(c, 485, 134, 626, 256, 0xFFFFD166, "FPS", "" + d.fps, d.app);
                net(c, d, 14, 266, 318, 386); more(c, d, 328, 266, 505, 386); batt(c, d, 515, 266, 626, 386);
            } else {
                tile(c, 14, 134, 195, 260, 0xFFFF8A73, "CPU", d.cpu + "%", deg(d.cpuT)); tile(c, 205, 134, 386, 260, 0xFF7FD8BE, "GPU", d.gpu + "%", deg(d.gpuT));
                tile(c, 14, 270, 195, 396, 0xFFB9A7F0, "RAM", d.ram + "%", gb(d)); tile(c, 205, 270, 386, 396, 0xFFFFD166, "FPS", "" + d.fps, d.app);
                net(c, d, 14, 406, 386, 510); more(c, d, 14, 520, 262, 626); batt(c, d, 272, 520, 386, 626);
            }
        }
        private void tile(Canvas c, float l, float t, float r, float b, int color, String n, String v, String e) {
            round(c, l, t, r, b, 18, color);
            text(c, n, l + 16, t + 16 + 14 * z, 19, K, MEDIUM, L);
            text(c, v, l + 14, b - 29 - 13 * z, 46, K, BLACK, L);
            text(c, fit(e, r - l - 30, 18, MEDIUM), l + 16, b - 14, 18, 0xCC17181A, MEDIUM, L);
        }
        private void net(Canvas c, Data d, float l, float t, float r, float b) {
            round(c, l, t, r, b, 18, 0xFF1F2126);
            float y = t + 16 + 14 * z, q = text(c, ping(d), r - 16, y, 19, 0xFFB6B8BE, MEDIUM, R);
            text(c, fit(net(d), r - l - 44 - q, 19, MEDIUM), l + 16, y, 19, d.ping < 0 ? alert : ink, MEDIUM, L);
            ecg(l + 16, y + 8, r - 16, b - 10, 0xFFFF8A73, 2.6f);
        }
        private void more(Canvas c, Data d, float l, float t, float r, float b) {
            round(c, l, t, r, b, 18, 0xFF9CC9F5);
            boolean s = !d.song.isEmpty(), title = z <= 1.25f;     // con letra grande no hay sitio para el titulo
            float y = t + 17 + 13 * z, y2 = title ? y + 15 + 15 * z : t + 18 + 16 * z, y3 = y2 + 13 + 13 * z, m = r - l - 30;
            if (!s && d.top.isEmpty()) {   // sin musica ni programa que mostrar: velocidad de descarga
                if (title) text(c, "Descarga", l + 16, y, 18, 0xCC17181A, MEDIUM, L);
                text(c, pick(m, 21, BLACK, (title ? "" : "\u2193 ") + speed(d.down), (title ? "" : "\u2193 ") + brief(d.down)), l + 16, y2, 21, K, BLACK, L);
                text(c, pick(m, 18, MEDIUM, (title ? "Subida " : "\u2191 ") + speed(d.up), "\u2191 " + brief(d.up)), l + 16, y3, 18, 0xCC17181A, MEDIUM, L);
                return;
            }
            if (title) text(c, s ? (d.playing ? "Suena" : "En pausa") : "M\u00e1s activo", l + 16, y, 18, 0xCC17181A, MEDIUM, L);
            text(c, fit(s ? d.song : d.top, m, 21, BLACK), l + 16, y2, 21, K, BLACK, L);
            text(c, s ? fit(d.artist, m, 18, MEDIUM) : pick(m, 18, MEDIUM, d.topV + " % de CPU", d.topV + " % CPU"), l + 16, y3, 18, 0xCC17181A, MEDIUM, L);
            if (s) ui.musicHit.set(l, t, r, b);
        }
        private void batt(Canvas c, Data d, float l, float t, float r, float b) {
            round(c, l, t, r, b, 18, 0xFF2C4A33);
            c.save(); c.clipRect(l, b - (b - t) * d.battery / 100f, r, b); round(c, l, t, r, b, 18, d.battery <= 15 ? alert : 0xFF6CCB7F); c.restore();
            text(c, d.battery + "%", (l + r) / 2, (t + b) / 2 + 12, 34, 0xFFFFFFFF, BLACK, C);
            if (d.charging) bolt(c, (l + r) / 2 - 6, b - 14, 0xFFFFFFFF, 1);
        }
    }

    // 8 ---------------------------------------------------------------- pantalla de segmentos
    static class Lcd extends Style {
        static final int[] MAP = {0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F};
        static final int GHOST = 0xFF22150A;
        Lcd() { super("Segmentos"); ink = 0xFFFFA63D; dim = 0xFFB9793A; accent = ink; line = GHOST; alert = 0xFFFF5A36; }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            digits(c, d.time, 26, 22, 84, ink);
            text(c, date(d.date.toUpperCase(Locale.ROOT), wide ? 310 : 296, 18, MONO), 28, 138 + 4 * o(), 18, dim, MONO, L);
            int l = wide ? 352 : 28, r = w - 28, y = wide ? 92 : 166, s = wide ? 60 : 62;
            row(c, l, r, y, "CPU", d.cpu, d.cpuT, "\u00b0"); row(c, l, r, y + s, "GPU", d.gpu, d.gpuT, "\u00b0"); row(c, l, r, y + 2 * s, "RAM", d.ram, (int) Math.round(d.ramGb), "G"); row(c, l, r, y + 3 * s, "FPS", d.fps, -1, "");
            text(c, fit(d.app.toUpperCase(Locale.ROOT), r - l, 18, MONO), l, y + 3 * s + 66 + 6 * o(), 18, dim, MONO, L);
            int m = wide ? 312 : 372, n = wide ? 190 : 466;
            float q = text(c, ping(d).toUpperCase(Locale.ROOT), m, n, 18, ink, MONO, R); text(c, fit(net(d).toUpperCase(Locale.ROOT), m - 40 - q, 18, MONO), 28, n, 18, d.ping < 0 ? alert : dim, MONO, L);
            ecg(28, n + 10, m, n + (wide ? 90 : 74), ink, 3).step = 3;
            extra(c, d, 28, m, wide ? 316 : 570, 18, dim, MONO);
            int b = wide ? 340 : 592;
            float g = Math.min(21, (m - 42 - width("100%+", 21, MONO)) / 10);
            for (int i = 0; i < 10; i++) rect(c, 28 + i * g, b, 28 + i * g + g * 0.76f, b + 26, i * 10 < d.battery ? (d.battery <= 15 ? alert : ink) : GHOST);
            text(c, d.battery + "%" + (d.charging ? "+" : ""), m, b + 21, 21, ink, MONO, R);
        }
        private void row(Canvas c, int l, int r, int y, String n, int v, int e, String u) {
            float x = l + 28 + 38 * z, g = r - 12 * z - 54;
            if (g - x - 84 < 14) fail("cifras pegadas");
            text(c, n, l, y + 32, 21, dim, MONO, L);
            digits(c, String.format(Locale.ROOT, "%3d", Math.min(999, v)), x, y, 42, v >= 90 && !n.equals("FPS") ? alert : ink);
            if (!n.equals("FPS") && x + 98 + width("%", 18, MONO) + 6 < g) text(c, "%", x + 98, y + 40, 18, dim, MONO, L);
            if (e > 0) { digits(c, String.format(Locale.ROOT, "%2d", Math.min(99, e)), g, y + 12, 30, dim); text(c, u, r - 12 * z, y + 26, 20, dim, MONO, L); }
        }
        private void digits(Canvas c, String s, float x, float y, float h, int color) {
            float w = h * 0.5f, t = h * 0.105f, g = h * 0.17f;
            for (char k : s.toCharArray()) {
                if (k == ':') { rect(c, x, y + h * 0.28f, x + t, y + h * 0.28f + t, color); rect(c, x, y + h * 0.64f, x + t, y + h * 0.64f + t, color); x += t + g; continue; }
                int m = k >= '0' && k <= '9' ? MAP[k - '0'] : 0;
                float[][] q = {{x + t, y, x + w - t, y + t}, {x + w - t, y + t, x + w, y + h / 2 - 1}, {x + w - t, y + h / 2 + 1, x + w, y + h - t}, {x + t, y + h - t, x + w - t, y + h}, {x, y + h / 2 + 1, x + t, y + h - t}, {x, y + t, x + t, y + h / 2 - 1}, {x + t, y + h / 2 - t / 2, x + w - t, y + h / 2 + t / 2}};
                for (int i = 0; i < 7; i++) rect(c, q[i][0], q[i][1], q[i][2], q[i][3], (m >> i & 1) != 0 ? color : GHOST);
                x += w + g;
            }
        }
    }

    // 9 ---------------------------------------------------------------- tablero de coche
    static class Speedo extends Style {
        static final int RED = 0xFFFF4438;
        Speedo() { super("Tablero"); accent = RED; alert = 0xFFFFB020; line = 0xFF2A2B30; }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            float tx = wide ? 336 : 26;
            text(c, d.time, tx, 64, wide ? 46 : 54, ink, COND, L); text(c, date(d.date, wide ? 270 : 290, 18, REGULAR), tx + 2, 94 + 2 * o(), 18, dim, REGULAR, L);
            if (wide) {
                gauge(c, 168, 210, 142, d.cpu, "CPU", deg(d.cpuT), true); gauge(c, 412, 186, 62, d.gpu, "GPU", deg(d.gpuT), false); gauge(c, 548, 186, 62, d.ram, "RAM", gb(d, 128 - width("RAM ", 18, REGULAR), 18, REGULAR), false);
                float n = text(c, "" + d.fps, 336, 304, 44, ink, COND, L); text(c, fit("FPS  " + d.app, 612 - 348 - n, 19, REGULAR), 348 + n, 302, 19, dim, REGULAR, L);
                netRow(c, d, 336, 612, 344, 19, REGULAR, RED); battery(c, d, 336, 380, 19, REGULAR, 0xFF6CCB7F, true);
                extra(c, d, 28, 312, 380, 18, dim, REGULAR);
            } else {
                float k = 132 - 27 * o(), q = 430 - 53 * o();      // las esferas se encogen un poco para dejar sitio a la letra
                gauge(c, 200, 114 + k, k, d.cpu, "CPU", deg(d.cpuT), true); gauge(c, 88, q, 60, d.gpu, "GPU", deg(d.gpuT), false); gauge(c, 312, q, 60, d.ram, "RAM", gb(d), false);
                text(c, "" + d.fps, 200, q - 6, 48, ink, COND, C); text(c, "FPS", 200, q + 18 + 8 * o(), 18, dim, REGULAR, C);
                text(c, fit(d.app, 340, 19, REGULAR), 200, 518 - 25 * o(), 19, ink, REGULAR, C);
                extra(c, d, 28, 372, 546 - 13 * o(), 18, dim, REGULAR);
                netRow(c, d, 28, 372, 582 - 7 * o(), 19, REGULAR, RED); batteryRow(c, d, 28, 372, 618, 19, REGULAR, 0xFF6CCB7F);
            }
        }
        private void gauge(Canvas c, float x, float y, float r, int v, String n, String e, boolean big) {
            arc(c, x, y, r, 150, 240, big ? 4 : 3, 0xFF5A5C64, false); arc(c, x, y, r, 354, 36, big ? 8 : 5, RED, false);
            int k = big ? 50 : 10;
            for (int i = 0; i <= k; i++) {
                double a = Math.toRadians(150 + 240.0 * i / k); boolean m = big ? i % 5 == 0 : i % 5 == 0; float in = r - (big ? m ? 20 : 10 : m ? 12 : 7);
                p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(m ? 3 : 1.5f); p.setColor(i >= k * 0.85f ? RED : m ? ink : dim);
                c.drawLine(x + in * (float) Math.cos(a), y + in * (float) Math.sin(a), x + (r - 3) * (float) Math.cos(a), y + (r - 3) * (float) Math.sin(a), p);
                if (big && i % 10 == 0) raw(c, "" + i * 2, x + (r - 38) * (float) Math.cos(a), y + (r - 38) * (float) Math.sin(a) + 6, 18, ink, COND, C);
            }
            double a = Math.toRadians(150 + 2.4 * v), q = a + Math.PI / 2; float hb = big ? 6 : 4, tip = r - (big ? 24 : 12);
            Path f = new Path(); f.moveTo(x + tip * (float) Math.cos(a), y + tip * (float) Math.sin(a));
            f.lineTo(x + hb * (float) Math.cos(q), y + hb * (float) Math.sin(q)); f.lineTo(x - hb * (float) Math.cos(q), y - hb * (float) Math.sin(q)); f.close();
            p.setStyle(Paint.Style.FILL); p.setColor(RED); c.drawPath(f, p); p.setColor(0xFF3A3C42); c.drawCircle(x, y, big ? 13 : 8, p);
            if (big) { text(c, v + "%", x, y + r * 0.50f, 44, ink, COND, C); text(c, n + "  " + e, x, y + r * 0.50f + 12 + 14 * z, 20, dim, REGULAR, C); }
            else { float q0 = y + r * 0.62f + 14 * o(); text(c, v + "%", x, q0, 25, ink, COND, C); text(c, n + " " + e, x, q0 + 10 + 14 * z, 18, dim, REGULAR, C); }
        }
    }

    // 10 --------------------------------------------------------------- videojuego de 8 bits
    static class Pixel extends Style {
        static final int A = 0xFFFF4D6D, B = 0xFF4CC9F0, V = 0xFFFFD23F, G = 0xFF5BE37D;
        private static final String CHARS = " %+-./0123456789:ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private static final String FONT = "0000000000" + "2313086462" + "08083E0808" + "0808080808" + "0060600000" + "2010080402"
                + "3E5149453E" + "00427F4000" + "4261514946" + "2141454B31" + "1814127F10" + "2745454539" + "3C4A494930" + "0171090503" + "3649494936" + "064949291E" + "0036360000"
                + "7E1111117E" + "7F49494936" + "3E41414122" + "7F4141413E" + "7F49494941" + "7F09090901" + "3E4149497A" + "7F0808087F" + "00417F4100" + "2040413F01" + "7F08142241" + "7F40404040" + "7F020C027F" + "7F0408107F" + "3E4141413E" + "7F09090906" + "3E4151215E" + "7F09192946" + "4649494931" + "01017F0101" + "3F4040403F" + "1F2040201F" + "3F4038403F" + "6314081463" + "0708700807" + "6151494543";
        private static final String[] HEART = {".XX.XX.", "XXXXXXX", "XXXXXXX", ".XXXXX.", "..XXX..", "...X..."};
        Pixel() { super("8 bits"); ink = 0xFFF7F7F7; dim = 0xFFA9A9C2; accent = G; line = 0xFF25253A; alert = A; }
        void draw(Canvas c, Data d, int w, int h, boolean wide) {
            p.setAntiAlias(false);
            px(c, d.time, 24, 22, 8, ink, false); px(c, date8(d.date, wide ? 300 : 296), 26, 92, 2, dim, false);
            int l = wide ? 344 : 26, r = w - 26, y = wide ? 92 : 130, s = 58;
            row(c, l, r, y, "CPU", d.cpu, d.cpuT > 0 ? d.cpuT + "" : "", A); row(c, l, r, y + s, "GPU", d.gpu, d.gpuT > 0 ? d.gpuT + "" : "", B); row(c, l, r, y + 2 * s, "RAM", d.ram, Math.round(d.ramGb) + (r - l > 29 + 166 * z ? "GB" : "G"), V);
            int f = wide ? 282 : 318;
            px(c, "FPS", l, f + 14, 3, dim, false); px(c, "" + d.fps, r, f, 6, d.fps == 0 ? dim : G, true); px(c, cut(d.app, r - l), l, f + 56, 2, ink, false);
            int m = wide ? 312 : r, n = wide ? 130 : 408;
            px(c, cut(net(d), m - 38 - ping(d).length() * 12 * z), 26, n, 2, d.ping < 0 ? A : ink, false); px(c, ping(d), m, n, 2, dim, true);
            ecg(26, n + 6 + 14 * z, m, n + 92, G, 4).step = 4;
            int q = wide ? 250 : 530, z = wide ? 3 : 4;
            for (int i = 0; i < 10; i++) heart(c, 26 + i * (z * 7 + 5), q, z, i * 10 < d.battery ? A : line);
            px(c, "TABLET " + d.battery + "%" + (d.charging ? " +" : ""), 26, q + z * 6 + 10, 2, dim, false);
            int e = wide ? 322 : 596; String x = d.song.isEmpty() ? (d.top.isEmpty() ? "" : d.top + " " + d.topV + "%") : d.song + " - " + d.artist;
            px(c, cut(x, m - 26), 26, e, 2, d.song.isEmpty() ? ink : V, false);
            if (!d.song.isEmpty()) ui.musicHit.set(10, e - 24, m, e + 34);
            p.setAntiAlias(true);
        }
        private void row(Canvas c, int l, int r, int y, String n, int v, String e, int color) {
            px(c, n, l, y, 3, ink, false); px(c, e, l + 21 + 51 * z, y + 6 + 7 * o(), 2, dim, false); px(c, v + "%", r, y, 3, ink, true);
            int k = 16; float s = (r - l + 4f) / k;
            for (int i = 0; i < k; i++) rect(c, Math.round(l + i * s), y + 7 + 21 * z, Math.round(l + i * s + s - 4), y + 21 + 21 * z, (i + 0.5f) * 100 / k < v ? color : line);
        }
        private void heart(Canvas c, int x, int y, int z, int color) {
            for (int i = 0; i < 6; i++) for (int j = 0; j < 7; j++) if (HEART[i].charAt(j) == 'X') rect(c, x + j * z, y + i * z, x + j * z + z, y + i * z + z, color);
        }
        private String cut(String s, float w) { int n = (int) (w / (12 * z)); if (n < 8 && s.length() > n) fail("recorta " + s); return s.length() <= n ? s : s.substring(0, Math.max(1, n - 2)) + ".."; }
        private String date8(String s, float w) {
            String[] q = s.split(" "); if (q.length < 4 || s.length() * 12 * z <= w) return s;
            String m = " " + q[1] + " " + q[3].substring(0, Math.min(3, q[3].length()));
            return ((q[0] + m).length() * 12 * z <= w ? q[0] : q[0].substring(0, Math.min(3, q[0].length()))) + m;
        }
        private void px(Canvas c, String s, float x, float y, float z, int color, boolean right) {
            if (z <= 3) z *= this.z;
            s = Normalizer.normalize(s, Normalizer.Form.NFD).replaceAll("\\p{M}", "").toUpperCase(Locale.ROOT);
            if (right) x -= s.length() * 6 * z - z;
            if (!s.isEmpty()) word(s, x, y, x + s.length() * 6 * z - z, y + 7 * z);
            p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(color);
            for (int i = 0; i < s.length(); i++, x += 6 * z) {
                int k = CHARS.indexOf(s.charAt(i));
                for (int j = 0; k > 0 && j < 5; j++) {
                    int b = Integer.parseInt(FONT.substring(k * 10 + j * 2, k * 10 + j * 2 + 2), 16);
                    for (int q = 0; q < 7; q++) if ((b >> q & 1) != 0) c.drawRect(x + j * z, y + q * z, x + j * z + z, y + q * z + z, p);
                }
            }
        }
    }
}
