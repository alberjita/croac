// Panel para una tablet usada como segundo monitor con el cuadrante superior derecho roto.
// - Ocupa la mitad superior de la pantalla de la tablet.
// - Izquierda (seccion 1): datos de la PC. Derecha (zona rota): negro.
// - Se registra como "appbar" (igual que la barra de tareas), asi que Windows
//   maximiza las ventanas solo en la mitad inferior (secciones 2 y 3).
// Compatible con el compilador C# 5 de Windows PowerShell 5.1.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace PanelTablet
{
    public static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int L, T, R, B; }

        [StructLayout(LayoutKind.Sequential)]
        public struct APPBARDATA
        {
            public int cbSize; public IntPtr hWnd; public uint uCallbackMessage;
            public uint uEdge; public RECT rc; public IntPtr lParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

        [StructLayout(LayoutKind.Sequential)]
        public class MEMORYSTATUSEX
        {
            public uint dwLength = 64; public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile,
                         ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }

        public delegate bool MonitorProc(IntPtr h, IntPtr dc, IntPtr rc, IntPtr data);

        [DllImport("shell32.dll")] public static extern UIntPtr SHAppBarMessage(uint msg, ref APPBARDATA data);
        [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorProc cb, IntPtr data);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr h, ref MONITORINFO mi);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
        [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX m);
        [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

        // Coordenadas en pixeles reales aunque la pantalla principal use escala 125 %.
        public static void RealPixels()
        {
            try { SetThreadDpiAwarenessContext(new IntPtr(-4)); } catch (EntryPointNotFoundException) { }
        }

        public static List<MONITORINFO> Monitors()
        {
            List<MONITORINFO> list = new List<MONITORINFO>();
            MonitorProc cb = delegate(IntPtr h, IntPtr dc, IntPtr rc, IntPtr data)
            {
                MONITORINFO mi = new MONITORINFO();
                mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (GetMonitorInfo(h, ref mi)) list.Add(mi);
                return true;
            };
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, cb, IntPtr.Zero);
            GC.KeepAlive(cb);
            return list;
        }

        // La tablet: pantalla no principal de 1280x800; si no hay, la unica no principal.
        public static bool FindTablet(out RECT rc)
        {
            rc = new RECT();
            List<RECT> others = new List<RECT>();
            foreach (MONITORINFO m in Monitors())
            {
                if ((m.dwFlags & 1) != 0) continue;
                if (m.rcMonitor.R - m.rcMonitor.L == 1280 && m.rcMonitor.B - m.rcMonitor.T == 800)
                {
                    rc = m.rcMonitor;
                    return true;
                }
                others.Add(m.rcMonitor);
            }
            if (others.Count != 1) return false;
            rc = others[0];
            return true;
        }
    }

    public class Stats
    {
        public double Cpu, Ram, RamUsedGb, RamTotalGb, Disk, DiskFreeGb, Down, Up;
        public double Gpu = -1, GpuTemp = -1;
        long idle0, total0, rx0, tx0;
        DateTime net0 = DateTime.MinValue;
        int gpuBusy;

        public void Update()
        {
            long idle, kernel, user;
            if (Native.GetSystemTimes(out idle, out kernel, out user))
            {
                long total = kernel + user;
                if (total0 != 0 && total > total0)
                    Cpu = Math.Max(0, Math.Min(100, 100.0 * (1 - (double)(idle - idle0) / (total - total0))));
                idle0 = idle; total0 = total;
            }

            Native.MEMORYSTATUSEX m = new Native.MEMORYSTATUSEX();
            if (Native.GlobalMemoryStatusEx(m))
            {
                const double gb = 1073741824.0;
                RamTotalGb = m.ullTotalPhys / gb;
                RamUsedGb = (m.ullTotalPhys - m.ullAvailPhys) / gb;
                Ram = m.dwMemoryLoad;
            }

            try
            {
                DriveInfo d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                DiskFreeGb = d.AvailableFreeSpace / 1073741824.0;
                Disk = 100.0 * (d.TotalSize - d.TotalFreeSpace) / d.TotalSize;
            }
            catch (IOException) { }

            UpdateNet();
            UpdateGpu();
        }

        void UpdateNet()
        {
            long rx = 0, tx = 0;
            try
            {
                foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.OperationalStatus != OperationalStatus.Up) continue;
                    if (n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    // Solo adaptadores con puerta de enlace: evita contar dos veces los virtuales.
                    if (n.GetIPProperties().GatewayAddresses.Count == 0) continue;
                    IPInterfaceStatistics s = n.GetIPStatistics();
                    rx += s.BytesReceived; tx += s.BytesSent;
                }
            }
            catch (NetworkInformationException) { return; }

            DateTime now = DateTime.UtcNow;
            double secs = (now - net0).TotalSeconds;
            if (net0 != DateTime.MinValue && secs > 0)
            {
                Down = Math.Max(0, rx - rx0) / secs;
                Up = Math.Max(0, tx - tx0) / secs;
            }
            rx0 = rx; tx0 = tx; net0 = now;
        }

        void UpdateGpu()
        {
            if (Interlocked.Exchange(ref gpuBusy, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ProcessStartInfo si = new ProcessStartInfo("nvidia-smi.exe",
                        "--query-gpu=utilization.gpu,temperature.gpu --format=csv,noheader,nounits");
                    si.UseShellExecute = false; si.CreateNoWindow = true; si.RedirectStandardOutput = true;
                    using (Process p = Process.Start(si))
                    {
                        string line = p.StandardOutput.ReadLine();
                        p.WaitForExit(3000);
                        string[] v = (line ?? "").Split(',');
                        double g, t;
                        if (v.Length == 2
                            && double.TryParse(v[0].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out g)
                            && double.TryParse(v[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out t))
                        { Gpu = g; GpuTemp = t; }
                    }
                }
                catch (Exception) { Gpu = -1; }
                finally { Interlocked.Exchange(ref gpuBusy, 0); }
            });
        }
    }

    public class PanelForm : Form
    {
        const int WM_APPBAR = 0x8000 + 77;
        const uint ABM_NEW = 0, ABM_REMOVE = 1, ABM_QUERYPOS = 2, ABM_SETPOS = 3, ABE_TOP = 1;

        readonly Stats stats = new Stats();
        bool registered;
        Native.RECT current;

        public PanelForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            DoubleBuffered = true;
            Text = "Panel de la tablet";
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // TOPMOST | TOOLWINDOW | NOACTIVATE: siempre visible y nunca roba el foco,
                // tampoco si la zona rota genera toques fantasma.
                cp.ExStyle |= 0x8 | 0x80 | 0x08000000;
                return cp;
            }
        }

        public void Tick()
        {
            stats.Update();
            Invalidate();
        }

        // Reserva la franja superior de "height" pixeles del monitor indicado.
        public void Reserve(Native.RECT mon, int height)
        {
            Native.APPBARDATA d = Data();
            if (!registered)
            {
                d.uCallbackMessage = WM_APPBAR;
                Native.SHAppBarMessage(ABM_NEW, ref d);
                registered = true;
            }
            d.uEdge = ABE_TOP;
            d.rc = mon;
            d.rc.B = mon.T + height;
            Native.SHAppBarMessage(ABM_QUERYPOS, ref d);
            d.rc.B = d.rc.T + height;
            Native.SHAppBarMessage(ABM_SETPOS, ref d);
            current = mon;
            Native.SetWindowPos(Handle, new IntPtr(-1), d.rc.L, d.rc.T,
                d.rc.R - d.rc.L, d.rc.B - d.rc.T, 0x0010 | 0x0040); // NOACTIVATE | SHOWWINDOW
            if (!Visible) Show();
        }

        public void Undock()
        {
            if (registered)
            {
                Native.APPBARDATA d = Data();
                Native.SHAppBarMessage(ABM_REMOVE, ref d);
                registered = false;
            }
            if (Visible) Hide();
        }

        // Busca la tablet y se coloca, se mueve o se oculta segun haga falta.
        public void Follow()
        {
            Native.RECT r;
            if (!Native.FindTablet(out r)) { Undock(); return; }
            if (registered && r.L == current.L && r.T == current.T && r.R == current.R && r.B == current.B) return;
            Reserve(r, (r.B - r.T) / 2);
        }

        Native.APPBARDATA Data()
        {
            Native.APPBARDATA d = new Native.APPBARDATA();
            d.cbSize = Marshal.SizeOf(typeof(Native.APPBARDATA));
            d.hWnd = Handle;
            return d;
        }

        protected override void WndProc(ref Message m)
        {
            // Otra barra cambio de sitio: volver a colocarse en el siguiente ciclo.
            if (m.Msg == WM_APPBAR && m.WParam.ToInt32() == 1) current = new Native.RECT();
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Undock();
            base.OnFormClosing(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Draw(e.Graphics, ClientSize.Width, ClientSize.Height);
        }

        // Disenado sobre 640x400 y escalado al tamano real de la seccion 1.
        public void Draw(Graphics g, int width, int height)
        {
            g.Clear(Color.Black);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.ScaleTransform(width / 1280f, height / 400f);

            CultureInfo es = new CultureInfo("es-MX");
            DateTime now = DateTime.Now;
            using (Font clock = new Font("Segoe UI Semibold", 74, GraphicsUnit.Pixel))
            using (Font date = new Font("Segoe UI", 23, GraphicsUnit.Pixel))
            using (Brush white = new SolidBrush(Color.FromArgb(240, 240, 240)))
            using (Brush gray = new SolidBrush(Color.FromArgb(165, 170, 178)))
            using (StringFormat right = new StringFormat())
            {
                right.Alignment = StringAlignment.Far;
                g.DrawString(now.ToString("HH:mm"), clock, white, 14, 0);
                g.DrawString(now.ToString("dddd", es), date, gray, new RectangleF(300, 22, 316, 34), right);
                g.DrawString(now.ToString("d 'de' MMMM", es), date, gray, new RectangleF(300, 52, 316, 34), right);

                Row(g, 116, "CPU", stats.Cpu, "");
                if (stats.Gpu >= 0)
                    Row(g, 172, "GPU", stats.Gpu, stats.GpuTemp.ToString("0") + " \u00B0C");
                else
                    Row(g, 172, "GPU", -1, "sin datos");
                Row(g, 228, "RAM", stats.Ram, stats.RamUsedGb.ToString("0.0", es) + " de " + stats.RamTotalGb.ToString("0", es) + " GB");
                Row(g, 284, "Disco", stats.Disk, stats.DiskFreeGb.ToString("0", es) + " GB libres");

                g.DrawString("Baja  " + Speed(stats.Down), date, gray, 20, 348);
                g.DrawString("Sube  " + Speed(stats.Up), date, gray, new RectangleF(300, 348, 316, 34), right);
            }
        }

        static void Row(Graphics g, int y, string name, double pct, string extra)
        {
            Color bar = pct >= 90 ? Color.FromArgb(255, 122, 89) : Color.FromArgb(79, 179, 255);
            using (Font f = new Font("Segoe UI", 23, GraphicsUnit.Pixel))
            using (Font b = new Font("Segoe UI Semibold", 25, GraphicsUnit.Pixel))
            using (Brush white = new SolidBrush(Color.FromArgb(240, 240, 240)))
            using (Brush gray = new SolidBrush(Color.FromArgb(165, 170, 178)))
            using (Brush track = new SolidBrush(Color.FromArgb(44, 48, 54)))
            using (Brush fill = new SolidBrush(bar))
            using (StringFormat right = new StringFormat())
            {
                right.Alignment = StringAlignment.Far;
                g.DrawString(name, f, gray, 20, y);
                if (pct >= 0) g.DrawString(pct.ToString("0") + " %", b, white, new RectangleF(90, y - 2, 100, 36), right);
                g.DrawString(extra, f, gray, new RectangleF(300, y, 316, 34), right);
                g.FillRectangle(track, 24, y + 36, 588, 8);
                if (pct > 0) g.FillRectangle(fill, 24, y + 36, (float)(588 * Math.Min(100, pct) / 100), 8);
            }
        }

        static string Speed(double bytes)
        {
            CultureInfo es = new CultureInfo("es-MX");
            if (bytes >= 1048576) return (bytes / 1048576).ToString("0.0", es) + " MB/s";
            return (bytes / 1024).ToString("0", es) + " KB/s";
        }
    }

    public static class App
    {
        public static void Run()
        {
            Native.RealPixels();
            bool first;
            using (Mutex one = new Mutex(true, "PanelTabletUnico", out first))
            {
                if (!first) return;
                Application.EnableVisualStyles();
                PanelForm form = new PanelForm();
                IntPtr handle = form.Handle;

                ContextMenuStrip menu = new ContextMenuStrip();
                menu.Items.Add("Cerrar panel", null, delegate { form.Close(); Application.ExitThread(); });
                form.ContextMenuStrip = menu;

                using (NotifyIcon tray = new NotifyIcon())
                using (System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer())
                {
                    tray.Icon = SystemIcons.Application;
                    tray.Text = "Panel de la tablet";
                    tray.ContextMenuStrip = menu;
                    tray.Visible = true;

                    timer.Interval = 2000;
                    timer.Tick += delegate { form.Follow(); if (form.Visible) form.Tick(); };
                    timer.Start();
                    form.Tick();
                    form.Follow();
                    Application.Run();
                    tray.Visible = false;
                }
                form.Undock();
            }
        }
    }
}
