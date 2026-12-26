using System;

namespace EnVela
{
    /// <summary>
    /// Dibuja la vela píxel a píxel, como un pequeño sombreador: cera que deja pasar la luz de la llama,
    /// y una llama con su zona azul, su centro casi blanco y el borde ámbar difuminado.
    ///
    /// Todo escribe en matrices BGRA con alfa premultiplicado. "s" son píxeles por unidad (1,25 al 125 %).
    /// </summary>
    public static class Pincel
    {
        public const double Radio = 23;             // media anchura de la vela más gruesa
        public const double Margen = 40;            // aire a los lados, para la sombra
        public const double AnchoLlama = 48, AltoLlama = 128, PieLlama = 12;
        public const double LadoLuz = 360;

        const double Boca = 4.6;                    // la cara de arriba se ve un poco desde encima
        const double Base = 2.4;

        static readonly byte[] srgb = TablaSrgb();

        static byte[] TablaSrgb()
        {
            var t = new byte[4097];
            for (int i = 0; i < t.Length; i++)
            {
                double c = i / 4096.0;
                t[i] = (byte)Math.Round(255 * (c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055));
            }
            return t;
        }

        static double Sat(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
        static double Suave(double a, double b, double v) { v = Sat((v - a) / (b - a)); return v * v * (3 - 2 * v); }
        static double Mezcla(double a, double b, double k) { return a + (b - a) * k; }

        /// <summary>De luz lineal a sRGB, comprimiendo los brillos en vez de cortarlos.</summary>
        static int Tono(double c)
        {
            if (c <= 0) return 0;
            double c2 = c * c, c4 = c2 * c2;
            return srgb[(int)(4096 * Math.Min(1, c / Math.Sqrt(Math.Sqrt(1 + c4 * 0.92))))];
        }

        static int Pixel(int r, int g, int b, double a)
        {
            int A = (int)(255 * a + 0.5);
            return A << 24 | (int)(r * a + 0.5) << 16 | (int)(g * a + 0.5) << 8 | (int)(b * a + 0.5);
        }

        // ---- La cera -----------------------------------------------------------------

        /// <param name="alto">Altura de la cera, en unidades.</param>
        /// <param name="luz">De 0 (apagada) a 1 (encendida).</param>
        /// <param name="sombra">Alcance de la sombra del pie; menos de 1 para juntar varias velas.</param>
        public static void Cera(int[] px, int w, int h, double s, double alto, double luz, Tipo t, double sombra = 1)
        {
            Array.Clear(px, 0, px.Length);
            double cx = w / 2.0, R = t.Radio * s, esbelta = Math.Sqrt(t.Radio / Radio), boca = Boca * s * esbelta, pie = Base * s * esbelta;
            double suelo = h - pie - 1, cima = suelo - alto * s;
            // Cuánto se aparta su color del marfil, para teñir también el labio y el charco
            double tr = t.R / 0.93, tg = t.G / 0.862, tb = t.B / 0.735;

            // Lo que solo depende de la altura
            var cerca = new double[h]; var lejos = new double[h]; var apoyo = new double[h];
            for (int y = 0; y < h; y++)
            {
                double d = Math.Max(0, (y - cima) / s);
                cerca[y] = t.Paso * luz * (0.80 * Math.Exp(-d / 12) + 0.66 * Math.Exp(-d / 40));
                lejos[y] = t.Paso * luz * 0.20 * Math.Exp(-d / 120);
                apoyo[y] = 1 - 0.42 * Math.Exp(-Math.Max(0, suelo - y) / (7 * s)) - 0.05 * Sat(d / 240);
            }

            for (int x = Math.Max(0, (int)(cx - R) - 1); x < Math.Min(w, cx + R + 1); x++)
            {
                double dx = x + 0.5 - cx, u = Math.Max(-1, Math.Min(1, dx / R)), au = Math.Abs(u);
                double ladoCub = Sat(R - Math.Abs(dx) + 0.5), nz = Math.Sqrt(Math.Max(0, 1 - u * u));
                double paso = 0.60 + 0.40 * nz;             // el centro de la cera deja ver más luz que el canto
                double canto = 0.35 * Suave(0.80, 1, au);   // y el canto se enciende justo en el borde
                double yLabio = cima + boca * nz, yPie = suelo + pie * nz, giro = Math.Asin(u);
                double clave, brillo;
                Iluminar(u, nz, out clave, out brillo);

                for (int y = Math.Max(0, (int)(cima - boca) - 1); y < h; y++)
                {
                    double yy = y + 0.5;
                    double lado = Sat(yy - yLabio + 0.5);   // 0 en la cara de arriba, 1 en el costado
                    double cub = ladoCub * Sat(yPie - yy + 0.5) * Sat(yy - (cima - boca * nz) + 0.5);
                    if (cub <= 0) continue;

                    double talla = 1;
                    if (t.Relieve != Relieve.Lisa && lado > 0)
                    {
                        double ladea, sube;
                        double hueco = t.Relieve == Relieve.Panal ? Panal(giro * t.Radio, (suelo - yy) / s, out ladea, out sube)
                            : Trenza(giro, (suelo - yy) / s, out ladea, out sube);
                        double un = Math.Max(-0.98, Math.Min(0.98, u + ladea * nz));
                        Iluminar(un, Math.Sqrt(1 - un * un), out clave, out brillo);
                        clave += sube;
                        talla = 1 - hueco;
                        if (t.Relieve == Relieve.Trenza && au > 0.8)   // la silueta también se ondula
                        {
                            double q = Cordon(dx > 0 ? Math.PI / 2 : -Math.PI / 2, (suelo - yy) / s);
                            cub *= Sat(R * (1 - 0.24 * q * q) - Math.Abs(dx) + 0.5);
                            if (cub <= 0) continue;
                        }
                    }

                    double e = cerca[y] * paso * (0.55 + 0.45 * talla), l = lejos[y] * talla;
                    double k = clave * apoyo[y] * (1 - 0.24 * luz) * talla, sat = brillo * t.Satin * apoyo[y] * talla;
                    double labio = Math.Exp(-Math.Pow((yy - yLabio) / (1.15 * s), 2)) * (0.10 + 0.38 * luz);
                    double r = t.R * k + sat + e + l + labio * Mezcla(1, tr, 0.6) + canto * e;
                    double g = t.G * k + sat + e * t.LuzG + l * (t.LuzG + 0.02) + labio * 0.74 * Mezcla(1, tg, 0.6) + canto * e * t.LuzG * 0.77;
                    double b = t.B * k + sat * 0.95 + (e + l) * t.LuzB + labio * 0.42 * Mezcla(1, tb, 0.6) + canto * e * t.LuzB * 0.6;

                    if (lado < 1)
                    {
                        double v = (yy - cima) / boca, ro = Math.Sqrt(u * u + v * v);
                        double borde = Suave(0.74, 0.90, ro), charco = 1 - borde, nucleo = Math.Exp(-ro * ro / 0.16) * charco;
                        // Apagada: mate y apenas cóncava. Encendida: un charco que refleja la llama.
                        double f = 1.02 + 0.08 * v - 0.13 * charco * (1 - Sat(ro));
                        double lr = (1.10 + 0.30 * borde) * Mezcla(1, tr, 0.8) + 0.9 * nucleo * Mezcla(1, tr, 0.35);
                        double lg = (0.56 + 0.13 * borde) * Mezcla(1, tg, 0.8) + 0.80 * nucleo * Mezcla(1, tg, 0.45);
                        double lb = (0.17 + 0.02 * borde) * Mezcla(1, tb, 0.8) + 0.52 * nucleo * Mezcla(1, tb, 0.55);
                        r = Mezcla(Mezcla(t.R * f, lr, luz * 0.92), r, lado);
                        g = Mezcla(Mezcla(t.G * f, lg, luz * 0.92), g, lado);
                        b = Mezcla(Mezcla(t.B * f, lb, luz * 0.92), b, lado);
                    }
                    px[y * w + x] = Pixel(Tono(r), Tono(g), Tono(b), cub);
                }
            }

            Sombra(px, w, h, s, t.Radio, sombra);
        }

        /// <summary>Sombra de contacto, muy corta: basta para que pese. R es la media anchura de lo que apoya.</summary>
        public static void Sombra(int[] px, int w, int h, double s, double R, double alcance)
        {
            for (int x = 0; x < w; x++)
            {
                double fuera = Math.Max(0, Math.Abs(x + 0.5 - w / 2.0) / s - R) / alcance;
                for (int y = Math.Max(0, h - (int)(9 * s)); y < h; y++)
                {
                    double sube = Math.Max(0, h - 1 - y) / s;
                    double a = 0.34 * Math.Exp(-fuera / 9) * Math.Exp(-sube * sube / 7) * Suave(38, 20, fuera);
                    int p = px[y * w + x], pa = (int)((uint)p >> 24);
                    if (pa == 255 || a < 0.004) continue;
                    int suma = pa + (int)((255 - pa) * a + 0.5);
                    px[y * w + x] = suma << 24 | (p & 0xFFFFFF);
                }
            }
        }

        /// <summary>Luz grande y blanda desde arriba a la izquierda, con un reflejo satinado y rebote a la derecha.</summary>
        static void Iluminar(double u, double nz, out double clave, out double brillo)
        {
            clave = 0.34 + 0.84 * Sat((-0.62 * u + 0.74 * nz + 0.42) / 1.34) + 0.08 * Suave(0.55, 1, u);
            brillo = 0.085 * Math.Exp(-Math.Pow((u + 0.46) / 0.17, 2)) + 0.03 * Math.Exp(-Math.Pow((u + 0.38) / 0.42, 2));
        }

        // Los relieves devuelven cuánto oscurece el hueco (de 0 a 0,5) y hacia dónde se inclina la superficie.

        /// <summary>Lámina de cera de abeja: celdas hexagonales un poco hundidas.</summary>
        static double Panal(double a, double y, out double ladea, out double sube)
        {
            const double Celda = 6.2, Alta = 1.7320508;
            a = a / Celda + 100; y = y / Celda + 100;
            double ax = a % 1 - 0.5, ay = y % Alta - Alta / 2, bx = (a + 0.5) % 1 - 0.5, by = (y + Alta / 2) % Alta - Alta / 2;
            if (bx * bx + by * by < ax * ax + ay * ay) { ax = bx; ay = by; }
            double d = 0.5 - Math.Max(Math.Abs(ax), Math.Abs(ax) * 0.5 + Math.Abs(ay) * 0.8660254);   // distancia al borde de la celda
            double pared = Suave(0.20, 0.06, d);
            ladea = -0.55 * ax * (1 - pared);
            sube = 0.30 * ay * (1 - pared) + 0.10 * pared;
            return 0.20 * (1 - pared);
        }

        /// <summary>En qué punto del cordón cae: 0 en el lomo, ±0,5 en los surcos.</summary>
        static double Cordon(double giro, double y)
        {
            double f = giro * 5 / (2 * Math.PI) + y / 30 + 100;
            return f - Math.Floor(f) - 0.5;
        }

        /// <summary>Torneada: cordones redondos que suben girando.</summary>
        static double Trenza(double giro, double y, out double ladea, out double sube)
        {
            double q = Cordon(giro, y);
            ladea = 0.95 * q;
            sube = -0.22 * q;
            return 0.5 * Suave(0.26, 0.5, Math.Abs(q));
        }

        // ---- La llama ----------------------------------------------------------------

        /// <param name="t">Segundos, para el movimiento.</param>
        /// <param name="viva">Tamaño de la llama: 0 apagada, 1 entera (puede pasarse un poco al nacer).</param>
        /// <param name="humo">Segundos desde que se apagó, o negativo si no hay humo.</param>
        public static void Fuego(int[] px, int w, int h, double s, double t, double viva, double humo, Tipo tipo)
        {
            if (tipo.Hechura == Hechura.Neon) LlamaNeon(px, w, h, s, t, viva);
            else if (tipo.Hechura == Hechura.Pixel) LlamaGorda(px, w, h, s, t, viva, humo);
            else
            {
                Llama(px, w, h, s, t, tipo.Mecha ? 0 : viva, humo, !tipo.Mecha);
                if (tipo.Mecha && viva > 0.02) Chispas(px, w, h, s, t, viva);
            }
        }

        /// <summary>Lo ancho que hace falta para que quepa su fuego.</summary>
        public static double AnchoFuego(Tipo t) { return t.Mecha ? 92 : AnchoLlama; }

        public static void Llama(int[] px, int w, int h, double s, double t, double viva, double humo, bool mecha = true)
        {
            Array.Clear(px, 0, px.Length);
            if (viva > 1.15) viva = 1.15;
            double cx = w / 2.0, y0 = h - PieLlama * s;
            double late = 1 + 0.028 * Math.Sin(t * 2.3) + 0.020 * Math.Sin(t * 5.9 + 1.3) + 0.010 * Math.Sin(t * 11.7);
            double F = 64 * viva * late, W = 9.2 * Math.Sqrt(Math.Max(0, viva)) * (2 - late);
            double vaiven = 1.5 * Math.Sin(t * 1.27) + 1.0 * Math.Sin(t * 2.91 + 0.7);
            double encendida = Sat(viva * 1.5);

            for (int y = 0; y < h; y++)
            {
                double Y = (y0 - y - 0.5) / s;                       // altura sobre la cera
                double q = (Y - 3.4) / Math.Max(F, 0.01);            // 0 en la base de la llama, 1 en la punta
                bool hayLlama = viva > 0.02 && q > 0 && q < 1.02;
                double ancho = 0, eje = 0, cuerpoBajo = 0, punta = 0;
                if (hayLlama)
                {
                    double qq = Math.Min(q, 0.9999);
                    ancho = W * 2.86 * Math.Pow(qq, 0.52) * Math.Pow(1 - qq, 1.10) + 0.25;
                    eje = Math.Pow(qq, 1.7) * (vaiven + 0.9 * Math.Sin(t * 6.1 - qq * 4.5) * qq);
                    cuerpoBajo = Suave(0.03, 0.34, qq);
                    punta = Suave(1.0, 0.80, qq);
                }
                double xMecha = 1.5 * Math.Sin(Y * 0.16) * Suave(0, 6, Y);

                // Solo la franja donde puede haber algo
                double izq = 4, der = 4;
                if (hayLlama) { izq = Math.Max(izq, ancho * 1.5 - eje); der = Math.Max(der, ancho * 1.5 + eje); }
                if (humo >= 0) { izq = Math.Max(izq, 24); der = Math.Max(der, 24); }
                else if (!hayLlama && (Y > 11 || !mecha)) continue;
                int xa = Math.Max(0, (int)(cx - izq * s) - 1), xb = Math.Min(w, (int)(cx + der * s) + 2);

                for (int x = xa; x < xb; x++)
                {
                    double X = (x + 0.5 - cx) / s;
                    double r = 0, g = 0, b = 0, a = 0;               // premultiplicado, de 0 a 1

                    // Humo, por detrás
                    if (humo >= 0 && Y > 9)
                    {
                        double sube = humo * 46, z = Y - 9;
                        if (z < sube)
                        {
                            double xh = Suave(0, 40, z) * (5.0 * Math.Sin(z * 0.085 - humo * 1.7) + 2.2 * Math.Sin(z * 0.19 + humo * 2.3));
                            double gr = 0.9 + z * 0.040;
                            double k = 0.34 * Math.Exp(-Math.Pow((X - xh - 1.2) / gr, 2)) / (0.75 + z * 0.018)
                                * Suave(0, 14, sube - z) * Suave(2.1, 0.4, humo) * Suave(116, 70, Y);
                            r = g = b = 0.70 * k; a = k;
                        }
                    }

                    // Mecha
                    if (mecha && Y > -2 && Y < 11)
                    {
                        double k = Sat((1.05 - Math.Abs(X - xMecha)) * s + 0.5) * Sat((9.6 - Y) * s + 0.5) * Suave(-2, 0, Y);
                        double brasa = Suave(6.8, 9.4, Y) * encendida;
                        double tono = 0.13 + 0.05 * Sat(0.5 - (X - xMecha));
                        r = Mezcla(r, Mezcla(tono * 1.1, 1.0, brasa), k); g = Mezcla(g, Mezcla(tono * 0.95, 0.42, brasa), k);
                        b = Mezcla(b, Mezcla(tono * 0.90, 0.10, brasa), k); a = Mezcla(a, 1, k);
                    }

                    if (hayLlama)
                    {
                        double d = Math.Abs(X - eje) / ancho;
                        if (d < 1.5)
                        {
                            double fuera = Suave(1.30, 0.62, d);                       // velo exterior, sin borde duro
                            double dentro = Suave(1.02, 0.18, d);                      // cuerpo luminoso
                            double calor = dentro * Mezcla(1, 0.62, Suave(0.45, 1, q));
                            double blanco = Suave(0.35, 1, calor) * Suave(0.06, 0.34, q) * Suave(0.98, 0.52, q);

                            double fr = 1.0;
                            double fg = Mezcla(Mezcla(0.47, 0.76, calor), 0.955, blanco);
                            double fb = Mezcla(Mezcla(0.08, 0.30, calor), 0.80, blanco);
                            double fa = fuera * Mezcla(0.62, 1, dentro) * punta * Mezcla(0.30 + 0.10 * d, 1, cuerpoBajo);

                            // La copa azul de la base
                            double azul = Suave(0.30, 0.02, q) * Suave(0.25, 0.95, d) * Suave(1.35, 0.95, d);
                            azul *= 0.8;
                            fr = Mezcla(fr, 0.30, azul); fg = Mezcla(fg, 0.56, azul); fb = Mezcla(fb, 1.0, azul);
                            fa = Math.Max(fa, 0.30 * azul) * Suave(0, 0.05, q);

                            r = fr * fa + r * (1 - fa); g = fg * fa + g * (1 - fa); b = fb * fa + b * (1 - fa); a = fa + a * (1 - fa);
                        }
                    }
                    if (a > 0.003)
                        px[y * w + x] = (int)(255 * a + 0.5) << 24 | (int)(255 * Math.Min(r, a) + 0.5) << 16
                            | (int)(255 * Math.Min(g, a) + 0.5) << 8 | (int)(255 * Math.Min(b, a) + 0.5);
                }
            }
        }

        // ---- Chispas -----------------------------------------------------------------

        static double Azar(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216.0; }

        /// <summary>Un punto de luz blando.</summary>
        static void Punto(int[] px, int w, int h, double x, double y, double radio, double a, double verde, double azul)
        {
            int x0 = Math.Max(0, (int)(x - radio * 2.2)), x1 = Math.Min(w - 1, (int)(x + radio * 2.2)), y0 = Math.Max(0, (int)(y - radio * 2.2)), y1 = Math.Min(h - 1, (int)(y + radio * 2.2));
            for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    double dx = (i + 0.5 - x) / radio, dy = (j + 0.5 - y) / radio, k = a * Math.Exp(-(dx * dx + dy * dy));
                    if (k > 0.01) px[j * w + i] = Figura.Sobre(Pixel(255, (int)(255 * verde), (int)(255 * azul), Math.Min(1, k)), px[j * w + i]);
                }
        }

