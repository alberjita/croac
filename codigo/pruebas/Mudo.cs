// Dice si la salida predeterminada de Windows esta en silencio. Con 1 o 0, la silencia o la devuelve.
using System; using System.Runtime.InteropServices;
namespace MonitorTablet {
  static class Program { public static void Log(string s) { Console.WriteLine(s); } }
  static class Ajustes { public static bool Si(string k) { return false; } }
  static class Mudo { static void Main(string[] z) { IMMDevice d; ((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, 0, out d); object x; Guid g = typeof(IAudioEndpointVolume).GUID; d.Activate(ref g, 23, IntPtr.Zero, out x); bool m; if (z.Length > 0) ((IAudioEndpointVolume)x).SetMute(z[0] == "1", IntPtr.Zero); ((IAudioEndpointVolume)x).GetMute(out m); Console.WriteLine("PC en silencio: " + m); } }
}
