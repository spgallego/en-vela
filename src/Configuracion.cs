using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Forms = System.Windows.Forms;

namespace EnVela
{
    /// <summary>
    /// La configuración: una estantería con las velas que hay. La encendida es la elegida.
    /// </summary>
    sealed class Configuracion : Forms.Form
    {
        const double Hueco = 74, Aire = 16, Holgado = 118, AltoNombre = 26, AltoFila = 46;
        const int PorFila = 6;
        static readonly int Filas = (Tipo.Todos.Length + PorFila - 1) / PorFila;

        readonly float s;
        readonly double estante;                    // lo alto de cada balda
        readonly Forms.Label nombre;
        bool tuvoFoco;
        readonly Muestra[] muestras = new Muestra[Tipo.Todos.Length];

        /// <param name="xCentro">Dónde centrarla, en píxeles, o null.</param>
        /// <param name="elegido">El Id de la vela en uso.</param>
        public Configuracion(double escala, double? xCentro, int elegido, bool quieta, Action<int> alElegir, Action<bool> alAquietar)
        {
            s = (float)escala;
            Text = Textos.T("Configuración de En vela", "En vela settings");
            FormBorderStyle = Forms.FormBorderStyle.None;
            AutoScaleMode = Forms.AutoScaleMode.None;
            StartPosition = Forms.FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            BackColor = Aspecto.Fondo;
            // En una pantalla pequeña, o con muchas velas a medida, las baldas se juntan hasta que caben
            double resto = 14 + AltoNombre + 9 + AltoFila + 6;
            estante = Math.Max(60, Math.Min(Holgado, (Forms.Screen.PrimaryScreen.WorkingArea.Height / s - 24 - resto) / Filas));
            ClientSize = new Size(Ent(Hueco * PorFila + 2 * Aire), Ent(14 + estante * Filas + AltoNombre + 9 + AltoFila + 6));

            nombre = new Forms.Label
            {
                TextAlign = ContentAlignment.MiddleCenter, Font = Aspecto.Letra(13 * s), ForeColor = Aspecto.Suave, UseCompatibleTextRendering = false,
                Bounds = new Rectangle(0, Ent(14 + estante * Filas), ClientSize.Width, Ent(AltoNombre))
            };
            for (int i = 0; i < muestras.Length; i++)
            {
                int cual = i;
                var m = muestras[i] = new Muestra(Tipo.Todos[i], s, estante, Tipo.Todos[i].Id == elegido) { Bounds = new Rectangle(Ent(Aire + Hueco * (i % PorFila)), Ent(14 + estante * (i / PorFila)), Ent(Hueco), Ent(estante)) };
                m.Click += delegate { Elegir(cual); alElegir(Tipo.Todos[cual].Id); };
                m.MouseEnter += delegate { nombre.Text = Tipo.Todos[cual].Nombre; };
                m.MouseLeave += delegate { NombrarElegida(); };
                Controls.Add(m);
            }
            var fila = new Interruptor(Textos.T("Llama en movimiento", "Moving flame"), s, !quieta)
            {
                Bounds = new Rectangle(Ent(Aire - 6), Ent(14 + estante * Filas + AltoNombre + 9), ClientSize.Width - 2 * Ent(Aire - 6), Ent(AltoFila))
            };
            fila.Cambio += delegate { alAquietar(!fila.Puesto); };
            Controls.Add(nombre);
            Controls.Add(fila);
            NombrarElegida();

            Rectangle z = Forms.Screen.PrimaryScreen.WorkingArea;
            int margen = Ent(12);
            Location = new Point(Math.Max(z.Left + margen, Math.Min(z.Right - margen - Width, (int)(xCentro ?? z.Right) - Width / 2)), z.Bottom - margen - Height);
            // Un clic fuera la cierra. Pero al abrirse, Windows aún le pasa el foco un instante al menú que se cierra: ese no cuenta.
            Activated += delegate { BeginInvoke(new Action(delegate { if (Sistema.Delante(Handle)) tuvoFoco = true; })); };
            Deactivate += delegate { if (tuvoFoco) Close(); };
        }

        int Ent(double u) { return (int)Math.Round(u * s); }

        void Elegir(int cual)
        {
            for (int i = 0; i < muestras.Length; i++) muestras[i].Encendida = i == cual;
            NombrarElegida();
        }

        void NombrarElegida() { foreach (Muestra m in muestras) if (m.Encendida) nombre.Text = m.AccessibleName; }

