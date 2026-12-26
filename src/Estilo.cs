using System;

namespace EnVela
{
    /// <summary>
    /// Una vela dibujada, o cualquier otra cosa que se pueda gastar de arriba abajo. Cada archivo de la carpeta velas es
    /// una; las que se hagan a medida van en velas\mias, y salen solas en la configuración. Cómo se hace: AGENTS.md.
    /// </summary>
    public abstract class Estilo
    {
        /// <summary>Su nombre en español y en inglés.</summary>
        public string Es = "", En = "";
        /// <summary>Media anchura de lo que se consume.</summary>
        public double Radio = 17;
        /// <summary>Lo que hay debajo y no se consume: media anchura y altura. Se dibuja en Cuerpo, por debajo de h.</summary>
        public double Base, Alza;
        /// <summary>Si la altura va a saltos (una fila de letras, un píxel gordo), cuánto mide cada uno.</summary>
        public double Escalon;
        /// <summary>Media anchura del fuego, para poner el rótulo del tiempo donde no lo pise.</summary>
        public double Vuelo = 14;
        /// <summary>Cuánta luz cálida echa sobre el escritorio, de 0 a 1.</summary>
        public double Resplandor;
        /// <summary>Milisegundos entre fotogramas del fuego. Cuantos más, menos gasta.</summary>
        public int Ritmo = 66;
        /// <summary>Si usa c.Tinta o c.Oscuro, para que la app mire qué hay detrás.</summary>
        public bool MiraFondo;
        /// <summary>Si usa c.Tiempo.</summary>
        public bool DiceTiempo;

        /// <summary>Lo quieto: de y = 0 a y = h. Solo se llama si cambia la altura o la luz.</summary>
        /// <param name="luz">0 apagada, 1 encendida.</param>
        public abstract void Cuerpo(Hoja c, double h, double luz);

        /// <summary>Lo que se mueve: mecha y fuego, de y = -84 a y = 12 y de x = -62 a x = 62. Se llama en cada fotograma.</summary>
        /// <param name="luz">Tamaño del fuego: 0 apagada (solo la mecha), 1 entero.</param>
        /// <param name="t">Segundos.</param>
        public abstract void Fuego(Hoja c, double luz, double t);

        /// <summary>El hilo de humo al apagarse. s, segundos desde entonces (dura 2).</summary>
        public virtual void Humo(Hoja c, double s)
        {
            c.Mueve(1, -10);
            for (double z = 3; z < Math.Min(96, s * 52); z += 3) c.Linea(1 + 5 * Math.Sin(z * .085 - s * 1.7) * z / 60, -10 - z);
            c.Traza(c.Oscuro ? "#dcdce6" : "#5a5a64", 2.2, .5 * Math.Max(0, 1 - s / 2));
        }

        // ---- Ayudas ------------------------------------------------------------------

        /// <summary>Hacia dónde se vence la punta de la llama, en unidades.</summary>
        protected static double Vence(double t) { return 3 * Math.Sin(t * 1.9) + 1.5 * Math.Sin(t * 4.3 + 1); }
        /// <summary>Cuánto se estira la llama: alrededor de 1.</summary>
        protected static double Late(double t) { return 1 + .05 * Math.Sin(t * 3.1) + .03 * Math.Sin(t * 7.7); }
        protected static void Mecha(Hoja c, string color, double ancho = 2, double alto = 9)
        {
            c.Mueve(0, 1).Comba(.4, -alto * .5, 1.4, -alto).Traza(color, ancho);
        }
        /// <summary>La llama de las velas de cera, con su mecha. La mecha nace en (x, y).</summary>
        protected static void LlamaDeCera(Hoja c, double luz, double t, double x = 0, double y = 0, double tamano = 1)
        {
            double s = c.S * tamano;
            int w = (int)(Pincel.AnchoLlama * s), h = (int)(Pincel.AltoLlama * s);
            var px = new int[w * h];
            Pincel.Llama(px, w, h, s, t, luz, -1);
            using (System.Drawing.Bitmap b = Aspecto.Imagen(px, w, h))
                c.G.DrawImage(b, (float)(x - Pincel.AnchoLlama * tamano / 2), (float)(y + (Pincel.PieLlama - Pincel.AltoLlama) * tamano), (float)(w / c.S), (float)(h / c.S));
        }
        /// <summary>Un azar que siempre sale igual con la misma semilla. Cada llamada da un número de 0 a 1.</summary>
        protected static Func<double> Azar(int semilla)
        {
            uint s = (uint)semilla;
            return delegate
            {
                s += 0x6D2B79F5; uint t = (s ^ (s >> 15)) * (1 | s);
                t = t + (t ^ (t >> 7)) * (61 | t) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            };
        }
        /// <summary>Un pulso que tiembla: de -j a j.</summary>
        protected static double Tiembla(Func<double> a, double j) { return (a() - .5) * 2 * j; }
    }
}
