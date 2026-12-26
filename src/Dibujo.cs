using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace EnVela
{
    /// <summary>
    /// El icono de la barra de tareas: una vela de un solo color y, encendida, con su llama ámbar.
    /// Mengua con el tiempo que queda.
    /// </summary>
    public static class Dibujo
    {
        static readonly Color Llama = Color.FromArgb(0xFF, 0x9A, 0x1F);

        /// <param name="nivel">Parte que queda, de 0 a 1, o negativo si está apagada.</param>
        public static Bitmap Vela(int lado, double nivel, Color tinta)
        {
            var bmp = new Bitmap(lado, lado, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float u = lado / 20f;
                bool encendida = nivel >= 0;
                // Todo cae en píxeles enteros: a este tamaño, medio píxel ya es una mancha
                int ancho = 2 * (int)Math.Round(3 * u), x = lado / 2 - ancho / 2, suelo = lado - (int)Math.Round(u);
                int alto = (int)Math.Round((encendida ? 3 + 7 * nivel : 10) * u), cima = suelo - alto;
                using (var b = new SolidBrush(tinta))
                {
                    using (GraphicsPath cuerpo = Aspecto.Redondeado(x, cima, ancho, alto, 1.3f * u)) g.FillPath(b, cuerpo);
                    if (!encendida)
                    {
                        // Mecha fina, algo inclinada
                        using (var t = new Pen(tinta, 1.2f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawBezier(t, lado / 2f, cima, lado / 2f, cima - 1.6f * u, lado / 2f + 0.2f * u, cima - 2.4f * u, lado / 2f + 1.3f * u, cima - 3.6f * u);
                        return bmp;
                    }
                }

                float w = 5.6f * u, h = 7.4f * u, cx = lado / 2f, fx = cx - w / 2, y = cima - (float)Math.Round(u) - h;
                using (var p = new GraphicsPath())
                using (var b = new SolidBrush(Llama))
                {
                    p.AddBezier(cx, y, cx + w * 0.12f, y + h * 0.28f, fx + w, y + h * 0.42f, fx + w, y + h * 0.67f);
                    p.AddBezier(fx + w, y + h * 0.67f, fx + w, y + h * 0.88f, cx + w * 0.28f, y + h, cx, y + h);
                    p.AddBezier(cx, y + h, cx - w * 0.28f, y + h, fx, y + h * 0.88f, fx, y + h * 0.67f);
                    p.AddBezier(fx, y + h * 0.67f, fx, y + h * 0.42f, cx - w * 0.12f, y + h * 0.28f, cx, y);
                    g.FillPath(b, p);
                }
            }
            return bmp;
        }

        public static Icon Icono(int lado, double nivel, Color tinta)
        {
            using (Bitmap bmp = Vela(lado, nivel, tinta))
            {
                IntPtr h = bmp.GetHicon();
                try { using (Icon i = Icon.FromHandle(h)) return (Icon)i.Clone(); }
                finally { DestroyIcon(h); }
            }
        }

        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr h);
    }
}
