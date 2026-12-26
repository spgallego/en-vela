using System;
using EnVela;

/// <summary>1995: la cera es una barra de progreso.</summary>
sealed class Win95 : Estilo
{
    public Win95() { Es = "1995"; En = "1995"; Radio = 19; Ritmo = 200; }

    static void Bisel(Hoja c, double x, double y, double w, double h, string arriba, string abajo)
    {
        c.Caja(x, y, w, 1.6).Pinta(arriba).Caja(x, y, 1.6, h).Pinta(arriba).Caja(x, y + h - 1.6, w, 1.6).Pinta(abajo).Caja(x + w - 1.6, y, 1.6, h).Pinta(abajo);
    }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.G.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
        c.Caja(-19, 0, 38, h).Pinta("#c0c0c0");
        Bisel(c, -19, 0, 38, h, "#ffffff", "#404040"); Bisel(c, -17.4, 1.6, 34.8, h - 3.2, "#dfdfdf", "#808080");
        c.Caja(-13, 6, 26, h - 12).Pinta("#ffffff"); Bisel(c, -13, 6, 26, h - 12, "#808080", "#ffffff");
        for (double y = 9.5; y + 8 < h - 7; y += 10) c.Caja(-10, y, 20, 8).Pinta("#000080");
        c.G.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    }

    static readonly string[][] Llamas =
    {
        new[] { "....k......", "...kk......", "...kyk.....", "..kryk.k...", "..kryykk...", ".krryyrk...", ".kryyyrrk..", "krryywyrk..", "kryywwyrk..", "kryywwyrk..", ".kryyyrk...", "..kkkkk...." },
        new[] { ".....k.....", "....kk.....", "...kyk.....", "..kyrk.....", ".kkyyrk....", ".kryyrrk...", ".kryyyrrk..", "krywyyrrk..", "krywwyyrk..", "kryywwyrk..", ".kryyyrk...", "..kkkkk...." }
    };

    public override void Fuego(Hoja c, double luz, double t)
    {
        c.Caja(-1.25, -7.5, 2.5, 7.5).Pinta("#000000");
        if (luz > .5) c.Mosaico(Llamas[(int)(t * 5) % 2], 2.5, -11.2, -37, k => k == 'k' ? "#000000" : k == 'r' ? "#ff0000" : k == 'y' ? "#ffff00" : k == 'w' ? "#ffffff" : null);
    }
}
