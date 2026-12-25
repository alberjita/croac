package local.monitortablet;

import android.app.Activity;
import android.bluetooth.BluetoothA2dp;
import android.bluetooth.BluetoothAdapter;
import android.bluetooth.BluetoothClass;
import android.bluetooth.BluetoothDevice;
import android.bluetooth.BluetoothProfile;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.SharedPreferences;
import android.media.AudioDeviceCallback;
import android.media.AudioDeviceInfo;
import android.media.AudioManager;
import android.os.Handler;
import android.os.Looper;
import android.provider.Settings;
import android.util.Log;
import java.util.ArrayList;
import java.util.List;

/** Bluetooth de la tablet: enciende, busca, empareja y conecta audifonos, y arranca el sonido de la PC mientras los haya. */
class Headphones {
    static final int BEST = 0, FAST = 1, CALL = 2;
    static class Item { BluetoothDevice dev; String name; boolean paired, connected, busy; }
    private final Activity act;
    private final SharedPreferences prefs;
    private final Runnable changed;
    private final Handler h = new Handler(Looper.getMainLooper());
    private final BluetoothAdapter bt = BluetoothAdapter.getDefaultAdapter();
    private final AudioManager am;
    private final Audio audio;
    private final List<BluetoothDevice> found = new ArrayList<BluetoothDevice>();
    private BluetoothA2dp a2dp;
    private BluetoothDevice busy;
    private boolean located, closed, sound = true, force, linked;
    private int mode;
    private String playing = "";
    int delay = -1;
    String problem = "";

    Headphones(Activity a, SharedPreferences p, final Link link, Runnable c) {
        act = a; prefs = p; changed = c;
        am = (AudioManager) a.getSystemService(Context.AUDIO_SERVICE);
        mode = p.getInt("audio", FAST);
        audio = new Audio(am, new Audio.Report() { public void delay(final int ms, int cuts) {
            link.number(24, Math.max(0, ms) << 16 | Math.min(65535, cuts));
            if (ms != delay) { delay = ms; h.post(changed); }
        } });
        IntentFilter f = new IntentFilter();
        for (String s : new String[] {BluetoothAdapter.ACTION_STATE_CHANGED, BluetoothAdapter.ACTION_DISCOVERY_STARTED, BluetoothAdapter.ACTION_DISCOVERY_FINISHED, BluetoothDevice.ACTION_FOUND,
                BluetoothDevice.ACTION_NAME_CHANGED, BluetoothDevice.ACTION_BOND_STATE_CHANGED, BluetoothA2dp.ACTION_CONNECTION_STATE_CHANGED, AudioManager.ACTION_SCO_AUDIO_STATE_UPDATED, VOLUME, "android.bluetooth.device.action.BATTERY_LEVEL_CHANGED"}) f.addAction(s);
        act.registerReceiver(rx, f);
        am.registerAudioDeviceCallback(outs, h);
        profile();
        if (bt != null && prefs.getBoolean("bt", false) && !bt.isEnabled()) bt.enable();
    }

    // ---- estado
    boolean on() { return bt != null && bt.isEnabled(); }
    boolean switching() { return bt != null && (bt.getState() == BluetoothAdapter.STATE_TURNING_ON || bt.getState() == BluetoothAdapter.STATE_TURNING_OFF); }
    boolean searching() { return on() && bt.isDiscovering(); }
    boolean blueInUse() { return on() && !connectedDevices().isEmpty(); }
    boolean connected() { return !playing.isEmpty(); }
    String name() { return playing; }

    List<Item> items() {
        List<Item> l = new ArrayList<Item>();
        if (!on()) return l;
        List<BluetoothDevice> c = connectedDevices();
        for (BluetoothDevice d : bt.getBondedDevices()) if (sounds(d)) l.add(item(d, true, c.contains(d)));
        for (int named = 1; named >= 0; named--)      // los que aun no dicen su nombre, al final
            for (BluetoothDevice d : found) if (d.getBondState() != BluetoothDevice.BOND_BONDED && (d.getName() != null) == (named == 1)) l.add(item(d, false, false));
        return l;
    }
    private Item item(BluetoothDevice d, boolean paired, boolean con) {
        Item i = new Item(); i.dev = d; i.name = d.getName() == null ? "Sin nombre (" + d.getAddress().substring(12) + ")" : d.getName(); i.paired = paired; i.connected = con; i.busy = !con && d.equals(busy); return i;
    }
    private static boolean sounds(BluetoothDevice d) { BluetoothClass k = d.getBluetoothClass(); int t = k == null ? 0 : k.getDeviceClass();
        return k != null && k.getMajorDeviceClass() == BluetoothClass.Device.Major.AUDIO_VIDEO && t != BluetoothClass.Device.AUDIO_VIDEO_VIDEO_DISPLAY_AND_LOUDSPEAKER   // ni teles ni decodificadores
                && t != BluetoothClass.Device.AUDIO_VIDEO_VIDEO_MONITOR && t != BluetoothClass.Device.AUDIO_VIDEO_SET_TOP_BOX; }
    private List<BluetoothDevice> connectedDevices() { return a2dp == null ? new ArrayList<BluetoothDevice>() : a2dp.getConnectedDevices(); }

