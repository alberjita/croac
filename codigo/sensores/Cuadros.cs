// Cuadros por segundo a partir de lo que escribe PresentMon.
// PresentMon entrega los cuadros a tandas: contar los que llegan en cada segundo da saltos de 40 a 130 con un juego a 65.
// Por eso se usa la hora en que el programa presento cada cuadro, no la hora en que llega el aviso.
using System;
using System.Collections.Generic;
using System.Globalization;

class Cuadros
{
    class Cadena { public string Exe; public readonly Queue<double> T = new Queue<double>(); public double Ultimo; }

    readonly object gate = new object();
    readonly Dictionary<string, Cadena> cadenas = new Dictionary<string, Cadena>();
    int app = -1, pid, chain, time; double ultimo; DateTime llegada;

    /// PresentMon empieza de nuevo: su reloj vuelve a cero.
    public void Vaciar() { lock (gate) { cadenas.Clear(); app = -1; ultimo = 0; } }

    public void Linea(string s, DateTime ahora)
    {
        string[] c = s.Split(',');
        lock (gate)
        {
            if (app < 0)
            {
                int a = Array.IndexOf(c, "Application"); pid = Array.IndexOf(c, "ProcessID"); chain = Array.IndexOf(c, "SwapChainAddress"); time = Array.IndexOf(c, "TimeInSeconds");
                if (a >= 0 && pid >= 0 && chain >= 0 && time >= 0) app = a;
                return;
            }
            double t;
            if (c.Length <= Math.Max(Math.Max(app, pid), Math.Max(chain, time)) || !double.TryParse(c[time], NumberStyles.Float, CultureInfo.InvariantCulture, out t)) return;
            // Un programa puede dibujar en varias superficies a la vez; sumarlas daria de mas.
            string k = c[pid] + " " + c[chain]; Cadena q;
            if (!cadenas.TryGetValue(k, out q)) cadenas[k] = q = new Cadena { Exe = c[app] };
            llegada = ahora; ultimo = Math.Max(ultimo, t);
            if (q.T.Count > 0 && t <= q.Ultimo) return;
            q.T.Enqueue(t); q.Ultimo = t;
            // Un segundo de cuadros, mas el anterior para que los programas lentos tambien tengan con que medir.
            while (q.T.Count > 2 && Segundo(q.T) <= t - 1) q.T.Dequeue();
        }
    }

    static double Segundo(Queue<double> q) { using (Queue<double>.Enumerator e = q.GetEnumerator()) { e.MoveNext(); e.MoveNext(); return e.Current; } }

    /// Los del programa indicado, o -1 si ahora no dibuja. Los navegadores usan varios procesos con el mismo nombre: cuenta el mas rapido.
    public int De(string exe, DateTime ahora)
    {
        lock (gate)
        {
            double max = 0; List<string> fuera = new List<string>();
            foreach (KeyValuePair<string, Cadena> p in cadenas)
            {
                Cadena q = p.Value;
                if (ultimo - q.Ultimo > 10) fuera.Add(p.Key);
                if (q.T.Count < 2 || ultimo - q.Ultimo > 2 || !string.Equals(q.Exe, exe, StringComparison.OrdinalIgnoreCase)) continue;
                max = Math.Max(max, (q.T.Count - 1) / (q.Ultimo - q.T.Peek()));
            }
            foreach (string k in fuera) cadenas.Remove(k);
            return max == 0 || (ahora - llegada).TotalSeconds > 3 ? -1 : (int)Math.Round(max);
        }
    }
}
