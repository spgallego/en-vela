using System;
using System.Collections.Generic;

namespace EnVela.Velas
{
    /// <summary>Plomo y vidrio de color, que se enciende por dentro.</summary>
    sealed class Vidriera : Estilo
    {
        const string Plomo = "#1a1a20";
        static readonly string[] Calido = { "#ff4d5e", "#ff8a3c", "#e0367f", "#ffb52e", "#ff5f45" }, CalidoNo = { "#8e1230", "#a8431a", "#6d1450", "#a56a10", "#93201f" };
        static readonly string[] Frio = { "#3f8cff", "#57c4ff", "#2f63e6", "#7fdcff" }, FrioNo = { "#17346e", "#1f5a86", "#132655", "#2a6f94" };
        public Vidriera() { Es = "Vidriera"; En = "Stained glass"; Vuelo = 42; Resplandor = .45; Ritmo = 80; }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            // Los vidrios se cuentan desde arriba: al consumirse, se corta por abajo
            Func<double> a = Azar(31);
            var trozos = new List<double[]>(); var color = new List<int>();
            double y = 0, izq = 0, der = 0;
            for (int j = 0; y < h; j++)
            {
                double s = 20 + a() * 12, I = y + s + Tiembla(a, 5), D = y + s + Tiembla(a, 5), m0 = Tiembla(a, 7), m1 = Tiembla(a, 7);
                if (j % 3 == 1) { trozos.Add(new[] { -17, izq, 17, der, 17, D, -17, I }); color.Add(j % 5); }
                else
                {
                    double t = izq + (der - izq) * (m0 + 17) / 34, w = I + (D - I) * (m1 + 17) / 34;
                    trozos.Add(new[] { -17, izq, m0, t, m1, w, -17, I }); color.Add(j % 5);
                    trozos.Add(new[] { m0, t, 17, der, 17, D, m1, w }); color.Add((j + 2) % 5);
                }
                izq = I; der = D; y += s;
            }
            c.Caja(-18.3, -1, 36.6, h + 1).Dentro(delegate
            {
                for (int i = 0; i < trozos.Count; i++) Vidrio(c, trozos[i], Hoja.Entre(CalidoNo[color[i]], Calido[color[i]], luz));
                c.Luz(0, -20, 90, "#fff4be", .55 * luz);
                foreach (var t in trozos) c.Poli(t).Traza(Plomo, 2.6).Traza("#aaafbe", .5, .5);
                c.Mueve(-17, h - 1.3).Linea(17, h - 1.3).Traza(Plomo, 2.6);
            });
        }

        static void Vidrio(Hoja c, double[] p, string k)
        {
            c.Poli(p).Pinta(k).Pinta(Hoja.Lineal(p[0] - 14, p[1], p[0] + 20, p[1] + 26, 0, "#ffffff", .30, .5, "#ffffff", 0, .51, "#000000", 0, 1, "#000000", .22));
        }

        public override void Fuego(Hoja c, double luz, double t)
        {
            const int N = 12;
            double l = Math.Min(1, luz);
            c.Caja(-62, -90, 124, 90).Dentro(delegate
            {
                for (int i = 0; i < N; i++)
                {
                    double g = i * 2 * Math.PI / N - Math.PI / 2, g2 = g + 2 * Math.PI / N, m = (g + g2) / 2;
                    double[] p = { Math.Cos(g) * 6, -33 + Math.Sin(g) * 6, Math.Cos(g) * 40, -33 + Math.Sin(g) * 40, Math.Cos(m) * 41.4, -33 + Math.Sin(m) * 41.4,
                        Math.Cos(g2) * 40, -33 + Math.Sin(g2) * 40, Math.Cos(g2) * 6, -33 + Math.Sin(g2) * 6 };
                    Vidrio(c, p, Hoja.Entre(FrioNo[i % 4], Frio[i % 4], l));
                    c.Poli(p).Traza(Plomo, 2.6).Traza("#aaafbe", .5, .5);
                }
                c.Circulo(0, -33, 40.6).Dentro(delegate { c.Luz(0, -30, 62, "#fff4be", .62 * l); });
            });
            double s = Vence(t * .8) * l, k = 1 + (Late(t * .8) - 1) * l;
            Llama(c, 13, 58 * k, s, Hoja.Entre("#5b3a20", "#ff7a1f", l)); Llama(c, 7.6, 36 * k, s, Hoja.Entre("#7a5a2a", "#ffd23f", l)); Llama(c, 3.6, 17 * k, s, Hoja.Entre("#9a8250", "#fffbe0", l));
        }

        static void Llama(Hoja c, double W, double H, double s, string k) { c.Gota(0, -5, W, H, s).Pinta(k).Traza(Plomo, 2.2); }
    }
}
