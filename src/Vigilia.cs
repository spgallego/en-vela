using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace EnVela
{
    public enum Fin { Ninguno, Tiempo, Manual, Bateria, Desenchufado }

    public struct Energia
    {
        public bool ConBateria;   // true solo si está tirando de la batería
        public int Porcentaje;
    }

    /// <summary>
    /// Mantiene el PC despierto hasta una hora concreta, o hasta que se apague (DateTime.MaxValue).
    ///
    /// Usa una "petición de energía" de Windows, que pertenece a este proceso: si el proceso
    /// desaparece por lo que sea (cierre, cuelgue, apagón), el kernel la retira y no hay nada que
    /// restaurar. La excepción es la tapa, que sí cambia un ajuste: ver Tapa.
    ///
    /// La caducidad se vigila en un hilo aparte, así que se cumple aunque la ventana se bloquee.
    /// </summary>
    public sealed class Vigilia : IDisposable
    {
        public const int BateriaMinima = 15;
        public static readonly TimeSpan Maximo = TimeSpan.FromDays(7);
        /// <summary>Margen al desenchufar con la tapa cerrada, por si solo es cambiar de enchufe.</summary>
        public static readonly TimeSpan MargenDesenchufe = TimeSpan.FromMinutes(1);
        static readonly TimeSpan CadaLatido = TimeSpan.FromMinutes(1);
        /// <summary>Milisegundos entre revisiones de batería y tapa. El final se clava aparte.</summary>
        public static int CadaRevision = 15 * 1000;

        readonly object llave = new object();
        readonly Func<DateTime> ahora;
        readonly Func<Energia> energia;
        readonly Tapa tapa;
        readonly Timer reloj;
        IntPtr peticion;
        bool activa, pantalla, pantallaPedida, conTapa = true, sinEnchufar, tapaPuesta;
        DateTime inicio, fin, ultimoLatido;
        DateTime? cerradaSinCorriente;

        /// <summary>Se lanza al activarse o terminar. Puede llegar desde cualquier hilo.</summary>
        public event Action Cambio;

        public Vigilia(Func<DateTime> ahoraUtc, Func<Energia> leerEnergia, Tapa tapa)
        {
            this.tapa = tapa;
            ahora = ahoraUtc;
            energia = leerEnergia;
            var motivo = new Motivo { Version = 0, Flags = 1, Texto = Textos.T("En vela: despierto a petición tuya", "En vela: kept awake at your request") };
            peticion = PowerCreateRequest(ref motivo);
            if (peticion == IntPtr.Zero || peticion == new IntPtr(-1))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            reloj = new Timer(delegate { Revisar(); }, null, Timeout.Infinite, Timeout.Infinite);
        }

        public bool Activa { get { lock (llave) return activa; } }
        public DateTime FinUtc { get { lock (llave) return fin; } }
        /// <summary>Encendida sin hora de fin.</summary>
        public bool SinFin { get { lock (llave) return activa && fin == DateTime.MaxValue; } }
        public Fin UltimoFin { get; private set; }
        public DateTime UltimoFinUtc { get; private set; }

        public TimeSpan Restante
        {
            get
            {
                lock (llave)
                {
                    if (!activa) return TimeSpan.Zero;
                    if (fin == DateTime.MaxValue) return TimeSpan.FromMinutes(Tiempos.Siempre);
                    TimeSpan r = fin - ahora();
                    return r > TimeSpan.Zero ? r : TimeSpan.Zero;
                }
            }
        }

        /// <summary>Parte de la orden que queda por cumplir, de 1 a 0.</summary>
        public double Fraccion
        {
            get
            {
                lock (llave)
                {
                    if (!activa) return 1;
                    double total = (fin - inicio).TotalSeconds;
                    double queda = (fin - ahora()).TotalSeconds;
                    return total <= 0 ? 0 : Math.Max(0, Math.Min(1, queda / total));
                }
            }
        }

        public bool Pantalla
        {
            get { lock (llave) return pantalla; }
            set { lock (llave) { pantalla = value; AjustarPantalla(); } }
        }

        /// <summary>Si debe aguantar también con la tapa cerrada (enchufado, salvo que lo diga SinEnchufar).</summary>
        public bool ConTapa
        {
            get { lock (llave) return conTapa; }
            set { lock (llave) { conTapa = value; AjustarTapa(); } }
        }

        /// <summary>Si con la tapa cerrada aguanta también sin enchufar, hasta BateriaMinima.</summary>
        public bool SinEnchufar
        {
            get { lock (llave) return sinEnchufar; }
            set
            {
                lock (llave)
                {
                    if (value == sinEnchufar) return;
                    sinEnchufar = value;
                    if (tapaPuesta) { tapa.Quitar(); tapaPuesta = false; }
                    AjustarTapa();
                }
            }
        }

        /// <summary>Si ahora mismo, encendida, cerrar la tapa suspendería el PC.</summary>
        public bool TapaSuspende
        {
            get
            {
                bool pila = energia().ConBateria;
                lock (llave) return activa && pila && !(tapaPuesta && sinEnchufar);
            }
        }

        /// <summary>Por qué no se ha podido con la tapa, o null si no hay problema.</summary>
        public string FalloTapa { get; private set; }

        /// <summary>Devuelve null si ha ido bien, o el motivo por el que no se ha activado.</summary>
        public string Activar(DateTime finUtc)
        {
            Energia e = energia();
            if (e.ConBateria && e.Porcentaje <= BateriaMinima)
                return Textos.T("Batería baja", "Low battery");

            lock (llave)
            {
                DateTime t = ahora();
                if (finUtc <= t) return Textos.T("Esa hora ya ha pasado.", "That time has already passed.");
                if (finUtc != DateTime.MaxValue && finUtc > t + Maximo) finUtc = t + Maximo;
                if (!activa)
                {
                    if (!PowerSetRequest(peticion, Tipo.Sistema))
                        return "Error " + Marshal.GetLastWin32Error();
                    activa = true;
                    inicio = t;
                }
                fin = finUtc;
                AjustarPantalla();
                AjustarTapa();
                Citar(t);
            }
            Avisar();
            return null;
        }

        public string Alargar(TimeSpan extra)
        {
            return Activar(FinUtc + extra);
        }

        public void Parar() { Terminar(Fin.Manual); }

        /// <summary>Próxima revisión: dentro de un rato o justo al acabar, lo que llegue antes.</summary>
        void Citar(DateTime t)
        {
            reloj.Change((int)Math.Max(20, Math.Min(CadaRevision, (fin - t).TotalMilliseconds + 20)), Timeout.Infinite);
        }

        /// <summary>Comprueba si toca terminar. Lo llama el reloj.</summary>
        public void Revisar()
        {
            Energia e = energia();
            Fin motivo = Fin.Ninguno;
            lock (llave)
            {
                if (!activa) return;
                DateTime t = ahora();
                if (!tapaPuesta || !e.ConBateria || !tapa.Cerrada) cerradaSinCorriente = null;
                else if (cerradaSinCorriente == null) cerradaSinCorriente = t;

                if (t >= fin) motivo = Fin.Tiempo;
                else if (e.ConBateria && e.Porcentaje <= BateriaMinima) motivo = Fin.Bateria;
                else if (!sinEnchufar && t - cerradaSinCorriente >= MargenDesenchufe) motivo = Fin.Desenchufado;
                else if (tapaPuesta && t - ultimoLatido >= CadaLatido) { ultimoLatido = t; tapa.Latido(); }
                if (motivo == Fin.Ninguno) Citar(t);
            }
            if (motivo == Fin.Ninguno) return;
            bool suspender = cerradaSinCorriente != null;
            Terminar(motivo);
            // Cerrado y sin corriente: seguramente va en una mochila, no esperes a la inactividad.
            if (suspender) tapa.Suspender();
        }

        void Terminar(Fin motivo)
        {
            lock (llave)
            {
                if (!activa) return;
                activa = false;
                reloj.Change(Timeout.Infinite, Timeout.Infinite);
                AjustarPantalla();
                AjustarTapa();
                PowerClearRequest(peticion, Tipo.Sistema);
                UltimoFin = motivo;
                UltimoFinUtc = ahora();
            }
            Avisar();
        }

        void AjustarPantalla()
        {
            bool quiero = activa && pantalla;
            if (quiero == pantallaPedida) return;
            bool ok = quiero ? PowerSetRequest(peticion, Tipo.Pantalla) : PowerClearRequest(peticion, Tipo.Pantalla);
            if (ok) pantallaPedida = quiero;
        }

        void AjustarTapa()
        {
            bool quiero = activa && conTapa;
            if (!quiero) FalloTapa = null;
            if (quiero == tapaPuesta) return;
            if (quiero)
            {
                FalloTapa = tapa.Poner(sinEnchufar);
                tapaPuesta = FalloTapa == null;
                ultimoLatido = ahora();
            }
            else
            {
                tapa.Quitar();
                tapaPuesta = false;
            }
        }

        void Avisar()
        {
            Action c = Cambio;
            if (c != null) c();
        }

        public void Dispose()
        {
            lock (llave)
            {
                if (peticion == IntPtr.Zero) return;
                activa = false;
                reloj.Dispose();
                AjustarTapa();
                CloseHandle(peticion);
                peticion = IntPtr.Zero;
            }
        }

        enum Tipo { Pantalla = 0, Sistema = 1 }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Motivo
        {
            public uint Version;
            public uint Flags;
            [MarshalAs(UnmanagedType.LPWStr)] public string Texto;
            public IntPtr Relleno1, Relleno2;   // la unión nativa es más grande que la cadena
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr PowerCreateRequest(ref Motivo motivo);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool PowerSetRequest(IntPtr peticion, Tipo tipo);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool PowerClearRequest(IntPtr peticion, Tipo tipo);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);
    }
}
