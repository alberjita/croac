// Captura del monitor virtual con Desktop Duplication: entrega cada cuadro en cuanto Windows lo dibuja,
// en vez de muestrear a ritmo fijo. ffmpeg solo comprime (NVENC).
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Threading;

namespace MonitorTablet
{
    class Capture : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)] struct TEX { public int W, H, Mips, Array, Format, Count, Quality, Usage, Bind, Cpu, Misc; }
        [StructLayout(LayoutKind.Sequential)] struct MAP { public IntPtr Data; public int Row, Depth; }
        [StructLayout(LayoutKind.Sequential)] public struct INFO { public long Present, Mouse; public int Acc, Coal, Prot, X, Y, Visible, Meta, Shape; }
        [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid g, out IntPtr f);
        [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr ad, int type, IntPtr sw, int flags, IntPtr lv, int n, int sdk, out IntPtr dev, out int l, out IntPtr ctx);
        [DllImport("kernel32.dll")] static extern void RtlMoveMemory(IntPtr d, IntPtr s, IntPtr n);
        delegate int EnumF(IntPtr t, int i, out IntPtr o);
        delegate int DupF(IntPtr t, IntPtr dev, out IntPtr o);
        delegate int AcqF(IntPtr t, int ms, out INFO i, out IntPtr res);
        [StructLayout(LayoutKind.Sequential)] struct DUPDESC { public int W, H, Num, Den, Fmt, Scan, Scale, Rot, Sys; }
        delegate void TexDescF(IntPtr t, out TEX d);
        delegate void DescF(IntPtr t, out DUPDESC d);
        delegate int RelF(IntPtr t);
        delegate int TexF(IntPtr t, ref TEX d, IntPtr init, out IntPtr o);
        delegate int MapF(IntPtr t, IntPtr r, int sub, int type, int flags, out MAP m);
        delegate void UnmapF(IntPtr t, IntPtr r, int sub);
        delegate void CopyF(IntPtr t, IntPtr dst, IntPtr src);
        static T Fn<T>(IntPtr o, int slot) where T : class { return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), slot * IntPtr.Size), typeof(T)); }
        static void Ok(int hr, string w) { if (hr < 0) throw new IOException(w + " 0x" + hr.ToString("X8")); }

        IntPtr dev, ctx, dup, staging; readonly int w, h, rot; int sw, sh; bool held, turn;
        AcqF acquire; RelF release; MapF map; UnmapF unmap; CopyF copy;
        static Guid texId = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"), out1Id = new Guid("00cddea8-939b-4b83-a340-a685226666cc");
        public INFO Last;

        public Capture(int adapter, int output, int width, int height)
        {
            w = width; h = height;
            Guid g = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); IntPtr f, a, o, o1; int lvl;
            Ok(CreateDXGIFactory1(ref g, out f), "DXGI");
            Ok(Fn<EnumF>(f, 7)(f, adapter, out a), "adaptador");
            Ok(D3D11CreateDevice(a, 0, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out dev, out lvl, out ctx), "D3D11");
            Ok(Fn<EnumF>(a, 7)(a, output, out o), "salida");
            Ok(Marshal.QueryInterface(o, ref out1Id, out o1), "salida1");
            int hr = Fn<DupF>(o1, 22)(o1, dev, out dup);
            Marshal.Release(o1); Marshal.Release(o); Marshal.Release(a); Marshal.Release(f);
            Ok(hr, "duplicar");
            DUPDESC q; Fn<DescF>(dup, 7)(dup, out q); rot = q.Rot;
            acquire = Fn<AcqF>(dup, 8); release = Fn<RelF>(dup, 14); map = Fn<MapF>(ctx, 14); unmap = Fn<UnmapF>(ctx, 15); copy = Fn<CopyF>(ctx, 47);
        }

        /// Espera un cambio de imagen hasta ms y lo copia en dst. Falso si no hubo ninguno.
        public bool Next(int ms, byte[] dst)
        {
            IntPtr res, tex; Stopwatch t = Stopwatch.StartNew();
            while (true)
            {
                if (held) { release(dup); held = false; }
                int hr = acquire(dup, Math.Max(0, ms - (int)t.ElapsedMilliseconds), out Last, out res);
                if (hr == unchecked((int)0x887A0027)) return false;
                Ok(hr, "captura"); held = true;
                if (Last.Present != 0) break;
                Marshal.Release(res);                       // solo se movio el cursor: sigue esperando
                if (t.ElapsedMilliseconds >= ms) return false;
            }
            Ok(Marshal.QueryInterface(res, ref texId, out tex), "imagen");
            if (staging == IntPtr.Zero)
            {
                // Con el monitor rotado Windows entrega la imagen sin rotar: manda el tamano real de la textura.
                TEX t2; Fn<TexDescF>(tex, 10)(tex, out t2); sw = t2.W; sh = t2.H;
                turn = (rot == 2 || rot == 4) && sw == h && sh == w;
                if (!turn && (sw != w || sh != h)) { Marshal.Release(tex); Marshal.Release(res); throw new IOException("tamano inesperado " + sw + "x" + sh + " rotacion " + rot); }
                TEX n = new TEX(); n.W = sw; n.H = sh; n.Mips = 1; n.Array = 1; n.Format = 87; n.Count = 1; n.Usage = 3; n.Cpu = 0x20000;
                Ok(Fn<TexF>(dev, 5)(dev, ref n, IntPtr.Zero, out staging), "textura");
            }
            copy(ctx, staging, tex); Marshal.Release(tex); Marshal.Release(res);
            release(dup); held = false;
            MAP m; Ok(map(ctx, staging, 0, 1, 0, out m), "lectura");
            try
            {
                GCHandle p = GCHandle.Alloc(dst, GCHandleType.Pinned);
                try
                {
                    IntPtr d = p.AddrOfPinnedObject(); int row = w * 4;
                    if (turn) Turn(m.Data, m.Row, d);
                    else if (m.Row == row) RtlMoveMemory(d, m.Data, new IntPtr(row * h));
                    else for (int y = 0; y < h; y++) RtlMoveMemory(new IntPtr(d.ToInt64() + y * row), new IntPtr(m.Data.ToInt64() + (long)y * m.Row), new IntPtr(row));
                }
                finally { p.Free(); }
            }
            finally { unmap(ctx, staging, 0); }
            return true;
        }

        // Por bloques de 16x16, para aprovechar la memoria cache.
        unsafe void Turn(IntPtr from, int pitch, IntPtr to)
        {
            int* s = (int*)from, o = (int*)to; int p = pitch / 4;
            for (int by = 0; by < h; by += 16)
                for (int bx = 0; bx < w; bx += 16)
                    for (int y = by, ey = Math.Min(h, by + 16), ex = Math.Min(w, bx + 16); y < ey; y++)
                        if (rot == 2) for (int x = bx; x < ex; x++) o[y * w + x] = s[(sh - 1 - x) * p + y];
                        else for (int x = bx; x < ex; x++) o[y * w + x] = s[x * p + sw - 1 - y];
        }

        public void Dispose()
        {
            foreach (IntPtr p in new[] { staging, dup, ctx, dev }) if (p != IntPtr.Zero) Marshal.Release(p);
            staging = dup = ctx = dev = IntPtr.Zero;
        }
    }

    static class Video
    {
        static int serial;
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern int memcmp(byte[] a, byte[] b, IntPtr n);
        static string elegido;
        /// NVIDIA, AMD o Intel, por ese orden; si ninguna sirve, el procesador. Se prueba una vez comprimiendo tres cuadros vacios.
        static string Codificador(string ffmpeg, Action<string> log)
        {
            if (Ajustes.Si("procesador")) return "libx264";
            if (elegido != null) return elegido;
            foreach (string c in new[] { "h264_nvenc", "h264_amf", "h264_qsv" })
            {
                ProcessStartInfo i = new ProcessStartInfo(ffmpeg, "-hide_banner -loglevel quiet -f lavfi -i color=size=640x480:rate=30 -frames:v 3 -c:v " + c + " -f null -");
                i.UseShellExecute = false; i.CreateNoWindow = true;
                using (Process p = Process.Start(i)) { if (!p.WaitForExit(6000)) { p.Kill(); continue; } if (p.ExitCode == 0) { log("codificador: " + c); return elegido = c; } }
            }
            log("codificador: libx264, con el procesador"); return elegido = "libx264";
        }
        /// Lanczos conserva los bordes de las letras mejor que el estirado de la tablet; cas las enfoca sin halos.
        static string Ampliar(Screens s)
        {
            int w = VirtualDisplay.EW, h = VirtualDisplay.EH; if (w == s.Width && h == s.Height) return "";
            return "-vf scale=" + w + ":" + h + ":flags=lanczos,format=yuv420p,cas=0.45:planes=1 ";
        }
        static string Opciones(string c)
        {
            if (c == "h264_nvenc") return "-c:v h264_nvenc -preset p1 -tune ull -zerolatency 1 -delay 0 -rc cbr";
            if (c == "h264_amf") return "-pix_fmt nv12 -c:v h264_amf -usage ultralowlatency -quality speed -rc cbr";
            if (c == "h264_qsv") return "-pix_fmt nv12 -c:v h264_qsv -preset veryfast -async_depth 1 -low_power 0";
            return "-pix_fmt yuv420p -c:v libx264 -preset ultrafast -tune zerolatency";
        }
        /// Transmite el monitor s hacia net hasta que alguno de los dos se cierre.
        public static void Run(Screens s, int adapter, int output, string ffmpeg, Stream net, Action<int> sent, Action<string> log, Action<Process> started, bool acks)
        {
            string cod = Codificador(ffmpeg, log); Sps.Tocar = cod == "h264_nvenc";
            string name = "MonitorTablet" + Process.GetCurrentProcess().Id + "_" + Interlocked.Increment(ref serial);
            using (NamedPipeServerStream pipe = new NamedPipeServerStream(name, PipeDirection.Out, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, s.Width * s.Height * 8))
            using (Capture cap = new Capture(adapter, output, s.Width, s.Height))
            {
                ProcessStartInfo i = new ProcessStartInfo(ffmpeg, "-hide_banner -loglevel error -fflags nobuffer -probesize 32 -analyzeduration 0 -f rawvideo -pixel_format bgr0 -video_size "
                    + s.Width + "x" + s.Height + " -framerate " + VirtualDisplay.HZ + " -i \\\\.\\pipe\\" + name + " -fps_mode passthrough " + Ampliar(s) + Opciones(cod)
                    + " -b:v " + Ajustes.De("calidad") + "M -bufsize " + Ajustes.De("calidad") * 25 + "k -g 600 -bf 0 -profile:v high -f flv -flvflags no_duration_filesize -flush_packets 1 pipe:1");
                i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true; i.RedirectStandardError = true;
                using (Process p = Process.Start(i))
                {
                    started(p);
                    try { p.PriorityClass = ProcessPriorityClass.High; } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
                    p.ErrorDataReceived += delegate(object x, DataReceivedEventArgs e) { if (!string.IsNullOrEmpty(e.Data)) log("ffmpeg: " + e.Data); };
                    p.BeginErrorReadLine();
                    bool stop = false, gone = false;
                    // La tablet confirma cada cuadro que decodifica. Nunca hay mas de dos en camino: si va lenta,
                    // se saltan cuadros en vez de formar una cola, que es lo que se percibe como retraso.
                    int flying = 0; AutoResetEvent ack = new AutoResetEvent(false);
                    if (acks)
                    {
                        Thread r = new Thread(delegate()
                        {
                            byte[] q = new byte[64];
                            try { while (!stop) { int n = net.Read(q, 0, 64); if (n <= 0) break; Interlocked.Add(ref flying, -n); ack.Set(); } }
                            catch (IOException) { } catch (ObjectDisposedException) { }
                            // La tablet cerro la conexion (por ejemplo, al girar). Con la imagen quieta no hay nada que
                            // enviar y nadie lo notaria: se corta ffmpeg para atender enseguida la conexion nueva.
                            if (stop) return;
                            gone = true;
                            try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
                        });
                        r.IsBackground = true; r.Priority = ThreadPriority.Highest; r.Start();
                    }
                    Thread t = new Thread(delegate()
                    {
                        byte[] b = new byte[s.Width * s.Height * 4], antes = new byte[b.Length]; int still = 0; bool any = false; Stopwatch since = Stopwatch.StartNew();
                        try
                        {
                            IAsyncResult c = pipe.BeginWaitForConnection(null, null);
                            while (!c.AsyncWaitHandle.WaitOne(200)) if (stop || p.HasExited) return;
                            pipe.EndWaitForConnection(c);
                            while (!stop)
                            {
                                if (acks)
                                    while (Volatile.Read(ref flying) >= 2 && !stop)
                                        if (!ack.WaitOne(250)) Interlocked.Exchange(ref flying, 0);   // se perdio alguna confirmacion
                                int max = Ajustes.De("cuadros");
                                if (max < VirtualDisplay.HZ) { int wait = 1000 / max - 4 - (int)since.ElapsedMilliseconds; if (wait > 0) Thread.Sleep(wait); }      // 4 ms de margen: Windows entrega cada 8.3, y pasarse por poco haria perder un cuadro entero
                                // Tras el ultimo cambio repite unos cuadros para que la imagen quieta quede nitida.
                                bool fresh = cap.Next(!any || still < 8 ? 25 : 250, b);
                                // Lo que se anima tapado (un fondo en movimiento, un video detras) avisa de cambios que no se ven: no se mandan.
                                if (fresh && any && memcmp(b, antes, new IntPtr(b.Length)) == 0) { fresh = false; if (still >= 8) Thread.Sleep(4); }
                                if (fresh) { any = true; still = 0; } else if (!any || ++still > 8) continue;
                                Interlocked.Increment(ref flying); since.Restart();
                                pipe.Write(b, 0, b.Length);
                                byte[] x = antes; antes = b; b = x; if (still > 0) Buffer.BlockCopy(antes, 0, b, 0, b.Length);
                            }
                        }
                        catch (IOException e) { if (!stop) log("captura: " + e.Message); }
                        catch (ObjectDisposedException) { }
                        finally { try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { } }
                    });
                    t.IsBackground = true; t.Priority = ThreadPriority.Highest; t.Start();
                    try { Flv.Pump(p.StandardOutput.BaseStream, net, sent); }
                    catch (EndOfStreamException) { if (gone) throw new IOException("la tablet cerro la conexion"); }
                    finally { stop = true; try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { } t.Join(2000); }
                }
            }
        }
    }

    /// Anade al SPS la indicacion de que ningun cuadro se reordena: el decodificador los muestra sin esperar.
    static class Sps
    {
        public static bool Tocar = true;      // solo hace falta, y solo es seguro, con el SPS de NVENC
        public static byte[] NoReorder(byte[] nal)
        {
            if (!Tocar || nal.Length < 5 || (nal[0] & 31) != 7) return nal;
            System.Collections.Generic.List<bool> b = new System.Collections.Generic.List<bool>();
            int z = 0;
            foreach (byte x in nal) { if (z >= 2 && x == 3) { z = 0; continue; } z = x == 0 ? z + 1 : 0; for (int k = 7; k >= 0; k--) b.Add((x >> k & 1) != 0); }
            int end = b.LastIndexOf(true);              // bit de parada; justo antes va bitstream_restriction_flag
            if (end < 8 || b[end - 1]) return nal;      // ya lo trae
            b.RemoveRange(end - 1, b.Count - end + 1);
            // ... max_num_reorder_frames = 0 (muestra al momento) y max_dec_frame_buffering = 4. Este ultimo no puede ser
            // menor que las referencias del video (NVENC usa 3): con menos, la imagen conserva restos de cuadros viejos.
            foreach (char c in "1" + "1" + "1" + "1" + "0001011" + "0001011" + "1" + "00101" + "1") b.Add(c == '1');
            while (b.Count % 8 != 0) b.Add(false);
            MemoryStream o = new MemoryStream(); z = 0;
            for (int i = 0; i < b.Count; i += 8)
            {
                int v = 0; for (int k = 0; k < 8; k++) v = v << 1 | (b[i + k] ? 1 : 0);
                if (z >= 2 && v <= 3) { o.WriteByte(3); z = 0; }
                o.WriteByte((byte)v); z = v == 0 ? z + 1 : 0;
            }
            return o.ToArray();
        }
    }
}
