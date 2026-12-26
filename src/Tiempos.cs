using System;

namespace EnVela
{
    /// <summary>
    /// Qué altura tiene la vela para cada duración. Hasta 12 h va por raíz cuadrada, para que los ratos
    /// cortos se elijan con precisión; a partir de ahí, a escalones cada vez más largos, hasta una semana.
    /// </summary>
    public static class Tiempos
    {
        const int Corto = 12 * 60;
        static readonly int[] Largos = { 18 * 60, 24 * 60, 36 * 60, 2 * 1440, 3 * 1440, 4 * 1440, 5 * 1440, 6 * 1440, 7 * 1440 };

        public const double AltoMin = 18, AltoCorto = 224, Escalon = 16;
        public const int Maximo = 7 * 1440;
        public const double AltoMax = AltoCorto + 9 * Escalon;

        public static double Alto(double min)
        {
            if (min <= Corto) return AltoMin + (AltoCorto - AltoMin) * Math.Sqrt(Math.Max(0, min / Corto));
            double antes = Corto;
            for (int i = 0; i < Largos.Length; antes = Largos[i++])
                if (min <= Largos[i]) return AltoCorto + Escalon * (i + (min - antes) / (Largos[i] - antes));
            return AltoMax;
        }

        /// <summary>La duración "redonda" más cercana a esa altura; 0 si la vela está casi a ras de suelo.</summary>
        public static int Minutos(double alto)
        {
            int i = (int)Math.Round((alto - AltoCorto) / Escalon);
            if (i > 0) return Largos[Math.Min(i, Largos.Length) - 1];
            double f = Math.Max(0, Math.Min(1, (alto - AltoMin) / (AltoCorto - AltoMin))), min = f * f * Corto;
            if (min < 5) return 0;
            int paso = min < 6 * 60 ? 15 : 30;
            return Math.Max(15, (int)Math.Round(min / paso) * paso);
        }

        /// <summary>El siguiente escalón hacia arriba (1) o hacia abajo (-1).</summary>
        public static int Vecino(double min, int sentido)
        {
            if (sentido > 0 && min >= Corto - 0.5) { foreach (int l in Largos) if (l > min + 0.5) return l; return Maximo; }
            if (sentido < 0 && min > Corto + 0.5) { for (int i = Largos.Length - 1; i >= 0; i--) if (Largos[i] < min - 0.5) return Largos[i]; return Corto; }
            int paso = min + sentido < 6 * 60 ? 15 : 30;
            double n = sentido > 0 ? Math.Floor(min / paso + 0.01) + 1 : Math.Ceiling(min / paso - 0.01) - 1;
            return (int)Math.Max(0, n * paso);
        }
    }
}