        /// <summary>La punta de una mecha de pólvora: un ascua blanca que escupe chispas en todas direcciones.</summary>
        static void Chispas(int[] px, int w, int h, double s, double t, double viva)
        {
            double cx = w / 2.0, y0 = h - PieLlama * s, late = 0.86 + 0.14 * Math.Sin(t * 31) * Math.Sin(t * 17.3);
            if (viva > 1) viva = 1;
            Punto(px, w, h, cx, y0 - 1.5 * s, 9.5 * s * viva * late, 0.55, 0.50, 0.10);
            for (int k = 0; k < 26; k++)
            {
                double dura = 0.22 + 0.30 * Azar(k, 1), v = t / dura + Azar(k, 2) * 9; int n = (int)Math.Floor(v); double p = v - n;
                double giro = Math.PI * (-0.30 + 1.60 * Azar(k, n * 7 + 3)), lejos = (12 + 30 * Math.Pow(Azar(k, n * 7 + 5), 1.5)) * viva;
                for (int q = 0; q < 5; q++)          // la estela
                {
                    double pp = p - q * 0.045; if (pp < 0) break;
                    double d = 2 + lejos * Math.Pow(pp, 0.62), x = Math.Cos(giro) * d, y = Math.Sin(giro) * d - 13 * pp * pp + 1.5;
                    double a = (1 - pp) * (1 - q * 0.17) * viva;
                    Punto(px, w, h, cx + x * s, y0 - y * s, (1.15 - 0.10 * q) * s, a * 1.25, 0.93 - 0.42 * pp, 0.62 - 0.55 * pp);
                }
                if (p > 0.82 && Azar(k, n * 7 + 6) > 0.55)      // alguna estalla al final
                {
                    double d = 2 + lejos * 0.94, x = Math.Cos(giro) * d, y = Math.Sin(giro) * d - 11 + 1.5;
                    for (int q = 0; q < 5; q++) Punto(px, w, h, cx + (x + 3.4 * (p - 0.7) * 6 * Math.Cos(q * 1.257 + k)) * s, y0 - (y + 3.4 * (p - 0.7) * 6 * Math.Sin(q * 1.257 + k)) * s, 0.7 * s, 0.9 * viva, 0.80, 0.35);
                }
            }
            Punto(px, w, h, cx, y0 - 1.2 * s, 3.4 * s * viva * late, 1.0, 0.86, 0.45);
            Punto(px, w, h, cx, y0 - 1.2 * s, 2.1 * s * viva, 1.0, 0.99, 0.92);
        }

