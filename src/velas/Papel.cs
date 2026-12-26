using System;

namespace EnVela.Velas
{
    /// <summary>Capas de papel recortado, cada una con su sombra.</summary>
    sealed class Papel : Estilo
    {
        public Papel() { Es = "Papel"; En = "Paper"; Vuelo = 38; Radio = 18; }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            c.Caja(-18, 0, 36, h, 2, 0).Sombra(.4, 3).Pinta("#ffd9c9").Dentro(delegate
            {
                Tira(c, h, -7, 3, 0, "#ffb39c"); Tira(c, h, 2, 3.4, 1.4, "#f77f6e"); Tira(c, h, 10, 2.6, 2.9, "#d9485a");
            });
            if (h > 34)
                c.Mueve(-20, -2).Linea(20, -2).Linea(20, 14).Arco(15.5, 14, 4.5, 0, Math.PI).Arco(8, 13, 3, 0, Math.PI, true).Linea(5, 27).Arco(0, 27, 5, 0, Math.PI)
                    .Linea(-5, 14).Arco(-8, 14, 3, 0, Math.PI, true).Linea(-11, 20).Arco(-15.5, 20, 4.5, 0, Math.PI).Cierra().Sombra(.45, 3).Pinta("#fffaf2");
        }

        static void Tira(Hoja c, double h, double x, double onda, double fase, string k)
        {
            c.Mueve(20, -2).Linea(20, h + 4);
            for (double y = h + 4; y > -4; y -= 4) c.Linea(x + onda * Math.Sin(y * .075 + fase), y);
            c.Cierra().Sombra(.42, 2.6).Pinta(k);
        }

        public override void Fuego(Hoja c, double luz, double t)
        {
            c.Caja(-1.6, -9, 3.2, 8).Sombra(.3, 2).Pinta("#4b2a3a");
            if (luz < .05) return;
            c.Caja(-62, -90, 124, 86.5).Dentro(delegate
            {
                for (int j = 0; j <= 60; j++)
                {
                    double g = j / 60.0 * 2 * Math.PI, r = (35 + 2.4 * Math.Cos(g * 15 + t * .4)) * luz, x = Math.Cos(g) * r, y = -32 + Math.Sin(g) * r;
                    if (j == 0) c.Mueve(x, y); else c.Linea(x, y);
                }
                c.Cierra().Sombra(.35, 2.6).Pinta("#ffedc2");
            });
            double s = Vence(t), k = luz * Late(t);
            c.Gota(0, -6, 15, 56 * k, s * .84).Sombra(.35, 2.4).Pinta("#e8432f");
            c.Gota(0, -8, 11, 43 * k, s * .68).Sombra(.35, 2.2).Pinta("#ff8c2b");
            c.Gota(0, -10, 7.4, 30 * k, s * .52).Sombra(.35, 2).Pinta("#ffc83d");
            c.Gota(0, -12, 4, 17 * k, s * .36).Sombra(.3, 1.6).Pinta("#fff6d6");
        }
    }
}
