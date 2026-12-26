using System;
using System.Collections.Generic;

namespace EnVela.Velas
{
    /// <summary>Cubitos en isométrica.</summary>
    sealed class Voxel : Estilo
    {
        const double L = 7;
        static readonly string[] Cera = { "#ffe3b0", "#f3c987", "#d79f5c" }, Gotas = { "#ffffff", "#f3ead9", "#dccfb8" }, Mecha_ = { "#5a4040", "#3c2a2c", "#2a1c1f" };
        static readonly int[] Cae = { 2, 4, 1, 3, 1, 2, 5, 1, 3 };
        public Voxel() { Es = "Vóxel"; En = "Voxel"; Radio = 19; Resplandor = .35; Ritmo = 160; }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            c.Caja(-40, -14, 80, h + 14).Dentro(delegate
            {
                for (int j = (int)Math.Ceiling(h / L); j >= 0; j--)
                    for (int x = 0; x < 3; x++)
                        for (int y = 0; y < 3; y++)
                            if (x == 2 || y == 2 || j == 0) Cubo(c, L, x - 1, y - 1, -j, j < Cae[x * 3 + y] ? Gotas : Cera, 7);
            });
        }

        static void Cubo(Hoja c, double s, double x, double y, double z, string[] k, double baja)
        {
            double w = s * .866, h = s * .5, X = (x - y) * w, Y = (x + y) * h - z * s + baja;
            c.Poli(X, Y - h, X + w, Y, X, Y + h, X - w, Y).Pinta(k[0]).Traza("#3c1400", .45, .13);
            c.Poli(X - w, Y, X, Y + h, X, Y + h + s, X - w, Y + s).Pinta(k[1]).Traza("#3c1400", .45, .13);
            c.Poli(X + w, Y, X, Y + h, X, Y + h + s, X + w, Y + s).Pinta(k[2]).Traza("#3c1400", .45, .13);
        }

        public override void Fuego(Hoja c, double luz, double t)
        {
            Cubo(c, L * .6, 0, 0, 1.5, Mecha_, -1);
            if (luz < .3) return;
            int f = (int)Math.Floor(t * 6) % 4;
            var q = new List<int[]> { new[] { 0, 0, 0 }, new[] { 1, 0, 0 }, new[] { 0, 1, 0 }, new[] { -1, 0, 0 }, new[] { 0, -1, 0 }, new[] { 0, 0, 1 }, new[] { 1, 0, 1 }, new[] { 0, 1, 1 },
                new[] { -1, 0, 1 }, new[] { 0, -1, 1 }, new[] { 0, 0, 2 }, f % 2 == 1 ? new[] { 1, 0, 2 } : new[] { 0, 1, 2 }, new[] { 0, 0, 3 }, new[] { f == 1 ? 1 : 0, 0, 4 } };
            if (f == 3) q.Add(new[] { 0, 0, 5 });
            q.Sort((a, b) => a[2] != b[2] ? a[2] - b[2] : a[0] + a[1] - b[0] - b[1]);     // de atrás adelante
            foreach (var v in q)
                if (v[2] <= luz * 5.5)
                    Cubo(c, L, v[0], v[1], v[2] + 1.9, v[2] < 1 ? new[] { "#fff2b0", "#ffd95a", "#ffb52e" } : v[2] < 3 ? new[] { "#ffd15a", "#ffab2e", "#f58220" } : new[] { "#ff9a3c", "#f3701f", "#d94f12" }, 0);
        }
    }
}
