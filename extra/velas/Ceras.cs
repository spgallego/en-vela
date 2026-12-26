using System;
using EnVela;

/// <summary>La que pintabas de peque.</summary>
sealed class Ceras : Estilo
{
    public Ceras() { Es = "Ceras"; En = "Crayon"; Ritmo = 330; MiraFondo = true; Vuelo = 44; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        Func<double> a = Azar(41);
        c.Caja(-17, 1, 34, h - 2, 4).Pinta("#fffaf0");
        c.Mueve(-14, 5); int i = 1;
        for (double y = 5; y < h - 4; y += 4.4, i++) c.Linea((i % 2 == 1 ? 14 : -14) + Tiembla(a, 1.8), y + Tiembla(a, 1));
        c.Traza("#ef3e4a", 4.4, .9);
        c.Mueve(-17 + Tiembla(a, 1), h - 2).Linea(-17 + Tiembla(a, 1.4), h / 2).Linea(-18, 2).Comba(0, -4, 18, 2).Linea(17 + Tiembla(a, 1.4), h / 2).Linea(17.4, h - 2).Cierra().Traza("#8c1f3a", 3.2);
        if (!c.Oscuro) c.Motea(.16, 5);     // el papel que asoma; sobre oscuro parecerían agujeros
        if (h < 60) return;
        c.Circulo(-6.5, 27, 2.1).Pinta("#2b1420").Circulo(6.5, 27, 2.1).Pinta("#2b1420");
        c.Mueve(6.3, 31.6).Arco(0, 30, 6.5, .25, Math.PI - .25).Traza("#2b1420", 2);
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        int f = (int)(t * 3) % 2; Func<double> a = Azar(60 + f);
        c.Mueve(0, 0).Linea(1, -9).Traza(c.Oscuro ? "#e9e2d8" : "#3b2a2a", 2.8);
        if (luz < .05) return;
        double H = 46 * luz, s = Vence(t);
        for (int i = 0; i < 9; i++) { double x = (i % 2 == 1 ? 1 : -1) * (9 - i) * .95 + s * i / 9, y = -13 - i * H / 11; if (i == 0) c.Mueve(x, y); else c.Linea(x, y); }
        c.Traza("#ffcf1f", 5).Gota(0, -9, 13, H + 4, s).Traza("#ff7a1a", 3.2);
        for (int i = 0; i < 9; i++)
        {
            double g = Math.PI * (1.02 + i * .12), r = 32 + f * 2;
            c.Mueve(Math.Cos(g) * r, -28 + Math.Sin(g) * r).Linea(Math.Cos(g) * (r + 10 * luz), -28 + Math.Sin(g) * (r + 10 * luz)).Traza("#ffb81f", 3);
        }
        c.Motea(.16, 9 + f);
    }
}
