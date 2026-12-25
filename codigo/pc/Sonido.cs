// Sonido de la PC para los audifonos de la tablet: copia lo que suena en los programas, sin los efectos del dispositivo (Limpio.cs),
// o si Windows no lo permite, lo que sale por la salida predeterminada (WASAPI loopback),
// y lo manda sin comprimir por el cable, en bloques de 10 ms. Solo trabaja mientras la tablet tiene audifonos.
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;

namespace MonitorTablet
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr c);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice d);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [PreserveSig] int OpenPropertyStore(int a, out IntPtr s);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }
    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int mode, uint flags, long buffer, long period, [MarshalAs(UnmanagedType.LPArray)] byte[] format, IntPtr session);
        [PreserveSig] int GetBufferSize(out uint n);
        [PreserveSig] int GetStreamLatency(out long l);
        [PreserveSig] int GetCurrentPadding(out uint n);
        [PreserveSig] int IsFormatSupported(int mode, [MarshalAs(UnmanagedType.LPArray)] byte[] f, out IntPtr c);
        [PreserveSig] int GetMixFormat(out IntPtr f);
        [PreserveSig] int GetDevicePeriod(out long d, out long m);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr h);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    }
    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr d, out uint frames, out uint flags, out long pos, out long qpc);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        [PreserveSig] int A(IntPtr n); [PreserveSig] int B(IntPtr n); [PreserveSig] int C(out uint n);
        [PreserveSig] int D(float v, IntPtr g); [PreserveSig] int E(float v, IntPtr g); [PreserveSig] int F(out float v); [PreserveSig] int G(out float v);
        [PreserveSig] int H(uint c, float v, IntPtr g); [PreserveSig] int I(uint c, float v, IntPtr g); [PreserveSig] int J(uint c, out float v); [PreserveSig] int K(uint c, out float v);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr g);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }

    static class Sonido
    {
        public const int Puerto = 27513;
        static Guid idClient = new Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), idCapture = new Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), idVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
        // PCM de 16 bits, estereo, 48 kHz. Windows convierte si la salida usa otro formato.
        static readonly byte[] Formato = { 1, 0, 2, 0, 0x80, 0xBB, 0, 0, 0, 0xEE, 2, 0, 4, 0, 16, 0, 0, 0 };
        [DllImport("avrt.dll", CharSet = CharSet.Unicode)] static extern IntPtr AvSetMmThreadCharacteristics(string n, ref int i);
        [DllImport("avrt.dll")] static extern bool AvRevertMmThreadCharacteristics(IntPtr h);

        static void Ok(int hr, string que) { if (hr < 0) throw new COMException("sonido, " + que, hr); }
        static IMMDevice Salida(out string id)
        {
            IMMDeviceEnumerator e = (IMMDeviceEnumerator)new MMDeviceEnumerator(); IMMDevice d;
            Ok(e.GetDefaultAudioEndpoint(0, 0, out d), "sin salida predeterminada"); Ok(d.GetId(out id), "id"); return d;
        }

        /// Atiende a la tablet: cada conexion es "tengo audifonos, mandame el sonido".
        public static void Bucle()
        {
            TcpListener l = new TcpListener(IPAddress.Loopback, Puerto); l.Start();
            try
            {
                Devolver();                                  // por si la vez anterior se cerro de golpe con la PC en silencio
                while (true)
                    using (TcpClient c = l.AcceptTcpClient())
                    {
                        c.NoDelay = true; c.SendBufferSize = 7680; c.SendTimeout = 2000;
                        Program.Log("sonido: la tablet tiene audifonos");
                        try
                        {
                            while (Vivo(c))
                                try { Capturar(c.GetStream(), delegate { return Vivo(c); }); }
                                catch (COMException e) { Program.Log(e.Message + " 0x" + e.ErrorCode.ToString("X8")); Thread.Sleep(500); }
                        }
                        catch (IOException) { }
                        finally
                        {
                            // Al pasar de Bluetooth a cable la tablet vuelve a llamar enseguida: la PC no debe sonar entre medias.
                            for (int i = 0; i < 30 && !l.Pending(); i++) Thread.Sleep(50);
                            if (!l.Pending()) { Devolver(); Program.Log("sonido: fin"); }
                        }
                    }
            }
            finally { l.Stop(); }
        }
        static bool Vivo(TcpClient c) { try { return !(c.Client.Poll(0, SelectMode.SelectRead) && c.Client.Available == 0); } catch (SocketException) { return false; } catch (ObjectDisposedException) { return false; } }

        /// Copia el sonido hasta que cambie la salida de Windows o "sigue" diga que no.
        public static void Capturar(Stream o, Func<bool> sigue)
        {
            string id, otra; object x = null; int fallo; IMMDevice d = Salida(out id);
            // Los efectos de unos audifonos de PC (THX, sonido envolvente) mezclan canales y suenan mal en otros: mejor tomarlo antes.
            IAudioClient a = Limpio.Abrir(out fallo); bool puro = a != null;
            if (!puro) { Program.Log("sonido: sin captura limpia (0x" + fallo.ToString("X8") + "), se usa la salida de Windows"); Ok(d.Activate(ref idClient, 23, IntPtr.Zero, out x), "abrir"); a = (IAudioClient)x; }
            int task = 0; IntPtr mm = AvSetMmThreadCharacteristics("Pro Audio", ref task);
            using (AutoResetEvent hay = new AutoResetEvent(false))
                try
                {
                    // loopback + aviso por evento + conversion automatica de formato
                    Ok(a.Initialize(0, 0x00020000 | 0x00040000 | 0x80000000 | 0x08000000, 400000, 0, Formato, IntPtr.Zero), "iniciar");
                    Ok(a.SetEventHandle(hay.SafeWaitHandle.DangerousGetHandle()), "evento");
                    Ok(a.GetService(ref idCapture, out x), "captura"); IAudioCaptureClient k = (IAudioCaptureClient)x;
                    Ok(a.Start(), "arrancar");
                    byte[] b = new byte[7680]; int visto = Environment.TickCount - 1000, sono = visto + 1000, llego = sono;   // la primera revision, sin esperar
                    while (true)
                    {
                        hay.WaitOne(200);                    // en silencio Windows no entrega nada, y no se manda nada
                        uint n, f; IntPtr p; long pos, qpc;
                        if (puro && unchecked(Environment.TickCount - llego) > 5000) return;      // dejo de entregar: se vuelve a abrir
                        while (true)
                        {
                            Ok(k.GetNextPacketSize(out n), "leer"); if (n == 0) break; llego = Environment.TickCount;
                            Ok(k.GetBuffer(out p, out n, out f, out pos, out qpc), "leer");
                            int z = (int)n * 4; if (b.Length < z) b = new byte[z];
                            if ((f & 2) != 0) Array.Clear(b, 0, z); else Marshal.Copy(p, b, 0, z);
                            Ok(k.ReleaseBuffer(n), "leer");
                            // La captura limpia entrega ceros sin parar: tras 2 s de silencio no se manda nada y la tablet descansa.
                            bool algo = false; for (int i = 0; i < z && !algo; i++) algo = b[i] != 0;
                            if (algo) sono = Environment.TickCount; else if (unchecked(Environment.TickCount - sono) > 2000) continue;
                            o.Write(b, 0, z);
                        }
                        if (unchecked(Environment.TickCount - visto) > 500)
                        {
                            visto = Environment.TickCount;
                            if (!sigue()) return;
                            Marshal.ReleaseComObject(Salida(out otra));
                            Silenciar(d, id);
                            if (otra != id) { Program.Log("sonido: cambio la salida de Windows"); Devolver(); if (!puro) return; Marshal.ReleaseComObject(d); d = Salida(out id); }
                        }
                    }
                }
                finally
                {
                    a.Stop(); Marshal.ReleaseComObject(a); Marshal.ReleaseComObject(d);
                    if (mm != IntPtr.Zero) AvRevertMmThreadCharacteristics(mm);
                }
        }

        // ---- volumen de Windows. La captura es anterior a el, asi que se manda aparte y la tablet lo aplica al reproducir:
        // no se pierde calidad y responde al momento, sin esperar a lo que ya va de camino.
        public static volatile bool Reenviar;
        public static void Seguir()
        {
            IMMDevice d = null; IAudioEndpointVolume v = null; string id = null; int visto = Environment.TickCount - 5000, dicho = 1;
            while (true)
            {
                Thread.Sleep(40);
                if (Estado.Audifonos.Length == 0) { Thread.Sleep(200); dicho = 1; continue; }
                if (v == null || unchecked(Environment.TickCount - visto) > 1000)
                {
                    visto = Environment.TickCount; string otra; IMMDevice x = Salida(out otra);
                    if (otra != id) { d = x; id = otra; v = Volumen(d); } else Marshal.ReleaseComObject(x);
                }
                float db, barra; bool mudo; Ok(v.F(out db), "volumen"); Ok(v.G(out barra), "volumen"); Ok(v.GetMute(out mudo), "volumen");
                if (mudo && File.Exists(nota)) mudo = false;               // ese silencio lo puso Croac, no el usuario
                int n = mudo || barra <= 0.001f ? -10000 : (int)Math.Round(Math.Min(0, db) * 100);
                if (Reenviar) { Reenviar = false; dicho = 1; }
                if (n != dicho) { dicho = n; Program.Order("ganancia", n); }
            }
        }

        // ---- silencio en la PC mientras suenan los audifonos. La salida silenciada se apunta en un archivo para devolverla siempre.
        static readonly string nota = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "salida-silenciada.txt");
        static readonly object puerta = new object();
        static bool hecho;
        static IAudioEndpointVolume Volumen(IMMDevice d) { object x; Ok(d.Activate(ref idVolume, 23, IntPtr.Zero, out x), "volumen"); return (IAudioEndpointVolume)x; }
        static void Silenciar(IMMDevice d, string id)
        {
            lock (puerta)
            {
                bool quiero = Ajustes.Si("silenciar"), ya;
                if (quiero == hecho) return;
                if (!quiero) { Devolver(); return; }
                hecho = true;
                IAudioEndpointVolume v = Volumen(d);
                if (v.GetMute(out ya) >= 0 && !ya) { File.WriteAllText(nota, id); v.SetMute(true, IntPtr.Zero); }   // si ya estaba en silencio, es cosa del usuario
            }
        }
        public static void Devolver()
        {
            lock (puerta)
            {
                hecho = false;
                if (!File.Exists(nota)) return;
                try
                {
                    IMMDevice d; Ok(((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDevice(File.ReadAllText(nota).Trim(), out d), "salida anterior");
                    Volumen(d).SetMute(false, IntPtr.Zero);
                }
                catch (COMException e) { Program.Log(e.Message); return; }        // desconectada: se intentara la proxima vez
                File.Delete(nota);
            }
        }
    }
}
