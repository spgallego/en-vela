using System;
using EnVela;

/// <summary>Deja ver lo que hay detrás.</summary>
sealed class Cristal : Estilo
{
    public Cristal() { Es = "Cristal"; En = "Glass"; Radio = 16; Resplandor = .4; MiraFondo = true; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.Caja(-16, 0, 32, h, 15, 4).Pinta(Hoja.Lineal(-16, 0, 16, 0, 0, "#ffffff", .62, .33, "#ffffff", .16, .66, "#ffffff", .10, 1, "#ffffff", .42)).Dentro(delegate
        {
            c.Luz(0, -4, 88, "#ffa032", .8 * luz);
            c.Caja(-16, 0, 32, h, 15, 4).Traza(c.Oscuro ? "#ffffff" : "#3c5082", 5, c.Oscuro ? .35 : .28);
            if (h > 34) c.Caja(-11.5, 9, 4, h - 20, 2).Pinta("#ffffff", .75);
            if (h > 60) c.Caja(9.5, 20, 1.8, h - 40, .9).Pinta("#ffffff", .55);
        });
        c.Mueve(0, 2).Linea(0, h - 3).Traza(c.Oscuro ? "#ffffff" : "#3c4664", 1, .28);
        c.Caja(-16, 0, 32, h, 15, 4).Traza(Hoja.Lineal(-16, 0, 16, h, 0, "#ffffff", 1, .5, "#ffffff", .35, 1, "#ffffff", .9), 1.2);
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        Mecha(c, c.Oscuro ? "#e8e8f0" : "#5a5f70", 1.4, 7);
        if (luz < .05) return;
        Capa(c, 1.5, .16, luz, t); Capa(c, 1.25, .3, luz, t); Capa(c, 1, .9, luz, t);
    }

    static void Capa(Hoja c, double e, double a, double luz, double t)
    {
        c.Gota(.6, -5, 9 * e, 48 * Late(t) * luz * (.8 + .2 * e), Vence(t)).Pinta(Hoja.Lineal(0, -5, 0, -52, 0, "#ffffff", a, .5, "#ffd682", a, 1, "#ff783c", a * .5));
    }
}