    /** Para la ventana de Croac. Primera linea: encendido, cambiando, buscando, problema. Las demas: clave, conectado, conectando, emparejado, bateria, nombre. */
    String state() {
        StringBuilder s = new StringBuilder().append(on() ? 1 : 0).append('\t').append(switching() ? 1 : 0).append('\t').append(searching() ? 1 : 0).append('\t').append(problem);
        for (Item i : items()) {
            int p = -1;
            if (i.connected) try { p = i.dev.getBatteryLevel(); } catch (Throwable e) { }      // metodo no publico
            s.append('\n').append(i.dev.getAddress().hashCode()).append('\t').append(i.connected ? 1 : 0).append('\t').append(i.busy ? 1 : 0).append('\t').append(i.paired ? 1 : 0).append('\t').append(p).append('\t').append(i.name.replace('\t', ' ').replace('\n', ' '));
        }
        return s.toString();
    }

    // ---- acciones del panel
    /** Desde la PC: conecta o desconecta el que tenga esa clave. */
    void choose(int key, boolean yes) {
        for (Item i : items()) if (i.dev.getAddress().hashCode() == key) {
            if (yes) choose(i);
            else try { if (a2dp != null) Log.i("CroacSonido", "desconectar: " + a2dp.disconnect(i.dev)); }
            catch (Throwable e) { Log.i("CroacSonido", "desconectar: " + e); problem = "Android no deja desconectarlos. Apaga el Bluetooth."; changed.run(); }
            return;
        }
    }
    void power(boolean yes) {
        if (bt == null) return;
        problem = "";
        prefs.edit().putBoolean("bt", yes).apply();
        if (yes) bt.enable(); else { found.clear(); bt.disable(); }
        changed.run();
    }
    /** Android solo deja buscar con la ubicacion encendida: se enciende mientras busca y luego vuelve a como estaba. */
    void search() {
        if (!on()) return;
        problem = ""; found.clear();
        try {
            if (!located && Settings.Secure.getInt(act.getContentResolver(), Settings.Secure.LOCATION_MODE, 0) == 0) { Settings.Secure.putInt(act.getContentResolver(), Settings.Secure.LOCATION_MODE, 3); located = true; }
        } catch (SecurityException e) { Log.i("CroacSonido", "ubicacion: " + e.getMessage()); }
        h.postDelayed(new Runnable() { public void run() {
            if (closed || !on()) return;
            if (!bt.startDiscovery()) { problem = "No se pudo buscar"; unlocate(); }
            changed.run();
        } }, located ? 600 : 0);
    }
    private void unlocate() {
        if (!located) return;
        located = false;
        try { Settings.Secure.putInt(act.getContentResolver(), Settings.Secure.LOCATION_MODE, 0); } catch (SecurityException e) { }
    }
    void choose(Item i) {
        if (i.connected || busy != null) return;
        problem = ""; bt.cancelDiscovery(); busy = i.dev;
        if (i.paired) join(i.dev); else if (!i.dev.createBond()) { busy = null; problem = "No se pudo emparejar"; }
        h.removeCallbacks(late); h.postDelayed(late, 25000);
        changed.run();
    }
    private final Runnable late = new Runnable() { public void run() { if (busy != null) { busy = null; problem = "No respondi\u00f3. Revisa que est\u00e9 encendido y cerca."; changed.run(); } } };
    private void join(BluetoothDevice d) {
        try { if (a2dp != null) Log.i("CroacSonido", "conectar: " + a2dp.connect(d)); }
        catch (Throwable e) { Log.i("CroacSonido", "conectar: " + e); }   // si Android no lo permite, lo conecta el sistema al encender los audifonos
    }

