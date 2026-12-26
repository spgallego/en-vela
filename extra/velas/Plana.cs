using System;
using EnVela;

/// <summary>Vector limpio, dos tonos.</summary>
sealed class Plana : Estilo
{
    public Plana() { Es = "Plana"; En = "Flat"; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.Caja(-17, 0, 34, h, 6, 0).Pinta("#ff6a55").Dentro(delegate { c.Caja(4, 0, 13, h).Pinta("#e4483f"); });
        if (h > 44)
            c.Mueve(-17, 6).Comba(-17, 0, -11, 0).Linea(11, 0).Comba(17, 0, 17, 6).Linea(17, 22).Arco(13, 22, 4, 0, Math.PI).Linea(9, 14).Arco(5.5, 14, 3.5, 0, Math.PI, true)
                .Linea(2, 34).Arco(-3, 34, 5, 0, Math.PI).Linea(-8, 16).Arco(-12.5, 16, 4.5, 0, Math.PI).Cierra().Pinta("#ffd8c4");
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        Mecha(c, "#4a2430", 2.6, 8);
        if (luz < .05) return;
        c.Gota(1, -6, 12, 52 * Late(t) * luz, Vence(t)).Pinta("#ff9a1f");
        c.Gota(1, -7, 7, 32 * Late(t) * luz, Vence(t) * .4).Pinta("#ffe27a");
    }
}
