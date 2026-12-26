using System;
using EnVela;

/// <summary>Dos cordones enroscados, retorcida y delgada.</summary>
sealed class Salomonica : Estilo
{
    const double R = 8;
    public Salomonica() { Es = "Salomónica"; En = "Barley twist"; Radio = R; Resplandor = 1; Ritmo = 50; }

    static double Lomo(double q) { q -= Math.Floor(q); return 1 - (2 * q - 1) * (2 * q - 1); }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        // Filas finas: el borde ondula y el brillo sigue al cordón. Se cuenta desde el suelo, para que no gire al consumirse.
        const int N = 14; const double alto = .8;
        for (double y = 0; y < h; y += alto)
        {
            double b = (h - y) / 13, izq = R * (.80 + .26 * Lomo(-.5 + b)), der = R * (.80 + .26 * Lomo(.5 + b)), calor = luz * Math.Exp(-y / 22);
            for (int i = 0; i < N; i++)
            {
                double u = -1 + 2.0 * i / N, x = u < 0 ? u * izq : u * der, x2 = (u + 2.0 / N) < 0 ? (u + 2.0 / N) * izq : (u + 2.0 / N) * der;
                double q = Lomo(Math.Asin(Math.Max(-1, Math.Min(1, u + 1.0 / N))) / Math.PI + b), k = Math.Max(0, Math.Min(1, .1 + .76 * q - .2 * u));
                string color = k > .5 ? Hoja.Entre("#a9c0ee", "#e8f0ff", (k - .5) * 2) : Hoja.Entre("#5f7bbd", "#a9c0ee", k * 2);
                using (var p = new System.Drawing.SolidBrush(Hoja.Color(Hoja.Entre(color, "#ffb867", calor * .8)))) c.G.FillRectangle(p, (float)x, (float)y, (float)(x2 - x + .3), (float)Math.Min(alto + .3, h - y));
            }
        }
        c.Elipse(0, .6, R * .9, 1.5).Pinta(Hoja.Entre("#e8f0ff", "#ffe9b0", luz));
    }

    public override void Fuego(Hoja c, double luz, double t) { LlamaDeCera(c, luz, t, 0, 0, .9); }
}