        protected override bool ProcessCmdKey(ref Forms.Message m, Forms.Keys tecla)
        {
            if (tecla == Forms.Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref m, tecla);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Aspecto.Esquinas(Handle); }

        protected override void OnPaint(Forms.PaintEventArgs e)
        {
            using (var b = new SolidBrush(Aspecto.Raya))
                e.Graphics.FillRectangle(b, Ent(Aire), Ent(14 + estante * Filas + AltoNombre + 5), Width - 2 * Ent(Aire), Math.Max(1, (int)s));
        }

        // ---- Piezas ------------------------------------------------------------------

        /// <summary>Algo que se pulsa con el ratón o con la barra espaciadora.</summary>
        abstract class Pieza : Forms.Control
        {
            protected readonly float s;
            protected Pieza(float escala)
            {
                s = escala;
                SetStyle(Forms.ControlStyles.AllPaintingInWmPaint | Forms.ControlStyles.OptimizedDoubleBuffer | Forms.ControlStyles.UserPaint | Forms.ControlStyles.Selectable, true);
                TabStop = true;
                Cursor = Forms.Cursors.Hand;
            }
            protected override void OnKeyDown(Forms.KeyEventArgs e) { if (e.KeyCode == Forms.Keys.Space || e.KeyCode == Forms.Keys.Enter) OnClick(e); base.OnKeyDown(e); }
            protected override void OnMouseDown(Forms.MouseEventArgs e) { Focus(); base.OnMouseDown(e); }
            protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
            protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
            /// <summary>El foco solo se dibuja si se está usando el teclado.</summary>
            protected void Foco(Graphics g)
            {
                if (!Focused || !ShowFocusCues) return;
                using (var t = new Pen(Aspecto.Acento, 1.5f * s))
                using (GraphicsPath p = Aspecto.Redondeado(s, s, Width - 2 * s - 1, Height - 2 * s - 1, 7 * s)) g.DrawPath(t, p);
            }
        }

        sealed class Muestra : Pieza
        {
            readonly Tipo tipo;
            readonly Figura f;
            readonly double cera;
            readonly Bitmap apagada, prendida;
            readonly double e;         // escala de la miniatura
            readonly int[] llama;
            readonly int anchoLlama, altoLlama, yLlama;
            readonly Forms.Timer nace = new Forms.Timer { Interval = 15 };
            double viva;
            bool encendida;

            public Muestra(Tipo t, float escala, double estante, bool si) : base(escala)
            {
                cera = t.Base > 0 ? 46 : 58;
                tipo = t;
                Text = AccessibleName = t.Nombre;
                AccessibleRole = Forms.AccessibleRole.RadioButton;
                // Todas a la misma escala, menos las que no cabrían
                e = s * Math.Min(0.80, Math.Min((estante - 12) / (t.Alza + cera + 72), (Hueco - 3) / (2 * Math.Max(t.Radio + t.Lejos * .7, t.Base))));
                if (t.Hechura == Hechura.Pixel) cera = Math.Round(cera * e / Pincel.Gordo(e)) * Pincel.Gordo(e) / e;
                if (t.Estilo != null && t.Estilo.Escalon > 0) cera = Math.Round(cera / t.Estilo.Escalon) * t.Estilo.Escalon;
                int w = (int)(Hueco * s), h = (int)(estante * s), suelo = h - (int)(4 * s);
                double cima = suelo - (t.Alza + cera) * e;
                f = new Figura(t, e, cera, 0.4) { Oscuro = !Aspecto.Claro, Tiempo = Textos.Duracion(TimeSpan.FromHours(4)) };
                anchoLlama = (int)(f.AnchoFuego * e); altoLlama = (int)(f.AltoLlama * e); yLlama = (int)(cima + f.Pie * e) - altoLlama;
                llama = new int[anchoLlama * altoLlama];

                var px = new int[f.W * f.H];
                apagada = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                prendida = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(prendida))
                {
                    if (t.Resplandor > 0)
                    {
                        var luz = new int[w * w];
                        Pincel.Luz(luz, w, w);
                        using (Bitmap b = Aspecto.Imagen(luz, w, w)) g.DrawImageUnscaled(b, 0, (int)(cima - (t.Mecha ? 2 : 34) * e) - w / 2);
                    }
                    f.Pintar(px, cera, 1);
                    using (Bitmap b = Aspecto.Imagen(px, f.W, f.H)) g.DrawImageUnscaled(b, (w - f.W) / 2, suelo - f.H);
                }
                using (Graphics g = Graphics.FromImage(apagada))
                {
                    f.Pintar(px, cera, 0);
                    using (Bitmap b = Aspecto.Imagen(px, f.W, f.H)) g.DrawImageUnscaled(b, (w - f.W) / 2, suelo - f.H);
                }
                nace.Tick += delegate { viva += (1 - viva) * 0.22; if (viva > 0.99) { viva = 1; nace.Stop(); } Invalidate(); };
                encendida = si;
                viva = si ? 1 : 0;
            }

