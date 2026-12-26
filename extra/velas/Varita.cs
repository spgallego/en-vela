using System;
using EnVela;

/// <summary>Finísima, en su platillo.</summary>
sealed class Varita : Estilo
{
    public Varita() { Es = "Varita"; En = "Sliver"; Radio = 2.6; Base = 24; Alza = 5; Resplandor = .6; Ritmo = 50; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.Mueve(-24, h).Comba(-20, h + 5, -9, h + 5).Linea(9, h + 5).Comba(20, h + 5, 24, h).Cierra().Pinta(Hoja.Lineal(-24, 0, 24, 0, 0, "#ffffff", 1, 1, "#c9c9d2", 1));
        c.Elipse(0, h, 24, 4).Pinta(Hoja.Lineal(-24, 0, 24, 0, 0, "#f7f7f8", 1, 1, "#dcdce2", 1)).Elipse(0, h - .3, 20, 3).Pinta("#cfcfd8");
        c.Caja(-2.6, 0, 5.2, h + .6, .6).Pinta(Hoja.Lineal(-2.6, 0, 2.6, 0, 0, "#e8b551", 1, .24, "#ffe2a0", 1, .55, "#e8b551", 1, 1, "#ab7420", 1)).Pinta(Hoja.Lineal(0, -2, 0, 50, 0, "#ffbe5a", .9 * luz, 1, "#ff963c", 0));
    }

    public override void Fuego(Hoja c, double luz, double t) { LlamaDeCera(c, luz, t, 0, 0, .62); }
}
