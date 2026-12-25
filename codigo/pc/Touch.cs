// Convierte los toques de la tablet en toques reales de Windows (varios dedos).
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace MonitorTablet
{
    public class Touch
    {
        [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct RC { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)]
        struct INFO
        {
            public uint type, id, frame, flags; public IntPtr dev, hwnd; public PT px, hm, pxRaw, hmRaw;
            public uint time, hist; public int input; public uint keys; public ulong perf; public int button, pad; // POINTER_INFO mide 96 bytes
            public uint tflags, tmask; public RC contact, contactRaw; public uint orient, pressure;
        }
        [DllImport("user32.dll", SetLastError = true)] static extern bool InitializeTouchInjection(uint n, uint mode);
        [DllImport("user32.dll", SetLastError = true)] static extern bool InjectTouchInput(uint n, [In] INFO[] c);

        const uint DOWN = 0x10006, UPDATE = 0x20006, UP = 0x40000;
        class Finger { public int X, Y; public uint Flags; }
        readonly SortedDictionary<int, Finger> fingers = new SortedDictionary<int, Finger>();
        readonly object gate = new object();
        readonly Func<Screens> screen;
        public long Injected, Failed; public int LastError;

        public Touch(Func<Screens> s)
        {
            screen = s;
            InitializeTouchInjection(10, 1);
            // Windows cancela un dedo quieto si no se repite su posicion.
            Thread t = new Thread(delegate() { while (true) { Thread.Sleep(40); lock (gate) if (fingers.Count > 0) Send(); } });
            t.IsBackground = true; t.Start();
        }

        public void Event(int action, int id, int nx, int ny)
        {
            Screens s = screen(); if (s == null) return;
            lock (gate)
            {
                if (action == 3) { Release(); return; }
                if (id > 9) return;
                Finger f; bool has = fingers.TryGetValue(id, out f);
                if (action == 0) { if (has) { f.Flags = UP; Send(); } f = new Finger(); f.Flags = DOWN; fingers[id] = f; }
                else if (!has) return;
                f.X = s.X + Math.Min(s.Width - 1, nx * s.Width / 65535);
                f.Y = s.Y + Math.Min(s.Height - 1, ny * s.Height / 65535);
                if (action == 2) f.Flags = UP;
                Send();
            }
        }

        public void Release() { lock (gate) { foreach (Finger f in fingers.Values) f.Flags = UP; if (fingers.Count > 0) Send(); fingers.Clear(); } }

        void Send()
        {
            INFO[] c = new INFO[fingers.Count]; int n = 0; List<int> gone = new List<int>();
            foreach (KeyValuePair<int, Finger> k in fingers)
            {
                Finger f = k.Value; INFO i = new INFO();
                i.type = 2; i.id = (uint)k.Key; i.flags = f.Flags; i.px.X = f.X; i.px.Y = f.Y;
                i.tmask = 1; i.contact.L = f.X - 3; i.contact.R = f.X + 3; i.contact.T = f.Y - 3; i.contact.B = f.Y + 3;
                c[n++] = i;
                if (f.Flags == UP) gone.Add(k.Key); else f.Flags = UPDATE;
            }
            if (InjectTouchInput((uint)n, c)) Injected++;
            else { Failed++; LastError = Marshal.GetLastWin32Error(); fingers.Clear(); }
            foreach (int g in gone) fingers.Remove(g);
        }
    }
}
