using System;
using EnVela;

/// <summary>Bordada, hilo a hilo.</summary>
sealed class PuntoDeCruz : Estilo
{
    const double P = 3.6;
    static readonly string[] M = { "rrrrrrrrrr", "rrrrrrrrrr", "wwwwwwwwww", "wrwwrrwwrw", "wwrrwwrrww", "wrwwrrwwrw", "wwwwwwwwww", "rrrrrrrrrr", "rrrrwwrrrr", "rwrrwwrrwr", "rrwrwwrwrr",
        "rrrwwwwrrr", "wwwwggwwww", "rrrwwwwrrr", "rrwrwwrwrr", "rwrrwwrrwr", "rrrrwwrrrr", "rrrrrrrrrr", "wwwwwwwwww", "gwgwgwgwgw", "wgwgwgwgwg", "wwwwwwwwww" };
    public PuntoDeCruz() { Es = "Punto de cruz"; En = "Cross-stitch"; Radio = 18; Escalon = P; Ritmo = 250; }

    static string[] Hilo(char q)        // el hilo, su sombra y su brillo
    {
        return q == 'r' ? new[] { "#c8253c", "#8e1226", "#e8566a" } : q == 'w' ? new[] { "#fbf6ec", "#cfc5b2", "#ffffff" } : q == 'g' ? new[] { "#2f7d5b", "#1c5239", "#5aa984" }
            : q == 'y' ? new[] { "#ffc830", "#c98a00", "#ffe388" } : q == 'o' ? new[] { "#f5791f", "#b04c07", "#ffa863" } : q == 'c' ? new[] { "#fff3c4", "#dcc57e", "#ffffff" } : new[] { "#4a3a3a", "#2a2020", "#776363" };
    }

    static void Cruz(Hoja c, double x, double y, char q)
    {
        string[] k = Hilo(q); const double m = .7;
        Puntada(c, x + m, y + m, x + P - m, y + P - m, k); Puntada(c, x + P - m, y + m, x + m, y + P - m, k);
    }

    static void Puntada(Hoja c, double x, double y, double x2, double y2, string[] k)
    {
        c.Mueve(x, y).Linea(x2, y2).Traza(k[1], 1.75).Traza(k[0], 1.25);
        c.Mueve(x + (x2 - x) * .3, y + (y2 - y) * .3 - .2).Linea(x + (x2 - x) * .7, y + (y2 - y) * .7 - .2).Traza(k[2], .4);
    }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        for (int j = 0; j * P < h - .5; j++) for (int i = 0; i < 10; i++) Cruz(c, -18 + i * P, j * P, M[j % M.Length][i]);
    }

    static readonly string[][] Llamas =
    {
        new[] { "...o....", "...oo...", "..ooo...", "..oyoo..", ".ooyyo..", ".oyyyoo.", "ooycyyo.", "oyyccyo.", "oyyccyo.", ".oyyyo..", "..ooo..." },
        new[] { "....o...", "...oo...", "...ooo..", "..ooyo..", "..oyyoo.", ".ooyyyo.", ".oyycyoo", ".oyccyyo", ".oyccyyo", "..oyyyo.", "...ooo.." }
    };

    public override void Fuego(Hoja c, double luz, double t)
    {
        Cruz(c, -1.8, -P, 'k'); Cruz(c, -1.8, -2 * P, 'k');
        if (luz < .3) return;
        int f = (int)(t * 4) % 2;
        for (int j = 0; j < 11; j++) for (int i = 0; i < 8; i++) if (Llamas[f][j][i] != '.' && 10 - j < luz * 11) Cruz(c, (i - 4 + (f == 1 ? -.5 : .5)) * P, (j - 13) * P, Llamas[f][j][i]);
    }
}