        // ---- Neón --------------------------------------------------------------------

        const double Tubo = 1.7;

        /// <summary>El color de un tubo a "d" unidades de su centro. Apagado es solo vidrio.</summary>
        static int Gas(double d, double s, double luz, double r, double g, double b)
        {
            double borde = Sat((Tubo - d) * s + 0.5), fuera = Math.Max(0, d - Tubo), centro = Suave(Tubo, 0.2, d);
            double vidrio = borde * (0.42 + 0.30 * centro) * (1 - luz), gas = borde * luz;
            double halo = luz * (0.40 * Math.Exp(-fuera / 2.6) + 0.17 * Math.Exp(-fuera / 9)) * (1 - borde) * Suave(34, 18, fuera);
            double a = vidrio + gas + halo;
            if (a < 0.004) return 0;
            double R = vidrio * Mezcla(0.62, r, 0.25) + gas * Mezcla(r, 1, centro * 0.8) + halo * r;
            double G = vidrio * Mezcla(0.62, g, 0.25) + gas * Mezcla(g, 1, centro * 0.8) + halo * g;
            double B = vidrio * Mezcla(0.64, b, 0.25) + gas * Mezcla(b, 1, centro * 0.8) + halo * b;
            return (int)(255 * a + 0.5) << 24 | (int)(255 * R + 0.5) << 16 | (int)(255 * G + 0.5) << 8 | (int)(255 * B + 0.5);
        }

