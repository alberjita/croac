// Toca a bajo volumen tonos solo en el canal izquierdo y mira que llega a la captura: respuesta, distorsion y mezcla entre canales.
using System; using System.IO; using System.Media; using System.Threading;
namespace MonitorTablet {
  static class Program { public static void Log(string s) { Console.WriteLine("  " + s); } }
  static class Ajustes { public static bool Si(string k) { return false; } }
  static class Calidad {
    static void Main() {
      double[] f = { 60, 150, 400, 1000, 2500, 5000, 8000, 12000, 15000, 18000 }; int n = 48000 * 5; double amp = 32767 * 0.002;   // -54 dB cada uno
      MemoryStream cap = new MemoryStream(); bool fin = false;
      Thread t = new Thread(delegate() { try { Sonido.Capturar(cap, delegate { return !fin; }); } catch (Exception e) { Console.WriteLine(e.Message); } }); t.Start();
      Thread.Sleep(900); int antes = Pico(cap); Console.WriteLine("pico de lo que ya sonaba: " + antes);
      if (antes < 30) {
        MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m);
        w.Write(0x46464952); w.Write(36 + n * 4); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(48000); w.Write(192000); w.Write((short)4); w.Write((short)16); w.Write(0x61746164); w.Write(n * 4);
        for (int i = 0; i < n; i++) { double v = 0; foreach (double x in f) v += Math.Sin(2 * Math.PI * x * i / 48000); w.Write((short)Math.Round(amp * v)); w.Write((short)0); }
        m.Position = 0; new SoundPlayer(m).PlaySync();
      }
      fin = true; t.Join(2000); byte[] b = cap.ToArray(); int k = 48000 * 2, o = b.Length / 4 - k - 48000; if (antes >= 30 || o < 0) return;
      foreach (double x in f) Console.WriteLine("{0,6} Hz  izq {1,6:0.0} dB  der {2,6:0.0} dB", x, Db(b, o, k, 0, x, amp), Db(b, o, k, 1, x, amp));
      foreach (double x in new double[] { 120, 800, 2000, 3000, 7000, 10000 }) Console.WriteLine("{0,6} Hz (no tocado) izq {1,6:0.0} dB", x, Db(b, o, k, 0, x, amp));
    }
    static int Pico(MemoryStream s) { byte[] b = s.ToArray(); int p = 0; for (int i = 0; i + 1 < b.Length; i += 2) p = Math.Max(p, Math.Abs((int)BitConverter.ToInt16(b, i))); return p; }
    static double Db(byte[] b, int o, int k, int c, double f, double amp) { double a = 0, d = 0; for (int i = 0; i < k; i++) { double v = BitConverter.ToInt16(b, (o + i) * 4 + c * 2) * (1 - Math.Cos(2 * Math.PI * i / k)), q = 2 * Math.PI * f * i / 48000; a += v * Math.Cos(q); d += v * Math.Sin(q); } return 20 * Math.Log10(Math.Max(1e-9, 2 * Math.Sqrt(a * a + d * d) / k / amp)); }
  }
}
