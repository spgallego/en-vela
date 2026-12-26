using System;

namespace EnVela.Velas
{
    /// <summary>Risografía: dos tintas que no casan del todo.</summary>
    sealed class Riso : Estilo
    {
        const string Rosa = "#ff5fb7", Azul = "#1e6ed7", Juntas = "#1e299a";    // Juntas: una tinta sobre la otra
        public Riso() { Es = "Risografía"; En = "Risograph"; Ritmo = 160; }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            c.Caja(-14.6, 1.6, 34, h - 1.6, 4, 0).Pinta(Azul, .95);
            c.Caja(-17, 0, 34, h, 4, 0).Pinta(Rosa).Dentro(delegate
            {
                c.Caja(-14.6, 1.6, 34, h - 1.6, 4, 0).Pinta(Hoja.Lineal(-17, 0, 19, 0, 0, Juntas, 0, .35, Juntas, .1, 1, Juntas, .95));
                c.Mueve(-14.6, 1.6).Linea(19.4, 1.6).Linea(19.4, 15).Comba(14, 26, 11, 13).Comba(7, 6, 3, 18).Comba(-1, 42, -5, 18).Comba(-9, 8, -14.6, 15).Cierra().Pinta(Juntas, .88);
            });
            c.Motea(.09, 21);
        }

        public override void Fuego(Hoja c, double luz, double t)
        {
            t = Math.Floor(t * 6) / 6;
            Mecha(c, Azul, 2.6);
            if (luz < .05) return;
            double s = Vence(t), k = Late(t) * luz;
            c.Gota(3, -5, 8.5, 38 * k, s * .6).Pinta(Rosa);
            c.Gota(0, -6, 14, 56 * k, s).Pinta("#ffe83d").Dentro(delegate { c.Gota(3, -5, 8.5, 38 * k, s * .6).Pinta("#ff562c"); });
            c.Motea(.08, 23);
        }
    }
}
