// Dibuja una cruz magenta en el monitor de la tablet, pone encima la punta del cursor y espera; despues lo devuelve a su sitio.
// Uso: Punteria x y ancho alto fraccionX fraccionY segundos
using System; using System.Drawing; using System.Globalization; using System.Windows.Forms; using System.Runtime.InteropServices; using System.Diagnostics; using System.Threading;
class Punteria : Form {
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c); [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
  protected override bool ShowWithoutActivation { get { return true; } }
  static void Main(string[] a) {
    SetProcessDpiAwarenessContext(new IntPtr(-4)); int x = int.Parse(a[0]), y = int.Parse(a[1]), w = int.Parse(a[2]), h = int.Parse(a[3]);
    int px = (int)(w * double.Parse(a[4], CultureInfo.InvariantCulture)), py = (int)(h * double.Parse(a[5], CultureInfo.InvariantCulture)); double s = double.Parse(a[6], CultureInfo.InvariantCulture);
    Punteria f = new Punteria(); f.FormBorderStyle = FormBorderStyle.None; f.ShowInTaskbar = false; f.BackColor = Color.FromArgb(90, 90, 90); f.StartPosition = FormStartPosition.Manual; f.Cursor = Cursors.Arrow;
    f.Paint += delegate(object o, PaintEventArgs e) { using (Pen p = new Pen(Color.Magenta, 1)) { e.Graphics.DrawLine(p, px - 40, py, px + 40, py); e.Graphics.DrawLine(p, px, py - 40, px, py + 40); } };
    f.Show(); SetWindowPos(f.Handle, new IntPtr(-1), x, y, w, h, 0x50); Point antes = Cursor.Position; Stopwatch t = Stopwatch.StartNew();
    while (t.Elapsed.TotalSeconds < s) { SetCursorPos(x + px, y + py); Application.DoEvents(); Thread.Sleep(15); }
    SetCursorPos(antes.X, antes.Y);
  }
}
