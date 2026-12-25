// Anota cada cambio de monitores (cantidad, tamano, posicion, escala, area util) durante unos segundos. No captura imagenes.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Text; using System.Threading;
class Vigia {
  [StructLayout(LayoutKind.Sequential)] struct R { public int L, T, Rr, B; }
  [StructLayout(LayoutKind.Sequential)] struct MI { public int cb; public R m, w; public uint f; }
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct DM { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string n; public short v1, v2, size, extra; public int fields, X, Y, Or, Fx; public short c1, c2, c3, c4, c5; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string form; public short lp; public int bpp, W, H, fl, hz, i1, i2, i3, i4, i5, i6, i7, i8; }
  delegate bool P(IntPtr h, IntPtr d, IntPtr r, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr a, IntPtr b, P p, IntPtr l);
  [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr h, ref MI m);
  [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr h, int t, out uint x, out uint y);
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string d, int i, ref DM m);
  [DllImport("winmm.dll")] static extern int timeBeginPeriod(int m);
  static void Main(string[] a) {
    SetProcessDpiAwarenessContext(new IntPtr(-4)); timeBeginPeriod(1);
    if (a.Length > 1) { SortedDictionary<string, int> s = new SortedDictionary<string, int>(); DM m = new DM(); m.size = (short)Marshal.SizeOf(typeof(DM)); for (int i = 0; EnumDisplaySettings(a[1], i, ref m); i++) s[m.W + "x" + m.H + "@" + m.hz] = 1; Console.WriteLine("modos: " + string.Join(" ", new List<string>(s.Keys).ToArray())); }
    Stopwatch t = Stopwatch.StartNew(); string last = "";
    while (t.Elapsed.TotalSeconds < double.Parse(a[0])) {
      StringBuilder o = new StringBuilder();
      EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr h, IntPtr d, IntPtr r, IntPtr l) { MI m = new MI(); m.cb = Marshal.SizeOf(typeof(MI)); GetMonitorInfo(h, ref m); uint x, y; GetDpiForMonitor(h, 0, out x, out y); o.AppendFormat("[{0} {1},{2} {3}x{4} util {5}x{6} dpi {7}] ", (m.f & 1) != 0 ? "PRINCIPAL" : "tablet", m.m.L, m.m.T, m.m.Rr - m.m.L, m.m.B - m.m.T, m.w.Rr - m.w.L, m.w.B - m.w.T, x); return true; }, IntPtr.Zero);
      if (o.ToString() != last) { last = o.ToString(); Console.WriteLine("{0,6:0} ms {1}", t.Elapsed.TotalMilliseconds, last); }
      Thread.Sleep(1);
    }
  }
}
