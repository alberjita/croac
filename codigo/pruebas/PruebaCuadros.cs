// Comprueba Cuadros.cs con cuadros inventados que llegan a tandas, como los entrega PresentMon.
using System;
using System.Collections.Generic;
using System.Globalization;

static class PruebaCuadros
{
    static int fallos;
    static void Ver(string que, bool bien, string dato) { Console.WriteLine((bien ? "bien   " : "FALLO  ") + que + ": " + dato); if (!bien) fallos++; }

    // Cada fuente dibuja a su ritmo; los avisos llegan cada 'tanda' segundos y se mide una vez por segundo.
    static void Caso(string que, double tanda, double hasta, string exe, int min, int max, params object[][] fuentes)
    {
        Cuadros c = new Cuadros(); DateTime cero = new DateTime(2026, 1, 1); Random r = new Random(7);
        c.Linea("Application,ProcessID,SwapChainAddress,Runtime,SyncInterval,PresentFlags,Dropped,TimeInSeconds,msInPresentAPI,msBetweenPresents", cero);
        List<KeyValuePair<double, string>> filas = new List<KeyValuePair<double, string>>();
        foreach (object[] f in fuentes)
            for (double t = 0.01, d = 1 / (double)f[3]; t < (f.Length > 4 ? (double)f[4] : hasta); t += d * (0.7 + 0.6 * r.NextDouble()))
                filas.Add(new KeyValuePair<double, string>(t, f[0] + "," + f[1] + "," + f[2] + ",DXGI,1,0,0," + t.ToString("F6", CultureInfo.InvariantCulture) + ",0.1,1"));
        filas.Sort((a, b) => a.Key.CompareTo(b.Key));
        int i = 0, lo = int.MaxValue, hi = int.MinValue; double medir = 3;
        for (double llega = tanda; llega < hasta; llega += tanda)
        {
            while (medir < llega) { int v = c.De(exe, cero.AddSeconds(medir)); if (medir > hasta - 12) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); } medir += 1.013; }
            while (i < filas.Count && filas[i].Key <= llega) c.Linea(filas[i++].Value, cero.AddSeconds(llega));
        }
        Ver(que, lo >= min && hi <= max, "entre " + lo + " y " + hi + " (se espera " + min + " a " + max + ")");
    }

    static int Main()
    {
        object[] juego = { "Juego.exe", 10, "0xA", 65.0 }, otro = { "dwm.exe", 5, "0xD", 74.0 };
        Caso("juego a 65, avisos cada 1 s", 1.0, 40, "juego.exe", 61, 69, juego, otro);
        Caso("juego a 65, avisos cada 0,6 s", 0.6, 40, "Juego.exe", 61, 69, juego, otro);
        Caso("juego a 240", 1.0, 40, "Juego.exe", 232, 248, new object[] { "Juego.exe", 10, "0xA", 240.0 }, otro);
        Caso("dos superficies no se suman", 1.0, 40, "Juego.exe", 61, 69, juego, new object[] { "Juego.exe", 10, "0xB", 30.0 }, otro);
        Caso("dos procesos: el mas rapido", 1.0, 40, "Juego.exe", 61, 69, juego, new object[] { "Juego.exe", 11, "0xA", 24.0 }, otro);
        Caso("programa lento a 2", 0.5, 40, "Juego.exe", 1, 3, new object[] { "Juego.exe", 10, "0xA", 2.0 }, otro);
        Caso("deja de dibujar", 0.5, 40, "Juego.exe", -1, -1, new object[] { "Juego.exe", 10, "0xA", 65.0, 20.0 }, otro);
        Caso("no llega nada", 0.5, 40, "Juego.exe", -1, -1, new object[] { "Juego.exe", 10, "0xA", 65.0, 20.0 });
        Caso("programa que no dibuja", 0.5, 40, "Nada.exe", -1, -1, juego, otro);
        Cuadros q = new Cuadros(); q.Linea("aviso cualquiera", DateTime.Now); q.Linea("a,b", DateTime.Now); q.Vaciar(); Ver("lineas raras", q.De("a", DateTime.Now) == -1, "sin errores");
        return fallos;
    }
}
