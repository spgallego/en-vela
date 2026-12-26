using System;
using EnVela;

/// <summary>Solo blanco y negro, 1984.</summary>
sealed class UnBit : Estilo
{
    const double P = 2;
    static readonly int[] Trama = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    public UnBit() { Es = "1 bit"; En = "1-bit"; Radio = 18; Escalon = P; Ritmo = 200; MiraFondo = true; Vuelo = 36; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        int n = (int)Math.Round(h / P);
        var f = new string[n];
        for (int j = 0; j < n; j++)
        {
            var l = new char[18];
            for (int i = 0; i < 18; i++)
            {
                bool borde = i == 0 || i == 17 || j == 0 || j == n - 1, gota = (i > 3 && i < 7 && j > 2 && j < 14) || (i > 10 && i < 13 && j > 2 && j < 9);
                double u = i / 17.0, v = 1.12 - Math.Pow(Math.Max(0, u - .28) / .72, 1.25) * 1.05 - (u < .12 ? .25 : 0) - .15 * j / 90;
                l[i] = j == 0 && (i == 0 || i == 17) ? '.' : borde || (!gota && v <= (Trama[j % 4 * 4 + i % 4] + .5) / 16) ? 'k' : 'w';
            }
            f[j] = new string(l);
        }
        c.Mosaico(f, P, -18, 0, Color);
    }

    static string Color(char k) { return k == 'k' ? "#000000" : k == 'w' ? "#ffffff" : null; }

    static readonly string[][] Llamas =
    {
        new[] { "......k.....", ".....kk.....", ".....kwk....", "....kwwk....", "....kwwwk...", "...kwwwwk...", "...kwwwwwk..", "..kwwwwwwk..", "..kwwkwwwwk.", ".kwwkwkwwwk.", ".kwwwkwkwwk.", ".kwwkwkwwwk.", ".kwwwkwkwk..", "..kwwkwwwk..", "...kwwwkk...", "....kkk....." },
        new[] { ".....k......", ".....kk.....", "....kwk.....", "....kwwk....", "...kwwwk....", "...kwwwwk...", "..kwwwwwk...", "..kwwwwwwk..", ".kwwwkwwwk..", ".kwwkwkwwwk.", ".kwkwkwkwwk.", ".kwwkwkwwwk.", "..kwwkwkwk..", "..kwwwkwwk..", "...kkwwkk...", ".....kk....." }
    };

    public override void Fuego(Hoja c, double luz, double t)
    {
        c.Caja(-1, -8, 2, 8).Pinta(c.Oscuro && luz < .5 ? "#ffffff" : "#000000");
        if (luz < .5) return;
        c.Mosaico(Llamas[(int)(t * 5) % 2], P, -11, -39, Color);
        if ((int)(t * 2.5) % 2 == 0) return;
        for (int a = 0; a < 12; a++)
        {
            double x = Math.Round(Math.Cos(a / 12.0 * 2 * Math.PI) * 17) * 2, y = Math.Round(Math.Sin(a / 12.0 * 2 * Math.PI) * 17) * 2 - 24;
            if (y < 2) c.Caja(x, y, 2, 2).Pinta(c.Tinta);
        }
    }
}
