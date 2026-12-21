using System;
using System.IO;
using Gatewright.Core;
using Gatewright.Core.Persistence;

namespace Gatewright.Core.Tests
{
    public static class PersistenceTests
    {
        static readonly DateTime T0 = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        static string NewDir() { return Path.Combine(Path.GetTempPath(), "gw_" + Guid.NewGuid().ToString("N")); }
        static void Cleanup(string d) { try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch (IOException) { } }

        static GameState Prepared()
        {
            var g = new GameState(new GatewrightParams(), EraParams.B) { PlayerMode = true };
            g.Own = new[] { 20, 15, 10, 5, 3 };
            g.Mgr = new[] { true, true, true, true, true };
            g.Lw = 3; g.Lt = 2; g.Lg = 2; g.Gold = 12345;
            return g;
        }

        static GameState Load(string dir, DateTime now, bool ad, out OfflineReport r)
        {
            return SaveService.LoadOrNew(dir, new GatewrightParams(), EraParams.B, now, ad, out r);
        }

        static void WithDir(Action<string> body)
        {
            string d = NewDir();
            try { body(d); } finally { Cleanup(d); }
        }

        public static void Run(Action<string, Action> test, Action<bool, string> assertTrue)
        {
            test("Persistenz: neues Spiel ohne Datei", () => WithDir(d =>
            {
                OfflineReport r; var g = Load(d, T0, false, out r);
                assertTrue(r == null, "report null");
                assertTrue(g.PlayerMode, "PlayerMode true");
                assertTrue(g.Own[0] == 1 && g.Gold == 0, "frischer Zustand");
            }));

            test("Persistenz: Roundtrip Speichern und Laden", () => WithDir(d =>
            {
                var g = Prepared();
                assertTrue(SaveService.Save(d, g, T0), "Save true");
                OfflineReport r; var h = Load(d, T0, false, out r);
                assertTrue(r != null && r.HoursCredited == 0, "report ohne Wirkung");
                assertTrue(h.Gold == g.Gold && h.Own[4] == 3 && h.Mgr[2] && h.Lw == 3 && h.PlayerMode, "Felder gleich");
                assertTrue(h.P != null && h.E != null, "P und E gesetzt");
            }));

            test("Persistenz: Offline Gutschrift nach 2 Stunden", () => WithDir(d =>
            {
                var g = Prepared(); SaveService.Save(d, g, T0);
                OfflineReport r; var h = Load(d, T0.AddHours(2), false, out r);
                assertTrue(Math.Abs(r.HoursReal - 2.0) < 1e-6 && Math.Abs(r.HoursCredited - 2.0) < 1e-6, "Stunden 2");
                assertTrue(!r.Capped && !r.ClockWentBackwards, "keine Flags");
                assertTrue(r.GoldEarned > 0 && h.EarnO > g.EarnO, "Gold steigt: " + r.GoldEarned);
                assertTrue(r.WavesAdvanced >= 0, "Wellen nicht negativ");
            }));

            test("Persistenz: Cap 4 Stunden ohne Ad", () => WithDir(d =>
            {
                SaveService.Save(d, Prepared(), T0);
                OfflineReport r; var h = Load(d, T0.AddHours(10), false, out r);
                assertTrue(r.Capped && Math.Abs(r.HoursCredited - 4.0) < 1e-6 && Math.Abs(r.HoursReal - 10.0) < 1e-6, "Cap 4");
                // gleiche Gutschrift wie bei genau 4 Stunden
                OfflineReport r4; Load(d, T0.AddHours(4), false, out r4);
                assertTrue(Math.Abs(r.GoldEarned - r4.GoldEarned) < 1e-6, "Gold wie bei 4h");
            }));

            test("Persistenz: Cap 8 Stunden mit Ad", () => WithDir(d =>
            {
                SaveService.Save(d, Prepared(), T0);
                OfflineReport r; Load(d, T0.AddHours(20), true, out r);
                assertTrue(r.Capped && Math.Abs(r.HoursCredited - 8.0) < 1e-6, "Cap 8");
                OfflineReport r6; Load(d, T0.AddHours(6), true, out r6);
                assertTrue(!r6.Capped && Math.Abs(r6.HoursCredited - 6.0) < 1e-6, "6h nicht gekappt");
            }));

            test("Persistenz: Uhr zurueckgestellt", () => WithDir(d =>
            {
                var g = Prepared(); SaveService.Save(d, g, T0);
                OfflineReport r; var h = Load(d, T0.AddHours(-3), false, out r);
                assertTrue(r.ClockWentBackwards && r.HoursReal == 0 && r.HoursCredited == 0 && r.GoldEarned == 0, "keine Gutschrift");
                assertTrue(h.Gold == g.Gold, "Zustand unveraendert");
            }));

            test("Persistenz: SavedAt in der Zukunft", () => WithDir(d =>
            {
                SaveService.Save(d, Prepared(), T0.AddDays(400));
                OfflineReport r; Load(d, T0, true, out r);
                assertTrue(r.ClockWentBackwards && r.HoursCredited == 0 && r.WavesAdvanced == 0, "Zukunft ohne Wirkung");
            }));

            test("Persistenz: unter 60 Sekunden ohne Wirkung", () => WithDir(d =>
            {
                var g = Prepared(); SaveService.Save(d, g, T0);
                OfflineReport r; var h = Load(d, T0.AddSeconds(59), false, out r);
                assertTrue(r != null && r.HoursCredited == 0 && r.GoldEarned == 0 && !r.Capped, "ohne Wirkung");
                assertTrue(h.Gold == g.Gold && h.EarnO == g.EarnO, "Offline nicht aufgerufen");
                OfflineReport r2; Load(d, T0.AddSeconds(61), false, out r2);
                assertTrue(r2.HoursCredited > 0, "ueber 60 s zaehlt");
            }));

            test("Persistenz: defekte Hauptdatei, gutes Backup", () => WithDir(d =>
            {
                var g = Prepared();
                SaveService.Save(d, g, T0);
                g.Meta = 5; SaveService.Save(d, g, T0.AddMinutes(1));
                File.WriteAllText(Path.Combine(d, "save.json"), "{kaputt");
                OfflineReport r; var h = Load(d, T0.AddMinutes(1), false, out r);
                assertTrue(r != null && h.Meta == 0, "Backup Stand geladen");
                assertTrue(File.ReadAllText(Path.Combine(d, "save.json")) == "{kaputt", "defekte Datei nicht ueberschrieben");
                // naechste Speicherung ersetzt Hauptdatei, gutes Backup bleibt
                assertTrue(SaveService.Save(d, h, T0.AddMinutes(2)), "Save");
                OfflineReport r2; var h2 = Load(d, T0.AddMinutes(2), false, out r2);
                assertTrue(r2 != null && h2.Meta == 0, "wieder lesbar");
            }));

            test("Persistenz: beide Dateien defekt", () => WithDir(d =>
            {
                Directory.CreateDirectory(d);
                File.WriteAllText(Path.Combine(d, "save.json"), "muell");
                File.WriteAllText(Path.Combine(d, "save.json.bak"), "{\"Version\":1,\"SavedAtUtcMs\":5,\"State\":\"nicht json\"}");
                OfflineReport r; var g = Load(d, T0, false, out r);
                assertTrue(r == null && g.PlayerMode && g.Own[0] == 1, "neues Spiel");
                assertTrue(File.ReadAllText(Path.Combine(d, "save.json")) == "muell", "nichts ueberschrieben");
            }));

            test("Persistenz: hoehere unbekannte Version bei kaputtem State", () => WithDir(d =>
            {
                Directory.CreateDirectory(d);
                File.WriteAllText(Path.Combine(d, "save.json"), "{\"Version\":99,\"SavedAtUtcMs\":5,\"State\":\"x\",\"Neu\":{\"a\":[1,2]}}");
                OfflineReport r; var g = Load(d, T0, false, out r);
                assertTrue(r == null && g.PlayerMode, "neues Spiel im Speicher");
                assertTrue(File.ReadAllText(Path.Combine(d, "save.json")).Contains("99"), "Datei bleibt");
            }));

            test("Persistenz: Temp Datei bleibt nicht liegen", () => WithDir(d =>
            {
                SaveService.Save(d, Prepared(), T0); SaveService.Save(d, Prepared(), T0.AddSeconds(5));
                foreach (var f in Directory.GetFiles(d)) assertTrue(!f.EndsWith(".tmp"), "tmp gefunden: " + f);
            }));

            test("Persistenz: wiederholtes Speichern erzeugt Backup", () => WithDir(d =>
            {
                var g = Prepared(); SaveService.Save(d, g, T0);
                assertTrue(!File.Exists(Path.Combine(d, "save.json.bak")), "erste Speicherung ohne bak");
                g.Gold = 999; SaveService.Save(d, g, T0.AddSeconds(30));
                assertTrue(File.Exists(Path.Combine(d, "save.json.bak")), "bak vorhanden");
                assertTrue(File.Exists(Path.Combine(d, "save.json")), "main vorhanden");
            }));

            test("Persistenz: Verzeichnis fehlt wird angelegt", () =>
            {
                string root = NewDir();
                string d = Path.Combine(root, "a", "b");
                try
                {
                    assertTrue(SaveService.Save(d, Prepared(), T0), "Save true");
                    assertTrue(File.Exists(Path.Combine(d, "save.json")), "Datei da");
                }
                finally { Cleanup(root); }
            });

            test("Persistenz: IO Fehler gibt false, ungueltiges Argument wirft", () => WithDir(d =>
            {
                Directory.CreateDirectory(d);
                string blocker = Path.Combine(d, "file");
                File.WriteAllText(blocker, "x");
                assertTrue(!SaveService.Save(Path.Combine(blocker, "sub"), Prepared(), T0), "false bei IO Fehler");
                bool threw = false;
                try { SaveService.Save("", Prepared(), T0); } catch (ArgumentException) { threw = true; }
                assertTrue(threw, "leeres dir wirft");
                threw = false;
                try { SaveService.Save(d, null, T0); } catch (ArgumentNullException) { threw = true; }
                assertTrue(threw, "null State wirft");
            }));

            test("Persistenz: Umschlag Escaping und Unicode", () =>
            {
                string s = "a\"b\\c\n\t\u0001\u00e4\u20ac\ud83d\ude00/";
                var env = new SaveEnvelope { SavedAtUtcMs = -5, State = s };
                SaveEnvelope back;
                assertTrue(SaveEnvelope.TryParse(env.ToJson(), out back), "parse");
                assertTrue(back.State == s && back.SavedAtUtcMs == -5 && back.Version == 1, "gleich");
                assertTrue(!SaveEnvelope.TryParse("{\"Version\":1,\"SavedAtUtcMs\":1,\"State\":\"abc", out back), "abgeschnitten");
            });

            test("Persistenz: Gutschrift im Speicher wie beim Laden", () => WithDir(d =>
            {
                var g = Prepared(); SaveService.Save(d, g, T0);
                OfflineReport rl; var h = Load(d, T0.AddHours(2), false, out rl);
                var m = Prepared();
                var rm = SaveService.ApplyOfflineSince(m, OfflineClock.ToUnixMs(T0), new GatewrightParams(), T0.AddHours(2), false);
                assertTrue(Math.Abs(rm.HoursCredited - rl.HoursCredited) < 1e-9 && rm.WavesAdvanced == rl.WavesAdvanced, "gleicher Bericht");
                assertTrue(Math.Abs(m.Gold - h.Gold) < 1e-6 && m.Wave == h.Wave, "gleicher Zustand");
            }));

            test("Persistenz: Gutschrift im Speicher, Cap, kurz und Uhr zurueck", () =>
            {
                var p = new GatewrightParams();
                long t0 = OfflineClock.ToUnixMs(T0);
                var a = Prepared();
                var ra = SaveService.ApplyOfflineSince(a, t0, p, T0.AddHours(p.OffCapH + 3), false);
                assertTrue(ra.Capped && Math.Abs(ra.HoursCredited - p.OffCapH) < 1e-9, "Cap ohne Ad");
                var ad = Prepared();
                var rad = SaveService.ApplyOfflineSince(ad, t0, p, T0.AddHours(p.AdCapH + 3), true);
                assertTrue(rad.Capped && Math.Abs(rad.HoursCredited - p.AdCapH) < 1e-9, "Cap mit Ad");
                var s = Prepared(); double gold = s.Gold;
                var rs = SaveService.ApplyOfflineSince(s, t0, p, T0.AddSeconds(30), false);
                assertTrue(rs.HoursCredited == 0 && s.Gold == gold, "unter einer Minute nichts");
                var b = Prepared(); gold = b.Gold;
                var rb = SaveService.ApplyOfflineSince(b, t0, p, T0.AddHours(-1), false);
                assertTrue(rb.ClockWentBackwards && rb.HoursCredited == 0 && b.Gold == gold, "Uhr zurueck nichts");
            });

            test("Persistenz: Loeschen entfernt Hauptdatei und Backup", () => WithDir(d =>
            {
                var g = Prepared();
                SaveService.Save(d, g, T0); SaveService.Save(d, g, T0);
                assertTrue(File.Exists(Path.Combine(d, SaveService.FileName)) && File.Exists(Path.Combine(d, SaveService.FileName + ".bak")), "beide da");
                File.WriteAllText(Path.Combine(d, "settings.json"), "{}");
                assertTrue(SaveService.Delete(d), "Delete true");
                assertTrue(!File.Exists(Path.Combine(d, SaveService.FileName)) && !File.Exists(Path.Combine(d, SaveService.FileName + ".bak")), "beide weg");
                assertTrue(File.Exists(Path.Combine(d, "settings.json")), "andere Dateien bleiben");
                OfflineReport r; var h = Load(d, T0.AddHours(1), false, out r);
                assertTrue(r == null && h.Gold == 0 && h.PlayerMode, "danach neues Spiel");
                assertTrue(SaveService.Delete(Path.Combine(d, "gibtsnicht")), "fehlender Ordner ok");
            }));

            test("Persistenz: Kultur unabhaengig", () =>
            {
                var old = System.Threading.Thread.CurrentThread.CurrentCulture;
                try
                {
                    System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                    string d = NewDir();
                    try
                    {
                        var g = Prepared(); g.Gold = 1234.5;
                        assertTrue(SaveService.Save(d, g, T0), "Save");
                        OfflineReport r; var h = Load(d, T0, false, out r);
                        assertTrue(h.Gold == 1234.5, "Gold gleich");
                    }
                    finally { Cleanup(d); }
                }
                finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
            });
        }
    }
}
