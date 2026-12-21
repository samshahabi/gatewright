using System;
using System.Collections.Generic;
using System.Globalization;

namespace Gatewright.Game
{
    /// <summary>Art eines Bildes unter Assets/Gatewright/Art, bestimmt durch den Ordner.</summary>
    public enum ArtKind
    {
        None = 0,
        Building = 1,
        Wall = 2,
        Era = 3,
        Ui = 4,
        Icon = 5,
        Sheet = 6
    }

    /// <summary>Import Vorgaben je Bildart. Reine Daten, der Editor setzt sie in TextureImporter um.</summary>
    public struct ArtImportSpec
    {
        public float PixelsPerUnit;
        public int MaxTextureSize;
        /// <summary>true: Pivot unten Mitte (steht auf dem Boden), sonst Mitte.</summary>
        public bool PivotBottom;
        /// <summary>true: Border aus slices.json übernehmen (UI Teile), sonst Border 0.</summary>
        public bool UseSlices;
    }

    /// <summary>
    /// Regeln für das Verbinden der KI Bilder: welcher Ordner welche Bildart ist, Pixel pro Einheit, Pivot,
    /// Dateinamen nach Stufe und Ära, Zuordnung der Symbole und das Lesen von slices.json.
    /// Rein, ohne UnityEngine, getestet. Benutzt vom Editor Skript Gatewright/Art verbinden.
    /// </summary>
    public static class ArtImportRules
    {
        public const string ArtRoot = "Assets/Gatewright/Art/";

        /// <summary>
        /// Gebäude: Bauplatz ca. 1,2 Einheiten breit (VillageLayout), freigestellte Bilder ca. 1000 bis 1280 Pixel breit.
        /// Bei 800 Pixeln je Einheit liegt die Laufzeit Skalierung nahe 1, der Rauch bleibt in normaler Größe.
        /// </summary>
        public const float BuildingPpu = 800f;
        /// <summary>Mauer: ca. 1,4 x 3 Einheiten in der Szene, Bild ca. 700 x 1500 Pixel.</summary>
        public const float WallPpu = 640f;
        /// <summary>Ära Hintergrund: 1280 Pixel Höhe auf ca. 11 Einheiten sichtbare Höhe, Cover skaliert den Rest.</summary>
        public const float EraPpu = 100f;
        /// <summary>UI, Symbole und Sheets: wie UiSprites (100), passt zur Referenz Pixel je Einheit des Canvas.</summary>
        public const float UiPpu = 100f;

        /// <summary>Bildart aus dem Asset Pfad (mit /). Reference, _src und alles außerhalb von Art ergibt None.</summary>
        public static ArtKind KindOf(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return ArtKind.None;
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(ArtRoot, StringComparison.Ordinal)) return ArtKind.None;
            if (!p.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return ArtKind.None;
            string rest = p.Substring(ArtRoot.Length);
            string[] parts = rest.Split('/');
            if (parts.Length != 2) return ArtKind.None; // nur direkt im Unterordner, nicht in _src oder tiefer
            switch (parts[0])
            {
                case "Buildings": return ArtKind.Building;
                case "Wall": return ArtKind.Wall;
                case "Eras": return ArtKind.Era;
                case "Ui": return ArtKind.Ui;
                case "Icons": return ArtKind.Icon;
                case "Sheets": return ArtKind.Sheet;
                default: return ArtKind.None;
            }
        }

        public static ArtImportSpec SpecFor(ArtKind kind)
        {
            var s = new ArtImportSpec();
            switch (kind)
            {
                case ArtKind.Building: s.PixelsPerUnit = BuildingPpu; s.MaxTextureSize = 1024; s.PivotBottom = true; break;
                case ArtKind.Wall: s.PixelsPerUnit = WallPpu; s.MaxTextureSize = 1024; s.PivotBottom = true; break;
                case ArtKind.Era: s.PixelsPerUnit = EraPpu; s.MaxTextureSize = 2048; break;
                // UI nicht verkleinern, damit die Border aus slices.json pixelgenau bleibt.
                case ArtKind.Ui: s.PixelsPerUnit = UiPpu; s.MaxTextureSize = 2048; s.UseSlices = true; break;
                case ArtKind.Icon: s.PixelsPerUnit = UiPpu; s.MaxTextureSize = 512; break;
                case ArtKind.Sheet: s.PixelsPerUnit = UiPpu; s.MaxTextureSize = 2048; s.PivotBottom = true; break;
                default: s.PixelsPerUnit = UiPpu; s.MaxTextureSize = 2048; break;
            }
            return s;
        }