        public static void Neon(int[] px, int w, int h, double s, double alto, double luz, double radio)
        {
            double cima = h - 1 - 2.4 * s - alto * s, pie = h - 1 - 3 * s, cx = w / 2.0;
            double A = radio - Tubo, B = Math.Max(Tubo, (pie - cima) / s / 2 - Tubo * 0.5), my = (cima + pie) / 2 + Tubo * 0.5 * s, r = Math.Min(8, B), cera = Suave(30, 60, alto);
            for (int y = Math.Max(0, (int)(cima - 34 * s)); y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double X = (x + 0.5 - cx) / s, Y = (y + 0.5 - my) / s;
                    double qx = Math.Abs(X) - A + r, qy = Math.Abs(Y) - B + r;
                    double d = Math.Abs(Math.Sqrt(Math.Max(0, qx) * Math.Max(0, qx) + Math.Max(0, qy) * Math.Max(0, qy)) + Math.Min(0, Math.Max(qx, qy)) - r);
                    // El borde de la cera derretida, por dentro
                    double Z = (y + 0.5 - cima) / s;
                    if (cera > 0 && Math.Abs(X) < A - 3.6 && Z < 60)
                    {
                        double e1 = Math.Exp(-(X + 6) * (X + 6) / 10), e2 = Math.Exp(-(X - 6.5) * (X - 6.5) / 7);
                        double onda = 11 + 15 * e1 + 7 * e2, pend = -15 * e1 * (X + 6) / 5 - 7 * e2 * (X - 6.5) / 3.5;
                        d = Math.Min(d, Math.Abs(Z - onda) / Math.Sqrt(1 + pend * pend) + (1 - cera) * 40);
                    }
                    if (d < 34) px[y * w + x] = Gas(d, s, luz, 1.0, 0.13, 0.50);
                }
        }

