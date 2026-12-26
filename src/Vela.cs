using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace EnVela
{
    /// <summary>
    /// La vela: no hay ventana ni botones, solo ella de pie sobre la barra de tareas.
    ///
    /// Se estira y al soltarla se enciende; se toca y se apaga (o se vuelve a encender con la cera que
    /// le queda). Su altura es siempre el tiempo. Al hacer clic fuera, se hunde tras la barra.
    /// </summary>
    sealed class Vela : IDisposable
    {
        const double Ancho = 540, Alto = 530, Centro = Ancho / 2;
        const int Fluido = 12, Tranquilo = 50, Vistazo = 80;   // ms entre fotogramas: al moverse, solo la llama, sin foco
        const int Ausente = 60 * 1000;                         // sin tocar el PC un minuto, la llama deja de gastar

        readonly Vigilia vigilia;
        readonly Menu menu;
        readonly double s;                 // píxeles por unidad
        readonly Superficie w;
        readonly Forms.Timer reloj = new Forms.Timer();

        // Capas en píxeles; solo existen mientras la vela está a la vista
        readonly int ladoLuz;
        int anchoLlama, altoLlama;
        Figura figura;
        Manos manos;
        int[] luz, cera, llama, detras, rotulo;
        int anchoRotulo, altoRotulo;
        string textoRotulo, escena, ceraDibujada;
        bool oscuro;                       // si detrás de la vela hay algo oscuro

        // Lo que se mueve va con muelles: valor, velocidad y destino
        double alto, vAlto, altoObj, hundida, vHundida, hundidaObj, viva, vViva, brillo, visto, vaiven;
        DateTime antes, apagadaUtc, avisoHasta, encendidaUtc;
        bool abierta, estabaActiva, arrastrando, movida;

        enum Zona { Fuera, Cera, Fuego }
        enum Gesto { Ninguno, Encender, Apagar }
        Zona zona;                         // sobre qué está el ratón
        Gesto gesto;                       // lo que hacen el mechero o el apagavelas desde que se pulsa en la mecha
        bool gestoHecho;
        DateTime gestoDesde;
        Tipo tipo;
        double yRaton, altoRaton;
        int minutos;
        string aviso;

        public Tipo Tipo { get { return tipo; } set { tipo = value; if (cera != null) Reservar(); } }
        /// <summary>Llama sin movimiento.</summary>
        public bool Quieta { get; set; }
        public DateTime OcultadaUtc { get; private set; }
        public bool Abierta { get { return abierta; } }
        /// <summary>Al salir y al terminar de esconderse.</summary>
        public event Action AlMostrar, AlEsconder;

        public Vela(Vigilia v, double escala, Menu m)
        {
            vigilia = v;
            s = escala;
            menu = m;
            Tipo = Tipo.De(0);
            w = new Superficie(this, Ent(Ancho), Ent(Alto));
            ladoLuz = Ent(Pincel.LadoLuz);

            reloj.Tick += delegate { Cuadro(); };
            menu.Closed += delegate { if (w.Visible) w.BeginInvoke(new Action(delegate { if (Forms.Form.ActiveForm != w) Ocultar(); })); };
            w.Deactivate += delegate { if (!menu.Visible) Ocultar(); };
            w.FormClosing += (o, e) => { if (e.CloseReason == Forms.CloseReason.UserClosing) { e.Cancel = true; Ocultar(); } };
            w.KeyDown += AlTeclear;
            w.MouseDown += (o, e) =>
            {
                if (e.Button != Forms.MouseButtons.Left) return;
                zona = Donde(e.Location);
                if (zona == Zona.Fuera) { Ocultar(); return; }   // clic en el resplandor: es fuera de la vela
                if (zona == Zona.Fuego) { gesto = vigilia.Activa ? Gesto.Apagar : Gesto.Encender; gestoHecho = false; gestoDesde = DateTime.UtcNow; }
                Agarrar(e.Y / s);
            };
            w.MouseMove += (o, e) =>
            {
                Mover(e.Y / s);
                Zona ahora = Donde(e.Location);
                if (ahora != zona) { zona = ahora; Arrancar(); }
                Apuntar(DateTime.UtcNow);
            };
            w.MouseLeave += delegate { zona = Zona.Fuera; Arrancar(); };
            w.MouseUp += (o, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left) Soltar();
                else if (e.Button == Forms.MouseButtons.Right && Donde(e.Location) != Zona.Fuera) menu.Show(w, e.Location);
            };
            w.MouseCaptureChanged += delegate { if (arrastrando && !w.Capture) Soltar(); };
        }

        int Ent(double unidades) { return (int)Math.Round(unidades * s); }

        // Lo que se puede tocar, medido desde la mecha. La llama y la mecha, aparte: ahí se enciende con el mechero y se apaga con el apagavelas.
        const double AnchoFuego = 20;
        double AltoFuego { get { return vigilia.Activa ? 74 : 44; } }
        double AnchoCera { get { return Math.Max(tipo.Radio + tipo.Lejos, 12) + 13; } }

        Zona Donde(Point p)
        {
            double x = Math.Abs(p.X / s - Centro), y = p.Y / s, cima = Alto - alto - tipo.Alza;
            if (x < AnchoFuego && y < cima + 2 && y > cima - AltoFuego) return Zona.Fuego;
            return (x < AnchoCera && y > cima - 8) || (x < tipo.Base + 4 && y > Alto - tipo.Alza) ? Zona.Cera : Zona.Fuera;
        }

        public void Dispose() { reloj.Dispose(); w.Dispose(); if (manos != null) manos.Dispose(); }

        // ---- Salir y esconderse ------------------------------------------------------

        /// <param name="xIcono">Centro del icono junto al reloj, en píxeles, o null si no se sabe.</param>
        public void Mostrar(double? xIcono)
        {
            Rectangle zona = Forms.Screen.PrimaryScreen.WorkingArea;
            double x = xIcono ?? zona.Right - 150 * s;
            w.Location = new Point((int)(Math.Max(zona.Left + 130 * s, Math.Min(zona.Right - Math.Max(60, tipo.Base + 6) * s, x)) - w.Pw / 2.0), zona.Bottom - w.Ph);

            if (!abierta)
            {
                abierta = true;
                estabaActiva = vigilia.Activa;
                if (!vigilia.Activa) minutos = Ajustes.Leer("Minutos", 120);
                altoObj = Tiempos.Alto(MinutosAhora());
                if (!w.Visible) { alto = altoObj; vAlto = vHundida = vViva = 0; hundida = alto + 100; brillo = viva = estabaActiva ? 1 : 0; visto = 0; }
                hundidaObj = 0;
                aviso = null;
                textoRotulo = null;
                // Quien nunca la ha estirado ve cómo da un pequeño estirón: así se entiende sin decirlo.
                if (Ajustes.Leer("Estirada", 0) == 0 && !vigilia.Activa) Tras(650, delegate { if (!arrastrando && !vigilia.Activa) vAlto = 210; });
            }
            if (!w.Visible && tipo.Estilo != null && tipo.Estilo.MiraFondo)
                oscuro = Sistema.FondoOscuro(new Rectangle(w.Left + w.Pw / 2 - Ent(44), w.Bottom - Ent(alto + 60), Ent(88), Ent(alto + 60)));
            Reservar();
            figura.Oscuro = oscuro;
            antes = DateTime.UtcNow;
            Pintar(antes, false, false);
            w.Show();
            w.Activate();
            GetAsyncKeyState(1);   // olvida el clic con el que se ha abierto
            Arrancar();
            if (AlMostrar != null) AlMostrar();
        }

        public void Ocultar()
        {
            if (!abierta || arrastrando) return;
            abierta = false;
            OcultadaUtc = DateTime.UtcNow;
            hundidaObj = alto + 100;
            Arrancar();
        }

        /// <summary>Si algo ha fallado: fuera de la vista y sin seguir intentándolo. El PC sigue despierto.</summary>
        public void Abandonar()
        {
            abierta = arrastrando = false;
            Guardar();
        }

        void Reservar()
        {
            escena = ceraDibujada = null;
            if (figura != null && figura.Tipo == tipo) return;
            w.Reservar();
            if (luz == null) { luz = new int[ladoLuz * ladoLuz]; Pincel.Luz(luz, ladoLuz, ladoLuz); }
            figura = new Figura(tipo, s, Tiempos.AltoMax + 26);
            anchoLlama = Ent(figura.AnchoFuego);
            altoLlama = Ent(figura.AltoFuego);
            cera = new int[figura.W * figura.H];
            llama = new int[anchoLlama * altoLlama];
            detras = new int[anchoLlama * altoLlama];
        }

        void Guardar()
        {
            w.Hide();
            reloj.Stop();
            w.Soltar();
            luz = cera = llama = detras = rotulo = null;
            figura = null;
            zona = Zona.Fuera;
            gesto = Gesto.Ninguno;
            w.Cursor = Forms.Cursors.Default;
            if (manos != null) { manos.Dispose(); manos = null; }
            if (AlEsconder != null) AlEsconder();
        }

        static void Tras(int ms, Action que)
        {
            var t = new Forms.Timer { Interval = ms };
            t.Tick += delegate { t.Dispose(); que(); };
            t.Start();
        }

        // ---- El tiempo es la altura --------------------------------------------------

        double MinutosAhora() { return arrastrando || !vigilia.Activa ? minutos : vigilia.Restante.TotalMinutes; }

        void Encender()
        {
            if (minutos <= 0) minutos = Ajustes.Leer("Minutos", 120);
            string fallo = vigilia.Activar(minutos >= Tiempos.Siempre ? DateTime.MaxValue : DateTime.UtcNow.AddMinutes(minutos)) ?? vigilia.FalloTapa;
            if (fallo != null) Avisar(fallo);
        }

        void Tocar()
        {
            if (!vigilia.Activa) { Encender(); return; }
            minutos = Math.Max(1, (int)Math.Ceiling(vigilia.Restante.TotalMinutes));   // la cera que queda, queda
            vigilia.Parar();
        }

        /// <summary>Deja la vela en esa duración y la enciende; con 0, la apaga.</summary>
        void Dejar(int min)
        {
            minutos = min;
            altoObj = Tiempos.Alto(min);
            if (min == 0) { if (vigilia.Activa) vigilia.Parar(); return; }
            if (min < Tiempos.Siempre) Ajustes.Guardar("Minutos", min);     // sin hora, solo si se pide cada vez
            Ajustes.Guardar("Estirada", 1);
            Encender();
        }

        void Paso(int sentido)
        {
            int min = Tiempos.Vecino(MinutosAhora(), sentido);
            if (vigilia.Activa) Dejar(min);
            else { minutos = Math.Max(5, min); altoObj = Tiempos.Alto(minutos); }
            Arrancar();
        }

        void Avisar(string t) { aviso = t; avisoHasta = DateTime.UtcNow.AddSeconds(4); Arrancar(); }

        /// <summary>La llama Vigilia cuando algo cambia, y el reloj de la app de vez en cuando.</summary>
        public void Actualizar()
        {
            bool activa = vigilia.Activa;
            if (activa != estabaActiva)
            {
                estabaActiva = activa;
                if (activa) { encendidaUtc = DateTime.UtcNow; vViva = 5; }
                else
                {
                    apagadaUtc = DateTime.UtcNow;
                    if (vigilia.UltimoFin != Fin.Manual) minutos = 0;   // se consumió
                }
            }
            if (!w.Visible) return;
            if (!arrastrando) altoObj = Tiempos.Alto(MinutosAhora());
            Arrancar();
        }

        // ---- Ratón y teclado ---------------------------------------------------------

        void Agarrar(double y)
        {
            yRaton = y;
            altoRaton = alto;
            movida = false;
            minutos = (int)Math.Ceiling(MinutosAhora());
            arrastrando = true;
            Arrancar();
        }

        void Mover(double y)
        {
            if (!arrastrando) return;
            double sube = yRaton - y;
            if (!movida && Math.Abs(sube) < 4) return;
            movida = true;
            double a = altoRaton + sube;
            minutos = Tiempos.Minutos(a);
            // Al llegar a los topes cede un poco, como una goma; pasadas las 12 h, encaja arriba del todo
            if (a > Tiempos.AltoMax) a = Tiempos.AltoMax + 24 * (1 - Math.Exp(-(a - Tiempos.AltoMax) / 60));
            else if (a > Tiempos.AltoCorto) a = Tiempos.Alto(minutos) + 0.3 * (a - Tiempos.Alto(minutos));
            else if (a < Tiempos.AltoMin) a = Tiempos.AltoMin - 6 * (1 - Math.Exp(-(Tiempos.AltoMin - a) / 20));
            altoObj = a;
            Arrancar();
        }

        void Soltar()
        {
            if (!arrastrando) return;
            arrastrando = false;
            if (movida) { gesto = Gesto.Ninguno; Dejar(minutos); }
            else if (gesto == Gesto.Ninguno) Tocar();
            else
            {
                // Aunque el clic sea un visto y no visto, que dé tiempo a que baje el apagavelas o a que prenda el mechero
                int falta = (gesto == Gesto.Apagar ? Tapado : Chispazo) - (int)(DateTime.UtcNow - gestoDesde).TotalMilliseconds;
                if (falta > 5 && Sistema.Animaciones) { Tras(falta, Rematar); return; }
                Rematar();
            }
            Actualizar();
        }

        const int Tapado = 120, Chispazo = 190;      // ms

        void Rematar()
        {
            if (gesto != Gesto.Ninguno && !gestoHecho)
            {
                bool toca = vigilia.Activa == (gesto == Gesto.Apagar);   // por si entretanto ha cambiado sola
                gestoHecho = true;
                gestoDesde = DateTime.UtcNow;
                if (toca) Tocar();
            }
            Actualizar();
        }

        /// <summary>Pone el puntero que toca: mano normal en la cera, y en la mecha, el mechero o el apagavelas.</summary>
        void Apuntar(DateTime t)
        {
            if (cera == null) return;
            double ms = (t - gestoDesde).TotalMilliseconds;
            if (gesto != Gesto.Ninguno && ((arrastrando && movida) || (gestoHecho && (ms > 700 || zona != Zona.Fuego)))) gesto = Gesto.Ninguno;
            Forms.Cursor c;
            if (gesto == Gesto.Ninguno && (zona != Zona.Fuego || arrastrando)) c = zona == Zona.Fuera && !arrastrando ? Forms.Cursors.Default : Forms.Cursors.Hand;
            else
            {
                if (manos == null) manos = new Manos(s);
                if (gesto == Gesto.Apagar) c = manos.Apagavelas(gestoHecho ? (ms < 260 ? 1 : 1 - (ms - 260) / 160) : ms / Tapado);
                else if (gesto == Gesto.Encender) c = manos.Mechero(gestoHecho && ms > 240 ? -1 : (int)(ms / 65));
                else c = vigilia.Activa ? manos.Apagavelas(0) : manos.Mechero(-1);
            }
            if (w.Cursor != c) w.Cursor = c;
        }

        void AlTeclear(object o, Forms.KeyEventArgs e)
        {
            if (e.KeyCode == Forms.Keys.Escape) Ocultar();
            else if (e.KeyCode == Forms.Keys.Space || e.KeyCode == Forms.Keys.Enter) { Tocar(); Actualizar(); }
            else if (e.KeyCode == Forms.Keys.Up) Paso(1);
            else if (e.KeyCode == Forms.Keys.Down) Paso(-1);
        }

        // ---- Cada fotograma ----------------------------------------------------------

        void Arrancar()
        {
            if (cera == null) return;   // escondida: al irse, el ratón aún avisa de que ha salido, y ya no hay nada que pintar
            if (!reloj.Enabled) antes = DateTime.UtcNow;
            reloj.Interval = Fluido;
            reloj.Start();
        }

        static void Muelle(ref double x, ref double v, double destino, double fuerza, double freno, double dt)
        {
            for (int i = 0; i < 4; i++)
            {
                v += (fuerza * (destino - x) - freno * v) * dt / 4;
                x += v * dt / 4;
            }
        }

        void Cuadro()
        {
            // Si Windows no le ha dado el foco (estabas en otra cosa), no se entera de los clics de fuera: hay que mirarlos.
            bool sinFoco = abierta && !arrastrando && !menu.Visible && Forms.Form.ActiveForm != w;
            if (sinFoco && GetAsyncKeyState(1) != 0 && Donde(w.PointToClient(Forms.Cursor.Position)) == Zona.Fuera) Ocultar();
            if (sinFoco && reloj.Interval == Vistazo) return;   // solo miraba

            DateTime t = DateTime.UtcNow;
            double dt = Math.Min(0.05, (t - antes).TotalSeconds);
            antes = t;
            bool activa = vigilia.Activa, sinAnimar = !Sistema.Animaciones;
            bool danza = activa && !Quieta && !sinAnimar && Sistema.SinTocar() < Ausente;

            if (sinAnimar) { alto = altoObj; hundida = hundidaObj; brillo = viva = activa ? 1 : 0; vAlto = vHundida = vViva = 0; }
            else
            {
                if (arrastrando) Muelle(ref alto, ref vAlto, altoObj, 2600, 95, dt);     // pegada al dedo
                else Muelle(ref alto, ref vAlto, altoObj, 260, 23, dt);                  // al soltarla, se asienta
                if (hundidaObj > 0) Muelle(ref hundida, ref vHundida, hundidaObj, 190, 27, dt);
                else { Muelle(ref hundida, ref vHundida, 0, 150, 25, dt); if (hundida < 0) { hundida = 0; vHundida = 0; } }
                // Cerca del suelo la llama se va ahogando antes de soltarla
                double llamaObj = activa ? (arrastrando && gesto == Gesto.Apagar ? 0.45 : arrastrando ? Math.Max(0, Math.Min(1, (altoObj - Tiempos.AltoMin + 4) / 20)) : 1) : 0;
                if (activa) Muelle(ref viva, ref vViva, llamaObj, 170, 15, dt);
                else { viva = Math.Max(0, viva - dt * 7); vViva = 0; }
                brillo += (Math.Min(1, viva) - brillo) * Math.Min(1, dt * (activa ? 7 : 5));
                if (!activa && brillo < 0.004) brillo = 0;
            }

            bool humo = !activa && (t - apagadaUtc).TotalSeconds < 2.1 && !sinAnimar;
            if (danza || humo) vaiven += dt;
            bool hayAviso = aviso != null && t < avisoHasta;
            bool ver = abierta && (arrastrando || !activa || zona != Zona.Fuera || hayAviso || (t - encendidaUtc).TotalSeconds < 1.8) && !(minutos == 0 && !activa && !arrastrando);
            visto += ((ver ? 1 : 0) - visto) * (sinAnimar ? 1 : Math.Min(1, dt * (ver ? 11 : 9)));
            if (Math.Abs(visto - (ver ? 1 : 0)) < 0.01) visto = ver ? 1 : 0;

            Pintar(t, humo, hayAviso);
            Apuntar(t);

            if (!abierta && hundida > hundidaObj - 4) { Guardar(); return; }
            bool seMueve = arrastrando || gesto != Gesto.Ninguno || Math.Abs(alto - altoObj) > 0.15 || Math.Abs(vAlto) > 1 || Math.Abs(hundida - hundidaObj) > 0.3
                || (activa ? Math.Abs(viva - 1) > 0.01 || Math.Abs(vViva) > 0.05 || brillo < 0.985 : viva > 0 || brillo > 0) || (visto > 0 && visto < 1);
            // Lo quieto no gasta: sin nada que mover el reloj se para, y lo despierta el ratón o el pulso de la app
            if (seMueve || humo) reloj.Interval = Fluido;
            else if (danza) reloj.Interval = tipo.Estilo != null ? Math.Max(Tranquilo, tipo.Estilo.Ritmo) : Tranquilo;
            else if (sinFoco) reloj.Interval = Vistazo;
            else if (hayAviso || (activa && ver && zona == Zona.Fuera)) reloj.Interval = 250;
            else reloj.Stop();
        }

        void Pintar(DateTime t, bool humo, bool hayAviso)
        {
            double a = Math.Max(4, Math.Round(alto * s * 2) / (s * 2));   // a medio píxel: más fino no se nota
            double salto = tipo.Hechura == Hechura.Pixel ? Pincel.Gordo(s) / s : tipo.Estilo != null ? tipo.Estilo.Escalon : 0;
            if (salto > 0) a = Math.Max(2, Math.Round(a / salto)) * salto;
            double br = Math.Round(brillo * 128) / 128, cima = Alto - a - tipo.Alza;
            bool activa = vigilia.Activa;
            int baja = Ent(hundida), opaca = (int)(visto * 256);
            if (opaca > 0) Rotular(hayAviso);

            // Si solo se mueve la llama, basta con reponer lo que tiene detrás y pintarla encima
            int xl = (w.Pw - anchoLlama) / 2, yl = Ent(cima + figura.Pie) - altoLlama + baja;
            if (tipo.Estilo != null && tipo.Estilo.DiceTiempo) figura.Tiempo = CuantoQueda();
            string suCera = a + "|" + br + "|" + figura.Tiempo, ahora = suCera + "|" + activa + "|" + baja + "|" + opaca + "|" + textoRotulo;
            bool todo = ahora != escena;
            if (todo)
            {
                escena = ahora;
                if (suCera != ceraDibujada) { figura.Pintar(cera, a, br); ceraDibujada = suCera; }
                Array.Clear(w.Px, 0, w.Px.Length);
                // Un velo invisible alrededor de la cera: Windows deja pasar los clics donde no hay nada pintado
                int alCuerpo = Ent(cima - 8) + baja, aLaBase = Ent(Alto - tipo.Alza) + baja;
                for (int y = Math.Max(0, Ent(cima - AltoFuego) + baja); y < w.Ph; y++)
                {
                    int medio = Ent(y < alCuerpo ? AnchoFuego : y < aLaBase ? AnchoCera : Math.Max(AnchoCera, tipo.Base + 4));
                    for (int x = w.Pw / 2 - medio; x < w.Pw / 2 + medio; x++) w.Px[y * w.Pw + x] = 0x01000000;
                }
                w.Encima(luz, ladoLuz, ladoLuz, (w.Pw - ladoLuz) / 2, Ent(cima - (tipo.Mecha ? 2 : 34)) - ladoLuz / 2 + baja, (int)(br * 256 * tipo.Resplandor));
                w.Encima(cera, figura.W, figura.H, (w.Pw - figura.W) / 2, w.Ph - figura.H + baja, 256);
                if (opaca > 0)
                    w.Encima(rotulo, anchoRotulo, altoRotulo, Ent(Centro - Math.Max(tipo.Radio, tipo.Vuelo) - 2 - 6 * (1 - visto)) - anchoRotulo, Ent(Math.Min(Alto - 50, cima - 17) - 14) + baja, opaca);
                Copiar(xl, yl, 0, true);
            }
            // Lo alto del lienzo solo hace falta para el humo
            int desde = humo ? 0 : Math.Max(0, altoLlama - Ent(figura.AltoLlama));
            if (!todo) Copiar(xl, yl, desde, false);
            figura.Fuego(llama, anchoLlama, altoLlama, a, vaiven + 3, viva, humo ? (t - apagadaUtc).TotalSeconds : -1);
            w.Encima(llama, anchoLlama, altoLlama, xl, yl, 256, desde);
            if (todo) w.Volcar(0, 0, w.Pw, w.Ph); else w.Volcar(xl, yl + desde, anchoLlama, altoLlama - desde);
        }

        /// <summary>Guarda (o repone) el fondo sobre el que se mueve la llama.</summary>
        void Copiar(int x, int y, int desde, bool guardar)
        {
            for (int f = Math.Max(desde, -y); f < altoLlama && y + f < w.Ph; f++)
                if (guardar) Array.Copy(w.Px, (y + f) * w.Pw + x, detras, f * anchoLlama, anchoLlama);
                else Array.Copy(detras, f * anchoLlama, w.Px, (y + f) * w.Pw + x, anchoLlama);
        }

        string CuantoQueda() { return Textos.Duracion(vigilia.Activa && !arrastrando ? vigilia.Restante : TimeSpan.FromMinutes(minutos)); }

        /// <summary>El tiempo y la hora de fin.</summary>
        void Rotular(bool hayAviso)
        {
            bool activa = vigilia.Activa && !arrastrando;
            string c, h = "";
            if (hayAviso) c = aviso;
            else if (minutos == 0 && !activa) c = Textos.T("Apagar", "Off");
            else if (activa ? vigilia.SinFin : minutos >= Tiempos.Siempre) c = Textos.T("Hasta que la apagues", "Until you blow it out");
            else
            {
                c = CuantoQueda();
                h = Textos.Cuando(activa ? vigilia.FinUtc : DateTime.UtcNow.AddMinutes(minutos));
            }
            if (rotulo != null && textoRotulo == c + "|" + h) return;
            textoRotulo = c + "|" + h;
            rotulo = Aspecto.Capsula(c, h, s, out anchoRotulo, out altoRotulo);
        }

        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int tecla);

        /// <summary>Para un lector de pantalla es un deslizador que se enciende y se apaga.</summary>
        sealed class Superficie : Lienzo
        {
            readonly Vela vela;
            public Superficie(Vela v, int ancho, int alto) : base(ancho, alto) { vela = v; }
            protected override Forms.AccessibleObject CreateAccessibilityInstance() { return new Accesible(this); }

            sealed class Accesible : ControlAccessibleObject
            {
                readonly Vela v;
                public Accesible(Superficie s) : base(s) { v = s.vela; }
                public override Forms.AccessibleRole Role { get { return Forms.AccessibleRole.Slider; } }
                public override string Name { get { return Textos.T("Vela", "Candle"); } set { } }
                public override string DefaultAction { get { return v.vigilia.Activa ? Textos.T("Apagar", "Blow out") : Textos.T("Encender", "Light"); } }
                public override void DoDefaultAction() { v.Tocar(); v.Actualizar(); }
                public override string Value
                {
                    get { return (v.MinutosAhora() >= Tiempos.Siempre ? "" : Textos.Duracion(TimeSpan.FromMinutes(v.MinutosAhora()))) + (v.vigilia.Activa ? ", " + Textos.Hasta(v.vigilia.FinUtc) : ""); }
                    set { }
                }
            }
        }
    }
}
