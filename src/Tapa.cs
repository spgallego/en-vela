using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace EnVela
{
    /// <summary>
    /// Hace que cerrar la tapa no suspenda el PC, solo mientras está enchufado.
    ///
    /// Windows no deja pedir esto "prestado" como la suspensión por inactividad: hay que cambiar el
    /// ajuste del plan de energía, y ese cambio sobrevive a la app. Por eso va con red de seguridad:
    /// ANTES de cambiarlo se programa en Windows una tarea que lo devuelve a su sitio dentro de unos
    /// minutos o al iniciar sesión, y la app la va aplazando mientras viva. Si la app muere, se cuelga
    /// o se corta la luz, nadie la aplaza y la tarea se cumple.
    ///
    /// La tarea guarda además el valor original: mientras exista, hay algo pendiente de restaurar.
    /// </summary>
    public class Tapa : IDisposable
    {
        public const string Tarea = "EnVelaRestaurarTapa";
        public static TimeSpan Plazo = TimeSpan.FromMinutes(3);

        static Guid Botones = new Guid("4f971e89-eebd-4455-a8de-9e59040e7347");
        static Guid AccionTapa = new Guid("5ca83367-6e45-459f-a27b-476b1d01c936");
        static Guid EstadoTapa = new Guid("ba3e0f4d-b817-4094-a2d1-d56379e6a0f3");
        const uint NoHacerNada = 0;

        readonly object llave = new object();
        readonly Aviso aviso;   // referencia viva: Windows guarda el puntero
        IntPtr registro;
        volatile bool cerrada;
        bool puesta;
        Guid plan;
        uint original;

        public Tapa()
        {
            aviso = AlCambiar;
            var p = new Suscripcion { Funcion = aviso };
            PowerSettingRegisterNotification(ref EstadoTapa, 2, ref p, out registro);
            // Restos de una ejecución anterior que no terminó bien.
            if (LeerPendiente(out plan, out original)) Restaurar();
        }

        public virtual bool Cerrada { get { return cerrada; } }

        /// <summary>Devuelve null si ha ido bien, o el motivo por el que no.</summary>
        public virtual string Poner()
        {
            lock (llave)
            {
                try
                {
                    // Si hay una restauración pendiente, el valor bueno es el suyo y no el actual.
                    if (!LeerPendiente(out plan, out original))
                    {
                        plan = PlanActivo();
                        if (PowerReadACValueIndex(IntPtr.Zero, ref plan, ref Botones, ref AccionTapa, out original) != 0)
                            return Fallo;
                        if (original == NoHacerNada) return null;   // ya está como hace falta
                    }
                    Programar();
                    puesta = true;
                    if (Escribir(NoHacerNada)) return null;
                    Restaurar();
                    return Fallo;
                }
                catch (Exception)
                {
                    return Fallo;   // sin red de seguridad no se toca nada
                }
            }
        }

        static string Fallo { get { return Textos.T("No cierres la tapa", "Keep the lid open"); } }

        /// <summary>Aplaza la restauración. Si algo la adelantó (p. ej. una suspensión larga), vuelve a poner el ajuste.</summary>
        public virtual void Latido()
        {
            lock (llave)
            {
                if (!puesta) { Poner(); return; }
                uint v;
                Programar();
                if (PowerReadACValueIndex(IntPtr.Zero, ref plan, ref Botones, ref AccionTapa, out v) == 0 && v != NoHacerNada)
                    Escribir(NoHacerNada);
            }
        }

        public virtual void Quitar()
        {
            lock (llave) if (puesta) Restaurar();
        }

        /// <summary>Suspende ya, como habría pasado al cerrar la tapa en modo normal.</summary>
        public virtual void Suspender() { SetSuspendState(false, false, false); }

        void Restaurar()
        {
            // La tarea solo se borra si el ajuste ha vuelto a su sitio; si no, que lo intente ella.
            if (Escribir(original)) BorrarTarea();
            puesta = false;
        }

        bool Escribir(uint valor)
        {
            if (PowerWriteACValueIndex(IntPtr.Zero, ref plan, ref Botones, ref AccionTapa, valor) != 0) return false;
            Guid activo = PlanActivo();
            return PowerSetActiveScheme(IntPtr.Zero, ref activo) == 0;   // sin esto Windows no se entera
        }

        static Guid PlanActivo()
        {
            IntPtr p;
            uint e = PowerGetActiveScheme(IntPtr.Zero, out p);
            if (e != 0) throw new InvalidOperationException("error " + e);
            try { return (Guid)Marshal.PtrToStructure(p, typeof(Guid)); }
            finally { LocalFree(p); }
        }

        // ---- La tarea de seguridad ---------------------------------------------------

        static dynamic Programador()
        {
            dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            s.Connect();
            return s;
        }

        void Programar()
        {
            string yo = WindowsIdentity.GetCurrent().Name;
            dynamic s = Programador();
            dynamic t = s.NewTask(0);
            t.RegistrationInfo.Description = Textos.T("Red de seguridad de En vela: devuelve la tapa a su ajuste normal si la app no pudo hacerlo.",
                "En vela safety net: puts the lid setting back to normal if the app could not.");
            t.Data = plan + "|" + original;
            t.Principal.UserId = yo;
            t.Principal.LogonType = 3;   // con la sesión del usuario, sin permisos especiales
            t.Settings.DisallowStartIfOnBatteries = false;
            t.Settings.StopIfGoingOnBatteries = false;
            t.Settings.StartWhenAvailable = true;   // si el PC estaba apagado a esa hora, al volver

            dynamic hora = t.Triggers.Create(1);
            hora.StartBoundary = (DateTime.Now + Plazo).ToString("yyyy-MM-dd'T'HH:mm:ss");
            dynamic sesion = t.Triggers.Create(9);
            sesion.UserId = yo;

            // Solo herramientas de Windows: funciona aunque se borre o se mueva la carpeta de la app.
            dynamic a = t.Actions.Create(0);
            a.Path = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            a.Arguments = "/c powercfg /setacvalueindex " + plan + " " + Botones + " " + AccionTapa + " " + original
                + " & powercfg /setactive SCHEME_CURRENT & schtasks /delete /tn " + Tarea + " /f";
            s.GetFolder("\\").RegisterTaskDefinition(Tarea, t, 6, null, null, 3);
        }

        static bool LeerPendiente(out Guid plan, out uint original)
        {
            plan = Guid.Empty; original = 0;
            try
            {
                string[] d = ((string)Programador().GetFolder("\\").GetTask(Tarea).Definition.Data).Split('|');
                return Guid.TryParse(d[0], out plan) && uint.TryParse(d[1], out original);
            }
            catch (FileNotFoundException) { return false; }
        }

        static void BorrarTarea()
        {
            try { Programador().GetFolder("\\").DeleteTask(Tarea, 0); }
            catch (FileNotFoundException) { }
        }

        // ---- Tapa abierta o cerrada --------------------------------------------------

        uint AlCambiar(IntPtr contexto, uint tipo, IntPtr ajuste)
        {
            // POWERBROADCAST_SETTING: guid (16 bytes), longitud (4) y el dato; 0 es cerrada.
            if (tipo == 0x8013 && ajuste != IntPtr.Zero) cerrada = Marshal.ReadInt32(ajuste, 20) == 0;
            return 0;
        }

        public void Dispose()
        {
            Quitar();
            if (registro != IntPtr.Zero) PowerSettingUnregisterNotification(registro);
            registro = IntPtr.Zero;
            GC.KeepAlive(aviso);
        }

        delegate uint Aviso(IntPtr contexto, uint tipo, IntPtr ajuste);

        [StructLayout(LayoutKind.Sequential)]
        struct Suscripcion { public Aviso Funcion; public IntPtr Contexto; }

        [DllImport("powrprof.dll")]
        static extern uint PowerSettingRegisterNotification(ref Guid ajuste, uint tipo, ref Suscripcion destino, out IntPtr registro);
        [DllImport("powrprof.dll")]
        static extern uint PowerSettingUnregisterNotification(IntPtr registro);
        [DllImport("powrprof.dll")]
        static extern uint PowerGetActiveScheme(IntPtr raiz, out IntPtr plan);
        [DllImport("powrprof.dll")]
        static extern uint PowerSetActiveScheme(IntPtr raiz, ref Guid plan);
        [DllImport("powrprof.dll")]
        static extern uint PowerReadACValueIndex(IntPtr raiz, ref Guid plan, ref Guid sub, ref Guid ajuste, out uint valor);
        [DllImport("powrprof.dll")]
        static extern uint PowerWriteACValueIndex(IntPtr raiz, ref Guid plan, ref Guid sub, ref Guid ajuste, uint valor);
        [DllImport("powrprof.dll", SetLastError = true)]
        static extern bool SetSuspendState(bool hibernar, bool forzar, bool sinDespertar);
        [DllImport("kernel32.dll")]
        static extern IntPtr LocalFree(IntPtr p);
    }
}
