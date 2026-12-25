// Monitor virtual (controlador SudoVDA, instalado con Apollo) y localizacion en Windows.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace MonitorTablet
{
    public class VirtualDisplay : IDisposable
    {
        public const int HZ = 120;     // compone y captura el doble de seguido; la tablet muestra 60
        public static int BW = 800, BH = 640; // lo que ocupa en la tablet, tal como esta girada ahora
        public static int W = BW, H = BH;     // tamano del monitor: cambia con el giro y con la resolucion elegida
        int cw, ch;                           // con que tamano se creo
        /// Calcula el tamano. El controlador ofrece el 50, 75, 100, 125 y 150 % del original; la tablet ajusta la imagen a su zona.
        public const int Util = 660;          // Opera GX no se encoge mas que esto, y Chrome para en unos 500: con menos, sus ventanas se salen
        static bool DeFabrica(int z) { return z == 50 || z == 75 || z == 100 || z == 125 || z == 150; }      // las que el controlador ofrece sin crear otro monitor
        /// El porcentaje mas bajo en el que cabe Opera GX con cualquier giro: la letra mas grande sin cortar nada.
        public static int Justa { get { return (Util * 100 + Math.Min(BW, BH) - 1) / Math.Min(BW, BH); } }
        public static int DW = BW, DH = BH;  // el espacio de trabajo: lo que cabe en pantalla, sin contar la escala
        public static int EW = BW, EH = BH;  // tamano con que viaja la imagen
        public static int Zoom = 100;        // escala de Windows que le corresponde
        static bool propia;                  // la medida no es de las que el controlador da hechas: necesita su propio monitor
        public static void Size(int w, int h)
        {
            int z = Ajustes.De("resolucion"); BW = w; BH = h; DW = w * z / 100; DH = h * z / 100; propia = !DeFabrica(z); Zoom = 100;
            if (propia) { DW = (DW + 7) / 8 * 8; DH = (DH + 7) / 8 * 8; }
            W = EW = DW; H = EH = DH;
            if (!Ajustes.Si("nitidez") || DW >= BW) return;
            // Windows ignora la escala si queda menos de 800x600 de espacio. En ese caso la PC amplia la imagen y la enfoca antes de enviarla.
            if (Math.Max(DW, DH) < 800 || Math.Min(DW, DH) < 600) { EW = BW; EH = BH; return; }
            // La primera escala que iguala o supera los pixeles de la tablet: todo se ve igual de grande, pero mas definido.
            foreach (int e in new[] { 125, 150, 175, 200 }) { Zoom = e; if (DW * e / 100 >= BW) break; }
            W = (DW * Zoom / 100 + 7) / 8 * 8; H = (DH * Zoom / 100 + 7) / 8 * 8; propia = true; EW = W; EH = H;
        }
        /// Pone en Windows la escala que toca. Si no se puede, vuelve al tamano normal: sin ella la letra saldria diminuta.
        public static bool Escalar(string nombre)
        {
            int puesta = Ajustes.De("escala");
            if (Zoom == 100) { if (puesta != 0) { Escala.Pon(nombre, 100); Ajustes.Poner("escala", 0); } return true; }      // la que elija el usuario no se toca
            if (Escala.Pon(nombre, Zoom)) { Ajustes.Poner("escala", Zoom); return true; }
            Ajustes.Poner("nitidez", 0); Size(BW, BH); return false;
        }

        static Guid iface = new Guid("e5bcc234-1e0c-418a-a0d4-ef8b7501414d");
        static readonly Guid monitor = new Guid("7d2f6a10-52c1-4b7e-9a51-800640850500"); // fijo: Windows recuerda su posicion
        const uint ADD = 0x222000, REMOVE = 0x222004, PING = 0x222220;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        struct AddParams
        {
            public uint W, H, Hz; public Guid Id;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 14)] public byte[] Name;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 14)] public byte[] Serial;
        }
        [StructLayout(LayoutKind.Sequential)] struct IfData { public int cb; public Guid g; public int flags; public IntPtr r; }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr h, int f);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref IfData o);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref IfData i, IntPtr o, int n, out int need, IntPtr d);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFile(string n, uint a, uint s, IntPtr sa, uint c, uint f, IntPtr t);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool DeviceIoControl(IntPtr h, uint c, IntPtr i, int ni, IntPtr o, int no, out int ret, IntPtr ov);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

        IntPtr dev = new IntPtr(-1);
        Timer ping;

        static string DevicePath()
        {
            IntPtr s = SetupDiGetClassDevs(ref iface, IntPtr.Zero, IntPtr.Zero, 0x12);
            try
            {
                IfData d = new IfData(); d.cb = Marshal.SizeOf(typeof(IfData));
                if (!SetupDiEnumDeviceInterfaces(s, IntPtr.Zero, ref iface, 0, ref d))
                    throw new InvalidOperationException("No encuentro el controlador de pantalla virtual (viene con Apollo).");
                int need;
                SetupDiGetDeviceInterfaceDetail(s, ref d, IntPtr.Zero, 0, out need, IntPtr.Zero);
                IntPtr b = Marshal.AllocHGlobal(need);
                try
                {
                    Marshal.WriteInt32(b, 8); // cbSize en 64 bits
                    if (!SetupDiGetDeviceInterfaceDetail(s, ref d, b, need, out need, IntPtr.Zero)) throw new Win32Exception();
                    return Marshal.PtrToStringUni(new IntPtr(b.ToInt64() + 4));
                }
                finally { Marshal.FreeHGlobal(b); }
            }
            finally { SetupDiDestroyDeviceInfoList(s); }
        }

        public void Add()
        {
            // Se crea una sola vez, apaisado. Quitarlo y crearlo en cada giro hacia que Windows recolocara todas las ventanas.
            bool otra = propia;
            int nw = otra ? Math.Max(W, H) : Math.Max(BW, BH), nh = otra ? Math.Min(W, H) : Math.Min(BW, BH);
            if (ping != null && cw == nw && ch == nh) return;
            if (ping != null) { Remove(); Thread.Sleep(500); }       // cambio el reparto de la pantalla: hace falta otro monitor
            cw = nw; ch = nh;
            dev = CreateFile(DevicePath(), 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (dev.ToInt64() == -1) throw new Win32Exception();
            AddParams p = new AddParams();
            p.W = (uint)cw; p.H = (uint)ch; p.Hz = HZ; p.Id = monitor;
            p.Name = Pad("Tablet"); p.Serial = Pad("TB8505X");
            int n = Marshal.SizeOf(typeof(AddParams)), ret;
            IntPtr i = Marshal.AllocHGlobal(n), o = Marshal.AllocHGlobal(16);
            try
            {
                Marshal.StructureToPtr(p, i, false);
                if (!DeviceIoControl(dev, ADD, i, n, o, 12, out ret, IntPtr.Zero)) { int e = Marshal.GetLastWin32Error(); CloseHandle(dev); throw new Win32Exception(e); }
            }
            finally { Marshal.FreeHGlobal(i); Marshal.FreeHGlobal(o); }
            // El controlador retira el monitor si este programa deja de responder.
            ping = new Timer(delegate { int r; DeviceIoControl(dev, PING, IntPtr.Zero, 0, IntPtr.Zero, 0, out r, IntPtr.Zero); }, null, 0, 700);
        }

        static byte[] Pad(string s) { byte[] b = new byte[14]; System.Text.Encoding.ASCII.GetBytes(s, 0, s.Length, b, 0); return b; }

        public void Remove()
        {
            if (ping == null) return;
            ping.Dispose(); ping = null;
            int ret; IntPtr i = Marshal.AllocHGlobal(16);
            try { Marshal.Copy(monitor.ToByteArray(), 0, i, 16); DeviceIoControl(dev, REMOVE, i, 16, IntPtr.Zero, 0, out ret, IntPtr.Zero); }
            finally { Marshal.FreeHGlobal(i); CloseHandle(dev); }
        }
        public void Dispose() { Remove(); }
    }

    public class Screens
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Text;
            public int Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short v1, v2, dmSize, dmDriverExtra; public int dmFields;
            public int X, Y, Orientation, FixedOutput;
            public short c1, c2, c3, c4, c5;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string form;
            public short logPixels; public int Bpp, Width, Height, DFlags, Freq;
            public int i1, i2, i3, i4, i5, i6, i7, i8;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string d, int i, ref DISPLAY_DEVICE o, int f);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string d, int m, ref DEVMODE o);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string d, ref DEVMODE m, IntPtr h, int f, IntPtr p);
        [DllImport("user32.dll")] static extern int SetDisplayConfig(int a, IntPtr b, int c, IntPtr d, int f);

        public string Name; public int X, Y, Width, Height; public bool Primary;

        /// Monitor virtual activo, o null si Windows aun no lo muestra.
        public static Screens Find()
        {
            Screens best = null;
            for (int i = 0; ; i++)
            {
                DISPLAY_DEVICE d = new DISPLAY_DEVICE(); d.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (!EnumDisplayDevices(null, i, ref d, 0)) return best;
                if ((d.Flags & 1) == 0 || d.Text.IndexOf("SudoMaker", StringComparison.OrdinalIgnoreCase) < 0) continue;
                DEVMODE m = Mode(d.Name);
                Screens s = new Screens();
                s.Name = d.Name; s.X = m.X; s.Y = m.Y; s.Width = m.Width; s.Height = m.Height; s.Primary = (d.Flags & 4) != 0;
                if (best == null || (s.Width == VirtualDisplay.W && s.Height == VirtualDisplay.H)) best = s;
            }
        }
        static DEVMODE Mode(string n)
        {
            DEVMODE m = new DEVMODE(); m.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            EnumDisplaySettings(n, -1, ref m); return m;
        }
        public static void Extend() { SetDisplayConfig(0, IntPtr.Zero, 0, IntPtr.Zero, 0x84); }
        /// Cambia solo tamano y rotacion. El sitio respecto a los demas monitores es cosa de Windows y del usuario: aqui no se toca.
        public int SetMode()
        {
            DEVMODE m = Mode(Name);
            m.Width = VirtualDisplay.W; m.Height = VirtualDisplay.H; m.Freq = VirtualDisplay.HZ;
            m.Orientation = VirtualDisplay.H > VirtualDisplay.W ? 1 : 0;   // acostada: el mismo monitor, rotado
            m.dmFields = 0x580080;
            return ChangeDisplaySettingsEx(Name, ref m, IntPtr.Zero, 1, IntPtr.Zero);
        }

        // ---- indice del monitor en DXGI, que es como lo identifica ffmpeg
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct OUTDESC { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; public int L, T, R, B, Att, Rot; public IntPtr Mon; }
        [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid g, out IntPtr f);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int EnumFn(IntPtr self, int i, out IntPtr o);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int DescFn(IntPtr self, out OUTDESC d);
        static T Fn<T>(IntPtr o, int slot) where T : class
        {
            return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), slot * IntPtr.Size), typeof(T));
        }
        public bool Dxgi(out int adapter, out int output)
        {
            adapter = output = 0; Guid g = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); IntPtr f, a, o;
            if (CreateDXGIFactory1(ref g, out f) < 0) return false;
            try
            {
                for (int i = 0; Fn<EnumFn>(f, 7)(f, i, out a) >= 0; i++)
                    try
                    {
                        for (int j = 0; Fn<EnumFn>(a, 7)(a, j, out o) >= 0; j++)
                        {
                            OUTDESC d; Fn<DescFn>(o, 7)(o, out d); Marshal.Release(o);
                            if (d.Name == Name) { adapter = i; output = j; return true; }
                        }
                    }
                    finally { Marshal.Release(a); }
                return false;
            }
            finally { Marshal.Release(f); }
        }
    }
}
