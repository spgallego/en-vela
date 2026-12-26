using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Color = System.Drawing.Color;

namespace EnVela
{
    /// <summary>Vive como un icono junto al reloj. Al pulsarlo sale la vela; con el botón derecho, el menú.</summary>
    public static class App
    {
        public const string Version = "5.1";
        /// <summary>Identidad ante Windows; la misma que lleva el acceso directo del menú Inicio.</summary>
        public const string Id = "EnVela.App";

        static Vigilia vigilia;
        static Vela vela;
        static Configuracion configuracion;
        static Forms.NotifyIcon icono;
        static Forms.Timer pulso;
        static string iconoPintado, casa, registro, ultimoFallo, nota;
        /// <summary>Por qué no compilan las velas hechas a medida, o null. Lo pone Compilar.ps1.</summary>
        public static string FalloMias;

        /// <summary>Arranca la app y no vuelve hasta que se sale. La llama EnVela.ps1.</summary>
        public static void Iniciar(string carpeta, bool oculta)
        {
            SetProcessDPIAware();
            SetCurrentProcessExplicitAppUserModelID(Id);
            bool primera;
            using (var unica = new Mutex(true, @"Local\EnVela.Unica", out primera))
            using (var abrir = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\EnVela.Abrir"))
            using (var salir = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\EnVela.Salir"))
            {
                if (!primera)
                {
                    AllowSetForegroundWindow(-1);
                    if (!oculta) abrir.Set();   // ya está en marcha: que salga la vela
                    return;
                }

                casa = carpeta;
                registro = Path.Combine(carpeta, "errores.txt");
                if (FalloMias != null) Apuntar("velas\\mias", FalloMias);
                Lamina.Carpeta = Path.Combine(carpeta, "arte");
                Forms.Application.SetUnhandledExceptionMode(Forms.UnhandledExceptionMode.CatchException);
                Forms.Application.ThreadException += (o, e) => Tropezar(e.Exception);
                var ui = new Forms.WindowsFormsSynchronizationContext();
                using (var tapa = new Tapa())
                using (vigilia = new Vigilia(() => DateTime.UtcNow, Sistema.LeerEnergia, tapa))
                using (icono = new Forms.NotifyIcon())
                using (pulso = new Forms.Timer())
                using (Menu menu = CrearMenu())
                using (vela = new Vela(vigilia, Sistema.Escala(), menu))
                {
                    AplicarTapa(Ajustes.Leer("Tapa", 1));
                    vigilia.Pantalla = Ajustes.Leer("Pantalla", 0) != 0;
                    vela.Tipo = Tipo.De(Ajustes.Leer("Vela", 0));
                    vela.Quieta = Ajustes.Leer("Quieta", 0) != 0;
                    vela.AlMostrar += Ritmo;
                    vela.AlEsconder += delegate { Ritmo(); SoltarMemoria(); };
                    icono.ContextMenuStrip = menu;
                    icono.MouseUp += AlPulsarIcono;
                    vigilia.Cambio += () => ui.Post(delegate { AlCambiar(); }, null);
                    pulso.Tick += delegate { Refrescar(); };
                    Arranque.Preparar(carpeta);
                    // Al apagar el PC se restaura la tapa; si al final no se apaga, el siguiente latido la vuelve a poner.
                    var centinela = new Centinela(tapa.Quitar, delegate { vigilia.Revisar(); Refrescar(); });
                    Refrescar();
                    Ritmo();
                    Sistema.FijarIcono();

                    Oidor.Abrir(orden => { string r = null; ui.Send(delegate { r = Responder(orden); }, null); return r; });
                    ThreadPool.RegisterWaitForSingleObject(abrir, delegate { ui.Post(delegate { Mostrar(); }, null); }, null, -1, false);
                    ThreadPool.RegisterWaitForSingleObject(salir, delegate { ui.Post(delegate { Forms.Application.Exit(); }, null); }, null, -1, true);
                    var luego = new Forms.Timer { Interval = oculta ? 3000 : 30 };
                    luego.Tick += delegate { luego.Dispose(); if (oculta) SoltarMemoria(); else Mostrar(); };
                    luego.Start();
                    Forms.Application.Run();
                    icono.Visible = false;
                    centinela.DestroyHandle();
                }
                GC.KeepAlive(unica);
            }
        }

        /// <summary>
        /// Un fallo nunca interrumpe a la persona: se apunta (lo da "estado" y queda en errores.txt), se esconde
        /// la vela y se sigue. Lo importante, que el PC aguante despierto, no depende de lo que se dibuja.
        /// </summary>
        static void Tropezar(Exception e)
        {
            Apuntar(e.GetType().Name + ": " + e.Message, e.ToString());
            try { vela.Abandonar(); if (vela.Tipo.AMedida) vela.Tipo = Tipo.De(0); } catch (Exception) { }     // si la culpa es de una vela a medida, vuelve la clásica
        }

        static void Apuntar(string que, string detalle)
        {
            ultimoFallo = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss") + " " + (que == "velas\\mias" ? que + ": " + detalle : que);
            try
            {
                var f = new FileInfo(registro);
                if (f.Exists && f.Length > 64 * 1024) f.Delete();
                File.AppendAllText(registro, "En vela " + Version + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + detalle + "\r\n\r\n");
            }
            catch (Exception) { }
        }

        static void Mostrar() { vela.Mostrar(Sistema.CentroIcono(icono)); }

        static void AlPulsarIcono(object o, Forms.MouseEventArgs e)
        {
            if (e.Button != Forms.MouseButtons.Left) return;
            // El propio clic ya la ha escondido al quitarle el foco: no la vuelvas a sacar.
            if (vela.Abierta || (DateTime.UtcNow - vela.OcultadaUtc).TotalMilliseconds < 350) vela.Ocultar();
            else Mostrar();
        }

        // ---- Menú y configuración ----------------------------------------------------

        static Menu CrearMenu()
        {
            var m = new Menu(Sistema.Escala());
            m.Opcion(Textos.T("Aguantar con la tapa cerrada", "Stay awake with the lid closed"), () => vigilia.ConTapa, delegate { PonerTapa(vigilia.ConTapa ? 0 : 1); });
            m.Opcion(Textos.T("Dejar la pantalla encendida", "Keep the screen on"), () => vigilia.Pantalla, delegate { PonerPantalla(!vigilia.Pantalla); });
            m.Opcion(Textos.T("Abrir al iniciar sesión", "Open at sign-in"), () => Arranque.Activado, delegate { Arranque.Poner(!Arranque.Activado); });
            m.Raya();
            m.Opcion(Textos.T("Salir", "Quit"), null, Forms.Application.Exit);
            m.Opcion(Textos.T("Configuración…", "Settings…"), null, Configurar);
            return m;
        }

        /// <summary>0, no; 1, enchufado; 2, también con batería. Lo último no está en el menú: solo se pide con una orden.</summary>
        static void PonerTapa(int modo) { AplicarTapa(modo); Ajustes.Guardar("Tapa", modo); }
        static void AplicarTapa(int modo) { vigilia.SinEnchufar = modo == 2; vigilia.ConTapa = modo != 0; }
        static void PonerPantalla(bool si) { vigilia.Pantalla = si; Ajustes.Guardar("Pantalla", si ? 1 : 0); }

        static void Configurar()
        {
            if (configuracion != null) { configuracion.Activate(); return; }
            vela.Ocultar();
            configuracion = new Configuracion(Sistema.Escala(), Sistema.CentroIcono(icono), vela.Tipo.Id, vela.Quieta,
                delegate(int i) { vela.Tipo = Tipo.De(i); Ajustes.Guardar("Vela", i); },
                delegate(bool q) { vela.Quieta = q; Ajustes.Guardar("Quieta", q ? 1 : 0); });
            configuracion.FormClosed += delegate { configuracion.Dispose(); configuracion = null; SoltarMemoria(); };
            configuracion.Show();
            configuracion.Activate();
        }

        // ---- Estado ------------------------------------------------------------------

        static void AlCambiar()
        {
            Refrescar();
            Ritmo();
            if (vigilia.Activa) return;
            string suya = nota; nota = null;
            string fin = Textos.T("La vela se ha consumido", "The candle has burned down");
            if (vigilia.UltimoFin == Fin.Bateria) Sistema.Avisar(icono, Textos.T("La vela se ha apagado", "The candle went out"), Textos.T("Queda poca batería.", "Battery is low."));
            else if (vigilia.UltimoFin == Fin.Tiempo) Sistema.Avisar(icono, suya ?? fin, suya == null ? Textos.T("El PC ya puede dormirse.", "Your PC can sleep now.") : fin + ".");
        }

        /// <summary>
        /// Cada cuánto se repinta: cada segundo a la vista, cada minuto escondida y encendida (el icono
        /// mengua muy despacio), y nunca si está apagada. La hora de fin la vigila Vigilia por su cuenta.
        /// </summary>
        static void Ritmo()
        {
            pulso.Interval = vela.Abierta ? 1000 : 60 * 1000;
            pulso.Enabled = vela.Abierta || vigilia.Activa;
        }

        static void Refrescar()
        {
            vela.Actualizar();

            bool activa = vigilia.Activa;
            string texto = activa ? "En vela " + Textos.Hasta(vigilia.FinUtc) : "En vela";
            if (icono.Text != texto) icono.Text = texto;
            int nivel = activa ? (int)Math.Round(vigilia.Fraccion * 12) : -1;   // solo se redibuja cuando se nota
            bool claro = Aspecto.Claro;
            string clave = nivel + "|" + claro;
            if (clave == iconoPintado) return;
            iconoPintado = clave;
            System.Drawing.Icon viejo = icono.Icon;
            icono.Icon = Dibujo.Icono(Forms.SystemInformation.SmallIconSize.Width, activa ? nivel / 12.0 : -1, claro ? Color.FromArgb(0x1C, 0x1C, 0x1E) : Color.White);
            icono.Visible = true;
            if (viejo != null) viejo.Dispose();
        }

        // ---- Órdenes desde fuera (ver Oidor) -----------------------------------------

        static string Responder(string orden)
        {
            string[] p = orden.Split(new[] { ' ' }, 3);
            bool si = p.Length > 1 && p[1] == "si";
            switch (p[0])
            {
                case "estado": break;
                case "encender":
                    int min = 0;
                    bool siempre = p.Length > 1 && p[1] == "siempre";
                    if (!siempre && (p.Length < 2 || !int.TryParse(p[1], out min) || min < 1 || min > Tiempos.Maximo)) return Error("minutos: de 1 a " + Tiempos.Maximo + ", o siempre");
                    string fallo = vigilia.Activar(siempre ? DateTime.MaxValue : DateTime.UtcNow.AddMinutes(min));
                    if (fallo != null) return Error(fallo);
                    nota = p.Length > 2 && p[2].Trim() != "" ? p[2].Trim() : null;
                    break;
                case "apagar": vigilia.Parar(); break;
                case "tapa": PonerTapa(si ? 1 : p.Length > 1 && p[1] == "siempre" ? 2 : 0); break;
                case "pantalla": PonerPantalla(si); break;
                case "inicio": Arranque.Poner(si); break;
                case "llama": vela.Quieta = !si; Ajustes.Guardar("Quieta", si ? 0 : 1); break;
                case "velas":
                    return "{\"ok\":true,\"velas\":[" + string.Join(",", Array.ConvertAll(Tipo.Todos, x => Comillas(x.Nombre))) + "]}";
                case "vela":
                    string cual = orden.Substring(4).Trim();
                    Tipo t = Array.Find(Tipo.Todos, x => string.Equals(x.Es, cual, StringComparison.OrdinalIgnoreCase) || string.Equals(x.En, cual, StringComparison.OrdinalIgnoreCase));
                    if (t == null) return Error("no hay ninguna vela que se llame " + cual + "; mira la orden velas");
                    if (configuracion != null) configuracion.Close();
                    vela.Tipo = t; Ajustes.Guardar("Vela", t.Id);
                    break;
                // Lo copia la app y no quien lo pide: un agente aislado escribiría en su copia privada de la carpeta
                case "anadir":
                    try
                    {
                        string de = orden.Substring(6).Trim(), a = Path.Combine(casa, "velas", "mias");
                        Directory.CreateDirectory(a);
                        File.WriteAllText(Path.Combine(a, Path.GetFileName(de)), File.ReadAllText(de), new System.Text.UTF8Encoding(true));
                    }
                    catch (Exception e) { return Error(e.Message); }
                    break;
                case "quitar":
                    string suyo = Path.Combine(casa, "velas", "mias", Path.GetFileNameWithoutExtension(orden.Substring(6).Trim()) + ".cs");
                    if (!File.Exists(suyo)) return Error("no hay ninguna vela a medida en " + suyo);
                    File.Delete(suyo);
                    break;
                case "reiniciar":
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "conhost.exe"),
                        "powershell.exe -NoProfile -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File \"" + Path.Combine(casa, "EnVela.ps1") + "\" -Tras " + System.Diagnostics.Process.GetCurrentProcess().Id)
                        { WindowStyle = System.Diagnostics.ProcessWindowStyle.Minimized, UseShellExecute = true });
                    var ya = new Forms.Timer { Interval = 150 };
                    ya.Tick += delegate { ya.Dispose(); Forms.Application.Exit(); };
                    ya.Start();
                    break;
                default: return Error("orden desconocida: " + p[0]);
            }
            bool activa = vigilia.Activa;
            string ojo = !vigilia.TapaSuspende ? null : "No está enchufado: si cierra la tapa, el PC se suspende y lo que esté en marcha se para. Díselo al usuario. "
                + "Si quiere que aguante también así, hasta el 15 % de batería, la orden es: tapa siempre (en una mochila se calienta)";
            return "{\"ok\":true,\"version\":\"" + Version + "\",\"proceso\":" + System.Diagnostics.Process.GetCurrentProcess().Id + ",\"encendida\":" + Json(activa)
                + ",\"minutos\":" + (vigilia.SinFin ? "null" : ((int)Math.Ceiling(vigilia.Restante.TotalMinutes)).ToString())
                + ",\"sin_hora\":" + Json(vigilia.SinFin)
                + ",\"hasta\":" + (activa && !vigilia.SinFin ? "\"" + vigilia.FinUtc.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:ss") + "\"" : "null")
                + ",\"aviso\":" + (nota == null ? "null" : Comillas(nota)) + ",\"vela\":" + Comillas(vela.Tipo.Nombre)
                + ",\"tapa\":" + Json(vigilia.ConTapa) + ",\"tapa_sin_enchufar\":" + Json(vigilia.ConTapa && vigilia.SinEnchufar) + ",\"tapa_ok\":" + Json(vigilia.FalloTapa == null) + ",\"pantalla\":" + Json(vigilia.Pantalla)
                + ",\"inicio\":" + Json(Arranque.Activado) + ",\"icono_fijado\":" + Json(Ajustes.Leer("Fijado", 0) != 0)
                + ",\"ojo\":" + (ojo == null ? "null" : Comillas(ojo))
                + ",\"ultimo_fallo\":" + (ultimoFallo == null ? "null" : Comillas(ultimoFallo)) + "}";
        }

