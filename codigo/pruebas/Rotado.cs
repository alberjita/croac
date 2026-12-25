// Prueba que metodos de captura aceptan el monitor virtual rotado.
using System; using System.Runtime.InteropServices; using System.Threading;
namespace MonitorTablet { static class Rotado {
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid g, out IntPtr f);
  [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr ad, int type, IntPtr sw, int flags, IntPtr lv, int n, int sdk, out IntPtr dev, out int l, out IntPtr ctx);
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OD { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; public int L, T, R, B, Att, Rot; public IntPtr Mon; }
  [StructLayout(LayoutKind.Sequential)] struct DD { public int W, H, Num, Den, Fmt, Scan, Scale, Rot, Sys; }
  delegate int EnumF(IntPtr t, int i, out IntPtr o); delegate int DescF(IntPtr t, out OD d); delegate void DDescF(IntPtr t, out DD d);
  delegate int DupF(IntPtr t, IntPtr dev, out IntPtr o); delegate int Dup1F(IntPtr t, IntPtr dev, int flags, int n, int[] f, out IntPtr o);
  static T Fn<T>(IntPtr o, int slot) where T : class { return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), slot * IntPtr.Size), typeof(T)); }
  static void Main() {
    SetProcessDpiAwarenessContext(new IntPtr(-4)); Guid g = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"), o1 = new Guid("00cddea8-939b-4b83-a340-a685226666cc"), o5 = new Guid("80a07424-ab52-42eb-833c-0c42fd282d98"); IntPtr f, a, o;
    CreateDXGIFactory1(ref g, out f);
    for (int i = 0; Fn<EnumF>(f, 7)(f, i, out a) >= 0; i++) for (int j = 0; Fn<EnumF>(a, 7)(a, j, out o) >= 0; j++) {
      OD d; Fn<DescF>(o, 7)(o, out d); Console.WriteLine("adaptador {0} salida {1} {2} ({3},{4})-({5},{6}) rot {7}", i, j, d.Name, d.L, d.T, d.R, d.B, d.Rot);
      if (d.L == 0 && d.T == 0) continue;
      foreach (int flags in new[] { 0x20, 0 }) { IntPtr dev, ctx, q, dup = IntPtr.Zero; int l;
        int h = D3D11CreateDevice(a, 0, IntPtr.Zero, flags, IntPtr.Zero, 0, 7, out dev, out l, out ctx);
        Marshal.QueryInterface(o, ref o1, out q); h = Fn<DupF>(q, 22)(q, dev, out dup); Show("DuplicateOutput flags " + flags, h, dup);
        if (Marshal.QueryInterface(o, ref o5, out q) >= 0) foreach (int[] fm in new[] { new[] { 87 }, new[] { 87, 28, 24, 10 } }) { dup = IntPtr.Zero; h = Fn<Dup1F>(q, 26)(q, dev, 0, fm.Length, fm, out dup); Show("DuplicateOutput1 formatos " + fm.Length, h, dup); }
      } } }
  static void Show(string n, int h, IntPtr dup) { string s = ""; if (h >= 0) { DD d; Fn<DDescF>(dup, 7)(dup, out d); s = " " + d.W + "x" + d.H + " rot " + d.Rot + " fmt " + d.Fmt; Marshal.Release(dup); } Console.WriteLine("   {0}: 0x{1:X8}{2}", n, h, s); }
} }