        /// <summary>Dateiname ohne Ordner und Endung.</summary>
        public static string BaseName(string path)
        {
            if (path == null) return "";
            string p = path.Replace('\\', '/');
            int slash = p.LastIndexOf('/');
            if (slash >= 0) p = p.Substring(slash + 1);
            int dot = p.LastIndexOf('.');
            if (dot > 0) p = p.Substring(0, dot);
            return p;
        }

        /// <summary>Liest "Name_3" als (Name, 3). Gibt false, wenn kein _Zahl am Ende steht.</summary>
        public static bool TrySplitIndexed(string baseName, out string name, out int number)
        {
            name = null;
            number = 0;
            if (string.IsNullOrEmpty(baseName)) return false;
            int u = baseName.LastIndexOf('_');
            if (u <= 0 || u == baseName.Length - 1) return false;
            if (!int.TryParse(baseName.Substring(u + 1), NumberStyles.None, CultureInfo.InvariantCulture, out number)) return false;
            name = baseName.Substring(0, u);
            return true;
        }

        /// <summary>Dateiname eines Gebäudebildes, z. B. Farm_3 für Bauernhof Stufe 3.</summary>
        public static string BuildingFile(BuildingId id, int stage)
        {
            return VillageConst.BuildingKeys[(int)id] + "_" + stage.ToString(CultureInfo.InvariantCulture);
        }

        public static string WallFile(int stage)
        {
            return "Wall_" + stage.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Ära Bild für Ära Index 0 bis 4, z. B. Era_1.</summary>
        public static string EraFile(int eraIndex)
        {
            return "Era_" + (eraIndex + 1).ToString(CultureInfo.InvariantCulture);
        }

        // Stichworte je Betrieb (Bauernhof, Steinbruch, Schmiede, Markthalle, Burgfried), klein geschrieben.
        static readonly string[][] BuildingWords =
        {
            new[] { "farm", "bauernhof", "wheat", "grain", "weizen" },
            new[] { "quarry", "steinbruch", "pickaxe", "spitzhacke", "stone" },
            new[] { "smithy", "schmiede", "anvil", "amboss", "smith" },
            new[] { "market", "markt", "stall", "scale" },
            new[] { "keep", "burgfried", "castle", "burg", "crown" }
        };

        // Stichworte je Tab (Dorf, Mauer, Ära, Shop), klein geschrieben.
        static readonly string[][] TabWords =
        {
            new[] { "village", "dorf", "house", "haus", "home" },
            new[] { "wall", "mauer", "shield", "schild" },
            new[] { "era", "aera", "ära", "hourglass", "sanduhr", "prestige" },
            new[] { "shop", "store", "laden", "chest", "truhe", "bag" }
        };

        /// <summary>Symbolname ohne Präfix A_ oder B_ (Icons/A_farm.png ergibt farm).</summary>
        public static string IconName(string baseName)
        {
            if (baseName == null) return "";
            if (baseName.Length > 2 && baseName[1] == '_' && (baseName[0] == 'A' || baseName[0] == 'B')) return baseName.Substring(2);
            return baseName;
        }

        static int Match(string[][] table, string iconBaseName)
        {
            string n = IconName(iconBaseName).ToLowerInvariant();
            if (n.Length == 0) return -1;
            // Erst exakte Treffer, dann Teilwörter, damit "stone" nicht vor "steinbruch" in einem anderen Namen greift.
            for (int i = 0; i < table.Length; i++)
                for (int k = 0; k < table[i].Length; k++)
                    if (n == table[i][k]) return i;
            for (int i = 0; i < table.Length; i++)
                for (int k = 0; k < table[i].Length; k++)
                    if (n.Contains(table[i][k])) return i;
            return -1;
        }

        /// <summary>Betrieb 0 bis 4 für ein Symbol oder -1.</summary>
        public static int BuildingIconIndex(string iconBaseName)
        {
            return Match(BuildingWords, iconBaseName);
        }

        /// <summary>Tab 0 bis 3 (Dorf, Mauer, Ära, Shop) für ein Symbol oder -1.</summary>
        public static int TabIconIndex(string iconBaseName)
        {
            return Match(TabWords, iconBaseName);
        }

        /// <summary>
        /// Liest slices.json im Format {"Name":{"border":[l,b,r,t]}, ...}. Schlüssel ohne Endung (".png" wird entfernt).
        /// Fehlerhafte Einträge werden übersprungen, kaputtes JSON ergibt eine leere Tabelle. Wirft nicht.
        /// </summary>
        public static Dictionary<string, float[]> ParseSlices(string json)
        {
            var result = new Dictionary<string, float[]>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(json)) return result;
            try
            {
                int i = 0;
                SkipWs(json, ref i);
                if (i >= json.Length || json[i] != '{') return result;
                i++;
                while (true)
                {
                    SkipWs(json, ref i);
                    if (i >= json.Length) return result;
                    if (json[i] == '}') return result;
                    if (json[i] == ',') { i++; continue; }
                    string key = ReadString(json, ref i);
                    if (key == null) return result;
                    SkipWs(json, ref i);
                    if (i >= json.Length || json[i] != ':') return result;
                    i++;
                    SkipWs(json, ref i);
                    float[] border = ReadEntry(json, ref i);
                    if (border != null) result[BaseName(key)] = border;
                }
            }
            catch (Exception)
            {
                return result;
            }
        }