    // ---- avisos de Android
    private void profile() {
        if (bt != null) bt.getProfileProxy(act.getApplicationContext(), new BluetoothProfile.ServiceListener() {
            public void onServiceConnected(int p, BluetoothProfile x) { if (closed) { bt.closeProfileProxy(p, x); return; } a2dp = (BluetoothA2dp) x; codec(); update(); }
            public void onServiceDisconnected(int p) { a2dp = null; changed.run(); }
        }, BluetoothProfile.A2DP);
    }
    private final BroadcastReceiver rx = new BroadcastReceiver() { public void onReceive(Context c, Intent i) {
        String a = i.getAction(); final BluetoothDevice d = i.getParcelableExtra(BluetoothDevice.EXTRA_DEVICE);
        if (VOLUME.equals(a)) { if (i.getIntExtra("android.media.EXTRA_VOLUME_STREAM_TYPE", -1) == AudioManager.STREAM_MUSIC) heard(); return; }
        if (BluetoothDevice.ACTION_FOUND.equals(a)) { if (d != null && sounds(d) && !found.contains(d)) found.add(d); }
        else if (BluetoothAdapter.ACTION_DISCOVERY_FINISHED.equals(a)) unlocate();
        else if (BluetoothAdapter.ACTION_STATE_CHANGED.equals(a)) { if (bt.getState() == BluetoothAdapter.STATE_ON && wantSearch) { wantSearch = false; if (bt.getBondedDevices().isEmpty()) search(); } }
        else if (BluetoothDevice.ACTION_BOND_STATE_CHANGED.equals(a) && d != null && d.equals(busy)) {
            int s = i.getIntExtra(BluetoothDevice.EXTRA_BOND_STATE, 0);
            if (s == BluetoothDevice.BOND_BONDED) h.postDelayed(new Runnable() { public void run() { if (d.equals(busy)) join(d); } }, 1500);
            else if (s == BluetoothDevice.BOND_NONE) { busy = null; problem = "No se pudo emparejar"; }
        } else if (BluetoothA2dp.ACTION_CONNECTION_STATE_CHANGED.equals(a) && i.getIntExtra(BluetoothProfile.EXTRA_STATE, 0) == BluetoothProfile.STATE_CONNECTED) { busy = null; problem = ""; codec(); }
        else if (AudioManager.ACTION_SCO_AUDIO_STATE_UPDATED.equals(a)) Log.i("CroacSonido", "canal de llamada: " + i.getIntExtra(AudioManager.EXTRA_SCO_AUDIO_STATE, -1));
        changed.run();
    } };
    private boolean wantSearch;
    void open() { if (!on()) { wantSearch = true; power(true); } else if (items().isEmpty() && !searching()) search(); }

    private final AudioDeviceCallback outs = new AudioDeviceCallback() {
        @Override public void onAudioDevicesAdded(AudioDeviceInfo[] x) { update(); }
        @Override public void onAudioDevicesRemoved(AudioDeviceInfo[] x) { update(); }
    };

    /** Arranca, cambia o para el sonido segun haya audifonos (Bluetooth o de cable). */
    private void update() {
        if (closed) return;
        String n = ""; boolean blue = false;
        for (AudioDeviceInfo d : am.getDevices(AudioManager.GET_DEVICES_OUTPUTS)) {
            int t = d.getType();
            if (t == AudioDeviceInfo.TYPE_BLUETOOTH_A2DP) { n = d.getProductName().toString(); blue = true; break; }
            if (t == AudioDeviceInfo.TYPE_WIRED_HEADPHONES || t == AudioDeviceInfo.TYPE_WIRED_HEADSET || t == AudioDeviceInfo.TYPE_USB_HEADSET) n = "Aud\u00edfonos de cable";
        }
        if (n.isEmpty() && force) n = "Prueba";
        String key = sound ? n + (blue ? mode == CALL ? 2 : 1 : 0) : "";
        playing = n; wire = !blue;
        if (!key.equals(last)) {
            boolean call = blue && mode == CALL && sound;
            if (call != linked) {
                linked = call;
                am.setMode(call ? AudioManager.MODE_IN_COMMUNICATION : AudioManager.MODE_NORMAL);
                if (call) am.startBluetoothSco(); else am.stopBluetoothSco();
                am.setBluetoothScoOn(call);
            }
            last = key;
            if (key.isEmpty() || n.isEmpty()) { audio.stop(); delay = -1; } else audio.start(blue, call, blue && !call ? rate() : Audio.RATE);
            Log.i("CroacSonido", "salida: " + (key.isEmpty() ? "ninguna" : key) + (blue ? ", " + rate() + " Hz" : ""));
            link(n);
            h.removeCallbacks(volume); h.postDelayed(volume, 400);     // cuando Android ya cambio de salida
        }
        changed.run();
    }
    private String last = "";
    interface Names { void name(String n); void volume(boolean wire, int v); }
    Names names;
    private void link(String n) { if (names != null) names.name(n); }

