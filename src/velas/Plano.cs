using System;

namespace EnVela.Velas
{
    /// <summary>Un plano técnico: la cota dice cuánto queda.</summary>
    sealed class Plano : Estilo
    {
        const string Azul = "#1f57c8";
        public Plano() { Es = "Plano técnico"; En = "Blueprint"; Vuelo = 26; MiraFondo = DiceTiempo = true; }

        public override void Cuerpo(Hoja c, double h, double luz)
        {
            string k = c.Oscuro ? "#9cc4ff" : Azul;
            c.Caja(-17, 0, 34, h).Pinta(Azul).Dentro(delegate
            {
                for (double y = 0; y < h; y += 6) c.Mueve(-17, y).Linea(17, y).Traza("#ffffff", .5, .2);
                for (double x = -12; x < 17; x += 6) c.Mueve(x, 0).Linea(x, h).Traza("#ffffff", .5, .2);
            });
            c.Caja(-15.6, 1.4, 31.2, h - 2.8).Traza("#ffffff");
            if (h > 12) c.Mueve(0, 3).Linea(0, h - 3).Traza(new System.Drawing.SolidBrush(Hoja.Color("#ffffff", .9)), .8, 9, 2.5f, 2, 2.5f);
            c.Mueve(20, .5).Linea(37, .5).Salta(20, h - .5).Linea(37, h - .5).Salta(32, 2).Linea(32, h - 2).Traza(k, .9);
            c.Poli(32, .8, 29.6, 7.8, 34.4, 7.8).Pinta(k).Poli(32, h - .8, 29.6, h - 7.8, 34.4, h - 7.8).Pinta(k);
            c.Con(43, h / 2, -Math.PI / 2, 1, delegate { c.Letra(c.Tiempo, 0, 0, 11, k); });
        }

        public override void Fuego(Hoja c, double luz, double t)
        {
            string k = c.Oscuro ? "#cfe2ff" : Azul;
            c.Mueve(0, 0).Linea(0, -9).Traza(k, 1.6);
            if (luz < .05) return;
            double s = Vence(t), H = 50 * Late(t) * luz;
            c.Circulo(0, -20, 13).Salta(-24, -20).Linea(24, -20).Salta(0, -70).Linea(0, -12).Traza(new System.Drawing.SolidBrush(Hoja.Color(c.Oscuro ? "#9cc4ff" : Azul, .65)), .7, 4, 2.5f);
            c.Gota(0, -8, 11.5, H, s).Pinta(c.Oscuro ? Azul : "#ffffff", .85).Traza(k, 1.6);
            c.Gota(0, -10, 5.4, H * .5, s * .4).Traza("#ff7a1a", 1.4);
        }
    }
}
