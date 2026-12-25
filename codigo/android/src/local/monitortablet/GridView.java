package local.monitortablet;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Rect;
import android.view.View;

/** Cuadricula numerada a pantalla completa: en la PC se marcan los numeros que no se ven bien. */
class GridView extends View {
    static final int SHORT = 8, LONG = 12;
    private static final int[] COLORS = {0xFFFFFFFF, 0xFFFFD166, 0xFF7FD8BE, 0xFF9CC9F5};
    private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
    int rotation;

    GridView(Context c) { super(c); setClickable(true); setVisibility(GONE); p.setTextAlign(Paint.Align.CENTER); p.setTypeface(Style.BLACK); }

    @Override protected void onDraw(Canvas c) {
        int w = Position.width, h = Position.height, cols = h >= w ? SHORT : LONG, rows = h >= w ? LONG : SHORT;
        for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++) {
            Rect r = Position.turn(new Rect(w * x / cols, h * y / rows, w * (x + 1) / cols, h * (y + 1) / rows), rotation);
            p.setColor(COLORS[(x + y * 3) % 4]); c.drawRect(r, p);
            p.setColor(0xFF101113); p.setTextSize(Math.min(r.width(), r.height()) * 0.42f);
            c.drawText("" + (y * cols + x + 1), r.exactCenterX(), r.exactCenterY() + p.getTextSize() * 0.36f, p);
        }
    }
}
