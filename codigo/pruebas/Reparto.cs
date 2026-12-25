// Comprueba el reparto automatico con varias pantallas y roturas. Uso: Reparto
using System; using System.Diagnostics;
namespace MonitorTablet {
  static class Program { public static void Log(string s) { } public static void Repartir() { } }
  static class Ajustes { public static bool Si(string k) { return true; } }
  static class Reparto {
    static void Uno(string n, int w, int h, Func<double, double, bool> rota, bool datos) {
      Zonas.Ancho = w; Zonas.Alto = h; int c = Zonas.Columnas, f = Zonas.Filas; bool[] r = new bool[c * f]; for (int y = 0; y < f; y++) for (int x = 0; x < c; x++) r[y * c + x] = rota((x + .5) / c, (y + .5) / f);
      Zona a, b; Stopwatch t = Stopwatch.StartNew(); bool ok = Zonas.Calcular(r, datos, out a, out b); t.Stop(); Zona p = Zonas.Pixeles(a, false), q = Zonas.Pixeles(b, true);
      Console.WriteLine("\n{0}, {1}x{2}: {3} Windows {4}x{5} en {6},{7}  datos {8}x{9} en {10},{11}  ({12} ms)", n, w, h, ok ? "" : "SIN SITIO", p.W, p.H, p.L, p.T, q.W, q.H, q.L, q.T, t.ElapsedMilliseconds);
      for (int y = 0; y < f; y++) { string s = "  "; for (int x = 0; x < c; x++) { bool W = a.Tiene(x, y), D = b.Tiene(x, y); if (r[y * c + x] && (W || D)) Console.WriteLine("ERROR: usa lo roto"); s += r[y * c + x] ? "x " : W ? "W " : D ? "d " : ". "; } Console.WriteLine(s); }
    }
    static void Main() {
      Uno("tu tablet", 800, 1280, delegate(double x, double y) { return x > .5 && y < .5; }, true); Uno("sana", 800, 1280, delegate { return false; }, true); Uno("sana sin datos", 800, 1280, delegate { return false; }, false);
      Uno("franja lateral", 1200, 2000, delegate(double x, double y) { return x > .87; }, true); Uno("mancha en el centro", 1200, 1920, delegate(double x, double y) { return Math.Abs(x - .5) < .13 && Math.Abs(y - .5) < .1; }, true);
      Uno("apaisada, esquina", 1280, 800, delegate(double x, double y) { return x < .3 && y > .6; }, true); Uno("telefono", 1080, 2340, delegate(double x, double y) { return y < .2; }, true); Uno("toda rota", 800, 1280, delegate { return true; }, true);
    }
  }
}
