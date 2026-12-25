package local.monitortablet;

import android.media.AudioAttributes;
import android.media.AudioFormat;
import android.media.AudioManager;
import android.media.AudioTimestamp;
import android.media.AudioTrack;
import android.os.Process;
import android.os.SystemClock;
import java.io.IOException;
import java.io.InputStream;
import java.net.Socket;

/**
 * Reproduce el sonido de la PC. Llega por USB sin comprimir (48 kHz, estereo, 16 bits) a un almacen que se mantiene casi vacio:
 * si se llena, el retraso crece; si se vacia, hay cortes. Los relojes de la PC y de los audifonos nunca van igual,
 * asi que la velocidad se corrige como mucho un 0.05 %, y poco a poco (no se nota), para quedarse siempre en el minimo que no corta.
 */
class Audio {
    interface Report { void delay(int ms, int cuts); }
    static final int PORT = 27513, RATE = 48000, SIZE = 1 << 15, CHUNK = 240, TAPS = 32, PHASES = 256;
    private final Report report;
    private final AudioManager am;
    private volatile Session now;

    Audio(AudioManager a, Report r) { am = a; report = r; }

    /** blue: por Bluetooth, que recoge el sonido cada 20 ms o mas. call: canal de llamadas, con menos retraso y menos calidad.
     *  rate: la frecuencia propia de la salida; si coincide, Android usa su via rapida y se ahorra una reserva. */
    synchronized void start(boolean blue, boolean call, int rate) { stop(); now = new Session(blue, call, rate); now.begin(); }
    synchronized void stop() { Session s = now; now = null; if (s != null) s.end(); }
    boolean running() { return now != null; }

    /** Filtro para leer entre muestras. cut: parte de los agudos que cabe en la salida. */
    private static float[] table(double cut) {
        float[] t = new float[(PHASES + 1) * TAPS];
        for (int f = 0; f <= PHASES; f++) {
            double sum = 0; int o = f * TAPS;
            for (int k = 0; k < TAPS; k++) {
                double x = k - (TAPS / 2 - 1) - f / (double) PHASES, u = x / (TAPS / 2), w = Math.abs(u) >= 1 ? 0 : bessel(7 * Math.sqrt(1 - u * u)) / bessel(7);
                double v = (Math.abs(x) < 1e-9 ? 1 : Math.sin(Math.PI * x * cut) / (Math.PI * x * cut)) * w;
                t[o + k] = (float) v; sum += v;
            }
            for (int k = 0; k < TAPS; k++) t[o + k] /= sum;
        }
        return t;
    }

    private static double bessel(double x) { double s = 1, t = 1; for (int k = 1; k < 30; k++) { t *= x / 2 / k * (x / 2 / k); s += t; } return s; }

    /** Reserva que ya se vio necesaria con cada salida: cable y Bluetooth. Evita volver a aprenderla a base de cortes. */
    private static final int[] learned = {ms(9), ms(9)};

    private class Session {
        final boolean blue, call;
        final int hz; final double base; final float[] sinc;
        final float[] ring = new float[SIZE * 4];        // guardado dos veces seguidas, para leer siempre de un tiron
        volatile long wr;                       // cuadros recibidos
        volatile boolean run = true;
        volatile Socket sock;
        volatile long gap; volatile int most; private long came;   // mayor espera entre llegadas y mayor bloque, para el registro
        volatile long fresh;                    // cuando llego lo ultimo
        Session(boolean b, boolean c, int r) { blue = b; call = c; hz = r; base = RATE / (double) r; sinc = table(r >= RATE ? 1 : 0.94 * r / RATE + 0.05); }

        void begin() {
            new Thread("sonido-usb") { public void run() { read(); } }.start();
            new Thread("sonido") { public void run() { while (run) try { play(); } catch (RuntimeException e) { android.util.Log.e("MonitorTablet", "sonido", e); SystemClock.sleep(500); } /* un fallo no debe dejar mudo */ } }.start();
        }
        void end() { run = false; Link.close(sock); }

