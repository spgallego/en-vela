using System;
using EnVela;

/// <summary>Encajan de dos en dos.</summary>
sealed class Ladrillos : Estilo
{
    const double L = 16;
    static readonly string[][] K = { new[] { "#e3342b", "#b51f1a", "#ff6a5e" }, new[] { "#ffcc18", "#d99a00", "#ffe27a" }, new[] { "#1f6fd1", "#124b98", "#62a4f2" }, new[] { "#2f9e4a", "#1c7031", "#6cc983" }, new[] { "#ffffff", "#cfd2da", "#ffffff" } };
    public Ladrillos() { Es = "Ladrillos"; En = "Bricks"; Radio = 18; Ritmo = 140; Resplandor = .3; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        for (int x = -12; x <= 12; x += 12) c.Caja(x - 4, -4, 8, 6, 1.4, 0).Pinta(Hoja.Lineal(x - 4, 0, x + 4, 0, 0, K[0][2], 1, .5, K[0][0], 1, 1, K[0][1], 1));
        c.Caja(-20, 0, 40, h).Dentro(delegate
        {
            for (int i = 0; i * L < h; i++)
                if (i % 2 == 1) { Trozo(c, i, -18, 12); Trozo(c, i, -6, 24); } else Trozo(c, i, -18, 36);
        });
    }

    static void Trozo(Hoja c, int i, double x, double w)
    {
        string[] k = K[i % 5]; double y = i * L;
        c.Caja(x, y, w, L, 1).Pinta(k[0]).Caja(x + .8, y + .8, w - 1.6, 1.4).Pinta(k[2]).Caja(x, y + L - 2.4, w, 2.4).Pinta(k[1]).Caja(x + w - 1.8, y, 1.8, L).Pinta(k[1]).Caja(x, y, w, L, 1).Traza("#000000", .6, .16);
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        c.Caja(-2.2, -9, 4.4, 9, 1, 0).Pinta("#2a2a30");
        if (luz < .05) return;
        double s = Vence(t), H = 50 * luz;
        c.Con(0, 0, s * .012, 1, delegate
        {
            c.Caja(-5, -11, 10, 5, 1).Pinta("#f0641a");
            c.Gota(0, -9, 12.5, H, s * .5).Pinta(Hoja.Lineal(-12, 0, 12, 0, 0, "#ffb347", 1, .5, "#ff8a1c", 1, 1, "#e85a10", 1)).Traza("#962800", .8, .35);
            c.Gota(-1.5, -13, 6, H * .58, s * .3).Pinta("#ffec96", .92).Caja(-7.4, -31, 2, 10, 1).Pinta("#ffffff", .85 * luz);
        });
    }
}