        static float[] lejosNeon; static string deNeon;

        static void LlamaNeon(int[] px, int w, int h, double s, double t, double viva)
        {
            string clave = w + "x" + h + "x" + s;
            if (deNeon != clave)                       // la forma no cambia: se mide una vez
            {
                var m = new float[w * h]; double cx = w / 2.0, y0 = h - PieLlama * s; const int N = 44;
                for (int i = 0; i < m.Length; i++)
                {
                    double X = Math.Abs((i % w + 0.5 - cx) / s), Y = (y0 - i / w - 0.5) / s, d = Y > 1 && Y < 5 ? X : Math.Min(Math.Sqrt(X * X + (Y - 1) * (Y - 1)), Math.Sqrt(X * X + (Y - 5) * (Y - 5)));
                    if (Y > -10 && Y < 76)
                        for (int k = 0; k <= N; k++) { double q = k / (double)N, a = 27 * Math.Pow(q, 0.55) * Math.Pow(1 - q, 1.05) - X, b = 9.5 + 45 * q - Y; d = Math.Min(d, Math.Sqrt(a * a + b * b)); }
                    m[i] = (float)d;
                }
                lejosNeon = m; deNeon = clave;
            }
            // De vez en cuando parpadea, como los de verdad
            double luz = Sat(viva) * (Azar((int)(t * 14), 3) > 0.955 ? 0.45 : 0.97 + 0.03 * Math.Sin(t * 50));
            for (int i = 0; i < px.Length; i++) { double d = lejosNeon[i]; px[i] = d < 30 ? Gas(d, s, luz, 1.0, 0.52, 0.06) : 0; }
        }

