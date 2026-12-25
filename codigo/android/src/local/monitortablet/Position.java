package local.monitortablet;

import android.content.SharedPreferences;
import android.content.pm.ActivityInfo;
import android.graphics.Rect;
import android.view.Surface;

/**
 * Que ocupa cada cosa en la pantalla para uno de los cuatro giros. Las zonas se guardan una sola vez, con la tablet en su
 * postura natural, y aqui se giran: asi la parte rota queda siempre en el mismo sitio fisico. Lo que sobra queda en negro.
 */
final class Position {
    /** Pantalla y zonas en la postura natural. Las reparte Croac desde la PC, segun lo que se marque como roto. */
    static int width = 800, height = 1280;
    static Rect windowsZone = new Rect(), dataZone = new Rect();

    final int index, rotation, orientation;
    final Rect data, windows;

    private Position(int i, int r) {
        index = i; rotation = r; orientation = orientation(r);
        data = turn(dataZone, r); windows = turn(windowsZone, r);
    }

    /** i: 0 natural, 1 girada a un lado, 2 de cabeza, 3 al otro lado. */
    static Position of(int i) { i = i >= 0 && i < 4 ? i : 0; return new Position(i, (4 - i) % 4); }
    /** La misma, si el equipo giro al reves de lo esperado (pasa en algunas tablets apaisadas). */
    Position flipped() { return new Position(index, (rotation + 2) % 4); }
    Position next() { return of((index + 1) % 4); }

    private static int orientation(int r) {
        boolean tall = height >= width;
        switch (r) {
            case Surface.ROTATION_90: return tall ? ActivityInfo.SCREEN_ORIENTATION_LANDSCAPE : ActivityInfo.SCREEN_ORIENTATION_REVERSE_PORTRAIT;
            case Surface.ROTATION_180: return tall ? ActivityInfo.SCREEN_ORIENTATION_REVERSE_PORTRAIT : ActivityInfo.SCREEN_ORIENTATION_REVERSE_LANDSCAPE;
            case Surface.ROTATION_270: return tall ? ActivityInfo.SCREEN_ORIENTATION_REVERSE_LANDSCAPE : ActivityInfo.SCREEN_ORIENTATION_PORTRAIT;
            default: return tall ? ActivityInfo.SCREEN_ORIENTATION_PORTRAIT : ActivityInfo.SCREEN_ORIENTATION_LANDSCAPE;
        }
    }

    /** De la postura natural a la girada. */
    static Rect turn(Rect z, int r) {
        if (z.isEmpty()) return new Rect();
        switch (r) {
            case Surface.ROTATION_90: return new Rect(z.top, width - z.right, z.bottom, width - z.left);
            case Surface.ROTATION_180: return new Rect(width - z.right, height - z.bottom, width - z.left, height - z.top);
            case Surface.ROTATION_270: return new Rect(height - z.bottom, z.left, height - z.top, z.right);
            default: return new Rect(z);
        }
    }

    /** Lee las zonas guardadas. Si son de otra pantalla o no hay, reparte a medias: datos arriba y Windows abajo. */
    static void load(SharedPreferences p, int w, int h) {
        width = w; height = h;
        if (!p.getString("pantalla", "").equals(w + "x" + h) || !zones(p.getString("zonas", ""))) {
            int m = (h / 2 + 15) / 16 * 16;
            dataZone = new Rect(0, 0, w, m); windowsZone = new Rect(0, m, w / 16 * 16, m + (h - m) / 16 * 16);
        }
    }

    /** "l t r b l t r b": primero Windows, luego los datos (vacio si no se quieren). Falso si no cabe en esta pantalla. */
    static boolean zones(String s) {
        String[] q = s.trim().split(" ");
        if (q.length != 8) return false;
        int[] v = new int[8];
        try { for (int i = 0; i < 8; i++) v[i] = Integer.parseInt(q[i]); } catch (NumberFormatException e) { return false; }
        Rect w = new Rect(v[0], v[1], v[2], v[3]), d = new Rect(v[4], v[5], v[6], v[7]), all = new Rect(0, 0, width, height);
        if (w.isEmpty() || !all.contains(w) || !d.isEmpty() && !all.contains(d)) return false;
        windowsZone = w; dataZone = d;
        return true;
    }
}
