using System;
using EnVela;

/// <summary>Teñida por inmersión: el color sube desde abajo.</summary>
sealed class Degradada : Estilo
{
    public Degradada() { Es = "Degradada"; En = "Dip-dyed"; Radio = 7.5; Resplandor = 1; Ritmo = 50; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        double a = 4.6 + 2.9 * (1 - Math.Min(1, h / 252)) * .5;         // se estrecha hacia arriba
        c.Poli(-a, 0, a, 0, 7.5, h, -7.5, h).Pinta(Hoja.Lineal(-7.5, 0, 7.5, 0, 0, "#f7e3d2", 1, .24, "#fff4e8", 1, .55, "#f7e3d2", 1, 1, "#d3b8a6", 1))
            .Pinta(Hoja.Lineal(0, h - 160, 0, h, 0, "#e06048", 0, .5, "#e06048", .85, 1, "#8c2646", .95)).Pinta(Hoja.Lineal(-7.5, 0, 7.5, 0, 0, "#000000", .06, .3, "#ffffff", .22, .6, "#ffffff", 0, 1, "#280014", .35))
            .Pinta(Hoja.Lineal(0, -2, 0, 58, 0, "#ffbe5a", .95 * luz, .3, "#ffa546", .5 * luz, 1, "#ff963c", 0)).Elipse(0, .4, a, 1.1).Pinta(Hoja.Entre("#fff4e8", "#ffe9b0", luz));
    }

    public override void Fuego(Hoja c, double luz, double t) { LlamaDeCera(c, luz, t, 0, 0, .86); }
}
