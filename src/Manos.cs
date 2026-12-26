using System;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace EnVela
{
    /// <summary>
    /// Lo que se ve en vez del cursor al acercarse a la mecha: un mechero si está apagada, y si está encendida, un
    /// apagavelas. Van con el trazo del cursor de Windows y son cursores de verdad: los mueve él, sin repintar nada.
    /// </summary>
    sealed class Manos : IDisposable
    {
        const int Poses = 4, Llamas = 3;
        const double Ancho = 56, Alto = 74, X = 14, Y = 33;      // el lienzo, y dónde cae la punta
        const string Fondo = "#ffffff", Borde = "#111114";
        const double Contorno = 2.3;

        readonly double s;
        readonly Forms.Cursor[] apaga = new Forms.Cursor[Poses], mechero = new Forms.Cursor[Llamas + 1];

        public Manos(double escala) { s = escala; }

        /// <param name="baja">De 0 (en alto) a 1 (tapando la llama).</param>
        public Forms.Cursor Apagavelas(double baja)
        {
            int k = (int)Math.Round(Math.Max(0, Math.Min(1, baja)) * (Poses - 1));
            return apaga[k] ?? (apaga[k] = Crear(c => Campana(c, k / (Poses - 1.0))));
        }

        /// <param name="llama">Cuál de sus llamas, o -1 si está apagado.</param>
        public Forms.Cursor Mechero(int llama)
        {
            int k = llama < 0 ? Llamas : llama % Llamas;
            return mechero[k] ?? (mechero[k] = Crear(c => Encendedor(c, k < Llamas, k * .37)));
        }

        static void Campana(Hoja c, double baja)
        {
            c.Con(0, -9 + 9 * baja, -.10 * (1 - baja), 1, delegate
            {
                for (int pasada = 0; pasada < 2; pasada++)
                {
                    string k = pasada == 0 ? Borde : Fondo; double mas = pasada == 0 ? Contorno : 0;
                    c.Mueve(0, -7).Curva(3, -14, 12, -8, 19, -11.5).Curva(23, -13.5, 26, -15.5, 30, -15.5).Traza(k, 2.7 + mas);
                    c.Circulo(33, -15.5, 2.6).Traza(k, 2 + mas);
                }
                c.Mueve(-7.4, 5).Curva(-5.6, 1, -5, -8.6, 0, -8.6).Curva(5, -8.6, 5.6, 1, 7.4, 5).Cierra().Traza(Borde, Contorno).Pinta(Fondo);
                c.Caja(-8.8, 4.4, 17.6, 3.6, 1.8).Traza(Borde, Contorno).Pinta(Fondo);
                c.Mueve(-2.6, -3.4).Curva(-3.4, -1.4, -3.8, .4, -4.4, 2).Traza("#000000", 1.5, .16);
            });
        }

        static void Encendedor(Hoja c, bool llama, double t)
        {
            c.Con(3.4, 11.5, 0, 1, delegate
            {
                if (llama)
                {
                    double v = 1.1 * Math.Sin(t * 9);
                    c.Gota(0, 0, 3.4, 13.5, v).Traza(Borde, Contorno).Pinta("#ff9d1f").Gota(0, -.8, 1.7, 6.8, v * .4).Pinta("#ffe48a");
                }
                c.Con(0, 0, -.30, 1, delegate
                {
                    c.Con(4.6, 0, 0, 1, delegate
                    {
                        c.Caja(-7, 7, 14, 17, 2.4).Traza(Borde, Contorno).Caja(-6, 1.4, 7.4, 6.4, 1).Traza(Borde, Contorno).Circulo(4, 4.2, 2.9).Traza(Borde, Contorno);
                        c.Pinta(Fondo).Caja(-6, 1.4, 7.4, 6.4, 1).Pinta(Fondo).Caja(-7, 7, 14, 17, 2.4).Pinta(Fondo);
                        c.Mueve(-7, 7.2).Linea(7, 7.2).Traza(Borde, 1.1).Circulo(4, 4.2, .9).Pinta(Borde).Caja(-4.4, 10, 1.7, 10.4, .8).Pinta("#000000", .13);
                    });
                });
            });
        }

        /// <summary>Los píxeles de un puntero, premultiplicados, y su tamaño.</summary>
        internal static int[] Pintar(Action<Hoja> dibujo, double s, out int w, out int h)
        {
            w = (int)Math.Ceiling(Ancho * s); h = (int)Math.Ceiling(Alto * s);
            var px = new int[w * h];
            using (var c = new Hoja(px, w, h, s, X * s, Y * s)) dibujo(c);
            return px;
        }

        internal static int[] Muestra(bool apagar, double s, out int w, out int h)
        {
            return Pintar(c => { if (apagar) Campana(c, 0); else Encendedor(c, true, .37); }, s, out w, out h);
        }

        Forms.Cursor Crear(Action<Hoja> dibujo)
        {
            int w, h;
            int[] px = Pintar(dibujo, s, out w, out h);
            return Crear(px, w, h, X * s, Y * s);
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
            foreach (var grupo in new[] { apaga, mechero })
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
