using System;
using EnVela;

/// <summary>Gelatina brillante de 2001.</summary>
sealed class Aqua : Estilo
{
    public Aqua() { Es = "Aqua"; En = "Aqua"; Resplandor = .4; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.Caja(-17, 0, 34, h, 15, 6).Pinta(Hoja.Lineal(-17, 0, 17, 0, 0, "#0a49b8", 1, .25, "#2f8bf0", 1, .5, "#69c1ff", 1, .75, "#2f8bf0", 1, 1, "#0a49b8", 1))
            .Pinta(Hoja.Lineal(0, 0, 0, h, 0, "#001e78", .45, .25, "#003cc8", 0, .65, "#82d7ff", .25, 1, "#beF0ff", .85));
        if (h > 24) c.Caja(-11.5, 4, 13, h - 16, 6.5).Pinta(Hoja.Lineal(0, 4, 0, h, 0, "#ffffff", .95, .3, "#ffffff", .5, 1, "#ffffff", .06));
        c.Caja(-17, 0, 34, h - .5, 15, 6).Traza("#07398f");
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        Mecha(c, "#20304f", 2.2, 8);
        if (luz < .05) return;
        double H = 52 * Late(t) * luz, s = Vence(t);
        c.Gota(1, -6, 12.5, H, s).Pinta(Hoja.Lineal(0, -6, 0, -56, 0, "#ffe95c", 1, .5, "#ffb11a", 1, 1, "#f0560a", 1)).Traza("#b93f00", .9);
        c.Gota(-1.6, -20, 5, H * .55, s * .7).Pinta(Hoja.Lineal(0, -20, 0, -50, 0, "#ffffff", .1, 1, "#ffffff", .9));
    }
}