        static string Json(bool b) { return b ? "true" : "false"; }
        static string Comillas(string t) { return "\"" + t.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ") + "\""; }
        static string Error(string t) { return "{\"ok\":false,\"error\":" + Comillas(t) + "}"; }

        /// <summary>Devuelve a Windows la memoria que no hace falta mientras solo es un icono.</summary>
        public static void SoltarMemoria()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            SetProcessWorkingSetSize(new IntPtr(-1), new IntPtr(-1), new IntPtr(-1));
        }

        [DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int proceso);
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();
        [DllImport("kernel32.dll")]
        static extern bool SetProcessWorkingSetSize(IntPtr proceso, IntPtr min, IntPtr max);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SetCurrentProcessExplicitAppUserModelID(string id);
    }

    /// <summary>Ventana invisible que oye los avisos de Windows: que se apaga, que despierta, que se desenchufa o que cambia de tema.</summary>
    sealed class Centinela : Forms.NativeWindow
    {
        readonly Action alApagarse, alCambiarAlgo;

        public Centinela(Action alApagarse, Action alCambiarAlgo)
        {
            this.alApagarse = alApagarse;
            this.alCambiarAlgo = alCambiarAlgo;
            CreateHandle(new Forms.CreateParams { Caption = "EnVela.Centinela" });
        }

        protected override void WndProc(ref Forms.Message m)
        {
            const int QueryEndSession = 0x11, SettingChange = 0x1A, PowerBroadcast = 0x218;
            if (m.Msg == QueryEndSession) { alApagarse(); m.Result = new IntPtr(1); return; }
            base.WndProc(ref m);
            if (m.Msg == SettingChange || m.Msg == PowerBroadcast) alCambiarAlgo();
        }
    }

    /// <summary>Lo último que se eligió, para encontrarlo igual la próxima vez.</summary>
    static class Ajustes
    {
        const string Clave = @"HKEY_CURRENT_USER\Software\EnVela";

        public static int Leer(string nombre, int siFalta)
        {
            object v = Registry.GetValue(Clave, nombre, siFalta);
            return v is int ? (int)v : siFalta;
        }

        public static void Guardar(string nombre, int valor) { Registry.SetValue(Clave, nombre, valor); }
    }

    /// <summary>Abrir al iniciar sesión, solo si se marca en el menú. Se ve en Administrador de tareas > Aplicaciones de arranque.</summary>
    static class Arranque
    {
        const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Nombre = "EnVela";
        static string orden;

        public static bool Activado
        {
            get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Clave)) return k != null && k.GetValue(Nombre) != null; }
        }

        public static void Preparar(string carpeta)
        {
            orden = "\"" + Path.Combine(Environment.SystemDirectory, "conhost.exe") + "\" powershell.exe -NoProfile -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File \""
                + Path.Combine(carpeta, "EnVela.ps1") + "\" -Oculta";
        }

        public static void Poner(bool si)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Clave))
                if (si) k.SetValue(Nombre, orden); else k.DeleteValue(Nombre, false);
        }
    }

    static class Sistema
    {
        /// <summary>Si Windows tiene los efectos de animación activados.</summary>
        public static bool Animaciones { get { int si = 1; SystemParametersInfo(0x1042, 0, ref si, 0); return si != 0; } }

        /// <summary>Si ese trozo de pantalla es más bien oscuro. Se mira un momento, al salir la vela, y no se guarda.</summary>
        public static bool FondoOscuro(System.Drawing.Rectangle r)
        {
            try
            {
                r.Intersect(Forms.Screen.PrimaryScreen.Bounds);
                using (var b = new System.Drawing.Bitmap(r.Width, r.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
                {
                    using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen(r.Location, System.Drawing.Point.Empty, r.Size);
                    long suma = 0; int n = 0;
                    foreach (int p in Aspecto.Pixeles(b)) if (n++ % 7 == 0) suma += 3 * (p >> 16 & 255) + 6 * (p >> 8 & 255) + (p & 255);
                    return suma * 7 / n < 10 * 118;
                }
            }
            catch (Exception) { return !Aspecto.Claro; }        // sin permiso para mirar: lo que diga el tema
        }

        /// <summary>Una notificación de Windows, sin sonido. ShowBalloonTip no deja quitárselo.</summary>
        public static void Avisar(Forms.NotifyIcon icono, string titulo, string texto)
        {
            IntPtr ventana; int id;
            if (!Interior(icono, out ventana, out id)) return;
            var d = new Notificacion { Tam = Marshal.SizeOf(typeof(Notificacion)), Ventana = ventana, Id = id, Que = 0x10, Titulo = Corto(titulo, 63), Texto = Corto(texto, 255), Modo = 0x10 | 0x80 };
            Shell_NotifyIcon(1, ref d);
        }

        static string Corto(string t, int n) { return t.Length <= n ? t : t.Substring(0, n - 1) + "…"; }

        /// <summary>La ventana y el número con los que Windows conoce el icono: WinForms no los da.</summary>
        static bool Interior(Forms.NotifyIcon icono, out IntPtr ventana, out int id)
        {
            var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var v = typeof(Forms.NotifyIcon).GetField("window", f);
            var n = typeof(Forms.NotifyIcon).GetField("id", f);
            ventana = v == null || n == null ? IntPtr.Zero : ((Forms.NativeWindow)v.GetValue(icono)).Handle;
            id = ventana == IntPtr.Zero ? 0 : (int)n.GetValue(icono);
            return ventana != IntPtr.Zero;
        }

        /// <summary>Si esa ventana es la que está usando la persona.</summary>
        public static bool Delante(IntPtr ventana) { return GetForegroundWindow() == ventana; }

        /// <summary>Milisegundos desde la última vez que se tocó el ratón o el teclado.</summary>
        public static int SinTocar()
        {
            var u = new Ultimo { Tam = 8 };
            GetLastInputInfo(ref u);
            return (int)((uint)Environment.TickCount - u.Cuando);
        }

        public static Energia LeerEnergia()
        {
            Forms.PowerStatus p = Forms.SystemInformation.PowerStatus;
            bool hay = (p.BatteryChargeStatus & Forms.BatteryChargeStatus.NoSystemBattery) == 0 && p.BatteryLifePercent <= 1;
            return new Energia
            {
                ConBateria = hay && p.PowerLineStatus == Forms.PowerLineStatus.Offline,
                Porcentaje = (int)Math.Round(p.BatteryLifePercent * 100)
            };
        }

        public static bool TemaClaro(string valor)
        {
            object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", valor, 1);
            return !(v is int) || (int)v != 0;
        }

        public static double Escala()
        {
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96.0;
        }

        /// <summary>Dónde está el icono en la barra (o la flecha, si Windows lo tiene escondido), en píxeles.</summary>
        public static double? CentroIcono(Forms.NotifyIcon icono)
        {
            IntPtr ventana; int id;
            if (!Interior(icono, out ventana, out id)) return null;
            var q = new Icono { Tam = Marshal.SizeOf(typeof(Icono)), Ventana = ventana, Id = id };
            Rectangulo r;
            return Shell_NotifyIconGetRect(ref q, out r) == 0 && r.Der > r.Izq ? (r.Izq + r.Der) / 2.0 : (double?)null;
        }

        /// <summary>
        /// Pide que el icono esté siempre a la vista y no tras la flecha: lo mismo que activarlo en
        /// Configuración > Personalización > Barra de tareas. Solo la primera vez; si luego se esconde, se respeta.
        /// </summary>
        public static void FijarIcono()
        {
            if (Ajustes.Leer("Fijado", 0) != 0) return;
            string yo = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
            string cola = Path.Combine("WindowsPowerShell", "v1.0", Path.GetFileName(yo));
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings"))
            {
                if (k == null) return;
                foreach (string nombre in k.GetSubKeyNames())
                    using (RegistryKey i = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings\" + nombre, true))
                    {
                        string ruta = i == null ? null : i.GetValue("ExecutablePath") as string;
                        if (ruta == null || !ruta.EndsWith(cola, StringComparison.OrdinalIgnoreCase)) continue;
                        i.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                        Ajustes.Guardar("Fijado", 1);
                    }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Ultimo { public int Tam; public uint Cuando; }
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref Ultimo u);
        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(int que, int a, ref int valor, int b);
        [StructLayout(LayoutKind.Sequential)]
        struct Icono { public int Tam; public IntPtr Ventana; public int Id; public Guid Guid; }
        [StructLayout(LayoutKind.Sequential)]
        struct Rectangulo { public int Izq, Arr, Der, Aba; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Notificacion
        {
            public int Tam; public IntPtr Ventana; public int Id, Que, Mensaje; public IntPtr Dibujo;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Rotulo;
            public int Estado, Mascara;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Texto;
            public int Plazo;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Titulo;
            public int Modo; public Guid Guid; public IntPtr DibujoGrande;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern bool Shell_NotifyIcon(int orden, ref Notificacion d);
        [DllImport("shell32.dll")]
        static extern int Shell_NotifyIconGetRect(ref Icono i, out Rectangulo r);
    }
}