        // ---- 8 bits ------------------------------------------------------------------

        /// <summary>Lado de un "píxel gordo", en píxeles de verdad.</summary>
        public static int Gordo(double s) { return Math.Max(1, (int)Math.Round(4 * s)); }

        static readonly string[] cabeza =
        {
            ".OOOOOOOOO.", "OWLLLLLLLLO", "OWLLLLLLLDO", "OWLDLLLLDDO", "OWLDLLDLDDO", "OWLDLLDDMDO", "OLLDLLDMMDO", "OLDMDLDMMDO", "ODMMDLDMMDO", "OWMMMDMMMDO"
        };
        static readonly string[][] fuego =
        {
            new[] { "...R...", "...R...", "..RR...", "..RYR..", ".RYYR..", ".RYYYR.", "RYYWYYR", "RYWWWYR", "RYWWWYR", ".RYWYR.", "..RRR.." },
            new[] { "....R..", "...R...", "...RR..", "..RYR..", "..RYYR.", ".RYYYR.", "RYYWYYR", "RYWWWYR", "RYWWWYR", ".RYWYR.", "..RRR.." },
            new[] { ".......", "...R...", "..RR...", "..RYRR.", ".RYYYR.", ".RYYYYR", "RYYWYYR", "RYWWWYR", ".RWWWR.", ".RYWYR.", "..RRR.." }
        };

