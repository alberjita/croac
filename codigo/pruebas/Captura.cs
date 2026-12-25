// Prueba: ¿se captura el sonido aunque la salida de Windows este en silencio? Toca un tono casi inaudible (-60 dB).
using System;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Threading;

namespace MonitorTablet
{
    static class Program { public static void Log(string s) { Console.WriteLine("  " + s); } }
    static class Ajustes { public static volatile bool Silencio; public static bool Si(string k) { return Silencio; } }
    class Medidor : Stream
    {
        public int Pico, Bloques; public long Bytes; public double Max; long antes;
        public override void Write(byte[] b, int o, int n)
        {
            long t = Stopwatch.GetTimestamp(); if (antes != 0) Max = Math.Max(Max, (t - antes) * 1000.0 / Stopwatch.Frequency); antes = t;
            for (int i = o; i + 1 < o + n; i += 2) Pico = Math.Max(Pico, Math.Abs((int)BitConverter.ToInt16(b, i))); Bytes += n; Bloques++;
        }
        public void Cero() { Pico = Bloques = 0; Bytes = 0; Max = 0; antes = 0; }
        public override bool CanRead { get { return false; } } public override bool CanSeek { get { return false; } } public override bool CanWrite { get { return true; } }
        public override long Length { get { return 0; } } public override long Position { get { return 0; } set { } }
        public override void Flush() { } public override int Read(byte[] b, int o, int n) { return 0; } public override long Seek(long a, SeekOrigin b) { return 0; } public override void SetLength(long v) { }
    }
    static class Prueba
    {
        static void Main()
        {
            MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); int n = 48000;
            w.Write(0x46464952); w.Write(36 + n * 2); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(48000); w.Write(96000); w.Write((short)2); w.Write((short)16); w.Write(0x61746164); w.Write(n * 2);
            for (int i = 0; i < n; i++) w.Write((short)(33 * Math.Sin(2 * Math.PI * 1000 * i / 48000)));
            m.Position = 0;
            bool fin = false; Medidor k = new Medidor();
            Thread t = new Thread(delegate() { try { Sonido.Capturar(k, delegate { return !fin; }); } catch (Exception e) { Console.WriteLine(e); } }); t.Start();
            using (SoundPlayer p = new SoundPlayer(m))
            {
                Thread.Sleep(800); Console.WriteLine("sin tono:       pico {0}, {1} bloques", k.Pico, k.Bloques);
                p.PlayLooping(); Thread.Sleep(700); k.Cero(); Thread.Sleep(2000); Console.WriteLine("con tono:       pico {0}, {1} bloques, {2} bytes/s, hueco max {3:0.0} ms", k.Pico, k.Bloques, k.Bytes / 2, k.Max);
                Ajustes.Silencio = true; Thread.Sleep(1200); k.Cero(); Thread.Sleep(2000); Console.WriteLine("PC en silencio: pico {0}, {1} bloques", k.Pico, k.Bloques);
                Ajustes.Silencio = false; Thread.Sleep(900); p.Stop();
            }
            fin = true; t.Join(3000); Sonido.Devolver();
        }
    }
}
