#nullable disable
using System;
using System.IO;
using System.Text;

namespace Gatewright.Core.Persistence
{
    public sealed class OfflineReport
    {
        public double HoursReal;        // real absence, negative time corrected to 0
        public double HoursCredited;    // after cap (OffCapH, with ad AdCapH), before OfflineEff
        public double GoldEarned;       // EarnO difference
        public int WavesAdvanced;       // Wave difference, never negative
        public bool Capped;             // real time exceeded the cap
        public bool ClockWentBackwards; // clock set back or SavedAt in the future
    }

    public static class SaveService
    {
        public const string FileName = "save.json";
        const string BakName = "save.json.bak";
        const string TmpName = "save.json.tmp";

        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        /// <summary>Loads main file, then .bak, else a new game (PlayerMode true, report null).
        /// A file with a higher unknown version is tried like any other and treated as corrupt if it does not load.
        /// Nothing is written here, so a damaged file stays until the next successful Save.</summary>
        public static GameState LoadOrNew(string dir, GatewrightParams p, EraParams e, DateTime utcNow, bool adBoost, out OfflineReport report)
        {
            report = null;
            if (p == null) throw new ArgumentNullException("p");
            if (e == null) throw new ArgumentNullException("e");
            if (!string.IsNullOrEmpty(dir))
            {
                foreach (string name in new[] { FileName, BakName })
                {
                    GameState g; SaveEnvelope env;
                    if (TryRead(Path.Combine(dir, name), p, e, out g, out env))
                    {
                        report = ApplyOffline(g, env.SavedAtUtcMs, p, utcNow, adBoost);
                        return g;
                    }
                }
            }
            var fresh = new GameState(p, e);
            fresh.PlayerMode = true;
            return fresh;
        }

        /// <summary>Atomic save. Returns false on IO errors, throws only for invalid arguments.</summary>
        public static bool Save(string dir, GameState g, DateTime utcNow)
        {
            if (string.IsNullOrEmpty(dir)) throw new ArgumentException("dir");
            if (g == null) throw new ArgumentNullException("g");
            try
            {
                var env = new SaveEnvelope { SavedAtUtcMs = OfflineClock.ToUnixMs(utcNow), State = SaveData.Save(g) };
                string json = env.ToJson();
                Directory.CreateDirectory(dir);
                string main = Path.Combine(dir, FileName), bak = Path.Combine(dir, BakName), tmp = Path.Combine(dir, TmpName);
                File.WriteAllText(tmp, json, Utf8);
                // keep the old main as backup only if it is itself readable, so a good .bak is never replaced by garbage
                if (File.Exists(main))
                {
                    if (SaveEnvelope.TryParse(SafeRead(main), out _)) File.Copy(main, bak, true);
                    File.Delete(main);
                }
                File.Move(tmp, main);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (System.Security.SecurityException) { return false; }
            catch (NotSupportedException) { return false; }
        }

        static string SafeRead(string path)
        {
            try { return File.ReadAllText(path, Utf8); } catch (Exception) { return null; }
        }

        static bool TryRead(string path, GatewrightParams p, EraParams e, out GameState g, out SaveEnvelope env)
        {
            g = null; env = null;
            string text = SafeRead(path);
            if (text == null || !SaveEnvelope.TryParse(text, out env)) return false;
            try
            {
                g = SaveData.Load(env.State, p, e);
                return g != null;
            }
            catch (Exception) { g = null; return false; }
        }

        /// <summary>Removes save, backup and temp file. Returns false on IO errors, never throws for a valid dir.
        /// Used by "Spielstand zuruecksetzen"; settings in other files stay.</summary>
        public static bool Delete(string dir)
        {
            if (string.IsNullOrEmpty(dir)) throw new ArgumentException("dir");
            try
            {
                foreach (string name in new[] { FileName, BakName, TmpName })
                {
                    string path = Path.Combine(dir, name);
                    if (File.Exists(path)) File.Delete(path);
                }
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// <summary>Credits the absence since sinceUtcMs to a state in memory (return from background without reload).
        /// Same rules as LoadOrNew: clock backwards or under a minute gives no credit, cap OffCapH (with ad AdCapH).</summary>
        public static OfflineReport ApplyOfflineSince(GameState g, long sinceUtcMs, GatewrightParams p, DateTime utcNow, bool adBoost)
        {
            if (g == null) throw new ArgumentNullException("g");
            if (p == null) throw new ArgumentNullException("p");
            return ApplyOffline(g, sinceUtcMs, p, utcNow, adBoost);
        }

        static OfflineReport ApplyOffline(GameState g, long savedAtMs, GatewrightParams p, DateTime utcNow, bool adBoost)
        {
            bool back;
            double real = OfflineClock.RealHours(savedAtMs, utcNow, out back);
            var r = new OfflineReport { HoursReal = real, ClockWentBackwards = back };
            if (back || OfflineClock.TooShort(real)) return r;
            double cap = OfflineClock.CapHours(p, adBoost);
            r.Capped = real > cap;
            r.HoursCredited = Math.Min(real, cap);
            double gold0 = g.EarnO; int wave0 = g.Wave;
            g.Offline(real, adBoost); // core applies the cap and OfflineEff
            r.GoldEarned = g.EarnO - gold0;
            r.WavesAdvanced = Math.Max(0, g.Wave - wave0);
            return r;
        }
    }
}
