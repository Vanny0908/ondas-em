using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Reflexion
{
    internal sealed class Grafico : Control
    {
        private readonly bool esCurva;
        private readonly Font titulo = new Font("Segoe UI", 12, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font texto = new Font("Segoe UI", 12, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly Font pequeno = new Font("Segoe UI", 11, FontStyle.Regular, GraphicsUnit.Pixel);
        private double n1;
        private double n2;
        private double angulo;
        private Fresnel onda;
        private double fase;
        private Fresnel[] puntos;
        private double[] angulosCurva;
        private Polarizacion polarizacionAnterior;
        private float escala = 1;
        private RectangleF areaCurva;
        public bool Animado { get; set; }
        public event Action<double> AnguloElegido;

        public Grafico(bool esCurva)
        {
            this.esCurva = esCurva;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Ventana.Panel;
            if (esCurva)
            {
                Cursor = Cursors.Cross;
                AccessibleName = "Gráfica interactiva de potencia frente al ángulo";
            }
            else
            {
                AccessibleName = "Diagrama de incidencia, reflexión y transmisión";
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titulo.Dispose();
                texto.Dispose();
                pequeno.Dispose();
            }
            base.Dispose(disposing);
        }

        public void Actualizar(double indice1, double indice2, double grados, Polarizacion modo, Fresnel resultado)
        {
            if (esCurva && (puntos == null || onda.EsEspejo != resultado.EsEspejo
                || n1 != indice1 || n2 != indice2 || polarizacionAnterior != modo))
            {
                var muestras = new SortedSet<double>();
                for (int i = 0; i <= 900; i++) muestras.Add(i / 10.0);
                double? critico = resultado.EsEspejo ? null : Fresnel.AnguloCritico(indice1, indice2);
                if (critico.HasValue)
                {
                    // La curva cambia muy rápido justo por debajo del ángulo crítico.
                    muestras.Add(critico.Value);
                    for (int i = 1; i <= 120; i++) muestras.Add(critico.Value - i * i / 120000.0);
                }
                angulosCurva = new double[muestras.Count];
                muestras.CopyTo(angulosCurva);
                puntos = new Fresnel[angulosCurva.Length];
                for (int i = 0; i < puntos.Length; i++)
                    puntos[i] = resultado.EsEspejo ? resultado : Fresnel.Calcular(indice1, indice2, angulosCurva[i], modo);
                polarizacionAnterior = modo;
            }
            n1 = indice1;
            n2 = indice2;
            angulo = grados;
            onda = resultado;
            Invalidate();
        }

        public void Avanzar()
        {
            fase = (fase + 0.045) % 1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            var punto = new PointF(e.X / escala, e.Y / escala);
            if (esCurva && e.Button == MouseButtons.Left && areaCurva.Contains(punto) && AnguloElegido != null)
                AnguloElegido(90 * (punto.X - areaCurva.Left) / areaCurva.Width);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (onda == null) return;
            Graphics g = e.Graphics;
            escala = g.DpiX / 96;
            g.ScaleTransform(escala, escala);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float ancho = Width / escala;
            float alto = Height / escala;
            if (ancho < 180 || alto < 98) return;
            if (esCurva) DibujarCurva(g, ancho, alto);
            else DibujarDiagrama(g, ancho, alto);
        }

        private void Escribir(Graphics g, string mensaje, Font fuente, Color color, float x, float y)
        {
            using (var pincel = new SolidBrush(color))
                g.DrawString(mensaje, fuente, pincel, x, y);
        }

        private void Leyenda(Graphics g, string mensaje, Color color, float x, float y)
        {
            using (var lapiz = new Pen(color, 2.6f))
                g.DrawLine(lapiz, x, y + 7, x + 12, y + 7);
            Escribir(g, mensaje, pequeno, Ventana.Suave, x + 16, y);
        }

        private void DibujarDiagrama(Graphics g, float ancho, float alto)
        {
            Escribir(g, "Propagación en la interfaz", titulo, Ventana.Claro, 13, 10);
            bool estrecho = ancho < 423;
            float leyendaX = estrecho ? 13 : ancho - 245;
            float leyendaY = estrecho ? 28 : 11;
            Leyenda(g, "Incidente", Ventana.Incidente, leyendaX, leyendaY);
            Leyenda(g, "Reflejada", Ventana.Reflejada, leyendaX + 72, leyendaY);
            Leyenda(g, "Transmitida", Ventana.Transmitida, leyendaX + 143, leyendaY);

            float arriba = estrecho ? 49 : 35;
            var region = new RectangleF(13, arriba, ancho - 26, alto - arriba - 12);
            float interfaz = region.Top + region.Height / 2;
            var origen = new PointF(region.Left + region.Width * 0.48f, interfaz);
            using (var fondo1 = new SolidBrush(Color.FromArgb(15, 26, 46)))
            using (Brush fondo2 = onda.EsEspejo
                ? (Brush)new HatchBrush(HatchStyle.LightDownwardDiagonal, Color.FromArgb(69, 84, 104), Color.FromArgb(33, 43, 57))
                : new SolidBrush(Color.FromArgb(15, 36, 51)))
            {
                g.FillRectangle(fondo1, region.Left, region.Top, region.Width, region.Height / 2);
                g.FillRectangle(fondo2, region.Left, interfaz, region.Width, region.Height / 2);
            }
            using (var cuadricula = new Pen(Color.FromArgb(24, Ventana.Suave)))
            {
                for (float x = region.Left + 22; x < region.Right; x += 22)
                    g.DrawLine(cuadricula, x, region.Top, x, region.Bottom);
                for (float y = interfaz % 22 + 22; y < region.Bottom; y += 22)
                    if (y > region.Top) g.DrawLine(cuadricula, region.Left, y, region.Right, y);
            }
            using (var lapiz = new Pen(Color.FromArgb(118, 153, 185), 1))
            {
                if (onda.EsEspejo)
                {
                    lapiz.Color = Color.FromArgb(202, 218, 240);
                    lapiz.Width = 2.5f;
                }
                g.DrawLine(lapiz, region.Left, interfaz, region.Right, interfaz);
                lapiz.Width = 1;
                lapiz.DashStyle = DashStyle.Dash;
                g.DrawLine(lapiz, origen.X, region.Top + 10, origen.X, onda.EsEspejo ? interfaz : region.Bottom - 10);
            }

            float longitud = Math.Max(15, Math.Min(region.Height * 0.40f, region.Width * 0.40f));
            PointF entrada = Extremo(origen, -angulo, -1, longitud);
            PointF rebote = Extremo(origen, angulo, -1, longitud);
            GraphicsState recorte = g.Save();
            g.SetClip(region);
            Rayo(g, entrada, origen, Ventana.Incidente, 1, n1);
            if (onda.Reflejada > 1e-7) Rayo(g, origen, rebote, Ventana.Reflejada, onda.Reflejada, n1, angulo < 1);
            if (onda.AnguloTransmitido.HasValue && onda.Transmitida > 1e-7)
                Rayo(g, origen, Extremo(origen, onda.AnguloTransmitido.Value, 1, longitud), Ventana.Transmitida, onda.Transmitida, n2);

            Arco(g, origen, Ventana.Incidente, -90, -(float)angulo, 23);
            if (onda.Reflejada > 1e-7) Arco(g, origen, Ventana.Reflejada, -90, (float)angulo, 23);
            if (onda.AnguloTransmitido.HasValue)
                Arco(g, origen, Ventana.Transmitida, 90, -(float)onda.AnguloTransmitido.Value, 23);
            g.Restore(recorte);

            Escribir(g, "Medio 1   n₁ = " + Ventana.Formato(n1, "0.00"), texto, Ventana.Suave, region.Left + 9, region.Top + 8);
            string medio2 = onda.EsEspejo ? "Espejo ideal" : "Medio 2   n₂ = " + Ventana.Formato(n2, "0.00");
            Escribir(g, medio2, texto, onda.EsEspejo ? Ventana.Claro : Ventana.Suave, region.Left + 9, interfaz + 8);
            Escribir(g, "Normal", pequeno, Ventana.Suave, origen.X + 5, region.Top + 5);
            Escribir(g, "Interfaz", pequeno, Ventana.Suave, region.Right - 43, interfaz - 17);
            if (onda.ReflexionTotal)
                Escribir(g, "Reflexión interna total", pequeno, Ventana.Reflejada, region.Right - 131, interfaz + 9);
        }

        private static PointF Extremo(PointF origen, double grados, int direccionVertical, float distancia)
        {
            double radianes = grados * Math.PI / 180;
            return new PointF(origen.X + distancia * (float)Math.Sin(radianes), origen.Y + direccionVertical * distancia * (float)Math.Cos(radianes));
        }

        private static void Arco(Graphics g, PointF origen, Color color, float inicio, float barrido, float radio)
        {
            if (Math.Abs(barrido) < 2) return;
            using (var lapiz = new Pen(Color.FromArgb(165, color), 1))
                g.DrawArc(lapiz, origen.X - radio, origen.Y - radio, radio * 2, radio * 2, inicio, barrido);
        }

        private void Rayo(Graphics g, PointF inicio, PointF fin, Color color, double potencia, double indice, bool superpuesto = false)
        {
            float dx = fin.X - inicio.X;
            float dy = fin.Y - inicio.Y;
            float longitud = (float)Math.Sqrt(dx * dx + dy * dy);
            float ux = dx / longitud;
            float uy = dy / longitud;
            float fuerza = (float)Math.Sqrt(potencia);
            using (var halo = new Pen(Color.FromArgb(46, color), 3 + 8 * fuerza))
            using (var rayo = new Pen(color, 1.1f + 1.6f * fuerza))
            {
                g.DrawLine(halo, inicio, fin);
                if (superpuesto) rayo.DashStyle = DashStyle.Dash;
                g.DrawLine(rayo, inicio, fin);
                rayo.DashStyle = DashStyle.Solid;
                var flecha = new PointF(inicio.X + dx * 0.73f, inicio.Y + dy * 0.73f);
                PointF lado1 = new PointF(flecha.X - ux * 8 - uy * 4, flecha.Y - uy * 8 + ux * 4);
                PointF lado2 = new PointF(flecha.X - ux * 8 + uy * 4, flecha.Y - uy * 8 - ux * 4);
                g.DrawLines(rayo, new[] { lado1, flecha, lado2 });
            }
            if (!Animado) return;
            float separacion = (float)(37 / indice);
            float semiancho = 3 + 6 * fuerza;
            using (var frente = new Pen(Color.FromArgb(120, color), 1.4f))
            {
                for (float d = separacion * (float)fase; d < longitud; d += separacion)
                {
                    if (d < 7 || d > longitud - 5) continue;
                    float x = inicio.X + ux * d;
                    float y = inicio.Y + uy * d;
                    g.DrawLine(frente, x - uy * semiancho, y + ux * semiancho, x + uy * semiancho, y - ux * semiancho);
                }
            }
        }

        private void DibujarCurva(Graphics g, float ancho, float alto)
        {
            string encabezado = ancho < 340 ? "Potencia vs. ángulo" : "Potencia según el ángulo de incidencia";
            Escribir(g, encabezado, titulo, Ventana.Claro, 13, 10);
            Leyenda(g, "R", Ventana.Reflejada, ancho - 90, 11);
            Leyenda(g, "T", Ventana.Transmitida, ancho - 50, 11);
            areaCurva = new RectangleF(49, 37, ancho - 71, alto - 67);
            RectangleF a = areaCurva;
            using (var cuadricula = new Pen(Ventana.Borde))
            {
                for (int porcentaje = 0; porcentaje <= 100; porcentaje += 25)
                {
                    float y = a.Bottom - porcentaje * a.Height / 100;
                    g.DrawLine(cuadricula, a.Left, y, a.Right, y);
                    Escribir(g, porcentaje + " %", pequeno, Ventana.Suave, 8, y - 7);
                }
                for (int grados = 0; grados <= 90; grados += 15)
                {
                    float x = a.Left + grados * a.Width / 90;
                    g.DrawLine(cuadricula, x, a.Top, x, a.Bottom);
                    Escribir(g, grados + "°", pequeno, Ventana.Suave, x - 8, a.Bottom + 5);
                }
            }

            var reflejada = new PointF[puntos.Length];
            var transmitida = new PointF[puntos.Length];
            for (int i = 0; i < puntos.Length; i++)
            {
                float x = a.Left + (float)(angulosCurva[i] / 90) * a.Width;
                reflejada[i] = new PointF(x, a.Bottom - (float)puntos[i].Reflejada * a.Height);
                transmitida[i] = new PointF(x, a.Bottom - (float)puntos[i].Transmitida * a.Height);
            }
            float actual = a.Left + (float)(angulo / 90) * a.Width;
            using (var guia = new Pen(Ventana.Suave) { DashStyle = DashStyle.Dash })
            using (var naranja = new Pen(Ventana.Reflejada, 2))
            using (var verde = new Pen(Ventana.Transmitida, 2))
            using (var puntoR = new SolidBrush(Ventana.Reflejada))
            using (var puntoT = new SolidBrush(Ventana.Transmitida))
            {
                g.DrawLine(guia, actual, a.Top, actual, a.Bottom);
                g.DrawLines(naranja, reflejada);
                g.DrawLines(verde, transmitida);
                g.FillEllipse(puntoR, actual - 3.5f, a.Bottom - (float)onda.Reflejada * a.Height - 3.5f, 7, 7);
                g.FillEllipse(puntoT, actual - 3.5f, a.Bottom - (float)onda.Transmitida * a.Height - 3.5f, 7, 7);
            }
        }
    }
}