        static void Cuadrado(int[] px, int w, int h, int x, int y, int lado, int color)
        {
            for (int j = Math.Max(0, y); j < Math.Min(h, y + lado); j++) for (int i = Math.Max(0, x); i < Math.Min(w, x + lado); i++) px[j * w + i] = color;
        }

        public static void Gordos(int[] px, int w, int h, double s, double alto, double luz)
        {
            int c = Gordo(s), n = Math.Max(2, (int)Math.Round(alto * s / c)), x0 = (w - 11 * c) / 2;
            for (int f = 0; f < n; f++)
            {
                string fila = f == n - 1 ? "OOOOOOOOOOO" : f < cabeza.Length ? cabeza[f] : "OWMMMMMMDDO";
                double k = 0.75 * Math.Round(4 * luz * Math.Exp(-f / 3.2)) / 4;      // también la luz va a saltos
                for (int i = 0; i < 11; i++)
                {
                    int q = fila[i] == 'O' ? 0x4A2E3B : fila[i] == 'W' ? 0xFFFDF2 : fila[i] == 'L' ? 0xFFEFCB : fila[i] == 'M' ? 0xF3D6A0 : fila[i] == 'D' ? 0xDDAE74 : -1;
                    if (q < 0) continue;
                    if (fila[i] == 'O') k *= 0.5;
                    int r = (int)Mezcla(q >> 16, 255, k), g = (int)Mezcla(q >> 8 & 255, 196, k), b = (int)Mezcla(q & 255, 84, k);
                    if (fila[i] == 'O') k *= 2;
                    Cuadrado(px, w, h, x0 + i * c, h - (n - f) * c, c, -16777216 | r << 16 | g << 8 | b);
                }
            }
        }

