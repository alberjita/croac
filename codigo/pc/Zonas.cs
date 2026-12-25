// Reparto de la pantalla reciclada: a partir de los cuadros marcados como rotos elige el mejor sitio para Windows y para los datos.
// Todo se guarda con la tablet en su postura natural; ella lo gira.
using System;
using System.Collections.Generic;
using System.IO;

namespace MonitorTablet
{
    /// Rectangulo medido en cuadros o en pixeles, segun donde se use.
    struct Zona
    {
        public int L, T, R, B;
        public Zona(int l, int t, int r, int b) { L = l; T = t; R = r; B = b; }
        public int W { get { return R - L; } } public int H { get { return B - T; } }
        public bool Vacia { get { return W <= 0 || H <= 0; } }
        public bool Toca(Zona o) { return L < o.R && o.L < R && T < o.B && o.T < B; }
        public bool Tiene(int x, int y) { return x >= L && x < R && y >= T && y < B; }
    }

    static class Zonas
    {
        public const int Corto = 8, Largo = 12;       // cuadros por lado
        public static int Ancho = 800, Alto = 1280;   // pantalla en su postura natural; la dice la tablet
        public static bool Conocida;
        static readonly string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "zonas.txt");
        static readonly object gate = new object();
        static bool[] roto = new bool[Corto * Largo];
        public static int Columnas { get { return Alto >= Ancho ? Corto : Largo; } }
        public static int Filas { get { return Alto >= Ancho ? Largo : Corto; } }

        static Zonas() { Leer(); }
        // Una linea por pantalla conocida, "800x1280=0011...": un cuadro por cifra, 1 si esta roto. La primera es la que se usa.
        static readonly List<string> lineas = new List<string>();
        static void Leer()
        {
            if (!File.Exists(file)) return;
            foreach (string l in File.ReadAllLines(file)) if (l.IndexOf('=') > 0) lineas.Add(l.Trim());
            if (lineas.Count > 0) Usar(lineas[0]);
        }
        static void Usar(string l)
        {
            string[] q = l.Split('='), t = q[0].Split('x'); int w, h;
            if (t.Length != 2 || !int.TryParse(t[0], out w) || !int.TryParse(t[1], out h) || w < 1 || h < 1) return;
            Ancho = w; Alto = h; Conocida = true; roto = new bool[Corto * Largo];
            for (int i = 0; i < roto.Length && i < q[1].Length; i++) roto[i] = q[1][i] == '1';
        }
        static void Guardar()
        {
            char[] c = new char[roto.Length]; for (int i = 0; i < c.Length; i++) c[i] = roto[i] ? '1' : '0';
            string k = Ancho + "x" + Alto + "="; lineas.RemoveAll(delegate(string l) { return l.StartsWith(k); }); lineas.Insert(0, k + new string(c));
            try { File.WriteAllLines(file, lineas.ToArray()); } catch (IOException e) { Program.Log("zonas: " + e.Message); }
        }
        public static bool[] Rotos() { lock (gate) return (bool[])roto.Clone(); }
        public static void Pon(bool[] r) { lock (gate) { roto = (bool[])r.Clone(); Guardar(); } Program.Repartir(); }

        /// La tablet dice cuanto mide. Cada pantalla recuerda sus propias marcas.
        public static void Pantalla(int w, int h)
        {
            lock (gate)
            {
                if (Conocida && w == Ancho && h == Alto) return;
                string k = w + "x" + h + "=", l = lineas.Find(delegate(string x) { return x.StartsWith(k); });
                Usar(l ?? k); Guardar();
            }
        }

        public static Zona Pixeles(Zona z, bool exacta)
        {
            Zona p = new Zona(z.L * Ancho / Columnas, z.T * Alto / Filas, z.R * Ancho / Columnas, z.B * Alto / Filas);
            if (exacta || z.Vacia) return p;
            // El video necesita medidas multiplo de 16: se recorta lo que sobre, nunca hacia lo roto.
            p.R = p.L + p.W / 16 * 16; p.B = p.T + p.H / 16 * 16; return p;
        }

