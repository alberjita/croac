// Anima una ventana en el monitor de la tablet y mueve el cursor sobre ella; al final lo devuelve a su sitio.
using System; using System.Drawing; using System.Windows.Forms; using System.Runtime.InteropServices; using System.Diagnostics; using System.Threading;
class Mover : Form {
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
  [DllImport("winmm.dll")] static extern int timeBeginPeriod(int m);
  protected override bool ShowWithoutActivation { get { return true; } }
  static void Main(string[] a) {
    SetProcessDpiAwarenessContext(new IntPtr(-4)); timeBeginPeriod(1);
    int x = int.Parse(a[0]), y = int.Parse(a[1]), w = int.Parse(a[2]), h = int.Parse(a[3]); double secs = double.Parse(a[4]); bool cur = a[5] == "1";
    Mover f = new Mover(); f.FormBorderStyle = FormBorderStyle.None; f.ShowInTaskbar = false; f.BackColor = Color.White; f.DoubleBuffered = true; f.StartPosition = FormStartPosition.Manual;
    f.Show(); SetWindowPos(f.Handle, new IntPtr(-1), x, y, w, h, 0x50); Point old = Cursor.Position; Stopwatch t = Stopwatch.StartNew(); int n = 0;
    while (t.Elapsed.TotalSeconds < secs) { double s = t.Elapsed.TotalSeconds; int bx = (int)((Math.Sin(s * 3) + 1) / 2 * (w - 90));
      using (Graphics g = f.CreateGraphics()) { g.FillRectangle(Brushes.White, 0, 60, w, 90); g.FillRectangle(Brushes.OrangeRed, bx, 60, 90, 90); g.FillRectangle(new SolidBrush(Color.FromArgb(n * 37 % 255, n * 91 % 255, 90)), 0, h - 120, w, 120); }
      if (cur) { SetCursorPos(x + 45 + bx, y + 300); if (n < 40) mouse_event(1, 1, 0, 0, UIntPtr.Zero); } n++; Application.DoEvents(); Thread.Sleep(5); }
    if (cur) { SetCursorPos(x + 300, y + 300); f.Refresh(); Thread.Sleep(1800); SetCursorPos(old.X, old.Y); }
    Console.WriteLine("dibujados " + (int)(n / secs) + " por segundo"); }
}
