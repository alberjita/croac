// Lector con permisos de administrador: temperatura del procesador y FPS del programa en primer plano.
// Solo escribe en 127.0.0.1:27512; no acepta ordenes de nadie.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

static class Sensores
{
    static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
    static readonly object gate = new object();
    static Dictionary<string, Dictionary<string, int>> presents = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
    static volatile string line = "-1;-1;";
    static Process pm;

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

    static void Main()
    {
        bool first;
        using (Mutex m = new Mutex(true, "MonitorTabletSensores", out first))
        {
            if (!first) return;
            // Las bibliotecas piden versiones distintas entre si: se usa siempre la de esta carpeta.
            AppDomain.CurrentDomain.AssemblyResolve += delegate(object s, ResolveEventArgs a)
            {
                string f = Path.Combine(Dir, new AssemblyName(a.Name).Name + ".dll");
                return File.Exists(f) ? Assembly.LoadFrom(f) : null;
            };
            Background(Frames);
            Background(Measure);
            TcpListener l = new TcpListener(IPAddress.Loopback, 27512);
            l.Start();
            while (true) { TcpClient c = l.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(delegate { Serve(c); }); }
        }
    }

    static void Background(Action f)
    {
        Thread t = new Thread(delegate()
        {
            while (true)
            {
                try { f(); }
                catch (Exception e) { try { File.WriteAllText(Path.Combine(Dir, "error.txt"), DateTime.Now + " " + e); } catch (IOException) { } }
                Thread.Sleep(5000);
            }
        });
        t.IsBackground = true; t.Start();
    }

    static void Serve(TcpClient c)
    {
        try { using (c) { c.SendTimeout = 3000; while (true) { byte[] b = Encoding.UTF8.GetBytes(line + "\n"); c.GetStream().Write(b, 0, b.Length); Thread.Sleep(1000); } } }
        catch (IOException) { }
    }

    static void Measure()
    {
        LibreHardwareMonitor.Hardware.Computer pc = new LibreHardwareMonitor.Hardware.Computer();
        pc.IsCpuEnabled = true; pc.Open();
        Stopwatch w = Stopwatch.StartNew();
        while (true)
        {
            Thread.Sleep(1000);
            double t = -1;
            foreach (LibreHardwareMonitor.Hardware.IHardware h in pc.Hardware)
            {
                h.Update();
                foreach (LibreHardwareMonitor.Hardware.ISensor s in h.Sensors)
                    if (s.SensorType == LibreHardwareMonitor.Hardware.SensorType.Temperature && s.Value.HasValue
                        && (s.Name == "CPU Package" || s.Name.StartsWith("Core (Tctl") || t < 0 && s.Name == "Core Max")) t = s.Value.Value;
            }
            Dictionary<string, Dictionary<string, int>> n;
            lock (gate) { n = presents; presents = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase); }
            double secs = w.Elapsed.TotalSeconds; w.Restart();
            string app = "", exe = ""; Foreground(ref exe, ref app);
            // Los navegadores dibujan desde otro proceso con el mismo nombre: cuenta el que mas cuadros presenta.
            int max = 0; Dictionary<string, int> by;
            if (exe.Length > 0 && n.TryGetValue(exe, out by)) foreach (int v in by.Values) max = Math.Max(max, v);
            line = string.Format(CultureInfo.InvariantCulture, "{0:0};{1};{2}", t, max == 0 ? -1 : (int)Math.Round(max / secs), app.Replace(';', ' ').Replace('\n', ' '));
        }
    }

    static void Foreground(ref string exe, ref string app)
    {
        uint pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        if (pid == 0) return;
        try
        {
            using (Process p = Process.GetProcessById((int)pid))
            {
                exe = p.ProcessName + ".exe"; app = p.ProcessName;
                string d = p.MainModule.FileVersionInfo.FileDescription;
                if (!string.IsNullOrWhiteSpace(d)) app = d.Trim();
            }
        }
        catch (ArgumentException) { } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
    }

    static void Frames()
    {
        ProcessStartInfo i = new ProcessStartInfo(Path.Combine(Dir, "PresentMon.exe"), "--output_stdout --stop_existing_session --session_name MonitorTablet --no_console_stats --no_track_gpu --no_track_input --no_track_display");
        i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true;
        using (pm = Process.Start(i))
        {
            string s; int app = -1, pid = -1;
            while ((s = pm.StandardOutput.ReadLine()) != null)
            {
                string[] c = s.Split(',');
                if (app < 0) { app = Array.IndexOf(c, "Application"); pid = Array.IndexOf(c, "ProcessID"); if (pid < 0) app = -1; continue; }
                if (c.Length <= pid) continue;
                lock (gate)
                {
                    Dictionary<string, int> by;
                    if (!presents.TryGetValue(c[app], out by)) presents[c[app]] = by = new Dictionary<string, int>();
                    int n; by.TryGetValue(c[pid], out n); by[c[pid]] = n + 1;
                }
            }
        }
    }
}