        private void read() {
            Process.setThreadPriority(Process.THREAD_PRIORITY_URGENT_AUDIO);
            byte[] b = new byte[7680]; int wait = 1000;
            while (run) {
                Socket s = null; android.os.ParcelFileDescriptor pfd = null; long began = System.currentTimeMillis();
                try {
                    s = sock = Link.connect(PORT);
                    if (!run) { Link.close(s); return; }
                    InputStream in = s.getInputStream(); int have = 0; pfd = android.os.ParcelFileDescriptor.fromSocket(s);
                    while (run) {
                        Link.quick(pfd.getFileDescriptor());
                        int n = in.read(b, have, b.length - have); if (n < 0) break;
                        long g = System.nanoTime(); if (n > most) most = n; if (g - came > gap && came != 0) gap = g - came; came = g;
                        have += n; int f = have / 4; long w = wr;
                        for (int i = 0, o = 0; i < f; i++, o += 4) {
                            int p = (int) ((w + i) & (SIZE - 1)) * 2;
                            ring[p] = ring[p + SIZE * 2] = (short) (b[o] & 255 | b[o + 1] << 8) / 32768f; ring[p + 1] = ring[p + 1 + SIZE * 2] = (short) (b[o + 2] & 255 | b[o + 3] << 8) / 32768f;
                        }
                        have -= f * 4; if (have > 0) System.arraycopy(b, f * 4, b, 0, have);
                        fresh = SystemClock.elapsedRealtime(); wr = w + f;
                    }
                } catch (IOException e) { /* se reintenta */ }
                if (pfd != null) try { pfd.close(); } catch (IOException e) { }
                Link.close(s);
                if (run) wait = Link.pause(wait, began);
            }
        }

        private AudioTrack track() {
            int min = AudioTrack.getMinBufferSize(hz, AudioFormat.CHANNEL_OUT_STEREO, AudioFormat.ENCODING_PCM_FLOAT);
            AudioTrack t = new AudioTrack.Builder()
                    .setAudioAttributes(new AudioAttributes.Builder().setUsage(call ? AudioAttributes.USAGE_VOICE_COMMUNICATION : AudioAttributes.USAGE_GAME)
                            .setContentType(call ? AudioAttributes.CONTENT_TYPE_SPEECH : AudioAttributes.CONTENT_TYPE_MUSIC).build())
                    .setAudioFormat(new AudioFormat.Builder().setSampleRate(hz).setChannelMask(AudioFormat.CHANNEL_OUT_STEREO).setEncoding(AudioFormat.ENCODING_PCM_FLOAT).build())
                    .setBufferSizeInBytes(min * 2).setPerformanceMode(AudioTrack.PERFORMANCE_MODE_LOW_LATENCY).setTransferMode(AudioTrack.MODE_STREAM).build();
            t.setBufferSizeInFrames((call ? 20 : blue ? 20 : 12) * hz / 1000);    // mucho menos de lo recomendado; crece solo si hace falta
            return t;
        }

