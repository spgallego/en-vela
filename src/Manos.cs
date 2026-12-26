using System;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace EnVela
{
    /// <summary>
    /// Lo que se ve en vez del cursor al acercarse a la mecha: un mechero si está apagada, y si está encendida,
    /// una mano enguantada que la pellizca. Son cursores de verdad: los mueve Windows, sin repintar nada.
    /// </summary>
    sealed class Manos : IDisposable
    {
        const double Aire = 12, Llamita = 0.42;     // sitio de más para la llama del mechero, y su tamaño
        const int Poses = 4, Llamas = 3;

        readonly double s;
        readonly Forms.Cursor[] dedos = new Forms.Cursor[Poses], mechero = new Forms.Cursor[Llamas + 1];

        public Manos(double escala) { s = escala; }

        /// <param name="cierre">De 0 (abierta) a 1 (pellizcando).</param>
        public Forms.Cursor Dedos(double cierre)
        {
            int k = (int)Math.Round(Math.Max(0, Math.Min(1, cierre)) * (Poses - 1));
            if (dedos[k] == null)
            {
                var l = new Lamina("mano" + k, s);
                dedos[k] = Crear(l.Px, l.W, l.H, 16.8 * s, 38.4 * s);
            }
            return dedos[k];
        }

        /// <param name="llama">Cuál de sus llamas, o -1 si está apagado.</param>
        public Forms.Cursor Mechero(int llama)
        {
            int k = llama < 0 ? Llamas : llama % Llamas;
            if (mechero[k] == null)
            {
                var l = new Lamina("mechero", s);
                int mas = (int)Math.Round(Aire * s), h = l.H + mas;
                var px = new int[l.W * h];
                Array.Copy(l.Px, 0, px, mas * l.W, l.Px.Length);
                double x = 26.16 * s, y = 21.84 * s + mas;            // la boca
                if (llama >= 0)
                {
                    double e = s * Llamita;
                    int w = (int)(Pincel.AnchoLlama * e), a = (int)(Pincel.AltoLlama * e), x0 = (int)(x - w / 2.0), y0 = (int)(y + (Pincel.PieLlama + 5) * e) - a;
                    var f = new int[w * a];
                    Pincel.Llama(f, w, a, e, 2 + k * 0.37, 1, -1, false);
                    for (int j = Math.Max(0, -y0); j < a && y0 + j < h; j++)
                        for (int i = 0; i < w; i++)
                            if (f[j * w + i] != 0) px[(y0 + j) * l.W + x0 + i] = Figura.Sobre(f[j * w + i], px[(y0 + j) * l.W + x0 + i]);
                }
                mechero[k] = Crear(px, l.W, h, x, y - 17 * s);
            }
            return mechero[k];
        }

        static Forms.Cursor Crear(int[] px, int w, int h, double x, double y)
        {
            // Con Bitmap.GetHicon se pierde la transparencia suave. Aquí Windows la quiere sin premultiplicar.
            var c = new int[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                uint q = (uint)px[i], a = q >> 24;
                if (a != 0) c[i] = (int)(a << 24 | Math.Min(255, (q >> 16 & 255) * 255 / a) << 16 | Math.Min(255, (q >> 8 & 255) * 255 / a) << 8 | Math.Min(255, (q & 255) * 255 / a));
            }
            var d = new Datos { X = (int)x, Y = (int)y, Color = CreateBitmap(w, h, 1, 32, c), Mascara = CreateBitmap(w, h, 1, 1, new int[(w + 31) / 32 * h + h]) };
            IntPtr cursor = CreateIconIndirect(ref d);
            DeleteObject(d.Mascara); DeleteObject(d.Color);
            return new Forms.Cursor(cursor);
        }

        public void Dispose()
        {
            foreach (var grupo in new[] { dedos, mechero })
                for (int i = 0; i < grupo.Length; i++)
                    if (grupo[i] != null) { IntPtr c = grupo[i].Handle; grupo[i].Dispose(); DestroyIcon(c); grupo[i] = null; }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Datos { public int EsIcono, X, Y; public IntPtr Mascara, Color; }
        [DllImport("gdi32.dll")]
        static extern IntPtr CreateBitmap(int w, int h, int planos, int bits, int[] px);
        [DllImport("user32.dll")]
        static extern IntPtr CreateIconIndirect(ref Datos d);
        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr icono);
        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr o);
    }
}
