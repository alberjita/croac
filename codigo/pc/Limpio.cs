// Captura el sonido directamente de los programas, antes de los efectos del dispositivo (THX, Realtek, etc.). Windows 10 2004 o posterior.
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace MonitorTablet
{
    [ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IActivacion { [PreserveSig] int GetActivateResult(out int hr, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IActivado { [PreserveSig] int ActivateCompleted(IActivacion op); }
    [ComImport, Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAgil { }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public class Limpio : IActivado, IAgil
    {
        [DllImport("mmdevapi.dll", CharSet = CharSet.Unicode)]
        static extern int ActivateAudioInterfaceAsync(string id, ref Guid iid, IntPtr p, IActivado h, out IActivacion op);
        readonly ManualResetEvent listo = new ManualResetEvent(false);
        object cliente; int error = -1;

        int IActivado.ActivateCompleted(IActivacion op) { int r = op.GetActivateResult(out error, out cliente); if (r < 0) error = r; listo.Set(); return 0; }

        /// Todo lo que suena menos este mismo programa. Devuelve null si Windows no lo permite.
        internal static IAudioClient Abrir(out int error)
        {
            IntPtr b = Marshal.AllocHGlobal(12), v = Marshal.AllocHGlobal(24);
            try
            {
                Marshal.WriteInt32(b, 0, 1); Marshal.WriteInt32(b, 4, System.Diagnostics.Process.GetCurrentProcess().Id); Marshal.WriteInt32(b, 8, 1);
                for (int i = 0; i < 24; i += 4) Marshal.WriteInt32(v, i, 0);
                Marshal.WriteInt16(v, 0, 65); Marshal.WriteInt32(v, 8, 12); Marshal.WriteIntPtr(v, 16, b);
                Limpio l = new Limpio(); IActivacion op; Guid g = typeof(IAudioClient).GUID;
                error = ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref g, v, l, out op);
                if (error < 0) return null;
                if (!l.listo.WaitOne(3000)) { error = -2; return null; }
                GC.KeepAlive(op); error = l.error; return error < 0 ? null : (IAudioClient)l.cliente;
            }
            finally { Marshal.FreeHGlobal(b); Marshal.FreeHGlobal(v); }
        }
    }
}
