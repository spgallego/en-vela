using System;
using System.Collections.Generic;
using EnVela;

/// <summary>Papiroflexia de triángulos.</summary>
sealed class Facetas : Estilo
{
    public Facetas() { Es = "Facetas"; En = "Low poly"; Resplandor = .25; MiraFondo = true; }

    static string Hsl(double h, double s, double l)
    {
        Func<double, int> f = n => { double k = (n + h / 30) % 12; return (int)(255 * (l - s * Math.Min(l, 1 - l) * Math.Max(-1, Math.Min(k - 3, Math.Min(9 - k, 1))))); };
        return "#" + f(0).ToString("x2") + f(8).ToString("x2") + f(4).ToString("x2");
    }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        Func<double> a = Azar(8);
        double[] X = { -17, -5, 6, 17 };
        var F = new List<double[]>(); int n = 0;
        for (double y = 0; y < h + 24; y += 21, n++)
        {
            var f = new double[8];
            for (int i = 0; i < 4; i++) { f[2 * i] = X[i] + (i % 3 != 0 ? Tiembla(a, 3.5) : 0); f[2 * i + 1] = n == 0 ? (i == 1 ? 3 : i == 2 ? 2 : 0) : y + Tiembla(a, 6); }
            F.Add(f);
        }
        c.Caja(-17, 0, 34, h).Dentro(delegate
        {
            for (int j = 0; j + 1 < F.Count; j++)
                for (int i = 0; i < 3; i++)
                {
                    double[] u = F[j], v = F[j + 1]; int k = 2 * i;
                    double[] p = { u[k], u[k + 1] }, q = { u[k + 2], u[k + 3] }, r = { v[k + 2], v[k + 3] }, s = { v[k], v[k + 1] };
                    if ((i + j) % 2 == 1) { Cara(c, a, p, q, r); Cara(c, a, p, r, s); } else { Cara(c, a, p, q, s); Cara(c, a, q, r, s); }
                }
        });
    }

    static void Cara(Hoja c, Func<double> a, double[] p, double[] q, double[] r)
    {
        double x = (p[0] + q[0] + r[0]) / 3; string k = Hsl(268 + Tiembla(a, 10) + x * .9, .62, (73 - x * 1.05 + Tiembla(a, 8)) / 100);
        c.Poli(p[0], p[1], q[0], q[1], r[0], r[1]).Pinta(k).Traza(k, .5);
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        c.Caja(-1.2, -8, 2.4, 8).Pinta(c.Oscuro ? "#d9cff5" : "#3b2a5c");
        if (luz < .05) return;
        double H = 56 * luz * Late(t), s = Vence(t);
        double[] b = { 0, -5 }, l = { -12 * luz, -20 }, r = { 12 * luz, -19 }, m = { 1 + s * .1, -24 }, L = { -8 + s * .4, -5 - H * .52 }, R = { 8.5 + s * .4, -5 - H * .5 }, u = { s * .6, -5 - H * .62 }, T = { s, -5 - H };
        Cara(c, b, l, m, "#ffcf4a"); Cara(c, b, m, r, "#ff9f2e"); Cara(c, l, L, m, "#ffe27d"); Cara(c, m, R, r, "#ff7a2a");
        Cara(c, L, u, m, "#fff0b3"); Cara(c, u, R, m, "#ffb23a"); Cara(c, L, T, u, "#ff9a30"); Cara(c, T, R, u, "#f0541e");
    }

    static void Cara(Hoja c, double[] p, double[] q, double[] r, string k) { c.Poli(p[0], p[1], q[0], q[1], r[0], r[1]).Pinta(k).Traza(k, .5); }
}
