using System;

namespace EnVela
{
    /// <summary>
    /// Qué altura tiene la vela para cada duración. Hasta 12 h va por raíz cuadrada, para que los ratos cortos se
    /// elijan con precisión. Arriba del todo no hay hora: hasta que se apague. Lo que queda en medio (24 h, 3 días...)
    /// no se elige estirando, sino pidiéndolo: Control.ps1 encender 3d.
    /// </summary>
    public static class Tiempos
    {
        const int Corto = 12 * 60;
        /// <summary>Los minutos de "hasta que la apagues".</summary>
        public const int Siempre = 1000000;
        /// <summary>Lo más que se puede pedir con hora.</summary>
        public const int Maximo = 7 * 1440;

        public const double AltoMin = 18, AltoCorto = 224, AltoMax = 252;

        static readonly int[] Paradas =
        {
            0, 5, 10, 15, 30, 45, 60, 75, 90, 105, 120, 135, 150, 165, 180, 210, 240, 270, 300, 330, 360, 420, 480, 540, 600, 660, 720, Siempre
        };

        public static double Alto(double min)
        {
            if (min <= Corto) return AltoMin + (AltoCorto - AltoMin) * Math.Sqrt(Math.Max(0, min / Corto));
            return Math.Min(AltoMax, AltoCorto + (AltoMax - AltoCorto) * (min - Corto) / (1440 - Corto));   // de un día en adelante, entera
        }

        /// <summary>La parada más cercana a esa altura; 0 si la vela está casi a ras de suelo.</summary>
        public static int Minutos(double alto)
        {
            int mejor = 0;
            foreach (int p in Paradas) if (Math.Abs(Alto(p) - alto) < Math.Abs(Alto(mejor) - alto)) mejor = p;
            return mejor;
        }

        /// <summary>La siguiente parada hacia arriba (1) o hacia abajo (-1).</summary>
        public static int Vecino(double min, int sentido)
        {
            if (sentido > 0) { foreach (int p in Paradas) if (p > min + 0.5) return p; return Siempre; }
            for (int i = Paradas.Length - 1; i >= 0; i--) if (Paradas[i] < min - 0.5) return Paradas[i];
            return 0;
        }
    }
}
