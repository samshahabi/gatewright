#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gatewright.Core
{
    /// <summary>Thrown when a save string is not valid JSON of the expected shape.</summary>
    public sealed class SaveFormatException : FormatException
    {
        public SaveFormatException(string message) : base(message) { }
    }

    /// <summary>Run + meta save. Small hand written JSON writer and reader (flat object, numbers, bools, arrays of those). Culture independent and deterministic.</summary>
    public static class SaveData
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // ---- write ----
        public static string Save(GameState g)
        {
            if (g == null) throw new ArgumentNullException(nameof(g));
            var sb = new StringBuilder(512); sb.Append('{');
            Num(sb, "Meta", g.Meta, true); Num(sb, "NPrest", g.NPrest);
            Num(sb, "Gold", g.Gold); Num(sb, "EarnA", g.EarnA); Num(sb, "EarnO", g.EarnO);
            Arr(sb, "Own", g.Own); Arr(sb, "Mgr", g.Mgr);
            Num(sb, "Lw", g.Lw); Num(sb, "Lt", g.Lt); Num(sb, "Lg", g.Lg); Num(sb, "Wave", g.Wave);
            Num(sb, "Falls", g.Falls); Num(sb, "Attempts", g.Attempts); Num(sb, "Row", g.Row);
            Num(sb, "MaxRow", g.MaxRow); Num(sb, "Retreats", g.Retreats); Num(sb, "BossDone", g.BossDone);
            Num(sb, "Wt", g.Wt); Num(sb, "FallT", g.FallT); Num(sb, "T", g.T);
            Num(sb, "MaxStall", g.MaxStall); Num(sb, "CurStall", g.CurStall); Num(sb, "WallDmg", g.WallDmg);
            Key(sb, "PlayerMode"); sb.Append(g.PlayerMode ? "true" : "false");
            return sb.Append('}').ToString();
        }

        static void Key(StringBuilder sb, string k, bool first = false)
        {
            if (!first) sb.Append(',');
            sb.Append('"').Append(k).Append("\":");
        }
        static string D(double v)
        {
            if (double.IsNaN(v)) v = 0; else if (double.IsPositiveInfinity(v)) v = double.MaxValue; else if (double.IsNegativeInfinity(v)) v = double.MinValue;
            return v.ToString("R", Inv);
        }
        static void Num(StringBuilder sb, string k, double v, bool first = false) { Key(sb, k, first); sb.Append(D(v)); }
        static void Num(StringBuilder sb, string k, int v) { Key(sb, k); sb.Append(v.ToString(Inv)); }
        static void Arr(StringBuilder sb, string k, int[] a)
        {
            Key(sb, k); sb.Append('[');
            for (int i = 0; a != null && i < a.Length; i++) { if (i > 0) sb.Append(','); sb.Append(a[i].ToString(Inv)); }
            sb.Append(']');
        }
        static void Arr(StringBuilder sb, string k, bool[] a)
        {
            Key(sb, k); sb.Append('[');
            for (int i = 0; a != null && i < a.Length; i++) { if (i > 0) sb.Append(','); sb.Append(a[i] ? "true" : "false"); }
            sb.Append(']');
        }

        // ---- read ----
        public static GameState Load(string json, GatewrightParams p, EraParams e)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new SaveFormatException("Save ist leer.");
            var f = new Reader(json).ParseObject();
            var g = new GameState(p, e);
            g.Meta = F(f, "Meta", g.Meta); g.NPrest = I(f, "NPrest", g.NPrest);
            g.Gold = F(f, "Gold", g.Gold); g.EarnA = F(f, "EarnA", g.EarnA); g.EarnO = F(f, "EarnO", g.EarnO);
            IA(f, "Own", g.Own); BA(f, "Mgr", g.Mgr);
            g.Lw = I(f, "Lw", g.Lw); g.Lt = I(f, "Lt", g.Lt); g.Lg = I(f, "Lg", g.Lg); g.Wave = I(f, "Wave", g.Wave);
            g.Falls = I(f, "Falls", g.Falls); g.Attempts = I(f, "Attempts", g.Attempts); g.Row = I(f, "Row", g.Row);
            g.MaxRow = I(f, "MaxRow", g.MaxRow); g.Retreats = I(f, "Retreats", g.Retreats); g.BossDone = I(f, "BossDone", g.BossDone);
            g.Wt = F(f, "Wt", g.Wt); g.FallT = F(f, "FallT", g.FallT); g.T = F(f, "T", g.T);
            g.MaxStall = F(f, "MaxStall", g.MaxStall); g.CurStall = F(f, "CurStall", g.CurStall);
            g.PlayerMode = B(f, "PlayerMode", g.PlayerMode);
            // Fehlt in alten Saves: 0 = volle Mauer. Negativer Schaden ist ungueltig und wird auf 0 begrenzt.
            g.WallDmg = Math.Max(0.0, F(f, "WallDmg", 0.0));
            return g;
        }

        static double F(Dictionary<string, object> f, string k, double def)
        {
            if (!f.TryGetValue(k, out var v)) return def;
            if (v is double d) return d;
            throw new SaveFormatException("Feld " + k + " ist keine Zahl.");
        }
        static int I(Dictionary<string, object> f, string k, int def)
        {
            if (!f.TryGetValue(k, out var v)) return def;
            if (v is double d && d >= int.MinValue && d <= int.MaxValue) return (int)d;
            throw new SaveFormatException("Feld " + k + " ist keine gueltige Ganzzahl.");
        }
        static bool B(Dictionary<string, object> f, string k, bool def)
        {
            if (!f.TryGetValue(k, out var v)) return def;
            if (v is bool b) return b;
            throw new SaveFormatException("Feld " + k + " ist kein Bool.");
        }
        static void IA(Dictionary<string, object> f, string k, int[] target)
        {
            if (!f.TryGetValue(k, out var v)) return;
            if (!(v is List<object> l)) throw new SaveFormatException("Feld " + k + " ist kein Array.");
            for (int i = 0; i < target.Length && i < l.Count; i++)
            {
                if (l[i] is double d && d >= int.MinValue && d <= int.MaxValue) target[i] = (int)d;
                else throw new SaveFormatException("Feld " + k + " enthaelt keine gueltige Ganzzahl.");
            }
        }
        static void BA(Dictionary<string, object> f, string k, bool[] target)
        {
            if (!f.TryGetValue(k, out var v)) return;
            if (!(v is List<object> l)) throw new SaveFormatException("Feld " + k + " ist kein Array.");
            for (int i = 0; i < target.Length && i < l.Count; i++)
            {
                if (l[i] is bool b) target[i] = b;
                else throw new SaveFormatException("Feld " + k + " enthaelt kein Bool.");
            }
        }

        /// <summary>Minimal JSON reader: one flat object, values are number, bool, null (ignored) or array of number/bool.</summary>
        sealed class Reader
        {
            readonly string s; int pos;
            public Reader(string text) { s = text; }

            SaveFormatException Err(string m) => new SaveFormatException("Ungueltiges JSON an Position " + pos + ": " + m);
            void Ws() { while (pos < s.Length && (s[pos] == ' ' || s[pos] == '\t' || s[pos] == '\n' || s[pos] == '\r')) pos++; }
            void Expect(char c) { Ws(); if (pos >= s.Length || s[pos] != c) throw Err("'" + c + "' erwartet"); pos++; }

            public Dictionary<string, object> ParseObject()
            {
                if (s.Length > 0 && s[0] == '\uFEFF') pos = 1;
                var r = new Dictionary<string, object>(); Expect('{'); Ws();
                if (pos < s.Length && s[pos] == '}') { pos++; End(); return r; }
                while (true)
                {
                    Ws(); string k = Str(); Expect(':');
                    object? v = Value(); if (v != null) r[k] = v;
                    Ws();
                    if (pos >= s.Length) throw Err("Ende unerwartet");
                    if (s[pos] == ',') { pos++; continue; }
                    if (s[pos] == '}') { pos++; break; }
                    throw Err("',' oder '}' erwartet");
                }
                End(); return r;
            }
            void End() { Ws(); if (pos != s.Length) throw Err("Text nach dem Objekt"); }

            string Str()
            {
                Ws(); if (pos >= s.Length || s[pos] != '"') throw Err("Text erwartet");
                pos++; var sb = new StringBuilder();
                while (pos < s.Length)
                {
                    char c = s[pos++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    if (pos >= s.Length) break;
                    char x = s[pos++];
                    switch (x)
                    {
                        case '"': sb.Append('"'); break; case '\\': sb.Append('\\'); break; case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break; case 't': sb.Append('\t'); break; case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break; case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (pos + 4 > s.Length || !ushort.TryParse(s.Substring(pos, 4), NumberStyles.AllowHexSpecifier, Inv, out ushort u)) throw Err("ungueltiges \\u");
                            sb.Append((char)u); pos += 4; break;
                        default: throw Err("ungueltige Escape Folge");
                    }
                }
                throw Err("Text nicht beendet");
            }

            object? Value()
            {
                Ws(); if (pos >= s.Length) throw Err("Wert erwartet");
                char c = s[pos];
                if (c == '[')
                {
                    pos++; var l = new List<object>(); Ws();
                    if (pos < s.Length && s[pos] == ']') { pos++; return l; }
                    while (true)
                    {
                        object? v = Scalar(); if (v == null) throw Err("null im Array nicht erlaubt"); l.Add(v); Ws();
                        if (pos >= s.Length) throw Err("Ende unerwartet");
                        if (s[pos] == ',') { pos++; continue; }
                        if (s[pos] == ']') { pos++; return l; }
                        throw Err("',' oder ']' erwartet");
                    }
                }
                return Scalar();
            }

            object? Scalar()
            {
                Ws(); if (pos >= s.Length) throw Err("Wert erwartet");
                if (Lit("true")) return true;
                if (Lit("false")) return false;
                if (Lit("null")) return null;
                int st = pos;
                while (pos < s.Length && "+-0123456789.eE".IndexOf(s[pos]) >= 0) pos++;
                if (pos == st) throw Err("unerwartetes Zeichen '" + s[pos] + "'");
                if (!double.TryParse(s.Substring(st, pos - st), NumberStyles.Float, Inv, out double d) || double.IsInfinity(d) || double.IsNaN(d))
                { pos = st; throw Err("ungueltige Zahl"); }
                return d;
            }
            bool Lit(string w)
            {
                if (string.CompareOrdinal(s, pos, w, 0, w.Length) != 0) return false;
                pos += w.Length; return true;
            }
        }
    }
}
