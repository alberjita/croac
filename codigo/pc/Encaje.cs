// Opera no baja de 660 pixeles de ancho, ni a pantalla completa: en una pantalla mas estrecha, el video y las paginas salian cortados por la derecha.
// Aqui se ajusta al ancho real toda ventana maximizada o a pantalla completa que se salga del monitor de la tablet. Las demas no se tocan.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace MonitorTablet
{
    static class Encaje
    {
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        delegate bool Cada(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(Cada f, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr tras, int x, int y, int w, int hh, uint f);

        static readonly Dictionary<IntPtr, int> intentos = new Dictionary<IntPtr, int>();

        public static void Empezar(Func<Screens> screen)
        {
            Thread t = new Thread(delegate()
            {
                while (true)
                {
                    Thread.Sleep(400); Screens s = screen(); if (s == null) { intentos.Clear(); continue; }
                    List<IntPtr> fuera = new List<IntPtr>();
                    EnumWindows(delegate(IntPtr h, IntPtr l) { if (Ajustar(h, s)) fuera.Add(h); return true; }, IntPtr.Zero);
                    foreach (IntPtr h in new List<IntPtr>(intentos.Keys)) if (!fuera.Contains(h)) intentos.Remove(h);
                }
            });
            t.IsBackground = true; t.Start();
        }

        /// Verdadero si la ventana se sale.
        static bool Ajustar(IntPtr h, Screens s)
        {
            RECT r; if (!IsWindowVisible(h) || IsIconic(h) || !GetWindowRect(h, out r)) return false;
            int borde = s.X - r.L, sobra = r.R - borde - (s.X + s.Width);      // las maximizadas tienen un borde invisible fuera del monitor
            if (borde < 0 || borde > 16 || sobra <= 0 || sobra > 400) return false;
            bool completa = (GetWindowLong(h, -16) & 0xC00000) != 0xC00000 && r.T == s.Y && r.B == s.Y + s.Height;
            if (!completa && !(IsZoomed(h) && r.T >= s.Y - 16 && r.T < s.Y + s.Height)) return false;
            StringBuilder c = new StringBuilder(64); GetClassName(h, c, 64);
            if (c.ToString() == "Progman" || c.ToString() == "WorkerW") return false;
            int n; intentos.TryGetValue(h, out n); intentos[h] = n + 1;
            if (n >= 5) return true;                                           // no se deja: no se insiste
            // NOSENDCHANGING: el programa no puede volver a imponer su ancho minimo. ASYNC: si esta colgado, no se espera.
            SetWindowPos(h, IntPtr.Zero, r.L, r.T, s.Width + 2 * borde, r.B - r.T, 0x4 | 0x10 | 0x200 | 0x400 | 0x4000);
            if (n == 0) Program.Log("ventana ajustada al ancho de la tablet: " + (r.R - r.L) + " a " + (s.Width + 2 * borde));
            return true;
        }
    }
}
