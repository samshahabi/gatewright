using System;

namespace Gatewright.Game
{
    /// <summary>Reine Mathe fuer Effekte. Kein UnityEngine.</summary>
    public static class FxMath
    {
        /// <summary>Begrenzt t auf 0 bis 1. NaN wird 0.</summary>
        public static float Clamp01(float t)
        {
            if (float.IsNaN(t)) return 0f;
            return t < 0f ? 0f : (t > 1f ? 1f : t);
        }

        /// <summary>Lineare Interpolation, t wird auf 0 bis 1 begrenzt.</summary>
        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }

        /// <summary>Langsam auslaufend. 0 gibt 0, 1 gibt 1, monoton.</summary>
        public static float EaseOutCubic(float t)
        {
            t = Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        /// <summary>Auslaufend mit kleinem Ueberschwingen. 0 gibt 0, 1 gibt 1.</summary>
        public static float EaseOutBack(float t)
        {
            t = Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        /// <summary>
        /// Skalierungsfaktor fuer den Pulse: 1 steigt bis peak und kehrt zu 1 zurueck.
        /// t ist der Fortschritt 0 bis 1, an beiden Enden genau 1.
        /// </summary>
        public static float PulseCurve(float t, float peak)
        {
            t = Clamp01(t);
            float tri = t < 0.5f ? t * 2f : (1f - t) * 2f;
            return 1f + (peak - 1f) * EaseOutCubic(tri);
        }

        /// <summary>
        /// Waehlt einen Platz im Pool. Gibt den ersten freien Index zurueck, sonst
        /// den Index am Rundlauf Zeiger (aeltester Platz wird ersetzt). Kein Neuanlegen.
        /// </summary>
        public static int PickSlot(bool[] busy, ref int cursor)
        {
            int n = busy == null ? 0 : busy.Length;
            if (n == 0) return -1;
            for (int i = 0; i < n; i++)
            {
                if (!busy[i]) return i;
            }
            if (cursor < 0 || cursor >= n) cursor = 0;
            int pick = cursor;
            cursor = (cursor + 1) % n;
            return pick;
        }
    }

    /// <summary>
    /// Zieht einen angezeigten Wert sanft zum Zielwert. Exponentielle Glaettung,
    /// grosse Spruenge laufen schneller, nie ueber das Ziel hinaus, NaN und Unendlich sicher.
    /// </summary>
    public sealed class SmoothValue
    {
        /// <summary>Grundgeschwindigkeit der Glaettung pro Sekunde.</summary>
        public double Rate = 8.0;
        /// <summary>Zusatz Geschwindigkeit je Faktor 10 Abstand (relativ zum Zielwert).</summary>
        public double BoostPerDecade = 4.0;

        double current;
        bool hasValue;

        /// <summary>Aktuell angezeigter Wert.</summary>
        public double Current { get { return current; } }

        /// <summary>Setzt den Wert sofort (ohne Animation). Ungueltige Werte werden 0.</summary>
        public void Snap(double v)
        {
            current = IsFinite(v) ? v : 0.0;
            hasValue = true;
        }

        /// <summary>Ein Schritt. Gibt den neuen Anzeigewert zurueck. Der erste Aufruf springt direkt zum Ziel.</summary>
        public double Step(double target, double dt)
        {
            if (!IsFinite(target)) return current;
            if (!hasValue) { Snap(target); return current; }
            if (!IsFinite(dt) || dt <= 0.0) return current;

            double diff = target - current;
            if (diff == 0.0) return current;
            double scale = Math.Max(Math.Abs(target), 1.0);
            double rel = Math.Abs(diff) / scale;
            double boost = rel > 0.1 ? Math.Log10(rel * 10.0) * BoostPerDecade : 0.0;
            double rate = Rate + Math.Max(boost, 0.0);
            double k = 1.0 - Math.Exp(-rate * dt);
            if (k < 0.0) k = 0.0;
            if (k > 1.0) k = 1.0;
            double next = current + diff * k;
            // nie ueber das Ziel hinaus, und bei sehr kleinem Rest einrasten
            if ((diff > 0 && next > target) || (diff < 0 && next < target)) next = target;
            if (Math.Abs(target - next) < 1e-9 * scale) next = target;
            current = next;
            return current;
        }

        static bool IsFinite(double v)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v);
        }
    }
}
