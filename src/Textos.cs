using System;
using System.Globalization;

namespace EnVela
{
    /// <summary>
    /// Idioma de la app: español si Windows está en español (o en otra lengua de España), y si no, inglés.
    /// Cada texto se escribe en los dos idiomas allí donde se usa: T("Salir", "Quit").
    /// </summary>
    public static class Textos
    {
        public static bool Es = EsEspanol(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

        public static bool EsEspanol(string idioma) { return Array.IndexOf(new[] { "es", "ca", "gl", "eu" }, idioma) >= 0; }

        public static string T(string es, string en) { return Es ? es : en; }

        /// <summary>Duración redondeada al minuto hacia arriba: "45 min", "2 h", "3 h 42 min", "2 días 5 h".</summary>
        public static string Duracion(TimeSpan t)
        {
            if (t.TotalMinutes >= Tiempos.Siempre) return "∞";
            if (t.TotalSeconds < 60) return Math.Max(0, (int)Math.Ceiling(t.TotalSeconds)) + " s";
            int min = (int)Math.Ceiling(t.TotalMinutes - 0.001);
            if (min < 60) return min + " min";
            if (min >= 48 * 60)
            {
                int h = (min + 59) / 60;
                return h / 24 + T(" días", " days") + (h % 24 == 0 ? "" : " " + h % 24 + " h");
            }
            return min / 60 + " h" + (min % 60 == 0 ? "" : " " + min % 60 + " min");
        }

        /// <summary>La hora como la escribe este Windows: 23:07 o 11:07 PM.</summary>
        public static string Hora(DateTime local) { return local.ToString("t", CultureInfo.CurrentCulture); }

        static bool Lejos(DateTime local) { return (local - DateTime.Now).TotalHours > 23.9; }

        static string Dia(DateTime local) { return local.ToString("dddd", new CultureInfo(Es ? "es-ES" : "en-US")); }

        /// <summary>La hora de fin, corta: "23:07", o "lun 23:07" si falta un día o más.</summary>
        public static string Cuando(DateTime utc)
        {
            DateTime l = utc.ToLocalTime();
            return (Lejos(l) ? Dia(l).Substring(0, 3) + " " : "") + Hora(l);
        }

        /// <summary>"hasta las 23:07", "hasta el lunes a la 1:07" o "until Monday 11:07 PM".</summary>
        public static string Hasta(DateTime utc)
        {
            if (utc == DateTime.MaxValue) return T("hasta que la apagues", "until you blow it out");
            DateTime l = utc.ToLocalTime();
            string h = Hora(l);
            bool una = h.StartsWith("1:") || h.StartsWith("01:");
            string dia = Lejos(l) ? Dia(l) : null;
            if (!Es) return "until " + (dia == null ? "" : dia + " ") + h;
            return "hasta " + (dia == null ? "" : "el " + dia + " a ") + (una ? "la " : "las ") + h;
        }
    }
}
