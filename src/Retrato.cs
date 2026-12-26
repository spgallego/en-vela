using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace EnVela
{
    /// <summary>La foto de una vela a varias alturas, para verla sin abrir la app. Solo la usa Retrato.ps1.</summary>
    public static class Retrato
    {
        public static void Hacer(string nombre, string salida, double s)
        {
            Tipo t = Array.Find(Tipo.Todos, x => string.Equals(x.Es, nombre, StringComparison.OrdinalIgnoreCase) || string.Equals(x.En, nombre, StringComparison.OrdinalIgnoreCase)
                || (x.Estilo != null && string.Equals(x.Estilo.GetType().Name, nombre, StringComparison.OrdinalIgnoreCase)));
            if (t == null && !string.IsNullOrEmpty(nombre)) throw new ArgumentException("No hay ninguna vela que se llame " + nombre);
            double[] altos = t == null ? new double[] { 96 } : new double[] { 18, 48, 120, 224 };
            Tipo[] cuales = t == null ? Tipo.Todos : new[] { t };
            int hueco = (int)(132 * s), alto = (int)((altos[altos.Length - 1] + (t == null ? 160 : t.Alza + 100)) * s), porFila = t == null ? 12 : altos.Length * 2;
            int n = t == null ? cuales.Length : porFila, filas = (n + porFila - 1) / porFila;
            using (var b = new Bitmap(hueco * porFila, alto * filas * 2, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                    for (int fondo = 0; fondo < 2; fondo++)
                    {
                        using (var f = new SolidBrush(fondo == 0 ? Color.FromArgb(0xDF, 0xE5, 0xEC) : Color.FromArgb(0x1E, 0x26, 0x38))) g.FillRectangle(f, 0, alto * filas * fondo, b.Width, alto * filas);
                        for (int i = 0; i < n; i++)
                        {
                            Tipo q = t ?? cuales[i];
                            double h = t == null ? altos[0] : altos[i % altos.Length], luz = t == null || i < altos.Length ? 1 : 0;
                            Una(g, q, s, h, luz, fondo == 1, hueco * (i % porFila) + hueco / 2, alto * filas * fondo + alto * (i / porFila + 1) - (int)(8 * s), 1.3 + i * .37);
                        }
                    }
                b.Save(salida, ImageFormat.Png);
            }
        }

        /// <summary>Una vela de pie en ese punto.</summary>
        public static void Una(Graphics g, Tipo t, double s, double alto, double luz, bool oscuro, int x, int suelo, double segundos)
        {
            if (t.Hechura == Hechura.Pixel) alto = Math.Round(alto * s / Pincel.Gordo(s)) * Pincel.Gordo(s) / s;
            if (t.Estilo != null && t.Estilo.Escalon > 0) alto = Math.Max(2, Math.Round(alto / t.Estilo.Escalon)) * t.Estilo.Escalon;
            var f = new Figura(t, s, alto + 4) { Oscuro = oscuro, Tiempo = Textos.Duracion(TimeSpan.FromMinutes(alto)) };
            double cima = suelo - (t.Alza + alto) * s;
            if (luz * t.Resplandor > 0)
            {
                int l = (int)(Pincel.LadoLuz * s); var r = new int[l * l]; Pincel.Luz(r, l, l);
                using (Bitmap b = Aspecto.Imagen(r, l, l))
                using (var a = new ImageAttributes())
                {
                    a.SetColorMatrix(new ColorMatrix { Matrix33 = (float)(luz * t.Resplandor) });
                    g.DrawImage(b, new Rectangle(x - l / 2, (int)(cima - (t.Mecha ? 2 : 34) * s) - l / 2, l, l), 0, 0, l, l, GraphicsUnit.Pixel, a);
                }
            }
            var px = new int[f.W * f.H]; f.Pintar(px, alto, luz);
            using (Bitmap b = Aspecto.Imagen(px, f.W, f.H)) g.DrawImageUnscaled(b, x - f.W / 2, suelo - f.H);
            int w = (int)(f.AnchoFuego * s), h = (int)(f.AltoFuego * s);
            px = new int[w * h]; f.Fuego(px, w, h, alto, segundos, luz, -1);
            using (Bitmap b = Aspecto.Imagen(px, w, h)) g.DrawImageUnscaled(b, x - w / 2, (int)(cima + f.Pie * s) - h);
        }
    }
}
