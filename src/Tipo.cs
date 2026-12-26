namespace EnVela
{
    public enum Relieve { Lisa, Panal, Trenza }

    /// <summary>De qué está hecha: cera dibujada por Pincel, una pieza modelada (carpeta arte), un tubo de neón o píxeles gordos.</summary>
    public enum Hechura { Cera, Pieza, Neon, Pixel }

    /// <summary>Una vela del muestrario.</summary>
    public sealed class Tipo
    {
        public int Id;                  // se guarda en los ajustes: no cambiarlo ni reutilizarlo
        public string Es, En;
        public Hechura Hechura;
        /// <summary>Media anchura de lo que se consume, y de lo que lo sujeta (0 si está de pie sobre la barra).</summary>
        public double Radio = 23, Base;
        /// <summary>A qué altura sobre la barra de tareas empieza a contar el tiempo.</summary>
        public double Alza = 3.2;

        // Cera dibujada
        public double R, G, B;                               // color, en luz lineal
        public double Paso = 1, LuzG = 0.44, LuzB = 0.085;   // cuánta luz deja pasar y de qué color sale (el rojo es 1)
        public double Satin = 1;
        public Relieve Relieve;

        // Pieza modelada
        public string Arte;
        public double Pisa;             // media anchura de su sombra en el suelo
        public bool Mecha;              // arde como una mecha de pólvora: chispas en vez de llama

        public string Nombre { get { return Textos.T(Es, En); } }

        /// <summary>En el orden de la estantería.</summary>
        public static readonly Tipo[] Todos =
        {
            new Tipo { Id = 0, Es = "Clásica", En = "Classic", R = 0.93, G = 0.862, B = 0.735 },
            new Tipo { Id = 4, Es = "Granate", En = "Garnet", R = 0.33, G = 0.018, B = 0.03, LuzG = 0.06, LuzB = 0.02, Paso = 0.42, Satin = 0.55 },
            new Tipo { Id = 2, Es = "Miel", En = "Honey", Radio = 21, R = 0.86, G = 0.47, B = 0.085, LuzG = 0.40, LuzB = 0.03, Satin = 0.7, Relieve = Relieve.Panal },
            new Tipo { Id = 3, Es = "Torneada", En = "Twist", Radio = 18, R = 0.44, G = 0.57, B = 0.52, LuzG = 0.72, LuzB = 0.42, Paso = 0.42, Satin = 0.9, Relieve = Relieve.Trenza },
            new Tipo { Id = 6, Es = "Burbujas", En = "Bubbles", Hechura = Hechura.Pieza, Arte = "burbujas", Radio = 23, Pisa = 20 },
            new Tipo { Id = 7, Es = "Columna", En = "Column", Hechura = Hechura.Pieza, Arte = "columna", Radio = 27, Base = 27, Alza = 25, Pisa = 27 },
            new Tipo { Id = 8, Es = "Palmatoria", En = "Chamberstick", Hechura = Hechura.Pieza, Arte = "palmatoria", Radio = 13, Base = 56, Alza = 26, Pisa = 30 },
            new Tipo { Id = 9, Es = "Botella", En = "Bottle", Hechura = Hechura.Pieza, Arte = "botella", Radio = 12, Base = 34, Alza = 120, Pisa = 32 },
            new Tipo { Id = 10, Es = "Cumpleaños", En = "Birthday", Hechura = Hechura.Pieza, Arte = "cumple", Radio = 10, Base = 33, Alza = 61, Pisa = 23 },
            new Tipo { Id = 11, Es = "Dinamita", En = "Dynamite", Hechura = Hechura.Pieza, Arte = "dinamita", Radio = 6, Base = 25, Alza = 72, Pisa = 23, Mecha = true },
            new Tipo { Id = 12, Es = "Neón", En = "Neon", Hechura = Hechura.Neon, Radio = 18 },
            new Tipo { Id = 13, Es = "8 bits", En = "8-bit", Hechura = Hechura.Pixel, Radio = 22, Alza = 0 }
        };

        public static Tipo De(int id)
        {
            foreach (Tipo t in Todos) if (t.Id == id) return t;
            return Todos[0];
        }
    }
}
