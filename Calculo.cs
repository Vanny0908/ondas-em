using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Reflexion
{
    internal sealed class Calculo : UserControl
    {
        private readonly Panel desplazamiento = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Ventana.Fondo };
        private readonly Pagina pagina = new Pagina();
        private readonly Button mover = new Button { FlatStyle = FlatStyle.Flat, Size = new Size(34, 30), Cursor = Cursors.Hand };
        private readonly ToolTip ayuda = new ToolTip();
        public event EventHandler CambiarLado;

        public Calculo()
        {
            Dock = DockStyle.Fill;
            BackColor = Ventana.Panel;
            ForeColor = Ventana.Claro;
            var encabezado = new Panel { Dock = DockStyle.Top, Height = 49 };
            var titulo = new Label
            {
                Text = "Cálculo paso a paso", ForeColor = Ventana.Claro,
                Font = new Font("Segoe UI", 11, FontStyle.Bold), AutoSize = true, Location = new Point(13, 14)
            };
            mover.FlatAppearance.BorderColor = Ventana.Borde;
            mover.Font = new Font("Segoe UI", 12);
            encabezado.Controls.Add(titulo);
            encabezado.Controls.Add(mover);
            encabezado.SizeChanged += delegate { mover.Location = new Point(encabezado.Width - mover.Width - 9, 9); };
            mover.Click += delegate { if (CambiarLado != null) CambiarLado(this, EventArgs.Empty); };
            desplazamiento.Controls.Add(pagina);
            desplazamiento.Resize += delegate { AjustarPagina(); };
            Controls.Add(desplazamiento);
            Controls.Add(encabezado);
            ActualizarLado(false);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ayuda.Dispose();
            base.Dispose(disposing);
        }

        public void ActualizarLado(bool izquierda)
        {
            mover.Text = izquierda ? "→" : "←";
            mover.AccessibleName = izquierda ? "Mover fórmulas a la derecha" : "Mover fórmulas a la izquierda";
            ayuda.SetToolTip(mover, mover.AccessibleName);
        }

        private void AjustarPagina()
        {
            int ancho = desplazamiento.Width - SystemInformation.VerticalScrollBarWidth;
            if (ancho > 40) pagina.AjustarAncho(ancho);
        }

        public void MostrarValores(double n1, double n2, double angulo, Polarizacion modo, Fresnel onda)
        {
            string incidencia = Grados(angulo);
            var secciones = new List<Seccion>();
            secciones.Add(new Seccion("Ley de la reflexión",
                Linea.Ecuacion("θᵣ = θᵢ = " + incidencia),
                Linea.Nota("Los ángulos se miden desde la normal a la superficie.")));

            if (onda.EsEspejo)
            {
                secciones.Add(new Seccion("Espejo ideal",
                    Linea.Ecuacion("R = 1    y    T = 0"),
                    Linea.Nota("Un conductor perfecto refleja toda la potencia incidente para cualquier ángulo y polarización.")));
            }
            else
            {
                string seno = Numero(onda.SenoTransmitido, onda.ReflexionTotal ? "0.000000000000" : "0.000000");
                var snell = new List<Linea>
                {
                    Linea.Ecuacion("n₁ sen θᵢ = n₂ sen θₜ"),
                    Linea.Fraccion("sen θₜ =", Numero(n1, "0.00"), Numero(n2, "0.00"), "· sen(" + incidencia + ")"),
                    Linea.Ecuacion("sen θₜ ≈ " + seno)
                };
                if (onda.ReflexionTotal)
                    snell.Add(Linea.Nota("El seno supera 1. No existe un ángulo transmitido real."));
                else
                    snell.Add(Linea.Ecuacion("θₜ ≈ arcsen(" + seno + ") ≈ " + Grados(onda.AnguloTransmitido.Value)));
                secciones.Add(new Seccion("Ley de Snell", snell.ToArray()));

                if (onda.ReflexionTotal)
                {
                    secciones.Add(new Seccion("Reflexión interna total",
                        Linea.Fraccion("θc = arcsen(", "n₂", "n₁", ") ≈ " + Numero(Fresnel.AnguloCritico(n1, n2).Value, "0.00000") + "°"),
                        Linea.Ecuacion("Rₛ = Rₚ = 1"),
                        Linea.Nota("El ángulo de incidencia supera el ángulo crítico. Toda la potencia se refleja.")));
                }
                else
                {
                    secciones.Add(new Seccion("Ecuaciones de Fresnel",
                        Linea.Nota("cᵢ = cos θᵢ ≈ " + Numero(onda.CosenoIncidente, "0.000000")
                            + " · cₜ = cos θₜ ≈ " + Numero(onda.CosenoTransmitido, "0.000000")),
                        Linea.Fraccion("rₛ =", "n₁cᵢ − n₂cₜ", "n₁cᵢ + n₂cₜ", ""),
                        Sustituir(n1 * onda.CosenoIncidente, n2 * onda.CosenoTransmitido, onda.AmplitudS),
                        Linea.Fraccion("rₚ =", "n₂cᵢ − n₁cₜ", "n₂cᵢ + n₁cₜ", ""),
                        Sustituir(n2 * onda.CosenoIncidente, n1 * onda.CosenoTransmitido, onda.AmplitudP),
                        Linea.Ecuacion("Rₛ = rₛ² ≈ " + Porcentaje(onda.ReflejadaS)),
                        Linea.Ecuacion("Rₚ = rₚ² ≈ " + Porcentaje(onda.ReflejadaP)),
                        modo == Polarizacion.S ? Linea.Ecuacion("Polarización s    →    R = Rₛ")
                            : modo == Polarizacion.P ? Linea.Ecuacion("Polarización p    →    R = Rₚ")
                            : Linea.Fraccion("Sin polarizar    →    R =", "Rₛ + Rₚ", "2", "")));
                    if (n1 != n2)
                        secciones.Add(new Seccion("Ángulo de Brewster",
                            Linea.Fraccion("θB = arctan(", "n₂", "n₁", ") ≈ " + Grados(Fresnel.AnguloBrewster(n1, n2))),
                            Linea.Nota("En este ángulo, la potencia reflejada con polarización p es cero.")));
                }
            }

            secciones.Add(new Seccion("Balance de potencia",
                Linea.Ecuacion("R ≈ " + Porcentaje(onda.Reflejada), Ventana.Reflejada),
                Linea.Ecuacion("T = 1 − R ≈ " + Porcentaje(onda.Transmitida), Ventana.Transmitida),
                Linea.Nota("El modelo supone una interfaz sin absorción.")));
            pagina.Mostrar(secciones);
        }

        private static Linea Sustituir(double a, double b, double amplitud)
        {
            string primero = Numero(a, "0.000000");
            string segundo = Numero(b, "0.000000");
            return Linea.Fraccion("≈", primero + " − " + segundo, primero + " + " + segundo,
                "≈ " + Numero(amplitud, "0.000000"));
        }

        private static string Numero(double valor, string formato) { return Ventana.Formato(valor, formato); }
        private static string Grados(double valor) { return Numero(valor, "0.00") + "°"; }
        private static string Porcentaje(double fraccion) { return Numero(fraccion * 100, "0.000") + " %"; }

        private sealed class Seccion
        {
            public readonly string Titulo;
            public readonly Linea[] Lineas;

            public Seccion(string titulo, params Linea[] lineas)
            {
                Titulo = titulo;
                Lineas = lineas;
            }
        }

        private sealed class Linea
        {
            public string Texto;
            public string Numerador;
            public string Denominador;
            public string Sufijo;
            public Color Color;
            public bool EsNota;

            public static Linea Nota(string texto)
            {
                return new Linea { Texto = texto, Color = Ventana.Suave, EsNota = true };
            }

            public static Linea Ecuacion(string texto, Color? color = null)
            {
                return new Linea { Texto = texto, Color = color ?? Ventana.Claro };
            }

            public static Linea Fraccion(string prefijo, string numerador, string denominador, string sufijo)
            {
                return new Linea
                {
                    Texto = prefijo, Numerador = numerador, Denominador = denominador,
                    Sufijo = sufijo, Color = Ventana.Claro
                };
            }

            public override string ToString()
            {
                if (Numerador == null) return Texto;
                return Texto + " [" + Numerador + "] / [" + Denominador + "] " + Sufijo;
            }
        }

        private sealed class Pagina : Control
        {
            private readonly Font subtitulo = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            private readonly Font nota = new Font("Segoe UI", 9.25f);
            private readonly Font matematica = new Font("Cambria Math", 14);
            private readonly StringFormat formato = StringFormat.GenericTypographic;
            private List<Seccion> secciones = new List<Seccion>();

            public Pagina()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
                BackColor = Ventana.Fondo;
                AccessibleName = "Fórmulas y sustitución de valores";
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    subtitulo.Dispose();
                    nota.Dispose();
                    matematica.Dispose();
                    formato.Dispose();
                }
                base.Dispose(disposing);
            }

            public void Mostrar(List<Seccion> contenido)
            {
                secciones = contenido;
                var descripcion = new System.Text.StringBuilder();
                foreach (var seccion in secciones)
                {
                    descripcion.AppendLine(seccion.Titulo);
                    foreach (var linea in seccion.Lineas)
                        descripcion.AppendLine(linea.ToString());
                }
                AccessibleDescription = descripcion.ToString();
                Medir();
                Invalidate();
            }

            public void AjustarAncho(int ancho)
            {
                if (Width == ancho) return;
                Width = ancho;
                Medir();
            }

            private void Medir()
            {
                if (Width < 60 || secciones.Count == 0) return;
                using (var g = CreateGraphics())
                    Height = (int)Math.Ceiling(Componer(g, false));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (Width >= 60)
                {
                    e.Graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    Componer(e.Graphics, true);
                }
            }

            private float Componer(Graphics g, bool dibujar)
            {
                float y = 7;
                const float x = 19;
                float ancho = Width - 2 * x;
                foreach (var seccion in secciones)
                {
                    float arriba = y;
                    if (dibujar) Tarjeta(g, arriba, seccion);
                    y = ComponerContenido(g, seccion, x, y + 12, ancho, dibujar) + 21;
                }
                return y;
            }

            private void Tarjeta(Graphics g, float y, Seccion seccion)
            {
                float alto = ComponerContenido(g, seccion, 19, y + 12, Width - 38, false) + 12 - y;
                using (var fondo = new SolidBrush(Ventana.Panel))
                using (var borde = new Pen(Ventana.Borde))
                {
                    g.FillRectangle(fondo, 8, y, Width - 16, alto);
                    g.DrawRectangle(borde, 8, y, Width - 16, alto);
                }
            }

            private float ComponerContenido(Graphics g, Seccion seccion, float x, float y, float ancho, bool dibujar)
            {
                if (dibujar)
                    using (var pincel = new SolidBrush(Ventana.Incidente))
                        g.DrawString(seccion.Titulo, subtitulo, pincel, x, y);
                y += subtitulo.GetHeight(g) + 9;
                foreach (var linea in seccion.Lineas)
                {
                    if (!linea.EsNota)
                    {
                        y += DibujarEcuacion(g, linea, x, y, ancho, dibujar) + 7;
                        continue;
                    }
                    float alto = g.MeasureString(linea.Texto, nota, (int)ancho).Height;
                    if (dibujar)
                        using (var pincel = new SolidBrush(linea.Color))
                            g.DrawString(linea.Texto, nota, pincel, new RectangleF(x, y, ancho, alto + 2));
                    y += alto + 5;
                }
                return y;
            }

            private float DibujarEcuacion(Graphics g, Linea linea, float x, float y, float ancho, bool dibujar)
            {
                float alto = matematica.GetHeight(g);
                float prefijo = MedirTexto(g, linea.Texto);
                bool fraccion = linea.Numerador != null;
                float numerador = fraccion ? MedirTexto(g, linea.Numerador) : 0;
                float denominador = fraccion ? MedirTexto(g, linea.Denominador) : 0;
                float barra = fraccion ? Math.Max(numerador, denominador) + 10 : 0;
                float natural = prefijo + (fraccion ? barra + MedirTexto(g, linea.Sufijo) + 12 : 0);
                float escala = Math.Min(1, ancho / Math.Max(1, natural));
                if (dibujar)
                {
                    GraphicsState estado = g.Save();
                    g.TranslateTransform(x + (ancho - natural * escala) / 2, y);
                    g.ScaleTransform(escala, escala);
                    using (var pincel = new SolidBrush(linea.Color))
                    using (var tinta = new Pen(Ventana.Suave, 1.15f))
                    {
                        g.DrawString(linea.Texto, matematica, pincel, 0, fraccion ? (alto + 5) / 2 : 0, formato);
                        if (fraccion)
                        {
                            float inicio = prefijo + 6;
                            g.DrawString(linea.Numerador, matematica, pincel, inicio + (barra - numerador) / 2, 0, formato);
                            g.DrawLine(tinta, inicio, alto + 2, inicio + barra, alto + 2);
                            g.DrawString(linea.Denominador, matematica, pincel, inicio + (barra - denominador) / 2, alto + 5, formato);
                            g.DrawString(linea.Sufijo, matematica, pincel, inicio + barra + 6, (alto + 5) / 2, formato);
                        }
                    }
                    g.Restore(estado);
                }
                return (fraccion ? alto * 2 + 5 : alto) * escala;
            }

            private float MedirTexto(Graphics g, string texto)
            {
                return g.MeasureString(texto, matematica, new SizeF(2000, 200), formato).Width;
            }
        }
    }
}
