using System;

namespace EnVela.Velas
{
    /// <summary>Dibujada sin levantar el boli.</summary>
    sealed class Trazo : Estilo
    {
        public Trazo() { Es = "Un solo trazo"; En = "One line"; MiraFondo = true; }

        // Un cerco muy suave del color contrario, por si el fondo no es liso
        static void Linea(Hoja c) { c.Traza(c.Oscuro ? "#1a1a1f" : "#ffffff", 5, .28).Traza(c.Tinta, 2.7); }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            double b = h - 1.4;
            c.Mueve(-44, b).Linea(-23, b).Comba(-17, b, -17, b - 6).Linea(-17, 7).Comba(-17, 0, -10, 0).Linea(-4, 0).Comba(0, 0, 0, -5)
                .Comba(0, 0, 4, 0).Linea(10, 0).Comba(17, 0, 17, 7).Linea(17, b - 6).Comba(17, b, 23, b).Linea(44, b);
            Linea(c);
        }

        public override void Fuego(Hoja c, double luz, double t)
        {
            c.Mueve(0, -4).Linea(0, -9); Linea(c);
            if (luz < .05) return;
            double s = Vence(t) * luz, H = 46 * Late(t) * luz, W = 11 * luz, y = -9;
            c.Mueve(0, y).Curva(-W * 1.5, y - H * .05, -W * 1.2, y - H * .5, s, y - H).Curva(W * 1.2 + s * .2, y - H * .55, W * 1.5, y - H * .05, 0, y).Cierra().Pinta("#ffc233");
            Linea(c);
        }
    }
}
