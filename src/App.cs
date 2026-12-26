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
        public const string Version = "4.0";
        /// <summary>Identidad ante Windows; la misma que lleva el acceso directo del menú Inicio.</summary>
        public const string Id = "EnVela.App";

        static Vigilia vigilia;
        static Vela vela;
        static Configuracion configuracion;
        static Forms.NotifyIcon icono;
        static Forms.Timer pulso;
        static string iconoPintado, registro, ultimoFallo;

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

                registro = Path.Combine(carpeta, "errores.txt");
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
                    vigilia.ConTapa = Ajustes.Leer("Tapa", 1) != 0;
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
            ultimoFallo = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss") + " " + e.GetType().Name + ": " + e.Message;
            try
            {
                var f = new FileInfo(registro);
                if (f.Exists && f.Length > 64 * 1024) f.Delete();
                File.AppendAllText(registro, "En vela " + Version + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + e + "\r\n\r\n");
            }
            catch (Exception) { }
            try { vela.Abandonar(); } catch (Exception) { }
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
            m.Opcion(Textos.T("Con la tapa cerrada", "With the lid closed"), () => vigilia.ConTapa, delegate { PonerTapa(!vigilia.ConTapa); });
            m.Opcion(Textos.T("Con la pantalla encendida", "With the screen on"), () => vigilia.Pantalla, delegate { PonerPantalla(!vigilia.Pantalla); });
            m.Opcion(Textos.T("Abrir al iniciar sesión", "Open at sign-in"), () => Arranque.Activado, delegate { Arranque.Poner(!Arranque.Activado); });
            m.Raya();
            m.Opcion(Textos.T("Salir", "Quit"), null, Forms.Application.Exit);
            m.Opcion(Textos.T("Configuración", "Settings"), null, Configurar);
            return m;
        }

        static void PonerTapa(bool si) { vigilia.ConTapa = si; Ajustes.Guardar("Tapa", si ? 1 : 0); }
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
            if (!vigilia.Activa && vigilia.UltimoFin == Fin.Bateria)
                icono.ShowBalloonTip(5000, Textos.T("La vela se ha apagado", "The candle went out"),
                    Textos.T("Queda poca batería.", "Battery is low."), Forms.ToolTipIcon.None);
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
            string[] p = orden.Split(' ');
            bool si = p.Length > 1 && p[1] == "si";
            switch (p[0])
            {
                case "estado": break;
                case "encender":
                    int min;
                    if (p.Length < 2 || !int.TryParse(p[1], out min) || min < 1 || min > Tiempos.Maximo) return Error("minutos: de 1 a " + Tiempos.Maximo);
                    string fallo = vigilia.Activar(DateTime.UtcNow.AddMinutes(min));
                    if (fallo != null) return Error(fallo);
                    break;
                case "apagar": vigilia.Parar(); break;
                case "tapa": PonerTapa(si); break;
                case "pantalla": PonerPantalla(si); break;
                case "inicio": Arranque.Poner(si); break;
                default: return Error("orden desconocida: " + p[0]);
            }
            bool activa = vigilia.Activa;
            return "{\"ok\":true,\"version\":\"" + Version + "\",\"encendida\":" + Json(activa)
                + ",\"minutos\":" + (int)Math.Ceiling(vigilia.Restante.TotalMinutes)
                + ",\"hasta\":" + (activa ? "\"" + vigilia.FinUtc.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:ss") + "\"" : "null")
                + ",\"tapa\":" + Json(vigilia.ConTapa) + ",\"tapa_ok\":" + Json(vigilia.FalloTapa == null) + ",\"pantalla\":" + Json(vigilia.Pantalla)
                + ",\"inicio\":" + Json(Arranque.Activado) + ",\"icono_fijado\":" + Json(Ajustes.Leer("Fijado", 0) != 0)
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
            // WinForms no lo da: hay que preguntarle a Windows con la ventana y el número internos del icono.
            var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var v = typeof(Forms.NotifyIcon).GetField("window", f);
            var n = typeof(Forms.NotifyIcon).GetField("id", f);
            if (v == null || n == null) return null;
            var q = new Icono { Tam = Marshal.SizeOf(typeof(Icono)), Ventana = ((Forms.NativeWindow)v.GetValue(icono)).Handle, Id = (int)n.GetValue(icono) };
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
        [DllImport("shell32.dll")]
        static extern int Shell_NotifyIconGetRect(ref Icono i, out Rectangulo r);
    }
}
