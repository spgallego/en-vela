using System;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace EnVela
{
    /// <summary>
    /// Una superficie transparente sobre el escritorio, sin marco ni fondo, que se pinta con una matriz de
    /// píxeles (BGRA premultiplicado). A Windows se le manda solo el trozo que ha cambiado, y la memoria
    /// solo se ocupa mientras está a la vista.
    /// </summary>
    class Lienzo : Forms.Form
    {
        public int[] Px;
        public readonly int Pw, Ph;
        IntPtr dc, mapa, bits, datos;

        public Lienzo(int ancho, int alto)
        {
            Pw = ancho; Ph = alto;
            Text = "En vela";
            FormBorderStyle = Forms.FormBorderStyle.None;
            AutoScaleMode = Forms.AutoScaleMode.None;
            StartPosition = Forms.FormStartPosition.Manual;
            ShowInTaskbar = false;
            KeyPreview = true;
        }

        public virtual void Reservar()
        {
            if (Px != null) return;
            Px = new int[Pw * Ph];
            var c = new Cabecera { Tam = 40, Ancho = Pw, Alto = -Ph, Planos = 1, Bits = 32 };
            dc = CreateCompatibleDC(IntPtr.Zero);
            mapa = CreateDIBSection(dc, ref c, 0, out bits, IntPtr.Zero, 0);
            SelectObject(dc, mapa);
            datos = Marshal.AllocHGlobal(64);
        }

        public virtual void Soltar()
        {
            if (Px == null) return;
            Px = null;
            DeleteDC(dc);
            DeleteObject(mapa);
            Marshal.FreeHGlobal(datos);
        }

        protected override void Dispose(bool todo) { Soltar(); base.Dispose(todo); }

        protected override Forms.CreateParams CreateParams
        {
            get
            {
                Forms.CreateParams p = base.CreateParams;
                p.Style = unchecked((int)0x80000000);        // WS_POPUP
                p.ExStyle |= 0x80000 | 0x80 | 0x8;           // por capas, fuera de Alt+Tab y siempre encima
                return p;
            }
        }

        // Lo único que se ve es lo que se manda con Volcar
        protected override void OnPaintBackground(Forms.PaintEventArgs e) { }
        protected override void OnPaint(Forms.PaintEventArgs e) { }

        /// <summary>Manda a la pantalla el rectángulo indicado de Px.</summary>
        public void Volcar(int x, int y, int ancho, int alto)
        {
            int x2 = Math.Min(Pw, x + ancho), y2 = Math.Min(Ph, y + alto);
            x = Math.Max(0, x); y = Math.Max(0, y);
            if (x2 <= x || y2 <= y) return;
            for (int f = y; f < y2; f++) Marshal.Copy(Px, f * Pw + x, bits + (f * Pw + x) * 4, x2 - x);

            // POINT destino, SIZE, POINT origen, RECT cambiado y BLENDFUNCTION, seguidos en memoria
            int[] d = { Left, Top, Pw, Ph, 0, 0, x, y, x2, y2, 0x01FF0000 };
            Marshal.Copy(d, 0, datos, d.Length);
            var i = new Info { Tam = Marshal.SizeOf(typeof(Info)), Dc = dc, Origen = datos + 16, Mezcla = datos + 40, Modo = 2, Cambiado = datos + 24 };
            if (y2 - y == Ph) { i.Destino = datos; i.Medida = datos + 8; }   // entera: fija también dónde está y cuánto mide
            UpdateLayeredWindowIndirect(Handle, ref i);
        }

        // ---- Mezclas -----------------------------------------------------------------

        /// <summary>Pone un dibujo encima, con opacidad de 0 a 256, recortado a la superficie.</summary>
        public void Encima(int[] src, int sw, int sh, int x, int y, int opacidad, int desde = 0)
        {
            if (opacidad <= 0) return;
            int x0 = Math.Max(0, -x), x1 = Math.Min(sw, Pw - x), y0 = Math.Max(desde, -y), y1 = Math.Min(sh, Ph - y);
            for (int f = y0; f < y1; f++)
            {
                int a = f * sw + x0, b = (y + f) * Pw + x + x0;
                for (int c = x0; c < x1; c++, a++, b++)
                {
                    uint s = (uint)src[a];
                    if (s == 0) continue;
                    if (opacidad < 256)
                        s = ((((s >> 8) & 0xFF00FF) * (uint)opacidad) & 0xFF00FF00) | ((((s & 0xFF00FF) * (uint)opacidad) >> 8) & 0xFF00FF);
                    uint i = 255 - (s >> 24);
                    if (i == 0) { Px[b] = (int)s; continue; }
                    uint d = (uint)Px[b];
                    uint rb = (d & 0xFF00FF) * i + 0x800080, ag = ((d >> 8) & 0xFF00FF) * i + 0x800080;
                    rb = ((rb + ((rb >> 8) & 0xFF00FF)) >> 8) & 0xFF00FF;
                    ag = (ag + ((ag >> 8) & 0xFF00FF)) & 0xFF00FF00;
                    Px[b] = (int)(s + (rb | ag));
                }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Cabecera { public int Tam, Ancho, Alto; public short Planos, Bits; public int C, I, X, Y, U, V, Hueco; }
        [StructLayout(LayoutKind.Sequential)]
        struct Info
        {
            public int Tam; public IntPtr DcPantalla, Destino, Medida, Dc, Origen; public int Clave;
            public IntPtr Mezcla; public int Modo; public IntPtr Cambiado;
        }
        [DllImport("gdi32.dll")]
        static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")]
        static extern IntPtr CreateDIBSection(IntPtr dc, ref Cabecera c, uint uso, out IntPtr bits, IntPtr seccion, uint desde);
        [DllImport("gdi32.dll")]
        static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll")]
        static extern bool UpdateLayeredWindowIndirect(IntPtr h, ref Info i);
    }
}