    /** SBC guarda menos sonido por adelantado que LDAC o AAC; en "mejor sonido" se deja elegir a los audifonos. */
    private void codec() {
        try { for (BluetoothDevice d : connectedDevices()) if (mode == BEST) a2dp.enableOptionalCodecs(d); else a2dp.disableOptionalCodecs(d); }
        catch (Throwable e) { Log.i("CroacSonido", "codec: " + e); }
    }

    /** Frecuencia que negociaron los audifonos. */
    private int rate() {
        try {
            for (BluetoothDevice d : connectedDevices()) { int r = a2dp.getCodecStatus(d).getCodecConfig().getSampleRate(); return r == 2 /* SAMPLE_RATE_48000 */ ? 48000 : 44100; }
        } catch (Throwable e) { Log.i("CroacSonido", "frecuencia: " + e); }
        return 44100;
    }

    // ---- ajustes que llegan de la PC
    void setSound(boolean v) { sound = v; update(); }
    void setForce(boolean v) { force = v; update(); }
    void setMode(int m) { if (m == mode) return; mode = m; prefs.edit().putInt("audio", m).apply(); codec(); update(); }
    private int volBlue = -1, volWire = -1;
    /** Cada tipo de audifonos tiene su volumen: el que va bien por Bluetooth puede ser demasiado por cable. */
    void setVolume(boolean blue, int v) { if (blue) volBlue = v; else volWire = v; volume.run(); }
    private static final String VOLUME = "android.media.VOLUME_CHANGED_ACTION";
    private long mine;
    private int step(int v) { return Math.round(v * am.getStreamMaxVolume(AudioManager.STREAM_MUSIC) / 100f); }
    /** Alguien cambio el volumen fuera de Croac: los botones de la tablet o los propios audifonos. Se avisa a la PC. */
    private void heard() {
        int now = am.getStreamVolume(AudioManager.STREAM_MUSIC), was = step(wire ? volWire : volBlue);
        if (playing.isEmpty() || force || linked || volBlue < 0 || now == was || android.os.SystemClock.elapsedRealtime() - mine < 1500) return;
        if (wire && now == step(67) && was > now + 1) return;       // no fue nadie: Android bajo el volumen alto por su cuenta
        int v = Math.round(now * 100f / am.getStreamMaxVolume(AudioManager.STREAM_MUSIC));
        if (wire) volWire = v; else volBlue = v;
        if (names != null) names.volume(wire, v);
    }
    private final Runnable volume = new Runnable() { public void run() {
        int v = playing.isEmpty() || force ? -1 : wire ? volWire : volBlue;
        if (v < 0) return;
        if (linked) {        // canal de llamadas: tiene su propio volumen
            for (int s : new int[] {AudioManager.STREAM_VOICE_CALL, 6 /* STREAM_BLUETOOTH_SCO */}) try { am.setStreamVolume(s, Math.max(1, Math.round(v * am.getStreamMaxVolume(s) / 100f)), 0); } catch (RuntimeException e) { Log.i("CroacSonido", "volumen: " + e); }
            return;
        }
        if (am.getStreamVolume(AudioManager.STREAM_MUSIC) == step(v)) return;
        mine = android.os.SystemClock.elapsedRealtime();
        am.setStreamVolume(AudioManager.STREAM_MUSIC, step(v), 0);
        // Por cable, Android no pasa de dos tercios sin que se acepte su aviso de volumen alto: que se vea.
        if (wire && am.getStreamVolume(AudioManager.STREAM_MUSIC) < step(v)) am.setStreamVolume(AudioManager.STREAM_MUSIC, step(v), AudioManager.FLAG_SHOW_UI);
    } };
    private boolean wire;

    /** off: la PC se apago; suelta los audifonos para que tambien puedan apagarse. */
    void close(boolean off) {
        if (closed) return;
        closed = true; audio.stop(); unlocate();
        if (linked) { am.stopBluetoothSco(); am.setMode(AudioManager.MODE_NORMAL); }
        act.unregisterReceiver(rx); am.unregisterAudioDeviceCallback(outs);
        if (bt != null) { bt.cancelDiscovery(); if (a2dp != null) bt.closeProfileProxy(BluetoothProfile.A2DP, a2dp); if (off && bt.isEnabled()) bt.disable(); }
    }
}