            public bool Encendida
            {
                get { return encendida; }
                set
                {
                    if (value == encendida) return;
                    encendida = value;
                    viva = value && !Sistema.Animaciones ? 1 : 0;
                    if (value && viva < 1) nace.Start(); else nace.Stop();
                    Invalidate();
                }
            }

            protected override Forms.AccessibleObject CreateAccessibilityInstance() { return new Accesible(this); }
            sealed class Accesible : ControlAccessibleObject
            {
                readonly Muestra m;
                public Accesible(Muestra c) : base(c) { m = c; }
                public override Forms.AccessibleStates State { get { return base.State | (m.encendida ? Forms.AccessibleStates.Checked : 0); } }
                public override string DefaultAction { get { return Textos.T("Elegir", "Choose"); } }
                public override void DoDefaultAction() { m.OnClick(EventArgs.Empty); }
            }

            protected override void OnPaint(Forms.PaintEventArgs p)
            {
                p.Graphics.Clear(BackColor);
                p.Graphics.DrawImageUnscaled(encendida ? prendida : apagada, 0, 0);
                f.Fuego(llama, anchoLlama, altoLlama, cera, 3.35, viva, -1);
                using (Bitmap b = Aspecto.Imagen(llama, anchoLlama, altoLlama)) p.Graphics.DrawImageUnscaled(b, (Width - anchoLlama) / 2, yLlama);
                p.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Foco(p.Graphics);
            }

            protected override void Dispose(bool todo) { if (todo) { nace.Dispose(); apagada.Dispose(); prendida.Dispose(); } base.Dispose(todo); }
        }

        sealed class Interruptor : Pieza
        {
            public bool Puesto { get; private set; }
            public event Action Cambio;

            public Interruptor(string texto, float escala, bool puesto) : base(escala)
            {
                Text = AccessibleName = texto;
                AccessibleRole = Forms.AccessibleRole.CheckButton;
                Font = Aspecto.Letra(13.5 * s);
                Puesto = puesto;
            }

            protected override void OnClick(EventArgs e)
            {
                Puesto = !Puesto;
                Invalidate();
                if (Cambio != null) Cambio();
                base.OnClick(e);
            }

            protected override Forms.AccessibleObject CreateAccessibilityInstance() { return new Accesible(this); }
            sealed class Accesible : ControlAccessibleObject
            {
                readonly Interruptor i;
                public Accesible(Interruptor c) : base(c) { i = c; }
                public override Forms.AccessibleStates State { get { return base.State | (i.Puesto ? Forms.AccessibleStates.Checked : 0); } }
                public override string DefaultAction { get { return Textos.T("Cambiar", "Toggle"); } }
                public override void DoDefaultAction() { i.OnClick(EventArgs.Empty); }
            }

            protected override void OnPaint(Forms.PaintEventArgs p)
            {
                Graphics g = p.Graphics;
                g.Clear(BackColor);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Forms.TextRenderer.DrawText(g, Text, Font, new Rectangle((int)(8 * s), 0, Width, Height), Aspecto.Tinta,
                    Forms.TextFormatFlags.VerticalCenter | Forms.TextFormatFlags.Left | Forms.TextFormatFlags.NoPadding);
                float w = 38 * s, h = 22 * s, x = Width - w - 8 * s, y = (Height - h) / 2, d = h - 4 * s;
                using (var b = new SolidBrush(Puesto ? Color.FromArgb(0xF2, 0x8C, 0x1B) : Aspecto.Claro ? Color.FromArgb(0xD9, 0xD9, 0xDE) : Color.FromArgb(0x55, 0x55, 0x5A)))
                using (GraphicsPath c = Aspecto.Redondeado(x, y, w, h, h)) g.FillPath(b, c);
                g.FillEllipse(Brushes.White, Puesto ? x + w - d - 2 * s : x + 2 * s, y + 2 * s, d, d);
                Foco(g);
            }
        }
    }
}
