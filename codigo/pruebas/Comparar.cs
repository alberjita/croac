// Graba a la vez el sonido puro de los programas y el que sale del dispositivo de Windows. Uso: Comparar segundos puro.raw salida.raw
using System; using System.IO; using System.Runtime.InteropServices; using System.Threading;
namespace MonitorTablet {
  static class Program { public static void Log(string s) { Console.WriteLine("  " + s); } }
  static class Ajustes { public static bool Si(string k) { return false; } }
  static class Comparar {
    static byte[] F = { 1, 0, 2, 0, 0x80, 0xBB, 0, 0, 0, 0xEE, 2, 0, 4, 0, 16, 0, 0, 0 };
    static void Graba(IAudioClient a, string f, int s, string n) {
      int r = a.Initialize(0, 0x00020000 | 0x80000000 | 0x08000000, 2000000, 0, F, IntPtr.Zero); object x; Guid g = typeof(IAudioCaptureClient).GUID;
      int q = r < 0 ? r : a.GetService(ref g, out x); x = null; if (r < 0) { Console.WriteLine(n + " iniciar 0x" + r.ToString("X8")); return; }
      a.GetService(ref g, out x); IAudioCaptureClient k = (IAudioCaptureClient)x; a.Start(); double cero = 1e9; long fr = 0; int t = Environment.TickCount, sil = 0, blo = 0; uint last = 0;
      using (FileStream o = File.Create(f)) while (Environment.TickCount - t < s * 1000) { uint c, fl; IntPtr p; long a1, a2; Thread.Sleep(1);
        while (k.GetNextPacketSize(out c) >= 0 && c > 0) { k.GetBuffer(out p, out c, out fl, out a1, out a2); byte[] b = new byte[c * 4]; if ((fl & 2) == 0) Marshal.Copy(p, b, 0, b.Length); else sil++; k.ReleaseBuffer(c); o.Write(b, 0, b.Length); fr += c; cero = Math.Min(cero, System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency - fr / 48.0); blo++; last = c; } }
      a.Stop(); Console.WriteLine("{0}: {1} bloques de {2}, {3} de silencio, origen {4:0.0}", n, blo, last, sil, cero);
    }
    [MTAThread] static void Main(string[] z) {
      int e; IAudioClient l = Limpio.Abrir(out e); Console.WriteLine("captura pura: " + (l != null ? "ok" : "0x" + e.ToString("X8"))); if (l == null) return;
      IMMDevice d; ((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, 0, out d); object x; Guid g = typeof(IAudioClient).GUID; d.Activate(ref g, 23, IntPtr.Zero, out x); IAudioClient w = (IAudioClient)x; string id; d.GetId(out id); Console.WriteLine("salida: " + id);
      int s = int.Parse(z[0]); Thread t = new Thread(delegate() { Graba(l, z[1], s, "puro"); }); t.Start(); Graba(w, z[2], s, "salida"); t.Join();
    }
  }
}
