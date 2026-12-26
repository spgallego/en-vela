using System;
using EnVela;

/// <summary>Acanalada, color mantequilla.</summary>
sealed class Estriada : Estilo
{
    public Estriada() { Es = "Estriada"; En = "Fluted"; Radio = 9; Resplandor = 1; Ritmo = 50; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.Caja(-9, 0, 18, h).Pinta(Hoja.Lineal(-9, 0, 9, 0, 0, "#f6d873", 1, .24, "#fff0b8", 1, .55, "#f6d873", 1, 1, "#cf9f34", 1));
        for (int i = 0; i < 9; i++) { double x = Math.Sin((i / 8.0 - .5) * Math.PI) * 9; c.Mueve(x, 2).Linea(x, h - .6).Traza("#8c5a0a", 1, .38); if (i < 8) c.Mueve(x + .9, 2).Linea(x + .9, h - .6).Traza("#ffffff", .7, .45); }
        c.Caja(-9, 0, 18, h).Pinta(Hoja.Lineal(0, -2, 0, 58, 0, "#ffbe5a", .9 * luz, .3, "#ffa546", .45 * luz, 1, "#ff963c", 0)).Elipse(0, .4, 9, 1.8).Pinta(Hoja.Entre("#fff0b8", "#ffe9b0", luz));
    }

    public override void Fuego(Hoja c, double luz, double t) { LlamaDeCera(c, luz, t); }
}
