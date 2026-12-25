// Carga repetible para medir consumo: cubre el monitor de la tablet con una imagen que cambia entera. Uso: Carga x y ancho alto segundos cuadros
using System; using System.Drawing; using System.Windows.Forms; using System.Runtime.InteropServices; using System.Diagnostics; using System.Threading;
class Carga : Form {
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
  [DllImport("winmm.dll")] static extern int timeBeginPeriod(int m);
  protected override bool ShowWithoutActivation { get { return true; } }
  static void Main(string[] a) {
    SetProcessDpiAwarenessContext(new IntPtr(-4)); timeBeginPeriod(1); int x = int.Parse(a[0]), y = int.Parse(a[1]), w = int.Parse(a[2]), h = int.Parse(a[3]), fps = int.Parse(a[5]); double secs = double.Parse(a[4]);
    Bitmap b = new Bitmap(w * 2, h); Random r = new Random(3);
    using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(24, 40, 60)); for (int i = 0; i < 260; i++) { int s = r.Next(20, 160); using (Brush q = new SolidBrush(Color.FromArgb(160, r.Next(256), r.Next(256), r.Next(256)))) g.FillEllipse(q, r.Next(-40, w * 2), r.Next(-40, h), s, s); } }
    IntPtr hb = b.GetHbitmap(); Carga f = new Carga(); f.FormBorderStyle = FormBorderStyle.None; f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Show(); SetWindowPos(f.Handle, new IntPtr(-1), x, y, w, h, 0x50);
    IntPtr dc = GetDC(f.Handle), mem = CreateCompatibleDC(dc); SelectObject(mem, hb); Stopwatch t = Stopwatch.StartNew(); int n = 0;
    while (t.Elapsed.TotalSeconds < secs) { if (fps > 0 || n == 0) BitBlt(dc, 0, 0, w, h, mem, (n * 4) % w, 0, 0xCC0020); n++; Application.DoEvents(); double e = (double)n / Math.Max(1, fps) - t.Elapsed.TotalSeconds; if (fps == 0) Thread.Sleep(50); else if (e > 0) Thread.Sleep((int)(e * 1000)); }
  }
  [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d); [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
  [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint r);
}
