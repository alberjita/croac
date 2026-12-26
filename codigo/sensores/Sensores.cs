// Lector con permisos de administrador: temperatura del procesador y FPS del programa en primer plano.
// Solo escribe en 127.0.0.1:27512; no acepta ordenes de nadie.
using System;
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
    static readonly Cuadros cuadros = new Cuadros();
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
            string app = "", exe = ""; Foreground(ref exe, ref app);
            line = string.Format(CultureInfo.InvariantCulture, "{0:0};{1};{2}", t, exe.Length == 0 ? -1 : cuadros.De(exe, DateTime.UtcNow), app.Replace(';', ' ').Replace('\n', ' '));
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
        ProcessStartInfo i = new ProcessStartInfo(Path.Combine(Dir, "PresentMon.exe"), "--output_stdout --v1_metrics --stop_existing_session --session_name MonitorTablet --no_console_stats --no_track_gpu --no_track_input --no_track_display");
        i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true;
        using (pm = Process.Start(i))
        {
            string s; cuadros.Vaciar();
            while ((s = pm.StandardOutput.ReadLine()) != null) cuadros.Linea(s, DateTime.UtcNow);
        }
    }
}
