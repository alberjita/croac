// Ventana de configuracion de Croac. Cada cambio se aplica y se guarda al momento.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace MonitorTablet
{
    class Ventana
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);

        static Ventana abierta;
        readonly Window w;
        readonly ScrollViewer hoja;
        readonly StackPanel menu;
        readonly List<Action> sync = new List<Action>();   // ponen al dia los controles que tambien cambian desde la tablet
        readonly DispatcherTimer reloj = new DispatcherTimer();
        bool cargando;
        Action rehacer;      // vuelve a llenar la pagina abierta

        public static void Abrir()
        {
            if (abierta == null) abierta = new Ventana();
            Window v = abierta.w;
            v.Show(); if (v.WindowState == WindowState.Minimized) v.WindowState = WindowState.Normal;
            v.Activate();
        }

        Ventana()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Ventana.xaml")) w = (Window)XamlReader.Load(s);
            BitmapImage logo = Imagen(Assembly.GetExecutingAssembly().GetManifestResourceStream("croac.png"));
            w.Icon = logo; ((Image)w.FindName("Logo")).Source = logo;
            System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(w);
            w.SourceInitialized += delegate { int si = 1; DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, 20, ref si, 4); };
            hoja = (ScrollViewer)w.FindName("Hoja"); menu = (StackPanel)w.FindName("Menu");
            Entrada("Mi tablet", MiTablet); Entrada("Panel de datos", Panel); Entrada("Estilos", Estilos); Entrada("Pantalla", Pantalla); Entrada("Video", VideoPagina); Entrada("Aud\u00edfonos", Audifonos); Entrada("General", General);
            ((RadioButton)menu.Children[Estado.Conectada ? 1 : 0]).IsChecked = true;
            reloj.Interval = TimeSpan.FromMilliseconds(500); reloj.Tick += delegate { AlDia(); }; reloj.Start(); AlDia();
            w.Closed += delegate { reloj.Stop(); abierta = null; Program.Order("cuadricula", 0); };
        }

        static BitmapImage Imagen(Stream s)
        {
            using (s) { BitmapImage i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.StreamSource = s; i.EndInit(); i.Freeze(); return i; }
        }
        Brush B(string n) { return (Brush)w.FindResource(n); }
        Style E(string n) { return (Style)w.FindResource(n); }

        void AlDia()
        {
            bool on = Estado.Conectada;
            ((Ellipse)w.FindName("Punto")).Fill = on ? B("Rana") : new SolidColorBrush(Color.FromRgb(255, 138, 100));
            ((TextBlock)w.FindName("Linea")).Text = on ? "Tablet conectada" : "Tablet desconectada";
            ((TextBlock)w.FindName("Detalle")).Text = on
                ? Estado.Cuadros + " cuadros por segundo\nCable " + (Estado.Cable == 0 ? "midiendo" : (Estado.Cable / 10.0).ToString("0.0") + " ms") + "\nDecodificador " + (Estado.Decodificador / 10.0).ToString("0.0") + " ms"
                : Estado.Nueva != "" ? "Encontr\u00e9 " + Estado.NuevaNombre + ". Prep\u00e1rala en Mi tablet." : Estado.Aviso != "" ? Estado.Aviso : "Revisa el cable USB y que la tablet est\u00e9 encendida.";
            cargando = true;
            foreach (Action a in sync) a();
            cargando = false;
        }

        // ---- paginas
        void Entrada(string n, Action<StackPanel> llenar)
        {
            RadioButton r = new RadioButton(); r.Content = n; r.GroupName = "menu"; r.Style = E("Menu");
            Action poner = delegate
            {
                sync.Clear(); Program.Order("cuadricula", 0);
                StackPanel p = new StackPanel(); p.Margin = new Thickness(26, 30, 34, 26); p.MaxWidth = 700; p.HorizontalAlignment = HorizontalAlignment.Stretch;
                TextBlock t = new TextBlock(); t.Text = n; t.FontSize = 26; t.FontWeight = FontWeights.SemiBold; t.Margin = new Thickness(0, 0, 0, 14); p.Children.Add(t);
                cargando = true; llenar(p); cargando = false;
                hoja.Content = p; hoja.ScrollToTop(); AlDia();
            };
            r.Checked += delegate { rehacer = poner; poner(); };
            menu.Children.Add(r);
        }

        // ---- preparar la pantalla: instalar la app, marcar lo roto y repartir el resto
        void MiTablet(StackPanel p)
        {
            TextBlock e = new TextBlock(); e.FontSize = 15; e.TextWrapping = TextWrapping.Wrap; e.Margin = new Thickness(0, 0, 0, 14); p.Children.Add(e);
            Button poner = Boton("Instalar en la tablet", Program.Instalar); poner.HorizontalAlignment = HorizontalAlignment.Left; poner.Margin = new Thickness(0, 0, 0, 16); p.Children.Add(poner);
            StackPanel cuerpo = new StackPanel(); p.Children.Add(cuerpo); int w0 = Zonas.Ancho, h0 = Zonas.Alto;
            sync.Add(delegate
            {
                if (Zonas.Ancho != w0 || Zonas.Alto != h0) { w0 = Zonas.Ancho; h0 = Zonas.Alto; w.Dispatcher.BeginInvoke(rehacer); return; }      // conectaron otra pantalla
                bool nueva = Estado.Nueva != "";
                e.Text = Estado.Conectada ? Estado.Modelo + ", pantalla de " + Zonas.Ancho + " \u00d7 " + Zonas.Alto + "." : Estado.Instalando ? "Instalando la app\u2026" : nueva ? "Encontr\u00e9 " + Estado.NuevaNombre + ", pero todav\u00eda no tiene la app de Croac." : Estado.Aviso != "" ? Estado.Aviso : "Buscando la tablet\u2026";
                poner.Visibility = nueva && !Estado.Conectada ? Visibility.Visible : Visibility.Collapsed; poner.IsEnabled = !Estado.Instalando; poner.Opacity = Estado.Instalando ? 0.5 : 1;
                cuerpo.IsEnabled = Estado.Conectada; cuerpo.Opacity = Estado.Conectada ? 1 : 0.4;
            });

            Titulo(cuerpo, "\u00bfQu\u00e9 parte est\u00e1 rota?", "Muestra los n\u00fameros en la tablet y marca aqu\u00ed los que no se vean bien. Croac reparte el resto.");
            bool[] roto = Zonas.Rotos(); int cols = Zonas.Columnas, filas = Zonas.Filas; bool ver = false, pinta = false;
            double lado = Math.Min(300.0 / Zonas.Ancho, 390.0 / Zonas.Alto) ; double cw = Zonas.Ancho * lado / cols, ch = Zonas.Alto * lado / filas;
            Grid dos = new Grid(); dos.Margin = new Thickness(0, 6, 0, 18); dos.ColumnDefinitions.Add(new ColumnDefinition()); dos.ColumnDefinitions[0].Width = GridLength.Auto; dos.ColumnDefinitions.Add(new ColumnDefinition()); cuerpo.Children.Add(dos);
            Border marco = new Border(); marco.Background = B("Borde"); marco.CornerRadius = new CornerRadius(12); marco.Padding = new Thickness(8); marco.VerticalAlignment = VerticalAlignment.Top; Canvas lienzo = new Canvas(); lienzo.Width = cols * cw; lienzo.Height = filas * ch; marco.Child = lienzo; dos.Children.Add(marco);
            StackPanel der = new StackPanel(); der.Margin = new Thickness(22, 0, 0, 0); Grid.SetColumn(der, 1); dos.Children.Add(der);
            TextBlock res = new TextBlock(); res.TextWrapping = TextWrapping.Wrap; res.LineHeight = 21; res.Margin = new Thickness(0, 0, 0, 14);
            System.Windows.Controls.Primitives.ToggleButton[] q = new System.Windows.Controls.Primitives.ToggleButton[cols * filas];
            Button aplicar = null;
            Action pintar = delegate
            {
                Zona a, d; bool ok = Zonas.Calcular(roto, Ajustes.Si("panel"), out a, out d); bool igual = true; bool[] g = Zonas.Rotos();
                for (int i = 0; i < q.Length; i++)
                {
                    int x = i % cols, y = i / cols; igual &= g[i] == roto[i];
                    q[i].Background = roto[i] ? Brushes.Black : a.Tiene(x, y) ? Pincel("#9CC9F5") : d.Tiene(x, y) ? B("Rana") : Pincel("#4A554B"); q[i].Foreground = roto[i] ? Pincel("#FF8A64") : a.Tiene(x, y) || d.Tiene(x, y) ? B("SobreRana") : B("Tenue");
                    q[i].Content = roto[i] ? "\u00d7" : (i + 1).ToString();
                }
                Zona pw = Zonas.Pixeles(a, false), pd = Zonas.Pixeles(d, true);
                res.Text = !ok ? "No queda ning\u00fan trozo sano lo bastante grande para Windows." : "Windows: " + pw.W + " \u00d7 " + pw.H + "\n" + (!Ajustes.Si("panel") ? "Datos: desactivados" : d.Vacia ? "Datos: no caben en lo que queda" : "Datos: " + pd.W + " \u00d7 " + pd.H);
                if (aplicar != null) { aplicar.IsEnabled = ok && !igual; aplicar.Opacity = ok && !igual ? 1 : 0.5; }
            };
            for (int i = 0; i < q.Length; i++)
            {
                int k = i; System.Windows.Controls.Primitives.ToggleButton b = new System.Windows.Controls.Primitives.ToggleButton(); b.Style = E("Cuadro"); b.Width = cw - 2; b.Height = ch - 2; Canvas.SetLeft(b, i % cols * cw + 1); Canvas.SetTop(b, i / cols * ch + 1);
                b.IsChecked = roto[k]; System.Windows.Automation.AutomationProperties.SetName(b, "Cuadro " + (k + 1));
                b.Checked += delegate { roto[k] = true; pintar(); }; b.Unchecked += delegate { roto[k] = false; pintar(); };
                // Arrastrando se marcan varios de una vez.
                b.PreviewMouseLeftButtonDown += delegate(object o, System.Windows.Input.MouseButtonEventArgs m) { pinta = !roto[k]; b.IsChecked = pinta; m.Handled = true; };
                b.MouseEnter += delegate(object o, System.Windows.Input.MouseEventArgs m) { if (m.LeftButton == System.Windows.Input.MouseButtonState.Pressed) b.IsChecked = pinta; };
                q[i] = b; lienzo.Children.Add(b);
            }
            Button numeros = null; numeros = Boton("Ver los n\u00fameros en la tablet", delegate { ver = !ver; Program.Order("cuadricula", ver ? 1 : 0); numeros.Content = ver ? "Quitar los n\u00fameros" : "Ver los n\u00fameros en la tablet"; });
            aplicar = Boton("Aplicar", delegate { Zonas.Pon(roto); pintar(); if (ver) { ver = false; Program.Order("cuadricula", 0); numeros.Content = "Ver los n\u00fameros en la tablet"; } });
            Button sana = Boton("Quitar todas las marcas", delegate { foreach (System.Windows.Controls.Primitives.ToggleButton b in q) b.IsChecked = false; });
            foreach (Button b in new[] { numeros, aplicar, sana }) { b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 0, 0, 10); }
            der.Children.Add(numeros); der.Children.Add(res); der.Children.Add(aplicar); der.Children.Add(sana);
            StackPanel ley = new StackPanel(); ley.Margin = new Thickness(0, 8, 0, 0); der.Children.Add(ley);
            foreach (string[] l in new[] { new[] { "#9CC9F5", "Monitor de Windows" }, new[] { "#6FD361", "Datos de la PC" }, new[] { "#000000", "Roto, siempre apagado" }, new[] { "#4A554B", "Sano, sin usar" } })
            {
                StackPanel f = new StackPanel(); f.Orientation = Orientation.Horizontal; f.Margin = new Thickness(0, 3, 0, 3); Border m = new Border(); m.Width = m.Height = 14; m.CornerRadius = new CornerRadius(3); m.Background = Pincel(l[0]); m.BorderBrush = B("Tenue"); m.BorderThickness = new Thickness(l[0] == "#000000" ? 1 : 0); f.Children.Add(m);
                TextBlock t = new TextBlock(); t.Text = l[1]; t.FontSize = 13; t.Foreground = B("Tenue"); t.Margin = new Thickness(8, 0, 0, 0); f.Children.Add(t); ley.Children.Add(f);
            }
            pintar();
            Fila(cuerpo, "Mostrar los datos de la PC", "Apagado, toda la parte sana ser\u00e1 monitor de Windows.", Llave(delegate { return Ajustes.Si("panel"); }, delegate(bool v) { Ajustes.Pon("panel", v ? 1 : 0); pintar(); }));
            Fila(p, "Cambiar de tablet", "Desconecta la actual y conecta la nueva despu\u00e9s de pulsar.", Boton("Usar otra tablet", Program.Olvidar));
        }
        static Brush Pincel(string c) { return (Brush)new BrushConverter().ConvertFromString(c); }

        void Panel(StackPanel p)
        {
            Fila(p, "Tama\u00f1o de letra", "La barra llega hasta donde cabe todo. El m\u00e1ximo cambia con el estilo y con la posici\u00f3n.", Letra());
            Fila(p, "Actualizar los datos cada", "CPU, GPU, RAM, temperaturas y FPS. El reloj siempre va en hora.", Tramos("datos", new[] { 1, 2, 3, 5, 10, 30 }, " s"));
            Fila(p, "Comprobar internet cada", "Marca el ritmo del ping y del electrocardiograma.", Tramos("internet", new[] { 3, 5, 10, 30, 60 }, " s"));
            Fila(p, "Electrocardiograma animado", "Si lo apagas, queda una l\u00ednea fija.", Llave("pulso"));
            Fila(p, "Reloj de 24 horas", "Apagado, las 20:45 se ven como 08:45.", Llave("hora24"));
            Fila(p, "Mostrar la m\u00fasica", "Canci\u00f3n y artista de lo que suena en la PC.", Llave("musica"));
            Fila(p, "Mostrar el programa m\u00e1s activo", "El que m\u00e1s procesador usa, cuando no hay m\u00fasica.", Llave("programa"));
        }

        /// Tamano de la letra del panel. El final de la barra lo dice la tablet: depende del estilo y de la posicion.
        StackPanel Letra()
        {
            StackPanel b = new StackPanel(); b.Orientation = Orientation.Horizontal; Slider v = new Slider(); v.Minimum = 80; v.Width = 210; v.SmallChange = 5; v.LargeChange = 10; v.TickFrequency = 5; v.IsSnapToTickEnabled = true; v.IsMoveToPointEnabled = true;
            TextBlock n = new TextBlock(); n.Width = 48; n.TextAlignment = TextAlignment.Right; n.VerticalAlignment = VerticalAlignment.Center;
            bool propio = false;       // cambia la barra, no el ajuste: se guarda lo pedido aunque este estilo no llegue
            Action ver = delegate { if (v.IsMouseCaptureWithin) return; propio = true; v.Maximum = Estado.LetraMax; v.Value = Math.Min(Ajustes.De("letra"), Estado.LetraMax); n.Text = (int)v.Value + " %"; propio = false; };
            ver(); sync.Add(ver);
            v.ValueChanged += delegate { n.Text = (int)v.Value + " %"; if (!cargando && !propio) Ajustes.Pon("letra", (int)v.Value); };
            System.Windows.Automation.AutomationProperties.SetName(v, "Tama\u00f1o de letra"); b.Children.Add(v); b.Children.Add(n); return b;
        }

        void Estilos(StackPanel p)
        {
            Nota(p, "Tambi\u00e9n puedes cambiarlo con los cuatro cuadritos de la tablet.");
            WrapPanel g = new WrapPanel(); g.Margin = new Thickness(0, 6, -12, 0); List<RadioButton> l = new List<RadioButton>();
            for (int i = 0; i < Estado.Estilos.Length; i++)
            {
                int k = i; StackPanel c = new StackPanel(); c.Width = 104;
                string f = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "estilos", (i + 1) + ".png");
                if (File.Exists(f)) { Image m = new Image(); m.Source = Imagen(File.OpenRead(f)); m.Width = 104; RenderOptions.SetBitmapScalingMode(m, BitmapScalingMode.HighQuality); c.Children.Add(m); }
                TextBlock t = new TextBlock(); t.Text = Estado.Estilos[i]; t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 6, 0, 4); c.Children.Add(t);
                RadioButton r = Ficha(c, "estilo", Estado.Estilos[i]); r.Checked += delegate { if (!cargando) Program.Order("estilo", k); };
                l.Add(r); g.Children.Add(r);
            }
            sync.Add(delegate { l[Math.Min(l.Count - 1, Estado.Estilo)].IsChecked = true; });
            p.Children.Add(g);
        }

        void Pantalla(StackPanel p)
        {
            Titulo(p, "Posici\u00f3n de la tablet", "Tambi\u00e9n con la flecha de girar de la tablet.");
            WrapPanel g = new WrapPanel(); g.Margin = new Thickness(0, 4, -12, 4); List<RadioButton> l = new List<RadioButton>();
            Zona zw, zd; Zonas.Calcular(Zonas.Rotos(), Ajustes.Si("panel"), out zw, out zd); bool alta = Zonas.Alto >= Zonas.Ancho;
            string[] nombres = alta ? Estado.Posiciones : new[] { "Normal", "De lado", "De cabeza", "Del otro lado" };
            for (int i = 0; i < 4; i++)
            {
                int k = i; Canvas c = new Canvas(); c.Width = 126; c.Height = 112;
                bool lado = i % 2 == 1; double an = lado ? Zonas.Alto : Zonas.Ancho, al = lado ? Zonas.Ancho : Zonas.Alto, z = 84 / Math.Max(an, al); an *= z; al *= z;
                double ox = (126 - an) / 2, oy = (112 - al) / 2;
                Caja(c, ox - 5, oy - 5, an + 10, al + 10, "#2C352D", 6, null); Caja(c, ox, oy, an, al, "#000000", 0, null);
                double[] d = Zonas.Girar(zd, k), u = Zonas.Girar(zw, k);
                if (!zd.Vacia) Caja(c, ox + d[0] * an + 1, oy + d[1] * al + 1, (d[2] - d[0]) * an - 2, (d[3] - d[1]) * al - 2, "#6FD361", 2, "Datos");
                if (!zw.Vacia) Caja(c, ox + u[0] * an + 1, oy + u[1] * al + 1, (u[2] - u[0]) * an - 2, (u[3] - u[1]) * al - 2, "#9CC9F5", 2, "Windows");
                Ellipse o = new Ellipse(); o.Width = o.Height = 5; o.Fill = B("Tinta");      // el borde de arriba en la postura natural, donde suele estar la camara
                Canvas.SetLeft(o, k == 0 || k == 2 ? 60.5 : k == 1 ? ox + an : ox - 5); Canvas.SetTop(o, k == 0 ? oy - 5 : k == 2 ? oy + al : 53.5); c.Children.Add(o);
                StackPanel s = new StackPanel(); s.Children.Add(c); TextBlock t = new TextBlock(); t.Text = nombres[i]; t.FontSize = 12.5; t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 0, 0, 5); s.Children.Add(t);
                RadioButton r = Ficha(s, "posicion", nombres[i]); r.Checked += delegate { if (!cargando) Program.Order("posicion", k); };
                l.Add(r); g.Children.Add(r);
            }
            sync.Add(delegate { l[Math.Min(3, Estado.Posicion)].IsChecked = true; });
            p.Children.Add(g);

            StackPanel b = new StackPanel(); b.Orientation = Orientation.Horizontal; Slider v = new Slider(); v.Minimum = 5; v.Maximum = 100; v.Width = 210; v.SmallChange = 5; v.LargeChange = 10; v.IsMoveToPointEnabled = true;
            TextBlock n = new TextBlock(); n.Width = 48; n.TextAlignment = TextAlignment.Right; n.VerticalAlignment = VerticalAlignment.Center;
            v.Value = Ajustes.De("brillo") > 0 ? Ajustes.De("brillo") : Estado.Brillo; n.Text = (int)v.Value + " %";
            v.ValueChanged += delegate { n.Text = (int)v.Value + " %"; if (!cargando) Ajustes.Pon("brillo", (int)v.Value); };
            System.Windows.Automation.AutomationProperties.SetName(v, "Brillo"); b.Children.Add(v); b.Children.Add(n);
            Fila(p, "Brillo", "Brillo de la pantalla de la tablet.", b);
            Fila(p, "Apagar la imagen al bloquear la PC", "Vuelve al desbloquear, sin mover tus ventanas.", Llave("oscurecer"));
            Fila(p, "Suspender la tablet con la PC", "Al apagar, reiniciar o suspender la PC. Es como pulsar una vez su bot\u00f3n de encendido; despierta sola con la PC.", Llave("dormir"));
            Fila(p, "Apagar la tablet del todo", "Solo al apagar la PC dentro del horario de abajo. Despu\u00e9s hay que encenderla con su bot\u00f3n.", Llave("apagar"));
            Fila(p, "Apagarla desde las", "A partir de esta hora se apaga en vez de suspenderse.", Hora("apagardesde", "Apagarla desde las"));
            Fila(p, "Hasta las", "Desde esta hora vuelve a solo suspenderse.", Hora("apagarhasta", "Hasta las"));
            Fila(p, "Apagar su pantalla tras", "Tiempo sin tocarla, si la usas sin la PC.", Tramos("inactividad", new[] { 15, 30, 60, 120, 300 }, null, "15 s", "30 s", "1 min", "2 min", "5 min"));
            Fila(p, "Pantalla t\u00e1ctil", "Controla Windows tocando la tablet.", Llave("tactil"));
        }

        // cuadros por segundo y megabits de cada modo. La resolucion no entra: casi no ahorra (4 mA de 390) y cambia el tamano de la letra
        static readonly int[][] modos = { new[] { 30, 8 }, new[] { 60, 16 }, new[] { 120, 24 } };
        void VideoPagina(StackPanel p)
        {
            TextBlock e = new TextBlock(); e.FontSize = 15; e.TextWrapping = TextWrapping.Wrap; e.LineHeight = 22; e.Margin = new Thickness(0, 0, 0, 16); p.Children.Add(e);
            sync.Add(delegate
            {
                int ma = Estado.Corriente;
                e.Text = !Estado.Conectada ? "La tablet no est\u00e1 conectada." : "Ahora: " + VirtualDisplay.DW + " \u00d7 " + VirtualDisplay.DH + (VirtualDisplay.EW != VirtualDisplay.DW ? " en alta nitidez" : "") + ", " + Estado.Cuadros + " cuadros por segundo, " + (Estado.Caudal / 1000.0).ToString("0.0") + " Mb/s."
                    + (ma == -32768 ? "" : "\nBater\u00eda de la tablet: " + (Estado.Bateria & 255) + " %. " + (ma < 0 ? "Ahora no carga: gasta " + -ma + " mA." : (Estado.Bateria & 256) != 0 ? "Carga con " + ma + " mA, descontado lo que gasta." : ""));
            });

            Border b = new Border(); b.Background = B("Capa"); b.CornerRadius = new CornerRadius(9); b.Padding = new Thickness(3); StackPanel g = new StackPanel(); g.Orientation = Orientation.Horizontal; b.Child = g;
            string[] n = { "Ahorro", "Equilibrado", "R\u00e1pido" };
            for (int i = 0; i < 3; i++)
            {
                int[] m = modos[i]; RadioButton r = new RadioButton(); r.Style = E("Tramo"); r.GroupName = "modovideo"; r.Content = n[i]; g.Children.Add(r);
                Func<bool> es = delegate { return Ajustes.De("cuadros") == m[0] && Ajustes.De("calidad") == m[1]; };
                r.IsChecked = es(); r.Checked += delegate { if (!cargando) { Ajustes.Pon("cuadros", m[0]); Ajustes.Pon("calidad", m[1]); } };
                sync.Add(delegate { r.IsChecked = es(); });
            }
            Fila(p, "Modo", "Ajusta los cuadros y la calidad. \u00abEquilibrado\u00bb va casi igual de r\u00e1pido y gasta menos.", b);
            List<int> tam = new List<int>(); List<string> medidas = new List<string>(); int justa = VirtualDisplay.Justa;
            SortedDictionary<int, bool> zs = new SortedDictionary<int, bool>(); foreach (int z in new[] { 50, 75, 100, 125, 150 }) zs[z] = true; if (justa > 50 && justa < 150) zs[justa] = true;
            foreach (int z in zs.Keys)
            {
                int a = VirtualDisplay.BW * z / 100, h = VirtualDisplay.BH * z / 100; if (z == justa) { a = (a + 7) / 8 * 8; h = (h + 7) / 8 * 8; }
                if (z != 100 && (Math.Min(a, h) < 440 || Math.Max(a, h) > 1920) || tam.Count == 4) continue; tam.Add(z); medidas.Add(a + " \u00d7 " + h);
            }
            Fila(p, "Resoluci\u00f3n", "Cuanto m\u00e1s baja, m\u00e1s grande se ve la letra. Con menos de 660 de ancho, Opera GX se sale por la derecha.", Tramos("resolucion", tam.ToArray(), null, medidas.ToArray()));
            Fila(p, "Alta nitidez", "Letras y videos del mismo tama\u00f1o, pero m\u00e1s definidos. Se nota en las resoluciones bajas.", Llave("nitidez"));
            Fila(p, "Cuadros por segundo", "La tablet muestra 60. Con 120 el retraso casi no baja y gasta m\u00e1s; con 30 ahorra.", Tramos("cuadros", new[] { 30, 60, 120 }, ""));
            Fila(p, "Calidad de imagen", "M\u00e1s calidad da texto m\u00e1s n\u00edtido con movimiento.", Tramos("calidad", new[] { 8, 16, 24, 40 }, null, "8 Mb/s", "16 Mb/s", "24 Mb/s", "40 Mb/s"));
            Fila(p, "Imagen congelada o con fallos", "Vuelve a empezar la transmisi\u00f3n. Tarda un segundo.", Boton("Reconectar imagen", Program.Restart));
        }

        void Audifonos(StackPanel p)
        {
            TextBlock e = new TextBlock(); e.FontSize = 15; e.TextWrapping = TextWrapping.Wrap; e.Margin = new Thickness(0, 0, 0, 16); p.Children.Add(e);
            sync.Add(delegate
            {
                string a = Estado.Audifonos; int r = Estado.Retraso;
                e.Text = !Estado.Conectada ? "La tablet no est\u00e1 conectada." : a.Length == 0 ? "No hay aud\u00edfonos en la tablet. Conecta unos aqu\u00ed abajo, o enchufa los de cable."
                    : !Ajustes.Si("sonido") ? a + ", sin sonido de la PC." : "Suena en: " + a + (r > 0 ? ". Retraso: unos " + r + " ms, contando el que declaran los aud\u00edfonos." : ".");
            });
            Fila(p, "Volumen de los aud\u00edfonos Bluetooth", "Es el volumen de los propios aud\u00edfonos. Si lo cambias en ellos, aqu\u00ed tambi\u00e9n cambia.", Deslizador("volumen", "Volumen Bluetooth"));
            Fila(p, "Volumen de la tablet", "El que tienen los aud\u00edfonos de cable. Si es alto, la tablet puede pedir que lo aceptes.", Deslizador("volcable", "Volumen de la tablet"));

            Nota(p, "Son los de cada aparato. El volumen de Windows baja todo a la vez, tambi\u00e9n aqu\u00ed.");

            CheckBox bt = Llave(delegate { return Estado.Bluetooth[0] == '1'; }, delegate(bool v) { Program.Order("bluetooth", v ? 1 : 0); });
            Fila(p, "Bluetooth de la tablet", "Al apagarlo, el sonido pasa a los de cable si est\u00e1n enchufados.", bt);
            StackPanel lista = new StackPanel(); p.Children.Add(lista);
            Button buscar = Boton("Buscar aud\u00edfonos", delegate { Program.Order("buscar", 1); }); buscar.HorizontalAlignment = HorizontalAlignment.Left; buscar.Margin = new Thickness(0, 0, 0, 16); p.Children.Add(buscar);
            string visto = null;
            sync.Add(delegate
            {
                string t = Estado.Bluetooth; bt.IsEnabled = Estado.Conectada; if (t == visto) return; visto = t;
                string[] l = t.Split('\n'), q = l[0].Split('\t'); bool on = q[0] == "1", busca = q[2] == "1";
                bt.IsChecked = on; buscar.Visibility = on ? Visibility.Visible : Visibility.Collapsed; buscar.IsEnabled = !busca; buscar.Content = busca ? "Buscando\u2026" : "Buscar aud\u00edfonos"; buscar.Opacity = busca ? 0.5 : 1;
                lista.Children.Clear();
                for (int i = 1; i < l.Length; i++)
                {
                    string[] d = l[i].Split('\t'); if (d.Length < 6) continue; int clave = int.Parse(d[0]); bool con = d[1] == "1", ocupado = d[2] == "1";
                    Button b = Boton(ocupado ? "Conectando\u2026" : con ? "Desconectar" : "Conectar", delegate { Program.Order(con ? "desconectar" : "conectar", clave); }); b.IsEnabled = !ocupado; b.Opacity = ocupado ? 0.5 : 1;
                    Fila(lista, d[5], con ? "Conectados" + (d[4] != "-1" ? ", bater\u00eda al " + d[4] + " %" : "") : d[3] == "1" ? "Emparejados" : "Nuevos: ponlos en modo de emparejar", b);
                    System.Windows.Automation.AutomationProperties.SetName(b, (string)b.Content + " " + d[5]);
                }
                if (on && (q[3].Length > 0 || l.Length == 1)) Nota(lista, q[3].Length > 0 ? q[3] : busca ? "Buscando. Pon los aud\u00edfonos en modo de emparejar." : "Ninguno todav\u00eda. Ponlos en modo de emparejar y pulsa Buscar.");
            });

            Fila(p, "Sonido de la PC en los aud\u00edfonos", "Empieza solo al conectar aud\u00edfonos a la tablet.", Llave("sonido"));
            Fila(p, "Prioridad por Bluetooth", "\u00abLlamada\u00bb solo ayuda si tus aud\u00edfonos no tienen baja latencia, y suena como un tel\u00e9fono.", Tramos("modo", new[] { 0, 1, 2 }, null, "Mejor sonido", "R\u00e1pido", "Llamada"));
            Fila(p, "Silenciar la PC mientras tanto", "El sonido sale solo por los aud\u00edfonos de la tablet y vuelve a la PC al quitarlos.", Llave("silenciar"));
            Nota(p, "Si tus aud\u00edfonos tienen modo de juego o de baja latencia, act\u00edvalo: es lo que m\u00e1s retraso quita.");
        }

        /// Barra de 0 a 100 unida a un ajuste; sigue tambien los cambios que llegan de la tablet.
        StackPanel Deslizador(string k, string nombre)
        {
            StackPanel b = new StackPanel(); b.Orientation = Orientation.Horizontal; Slider v = new Slider(); v.Minimum = 0; v.Maximum = 100; v.Width = 210; v.SmallChange = 5; v.LargeChange = 10; v.IsMoveToPointEnabled = true;
            TextBlock n = new TextBlock(); n.Width = 48; n.TextAlignment = TextAlignment.Right; n.VerticalAlignment = VerticalAlignment.Center;
            v.Value = Ajustes.De(k); n.Text = (int)v.Value + " %";
            v.ValueChanged += delegate { n.Text = (int)v.Value + " %"; if (!cargando) Ajustes.Pon(k, (int)v.Value); };
            sync.Add(delegate { if (!v.IsMouseCaptureWithin && (int)v.Value != Ajustes.De(k)) v.Value = Ajustes.De(k); });
            System.Windows.Automation.AutomationProperties.SetName(v, nombre); b.Children.Add(v); b.Children.Add(n); return b;
        }

        void General(StackPanel p)
        {
            const string run = @"Software\Microsoft\Windows\CurrentVersion\Run", adv = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
            string exe = "\"" + Assembly.GetExecutingAssembly().Location + "\"";
            Fila(p, "Iniciar con Windows", "Croac arranca solo al entrar en tu sesi\u00f3n.", Llave(delegate { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(run)) return k != null && exe.Equals(k.GetValue("Croac") as string, StringComparison.OrdinalIgnoreCase); },
                delegate(bool v) { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(run)) if (v) k.SetValue("Croac", exe); else k.DeleteValue("Croac", false); }));
            Fila(p, "Barra de tareas en la tablet", "Es el ajuste de Windows para todas las pantallas secundarias.", Llave(delegate { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(adv)) return !0.Equals(k.GetValue("MMTaskbarEnabled")); },
                delegate(bool v) { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(adv)) k.SetValue("MMTaskbarEnabled", v ? 1 : 0, RegistryValueKind.DWord); IntPtr r; SendMessageTimeout(new IntPtr(0xffff), 0x1A, IntPtr.Zero, "TraySettings", 2, 2000, out r); }));
            Fila(p, "La tablet no responde", "La reinicia. La imagen vuelve sola en un minuto.", Boton("Reiniciar tablet", delegate { if (MessageBox.Show(w, "\u00bfReiniciar la tablet? Estar\u00e1 sin imagen alrededor de un minuto.", "Croac", MessageBoxButton.OKCancel) == MessageBoxResult.OK) Program.Reboot(); }));
            Fila(p, "Archivos de Croac", "Programa, ajustes y registro de actividad.", Boton("Abrir carpeta", delegate { Process.Start("explorer.exe", "\"" + AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\') + "\""); }));
            Fila(p, "Cerrar Croac", "La tablet deja de ser un monitor hasta que lo abras de nuevo.", Boton("Cerrar", System.Windows.Forms.Application.Exit));
        }

        // ---- piezas
        void Titulo(StackPanel p, string n, string d)
        {
            TextBlock t = new TextBlock(); t.Text = n; t.FontWeight = FontWeights.SemiBold; t.FontSize = 15; p.Children.Add(t); Nota(p, d);
        }
        void Nota(StackPanel p, string d) { TextBlock t = new TextBlock(); t.Text = d; t.Foreground = B("Tenue"); t.FontSize = 13; t.Margin = new Thickness(0, 2, 0, 8); t.TextWrapping = TextWrapping.Wrap; p.Children.Add(t); }

        void Fila(StackPanel p, string n, string d, FrameworkElement control)
        {
            Border b = new Border(); b.BorderBrush = B("Borde"); b.BorderThickness = new Thickness(0, 1, 0, 0); b.Padding = new Thickness(0, 14, 0, 14);
            DockPanel g = new DockPanel(); DockPanel.SetDock(control, Dock.Right); control.VerticalAlignment = VerticalAlignment.Center; control.Margin = new Thickness(20, 0, 0, 0); g.Children.Add(control);
            StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center;
            TextBlock t = new TextBlock(); t.Text = n; t.FontWeight = FontWeights.SemiBold; t.FontSize = 15; t.TextWrapping = TextWrapping.Wrap; s.Children.Add(t);
            TextBlock e = new TextBlock(); e.Text = d; e.Foreground = B("Tenue"); e.FontSize = 13; e.TextWrapping = TextWrapping.Wrap; e.Margin = new Thickness(0, 2, 0, 0); s.Children.Add(e);
            System.Windows.Automation.AutomationProperties.SetName(control is Button ? control : control, control is Button ? (string)((Button)control).Content : n);
            g.Children.Add(s); b.Child = g; p.Children.Add(b);
        }

        FrameworkElement Tramos(string k, int[] v, string unidad, params string[] nombres)
        {
            Border b = new Border(); b.Background = B("Capa"); b.CornerRadius = new CornerRadius(9); b.Padding = new Thickness(3);
            StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal;
            for (int i = 0; i < v.Length; i++)
            {
                int n = v[i]; RadioButton r = new RadioButton(); r.Style = E("Tramo"); r.GroupName = k; r.Content = unidad == null ? nombres[i] : n + unidad;
                r.IsChecked = Ajustes.De(k) == n; r.Checked += delegate { if (!cargando) Ajustes.Pon(k, n); }; s.Children.Add(r); sync.Add(delegate { r.IsChecked = Ajustes.De(k) == n; });
            }
            b.Child = s; return b;
        }
        /// Una hora del dia, de media en media, guardada en minutos.
        StackPanel Hora(string k, string nombre)
        {
            StackPanel b = new StackPanel(); b.Orientation = Orientation.Horizontal; TextBlock n = new TextBlock(); n.Width = 92; n.TextAlignment = TextAlignment.Center; n.VerticalAlignment = VerticalAlignment.Center;
            Action ver = delegate { n.Text = DateTime.Today.AddMinutes(Ajustes.De(k)).ToString(Ajustes.Si("hora24") ? "HH:mm" : "h:mm tt", System.Globalization.CultureInfo.InvariantCulture); b.IsEnabled = Ajustes.Si("apagar"); b.Opacity = b.IsEnabled ? 1 : 0.5; };
            Action<int> mover = delegate(int d) { Ajustes.Pon(k, (Ajustes.De(k) + d + 1440) % 1440); ver(); };
            Button menos = Boton("\u2212", delegate { mover(-30); }), mas = Boton("+", delegate { mover(30); }); ver(); sync.Add(ver);
            System.Windows.Automation.AutomationProperties.SetName(menos, nombre + ": media hora antes"); System.Windows.Automation.AutomationProperties.SetName(mas, nombre + ": media hora despu\u00e9s");
            b.Children.Add(menos); b.Children.Add(n); b.Children.Add(mas); return b;
        }
        CheckBox Llave(string k) { return Llave(delegate { return Ajustes.Si(k); }, delegate(bool v) { Ajustes.Pon(k, v ? 1 : 0); }); }
        CheckBox Llave(Func<bool> lee, Action<bool> pon)
        {
            CheckBox c = new CheckBox(); c.Style = E("Llave"); c.IsChecked = lee();
            c.Checked += delegate { if (!cargando) pon(true); }; c.Unchecked += delegate { if (!cargando) pon(false); }; return c;   // no Click: asi tambien responde a los lectores de pantalla
        }
        Button Boton(string n, Action f) { Button b = new Button(); b.Style = E("Boton"); b.Content = n; b.Click += delegate { f(); }; return b; }
        RadioButton Ficha(FrameworkElement c, string grupo, string n) { RadioButton r = new RadioButton(); r.Style = E("Ficha"); r.GroupName = grupo; r.Content = c; System.Windows.Automation.AutomationProperties.SetName(r, n); return r; }
        void Caja(Canvas c, double x, double y, double a, double h, string color, double radio, string n)
        {
            Border b = new Border(); b.Width = a; b.Height = h; b.CornerRadius = new CornerRadius(radio); b.Background = (Brush)new BrushConverter().ConvertFromString(color);
            if (n != null) { TextBlock t = new TextBlock(); t.Text = n; t.FontSize = 9; t.Foreground = Brushes.Black; t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; b.Child = t; }
            Canvas.SetLeft(b, x); Canvas.SetTop(b, y); c.Children.Add(b);
        }
    }
}
