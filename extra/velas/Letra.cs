using System;
using EnVela;

/// <summary>Una i: la llama es el punto.</summary>
sealed class Letra : Estilo
{
    public Letra() { Es = "Letra i"; En = "Letter i"; Radio = 20; MiraFondo = true; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        double a = Math.Min(15, h * .5);
        c.Mueve(-23, 2).Comba(-8, 1, 10, -5).Linea(10, h - Math.Min(13, h * .4)).Comba(11, h - 5, 25, h - 4.5).Linea(25, h).Linea(-25, h).Linea(-25, h - 4.5)
            .Comba(-11, h - 5, -10, h - Math.Min(13, h * .4)).Linea(-10, a).Comba(-11, 7.5, -23, 6.5).Cierra().Pinta(c.Tinta);
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        if (luz < 1) c.Circulo(0, -30, 11.5).Pinta(c.Tinta, 1 - luz);
        if (luz < .05) return;
        c.Gota(0, -17, 12.5, 48 * Late(t) * luz, Vence(t)).Pinta(Hoja.Lineal(0, -17, 0, -62, 0, "#ff4d1f", 1, .5, "#ff8a1c", 1, 1, "#ffc12e", 1));
    }
}