        static void LlamaGorda(int[] px, int w, int h, double s, double t, double viva, double humo)
        {
            Array.Clear(px, 0, px.Length);
            int c = Gordo(s), cx = (w - c) / 2, y0 = h - (int)Math.Round(PieLlama * s);
            for (int k = 1; k <= 2; k++) Cuadrado(px, w, h, cx, y0 - k * c, c, unchecked((int)0xFF4A2E3B));
            int filas = (int)Math.Round(11 * Sat(viva));
            string[] m = fuego[new[] { 0, 1, 2, 1 }[(int)(t * 7) & 3]];
            for (int f = 0; f < filas; f++)
                for (int i = 0; i < 7; i++)
                {
                    char q = m[10 - f * 11 / filas][i];
                    if (q != '.') Cuadrado(px, w, h, cx + (i - 3) * c, y0 - (f + 2) * c, c, q == 'R' ? unchecked((int)0xFFEE5A1C) : q == 'Y' ? unchecked((int)0xFFFFB730) : unchecked((int)0xFFFFF3B8));
                }
            if (humo < 0) return;
            for (int k = 0; k < 4; k++)
            {
                int z = (int)(humo * 13) - 3 * k; if (z < 0 || z > 22) continue;
                double a = 0.55 * Sat(1.6 - humo * 0.75) * (1 - k * 0.15);
                Cuadrado(px, w, h, cx + (int)Math.Round(1.4 * Math.Sin(z * 0.7 + k)) * c, y0 - (z + 3) * c, c, Pixel(190, 190, 198, a));
            }
        }

        // ---- La luz alrededor --------------------------------------------------------

        /// <summary>El resplandor. Lleva un grano finísimo para que el degradado no haga escalones.</summary>
        public static void Luz(int[] px, int w, int h)
        {
            var azar = new Random(7);
            double c = w / 2.0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double dx = (x + 0.5 - c) / c, dy = (y + 0.5 - c) / c, r = Math.Sqrt(dx * dx + dy * dy);
                    if (r >= 1) { px[y * w + x] = 0; continue; }
                    double a = (0.40 * Math.Exp(-r * r / 0.012) + 0.20 * Math.Exp(-r / 0.13) + 0.085 * Math.Exp(-r / 0.34)) * Suave(1, 0.45, r);
                    int A = (int)(255 * a + azar.NextDouble());
                    double k = A / 255.0, cerca = Math.Exp(-r / 0.2);
                    px[y * w + x] = A << 24 | (int)(255 * k) << 16 | (int)(Mezcla(150, 196, cerca) * k) << 8 | (int)(Mezcla(56, 104, cerca) * k);
                }
        }
    }
}
