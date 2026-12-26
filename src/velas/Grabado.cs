using System;

namespace EnVela.Velas
{
    /// <summary>Una lámina de libro del siglo XIX.</summary>
    sealed class Grabado : Estilo
    {
        const string Papel = "#f7efdc", Negro = "#1c1712";
        public Grabado() { Es = "Grabado"; En = "Engraving"; Vuelo = 56; MiraFondo = true; }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            c.Caja(-17, 0, 34, h, 1).Pinta(Papel).Dentro(delegate
            {
                for (double y = 3; y < h + 4; y += 2.3) { Arco(c, y, -17, -11, .8); Arco(c, y, 1, 17, .45); Arco(c, y, 6, 17, .75); Arco(c, y, 10.5, 17, 1.15); }
                for (double x = 11; x < 17; x += 1.7) c.Mueve(x, 4).Linea(x, h).Traza(Negro, .5);
            });
            c.Elipse(0, 1.5, 17, 3.6).Pinta(Papel).Traza(Negro);
            foreach (double r in new[] { 12.5, 8 }) c.Elipse(0, 1.8, r, r * .2).Traza(Negro, .5, .7);
            Lagrima(c, h, -10, 30, 4); Lagrima(c, h, -3, 17, 3.2); Lagrima(c, h, 6, 24, 3.6);
            c.Mueve(-17, 1.5).Linea(-17, h - .5).Linea(17, h - .5).Linea(17, 1.5).Traza(Negro, 1.1);
        }

        static void Arco(Hoja c, double y, double x, double x2, double ancho)
        {
            for (double q = x; q <= x2 + .01; q += 1.5) { double b = y + 3.4 * Math.Sqrt(1 - q * q / 295.84); if (q == x) c.Mueve(q, b); else c.Linea(q, b); }
            c.Traza(Negro, ancho);
        }

        static void Lagrima(Hoja c, double h, double x, double l, double w)
        {
            l = Math.Min(l, h - 4); if (l < 6) return;
            c.Mueve(x - w * .7, 4).Linea(x - w * .5, l).Arco(x, l, w * .55, Math.PI, 0, true).Linea(x + w * .7, 4).Pinta(Papel).Traza(Negro, .7);
        }

        public override void Fuego(Hoja c, double luz, double t)
        {
            string k = c.Oscuro ? "#f2e8d2" : Negro;
            Mecha(c, k, 1.6);
            if (luz < .05) return;
            double s = Vence(t), H = 52 * luz * Late(t);
            for (int i = 0; i < 44; i++)
            {
                double g = -Math.PI / 2 + (i - 21.5) / 44 * 2 * Math.PI * .8, r = 34 + i % 2 * 4, r2 = r + luz * (new[] { 15, 6, 11, 6 }[i % 4] + 1.6 * Math.Sin(t * 2 + i * 2.4));
                c.Mueve(Math.Cos(g) * r, -29 + Math.Sin(g) * r).Linea(Math.Cos(g) * r2, -29 + Math.Sin(g) * r2).Traza(k, .85);
            }
            c.Gota(1, -7, 11, H, s).Pinta(Papel).Dentro(delegate { for (int i = 1; i < 6; i++) c.Gota(2.6 + i * .5, -7, 11 - i * 1.7, H - i * 4.6, s).Traza(Negro, .45); });
            c.Gota(1, -7, 11, H, s).Traza(Negro, 1.1);
            c.Gota(0, -9, 3.4, H * .42, s * .3).Pinta(Papel).Traza(Negro, .5);
        }
    }
}
