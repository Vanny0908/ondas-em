using System;

namespace Reflexion
{
    internal enum Polarizacion { SinPolarizar, S, P }

    internal sealed class Fresnel
    {
        public double Reflejada { get; private set; }
        public double Transmitida { get { return 1 - Reflejada; } }
        public double? AnguloTransmitido { get; private set; }
        public double SenoTransmitido { get; private set; }
        public double CosenoIncidente { get; private set; }
        public double CosenoTransmitido { get; private set; }
        public double AmplitudS { get; private set; }
        public double AmplitudP { get; private set; }
        public double ReflejadaS { get { return EsEspejo || ReflexionTotal ? 1 : AmplitudS * AmplitudS; } }
        public double ReflejadaP { get { return EsEspejo || ReflexionTotal ? 1 : AmplitudP * AmplitudP; } }
        public bool EsEspejo { get; private set; }
        public bool ReflexionTotal { get { return !EsEspejo && !AnguloTransmitido.HasValue; } }

        public static Fresnel EspejoIdeal()
        {
            return new Fresnel { Reflejada = 1, EsEspejo = true };
        }

        public static double? AnguloCritico(double n1, double n2)
        {
            return n1 > n2 ? (double?)(Math.Asin(n2 / n1) * 180 / Math.PI) : null;
        }

        public static double AnguloBrewster(double n1, double n2)
        {
            return Math.Atan(n2 / n1) * 180 / Math.PI;
        }

        public static Fresnel Calcular(double n1, double n2, double angulo, Polarizacion polarizacion)
        {
            double radianes = angulo * Math.PI / 180;
            double ci = Math.Cos(radianes);
            double senoTransmitido = n1 / n2 * Math.Sin(radianes);
            if (n1 == n2)
                return new Fresnel
                {
                    AnguloTransmitido = angulo, SenoTransmitido = senoTransmitido,
                    CosenoIncidente = ci, CosenoTransmitido = ci
                };

            double? critico = AnguloCritico(n1, n2);
            if (critico.HasValue && angulo > critico.Value)
                return new Fresnel { Reflejada = 1, SenoTransmitido = senoTransmitido, CosenoIncidente = ci };

            senoTransmitido = angulo == critico ? 1 : Math.Min(1, senoTransmitido);
            double ct = Math.Sqrt(1 - senoTransmitido * senoTransmitido);
            double rs = (n1 * ci - n2 * ct) / (n1 * ci + n2 * ct);
            double rp = (n2 * ci - n1 * ct) / (n2 * ci + n1 * ct);
            double reflejada = (rs * rs + rp * rp) / 2;
            if (polarizacion == Polarizacion.S) reflejada = rs * rs;
            if (polarizacion == Polarizacion.P) reflejada = rp * rp;

            return new Fresnel
            {
                Reflejada = reflejada,
                AnguloTransmitido = Math.Asin(senoTransmitido) * 180 / Math.PI,
                SenoTransmitido = senoTransmitido,
                CosenoIncidente = ci,
                CosenoTransmitido = ct,
                AmplitudS = rs,
                AmplitudP = rp
            };
        }
    }
}
