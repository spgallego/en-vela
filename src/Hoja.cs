using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace EnVela
{
    /// <summary>
    /// Donde dibujan las velas de la carpeta velas (y los punteros). Se parece al canvas de una web: se empieza
    /// una forma (Caja, Poli, Elipse, Gota o Mueve), y se rellena (Pinta) o se repasa (Traza).
    ///
    /// Todo va en unidades: 1 es un píxel al 100 %. El origen es el centro de la cara de arriba de la vela, y la y crece
    /// hacia abajo: la cera va de 0 a h y el fuego, de 0 a -84. Los colores, "#rrggbb", con su opacidad aparte.
    /// </summary>
    public sealed class Hoja : IDisposable
    {
        public readonly Graphics G;
        /// <summary>Píxeles por unidad.</summary>
        public readonly double S;
        /// <summary>Si lo que hay detrás de la vela es oscuro.</summary>
        public bool Oscuro;
        /// <summary>El tiempo que queda, ya escrito: "3 h 42 min".</summary>
        public string Tiempo = "";
        /// <summary>Lo que contrasta con el fondo.</summary>
        public string Tinta { get { return Oscuro ? "#ffffff" : "#1a1a1f"; } }

        readonly int[] px;
        readonly int w, h;
        readonly GCHandle fijo;
        readonly Bitmap mapa;
        GraphicsPath p = new GraphicsPath(FillMode.Winding);
        float x0, y0, ex, ey;

        /// <param name="px">Píxeles BGRA premultiplicados, de ancho x alto.</param>
        /// <param name="ox">Dónde cae el origen, en píxeles.</param>
        public Hoja(int[] px, int ancho, int alto, double s, double ox, double oy)
        {
            this.px = px; w = ancho; h = alto; S = s;
            fijo = GCHandle.Alloc(px, GCHandleType.Pinned);
            mapa = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, fijo.AddrOfPinnedObject());
            G = Graphics.FromImage(mapa);
            G.SmoothingMode = SmoothingMode.AntiAlias;
            G.PixelOffsetMode = PixelOffsetMode.Half;
            G.TextRenderingHint = TextRenderingHint.AntiAlias;
            G.TranslateTransform((float)ox, (float)oy);
            G.ScaleTransform((float)s, (float)s);
        }

        public void Dispose() { p.Dispose(); G.Dispose(); mapa.Dispose(); fijo.Free(); }

        // ---- Formas ------------------------------------------------------------------

        Hoja Nueva() { p.Reset(); p.FillMode = FillMode.Winding; return this; }

        /// <summary>Empieza una forma nueva en ese punto.</summary>
        public Hoja Mueve(double x, double y) { Nueva(); return Salta(x, y); }
        /// <summary>Sigue la misma forma en otro sitio, sin unirlo.</summary>
        public Hoja Salta(double x, double y) { p.StartFigure(); x0 = ex = (float)x; y0 = ey = (float)y; return this; }
        public Hoja Linea(double x, double y) { p.AddLine(ex, ey, (float)x, (float)y); ex = (float)x; ey = (float)y; return this; }
        public Hoja Curva(double ax, double ay, double bx, double by, double x, double y)
        {
            p.AddBezier(ex, ey, (float)ax, (float)ay, (float)bx, (float)by, (float)x, (float)y); ex = (float)x; ey = (float)y; return this;
        }
        /// <summary>Curva con un solo tirador.</summary>
        public Hoja Comba(double cx, double cy, double x, double y)
        {
            return Curva(ex + (cx - ex) * 2 / 3, ey + (cy - ey) * 2 / 3, x + (cx - x) * 2 / 3, y + (cy - y) * 2 / 3, x, y);
        }
        /// <summary>Arco de círculo entre dos ángulos, en radianes; 0 es a la derecha y crece hacia abajo.</summary>
        public Hoja Arco(double x, double y, double r, double de, double a, bool alReves = false)
        {
            double giro = a - de;
            if (!alReves && giro < 0) giro += 2 * Math.PI; if (alReves && giro > 0) giro -= 2 * Math.PI;
            p.AddArc((float)(x - r), (float)(y - r), (float)(2 * r), (float)(2 * r), (float)(de * 180 / Math.PI), (float)(giro * 180 / Math.PI));
            ex = (float)(x + r * Math.Cos(a)); ey = (float)(y + r * Math.Sin(a)); return this;
        }
        public Hoja Cierra() { p.CloseFigure(); ex = x0; ey = y0; return this; }

        /// <summary>Rectángulo; r redondea las esquinas de arriba, y abajo las de abajo (si no se dice, igual).</summary>
        public Hoja Caja(double x, double y, double ancho, double alto, double r = 0, double abajo = -1)
        {
            Nueva();
            double m = Math.Max(0, Math.Min(ancho, alto) / 2), a = Math.Min(r, m), b = Math.Min(abajo < 0 ? r : abajo, m), d = x + ancho, f = y + alto;
            Salta(x, y + a);
            if (a > 0) Arco(x + a, y + a, a, Math.PI, 1.5 * Math.PI).Arco(d - a, y + a, a, 1.5 * Math.PI, 2 * Math.PI); else Linea(d, y);
            if (b > 0) Arco(d - b, f - b, b, 0, 0.5 * Math.PI).Arco(x + b, f - b, b, 0.5 * Math.PI, Math.PI); else Linea(d, f).Linea(x, f);
            return Cierra();
        }
        /// <summary>Polígono: x, y, x, y...</summary>
        public Hoja Poli(params double[] q)
        {
            Mueve(q[0], q[1]);
            for (int i = 2; i < q.Length; i += 2) Linea(q[i], q[i + 1]);
            return Cierra();
        }
        public Hoja Elipse(double x, double y, double rx, double ry) { Nueva(); return Otra(x, y, rx, ry); }
        public Hoja Circulo(double x, double y, double r) { return Elipse(x, y, r, r); }
        /// <summary>Otra elipse en la misma forma: para muchos puntos de una vez.</summary>
        public Hoja Otra(double x, double y, double rx, double ry) { p.StartFigure(); p.AddEllipse((float)(x - rx), (float)(y - ry), (float)(2 * rx), (float)(2 * ry)); return this; }
        /// <summary>Una llama apoyada en (x, y): media anchura, altura y hacia dónde se vence la punta.</summary>
        public Hoja Gota(double x, double y, double ancho, double alto, double vence = 0)
        {
            double W = ancho, H = alto, s = vence;
            return Mueve(x, y).Curva(x - W * 1.3, y - H * .02, x - W * 1.15, y - H * .46, x - W * .38 + s * .45, y - H * .70)
                .Comba(x - W * .08 + s * .8, y - H * .85, x + s, y - H).Comba(x + W * .14 + s * .75, y - H * .83, x + W * .42 + s * .4, y - H * .67)
                .Curva(x + W * 1.18, y - H * .44, x + W * 1.3, y - H * .02, x, y).Cierra();
        }

        // ---- Pintar ------------------------------------------------------------------

        public static Color Color(string hex, double alfa = 1)
        {
            int c = Convert.ToInt32(hex.Substring(1), 16);
            return System.Drawing.Color.FromArgb((int)(255 * Math.Max(0, Math.Min(1, alfa)) + 0.5), c >> 16 & 255, c >> 8 & 255, c & 255);
        }
        /// <summary>El color a medio camino entre dos.</summary>
        public static string Entre(string a, string b, double k)
        {
            k = Math.Max(0, Math.Min(1, k)); Color x = Color(a), y = Color(b);
            return "#" + ((int)(x.R + (y.R - x.R) * k)).ToString("x2") + ((int)(x.G + (y.G - x.G) * k)).ToString("x2") + ((int)(x.B + (y.B - x.B) * k)).ToString("x2");
        }

        public Hoja Pinta(string color, double alfa = 1) { return Pinta(new SolidBrush(Color(color, alfa))); }
        public Hoja Pinta(Brush b) { using (b) G.FillPath(b, p); return this; }
        public Hoja Traza(string color, double ancho = 1, double alfa = 1) { return Traza(new SolidBrush(Color(color, alfa)), ancho); }
        public Hoja Traza(Brush b, double ancho, params float[] guiones)
        {
            using (b)
            using (var t = new Pen(b, (float)ancho) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (guiones.Length > 0) { for (int i = 0; i < guiones.Length; i++) guiones[i] /= (float)ancho; t.DashPattern = guiones; }
                G.DrawPath(t, p);
            }
            return this;
        }

        /// <summary>Degradado de un punto a otro. Los colores, con su sitio (0 a 1) y su opacidad: 0, "#fff000", 1...</summary>
        public static Brush Lineal(double x, double y, double x2, double y2, params object[] paradas)
        {
            // Fuera de los extremos sigue el último color: se alarga la línea 4 veces por cada lado
            double dx = x2 - x, dy = y2 - y; int n = paradas.Length / 3;
            var b = new LinearGradientBrush(new PointF((float)(x - 4 * dx), (float)(y - 4 * dy)), new PointF((float)(x2 + 4 * dx), (float)(y2 + 4 * dy)), System.Drawing.Color.Black, System.Drawing.Color.White);
            var m = new ColorBlend(n + 2);
            for (int i = 0; i < n; i++) { m.Positions[i + 1] = (float)((4 + Convert.ToDouble(paradas[3 * i])) / 9); m.Colors[i + 1] = Color((string)paradas[3 * i + 1], Convert.ToDouble(paradas[3 * i + 2])); }
            m.Positions[0] = 0; m.Colors[0] = m.Colors[1]; m.Positions[n + 1] = 1; m.Colors[n + 1] = m.Colors[n];
            b.InterpolationColors = m;
            return b;
        }
        /// <summary>Un círculo de luz que se desvanece.</summary>
        public Hoja Luz(double x, double y, double r, string color, double alfa)
        {
            if (alfa <= 0 || r <= 0) return this;
            Circulo(x, y, r);
            var b = new PathGradientBrush(p) { CenterPoint = new PointF((float)x, (float)y) };
            b.InterpolationColors = new ColorBlend { Positions = new[] { 0f, .3f, .65f, 1f }, Colors = new[] { Color(color, 0), Color(color, alfa * .12), Color(color, alfa * .38), Color(color, alfa) } };
            return Pinta(b);
        }

        /// <summary>Lo que se dibuje dentro no se sale de la forma actual.</summary>
        public Hoja Dentro(Action que)
        {
            GraphicsState e = G.Save();
            G.SetClip(p, CombineMode.Intersect);
            que();
            G.Restore(e);
            return this;
        }
        /// <summary>Mueve, gira (en radianes) y escala lo que se dibuje dentro.</summary>
        public Hoja Con(double x, double y, double giro, double escala, Action que)
        {
            GraphicsState e = G.Save();
            G.TranslateTransform((float)x, (float)y); G.RotateTransform((float)(giro * 180 / Math.PI)); G.ScaleTransform((float)escala, (float)escala);
            que();
            G.Restore(e);
            return this;
        }
        /// <summary>Sombra blanda de la forma actual, un poco caída. Va antes de Pinta.</summary>
        public Hoja Sombra(double alfa, double blanda)
        {
            GraphicsState e = G.Save();
            G.TranslateTransform((float)(blanda * .35), (float)(blanda * .5));
            for (int i = 1; i <= 4; i++) Traza("#28101a", blanda * i * .5, alfa * .22);
            Pinta("#28101a", alfa * .5);
            G.Restore(e);
            return this;
        }
        /// <summary>Una letra o una palabra, centrada en ese punto.</summary>
        public Hoja Letra(string t, double x, double y, double alto, string color, string fuente = "Segoe UI", bool gruesa = true, double alfa = 1)
        {
            using (var f = new Font(fuente, (float)alto, gruesa ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Color(color, alfa)))
            using (var c = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                G.DrawString(t, f, b, (float)x, (float)y, c);
            return this;
        }
        /// <summary>Cuadraditos de un dibujo hecho con letras: cada letra es un color y el punto, un hueco.</summary>
        public Hoja Mosaico(string[] filas, double lado, double x, double y, Func<char, string> color)
        {
            G.SmoothingMode = SmoothingMode.None;
            for (int j = 0; j < filas.Length; j++)
                for (int i = 0; i < filas[j].Length; i++)
                {
                    string k = color(filas[j][i]);
                    if (k != null) using (var b = new SolidBrush(Color(k))) G.FillRectangle(b, (float)(x + i * lado), (float)(y + j * lado), (float)lado, (float)lado);
                }
            G.SmoothingMode = SmoothingMode.AntiAlias;
            return this;
        }
        /// <summary>Come motas a todo lo ya pintado, como una tinta mal cogida. Va al final.</summary>
        public Hoja Motea(double cuanto, int semilla)
        {
            G.Flush(FlushIntention.Sync);
            int lado = Math.Max(1, (int)Math.Round(S * .8));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (px[y * w + x] == 0) continue;
                    uint q = (uint)((x / lado) * 374761393 + ((h - y) / lado) * 668265263 + semilla * 1274126177);
                    q = (q ^ (q >> 13)) * 1274126177; q ^= q >> 16;
                    if ((q & 0xFFFF) < cuanto * 65536) px[y * w + x] = 0;
                }
            return this;
        }
    }
}
