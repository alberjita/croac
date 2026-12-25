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
        FrameLayout root = new FrameLayout(this);
        root.setBackgroundColor(Color.BLACK);
        dashboard = new Dashboard(this, this, prefs.getInt("estilo", 0));
        cursor = new CursorLayer();
        link = new Link(dashboard, cursor, this);
        screen = new ScreenView(this, link, cursor);
        root.addView(screen);
        root.addView(dashboard);
        phones = new Headphones(this, prefs, link, new Runnable() { public void run() { phonesChanged(); } });
        phones.names = new Headphones.Names() { public void name(String n) { link.text(30, n); } public void volume(boolean wire, int v) { link.number(25, (wire ? 1 : 0) << 16 | v); } };
        panel = new HeadphonesPanel(this, phones);
        root.addView(panel);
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
        place(dashboard, p.data);
        place(panel, p.data);
        place(screen, p.windows);
        screen.setPosition(p);
    }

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
        prefs.edit().putInt("posicion", p.ordinal()).apply();
        apply(p);
        report();
    }
    public void styleChanged(int i) { prefs.edit().putInt("estilo", i).apply(); report(); }

    /** Avisa a la PC del estilo, la posicion y el brillo actuales, para que su ventana este al dia. */
    private void report() {
        int b = android.provider.Settings.System.getInt(getContentResolver(), android.provider.Settings.System.SCREEN_BRIGHTNESS, 128);
        link.number(23, dashboard.style() << 24 | position.ordinal() << 16 | (brightness > 0 ? brightness : Math.max(1, b * 100 / 255)));
    }
    public void connected() { runOnUiThread(new Runnable() { public void run() { stayAwake(true); report(); link.text(30, phones.name()); link.text(31, sent = phones.state()); } }); }

    public void order(final String name, final int v) {
        runOnUiThread(new Runnable() { public void run() {
            if (name.equals("estilo")) dashboard.setStyle(v);
            else if (name.equals("posicion")) { if (position.ordinal() != v) move(Position.of(v)); }
            else if (name.equals("pulso")) dashboard.setPulse(v != 0);
            else if (name.equals("brillo")) { brightness = v; light(); }
            else if (name.equals("inactividad")) prefs.edit().putInt("inactividad", v).apply();
            else if (name.equals("sonido")) phones.setSound(v != 0);
            else if (name.equals("modo")) phones.setMode(v);
            else if (name.equals("volumen")) phones.setVolume(true, v);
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
    public void lost() { runOnUiThread(new Runnable() { public void run() { sleep(); } }); }

    /** La PC se apaga: vuelve al menu de inicio de la tablet y deja que la pantalla se apague por inactividad. */
    private void sleep() {
        stayAwake(false);
        phones.close(true);
        link.stop();
        android.content.Intent i = new android.content.Intent(android.content.Intent.ACTION_MAIN);
        i.setClassName("com.android.launcher3", "com.android.launcher3.uioverrides.QuickstepLauncher");
        i.addFlags(android.content.Intent.FLAG_ACTIVITY_NEW_TASK);
        try { startActivity(i); } catch (android.content.ActivityNotFoundException e) { }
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