        // Liest ein Objekt {"border":[...], ...}. Andere Felder werden übersprungen.
        static float[] ReadEntry(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '{') { SkipValue(s, ref i); return null; }
            i++;
            float[] border = null;
            while (true)
            {
                SkipWs(s, ref i);
                if (i >= s.Length) return null;
                if (s[i] == '}') { i++; return border; }
                if (s[i] == ',') { i++; continue; }
                string field = ReadString(s, ref i);
                if (field == null) throw new FormatException();
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != ':') throw new FormatException();
                i++;
                SkipWs(s, ref i);
                if (field == "border" && i < s.Length && s[i] == '[') border = ReadBorder(s, ref i);
                else SkipValue(s, ref i);
            }
        }

        static float[] ReadBorder(string s, ref int i)
        {
            var vals = new List<float>();
            i++; // [
            while (true)
            {
                SkipWs(s, ref i);
                if (i >= s.Length) throw new FormatException();
                if (s[i] == ']') { i++; break; }
                if (s[i] == ',') { i++; continue; }
                int start = i;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' || s[i] == '-' || s[i] == '+' || s[i] == 'e' || s[i] == 'E')) i++;
                float v;
                if (i == start || !float.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) throw new FormatException();
                vals.Add(v);
            }
            if (vals.Count != 4) return null;
            for (int k = 0; k < 4; k++) if (vals[k] < 0f || float.IsNaN(vals[k]) || float.IsInfinity(vals[k])) return null;
            return vals.ToArray();
        }

        static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        static string ReadString(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') return null;
            i++;
            var sb = new System.Text.StringBuilder();
            while (i < s.Length && s[i] != '"')
            {
                if (s[i] == '\\' && i + 1 < s.Length) { i++; }
                sb.Append(s[i]);
                i++;
            }
            if (i >= s.Length) throw new FormatException();
            i++;
            return sb.ToString();
        }

        // Überspringt einen beliebigen JSON Wert (Zahl, String, Objekt, Liste, true, false, null).
        static void SkipValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) return;
            char c = s[i];
            if (c == '"') { ReadString(s, ref i); return; }
            if (c == '{' || c == '[')
            {
                int depth = 0;
                while (i < s.Length)
                {
                    char d = s[i];
                    if (d == '"') { ReadString(s, ref i); continue; }
                    if (d == '{' || d == '[') depth++;
                    else if (d == '}' || d == ']') { depth--; if (depth == 0) { i++; return; } }
                    i++;
                }
                throw new FormatException();
            }
            while (i < s.Length && s[i] != ',' && s[i] != '}' && s[i] != ']') i++;
        }
    }
}
