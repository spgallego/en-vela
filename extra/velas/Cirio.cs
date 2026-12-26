using System;
using EnVela;

/// <summary>Marfil, alto y fino.</summary>
sealed class Cirio : Estilo
{
    public Cirio() { Es = "Cirio"; En = "Taper"; Radio = 7; Resplandor = 1; Ritmo = 50; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.Caja(-7, 0, 14, h).Pinta(Hoja.Lineal(-7, 0, 7, 0, 0, "#f3e9d6", 1, .24, "#fffaf0", 1, .55, "#f3e9d6", 1, 1, "#cdbfa6", 1))
            .Pinta(Hoja.Lineal(0, -2, 0, 58, 0, "#ffbe5a", .95 * luz, .3, "#ffa546", .5 * luz, 1, "#ff963c", 0)).Elipse(0, .4, 7, 1.4).Pinta(Hoja.Entre("#fffaf0", "#ffe9b0", luz));
    }

    public override void Fuego(Hoja c, double luz, double t) { LlamaDeCera(c, luz, t, 0, 0, .9); }
}
