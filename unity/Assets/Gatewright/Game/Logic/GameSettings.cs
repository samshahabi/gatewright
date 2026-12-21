using System;
using System.Globalization;
using System.Text;

namespace Gatewright.Game
{
    /// <summary>
    /// Einstellungen des Spielers (Ton, Vibration). Reine Logik, kein UnityEngine.
    /// Gespeichert als kleines flaches JSON in einer eigenen Datei, getrennt vom Spielstand.
    /// Rueckwaertskompatibel: fehlendes oder kaputtes Feld gibt den Standard, unbekannte Felder werden ignoriert.
    /// </summary>
    public sealed class GameSettings
    {
        public const string FileName = "settings.json";
        public const int CurrentVersion = 1;

        public const bool DefaultSound = true;
        public const bool DefaultVibration = true;

        public bool Sound = DefaultSound;
        public bool Vibration = DefaultVibration;

        public static GameSettings Defaults() { return new GameSettings(); }

        public GameSettings Clone()
        {
            return new GameSettings { Sound = Sound, Vibration = Vibration };
        }

        public string ToJson()
        {
            var s = new StringBuilder();
            s.Append("{\"Version\":").Append(CurrentVersion.ToString(CultureInfo.InvariantCulture));
            s.Append(",\"Sound\":").Append(Sound ? "true" : "false");
            s.Append(",\"Vibration\":").Append(Vibration ? "true" : "false");
            s.Append('}');
            return s.ToString();
        }

        /// <summary>Liest Einstellungen. Null, leer oder kaputt gibt die Standards, wirft nie.</summary>
        public static GameSettings Parse(string json)
        {
            var g = new GameSettings();
            if (string.IsNullOrEmpty(json)) return g;
            bool b;
            if (TryBool(json, "Sound", out b)) g.Sound = b;
            if (TryBool(json, "Vibration", out b)) g.Vibration = b;
            return g;
        }

        /// <summary>Sucht "key": true/false auf oberster Ebene des flachen Objekts.</summary>
        static bool TryBool(string json, string key, out bool value)
        {
            value = false;
            string pattern = "\"" + key + "\"";
            int i = json.IndexOf(pattern, StringComparison.Ordinal);
            if (i < 0) return false;
            i += pattern.Length;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            if (i >= json.Length || json[i] != ':') return false;
            i++;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            if (string.CompareOrdinal(json, i, "true", 0, 4) == 0) { value = true; return true; }
            if (string.CompareOrdinal(json, i, "false", 0, 5) == 0) { value = false; return true; }
            return false;
        }
    }
}
