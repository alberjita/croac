package local.monitortablet;

import android.content.pm.ActivityInfo;
import android.graphics.Rect;

/**
 * Las cuatro posiciones, en el orden del boton de giro de la tablet. La zona rota es siempre la misma parte fisica (a la derecha de la camara),
 * asi que cambia de esquina al girar. Lo que no es datos ni Windows queda en negro.
 */
enum Position {
    //        orientacion                                          datos                        Windows
    VERTICAL(ActivityInfo.SCREEN_ORIENTATION_PORTRAIT,          new Rect(0, 0, 400, 640),    new Rect(0, 640, 800, 1280)),
    LADO(ActivityInfo.SCREEN_ORIENTATION_REVERSE_LANDSCAPE,     new Rect(640, 0, 1280, 400), new Rect(0, 0, 640, 800)),
    CABEZA(ActivityInfo.SCREEN_ORIENTATION_REVERSE_PORTRAIT,    new Rect(400, 640, 800, 1280), new Rect(0, 0, 800, 640)),
    LADO_IZQUIERDO(ActivityInfo.SCREEN_ORIENTATION_LANDSCAPE,   new Rect(0, 400, 640, 800),  new Rect(640, 0, 1280, 800));

    final int orientation;
    final Rect data, windows;

    Position(int o, Rect d, Rect w) { orientation = o; data = d; windows = w; }

    Position next() { return values()[(ordinal() + 1) % values().length]; }
    static Position of(int i) { return values()[i >= 0 && i < values().length ? i : 0]; }
}
