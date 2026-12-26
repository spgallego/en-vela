using System;

namespace EnVela.Velas
{
    /// <summary>A lápiz, con el pulso tembloroso.</summary>
    sealed class Boceto : Estilo
    {
        const string Mina = "#3d3d47";
        public Boceto() { Es = "Boceto"; En = "Sketch"; Ritmo = 200; MiraFondo = true; }

        static void Raya(Hoja c, Func<double> a, double x, double y, double x2, double y2, double j, string k, double ancho, double alfa = 1)
        {
            c.Mueve(x + Tiembla(a, j), y + Tiembla(a, j)).Curva(x + (x2 - x) * .3 + Tiembla(a, j), y + (y2 - y) * .3 + Tiembla(a, j),
                x + (x2 - x) * .7 + Tiembla(a, j), y + (y2 - y) * .7 + Tiembla(a, j), x2 + Tiembla(a, j), y2 + Tiembla(a, j)).Traza(k, ancho, alfa);
        }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            Func<double> a = Azar(20);
            c.Caja(-17, 0, 34, h, 3, 0).Pinta("#fdfcf8").Dentro(delegate
            {
                for (double y = -6; y < h + 20; y += 4.2) Raya(c, a, 17, y, 3 + Tiembla(a, 2.5), y + 13, .9, Mina, .75, .7);
                for (double y = 10; y < h; y += 6.5) Raya(c, a, 17, y, 10, y - 8, .8, Mina, .75, .5);
            });
            a = Azar(5);
            foreach (double w in new[] { 1.3, .8 })
            {
                Raya(c, a, -17, 1, -17, h, 1.1, Mina, w); Raya(c, a, 17, 0, 17, h, 1.1, Mina, w);
                Raya(c, a, -20, h - .9, 21, h - .9, .7, Mina, w);
                c.Elipse(Tiembla(a, .6), 1 + Tiembla(a, .5), 17, 3.6).Traza(Mina, w);
            }
            if (h > 34) c.Mueve(-9, 4).Comba(-10, 22, -7, 25).Comba(-4, 23, -5, 5).Traza(Mina, .9);
        }

        public override void Fuego(Hoja c, double luz, double t)
        {
            Func<double> a = Azar(40 + (int)Math.Floor(t * 5) % 4);
            Raya(c, a, 0, 1, 1, -9, .5, c.Oscuro ? "#d8d8e0" : Mina, 1.7);
            if (luz < .05) return;
            double s = Vence(t), H = 50 * luz * Late(t);
            c.Gota(1, -8, 11, H, s).Dentro(delegate { for (double y = -4; y > -H - 8; y -= 3) Raya(c, a, -14, y, 15, y - 7, 1, "#ffb21f", 1.3); });
            for (int i = 0; i < 3; i++)
                c.Gota(1 + Tiembla(a, 1), -7 + Tiembla(a, 1), 11.5 + Tiembla(a, 1), H + Tiembla(a, 2.5), s + Tiembla(a, 1.5)).Traza("#f0641a", 1.1);
        }
    }
}
