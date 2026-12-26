using System;
using EnVela;

/// <summary>Laca negra y oro.</summary>
sealed class Deco : Estilo
{
    const string Laca = "#15120f";
    public Deco() { Es = "Art déco"; En = "Art deco"; Radio = 19; Base = 29; Alza = 17; Resplandor = .3; MiraFondo = true; Vuelo = 40; }

    static System.Drawing.Brush Oro() { return Hoja.Lineal(-26, 0, 26, 0, 0, "#a87a2c", 1, .25, "#f3d98d", 1, .5, "#c9983f", 1, .75, "#f6e3a4", 1, 1, "#9c6f26", 1); }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.Caja(-15, 0, 30, h + 2).Pinta(Laca);
        foreach (double x in new[] { -14.2, -11, 11, 14.2 }) c.Mueve(x, 7).Linea(x, Math.Max(8, h)).Traza(Oro(), Math.Abs(x) > 12 ? 1.6 : .8);
        if (h > 14)
            c.Caja(-10, 7, 20, h - 9).Dentro(delegate
            {
                for (double y = 12; y < h; y += 34) for (int k = 0; k < 4; k++) c.Mueve(-9, y + 10 + k * 4).Linea(0, y + k * 4).Linea(9, y + 10 + k * 4).Traza(Oro(), new[] { 2, 1.2, .8, .5 }[k]);
            });
        c.Caja(-19, -1, 38, 4, .6).Pinta(Oro()).Caja(-17, 3, 34, 3, .6).Pinta(Oro());
        for (int i = 0; i < 3; i++) { double w = new[] { 20, 24, 29 }[i], y = h + new[] { 0, 5.5, 11 }[i]; c.Caja(-w, y, 2 * w, 6, .4).Pinta(Laca).Caja(-w, y, 2 * w, 1.7).Pinta(Oro()); }
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        c.Caja(-1.3, -8, 2.6, 7).Pinta("#c9983f");
        if (luz < .05) return;
        double H = 50 * luz * (1 + .03 * Math.Sin(t * 2.6));
        c.Con(0, -7, 0, 1, delegate
        {
            for (int i = 0; i < 9; i++) c.Con(0, 0, (i - 4) * .33, 1, delegate { c.Mueve(0, -31).Linea(0, -31 - (i % 2 == 1 ? 11 : 20) * luz * (1 + .1 * Math.Sin(t * 3 + i))).Traza(c.Oscuro ? "#ecc56a" : "#b98432", 1.4); });
            foreach (var p in new[] { new[] { .62, 5.4, .62 }, new[] { -.62, 5.4, .62 }, new[] { .34, 5.6, .78 }, new[] { -.34, 5.6, .78 }, new[] { 0, 7.0, 1 } })
                c.Con(0, 0, p[0], 1, delegate { double W = p[1], h = H * p[2]; c.Mueve(0, 0).Comba(-W * 1.7, -h * .5, 0, -h).Comba(W * 1.7, -h * .5, 0, 0).Cierra().Pinta(Hoja.Lineal(0, -60, 0, 0, 0, "#fff3c4", 1, .5, "#ecc56a", 1, 1, "#b98432", 1)).Traza(Laca, 1.2); });
        });
    }
}
