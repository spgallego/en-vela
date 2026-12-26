using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace EnVela
{
    /// <summary>Colores, letra y formas comunes, según el tema de Windows.</summary>
    static class Aspecto
    {
        public static bool Claro { get { return Sistema.TemaClaro("SystemUsesLightTheme"); } }

        static Color C(int claro, int oscuro) { return Color.FromArgb(unchecked((int)0xFF000000) | (Claro ? claro : oscuro)); }
        public static Color Fondo { get { return C(0xFBFBFC, 0x2A2A2D); } }
        public static Color Tinta { get { return C(0x1D1D1F, 0xF5F5F7); } }
        public static Color Suave { get { return C(0x6E6E73, 0xA1A1A6); } }
        public static Color Encima { get { return C(0xEEEEF0, 0x3A3A3E); } }
        public static Color Raya { get { return C(0xE6E6E9, 0x424246); } }
        public static Color Acento { get { return C(0xC26A00, 0xFFB347); } }

        public static Font Letra(double px, bool fuerte = false)
        {
            string n = fuerte ? "Segoe UI Variable Display Semib" : "Segoe UI Variable Text";
            var f = new Font(n, (float)px, GraphicsUnit.Pixel);
            if (f.Name == n) return f;
            f.Dispose();
            return new Font(fuerte ? "Segoe UI Semibold" : "Segoe UI", (float)px, GraphicsUnit.Pixel);
        }

        public static GraphicsPath Redondeado(float x, float y, float w, float h, float r)
        {
            float d = Math.Min(2 * r, Math.Min(w, h));
            var p = new GraphicsPath();
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Esquinas y sombra de Windows 11; en Windows 10 se queda recto.</summary>
        public static void Esquinas(IntPtr ventana)
        {
            int redondo = 2;
            DwmSetWindowAttribute(ventana, 33, ref redondo, 4);
        }

        /// <summary>Cápsula con sombra: un texto fuerte y otro suave al lado. Devuelve sus píxeles.</summary>
        public static int[] Capsula(string fuerte, string suave, double s, out int ancho, out int alto)
        {
            float u = (float)s, aire = 14 * u, h = 38 * u;
            using (Font fa = Letra(17 * s, true))
            using (Font fb = Letra(14 * s))
            using (var formato = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces })
            using (var prueba = new Bitmap(1, 1))
            using (Graphics m = Graphics.FromImage(prueba))
            {
                m.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                float wa = m.MeasureString(fuerte, fa, 9999, formato).Width, wb = suave == "" ? 0 : m.MeasureString(suave, fb, 9999, formato).Width + 8 * u;
                float w = wa + wb + 34 * u;
                ancho = (int)Math.Ceiling(w + 2 * aire); alto = (int)Math.Ceiling(h + 2 * aire);
                using (var bmp = new Bitmap(ancho, alto, PixelFormat.Format32bppPArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = m.TextRenderingHint;
                        for (int i = 9; i > 0; i--)
                            using (GraphicsPath p = Redondeado(aire - i * u, aire + 2.5f * u - i * u, w + 2 * i * u, h + 2 * i * u, 99 * u))
                            using (var b = new SolidBrush(Color.FromArgb(5, 0, 0, 0))) g.FillPath(b, p);
                        using (GraphicsPath p = Redondeado(aire, aire, w, h, 99 * u))
                        using (var b = new SolidBrush(Color.FromArgb(246, Fondo)))
                        using (var t = new Pen(Claro ? Color.FromArgb(22, 0, 0, 0) : Color.FromArgb(36, 255, 255, 255), u)) { g.FillPath(b, p); g.DrawPath(t, p); }
                        // Los dos textos, apoyados en la misma línea
                        float linea = aire + h / 2 + 6 * u;
                        using (var b = new SolidBrush(Tinta)) g.DrawString(fuerte, fa, b, aire + 17 * u, linea - Subida(fa), formato);
                        using (var b = new SolidBrush(Suave)) if (suave != "") g.DrawString(suave, fb, b, aire + 17 * u + wa + 8 * u, linea - Subida(fb), formato);
                    }
                    return Pixeles(bmp);
                }
            }
        }

        static float Subida(Font f) { return f.Size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style); }

        public static int[] Pixeles(Bitmap b)
        {
            var px = new int[b.Width * b.Height];
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(d.Scan0, px, 0, px.Length);
            b.UnlockBits(d);
            return px;
        }

        public static Bitmap Imagen(int[] px, int w, int h)
        {
            var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(px, 0, d.Scan0, px.Length);
            b.UnlockBits(d);
            return b;
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr h, int cual, ref int valor, int tam);
    }
}
