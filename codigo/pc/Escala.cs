// Escala de Windows (100 %, 125 %, 150 %...) de un solo monitor. Windows no ofrece una funcion publica: es la misma llamada
// que usa su pagina de Configuracion, por eso todo aqui admite que falle.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace MonitorTablet
{
    static class Escala
    {
        [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint f, out uint p, out uint m);
        [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint f, ref uint p, byte[] paths, ref uint m, byte[] modes, IntPtr t);
        [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(byte[] b);
        [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo(byte[] b);
        static readonly int[] pasos = { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 };

        static byte[] Pide(int tipo, int n, byte[] caminos, int k)
        {
            byte[] b = new byte[n]; BitConverter.GetBytes(tipo).CopyTo(b, 0); BitConverter.GetBytes(n).CopyTo(b, 4); Buffer.BlockCopy(caminos, k * 72, b, 8, 12); return b;
        }
        /// Busca el monitor por su nombre (\\.\DISPLAY5). Devuelve su escala y la maxima que Windows admite; 0 si no se sabe.
        static byte[] Buscar(string nombre, out int recomendada, out int actual, out int maxima)
        {
            recomendada = actual = maxima = 0; uint p, m; if (GetDisplayConfigBufferSizes(2, out p, out m) != 0) return null;
            byte[] c = new byte[p * 72], d = new byte[m * 64]; if (QueryDisplayConfig(2, ref p, c, ref m, d, IntPtr.Zero) != 0) return null;
            for (int k = 0; k < p; k++)
            {
                byte[] n = Pide(1, 84, c, k); if (DisplayConfigGetDeviceInfo(n) != 0 || Encoding.Unicode.GetString(n, 20, 64).Split('\0')[0] != nombre) continue;
                byte[] e = Pide(-3, 32, c, k); if (DisplayConfigGetDeviceInfo(e) != 0) return null;
                int min = BitConverter.ToInt32(e, 20), cur = BitConverter.ToInt32(e, 24), max = BitConverter.ToInt32(e, 28); recomendada = Math.Abs(min);
                int a = recomendada + cur, x = recomendada + max; if (a < 0 || a >= pasos.Length || x < 0) return null;
                actual = pasos[a]; maxima = pasos[Math.Min(x, pasos.Length - 1)]; return Pide(-4, 24, c, k);
            }
            return null;
        }
        public static int De(string nombre, out int maxima) { int r, a; Buscar(nombre, out r, out a, out maxima); return a; }
        public static bool Pon(string nombre, int valor)
        {
            int r, a, x; byte[] b = Buscar(nombre, out r, out a, out x); if (b == null) return false; if (a == valor) return true;
            int i = Array.IndexOf(pasos, valor); if (i < 0) return false;
            BitConverter.GetBytes(i - r).CopyTo(b, 20); if (DisplayConfigSetDeviceInfo(b) != 0) return false;
            System.Threading.Thread.Sleep(150); Buscar(nombre, out r, out a, out x); return a == valor;
        }
    }
}
