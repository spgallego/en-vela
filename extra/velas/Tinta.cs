using System;
using EnVela;

/// <summary>Una pincelada y un sello.</summary>
sealed class Tinta : Estilo
{
    public Tinta() { Es = "Tinta"; En = "Ink"; Ritmo = 90; MiraFondo = true; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        Func<double> a = Azar(12);
        string k = c.Oscuro ? "#f4f0e8" : "#161418";
        for (int i = 0; i <= 96; i++)           // cada pelo del pincel, que se va quedando seco
        {
            double u = i / 96.0 * 2 - 1, x = u * 16.5 + Tiembla(a, .5), seca = .10 + .55 * Math.Pow(Math.Abs(u), 3) + a() * .28, y = -2 + Tiembla(a, 2.6) + 3 * u * u, deriva = Tiembla(a, 1.1);
            while (y < h - 1)
            {
                double s = 9 + a() * 16, p = y / h;
                if (a() > seca * (.25 + 1.15 * p * p)) c.Mueve(x + deriva * p, y).Linea(x + deriva * (y + s) / h, Math.Min(h, y + s)).Traza(k, .55 + a() * .95, .34 + a() * .5);
                y += s;
            }
        }
        c.Elipse(-2, 1, 15.5, 4).Pinta(k, .55);
        for (int i = 0; i < 8; i++) { double y = 6 + a() * 40, x = 22 + a() * 9; if (y < h) c.Circulo(x, y, .4 + a() * 1.1).Pinta(k, .55); }
        if (h < 70) return;
        c.Caja(21, h - 19, 13, 13, 1.6).Pinta("#c9291e");
        c.Mueve(24, h - 15.5).Linea(31, h - 15.5).Salta(27.5, h - 17).Linea(27.5, h - 9).Salta(24, h - 11.5).Linea(27, h - 13).Linea(31, h - 8.8).Salta(24, h - 8.6).Linea(26, h - 11).Traza("#fff4ea", 1.1);
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        Mecha(c, c.Oscuro ? "#f4f0e8" : "#161418");
        if (luz < .05) return;
        double s = Vence(t * .7), H = 54 * Late(t * .7) * luz;
        c.Gota(1, -5, 16, H + 9, s).Pinta("#e2412b", .18);
        c.Gota(1, -9, 9.5, H, s).Pinta(Hoja.Lineal(0, -9, 0, -H, 0, "#de3c26", .5, .5, "#d62c1c", .9, 1, "#e8502d", .9));
        c.Gota(0, -13, 3.4, H * .5, s * .4).Pinta("#ffc9a0", .5);
    }
}
