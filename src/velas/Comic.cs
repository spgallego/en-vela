using System;

namespace EnVela.Velas
{
    /// <summary>Línea gorda y tramas de puntos.</summary>
    sealed class Comic : Estilo
    {
        const string Negro = "#111111", Rojo = "#ff3b30";
        public Comic() { Es = "Cómic"; En = "Comic"; Vuelo = 52; Ritmo = 125; }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            double a = h - 1.7;
            c.Caja(-17, 0, 34, a, 5, 1).Pinta(Rojo).Dentro(delegate
            {
                for (int g = 0; g < 4; g++)         // los puntos crecen hacia la sombra
                {
                    double x = 1.1 + g * 4.2, r = Math.Min(2.15, (x + 3) / 9);
                    c.Mueve(99, 99);
                    int j = 0;
                    for (double y = 2; y < h; y += 3.6, j++) c.Otra(x + j % 2 * 2.1, y, r, r);
                    c.Pinta("#9c0f2e");
                }
                if (a > 34) c.Caja(-12, 19, 3.6, 5, 1.8).Pinta("#ffffff");
                if (a > 52) c.Caja(-12, 28, 3.6, a - 44, 1.8).Pinta("#ffffff");
            });
            if (a > 26)
                c.Mueve(-17, 5).Comba(-17, 0, -12, 0).Linea(12, 0).Comba(17, 0, 17, 5).Linea(17, 20).Arco(12.5, 20, 4.5, 0, Math.PI).Linea(8, 13)
                    .Arco(5, 13, 3, 0, Math.PI, true).Arco(-3, 15, 5, 0, Math.PI).Linea(-8, 10).Arco(-12.5, 11, 4.5, 0, Math.PI).Cierra().Pinta("#ffffff").Traza(Negro, 2.4);
            c.Caja(-17, 0, 34, a, 5, 1).Traza(Negro, 3.4);
        }

        public override void Fuego(Hoja c, double luz, double t)
        {
            t = Math.Floor(t * 8) / 8;
            if (luz > .05)
            {
                double r = (1 + .03 * Math.Sin(t * 9)) * luz;
                var p = new double[52];
                for (int i = 0; i < 26; i++)
                {
                    double g = i / 26.0 * 2 * Math.PI + .1, d = (i % 2 == 1 ? 31 : new[] { 47, 42, 50, 44 }[i / 2 % 4]) * r;
                    p[2 * i] = Math.Cos(g) * d; p[2 * i + 1] = -29 + Math.Sin(g) * d;
                }
                c.Caja(-80, -110, 160, 109.4).Dentro(delegate
                {
                    c.Poli(p).Pinta("#ffe600").Dentro(delegate
                    {
                        c.Mueve(99, 99);
                        int j = 0;
                        for (double y = -84; y < 0; y += 4, j++)
                            for (double x = -52 + j % 2 * 2.3; x < 54; x += 4.6)
                            {
                                double d = Math.Sqrt(x * x + (y + 29) * (y + 29)), q = Math.Min(1.75, (d - 22) / 14);
                                if (q > .1 && d < 51) c.Otra(x, y, q, q);
                            }
                        c.Pinta("#ff9d00");
                    });
                    c.Poli(p).Traza(Negro, 2.4);
                });
            }
            c.Mueve(0, 0).Comba(.4, -4, 1.4, -8).Traza(c.Oscuro && luz < .5 ? "#ffffff" : Negro, 3);
            if (luz < .05) return;
            c.Gota(1, -6, 12, 46 * luz * Late(t), Vence(t)).Pinta(Rojo).Traza(Negro, 2.8);
            c.Gota(1, -8, 6.4, 25 * luz, Vence(t) * .3).Pinta("#ffffff");
        }
    }
}
