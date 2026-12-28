// Envia la posicion y la forma del cursor por el canal de control: la tablet lo dibuja encima del video,
// sin esperar a que cada movimiento se capture, comprima y decodifique.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;

namespace MonitorTablet
{
    class CursorSender
    {
        [StructLayout(LayoutKind.Sequential)] struct INFO { public int cb, flags; public IntPtr h; public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct ICON { public bool isIcon; public int hx, hy; public IntPtr mask, color; }
        [DllImport("user32.dll")] static extern bool GetCursorInfo(ref INFO i);
        [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr h, out ICON i);
        [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr h, int w, int hh, int step, IntPtr br, int f);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
        [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
        [StructLayout(LayoutKind.Sequential)] struct PUNTO { public int X, Y; }
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(PUNTO p, int f);

        readonly Func<Screens> screen; readonly Func<string, bool> send;
        volatile bool reset;

        public CursorSender(Func<Screens> s, Func<string, bool> f)
        {
            screen = s; send = f; timeBeginPeriod(1);
            Thread t = new Thread(Loop); t.IsBackground = true; t.Priority = ThreadPriority.AboveNormal; t.Start();
        }
        public void Reset() { reset = true; }

        static bool Hay(int x, int y) { PUNTO p; p.X = x; p.Y = y; return MonitorFromPoint(p, 0) != IntPtr.Zero; }
        /// Windows no deja pasar a otra pantalla por los ultimos 6 pixeles de las esquinas de arriba: el cursor se quedaba atorado al salir de la tablet.
        /// Si llega al borde moviendose hacia fuera y al otro lado hay una pantalla, pasa.
        static void Esquina(Screens s, int x, int y, int ax, int ay)
        {
            int l = x - s.X, a = y - s.Y, r = s.Width - 1 - l, b = s.Height - 1 - a;
            if (Math.Min(l, r) > 5 || Math.Min(a, b) > 5) return;
            int v = a == 0 && ay > y ? -1 : b == 0 && ay < y ? 1 : 0, h = l == 0 && ax > x ? -1 : r == 0 && ax < x ? 1 : 0;
            if (v != 0 && Hay(x, y + v)) SetCursorPos(x, y + 2 * v); else if (h != 0 && Hay(x + h, y)) SetCursorPos(x + 2 * h, y);
        }

        void Loop()
        {
            int ax = 0, ay = 0; bool dentro = false;      // donde estaba en la vuelta anterior
            string last = ""; IntPtr shape = IntPtr.Zero; Dictionary<IntPtr, string> cache = new Dictionary<IntPtr, string>();
            while (true)
            {
                Screens s = screen();
                if (s == null) { Thread.Sleep(100); continue; }
                if (reset) { reset = false; last = ""; shape = IntPtr.Zero; }
                INFO i = new INFO(); i.cb = Marshal.SizeOf(typeof(INFO));
                string now = "C-";
                if (GetCursorInfo(ref i) && (i.flags & 3) == 1 && i.X >= s.X && i.Y >= s.Y && i.X < s.X + s.Width && i.Y < s.Y + s.Height)
                {
                    if (i.h != shape)
                    {
                        string d;
                        if (!cache.TryGetValue(i.h, out d)) { d = Shape(i.h); if (cache.Count > 60) cache.Clear(); cache[i.h] = d; }
                        if (d != null) send(d);
                        shape = i.h;
                    }
                    if (dentro) Esquina(s, i.X, i.Y, ax, ay);
                    ax = i.X; ay = i.Y; dentro = true;
                    now = "C" + (i.X - s.X) + " " + (i.Y - s.Y);      // en pixeles del monitor: la tablet escala el cursor junto con el video
                }
                else dentro = false;
                if (now != last) { if (send(now)) last = now; }
                Thread.Sleep(now == "C-" ? 8 : 3);
            }
        }

        // "S puntoX puntoY ancho alto pixeles", con los pixeles ARGB en base 64.
        static string Shape(IntPtr h)
        {
            ICON k; if (!GetIconInfo(h, out k)) return null;
            Size z;
            using (Bitmap m = Image.FromHbitmap(k.mask)) z = new Size(m.Width, k.color == IntPtr.Zero ? m.Height / 2 : m.Height);
            DeleteObject(k.mask); if (k.color != IntPtr.Zero) DeleteObject(k.color);
            byte[] b = Draw(h, z, Color.Black), w = Draw(h, z, Color.White), o = new byte[z.Width * z.Height * 4];
            // La diferencia entre fondo negro y blanco da la transparencia, tambien en cursores antiguos.
            for (int i = 0; i < o.Length; i += 4)
            {
                int a = 255 - (w[i + 1] - b[i + 1]);
                if (a > 255) { o[i] = 255; o[i + 1] = o[i + 2] = o[i + 3] = 150; continue; }   // pixel que invierte el fondo
                o[i] = (byte)a;
                for (int c = 0; c < 3; c++) o[i + 1 + c] = a == 0 ? (byte)0 : (byte)Math.Min(255, b[i + 2 - c] * 255 / a);
            }
            return string.Format(CultureInfo.InvariantCulture, "S{0} {1} {2} {3} {4}", k.hx, k.hy, z.Width, z.Height, Convert.ToBase64String(o));
        }
        static byte[] Draw(IntPtr h, Size z, Color bg)
        {
            using (Bitmap m = new Bitmap(z.Width, z.Height, PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(m)) { g.Clear(bg); IntPtr dc = g.GetHdc(); DrawIconEx(dc, 0, 0, h, z.Width, z.Height, 0, IntPtr.Zero, 3); g.ReleaseHdc(dc); }
                BitmapData d = m.LockBits(new Rectangle(Point.Empty, z), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                byte[] r = new byte[z.Width * z.Height * 4]; Marshal.Copy(d.Scan0, r, 0, r.Length); m.UnlockBits(d); return r;
            }
        }
    }
}
