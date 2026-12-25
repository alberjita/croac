package local.monitortablet;

import org.json.JSONObject;

/** Ultimos datos de la PC y su historial de dos minutos. */
class Data {
    static final int N = 60;
    String time = "", date = "", app = "", net = "", song = "", artist = "", top = "";
    int cpu, gpu, ram, cpuT, gpuT, fps, ping = -1, topV, battery, diskFree, disk;
    double ramGb, down, up;
    boolean playing, charging, on;
    final float[] hCpu = new float[N], hGpu = new float[N], hRam = new float[N], hFps = new float[N];
    private long pushed;

    void read(JSONObject o) {
        time = o.optString("time"); date = o.optString("date"); app = o.optString("app", "Escritorio");
        net = o.optString("net", "Red"); song = o.optString("song"); artist = o.optString("artist"); top = o.optString("top");
        cpu = (int) Math.round(o.optDouble("cpu", 0)); gpu = (int) Math.max(0, Math.round(o.optDouble("gpu", 0))); ram = (int) Math.round(o.optDouble("ram", 0));
        cpuT = o.optInt("cpuT", -1); gpuT = o.optInt("gpuT", -1); fps = Math.max(0, o.optInt("fps", 0)); ping = o.optInt("ping", -1); topV = o.optInt("topV");
        disk = (int) Math.round(o.optDouble("disk", 0)); diskFree = o.optInt("diskF");
        ramGb = o.optDouble("ramU", 0); down = o.optDouble("down", 0); up = o.optDouble("up", 0); playing = o.optBoolean("playing");
        on = true;
        long now = android.os.SystemClock.uptimeMillis();
        if (now - pushed >= 1900) {
            pushed = now;
             push(hCpu, cpu); push(hGpu, gpu); push(hRam, ram); push(hFps, fps); }
    }
    /** Historial de ejemplo para el modo de demostracion. */
    void sample() {
        for (int i = 0; i < N; i++) {
            double t = i * 0.35;
            hCpu[i] = (float) (34 + 14 * Math.sin(t) + 9 * Math.sin(t * 2.7)); hGpu[i] = (float) (62 + 12 * Math.sin(t * 0.6 + 1) + 8 * Math.sin(t * 3.1));
            hRam[i] = (float) (55 + 6 * i / (double) N); hFps[i] = (float) (118 + 16 * Math.sin(t * 0.8) + 9 * Math.sin(t * 2.2));
        }
    }
    private static void push(float[] a, float v) { System.arraycopy(a, 1, a, 0, N - 1); a[N - 1] = v; }
}