        private void play() {
            Process.setThreadPriority(Process.THREAD_PRIORITY_URGENT_AUDIO);
            AudioTrack t = track();
            float[] out = new float[CHUNK * 2];
            AudioTimestamp ts = new AudioTimestamp();
            long rd = wr, written = 0, dry = 0, tick = SystemClock.elapsedRealtime(), clean = tick; double frac = 0, ratio = 1;
            final int kind = blue ? 1 : 0; final long born = SystemClock.elapsedRealtime(); double calm = 0; int gain = 0;
            int floor = learned[kind], low = Integer.MAX_VALUE, cuts = 0, under = 0, quiet = 0, start = ms(blue && !call ? 25 : 20);
            float now = level; double depth = 0; boolean waiting = true, grown = false;
            t.play();
            try {
                while (run) {
                    long time = SystemClock.elapsedRealtime();
                    if (waiting && time - Math.max(fresh, born) > (blue ? 60000 : 8000) && t.getPlayState() == AudioTrack.PLAYSTATE_PLAYING) t.pause();   // sin sonido un rato: descansa (el Bluetooth tarda mas en volver, y por eso espera mas)
                    int have = (int) (wr - rd) - TAPS / 2 - 1;
                    if (have > SIZE / 2) { rd = wr - start - TAPS; frac = 0; have = start; }
                    if (waiting) {
                        if (have >= start) {
                            waiting = false; low = Integer.MAX_VALUE; under = -1; calm = 0; gain = 0;
                            if (dry != 0 && time - dry < 150) { 
                                cuts++; clean = time;
                                // Una pausa larga del USB (al arrancar el video, sobre todo) no se arregla con mas reserva: solo se aprende de las cortas.
                                if (time - dry < 45 && time - born > 6000) learned[kind] = floor = Math.min(ms(30), floor + ms(2));
                                android.util.Log.i("CroacSonido", "corte de " + (time - dry) + " ms, reserva " + floor / 48 + " ms");
                            }   // no era silencio: era un corte
                            if (t.getPlayState() != AudioTrack.PLAYSTATE_PLAYING) t.play();
                        } else if (t.getPlayState() != AudioTrack.PLAYSTATE_PLAYING) { SystemClock.sleep(5); continue; }
                    } else if (have < CHUNK * ratio * base + 2) { waiting = true; dry = time; }

                    if (waiting) java.util.Arrays.fill(out, 0);
                    else {
                        low = Math.min(low, have);
                        frac = mix(ring, sinc, out, rd, frac, ratio * base);
                        int step = (int) frac; rd += step; frac -= step;
                        if (gain < 48) for (int i = 0; i < CHUNK && gain < 48; i++, gain++) { out[i * 2] *= gain / 48f; out[i * 2 + 1] *= gain / 48f; }      // entra sin chasquido
                    }
                    float want = level;
                    if (want != 1 || now != 1) {      // cambia a lo largo del bloque, sin saltos
                        float by = (want - now) / CHUNK;
                        for (int i = 0; i < CHUNK; i++) { now += by; out[i * 2] *= now; out[i * 2 + 1] *= now; }
                        now = want;
                    }
                    int n = t.write(out, 0, out.length, AudioTrack.WRITE_BLOCKING);
                    if (n < 0) { t.release(); t = track(); t.play(); written = 0; under = -1; continue; }   // cambio de salida
                    written += n / 2;

                    if (time - tick >= 1000) {
                        tick = time;
                        int u = t.getUnderrunCount();
                        if (under >= 0 && u > under && !waiting && time - born > 6000) { cuts += u - under; clean = time; t.setBufferSizeInFrames(t.getBufferSizeInFrames() + 5 * hz / 1000); }
                        under = waiting ? -1 : u;
                        if (!waiting && low != Integer.MAX_VALUE) {
                            int extra = low - floor;
                            if (extra > ms(20)) { rd += extra; extra = 0; calm = 0; gain = 0; }                      // se acumulo de golpe: salta
                            calm += (extra - calm) * 0.2;
                            ratio = 1 + Math.max(-0.0005, Math.min(0.0005, calm / (10.0 * RATE)));
                            depth = low; low = Integer.MAX_VALUE;
                        }
                        if (time - clean > 60000) { clean = time; learned[kind] = floor = Math.max(ms(8), floor - ms(1)); }
                        int out2 = -1;
                        if (t.getTimestamp(ts)) out2 = (int) ((written - ts.framePosition) * 1000 / hz - (System.nanoTime() - ts.nanoTime) / 1000000);
                        // Si el Bluetooth fallo al arrancar, Android cuenta como pendiente lo que tiro: manda entonces la espera que declara la salida.
                        int hal = declared(), raw = out2, about = hal + t.getBufferSizeInFrames() * 1000 / hz;
                        if (hal > 0 && (out2 < 0 || out2 > about + 150)) out2 = about;
                        report.delay(waiting ? -1 : Math.max(0, out2) + (int) ((wr - rd) * 1000 / RATE), cuts);
                        android.util.Log.i("CroacSonido", "almacen " + (wr - rd) / 48.0 + " ms, minimo " + depth / 48 + ", salida " + out2 + " ms (medida " + raw + ", declara " + hal + "), bufer " + t.getBufferSizeInFrames() * 1000 / hz + " ms, velocidad " + ratio + ", cortes " + cuts + ", llegada max " + gap / 1000000 + " ms y " + most / 192 + " ms de sonido" + (waiting ? ", silencio" : ""));
                        gap = 0; most = 0;
                    }
                }
            } finally { t.release(); }
        }
    }
    /**
     * Llena un bloque leyendo entre muestras. Devuelve cuanto se avanzo. Aparte y pequeno a proposito: es lo unico que
     * se repite millones de veces, y asi Android lo compila bien (dentro del bucle principal gastaba cuatro veces mas).
     */
    private static double mix(float[] in, float[] co, float[] out, long rd, double at, double go) {
        for (int i = 0; i < CHUNK; i++) {
            int whole = (int) at; float ph = (float) (at - whole) * PHASES; int f = Math.min(PHASES - 1, (int) ph), a = f * TAPS; float m = ph - f, l = 0, r = 0;
            int p = (int) ((rd + whole - (TAPS / 2 - 1)) & (SIZE - 1)) * 2;
            for (int j = 0; j < TAPS; j += 2, p += 4) {
                float c = co[a + j], d = co[a + j + 1];
                c += (co[a + j + TAPS] - c) * m; d += (co[a + j + 1 + TAPS] - d) * m;
                l += c * in[p] + d * in[p + 2]; r += c * in[p + 1] + d * in[p + 3];
            }
            out[i * 2] = l; out[i * 2 + 1] = r; at += go;
        }
        return at;
    }

    private static volatile float level = 1;
    /** Volumen de Windows, en centesimas de decibelio. */
    static void windows(int v) { android.util.Log.i("CroacSonido", "volumen de Windows " + v / 100f + " dB"); level = v <= -9900 ? 0 : (float) Math.pow(10, v / 2000.0); }

    private int declared() {
        try { return am.getOutputLatency(AudioManager.STREAM_MUSIC); } catch (Throwable e) { return 0; }   // metodo no publico
    }
    private static int ms(int n) { return n * RATE / 1000; }
}
