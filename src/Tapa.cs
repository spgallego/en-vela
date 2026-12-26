using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace EnVela
{
    /// <summary>
    /// Hace que cerrar la tapa no suspenda el PC mientras está enchufado y, si se pide, tampoco con batería.
    ///
    /// Windows no deja pedir esto "prestado" como la suspensión por inactividad: hay que cambiar el
    /// ajuste del plan de energía, y ese cambio sobrevive a la app. Por eso va con red de seguridad:
    /// ANTES de cambiarlo se programa en Windows una tarea que lo devuelve a su sitio dentro de unos
    /// minutos o al iniciar sesión, y la app la va aplazando mientras viva. Si la app muere, se cuelga
    /// o se corta la luz, nadie la aplaza y la tarea se cumple.
    ///
    /// La tarea guarda además los valores originales: mientras exista, hay algo pendiente de restaurar.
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
        bool conPila;           // si se cambia también el ajuste con batería
        uint? originalPila;     // null si ese no se ha tocado

        public Tapa()
        {
            aviso = AlCambiar;
            var p = new Suscripcion { Funcion = aviso };
            PowerSettingRegisterNotification(ref EstadoTapa, 2, ref p, out registro);
            // Restos de una ejecución anterior que no terminó bien.
            if (LeerPendiente()) Restaurar();
        }

        public virtual bool Cerrada { get { return cerrada; } }

        /// <summary>Devuelve null si ha ido bien, o el motivo por el que no.</summary>
        /// <param name="conPila">También cuando no está enchufado.</param>
        public virtual string Poner(bool conPila)
        {
            lock (llave)
            {
                this.conPila = conPila;
                try
                {
                    // Si hay una restauración pendiente, el valor bueno es el suyo y no el actual.
                    if (!LeerPendiente())
                    {
                        plan = PlanActivo();
                        originalPila = null;
                        if (PowerReadACValueIndex(IntPtr.Zero, ref plan, ref Botones, ref AccionTapa, out original) != 0) return Fallo;
                    }
                    if (conPila && originalPila == null)
                    {
                        uint v;
                        if (PowerReadDCValueIndex(IntPtr.Zero, ref plan, ref Botones, ref AccionTapa, out v) != 0) return Fallo;
                        originalPila = v;
                    }
                    if (original == NoHacerNada && (originalPila ?? NoHacerNada) == NoHacerNada) return null;   // ya está como hace falta
                    Programar();
                    puesta = true;
                    if (Escribir(NoHacerNada, Pila)) return null;
                    Restaurar();
                    return Fallo;
                }
                catch (Exception)
                {
                    return Fallo;   // sin red de seguridad no se toca nada
                }
            }
        }

        /// <summary>Cómo debe quedar el ajuste con batería mientras la vela arde.</summary>
        uint Pila { get { return conPila ? NoHacerNada : originalPila ?? NoHacerNada; } }

        static string Fallo { get { return Textos.T("No cierres la tapa", "Keep the lid open"); } }

        /// <summary>Aplaza la restauración. Si algo la adelantó (p. ej. una suspensión larga), vuelve a poner el ajuste.</summary>
        public virtual void Latido()
        {
            lock (llave)
            {
                if (!puesta) { Poner(conPila); return; }
                uint v, w = Pila;
                Programar();
                if (PowerReadACValueIndex(IntPtr.Zero, ref plan, ref Botones, ref AccionTapa, out v) == 0
                    && (originalPila == null || PowerReadDCValueIndex(IntPtr.Zero, ref plan, ref Botones, ref AccionTapa, out w) == 0)
                    && (v != NoHacerNada || w != Pila))
                    Escribir(NoHacerNada, Pila);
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
            if (Escribir(original, originalPila ?? 0)) BorrarTarea();
            puesta = false;
        }

        bool Escribir(uint enchufado, uint conPila)
        {
            bool ok = PowerWriteACValueIndex(IntPtr.Zero, ref plan, ref Botones, ref AccionTapa, enchufado) == 0;
            if (originalPila != null) ok &= PowerWriteDCValueIndex(IntPtr.Zero, ref plan, ref Botones, ref AccionTapa, conPila) == 0;
            Guid activo = PlanActivo();
            return PowerSetActiveScheme(IntPtr.Zero, ref activo) == 0 && ok;   // sin esto Windows no se entera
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
            t.Data = plan + "|" + original + (originalPila == null ? "" : "|" + originalPila);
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
            string cual = " " + plan + " " + Botones + " " + AccionTapa + " ";
            a.Arguments = "/c powercfg /setacvalueindex" + cual + original + (originalPila == null ? "" : " & powercfg /setdcvalueindex" + cual + originalPila)
                + " & powercfg /setactive SCHEME_CURRENT & schtasks /delete /tn " + Tarea + " /f";
            s.GetFolder("\\").RegisterTaskDefinition(Tarea, t, 6, null, null, 3);
        }

        bool LeerPendiente()
        {
            try
            {
                string[] d = ((string)Programador().GetFolder("\\").GetTask(Tarea).Definition.Data).Split('|');
                uint pila;
                originalPila = d.Length > 2 && uint.TryParse(d[2], out pila) ? pila : (uint?)null;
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
        [DllImport("powrprof.dll")]
        static extern uint PowerReadDCValueIndex(IntPtr raiz, ref Guid plan, ref Guid sub, ref Guid ajuste, out uint valor);
        [DllImport("powrprof.dll")]
        static extern uint PowerWriteDCValueIndex(IntPtr raiz, ref Guid plan, ref Guid sub, ref Guid ajuste, uint valor);
        [DllImport("powrprof.dll", SetLastError = true)]
        static extern bool SetSuspendState(bool hibernar, bool forzar, bool sinDespertar);
        [DllImport("kernel32.dll")]
        static extern IntPtr LocalFree(IntPtr p);
    }
}
