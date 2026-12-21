using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Gatewright.Game
{
    /// <summary>
    /// Gekaufte Produkte (z. B. adsfree). Die alte Id no_ads gilt beim Lesen als adsfree. Liegt in einer eigenen Datei neben save.json, damit ein neues Spiel oder ein
    /// defekter Spielstand keine Kaeufe verliert. Fehlt die Datei, gibt es keine Berechtigungen (rueckwaertskompatibel).
    /// Die Berechtigungen aendern nie die Offline Obergrenze.
    /// </summary>
    public sealed class Entitlements
    {
        public const string FileName = "entitlements.json";
        const string TmpName = "entitlements.json.tmp";
        public const int CurrentVersion = 1;

        readonly SortedSet<string> owned = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>Paket Adsfree: keine Pflichtwerbung, freiwillige Werbeknoepfe bleiben.</summary>
        public bool AdsFree { get { return Has(ProductIds.AdsFree); } }
        /// <summary>Paket Werbebelohnungen sofort.</summary>
        public bool InstantRewards { get { return Has(ProductIds.InstantRewards); } }
        public int Count { get { return owned.Count; } }

        public bool Has(string id) { return id != null && owned.Contains(ProductIds.Normalize(id)); }

        /// <summary>true, wenn neu hinzugekommen. Unbekannte Ids werden ignoriert, no_ads wird adsfree.</summary>
        public bool Grant(string id)
        {
            if (!ProductIds.IsKnown(id)) return false;
            return owned.Add(ProductIds.Normalize(id));
        }

        public string[] OwnedIds() { var a = new string[owned.Count]; owned.CopyTo(a); return a; }

        /// <summary>{"Version":1,"Owned":["adsfree"]}</summary>
        public string ToJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"Version\":").Append(CurrentVersion).Append(",\"Owned\":[");
            bool first = true;
            foreach (string id in owned)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append('"').Append(id).Append('"');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        /// <summary>Liest nur bekannte Produkt Ids. Defekter Text gibt leere Berechtigungen und false.</summary>
        public static bool TryParse(string json, out Entitlements e)
        {
            e = new Entitlements();
            if (string.IsNullOrEmpty(json)) return false;
            int k = json.IndexOf("\"Owned\"", StringComparison.Ordinal);
            if (k < 0) return json.TrimStart().StartsWith("{", StringComparison.Ordinal);
            int a = json.IndexOf('[', k), b = a < 0 ? -1 : json.IndexOf(']', a);
            if (a < 0 || b < 0) return false;
            string inner = json.Substring(a + 1, b - a - 1);
            foreach (string part in inner.Split(','))
            {
                string s = part.Trim();
                if (s.Length == 0) continue;
                if (s.Length < 2 || s[0] != '"' || s[s.Length - 1] != '"') { e = new Entitlements(); return false; }
                e.Grant(s.Substring(1, s.Length - 2));
            }
            return true;
        }

        /// <summary>Liest dir/entitlements.json. Fehlt oder defekt: leere Berechtigungen, wirft nicht.</summary>
        public static Entitlements Load(string dir)
        {
            Entitlements e;
            try
            {
                if (string.IsNullOrEmpty(dir)) return new Entitlements();
                string path = Path.Combine(dir, FileName);
                if (!File.Exists(path)) return new Entitlements();
                TryParse(File.ReadAllText(path, new UTF8Encoding(false)), out e);
                return e;
            }
            catch (Exception) { return new Entitlements(); }
        }

        /// <summary>Atomar ueber eine Temp Datei. false bei Schreibfehler, wirft nicht.</summary>
        public bool Save(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return false;
            try
            {
                Directory.CreateDirectory(dir);
                string main = Path.Combine(dir, FileName), tmp = Path.Combine(dir, TmpName);
                File.WriteAllText(tmp, ToJson(), new UTF8Encoding(false));
                if (File.Exists(main)) File.Delete(main);
                File.Move(tmp, main);
                return true;
            }
            catch (Exception) { return false; }
        }
    }
}
