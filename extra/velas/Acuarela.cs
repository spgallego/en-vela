using System;
using System.Collections.Generic;
using EnVela;

/// <summary>Aguada que se corre: muchas capas casi transparentes, cada una con el borde distinto.</summary>
sealed class Acuarela : Estilo
{
    public Acuarela() { Es = "Acuarela"; En = "Watercolour"; Ritmo = 300; MiraFondo = true; Vuelo = 24; }

    static void Aguada(Hoja c, Func<double> a, double[] forma, string color, int capas, double corre, double alfa)
    {
        for (int n = 0; n < capas; n++)
        {
            double[] p = forma;
            for (int v = 0; v < 3; v++)
            {
                var q = new List<double>();
                for (int i = 0; i < p.Length; i += 2)
                {
                    double x = p[i], y = p[i + 1], x2 = p[(i + 2) % p.Length], y2 = p[(i + 3) % p.Length];
                    double j = Math.Min(corre / (v + 1), Math.Sqrt((x2 - x) * (x2 - x) + (y2 - y) * (y2 - y)) * .24);
                    q.Add(x); q.Add(y); q.Add((x + x2) / 2 + Tiembla(a, j)); q.Add((y + y2) / 2 + Tiembla(a, j));
                }
                p = q.ToArray();
            }
            c.Poli(p).Pinta(color, alfa);
        }
    }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        Func<double> a = Azar(77);
        Aguada(c, a, new[] { -17, 0, 17, 0, 17, h * .62, -17, h * .62 }, "#f0567f", 26, 3.6, .062);
        Aguada(c, a, new[] { -17, h * .34, 17, h * .30, 17, h - 1, -17, h - 1 }, "#5b63d6", 26, 3.6, .062);
        if (h > 24) Aguada(c, a, new[] { 4, 4, 16, 4, 16, h - 6, 8, h - 6 }, "#6b2f8f", 14, 3, .062);
    }

    static double[] Llama(double W, double H, double s)
    {
        var p = new double[44];
        for (int i = 0; i < 22; i++)
        {
            double q = i / 22.0 * 2 * Math.PI, y = (1 - Math.Cos(q)) / 2;
            p[2 * i] = Math.Sin(q) * W * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(y, .62))), .8) + s * y * y; p[2 * i + 1] = -7 - y * H;
        }
        return p;
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        Mecha(c, c.Oscuro ? "#cbb9e8" : "#4a2c60", 1.8);
        if (luz < .05) return;
        int f = (int)(t * 3.2) % 4; double s = new[] { 0, 3, 1, -3 }[f]; Func<double> a = Azar(90 + f * 7);
        Aguada(c, a, Llama(24, 74 * luz, s), "#ffb84d", 6, 5, .022); Aguada(c, a, Llama(13, 58 * luz, s), "#ff8a1f", 18, 2.4, .062);
        Aguada(c, a, Llama(8, 38 * luz, s), "#ffcf3a", 20, 1.8, .062); Aguada(c, a, Llama(4, 16 * luz, s), "#e0315a", 7, 1, .062);
    }
}
