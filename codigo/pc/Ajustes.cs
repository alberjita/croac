// Ajustes de Croac. Se guardan en config.ini, junto al programa, en cuanto cambian.
using System;
using System.Collections.Generic;
using System.IO;

namespace MonitorTablet
{
    static class Ajustes
    {
        static readonly string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini");
        static readonly Dictionary<string, int> v = new Dictionary<string, int>
        {
            { "datos", 1 },        // segundos entre actualizaciones del panel
            { "internet", 5 },     // segundos entre comprobaciones de internet
            { "pulso", 1 },        // electrocardiograma animado
            { "hora24", 1 }, { "musica", 1 }, { "programa", 1 },
            { "brillo", 0 },       // 0 = el que tenga la tablet; si no, porcentaje
            { "oscurecer", 1 },    // apagar la imagen al bloquear la PC
            { "calidad", 24 },     // megabits por segundo
            { "cuadros", 120 },    // maximo de cuadros por segundo
            { "tactil", 1 },
            { "dormir", 1 },       // al apagar la PC, la tablet vuelve a su menu y se duerme
            { "inactividad", 60 }, // segundos hasta que se apaga su pantalla
            { "sonido", 1 },       // mandar el sonido a los audifonos de la tablet
            { "modo", 1 },         // 0 mejor sonido, 1 rapido, 2 canal de llamadas
            { "volumen", 60 },     // de los audifonos Bluetooth, en porcentaje
            { "volcable", 60 },    // de los de cable
            { "silenciar", 0 }     // PC en silencio mientras suenan los audifonos
        };
        public static event Action<string> Cambio;

        static Ajustes()
        {
            if (!File.Exists(file)) return;
            foreach (string l in File.ReadAllLines(file))
            {
                string[] q = l.Split('='); int n;
                if (q.Length == 2 && v.ContainsKey(q[0].Trim()) && int.TryParse(q[1], out n)) v[q[0].Trim()] = n;
            }
        }
        public static int De(string k) { lock (v) return v[k]; }
        public static bool Si(string k) { return De(k) != 0; }
        public static void Pon(string k, int n)
        {
            lock (v)
            {
                if (v[k] == n) return;
                v[k] = n;
                List<string> l = new List<string>(); foreach (KeyValuePair<string, int> p in v) l.Add(p.Key + "=" + p.Value);
                try { File.WriteAllLines(file, l.ToArray()); } catch (IOException e) { Program.Log("config: " + e.Message); }
            }
            Action<string> c = Cambio; if (c != null) c(k);
        }
    }

    /// Lo que se sabe de la tablet en este momento; lo muestra la ventana.
    static class Estado
    {
        public static volatile string Audifonos = "", Bluetooth = "0\t0\t0\t"; public static volatile int Retraso, Cortes;
        public static volatile bool Conectada;
        public static volatile int Cuadros, Decodificador, Cable, Estilo, Posicion, Brillo = 50;   // tiempos en decimas de ms
        public static readonly string[] Estilos = { "Minimalista", "Anillos", "Terminal", "Reloj", "Ecualizador", "Gr\u00e1ficas", "Mosaico", "Segmentos", "Tablero", "8 bits" };
        public static readonly string[] Posiciones = { "Vertical", "C\u00e1mara derecha", "De cabeza", "C\u00e1mara izquierda" };
    }
}
