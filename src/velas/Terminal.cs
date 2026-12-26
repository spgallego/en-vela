using System;

namespace EnVela.Velas
{
    /// <summary>Hecha de caracteres.</summary>
    sealed class Terminal : Estilo
    {
        const double A = 5.6, Fila = 8.6;
        public Terminal() { Es = "Terminal"; En = "Terminal"; Escalon = Fila; Ritmo = 166; MiraFondo = true; }

        static string Verde(Hoja c) { return c.Oscuro ? "#4dff9a" : "#0b7d43"; }

        static void Escribe(Hoja c, string s, double y, string k)
        {
            for (int i = 0; i < s.Length; i++)
                if (s[i] != ' ') c.Letra(s[i].ToString(), (i - (s.Length - 1) / 2.0) * A, y - .7, 10.2, k, "Consolas");
        }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            Func<double> a = Azar(9);
            int n = Math.Max(2, (int)Math.Round(h / Fila));
            string v = Verde(c);
            Escribe(c, ".-----.", Fila / 2, v);
            for (int j = 1; j < n; j++)
            {
                char[] s = ((j == 1 ? "o  " : j == 2 ? "| :" : j == 3 ? "` :" : " .:") + (j % 2 == 1 ? "%#" : "#%")).ToCharArray();
                if (a() > .9) s[(int)(a() * 3)] = '\'';
                Escribe(c, j == n - 1 ? "|_____|" : "|" + new string(s) + "|", Fila * (j + .5), v);
            }
        }

        static readonly string[][] Llamas =
        {
            new[] { "  .  ", " /(  ", "( )) ", "(( ))", " \\*/ " }, new[] { "   . ", "  )\\ ", " (( )", "(( ))", " \\*/ " }, new[] { "  '  ", " (\\  ", " ))( ", "(( ))", " \\*/ " }
        };

        public override void Fuego(Hoja c, double luz, double t)
        {
            Escribe(c, "|", -Fila * .45, Verde(c));
            string[] m = Llamas[(int)Math.Floor(t * 6) % 3];
            for (int i = 0; i < 5; i++)
                if (4 - i < luz * 5 - .3)
                    Escribe(c, m[i], -Fila * (5.9 - i) + 2, i < 2 ? "#ff6b1a" : i < 4 ? (c.Oscuro ? "#ffb02e" : "#e07a00") : c.Oscuro ? "#fff3b0" : "#c25a00");
        }

        public override void Humo(Hoja c, double s)
        {
            string k = c.Oscuro ? "#aab4ae" : "#5a645e";
            for (int i = 0; i < 9 && i < s * 9; i++) c.Letra(i % 2 == 0 ? ")" : "(", 2 + (i + (int)(s * 4)) % 2 * 2, -Fila * (1.6 + i), 9.4, k, "Consolas", true, .7 * Math.Max(0, 1 - s / 2));
        }
    }
}
