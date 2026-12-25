// Mide cuanto pasa desde que Windows dibuja algo en el monitor virtual hasta que sale codificado de ffmpeg.
// Alterna dos imagenes de ruido: el cambio produce un cuadro mucho mas grande que los demas.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Threading; using System.Windows.Forms; using System.Runtime.InteropServices;
namespace MonitorTablet {
  class W : Form {
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("dwmapi.dll")] public static extern int DwmFlush();
    public Bitmap[] B = new Bitmap[2]; public int I;
    public W(int w, int h) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
      Random r = new Random(1); for (int k = 0; k < 2; k++) { B[k] = new Bitmap(w, h); using (Graphics g = Graphics.FromImage(B[k])) for (int i = 0; i < 2500; i++) using (Brush b = new SolidBrush(Color.FromArgb(r.Next(256), r.Next(256), r.Next(256)))) g.FillRectangle(b, r.Next(w), r.Next(h), 40, 40); } }
    protected override bool ShowWithoutActivation { get { return true; } }
    public void Flip() { I ^= 1; using (Graphics g = CreateGraphics()) g.DrawImageUnscaled(B[I], 0, 0); }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e) { e.Graphics.DrawImageUnscaled(B[I], 0, 0); }
  }
  static class Latencia {
    [STAThread] static void Main(string[] a) {
      W.SetProcessDpiAwarenessContext(new IntPtr(-4));
      Screens s = Screens.Find(); int ad, ou; s.Dxgi(out ad, out ou);
      Console.WriteLine("monitor {0} {1}x{2} salida {3}", s.Name, s.Width, s.Height, ou);
      W w = new W(s.Width, s.Height); w.Show(); W.SetWindowPos(w.Handle, new IntPtr(-1), s.X, s.Y, s.Width, s.Height, 0x50); Application.DoEvents();
      foreach (string line in File.ReadAllLines(a[0])) {
        if (line.Trim().Length == 0) continue;
        string[] q = line.Split(new[] { '|' }, 2);
        ProcessStartInfo i = new ProcessStartInfo(a[1], "-hide_banner -loglevel error " + q[1].Replace("{o}", ou.ToString()).Replace("{a}", ad.ToString()) + " -f flv -flvflags no_duration_filesize -flush_packets 1 pipe:1");
        i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true;
        bool own = q[1].Trim() == "propia"; Process p = own ? null : Process.Start(i); Stopwatch t = Stopwatch.StartNew(); long flip = 0; int n = 0; List<double> r = new List<double>(); object g = new object(); bool dead = false;
        new Thread(delegate() { try { Action<int> got = delegate(int z) { double now = t.Elapsed.TotalMilliseconds; lock (g) { n++; if (flip != 0 && z > (own ? 14000 : 40000)) { r.Add(now - flip / 1000.0); flip = 0; } } };
          if (own) Video.Run(s, ad, ou, a[1], Stream.Null, got, Console.WriteLine, delegate(Process x) { p = x; }, false); else Flv.Pump(p.StandardOutput.BaseStream, Stream.Null, got); } catch (Exception e) { if (own) Console.WriteLine(e.Message); dead = true; } }) { IsBackground = true }.Start();
        Thread.Sleep(1800); Random rnd = new Random(7); int n0 = n; double t0 = t.Elapsed.TotalMilliseconds;
        for (int k = 0; k < 22 && !dead; k++) { Thread.Sleep(480 + rnd.Next(40)); lock (g) flip = (long)(t.Elapsed.TotalMilliseconds * 1000); w.Flip(); Application.DoEvents(); }
        Thread.Sleep(200); double f = (n - n0) * 1000 / (t.Elapsed.TotalMilliseconds - t0);
        try { p.Kill(); } catch (InvalidOperationException) { }
        r.Sort(); if (r.Count == 0) Console.WriteLine("{0,-26} sin datos (fallo={1})", q[0], dead);
        else Console.WriteLine("{0,-26} mediana {1,5:0.0} ms  p90 {2,5:0.0}  ({3} muestras, {4:0} fps)", q[0], r[r.Count / 2], r[(int)(r.Count * 0.9)], r.Count, f);
      }
      w.Close();
    }
  }
}

