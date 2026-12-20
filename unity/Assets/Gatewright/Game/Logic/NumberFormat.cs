using System;
using System.Globalization;

namespace Gatewright.Game
{
    /// <summary>
    /// Kulturunabhaengiges Zahlenformat fuer die Anzeige. Reine Logik, kein UnityEngine.
    /// Ausgabe mit Dezimalkomma. Abkuerzungen K bis Dc, danach wissenschaftlich (zum Beispiel 1,23e36).
    /// </summary>
    public static class NumberFormat
    {
        static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Formatiert eine Zahl kurz, zum Beispiel 12 oder 1,5K oder 3,45M. NaN gibt 0, unendlich gibt Max.</summary>
        public static string Format(double v)
        {
            if (double.IsNaN(v)) return "0";
            if (double.IsPositiveInfinity(v)) return "Max";
            if (double.IsNegativeInfinity(v)) return "-Max";
            if (v == 0) return "0";
            if (v < 0)
            {
                string s = FormatAbs(-v);
                return s == "0" ? "0" : "-" + s;
            }
            return FormatAbs(v);
        }

        static string FormatAbs(double a)
        {
            if (a < 1000)
            {
                double r = Math.Round(a, 2, MidpointRounding.AwayFromZero);
                if (r < 1000) return Plain(r, "0.##");
            }

            int exp = (int)Math.Floor(Math.Log10(a));
            int group = exp / 3;
            double scaled = a / Math.Pow(10, group * 3);
            while (scaled >= 1000) { scaled /= 1000; group++; }
            while (scaled < 1 && group > 0) { scaled *= 1000; group--; }

            int decimals = scaled < 10 ? 2 : (scaled < 100 ? 1 : 0);
            double rounded = Math.Round(scaled, decimals, MidpointRounding.AwayFromZero);
            if (rounded >= 1000) { rounded = 1; group++; }

            if (group >= Suffixes.Length) return Scientific(a);

            string fmt = decimals == 2 ? "0.##" : (decimals == 1 ? "0.#" : "0");
            return Plain(rounded, fmt) + Suffixes[group];
        }

        static string Scientific(double a)
        {
            int exp = (int)Math.Floor(Math.Log10(a));
            double mant = a / Math.Pow(10, exp);
            if (mant >= 10) { mant /= 10; exp++; }
            if (mant < 1) { mant *= 10; exp--; }
            mant = Math.Round(mant, 2, MidpointRounding.AwayFromZero);
            if (mant >= 10) { mant = 1; exp++; }
            return Plain(mant, "0.##") + "e" + exp.ToString(Inv);
        }

        static string Plain(double v, string fmt)
        {
            return v.ToString(fmt, Inv).Replace('.', ',');
        }

        /// <summary>Ganze Zahl ohne Abkuerzung, zum Beispiel fuer Wellen und Stufen.</summary>
        public static string Whole(double v)
        {
            if (double.IsNaN(v)) return "0";
            if (v > 999999999) return Format(v);
            if (v < -999999999) return Format(v);
            return Math.Round(v).ToString("0", Inv);
        }

        /// <summary>Anteil 0..1 als Prozent, zum Beispiel 0,63 gibt 63%. Werte ueber 999 Prozent werden begrenzt.</summary>
        public static string Percent(double fraction)
        {
            if (double.IsNaN(fraction)) return "0%";
            double p = fraction * 100.0;
            if (p > 999) p = 999;
            if (p < -999) p = -999;
            return Math.Round(p).ToString("0", Inv) + "%";
        }

        /// <summary>Dauer in Stunden: unter einer Stunde in Minuten, sonst Stunden mit einer Nachkommastelle.</summary>
        public static string Hours(double hours)
        {
            if (double.IsNaN(hours) || hours <= 0) return "0 Min.";
            if (double.IsInfinity(hours)) return "Max";
            if (hours < 1)
            {
                double m = Math.Round(hours * 60);
                if (m < 1) m = 1;
                return m.ToString("0", Inv) + " Min.";
            }
            return Plain(Math.Round(hours, 1, MidpointRounding.AwayFromZero), "0.#") + " Std.";
        }
    }
}
