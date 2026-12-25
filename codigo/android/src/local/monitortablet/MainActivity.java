package local.monitortablet;

import android.app.Activity;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.graphics.Rect;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.view.WindowManager;
import android.widget.FrameLayout;

/** Pantalla unica: datos de la PC, monitor de Windows y negro en la zona rota. */
public class MainActivity extends Activity implements Dashboard.Actions, Link.Orders {
    private Dashboard dashboard;
    private ScreenView screen;
    private CursorLayer cursor;
    private Link link;
    private Position position;
    private SharedPreferences prefs;
    private View cover;
    private int brightness;
    private boolean dark;
    private Headphones phones;
    private HeadphonesPanel panel;
    private FrameLayout box;
    private GridView grid;
    private android.view.SurfaceView over;      // donde se dibuja el cursor

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON
                | WindowManager.LayoutParams.FLAG_FULLSCREEN
                | WindowManager.LayoutParams.FLAG_LAYOUT_NO_LIMITS);
        // Al girar, la imagen cambia de golpe: sin la animacion que encoge y rota la pantalla.
        WindowManager.LayoutParams a = getWindow().getAttributes();
        a.rotationAnimation = WindowManager.LayoutParams.ROTATION_ANIMATION_JUMPCUT;
        getWindow().setAttributes(a);
        prefs = getSharedPreferences("monitor", MODE_PRIVATE);
        android.graphics.Point z = new android.graphics.Point();
        android.view.Display screenInfo = getWindowManager().getDefaultDisplay();
        screenInfo.getRealSize(z);
        boolean side = screenInfo.getRotation() % 2 != 0;       // el tamano llega girado: se devuelve a la postura natural
        Position.load(prefs, side ? z.y : z.x, side ? z.x : z.y);
        FrameLayout root = new FrameLayout(this);
        root.setBackgroundColor(Color.BLACK);
        dashboard = new Dashboard(this, this, prefs.getInt("estilo", 0));
        dashboard.setLetter(prefs.getInt("letra", 100));
        cursor = new CursorLayer();
        box = new FrameLayout(this);
        box.setPivotX(0); box.setPivotY(0);
        link = new Link(dashboard, cursor, this);
        screen = new ScreenView(this, link, cursor);
        root.addView(screen);
        if (android.os.Build.VERSION.SDK_INT >= 29) { over = cursor.host(this); root.addView(over); }
        root.addView(cursor.fallback(this));
        box.addView(dashboard);
        root.addView(box);
        phones = new Headphones(this, prefs, link, new Runnable() { public void run() { phonesChanged(); } });
        phones.names = new Headphones.Names() { public void name(String n) { link.text(30, n); } public void volume(boolean wire, int v) { link.number(25, (wire ? 1 : 0) << 16 | v); } };
        panel = new HeadphonesPanel(this, phones);
        box.addView(panel);
        grid = new GridView(this);
        root.addView(grid);
        cover = new View(this);          // tapa la pantalla cuando la PC esta bloqueada
        cover.setBackgroundColor(Color.BLACK);
        cover.setClickable(true);
        cover.setVisibility(View.GONE);
        root.addView(cover);
        setContentView(root);
        root.setOnSystemUiVisibilityChangeListener(new View.OnSystemUiVisibilityChangeListener() {
            public void onSystemUiVisibilityChange(int v) { hideBars(); }
        });
        apply(Position.of(prefs.getInt("posicion", 0)));
        link.start();
    }

    private void apply(Position p) {
        position = p;
        setRequestedOrientation(p.orientation);
        // El panel siempre se dibuja a 400x640 o 640x400 y se amplia o reduce hasta llenar su zona.
        box.setVisibility(p.data.isEmpty() ? View.GONE : View.VISIBLE);
        if (!p.data.isEmpty()) {
            int w = p.data.width(), h = p.data.height();
            float tall = Math.min(w / 400f, h / 640f), wide = Math.min(w / 640f, h / 400f), k = Math.max(tall, wide);
            int bw = wide > tall ? 640 : 400, bh = wide > tall ? 400 : 640, l = p.data.left + Math.round((w - bw * k) / 2), t = p.data.top + Math.round((h - bh * k) / 2);
            place(box, new Rect(l, t, l + bw, t + bh));
            box.setScaleX(k); box.setScaleY(k);
        }
        place(screen, p.windows);
        if (over != null) place(over, p.windows);
        cursor.origin(p.windows);
        grid.rotation = p.rotation; grid.invalidate();
        screen.setPosition(p);
        box.removeCallbacks(check); box.postDelayed(check, 1500);
    }
    /** Si el equipo giro justo al reves, coloca las zonas segun como quedo de verdad. */
    private final Runnable check = new Runnable() { public void run() {
        if ((getWindowManager().getDefaultDisplay().getRotation() + 2) % 4 == position.rotation) apply(position.flipped());
    } };

    /** Reparto nuevo desde la PC. */
    public void zones(final String s) { runOnUiThread(new Runnable() { public void run() {
        String saved = prefs.getString("zonas", "");
        if (s.equals(saved) && prefs.getString("pantalla", "").equals(Position.width + "x" + Position.height)) return;
        if (!Position.zones(s)) return;
        prefs.edit().putString("zonas", s).putString("pantalla", Position.width + "x" + Position.height).apply();
        apply(Position.of(position.index));
    } }); }

    private static void place(View v, Rect r) {
        FrameLayout.LayoutParams l = new FrameLayout.LayoutParams(r.width(), r.height(), Gravity.TOP | Gravity.LEFT);
        l.leftMargin = r.left; l.topMargin = r.top;
        v.setLayoutParams(l);
    }

    /** Boton de Bluetooth: si se esta usando, lo apaga; si no, abre la lista. Mantenerlo la abre siempre. */
    public void headphones(boolean list) { if (!list && phones.blueInUse()) phones.power(false); else panel.show(dashboard.look()); }
    private void phonesChanged() {
        if (panel == null) return;
        dashboard.setBlue(phones.blueInUse() ? 2 : phones.on() ? 1 : 0);
        panel.refresh();
        String s = phones.state();
        if (!s.equals(sent)) link.text(31, sent = s);
    }
    private String sent = "";

    public void rotate() {
        move(position.next());
    }
    private void move(Position p) {
        prefs.edit().putInt("posicion", p.index).apply();
        apply(p);
        report();
    }
    public void styleChanged(int i) { prefs.edit().putInt("estilo", i).apply(); report(); }

    public void letterLimit(int v) { link.number(28, v); }

    /** Avisa a la PC del estilo, la posicion y el brillo actuales, para que su ventana este al dia. */
    private void report() {
        int b = android.provider.Settings.System.getInt(getContentResolver(), android.provider.Settings.System.SCREEN_BRIGHTNESS, 128);
        link.number(23, dashboard.style() << 24 | position.index << 16 | (brightness > 0 ? brightness : Math.max(1, b * 100 / 255)));
    }
    public void connected() { runOnUiThread(new Runnable() { public void run() { stayAwake(true); link.number(27, Position.width << 16 | Position.height); link.text(32, (android.os.Build.MANUFACTURER.equals("unknown") ? "" : android.os.Build.MANUFACTURER + " ") + android.os.Build.MODEL); report(); link.number(28, dashboard.letterLimit()); link.text(30, phones.name()); link.text(31, sent = phones.state()); } }); }

    public void order(final String name, final int v) {
        runOnUiThread(new Runnable() { public void run() {
            if (name.equals("estilo")) dashboard.setStyle(v);
            else if (name.equals("posicion")) { if (position.index != v) move(Position.of(v)); }
            else if (name.equals("pulso")) dashboard.setPulse(v != 0);
            else if (name.equals("letra")) { prefs.edit().putInt("letra", v).apply(); dashboard.setLetter(v); }
            else if (name.equals("medir")) dashboard.measure(v == 2 ? getExternalFilesDir(null) : null);
            else if (name.equals("brillo")) { brightness = v; light(); }
            else if (name.equals("inactividad")) prefs.edit().putInt("inactividad", v).apply();
            else if (name.equals("sonido")) phones.setSound(v != 0);
            else if (name.equals("modo")) phones.setMode(v);
            else if (name.equals("volumen")) phones.setVolume(true, v);
            else if (name.equals("cuadricula")) { grid.setVisibility(v != 0 ? View.VISIBLE : View.GONE); root(v != 0); }
            else if (name.equals("ganancia")) Audio.windows(v);
            else if (name.equals("probar")) phones.setForce(v != 0);
            else if (name.equals("bluetooth")) phones.power(v != 0);
            else if (name.equals("buscar")) phones.search();
            else if (name.equals("conectar")) phones.choose(v, true);
            else if (name.equals("desconectar")) phones.choose(v, false);
            else if (name.equals("volcable")) phones.setVolume(false, v);
            else if (name.equals("dormir")) sleep();
            else if (name.equals("oscuro")) { dark = v != 0; cover.setVisibility(dark ? View.VISIBLE : View.GONE); light(); }
        } });
    }
    /** Cada 4 s: corriente de la bateria en mA (negativa si se esta vaciando) y su nivel. */
    public void pulse() {
        android.os.BatteryManager m = (android.os.BatteryManager) getSystemService(BATTERY_SERVICE);
        int ma = m.getIntProperty(android.os.BatteryManager.BATTERY_PROPERTY_CURRENT_NOW) / 1000;
        boolean charging = m.getIntProperty(android.os.BatteryManager.BATTERY_PROPERTY_STATUS) == android.os.BatteryManager.BATTERY_STATUS_CHARGING;
        link.number(26, Math.max(0, Math.min(65535, ma + 32768)) << 16 | (charging ? 256 : 0) | m.getIntProperty(android.os.BatteryManager.BATTERY_PROPERTY_CAPACITY));
    }
    /** La cuadricula tapa tambien el video y el cursor, que van en capas aparte. */
    private void root(boolean covered) { screen.setVisibility(covered ? View.INVISIBLE : View.VISIBLE); if (over != null) over.setVisibility(screen.getVisibility()); }
    public void lost() { runOnUiThread(new Runnable() { public void run() { sleep(); } }); }

    /** La PC se apaga: vuelve al menu de inicio de la tablet y deja que la pantalla se apague por inactividad. */
    private void sleep() {
        stayAwake(false);
        phones.close(true);
        link.stop();
        // El menu de inicio propio de la tablet, sea cual sea.
        android.content.Intent i = new android.content.Intent(android.content.Intent.ACTION_MAIN).addCategory(android.content.Intent.CATEGORY_HOME);
        for (android.content.pm.ResolveInfo r : getPackageManager().queryIntentActivities(i, 0)) {
            if (r.activityInfo.packageName.equals(getPackageName()) || r.activityInfo.name.contains("FallbackHome")) continue;
            i.setClassName(r.activityInfo.packageName, r.activityInfo.name).addFlags(android.content.Intent.FLAG_ACTIVITY_NEW_TASK);
            try { startActivity(i); break; } catch (RuntimeException e) { }
        }
        finish();
    }
    private void stayAwake(boolean yes) {
        try {
            if (!yes) android.provider.Settings.System.putInt(getContentResolver(), android.provider.Settings.System.SCREEN_OFF_TIMEOUT, prefs.getInt("inactividad", 60) * 1000);
            android.provider.Settings.Global.putInt(getContentResolver(), android.provider.Settings.Global.STAY_ON_WHILE_PLUGGED_IN, yes ? 7 : 0);
        } catch (SecurityException e) { android.util.Log.i("MonitorTablet", "sin permiso de ajustes: " + e.getMessage()); }
    }
    private void light() {
        WindowManager.LayoutParams a = getWindow().getAttributes();
        a.screenBrightness = dark ? 0.01f : brightness > 0 ? brightness / 100f : -1;
        getWindow().setAttributes(a);
    }
    public void playPause() { link.playPause(); }
    /** Pruebas por USB: am start -n local.monitortablet/.MainActivity --es orden estilo --ei valor 3, o --es demo '{datos}' para capturas (vacio: vuelve a lo real). */
    @Override protected void onNewIntent(android.content.Intent i) {
        super.onNewIntent(i);
        if (i.hasExtra("orden")) order(i.getStringExtra("orden"), i.getIntExtra("valor", 0));
        if (i.hasExtra("demo")) dashboard.demo(i.getStringExtra("demo"));
    }

    private void hideBars() {
        getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY
                | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION
                | View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN
                | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
    }

    @Override public void onWindowFocusChanged(boolean f) { super.onWindowFocusChanged(f); if (f) hideBars(); }
    @Override protected void onResume() { super.onResume(); hideBars(); }
    @Override public void onBackPressed() { }
    @Override protected void onDestroy() { phones.close(false); link.stop(); super.onDestroy(); }
}