        /// Prueba todos los rectangulos sanos y se queda con la mejor pareja. Falso si no queda sitio util.
        public static bool Calcular(bool[] r, bool datos, out Zona win, out Zona dat)
        {
            win = dat = new Zona(); int c = Columnas, f = Filas; double total = (double)Ancho * Alto;
            List<Zona> sanas = new List<Zona>(); List<double> vw = new List<double>(), vd = new List<double>();
            for (int l = 0; l < c; l++) for (int t = 0; t < f; t++)
                for (int R = l + 1, tope = f; R <= c; R++)
                {
                    int b = t; while (b < tope && !r[b * c + R - 1]) b++;      // hasta donde baja sana esta columna
                    tope = b; if (tope == t) break;
                    for (int B = t + 1; B <= tope; B++)
                    {
                        Zona z = new Zona(l, t, R, B), p = Pixeles(z, false); double w = p.W, h = p.H, lado = Math.Max(w, h) / Math.Max(1, Math.Min(w, h));
                        sanas.Add(z);
                        // Windows: cuanta mas superficie, mejor, pero las tiras muy largas sirven de poco. En empate, apaisada y abajo.
                        vw.Add(Math.Min(w, h) < 320 ? -1 : w * h * (lado <= 1.8 ? 1 : 1.8 / lado) * (w >= h ? 1.002 : 1) + t * total * 2e-4);
                        // Datos: cuenta lo que ocupa el panel (400x640 o 640x400) una vez ajustado. Menos de un 12 % no se leeria.
                        Zona q = Pixeles(z, true); double k = Math.Max(Math.Min(q.W / 400.0, q.H / 640.0), Math.Min(q.W / 640.0, q.H / 400.0)), a = k * k * 256000;
                        vd.Add(a < total * 0.12 ? -1 : a * 0.8 - q.W * (double)q.H * 0.002 - t * total * 2e-4);
                    }
                }
            double best = -1; int bw = -1, bd = -1;
            for (int i = 0; i < sanas.Count; i++)
            {
                if (vw[i] < 0) continue;
                if (!datos) { if (vw[i] > best) { best = vw[i]; bw = i; } continue; }
                for (int j = 0; j < sanas.Count; j++) if (vd[j] >= 0 && vw[i] + vd[j] > best && !sanas[i].Toca(sanas[j])) { best = vw[i] + vd[j]; bw = i; bd = j; }
            }
            if (bw < 0) return datos && Calcular(r, false, out win, out dat);      // no caben los dos: manda Windows
            win = sanas[bw]; if (bd >= 0) dat = sanas[bd];
            return true;
        }

        /// Lo que se le manda a la tablet: Windows y datos, en pixeles.
        public static string Orden()
        {
            Zona w, d; lock (gate) if (!Calcular(roto, Ajustes.Si("panel"), out w, out d)) return null;
            w = Pixeles(w, false); d = d.Vacia ? new Zona() : Pixeles(d, true);
            return string.Format("Z {0} {1} {2} {3} {4} {5} {6} {7}", w.L, w.T, w.R, w.B, d.L, d.T, d.R, d.B);
        }

        /// De la postura natural a la que tiene la tablet girada, en partes de 0 a 1. giro: 0 natural, 1 y 3 de lado, 2 de cabeza.
        public static double[] Girar(Zona z, int giro)
        {
            double w = Columnas, h = Filas, l = z.L / w, t = z.T / h, r = z.R / w, b = z.B / h;
            return giro == 1 ? new[] { 1 - b, l, 1 - t, r } : giro == 2 ? new[] { 1 - r, 1 - b, 1 - l, 1 - t } : giro == 3 ? new[] { t, 1 - r, b, 1 - l } : new[] { l, t, r, b };
        }
    }
}
