using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Reflexion
{
    internal sealed class Ventana : Form
    {
        internal static readonly Color Fondo = Color.FromArgb(13, 21, 37);
        internal static readonly Color Panel = Color.FromArgb(22, 33, 53);
        internal static readonly Color Borde = Color.FromArgb(44, 60, 85);
        internal static readonly Color Claro = Color.FromArgb(239, 245, 255);
        internal static readonly Color Suave = Color.FromArgb(167, 187, 214);
        internal static readonly Color Incidente = Color.FromArgb(117, 167, 255);
        internal static readonly Color Reflejada = Color.FromArgb(255, 178, 106);
        internal static readonly Color Transmitida = Color.FromArgb(72, 223, 188);

        private readonly NumericUpDown n1 = Numero(1, 5, 1, 0.01m, 2);
        private readonly NumericUpDown n2 = Numero(1, 5, 1.5m, 0.01m, 2);
        private readonly NumericUpDown angulo = Numero(0, 89.9m, 35, 0.1m, 2);
        private readonly TrackBar deslizador = new TrackBar { Maximum = 8990, TickStyle = TickStyle.None, AutoSize = false };
        private readonly ComboBox polarizacion = Lista("Sin polarizar", "s · TE", "p · TM");
        private const int EjemploEspejo = 8;
        private readonly ComboBox ejemplos = Lista("Personalizado", "Aire → vidrio", "Aire → agua", "Reflexión total · vidrio → aire",
            "Brewster · aire → vidrio", "Aire → acrílico", "Aire → diamante", "Diamante → aire · reflexión total", "Espejo ideal");
        private readonly CheckBox espejo = new CheckBox { Text = "Usar espejo ideal", AutoSize = true };
        private readonly Label potenciaR = Etiqueta("", 25, Reflejada, true);
        private readonly Label potenciaT = Etiqueta("", 25, Transmitida, true);
        private readonly Label anguloT = Etiqueta("", 25, Claro, true);
        private readonly Label explicacion = Etiqueta("", 9.5f, Suave);
        private readonly Label angulos = Etiqueta("", 9.5f, Suave);
        private readonly Grafico diagrama = new Grafico(false);
        private readonly Grafico curva = new Grafico(true);
        private readonly CheckBox animacion = new CheckBox { Text = "Animar frentes de onda", Checked = true, AutoSize = true };
        private readonly Timer reloj = new Timer { Interval = 32 };
        private readonly Calculo calculo = new Calculo();
        private readonly Button verCalculo = new Button { Text = "Ver fórmulas", FlatStyle = FlatStyle.Flat, BackColor = Panel, Cursor = Cursors.Hand };
        private readonly SplitContainer division = new SplitContainer
        {
            Dock = DockStyle.Fill, Margin = Padding.Empty, Size = new Size(600, 400),
            SplitterWidth = 9, SplitterDistance = 300, Panel1MinSize = 243, Panel2MinSize = 243,
            FixedPanel = FixedPanel.Panel2, Panel2Collapsed = true,
            AccessibleName = "Separador entre la simulación y las fórmulas"
        };
        private readonly TableLayoutPanel visuales = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 1, RowCount = 2 };
        private bool calculoIzquierda;
        private bool calculoVisible;
        private int anchoCalculo = 370;
        private bool actualizando;

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Ventana());
        }

        internal Ventana()
        {
            Text = "Ondas EM · Reflexión y transmisión";
            Font = new Font("Segoe UI", 10);
            ForeColor = Claro;
            BackColor = Fondo;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1120, 782);
            MinimumSize = new Size(870, 660);
            StartPosition = FormStartPosition.CenterScreen;

            var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 13, 22, 16), ColumnCount = 2, RowCount = 2 };
            raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
            raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 83));
            raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(raiz);

            var encabezado = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            encabezado.Controls.Add(Situar(Etiqueta("Reflexión y transmisión", 26, Claro, true), 0, 0, 720, 49));
            encabezado.Controls.Add(Situar(Etiqueta("Ondas electromagnéticas en una interfaz entre dos medios", 11, Suave), 2, 48, 710, 24));
            raiz.Controls.Add(encabezado, 0, 0);
            raiz.SetColumnSpan(encabezado, 2);
            verCalculo.FlatAppearance.BorderColor = Borde;
            encabezado.Controls.Add(Situar(verCalculo, encabezado.Width - 137, 17, 137, 38));
            verCalculo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            verCalculo.BringToFront();
            verCalculo.Click += delegate
            {
                GuardarAnchoCalculo();
                calculoVisible = !calculoVisible;
                ColocarCalculo();
                Actualizar();
            };
            calculo.CambiarLado += delegate
            {
                GuardarAnchoCalculo();
                calculoIzquierda = !calculoIzquierda;
                ColocarCalculo();
            };

            raiz.Controls.Add(CrearControles(), 0, 1);
            raiz.Controls.Add(CrearResultados(), 1, 1);

            n1.ValueChanged += delegate { CambiarMaterial(); };
            n2.ValueChanged += delegate { CambiarMaterial(); };
            angulo.ValueChanged += delegate { Actualizar(); };
            polarizacion.SelectedIndexChanged += delegate { Actualizar(); };
            ejemplos.SelectedIndexChanged += delegate { AplicarEjemplo(ejemplos.SelectedIndex); };
            espejo.CheckedChanged += delegate
            {
                if (actualizando) return;
                actualizando = true;
                ejemplos.SelectedIndex = espejo.Checked ? EjemploEspejo : 0;
                actualizando = false;
                Actualizar();
            };
            deslizador.ValueChanged += delegate
            {
                if (!actualizando)
                    angulo.Value = deslizador.Value / 100m;
            };
            curva.AnguloElegido += delegate(double elegido) { angulo.Value = Math.Min(angulo.Maximum, (decimal)Math.Round(elegido, 2)); };
            reloj.Tick += delegate { diagrama.Avanzar(); };
            animacion.CheckedChanged += delegate { ConfigurarAnimacion(); };
            Resize += delegate { ConfigurarAnimacion(); };
            AplicarEjemplo(1);
            ConfigurarAnimacion();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) reloj.Dispose();
            base.Dispose(disposing);
        }

        private static Label Etiqueta(string texto, float size, Color color, bool negrita = false)
        {
            return new Label
            {
                Text = texto, Font = new Font("Segoe UI", size, negrita ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = color, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true
            };
        }

        private static Control Situar(Control control, int x, int y, int w, int h)
        {
            control.SetBounds(x, y, w, h);
            return control;
        }

        private static NumericUpDown Numero(decimal min, decimal max, decimal valor, decimal paso, int decimales)
        {
            return new NumericUpDown
            {
                Minimum = min, Maximum = max, Value = valor, Increment = paso, DecimalPlaces = decimales,
                BackColor = Fondo, ForeColor = Claro, BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Left
            };
        }

        private static ComboBox Lista(params string[] opciones)
        {
            var lista = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Fondo, ForeColor = Claro, FlatStyle = FlatStyle.Flat };
            lista.Items.AddRange(opciones);
            lista.SelectedIndex = 0;
            return lista;
        }

        private Control CrearControles()
        {
            var lateral = new Panel { Dock = DockStyle.Fill, BackColor = Panel, Margin = new Padding(0, 0, 14, 0), AutoScroll = true };
            var campos = new Panel { Location = new Point(16, 14), Size = new Size(226, 531) };
            lateral.Controls.Add(campos);
            campos.Controls.Add(Situar(Etiqueta("Parámetros", 15, Claro, true), 0, 0, 226, 33));
            campos.Controls.Add(Situar(Etiqueta("Experimento", 10, Suave), 0, 46, 226, 24));
            ejemplos.DropDownWidth = 275;
            campos.Controls.Add(Situar(ejemplos, 0, 74, 226, 31));
            campos.Controls.Add(Situar(Etiqueta("Medio 1 · índice n₁", 10, Suave), 0, 117, 226, 24));
            campos.Controls.Add(Situar(n1, 0, 145, 226, 29));
            campos.Controls.Add(Situar(Etiqueta("Medio 2 · índice n₂", 10, Suave), 0, 187, 226, 24));
            campos.Controls.Add(Situar(n2, 0, 215, 226, 29));
            campos.Controls.Add(Situar(Etiqueta("Ángulo de incidencia (°)", 10, Suave), 0, 257, 226, 24));
            campos.Controls.Add(Situar(angulo, 0, 285, 226, 29));
            campos.Controls.Add(Situar(deslizador, -4, 315, 234, 28));
            campos.Controls.Add(Situar(Etiqueta("Polarización", 10, Suave), 0, 352, 226, 24));
            campos.Controls.Add(Situar(polarizacion, 0, 380, 226, 31));
            campos.Controls.Add(Situar(espejo, 0, 423, 226, 26));
            campos.Controls.Add(Situar(animacion, 0, 451, 226, 26));
            var reiniciar = new Button { Text = "Restablecer", FlatStyle = FlatStyle.Flat, BackColor = Fondo, Cursor = Cursors.Hand };
            reiniciar.FlatAppearance.BorderColor = Borde;
            reiniciar.Click += delegate
            {
                AplicarEjemplo(1);
                animacion.Checked = true;
            };
            campos.Controls.Add(Situar(reiniciar, 0, 486, 226, 36));
            return lateral;
        }

        private Control CrearResultados()
        {
            var resultados = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 1, RowCount = 4 };
            resultados.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
            resultados.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            resultados.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            resultados.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));

            var indicadores = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), ColumnCount = 3, RowCount = 1 };
            indicadores.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            indicadores.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            indicadores.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            indicadores.Controls.Add(Tarjeta("Potencia reflejada · R", potenciaR, new Padding(0, 0, 5, 0)), 0, 0);
            indicadores.Controls.Add(Tarjeta("Potencia transmitida · T", potenciaT, new Padding(5, 0, 5, 0)), 1, 0);
            indicadores.Controls.Add(Tarjeta("Ángulo transmitido", anguloT, new Padding(5, 0, 0, 0)), 2, 0);
            resultados.Controls.Add(indicadores, 0, 0);
            diagrama.Dock = DockStyle.Fill;
            diagrama.Margin = new Padding(0, 0, 0, 10);
            visuales.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
            visuales.RowStyles.Add(new RowStyle(SizeType.Percent, 44));
            visuales.Controls.Add(diagrama, 0, 0);
            curva.Dock = DockStyle.Fill;
            curva.Margin = Padding.Empty;
            visuales.Controls.Add(curva, 0, 1);
            division.Panel1.Controls.Add(visuales);
            division.Panel2.Controls.Add(calculo);
            division.Paint += delegate(object sender, PaintEventArgs evento)
            {
                if (!calculoVisible) return;
                Rectangle barra = division.SplitterRectangle;
                using (var lapiz = new Pen(Suave))
                {
                    for (int i = -6; i <= 6; i += 4)
                        evento.Graphics.DrawLine(lapiz, barra.Left + 3, barra.Height / 2 + i, barra.Right - 3, barra.Height / 2 + i);
                }
            };
            resultados.Controls.Add(division, 0, 1);
            angulos.Dock = DockStyle.Fill;
            explicacion.Dock = DockStyle.Fill;
            resultados.Controls.Add(angulos, 0, 2);
            resultados.Controls.Add(explicacion, 0, 3);
            return resultados;
        }

        private static Control Tarjeta(string titulo, Label valor, Padding margen)
        {
            var tarjeta = new Panel { Dock = DockStyle.Fill, BackColor = Panel, Margin = margen, Padding = new Padding(12, 5, 6, 3) };
            var etiqueta = Etiqueta(titulo, 9.5f, Suave);
            etiqueta.Dock = DockStyle.Top;
            etiqueta.Height = 25;
            valor.Dock = DockStyle.Fill;
            tarjeta.Controls.Add(valor);
            tarjeta.Controls.Add(etiqueta);
            return tarjeta;
        }

        private void AplicarEjemplo(int ejemplo)
        {
            if (ejemplo <= 0 || actualizando) return;
            actualizando = true;
            espejo.Checked = false;
            n1.Value = 1;
            n2.Value = 1.5m;
            angulo.Value = 35;
            polarizacion.SelectedIndex = (int)Polarizacion.SinPolarizar;
            switch (ejemplo)
            {
                case 2:
                    n2.Value = 1.33m;
                    break;
                case 3:
                    n1.Value = 1.5m;
                    n2.Value = 1;
                    angulo.Value = 50;
                    break;
                case 4:
                    angulo.Value = (decimal)Math.Round(Fresnel.AnguloBrewster(1, 1.5), 2);
                    polarizacion.SelectedIndex = (int)Polarizacion.P;
                    break;
                case 5:
                    n2.Value = 1.49m;
                    break;
                case 6:
                    n2.Value = 2.42m;
                    break;
                case 7:
                    n1.Value = 2.42m;
                    n2.Value = 1;
                    angulo.Value = 30;
                    break;
                case EjemploEspejo:
                    espejo.Checked = true;
                    break;
            }
            ejemplos.SelectedIndex = ejemplo;
            actualizando = false;
            Actualizar();
        }

        private void ConfigurarAnimacion()
        {
            diagrama.Animado = animacion.Checked;
            diagrama.Invalidate();
            reloj.Enabled = animacion.Checked && WindowState != FormWindowState.Minimized;
        }

        private void CambiarMaterial()
        {
            if (actualizando) return;
            if (!espejo.Checked) ejemplos.SelectedIndex = 0;
            Actualizar();
        }

        private void GuardarAnchoCalculo()
        {
            if (calculoVisible)
                anchoCalculo = calculo.Parent.Width;
        }

        private void ColocarCalculo()
        {
            division.SuspendLayout();
            var ladoCalculo = calculoIzquierda ? division.Panel1 : division.Panel2;
            var ladoSimulacion = calculoIzquierda ? division.Panel2 : division.Panel1;
            ladoCalculo.Controls.Add(calculo);
            ladoSimulacion.Controls.Add(visuales);
            division.FixedPanel = calculoIzquierda ? FixedPanel.Panel1 : FixedPanel.Panel2;
            division.Panel1Collapsed = !calculoVisible && calculoIzquierda;
            division.Panel2Collapsed = !calculoVisible && !calculoIzquierda;
            if (calculoVisible)
            {
                int distancia = calculoIzquierda ? anchoCalculo : division.Width - division.SplitterWidth - anchoCalculo;
                division.SplitterDistance = Math.Max(division.Panel1MinSize,
                    Math.Min(distancia, division.Width - division.Panel2MinSize - division.SplitterWidth));
            }
            division.ResumeLayout();
            division.Invalidate();
            calculo.ActualizarLado(calculoIzquierda);
            verCalculo.Text = calculoVisible ? "Ocultar fórmulas" : "Ver fórmulas";
        }

        internal static string Formato(double valor, string patron)
        {
            return valor.ToString(patron, CultureInfo.CurrentCulture);
        }

        private void Actualizar()
        {
            if (actualizando) return;
            actualizando = true;
            deslizador.Value = (int)Math.Round(angulo.Value * 100m);
            n2.Enabled = !espejo.Checked;
            actualizando = false;
            double indice1 = (double)n1.Value;
            double indice2 = (double)n2.Value;
            double grados = (double)angulo.Value;
            var modo = (Polarizacion)polarizacion.SelectedIndex;
            var onda = espejo.Checked ? Fresnel.EspejoIdeal() : Fresnel.Calcular(indice1, indice2, grados, modo);
            potenciaR.Text = Formato(onda.Reflejada * 100, "0.0") + " %";
            potenciaT.Text = Formato(onda.Transmitida * 100, "0.0") + " %";
            anguloT.Text = onda.AnguloTransmitido.HasValue ? Formato(onda.AnguloTransmitido.Value, "0.00") + "°" : "—";
            string reflejado = "Ángulo reflejado: " + Formato(grados, "0.00") + "°";
            if (onda.EsEspejo)
            {
                angulos.Text = reflejado;
                explicacion.Text = "Espejo ideal · toda la potencia se refleja para cualquier ángulo y polarización.";
            }
            else
            {
                double? critico = Fresnel.AnguloCritico(indice1, indice2);
                angulos.Text = "Crítico: " + (critico.HasValue ? Formato(critico.Value, "0.00000") + "°" : "—")
                    + "     ·     Brewster (p): " + (indice1 != indice2 ? Formato(Fresnel.AnguloBrewster(indice1, indice2), "0.00") + "°" : "—")
                    + "     ·     " + reflejado;
                explicacion.Text = onda.ReflexionTotal ? "Reflexión interna total · campo evanescente en el medio 2."
                    : indice1 == indice2 ? "Índices iguales · toda la potencia cruza la interfaz."
                    : critico.HasValue && grados < critico.Value ? "Incidencia por debajo del ángulo crítico · R + T = 100 %."
                    : critico.HasValue && grados == critico.Value ? "Incidencia en el ángulo crítico · θₜ = 90°."
                    : "Medios sin absorción · R + T = 100 %. Ángulos medidos desde la normal.";
            }
            diagrama.Actualizar(indice1, indice2, grados, modo, onda);
            curva.Actualizar(indice1, indice2, grados, modo, onda);
            if (calculoVisible)
                calculo.MostrarValores(indice1, indice2, grados, modo, onda);
        }
    }
}
