// Croac: usa la tablet como segundo monitor. Crea un monitor virtual de 800x640, lo envia por USB y manda los datos de la PC.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MonitorTablet
{
    static class Program
    {
        const string App = "local.monitortablet/.MainActivity";
        static volatile string Serial = "";      // la tablet; se guarda en tablet.txt la primera vez que aparece
        static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
        static readonly VirtualDisplay display = new VirtualDisplay();
        static readonly object displayGate = new object();
        static volatile Screens screen;
        static volatile bool quit;
        static volatile TcpClient video, control;
        static Touch touch;
        static IntPtr job;
        static long frames, bytes;

        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr a, string n);
        [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr j, int c, byte[] i, int n);
        [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr j, IntPtr p);

        public static void Log(string s)
        {
            lock (Dir)
                try
                {
                    string f = Path.Combine(Dir, "registro.txt");
                    if (File.Exists(f) && new FileInfo(f).Length > 500000) File.Delete(f);
                    File.AppendAllText(f, DateTime.Now.ToString("HH:mm:ss.fff ") + s + "\r\n");
                }
                catch (IOException) { }
        }

        [STAThread]
        static void Main()
        {
            bool first;
            using (Mutex one = new Mutex(true, "MonitorTabletUnico", out first))
            using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, "CroacAbrir"))
            {
                if (!first) { show.Set(); return; }   // ya esta en marcha: abre su ventana
                SetProcessDpiAwarenessContext(new IntPtr(-4));
                // ffmpeg se cierra junto con este programa, pase lo que pase.
                job = CreateJobObject(IntPtr.Zero, null);
                byte[] lim = new byte[144]; BitConverter.GetBytes(0x2000).CopyTo(lim, 16);
                SetInformationJobObject(job, 9, lim, lim.Length);
                touch = new Touch(delegate { return screen; });
                cursor = new CursorSender(delegate { return screen; }, Send); Encaje.Empezar(delegate { return screen; });
                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal;
                Log("inicio");
                Go(AdbLoop); Go(VideoLoop); Go(ControlLoop); Go(StatsLoop); Go(Sonido.Bucle); Go(Sonido.Seguir);
                Ajustes.Cambio += Changed;
                Microsoft.Win32.SystemEvents.SessionSwitch += delegate(object o, Microsoft.Win32.SessionSwitchEventArgs e)
                {
                    if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) locked = true;
                    else if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock) locked = false;
                    else return;
                    Order("oscuro", locked && Ajustes.Si("oscurecer") ? 1 : 0);
                };

                SetProcessShutdownParameters(0x3FF, 0);   // de los primeros en enterarse, antes de que se cierre adb
                Microsoft.Win32.SystemEvents.SessionEnding += delegate(object o, Microsoft.Win32.SessionEndingEventArgs e) { Ending(e.Reason == Microsoft.Win32.SessionEndReasons.Logoff); };
                Microsoft.Win32.SystemEvents.PowerModeChanged += delegate(object o, Microsoft.Win32.PowerModeChangedEventArgs e) { if (e.Mode == Microsoft.Win32.PowerModes.Suspend && Ajustes.Si("dormir")) Dormir(false, "La PC se suspende"); };

                using (NotifyIcon tray = new NotifyIcon())
                {
                    ContextMenuStrip menu = new ContextMenuStrip();
                    ToolStripItem open = menu.Items.Add("Configurar", null, delegate { Ventana.Abrir(); });
                    open.Font = new Font(open.Font, FontStyle.Bold);
                    menu.Items.Add("Girar la tablet", null, delegate { Order("posicion", (Estado.Posicion + 1) % 4); });
                    menu.Items.Add("Cambiar de estilo", null, delegate { Order("estilo", (Estado.Estilo + 1) % Estado.Estilos.Length); });
                    menu.Items.Add(new ToolStripSeparator());
                    menu.Items.Add("Cerrar Croac", null, delegate { Application.Exit(); });
                    tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); tray.Text = "Croac"; tray.ContextMenuStrip = menu; tray.Visible = true;
                    tray.MouseClick += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Ventana.Abrir(); };
                    using (Control ui = new Control())
                    {
                        IntPtr h = ui.Handle;
                        ThreadPool.RegisterWaitForSingleObject(show, delegate { try { ui.BeginInvoke(new Action(Ventana.Abrir)); } catch (InvalidOperationException) { } }, null, -1, false);
                        Application.Run();
                    }
                    tray.Visible = false;
                }
                quit = true; touch.Release(); Sonido.Devolver();
                lock (displayGate) display.Remove();
                Log("fin");
            }
        }

        // ---- ajustes
        static volatile bool locked;
        [DllImport("kernel32.dll")] static extern bool SetProcessShutdownParameters(uint level, uint flags);
        static DateTime ending = DateTime.MinValue;
        /// Windows se apaga, se reinicia o cierra la sesion: avisa a la tablet mientras el cable todavia responde.
        static void Ending(bool logoff)
        {
            Sonido.Devolver();
            bool off = !logoff && Ajustes.Si("apagar") && Ajustes.EnHorario(DateTime.Now) && !Reinicio();
            if (off || Ajustes.Si("dormir")) Dormir(off, "Windows se cierra");
        }
        /// Suspende la tablet, como una pulsacion de su boton de encendido, o la apaga del todo.
        static void Dormir(bool off, string why)
        {
            ending = DateTime.UtcNow;       // durante un rato no se vuelve a despertar la tablet
            Log(why + ": la tablet se " + (off ? "apaga" : "suspende"));
            Order("dormir", 1);             // la app suelta los audifonos y vuelve al menu de la tablet
            // La orden queda en marcha dentro de la tablet, aunque el cable deje de responder enseguida. Sin la espera final, a veces se corta antes de arrancar.
            try { Directo("setsid nohup sh -c 'sleep 0.5; " + (off ? "svc power shutdown; sleep 15; reboot -p" : "input keyevent 223") + "' >/dev/null 2>&1 </dev/null & sleep 0.2"); }
            catch (Exception e) { Log("aviso a la tablet: " + e.Message); }
            Thread.Sleep(400);              // da tiempo a que el aviso salga por USB
        }
        /// Una orden al servicio adb sin abrir adb.exe: con Windows cerrandose ya no se pueden abrir programas.
        static void Directo(string cmd)
        {
            if (Serial == "") return;
            using (TcpClient c = new TcpClient())
            {
                if (!c.ConnectAsync(IPAddress.Loopback, 5037).Wait(1000)) throw new IOException("adb no responde");
                c.ReceiveTimeout = c.SendTimeout = 1500; NetworkStream n = c.GetStream(); byte[] r = new byte[4];
                foreach (string s in new[] { "host:transport:" + Serial, "exec:" + cmd })
                {
                    byte[] b = Encoding.UTF8.GetBytes(s), h = Encoding.ASCII.GetBytes(b.Length.ToString("x4")); n.Write(h, 0, 4); n.Write(b, 0, b.Length);
                    Flv.Full(n, r, 4); if (Encoding.ASCII.GetString(r) != "OKAY") throw new IOException("adb rechazo la orden");
                }
                while (n.Read(r, 0, 4) > 0) { }     // hasta que la tablet la haya puesto en marcha
            }
        }
        /// Windows anota si es apagado o reinicio (suceso 1074) justo antes de avisar a los programas. 1075: alguien lo cancelo.
        static bool Reinicio()
        {
            try
            {
                System.Diagnostics.Eventing.Reader.EventLogQuery q = new System.Diagnostics.Eventing.Reader.EventLogQuery("System", System.Diagnostics.Eventing.Reader.PathType.LogName, "*[System[(EventID=1074 or EventID=1075) and TimeCreated[timediff(@SystemTime) <= 3600000]]]");
                q.ReverseDirection = true;
                using (System.Diagnostics.Eventing.Reader.EventLogReader l = new System.Diagnostics.Eventing.Reader.EventLogReader(q))
                using (System.Diagnostics.Eventing.Reader.EventRecord e = l.ReadEvent())
                {
                    if (e == null || e.Id != 1074 || e.Properties.Count < 5) return false;
                    string t = ("" + e.Properties[4].Value).ToLowerInvariant();      // en el idioma de Windows
                    foreach (string p in new[] { "rein", "restart", "reboot", "neu", "red\u00e9m", "riavv" }) if (t.Contains(p)) return true;
                }
            }
            catch (Exception e) { Log("tipo de apagado: " + e.Message); }
            return false;
        }
        static volatile Process encoder;
        /// Manda a la tablet el reparto de la pantalla; si no cambia, ella lo ignora.
        public static void Repartir() { string z = Zonas.Orden(); if (z != null) Send(z); }
        public static void Order(string name, int value) { Send("K " + name + " " + value); }
        static void Changed(string k)
        {
            if (k == "pulso" || k == "letra" || k == "brillo" || k == "inactividad" || k == "sonido" || k == "modo" || k == "volumen" || k == "volcable") Order(k, Ajustes.De(k));
            else if (k == "panel") Repartir();
            else if (k == "calidad" || k == "procesador") Restart();
            else if (k == "resolucion" || k == "nitidez") { TcpClient v = video; if (v != null) v.Close(); }      // la tablet vuelve a llamar y recibe el tamano nuevo
            else if (k == "tactil") touch.Release();
            refresh = true;
        }
        /// Vuelve a empezar la transmision de video; tarda menos de un segundo.
        public static void Restart()
        {
            Process p = encoder;
            try { if (p != null && !p.HasExited) p.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
        }
        public static void Reboot() { ThreadPool.QueueUserWorkItem(delegate { Adb("-s " + Serial + " reboot"); }); }

        static void Go(ThreadStart f)
        {
            Thread t = new Thread(delegate() { while (!quit) { try { f(); } catch (Exception e) { Log(f.Method.Name + ": " + e.Message); } Thread.Sleep(1000); } });
            t.IsBackground = true; t.Start();
        }

        // ---- USB
        static string Adb(string args) { return Adb(args, 12000); }
        static string Adb(string args, int max)
        {
            ProcessStartInfo i = new ProcessStartInfo(Path.Combine(Dir, "adb.exe"), args);
            i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true;
            using (Process p = Process.Start(i))
            {
                StringBuilder o = new StringBuilder();
                p.OutputDataReceived += delegate(object x, DataReceivedEventArgs e) { if (e.Data != null) lock (o) o.Append(e.Data).Append('\n'); };
                p.BeginOutputReadLine();
                if (!p.WaitForExit(max)) { p.Kill(); Log("adb no responde: " + args); }
                else Thread.Sleep(50);
                lock (o) return o.ToString();
            }
        }
        /// Busca la tablet entre lo conectado por USB: la de siempre, o el primer equipo que tenga la app de Croac.
        static bool Hallar()
        {
            string f = Path.Combine(Dir, "tablet.txt"), todos = Adb("devices");
            if (Serial == "" && File.Exists(f)) Serial = File.ReadAllText(f).Trim();
            if (Serial != "")
            {
                if (todos.Contains(Serial + "\tdevice")) return true;
                Estado.Aviso = todos.Contains(Serial + "\tunauthorized") ? "Mira la tablet y acepta el permiso de depuraci\u00f3n USB." : "Conecta tu tablet por USB. Si ahora usas otra, pulsa \u00abUsar otra tablet\u00bb.";
                return false;
            }
            bool hay = false, nueva = false;
            foreach (string l in todos.Split('\n'))
            {
                string[] q = l.Split('\t'); if (q.Length != 2) continue; string e = q[1].Trim(); hay = true;
                if (e == "unauthorized") { Estado.Aviso = "Mira la tablet y acepta el permiso de depuraci\u00f3n USB."; continue; }
                if (e != "device") { Estado.Aviso = "La tablet est\u00e1 enchufada pero no responde. Desconecta y conecta el cable."; continue; }
                if (!Adb("-s " + q[0] + " shell pm path local.monitortablet").Contains("package:"))
                {
                    if (Estado.Nueva != q[0]) { string m = Adb("-s " + q[0] + " shell getprop ro.product.model").Trim(); Estado.NuevaNombre = m.Length > 0 ? m : "Equipo Android"; Estado.Nueva = q[0]; }
                    nueva = true; continue;
                }
                Serial = q[0]; File.WriteAllText(f, Serial); Log("tablet encontrada"); Estado.Aviso = Estado.Nueva = ""; return true;
            }
            if (!nueva) Estado.Nueva = "";
            if (nueva) Estado.Aviso = ""; else if (!hay) Estado.Aviso = "No veo ninguna tablet. Con\u00e9ctala por USB con la depuraci\u00f3n USB activada.";
            return false;
        }
        /// Pone la app en un equipo nuevo. El programa lo encontrara solo unos segundos despues.
        public static void Instalar()
        {
            string s = Estado.Nueva; if (s == "" || Estado.Instalando) return; Estado.Instalando = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string r = Adb("-s " + s + " install -r \"" + Path.Combine(Dir, "Croac.apk") + "\"", 120000); Log("instalar: " + r.Trim().Replace("\n", " "));
                    Estado.Aviso = r.Contains("Success") ? "Instalada. Conectando\u2026" : "La tablet no acept\u00f3 la app. Desbloquea su pantalla y vuelve a intentarlo.";
                    if (r.Contains("Success")) Estado.Nueva = "";
                }
                catch (Exception e) { Log("instalar: " + e.Message); }
                finally { Estado.Instalando = false; }
            });
        }
        /// Olvida la tablet actual para usar otra.
        public static void Olvidar()
        {
            Serial = ""; try { File.Delete(Path.Combine(Dir, "tablet.txt")); } catch (IOException) { }
            TcpClient a = video, b = control; if (a != null) a.Close(); if (b != null) b.Close();
        }
        static void AdbLoop()
        {
            // El servicio adb se arranca aparte: si hereda nuestra salida, la lectura no termina nunca.
            ProcessStartInfo server = new ProcessStartInfo(Path.Combine(Dir, "adb.exe"), "start-server");
            server.UseShellExecute = true; server.WindowStyle = ProcessWindowStyle.Hidden;
            using (Process p = Process.Start(server)) p.WaitForExit(10000);
            while (!quit)
            {
                // Si alguien cancela el apagado, a los 30 s la tablet vuelve a ser monitor.
                if ((video == null || control == null) && (DateTime.UtcNow - ending).TotalSeconds > 30)
                {
                    if (Hallar())
                    {
                        string s = "-s " + Serial + " ";
                        Adb(s + "reverse tcp:27510 tcp:27510"); Adb(s + "reverse tcp:27511 tcp:27511"); Adb(s + "reverse tcp:27513 tcp:27513");
                        Thread.Sleep(2500);
                        if (video == null && control == null) Adb(s + "shell \"pm grant local.monitortablet android.permission.WRITE_SECURE_SETTINGS; pm grant local.monitortablet android.permission.ACCESS_FINE_LOCATION; appops set local.monitortablet WRITE_SETTINGS allow; input keyevent KEYCODE_WAKEUP; am start -n " + App + "\"");
                    }
                }
                Thread.Sleep(3000);
            }
        }

        // ---- monitor virtual
        static Screens EnsureDisplay()
        {
            lock (displayGate)
            {
                display.Add(); bool otra = false;
                for (int i = 0; i < 40; i++)
                {
                    Screens s = Screens.Find();
                    if (s != null)
                    {
                        if (s.Width != VirtualDisplay.W || s.Height != VirtualDisplay.H) {
                            int hr = s.SetMode(); Log("modo " + s.Width + "x" + s.Height + " a " + VirtualDisplay.W + "x" + VirtualDisplay.H + ": " + hr);
                            // Queda vivo un monitor anterior con otras medidas (Croac se reinicio deprisa): se crea de nuevo, una sola vez.
                            if (hr != 0 && !otra) { otra = true; display.Remove(); Thread.Sleep(700); display.Add(); Thread.Sleep(300); continue; }
                            for (int k = 0; k < 40 && ((s = Screens.Find()) == null || s.Width != VirtualDisplay.W || s.Height != VirtualDisplay.H); k++) Thread.Sleep(25); }
                        if (s != null && s.Width == VirtualDisplay.W && !VirtualDisplay.Escalar(s.Name)) { Log("Windows no deja cambiar la escala: sin alta nitidez"); display.Add(); continue; }
                        if (s != null) { screen = s; return s; }
                    }
                    if (i == 15) Screens.Extend();
                    Thread.Sleep(200);
                }
                throw new InvalidOperationException("Windows no activo el monitor virtual");
            }
        }

        // ---- video
        static void VideoLoop()
        {
            TcpListener l = new TcpListener(IPAddress.Loopback, 27510); l.Start();
            try
            {
                while (!quit)
                {
                    // Si la tablet se va, el monitor se retira y Windows devuelve las ventanas al principal.
                    DateTime t = DateTime.UtcNow;
                    while (!l.Pending())
                    {
                        if (screen != null && (DateTime.UtcNow - t).TotalSeconds > 15) { lock (displayGate) { display.Remove(); screen = null; } Log("monitor retirado"); }
                        Thread.Sleep(100);
                        if (quit) return;
                    }
                    using (TcpClient c = l.AcceptTcpClient())
                    {
                        c.NoDelay = true; c.SendBufferSize = 65536; c.SendTimeout = 5000; video = c;
                        try
                        {
                            // Lo primero que envia la tablet es su posicion: 0 vertical, 1 acostada (camara a la derecha), 2 de cabeza, 3 acostada (camara a la izquierda).
                            // y cuanto mide la zona de Windows en su pantalla.
                            byte[] pos = new byte[5]; c.ReceiveTimeout = 5000; Flv.Full(c.GetStream(), pos, 5); c.ReceiveTimeout = 0;
                            int zw = pos[1] << 8 | pos[2], zh = pos[3] << 8 | pos[4]; if (zw < 64 || zh < 64) throw new IOException("medidas imposibles");
                            Log("tablet conectada, posicion " + pos[0] + ", zona de " + zw + "x" + zh);
                            touch.Release();
                            lock (displayGate) VirtualDisplay.Size(zw, zh);
                            // Primero, el tamano de la imagen que viaja y el del monitor (para colocar el cursor).
                            byte[] med = new byte[8]; int[] mv = { VirtualDisplay.EW, VirtualDisplay.EH, VirtualDisplay.W, VirtualDisplay.H };
                            for (int i = 0; i < 4; i++) { med[i * 2] = (byte)(mv[i] >> 8); med[i * 2 + 1] = (byte)mv[i]; }
                            c.GetStream().Write(med, 0, 8);
                            while (!quit) Stream(c.GetStream());
                        }
                        catch (IOException e) { Log("video: " + e.Message); }
                        finally { video = null; }
                    }
                }
            }
            finally { l.Stop(); }
        }

        static void Stream(NetworkStream net)
        {
            DateTime began = DateTime.UtcNow;
            Screens s = EnsureDisplay(); int a, o;
            if (!s.Dxgi(out a, out o)) { Log("DXGI no ve " + s.Name); Thread.Sleep(1000); net.Write(new byte[0], 0, 0); return; }
            Log("video de " + s.Name + " en " + s.X + "," + s.Y + " a " + VirtualDisplay.HZ + " Hz (adaptador " + a + ", salida " + o + ")");
            Video.Run(s, a, o, Path.Combine(Dir, "ffmpeg.exe"), net, delegate(int n) { frames++; bytes += n; }, Log,
                delegate(Process p) { encoder = p; AssignProcessToJobObject(job, p.Handle); }, true);
            // Si falla nada mas empezar, espera mas para no reintentar sin parar.
            Thread.Sleep((DateTime.UtcNow - began).TotalSeconds < 3 ? 3000 : 300);
        }

        // ---- datos y toques
        static readonly object sendGate = new object();
        static bool Send(string line)
        {
            TcpClient c = control; if (c == null) return false;
            byte[] b = Encoding.UTF8.GetBytes(line + "\n");
            try { lock (sendGate) c.GetStream().Write(b, 0, b.Length); return true; }
            catch (IOException) { c.Close(); } catch (InvalidOperationException) { }
            return false;
        }
        static CursorSender cursor;
        static volatile string tablet = "";
        static void ControlLoop()
        {
            TcpListener l = new TcpListener(IPAddress.Loopback, 27511); l.Start();
            try
            {
                while (!quit)
                    using (TcpClient c = l.AcceptTcpClient())
                    {
                        c.NoDelay = true; c.SendTimeout = 3000; control = c; cursor.Reset(); Estado.Conectada = true;
                        foreach (string k in new[] { "inactividad", "modo", "volumen", "volcable", "sonido" }) Order(k, Ajustes.De(k)); Sonido.Reenviar = true; Order("pulso", Ajustes.De("pulso")); Order("letra", Ajustes.De("letra")); if (Ajustes.De("brillo") > 0) Order("brillo", Ajustes.De("brillo"));
                        Order("oscuro", locked && Ajustes.Si("oscurecer") ? 1 : 0); refresh = true;
                        try
                        {
                            NetworkStream n = c.GetStream(); byte[] m = new byte[6];
                            while (true) { Flv.Full(n, m, 6); 
                                if (m[0] == 10) Extras.PlayPause();
                                else if (m[0] == 23) { Estado.Estilo = m[2]; Estado.Posicion = m[3]; Estado.Brillo = m[4] << 8 | m[5]; }
                                else if (m[0] == 20) { Estado.Decodificador = m[2] << 8 | m[3]; tablet = string.Format("decodificador {0:0.0} ms (max {1:0})", (m[2] << 8 | m[3]) / 10.0, m[4] << 8 | m[5]); }
                                else if (m[0] == 27) { Zonas.Pantalla(m[2] << 8 | m[3], m[4] << 8 | m[5]); Repartir(); }
                                else if (m[0] == 32) { byte[] t = new byte[m[2] << 8 | m[3]]; Flv.Full(n, t, t.Length); Estado.Modelo = Encoding.UTF8.GetString(t); }
                                else if (m[0] == 26) { Estado.Corriente = (m[2] << 8 | m[3]) - 32768; Estado.Bateria = m[4] << 8 | m[5]; }
                                else if (m[0] == 28) Estado.LetraMax = Math.Max(100, m[4] << 8 | m[5]);      // hasta donde puede crecer la letra en este estilo
                                else if (m[0] == 24) { Estado.Retraso = m[2] << 8 | m[3]; Estado.Cortes = m[4] << 8 | m[5]; }
                                else if (m[0] == 25) Ajustes.Pon(m[3] == 1 ? "volcable" : "volumen", m[4] << 8 | m[5]);     // lo cambiaron en la tablet o en los audifonos
                                else if (m[0] == 31) { byte[] t = new byte[m[2] << 8 | m[3]]; Flv.Full(n, t, t.Length); Estado.Bluetooth = Encoding.UTF8.GetString(t); }
                                else if (m[0] == 30) { byte[] t = new byte[m[2] << 8 | m[3]]; Flv.Full(n, t, t.Length); Estado.Audifonos = Encoding.UTF8.GetString(t); Sonido.Reenviar = true; Estado.Retraso = 0; if (t.Length > 0) Log("audifonos: " + Estado.Audifonos); }
                                else if (m[0] == 21) Send("E" + (m[2] << 24 | m[3] << 16 | m[4] << 8 | m[5]));
                                else if (m[0] == 22) { Estado.Cable = m[2] << 8 | m[3]; Log("tablet: " + tablet + ", ida y vuelta por cable " + (m[2] << 8 | m[3]) / 10.0 + " ms"); }
                                else if (Ajustes.Si("tactil")) touch.Event(m[0], m[1], m[2] << 8 | m[3], m[4] << 8 | m[5]); }
                        }
                        catch (IOException) { }
                        finally { control = null; Estado.Conectada = false; Estado.Audifonos = ""; Estado.Bluetooth = "0\t0\t0\t"; touch.Release(); }
                    }
            }
            finally { l.Stop(); }
        }

        static volatile bool refresh;
        static void StatsLoop()
        {
            PanelTablet.Stats s = new PanelTablet.Stats(); Extras x = new Extras(); CultureInfo es = new CultureInfo("es-MX");
            Stopwatch data = Stopwatch.StartNew(), alive = Stopwatch.StartNew(), rate = Stopwatch.StartNew(), log = Stopwatch.StartNew();
            long b1 = 0, f1 = 0, f30 = 0, b30 = 0; int minute = -1;
            s.Update();
            while (!quit)
            {
                Thread.Sleep(100);
                if (rate.ElapsedMilliseconds >= 1000) { Estado.Cuadros = (int)((frames - f1) * 1000 / rate.ElapsedMilliseconds); Estado.Caudal = (int)((bytes - b1) * 8 / 1000 * 1000 / Math.Max(1, rate.ElapsedMilliseconds)); b1 = bytes; f1 = frames; rate.Restart(); Ajustes.Releer(); }
                if (log.ElapsedMilliseconds >= 30000)
                {
                    if (video != null) Log(string.Format("{0} cuadros/s, {1} KB/s, toques {2} ok {3} fallidos (error {4})", (frames - f30) / 30, (bytes - b30) / 30720, touch.Injected, touch.Failed, touch.LastError));
                    f30 = frames; b30 = bytes; log.Restart();
                }
                if (control == null) continue;
                if (alive.ElapsedMilliseconds >= 2000) { Send(""); alive.Restart(); }   // la tablet espera noticias aunque los datos vayan despacio
                // Los datos siguen el ritmo elegido; el reloj, en cambio, siempre cambia a tiempo.
                if (data.ElapsedMilliseconds < Ajustes.De("datos") * 1000 - 260 && !refresh && DateTime.Now.Minute == minute) continue;
                refresh = false; data.Restart();
                s.Update(); Thread.Sleep(200);                                          // da tiempo a que responda la tarjeta grafica
                DateTime d = DateTime.Now; minute = d.Minute;
                Send(string.Format(CultureInfo.InvariantCulture,
                    "{{\"time\":\"{0}\",\"date\":\"{1}\",\"cores\":{2},\"cpu\":{3:0.0},\"gpu\":{4:0.0},\"gpuT\":{5:0},\"ram\":{6:0.0},\"ramU\":{7:0.0},\"ramT\":{8:0},\"disk\":{9:0.0},\"diskF\":{10:0},\"down\":{11:0},\"up\":{12:0},{13}}}",
                    d.ToString(Ajustes.Si("hora24") ? "HH:mm" : "hh:mm", CultureInfo.InvariantCulture), d.ToString("dddd d 'de' MMMM", es), Environment.ProcessorCount, s.Cpu, s.Gpu, s.GpuTemp,
                    s.Ram, s.RamUsedGb, s.RamTotalGb, s.Disk, s.DiskFreeGb, s.Down, s.Up, x.Json()));
            }
        }
    }

    // Lee el video de ffmpeg cuadro a cuadro, sin esperar al siguiente, y lo reenvia con su tamano.
    static class Flv
    {
        static readonly byte[] Start = { 0, 0, 0, 1 };
        public static void Full(Stream s, byte[] b, int n)
        {
            for (int o = 0; o < n; ) { int r = s.Read(b, o, n - o); if (r <= 0) throw new EndOfStreamException(); o += r; }
        }
        public static void Pump(Stream i, Stream o, Action<int> sent)
        {
            byte[] h = new byte[13], t = new byte[11], tail = new byte[4], cfg = new byte[0], d = new byte[1 << 18];
            Full(i, h, 13);
            MemoryStream m = new MemoryStream();
            while (true)
            {
                Full(i, t, 11);
                int n = t[1] << 16 | t[2] << 8 | t[3];
                if (n > d.Length) d = new byte[n];
                Full(i, d, n); Full(i, tail, 4);
                if (t[0] != 9 || n < 5) continue;
                m.SetLength(0); m.Write(tail, 0, 4); // hueco para el tamano
                if (d[1] == 0)
                {
                    MemoryStream c = new MemoryStream(); int p = 10, k = d[p++] & 31;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        for (; k > 0; k--) { int l = d[p] << 8 | d[p + 1]; byte[] u = new byte[l]; Buffer.BlockCopy(d, p + 2, u, 0, l); u = Sps.NoReorder(u); c.Write(Start, 0, 4); c.Write(u, 0, u.Length); p += 2 + l; }
                        if (pass == 0) k = d[p++];
                    }
                    cfg = c.ToArray(); continue;
                }
                if (d[1] != 1) continue;
                if (d[0] >> 4 == 1) m.Write(cfg, 0, cfg.Length);
                for (int p = 5; p + 4 <= n; )
                {
                    int l = d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3];
                    m.Write(Start, 0, 4); m.Write(d, p + 4, l); p += 4 + l;
                }
                byte[] b = m.GetBuffer(); int z = (int)m.Length - 4;
                b[0] = (byte)(z >> 24); b[1] = (byte)(z >> 16); b[2] = (byte)(z >> 8); b[3] = (byte)z;
                o.Write(b, 0, z + 4); sent(z);
            }
        }
    }
}
