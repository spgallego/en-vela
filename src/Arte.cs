using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace EnVela
{
    /// <summary>
    /// Un dibujo de la carpeta arte (hechos con los modelos de taller), ya al tamaño de la pantalla y en
    /// píxeles premultiplicados. Los archivos llevan 2 píxeles por unidad.
    /// </summary>
    public sealed class Lamina
    {
        public static string Carpeta;
        public readonly int W, H;
        public readonly int[] Px;

        public Lamina(string nombre, double s)
        {
            using (var f = new MemoryStream(File.ReadAllBytes(Path.Combine(Carpeta, nombre + ".png"))))
            using (var b = new Bitmap(f))
            {
                W = Math.Max(1, (int)Math.Round(b.Width / 2.0 * s)); H = Math.Max(1, (int)Math.Round(b.Height / 2.0 * s));
                using (var c = new Bitmap(W, H, PixelFormat.Format32bppPArgb))
                {
                    using (Graphics g = Graphics.FromImage(c))
                    using (var borde = new ImageAttributes())
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.CompositingMode = CompositingMode.SourceCopy;
                        borde.SetWrapMode(WrapMode.TileFlipXY);
                        g.DrawImage(b, new Rectangle(0, 0, W, H), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, borde);
                    }
                    Px = Aspecto.Pixeles(c);
                }
            }
        }
    }

    /// <summary>
    /// Una vela de una hechura y a un tamaño: sabe pintarse entera, a cualquier altura y con más o menos luz.
    /// Las modeladas son una foto de la cera, de la que se enseña desde la mecha hasta donde entra en su base.
    /// </summary>
    public sealed class Figura
    {
        const double Arriba = 12;               // unidades de foto por encima de la cara de arriba
        public readonly Tipo Tipo;
        public readonly int W, H;
        readonly double s, sombra;
        readonly Lamina cera0, cera1, base0, base1;

        /// <param name="altoMax">La vela más alta que va a hacer falta, en unidades.</param>
        public Figura(Tipo t, double escala, double altoMax, double alcanceSombra = 1)
        {
            Tipo = t; s = escala; sombra = alcanceSombra;
            W = (int)Math.Round(2 * (Math.Max(t.Radio, t.Base) + Pincel.Margen) * s);
            H = (int)Math.Round((altoMax + t.Alza + 14) * s);
            if (t.Hechura != Hechura.Pieza) return;
            cera0 = new Lamina(t.Arte + "_c0", s); cera1 = new Lamina(t.Arte + "_c1", s);
            if (t.Base > 0) { base0 = new Lamina(t.Arte + "_b0", s); base1 = new Lamina(t.Arte + "_b1", s); }
        }

        /// <summary>Pinta la vela de pie en el borde de abajo de px, que mide W x H.</summary>
        public void Pintar(int[] px, double alto, double luz)
        {
            if (Tipo.Hechura == Hechura.Cera) { Pincel.Cera(px, W, H, s, alto, luz, Tipo, sombra); return; }
            Array.Clear(px, 0, px.Length);
            if (Tipo.Hechura == Hechura.Neon) { Pincel.Neon(px, W, H, s, alto, luz, Tipo.Radio); return; }
            if (Tipo.Hechura == Hechura.Pixel) { Pincel.Gordos(px, W, H, s, alto, luz); Pincel.Sombra(px, W, H, s, Tipo.Radio, sombra); return; }

            double entra = H - Tipo.Alza * s, cima = entra - alto * s;
            Cuerpo(px, cima, entra, alto, (int)(luz * 256));
            if (base0 != null)
            {
                // La llama alumbra la base cuando ya está cerca
                int cerca = (int)(256 * luz * Math.Min(1, Math.Exp(-(alto - 40) / 90)));
                int x0 = (W - base0.W) / 2, y0 = H - base0.H;
                for (int y = 0; y < base0.H; y++)
                    for (int x = 0; x < base0.W; x++)
                    {
                        int c = Mezcla(base0.Px[y * base0.W + x], base1.Px[y * base0.W + x], cerca), i = (y0 + y) * W + x0 + x;
                        if (c != 0 && y0 + y >= 0) px[i] = Sobre(c, px[i]);
                    }
            }
            Pincel.Sombra(px, W, H, s, Tipo.Pisa, sombra);
        }

        void Cuerpo(int[] px, double cima, double entra, double alto, int luz)
        {
            double y0 = cima - Arriba * s, pie = 2.4 * s;
            int x0 = (W - cera0.W) / 2, hasta = Math.Min(H, base0 != null ? (int)(entra + 5 * s) : H), w = cera0.W;
            for (int y = Math.Max(0, (int)Math.Ceiling(y0)); y < hasta; y++)
            {
                double f = y - y0; int fila = (int)f, k = (int)((f - fila) * 256);
                if (fila + 1 >= cera0.H) break;
                double lado = 0;
                if (Tipo.Mecha)             // la mecha hace una ese, menos en los extremos
                {
                    double d = (y - cima) / s, b = alto - d;
                    lado = 2.4 * s * Math.Sin(d * 0.10) * Math.Max(0, Math.Min(1, d / 26)) * Math.Max(0, Math.Min(1, b / 26));
                }
                int corre = (int)Math.Floor(lado), kx = (int)((lado - corre) * 256);
                for (int x = 0; x < w + (kx > 0 ? 1 : 0); x++)
                {
                    int c = Mezcla(En(x, fila, luz), En(x, fila + 1, luz), k);
                    if (kx > 0) c = Mezcla(c, Mezcla(En(x - 1, fila, luz), En(x - 1, fila + 1, luz), k), kx);
                    if (c == 0) continue;
                    if (base0 == null)      // de pie: se corta con la curva del suelo
                    {
                        double u = (x0 + x + 0.5 - W / 2.0) / (Tipo.Pisa * s), q = entra + 0.8 * s - pie + pie * Math.Sqrt(Math.Max(0, 1 - u * u)) - y;
                        if (q < 1) c = Mezcla(0, c, (int)(256 * Math.Max(0, q)));
                    }
                    int i = y * W + x0 + corre + x;
                    px[i] = c;
                }
            }
        }

        int En(int x, int y, int luz)
        {
            if (x < 0 || x >= cera0.W) return 0;
            int i = y * cera0.W + x;
            return luz <= 0 ? cera0.Px[i] : Mezcla(cera0.Px[i], cera1.Px[i], luz);
        }

        static int Mezcla(int a, int b, int k)
        {
            if (k <= 0 || a == b) return a;
            if (k >= 256) return b;
            uint A = (uint)a, B = (uint)b, u = (uint)k, v = 256 - u;
            return (int)((((A & 0xFF00FF) * v + (B & 0xFF00FF) * u) >> 8 & 0xFF00FF) | (((A >> 8) & 0xFF00FF) * v + ((B >> 8) & 0xFF00FF) * u & 0xFF00FF00));
        }

        /// <summary>Un píxel encima de otro, los dos premultiplicados.</summary>
        public static int Sobre(int c, int d)
        {
            uint s = (uint)c, i = 255 - (s >> 24), D = (uint)d;
            if (i == 0) return c;
            uint rb = (D & 0xFF00FF) * i + 0x800080, ag = ((D >> 8) & 0xFF00FF) * i + 0x800080;
            rb = ((rb + ((rb >> 8) & 0xFF00FF)) >> 8) & 0xFF00FF;
            ag = (ag + ((ag >> 8) & 0xFF00FF)) & 0xFF00FF00;
            return (int)(s + (rb | ag));
        }
    }
}
