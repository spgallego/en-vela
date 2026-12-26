using System;
using EnVela;

/// <summary>Círculo, cuadrado, triángulo.</summary>
sealed class Bauhaus : Estilo
{
    const double L = 34;
    static readonly string[] C = { "#d8321f", "#1d4f9f", "#f3ead7", "#f2b41b", "#141414" };
    public Bauhaus() { Es = "Bauhaus"; En = "Bauhaus"; MiraFondo = true; Vuelo = 20; }

    public override void Cuerpo(Hoja c, double h, double luz)
    {
        c.Caja(-17, 0, L, h).Dentro(delegate
        {
            for (int i = 0; i * L < h; i++)
                c.Con(0, i * L, 0, 1, delegate
                {
                    int m = i % 5;
                    c.Caja(-17, 0, L, L + .3).Pinta(new[] { C[0], C[2], C[1], C[3], C[2] }[m]);
                    if (m == 0) c.Mueve(17, 34).Linea(-17, 34).Arco(17, 34, 34, Math.PI, Math.PI * 1.5).Cierra().Pinta(C[4]).Mueve(17, 34).Linea(0, 34).Arco(17, 34, 17, Math.PI, Math.PI * 1.5).Cierra().Pinta(C[2]);
                    if (m == 1) c.Circulo(0, 17, 11).Pinta(C[3]).Mueve(0, 6).Arco(0, 17, 11, -Math.PI / 2, Math.PI / 2).Cierra().Pinta(C[0]);
                    if (m == 2) c.Poli(-17, 0, 17, 34, -17, 34).Pinta(C[2]).Poli(-17, 17, 0, 34, -17, 34).Pinta(C[4]);
                    if (m == 3) for (double x = -17; x < 17; x += 8.5) c.Caja(x, 0, 4.25, 34).Pinta(C[4]);
                    if (m == 4) c.Mueve(-17, 0).Linea(17, 0).Arco(-17, 0, 34, 0, Math.PI / 2).Cierra().Pinta(C[1]);
                });
        });
    }

    public override void Fuego(Hoja c, double luz, double t)
    {
        c.Caja(-1.5, -9, 3, 9).Pinta(c.Tinta);
        if (luz < .5) { c.Circulo(0, -31, 16).Traza(c.Tinta, 2.2); return; }
        c.Con(0, -31, .13 * Math.Sin(t * 1.6), (1 + .03 * Math.Sin(t * 3)) * luz, delegate
        {
            c.Circulo(0, 0, 19).Pinta("#f2b41b").Mueve(0, 19).Arco(0, 0, 19, Math.PI * .5, Math.PI * 1.5).Cierra().Pinta("#d8321f");
            c.Poli(-9, 8, 0, -30, 9, 8).Pinta("#f3ead7").Poli(0, 8, 0, -30, 9, 8).Pinta("#141414");
        });
    }
}
