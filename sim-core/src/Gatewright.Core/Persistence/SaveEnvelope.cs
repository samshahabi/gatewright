#nullable disable
using System;
using System.Globalization;
using System.Text;

namespace Gatewright.Core.Persistence
{
    /// <summary>Save file wrapper: {"Version":1,"SavedAtUtcMs":n,"State":"json string"}. Own writer and reader, no external JSON library.</summary>
    public sealed class SaveEnvelope
    {
        public const int CurrentVersion = 1;
        public int Version = CurrentVersion;
        public long SavedAtUtcMs;
        public string State = "";

        public string ToJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"Version\":").Append(Version.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"SavedAtUtcMs\":").Append(SavedAtUtcMs.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"State\":");
            WriteString(sb, State);
            sb.Append('}');
            return sb.ToString();
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        /// <summary>Returns false on any malformed input. Unknown keys are skipped.</summary>
        public static bool TryParse(string text, out SaveEnvelope env)
        {
            env = new SaveEnvelope();
            if (text == null) return false;
            try
            {
                int i = 0;
                bool hasV = false, hasT = false, hasS = false;
                Ws(text, ref i);
                if (i >= text.Length || text[i] != '{') return false;
                i++;
                Ws(text, ref i);
                if (i < text.Length && text[i] == '}') return false;
                while (true)
                {
                    Ws(text, ref i);
                    string key = ReadString(text, ref i);
                    Ws(text, ref i);
                    if (i >= text.Length || text[i] != ':') return false;
                    i++;
                    Ws(text, ref i);
                    if (key == "Version") { env.Version = (int)ReadLong(text, ref i); hasV = true; }
                    else if (key == "SavedAtUtcMs") { env.SavedAtUtcMs = ReadLong(text, ref i); hasT = true; }
                    else if (key == "State") { env.State = ReadString(text, ref i); hasS = true; }
                    else SkipValue(text, ref i);
                    Ws(text, ref i);
                    if (i >= text.Length) return false;
                    if (text[i] == ',') { i++; continue; }
                    if (text[i] == '}') { i++; break; }
                    return false;
                }
                Ws(text, ref i);
                if (i != text.Length) return false;
                return hasV && hasT && hasS && env.Version >= 1 && env.State.Length > 0;
            }
            catch (FormatException) { return false; }
            catch (OverflowException) { return false; }
        }

        static void Ws(string t, ref int i) { while (i < t.Length && (t[i] == ' ' || t[i] == '\t' || t[i] == '\r' || t[i] == '\n' || t[i] == '\uFEFF')) i++; }

        static long ReadLong(string t, ref int i)
        {
            int s = i;
            if (i < t.Length && t[i] == '-') i++;
            while (i < t.Length && t[i] >= '0' && t[i] <= '9') i++;
            if (i == s) throw new FormatException();
            return long.Parse(t.Substring(s, i - s), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }

        static string ReadString(string t, ref int i)
        {
            if (i >= t.Length || t[i] != '"') throw new FormatException();
            i++;
            var sb = new StringBuilder();
            while (true)
            {
                if (i >= t.Length) throw new FormatException();
                char c = t[i++];
                if (c == '"') break;
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= t.Length) throw new FormatException();
                char e = t[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 > t.Length) throw new FormatException();
                        sb.Append((char)int.Parse(t.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: throw new FormatException();
                }
            }
            return sb.ToString();
        }

        static void SkipValue(string t, ref int i)
        {
            if (i >= t.Length) throw new FormatException();
            if (t[i] == '"') { ReadString(t, ref i); return; }
            if (t[i] == '{' || t[i] == '[')
            {
                int depth = 0;
                while (i < t.Length)
                {
                    char c = t[i];
                    if (c == '"') { ReadString(t, ref i); continue; }
                    i++;
                    if (c == '{' || c == '[') depth++;
                    else if (c == '}' || c == ']') { depth--; if (depth == 0) return; }
                }
                throw new FormatException();
            }
            int s = i;
            while (i < t.Length && t[i] != ',' && t[i] != '}' && t[i] != ']' && t[i] != ' ' && t[i] != '\n' && t[i] != '\r' && t[i] != '\t') i++;
            if (i == s) throw new FormatException();
        }
    }
}
