// Dice como esta la salida predeterminada de Windows. Con 1 o 0 la silencia o la devuelve; con v0.40 pone la barra al 40 %.
using System; using System.Globalization; using System.Runtime.InteropServices;
namespace MonitorTablet {
  static class Program { public static void Log(string s) { Console.WriteLine(s); } public static void Order(string n, int v) { } }
  static class Estado { public static string Audifonos = ""; }
  static class Ajustes { public static bool Si(string k) { return false; } }
  static class Mudo { static void Main(string[] z) { IMMDevice d; ((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, 0, out d); object x; Guid g = typeof(IAudioEndpointVolume).GUID; d.Activate(ref g, 23, IntPtr.Zero, out x); IAudioEndpointVolume v = (IAudioEndpointVolume)x;
    if (z.Length > 0) { if (z[0][0] == 'v') v.E(float.Parse(z[0].Substring(1), CultureInfo.InvariantCulture), IntPtr.Zero); else v.SetMute(z[0] == "1", IntPtr.Zero); }
    bool m; float db, b; v.GetMute(out m); v.F(out db); v.G(out b); Console.WriteLine("PC en silencio: " + m + ", barra " + b.ToString("0.000", CultureInfo.InvariantCulture) + ", " + db.ToString("0.0", CultureInfo.InvariantCulture) + " dB"); } }
}
