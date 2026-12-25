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

        readonly Func<Screens> screen; readonly Func<string, bool> send;
        volatile bool reset;

        public CursorSender(Func<Screens> s, Func<string, bool> f)
        {
            screen = s; send = f; timeBeginPeriod(1);
            Thread t = new Thread(Loop); t.IsBackground = true; t.Priority = ThreadPriority.AboveNormal; t.Start();
        }
        public void Reset() { reset = true; }

        void Loop()
        {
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
                    now = "C" + (i.X - s.X) * (VirtualDisplay.Side ? VirtualDisplay.BH : VirtualDisplay.BW) / s.Width + " " + (i.Y - s.Y) * (VirtualDisplay.Side ? VirtualDisplay.BW : VirtualDisplay.BH) / s.Height;   // en pixeles de la tablet
                }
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
