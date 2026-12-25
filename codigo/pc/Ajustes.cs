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
            { "panel", 1 },        // reservar sitio en la tablet para los datos de la PC
            { "letra", 100 },      // tamano de la letra del panel, en porcentaje; la tablet no pasa del que cabe en cada estilo
            { "pulso", 1 },        // electrocardiograma animado
            { "hora24", 1 }, { "musica", 1 }, { "programa", 1 },
            { "brillo", 0 },       // 0 = el que tenga la tablet; si no, porcentaje
            { "oscurecer", 1 },    // apagar la imagen al bloquear la PC
            { "calidad", 16 },     // megabits por segundo
            { "cuadros", 60 },     // maximo de cuadros por segundo; la tablet no muestra mas de 60
            { "resolucion", 100 }, // tamano del monitor, en porcentaje de lo que ocupa en la tablet
            { "procesador", 0 },   // 1: comprimir con el procesador aunque haya tarjeta grafica
            { "nitidez", 0 },      // mas puntos con la misma letra: sube a la vez la resolucion y la escala de Windows
            { "escala", 0 },       // la que puso Croac en el monitor de la tablet, para poder quitarla
            { "tactil", 1 },
            { "dormir", 1 },       // al apagar la PC, la tablet vuelve a su menu y se suspende
            { "apagar", 0 },       // si la PC se apaga en este horario, la tablet se apaga del todo; en minutos desde medianoche
            { "apagardesde", 19 * 60 }, { "apagarhasta", 6 * 60 },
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
        static DateTime leido;
        /// Si alguien edita config.ini con Croac abierto, aplica lo que haya cambiado.
        public static void Releer()
        {
            if (!File.Exists(file)) return;
            DateTime t = File.GetLastWriteTimeUtc(file); if (t == leido) return;
            bool primera = leido == DateTime.MinValue; leido = t; if (primera) return;
            string[] l; try { l = File.ReadAllLines(file); } catch (IOException) { leido = DateTime.MinValue.AddTicks(1); return; }
            foreach (string x in l) { string[] q = x.Split('='); int n; if (q.Length == 2 && int.TryParse(q[1], out n)) { bool va; lock (v) va = v.ContainsKey(q[0].Trim()) && v[q[0].Trim()] != n; if (va) Pon(q[0].Trim(), n); } }
            leido = File.GetLastWriteTimeUtc(file);
        }
        public static int De(string k) { lock (v) return v[k]; }
        /// Si a esa hora la tablet debe apagarse del todo. El horario puede pasar de medianoche; con las dos horas iguales, vale siempre.
        public static bool EnHorario(DateTime t)
        {
            int m = t.Hour * 60 + t.Minute, a = De("apagardesde"), b = De("apagarhasta");
            return a < b ? m >= a && m < b : m >= a || m < b;
        }
        public static bool Si(string k) { return De(k) != 0; }
        public static void Pon(string k, int n) { if (Poner(k, n)) { Action<string> c = Cambio; if (c != null) c(k); } }
        /// Guarda sin avisar. Falso si ya estaba asi.
        public static bool Poner(string k, int n)
        {
            lock (v)
            {
                if (v[k] == n) return false;
                v[k] = n;
                List<string> l = new List<string>(); foreach (KeyValuePair<string, int> p in v) l.Add(p.Key + "=" + p.Value);
                try { File.WriteAllLines(file, l.ToArray()); } catch (IOException e) { Program.Log("config: " + e.Message); }
            }
            return true;
        }
    }

    /// Lo que se sabe de la tablet en este momento; lo muestra la ventana.
    static class Estado
    {
        /// Primera conexion: lo que hay enchufado por USB y que hacer. Nueva: numero de serie de un equipo sin la app.
        public static volatile string Aviso = "", Nueva = "", NuevaNombre = "", Modelo = ""; public static volatile bool Instalando;
        public static volatile string Audifonos = "", Bluetooth = "0\t0\t0\t"; public static volatile int Retraso, Cortes;
        public static volatile bool Conectada;
        public static volatile int Cuadros, Decodificador, Cable, Estilo, Posicion, Brillo = 50, LetraMax = 100, Caudal, Corriente = -32768, Bateria;   // tiempos en decimas de ms
        public static readonly string[] Estilos = { "Minimalista", "Anillos", "Terminal", "Reloj", "Ecualizador", "Gr\u00e1ficas", "Mosaico", "Segmentos", "Tablero", "8 bits" };
        public static readonly string[] Posiciones = { "Vertical", "C\u00e1mara derecha", "De cabeza", "C\u00e1mara izquierda" };
    }
}
