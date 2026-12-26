using System;
using EnVela;

/// <summary>Una cápsula y una luz.</summary>
sealed class Minima : Estilo
{
    public Minima() { Es = "Mínima"; En = "Minimal"; Radio = 13; Ritmo = 80; MiraFondo = true; Vuelo = 20; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.Caja(-13, 0, 26, h, 13, 0).Pinta(Hoja.Lineal(-13, 0, 13, 0, 0, "#ffffff", 1, .5, "#f3f3f6", 1, 1, "#d9d9e0", 1)).Dentro(delegate { c.Luz(0, -6, 52, "#ffb450", .75 * luz); });
        if (!c.Oscuro) c.Caja(-13, 0, 26, h, 13, 0).Traza("#000000", .7, .08);
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        if (luz < .05) { c.Circulo(0, -19, 7).Pinta(c.Oscuro ? "#ffffff" : "#000000", c.Oscuro ? .16 : .1); return; }
        double p = (1 + .035 * Math.Sin(t * 2.1)) * luz;
        c.Con(0, -23, 0, 1, delegate
        {
            c.Luz(0, 0, 34 * p, "#ffaa32", .75);
            c.Elipse(0, 0, 10.5 * p, 13.4 * p).Pinta(Hoja.Lineal(0, 12, 0, -13, 0, "#ffffff", 1, .5, "#fff3cf", 1, 1, "#ffc65a", 1));
        });
    }
}
