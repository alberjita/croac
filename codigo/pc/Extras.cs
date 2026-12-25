// Datos adicionales: sensores, internet, musica y el programa que mas procesador usa.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Control;

namespace MonitorTablet
{
    class Extras
    {
        volatile string sensors = "-1;-1;", song = "", artist = "", top = "", net = "";
        volatile int ping = -1, topV; volatile bool playing;

        public Extras() { Go(Sensors, delegate { return 5000; }); Go(Internet, delegate { return Ajustes.De("internet") * 1000; }); Go(Music, delegate { return 2000; }); Go(Busiest, delegate { return 3000; }); }

        static void Go(Action f, Func<int> every)
        {
            Thread t = new Thread(delegate() { while (true) { try { f(); } catch (Exception e) { Program.Log(f.Method.Name + ": " + e.Message); Thread.Sleep(20000); } for (int w = 0; w < every(); w += 250) Thread.Sleep(250); } });
            t.IsBackground = true; t.Start();
        }

        void Sensors()
        {
            try
            {
                using (TcpClient c = new TcpClient("127.0.0.1", 27512))
                {
                    c.ReceiveTimeout = 5000;
                    StreamReader r = new StreamReader(c.GetStream(), Encoding.UTF8); string s;
                    while ((s = r.ReadLine()) != null) sensors = s;
                }
            }
            catch (SocketException) { } catch (IOException) { }
            sensors = "-1;-1;";
        }

        void Internet()
        {
            using (Ping p = new Ping())
                try { PingReply r = p.Send("1.1.1.1", 2000); ping = r.Status == IPStatus.Success ? (int)r.RoundtripTime : -1; }
                catch (PingException) { ping = -1; }
            foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
                if (n.OperationalStatus == OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Count > 0)
                { net = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "Wi-Fi" : "Ethernet"; break; }
        }

        static T Wait<T>(IAsyncOperation<T> o)
        {
            for (int i = 0; i < 100 && o.Status == AsyncStatus.Started; i++) Thread.Sleep(20);
            if (o.Status != AsyncStatus.Completed) throw new TimeoutException("Windows no respondio");
            return o.GetResults();
        }
        GlobalSystemMediaTransportControlsSessionManager media;
        void Music()
        {
            if (media == null) media = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
            GlobalSystemMediaTransportControlsSession s = media.GetCurrentSession();
            if (s == null) { song = artist = ""; return; }
            playing = s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            GlobalSystemMediaTransportControlsSessionMediaProperties m = Wait(s.TryGetMediaPropertiesAsync());
            song = m.Title ?? ""; artist = m.Artist ?? "";
        }
        [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
        public static void PlayPause() { keybd_event(0xB3, 0, 0, UIntPtr.Zero); keybd_event(0xB3, 0, 2, UIntPtr.Zero); }

        Dictionary<int, double> before = new Dictionary<int, double>(); DateTime at = DateTime.UtcNow;
        readonly Dictionary<string, string> names = new Dictionary<string, string>();
        void Busiest()
        {
            Dictionary<int, double> now = new Dictionary<int, double>(); Dictionary<string, double> by = new Dictionary<string, double>(); string best = null, path = null;
            foreach (Process p in Process.GetProcesses())
                using (p)
                {
                    if (p.Id == 0) continue;
                    try
                    {
                        double t = p.TotalProcessorTime.TotalMilliseconds, old; now[p.Id] = t;
                        if (!before.TryGetValue(p.Id, out old)) continue;
                        double sum; by.TryGetValue(p.ProcessName, out sum); by[p.ProcessName] = sum += t - old;
                        if (best == null || sum > by[best])
                        {
                            best = p.ProcessName;
                            if (!names.ContainsKey(best)) { try { path = p.MainModule.FileVersionInfo.FileDescription; } catch (System.ComponentModel.Win32Exception) { path = null; } names[best] = string.IsNullOrWhiteSpace(path) ? best : path.Trim(); }
                        }
                    }
                    catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
                }
            double ms = (DateTime.UtcNow - at).TotalMilliseconds; at = DateTime.UtcNow; before = now;
            if (best == null) return;
            topV = (int)Math.Round(100 * by[best] / ms / Environment.ProcessorCount); top = names[best];
        }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        static string Q(string s)
        {
            StringBuilder b = new StringBuilder("\"");
            foreach (char c in s) if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c >= ' ') b.Append(c);
            return b.Append('"').ToString();
        }
        public string Json()
        {
            string[] s = sensors.Split(new[] { ';' }, 3);
            // Las apps de la Tienda comparten un mismo proceso: su nombre real es el titulo de la ventana.
            if (s[2] == "Application Frame Host") { StringBuilder w = new StringBuilder(200); GetWindowText(GetForegroundWindow(), w, 200); s[2] = w.ToString(); }
            return string.Format(CultureInfo.InvariantCulture, "\"cpuT\":{0},\"fps\":{1},\"app\":{2},\"ping\":{3},\"net\":{4},\"song\":{5},\"artist\":{6},\"playing\":{7},\"top\":{8},\"topV\":{9}",
                s[0], s[1], Q(s[2].Length == 0 ? "Escritorio" : s[2]), ping, Q(net), Q(Ajustes.Si("musica") ? song : ""), Q(artist), playing ? "true" : "false", Q(Ajustes.Si("programa") ? top : ""), topV);
        }
    }
}
