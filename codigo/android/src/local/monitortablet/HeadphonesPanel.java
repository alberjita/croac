package local.monitortablet;

import android.content.Context;
import android.graphics.drawable.GradientDrawable;
import android.text.TextUtils;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

/** Lista de audifonos que se abre con el boton de Bluetooth. Ocupa solo la zona de datos. */
class HeadphonesPanel extends LinearLayout {
    private final Headphones hp;
    private final TextView state, search, power;
    private final LinearLayout list;
    private int ink, dim, accent;
    private String shown = "";

    HeadphonesPanel(Context c, Headphones x) {
        super(c);
        hp = x;
        setOrientation(VERTICAL); setBackgroundColor(0xFF0D0E10); setPadding(24, 14, 24, 20); setClickable(true); setVisibility(GONE);
        LinearLayout top = new LinearLayout(c); top.setGravity(Gravity.CENTER_VERTICAL);
        TextView title = text("Aud\u00edfonos", 30, 0xFFF4F4F2); title.setTypeface(Style.MEDIUM);
        top.addView(title, new LayoutParams(0, 62, 1));
        TextView close = text("\u2715", 28, 0xFFF4F4F2); close.setGravity(Gravity.CENTER); close.setContentDescription("Cerrar");
        close.setOnClickListener(new OnClickListener() { public void onClick(View v) { hide(); } });
        top.addView(close, new LayoutParams(66, 62));
        addView(top);
        state = text("", 19, 0); state.setGravity(Gravity.TOP); addView(state, new LayoutParams(-1, -2));
        ScrollView s = new ScrollView(c); s.setPadding(0, 12, 0, 12);
        list = new LinearLayout(c); list.setOrientation(VERTICAL); s.addView(list);
        addView(s, new LayoutParams(-1, 0, 1));
        LinearLayout foot = new LinearLayout(c);
        search = button(); power = button();
        search.setOnClickListener(new OnClickListener() { public void onClick(View v) { hp.search(); } });
        power.setOnClickListener(new OnClickListener() { public void onClick(View v) { if (hp.on()) hp.power(false); else hp.open(); } });
        foot.addView(search, new LayoutParams(0, 62, 1));
        LayoutParams l = new LayoutParams(0, 62, 1); l.leftMargin = 12; foot.addView(power, l);
        addView(foot);
    }

    private TextView text(String s, float size, int color) {
        TextView t = new TextView(getContext()); t.setText(s); t.setTextColor(color); t.setTextSize(TypedValue.COMPLEX_UNIT_PX, size);
        t.setGravity(Gravity.CENTER_VERTICAL); t.setIncludeFontPadding(false); return t;
    }
    private TextView button() { TextView t = text("", 20, 0xFFF4F4F2); t.setGravity(Gravity.CENTER); t.setTypeface(Style.MEDIUM); t.setBackground(box(0xFF26282D, 14)); return t; }
    private static GradientDrawable box(int color, float r) { GradientDrawable g = new GradientDrawable(); g.setColor(color); g.setCornerRadius(r); return g; }

    void show(Style s) { ink = 0xFFF4F4F2; dim = 0xFFA2A5AC; accent = s.accent; shown = "-"; setVisibility(VISIBLE); hp.open(); refresh(); }
    void hide() { setVisibility(GONE); }

    void refresh() {
        if (getVisibility() != VISIBLE) return;
        java.util.List<Headphones.Item> l = hp.items();
        boolean on = hp.on(), wait = hp.searching();
        state.setTextColor(hp.problem.isEmpty() ? dim : 0xFFFF8A6B);
        state.setText(!hp.problem.isEmpty() ? hp.problem : hp.switching() ? "Un momento\u2026" : !on ? "El Bluetooth est\u00e1 apagado." : hp.connected() ? "Suena la PC en " + hp.name() + "."
                : wait ? "Buscando. Pon los aud\u00edfonos en modo de emparejar." : l.isEmpty() ? "No encontr\u00e9 ninguno. Ponlos en modo de emparejar y busca otra vez." : "Toca los tuyos para conectarlos.");
        search.setText(wait ? "Buscando\u2026" : "Buscar"); search.setAlpha(on && !wait ? 1 : 0.45f); search.setEnabled(on && !wait);
        power.setText(on ? "Apagar" : "Encender"); power.setAlpha(hp.switching() ? 0.45f : 1); power.setEnabled(!hp.switching());
        StringBuilder k = new StringBuilder();      // solo se rehace si cambio algo: rehacerla bajo el dedo perderia el toque
        for (Headphones.Item i : l) k.append(i.dev).append(i.name).append(i.paired).append(i.connected).append(i.busy).append(i.connected ? hp.delay : 0);
        if (k.toString().equals(shown)) return;
        shown = k.toString();
        list.removeAllViews();
        for (final Headphones.Item i : l) {
            LinearLayout row = new LinearLayout(getContext()); row.setOrientation(VERTICAL); row.setGravity(Gravity.CENTER_VERTICAL); row.setPadding(18, 0, 18, 0);
            row.setBackground(box(i.connected ? 0xFF23291F : 0xFF191B1F, 14));
            TextView n = text(i.name, 22, ink); n.setSingleLine(true); n.setEllipsize(TextUtils.TruncateAt.END); row.addView(n);
            TextView d = text(i.connected ? "Conectado" + (hp.delay > 0 ? ", " + hp.delay + " ms" : "") : i.busy ? "Conectando\u2026" : i.paired ? "Toca para conectar" : "Nuevo, toca para emparejar", 18, i.connected ? accent : dim);
            d.setPadding(0, 6, 0, 0); row.addView(d);
            row.setOnClickListener(new OnClickListener() { public void onClick(View v) { hp.choose(i); } });
            LayoutParams p = new LayoutParams(-1, 78); p.bottomMargin = 10; list.addView(row, p);
        }
    }
}
