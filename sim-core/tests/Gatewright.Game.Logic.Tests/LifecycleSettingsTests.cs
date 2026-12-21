using System;
using Gatewright.Core;
using Gatewright.Core.Persistence;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    /// <summary>Lebenszyklus (Speichern, Rueckkehr), Einstellungen, Willkommen Fenster und Zuruecksetzen.</summary>
    public static class LifecycleSettingsTests
    {
        const long H = 3600000L;
        static readonly DateTime T0 = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        static GameState Prepared()
        {
            var g = new GameState(new GatewrightParams(), new EraParams()) { PlayerMode = true };
            g.Own = new[] { 20, 15, 10, 5, 3 };
            g.Mgr = new[] { true, true, true, true, true };
            g.Lw = 3; g.Lt = 2; g.Lg = 2; g.Gold = 1000;
            return g;
        }

        public static void Run(Action<string, Action> test, Action<bool, string> ok)
        {
            test("Lebenszyklus: Pause und Fokus speichern nur einmal", () =>
            {
                var l = new AppLifecycle();
                ok(l.Leave(1000), "erstes Verlassen speichert");
                ok(!l.Leave(1200), "zweite Meldung speichert nicht");
                long since;
                ok(l.Return(1000 + 2 * H, out since), "erste Rueckkehr rechnet an");
                ok(since == 1000, "Beginn ist das erste Verlassen");
                ok(!l.Return(1000 + 2 * H, out since), "zweite Rueckkehr nichts");
                ok(!l.IsAway, "wieder da");
            });

            test("Lebenszyklus: Rueckkehr ohne Verlassen rechnet nichts an", () =>
            {
                var l = new AppLifecycle();
                long since;
                ok(!l.Return(5000, out since), "Start Fokus true ohne Verlassen");
            });

            test("Lebenszyklus: live gespielte Zeit zaehlt nicht doppelt", () =>
            {
                var l = new AppLifecycle(1000);
                l.Leave(0);
                for (int i = 0; i < 600; i++) l.Frame(0.5); // 300 s live weitergelaufen
                long since;
                l.Return(600000, out since);
                ok(since == 300000, "Gutschrift erst nach 300 s, ist " + since);
                l.Leave(0);
                for (int i = 0; i < 100; i++) l.Frame(10.0); // mehr live als vergangen
                l.Return(500000, out since);
                ok(since == 500000, "hoechstens jetzt");
                ok(AppLifecycle.CreditStart(0, double.NaN, 100) == 0, "NaN zaehlt nicht");
            });

            test("Lebenszyklus: Uhr zurueck bleibt erkennbar", () =>
            {
                var l = new AppLifecycle();
                l.Leave(10 * H);
                l.Frame(5);
                long since;
                l.Return(9 * H, out since);
                ok(since == 10 * H, "Beginn bleibt beim Verlassen");
                long leave = OfflineClock.ToUnixMs(T0);
                var g2 = Prepared(); double gold = g2.Gold;
                var r2 = SaveService.ApplyOfflineSince(g2, AppLifecycle.CreditStart(leave, 0, leave - H), g2.P, T0.AddHours(-1), false);
                ok(r2.ClockWentBackwards && r2.HoursCredited == 0 && g2.Gold == gold, "Uhr zurueck: keine Gutschrift, Hinweis");
                ok(WelcomeModel.ShouldShow(r2.HoursReal, r2.ClockWentBackwards), "Fenster zeigt den Hinweis");
            });

            test("Lebenszyklus: Abwesenheit wird genau einmal angerechnet", () =>
            {
                var l = new AppLifecycle();
                long leave = OfflineClock.ToUnixMs(T0);
                var g = Prepared();
                l.Leave(leave);
                long since; DateTime now = T0.AddHours(2);
                ok(l.Return(OfflineClock.ToUnixMs(now), out since), "Rueckkehr");
                var r = SaveService.ApplyOfflineSince(g, since, g.P, now, false);
                double afterFirst = g.EarnO;
                ok(Math.Abs(r.HoursCredited - 2.0) < 1e-6 && r.GoldEarned > 0, "2 Stunden angerechnet");
                ok(!l.Return(OfflineClock.ToUnixMs(now), out since), "Fokus true danach: keine zweite Gutschrift");
                ok(g.EarnO == afterFirst, "Gold nur einmal");
            });

            test("Lebenszyklus: Speicherintervall als Parameter", () =>
            {
                var l = new AppLifecycle(5);
                ok(l.SaveIntervalSeconds == 5, "5 s");
                ok(!l.Frame(4) && l.Frame(1.5) && !l.Frame(1), "nach 5 s speichern, dann neu");
                ok(new AppLifecycle().SaveIntervalSeconds == AppLifecycle.DefaultSaveIntervalSeconds, "Standard 20 s");
                ok(new AppLifecycle(0).SaveIntervalSeconds == AppLifecycle.DefaultSaveIntervalSeconds, "0 gibt Standard");
                ok(new AppLifecycle(double.NaN).SaveIntervalSeconds == AppLifecycle.DefaultSaveIntervalSeconds, "NaN gibt Standard");
                ok(l.Quit() && !l.Quit(), "Beenden speichert einmal");
            });

            test("Einstellungen: Standard, Roundtrip, fehlende Felder", () =>
            {
                var d = GameSettings.Defaults();
                ok(d.Sound && d.Vibration, "Standard an");
                var s = new GameSettings { Sound = false, Vibration = true };
                var b = GameSettings.Parse(s.ToJson());
                ok(!b.Sound && b.Vibration, "Roundtrip");
                s = new GameSettings { Sound = true, Vibration = false };
                b = GameSettings.Parse(s.ToJson());
                ok(b.Sound && !b.Vibration, "Roundtrip 2");
                b = GameSettings.Parse("{\"Version\":1,\"Sound\":false}");
                ok(!b.Sound && b.Vibration == GameSettings.DefaultVibration, "fehlendes Feld gibt Standard");
                b = GameSettings.Parse("{\"Version\":0}");
                ok(b.Sound == GameSettings.DefaultSound && b.Vibration == GameSettings.DefaultVibration, "alte Datei ohne Felder");
                ok(GameSettings.Parse(null).Sound && GameSettings.Parse("").Vibration, "leer gibt Standard");
                b = GameSettings.Parse("{\"Sound\": false , \"Vibration\" :false, \"Neu\": 5}");
                ok(!b.Sound && !b.Vibration, "Leerzeichen und unbekannte Felder");
                b = GameSettings.Parse("{\"Sound\":\"kaputt\",\"Vibration\":fals");
                ok(b.Sound && b.Vibration, "kaputte Werte geben Standard");
                var c = s.Clone(); c.Sound = false;
                ok(s.Sound, "Clone ist unabhaengig");
            });

            test("Willkommen: Zeilen, Maximum und Werbe Platzhalter", () =>
            {
                var m = WelcomeSheetModel.Create(5.5, 4, 12345, 7, true, false, 4, 8, true);
                ok(m.Title == "Willkommen zurück", "Titel");
                ok(m.Lines.Count == 4, "vier Zeilen");
                ok(m.Lines[0].Label == "Abwesend" && m.Lines[0].Value == "5,5 Std.", "Abwesend " + m.Lines[0].Value);
                ok(m.Lines[1].Label == "Angerechnet" && m.Lines[1].Value == "4 Std.", "Angerechnet");
                ok(m.Lines[2].Value == "+12,3K" && m.Lines[2].Highlight, "Gold");
                ok(m.Lines[3].Value == "+7", "Wellen");
                ok(m.Notice.StartsWith("Maximum erreicht"), "Hinweis Maximum");
                ok(m.AdVisible && !m.AdEnabled, "Werbung sichtbar, deaktiviert");
                ok(Math.Abs(m.AdExtraHours - 1.5) < 1e-9, "1,5 Std. mehr mit Werbung");
                ok(m.CollectText == "Einsammeln" && m.AdText == "Länger sammeln, Werbung ansehen", "Knoepfe");
                var big = WelcomeSheetModel.Create(20, 4, 1, 0, true, false, 4, 8, true);
                ok(Math.Abs(big.AdExtraHours - 4) < 1e-9 && big.Lines.Count == 3, "hoechstens bis AdCap, ohne Wellen Zeile");
                var small = WelcomeSheetModel.Create(2, 2, 100, 0, false, false, 4, 8, true);
                ok(!small.AdVisible && small.AdExtraHours == 0 && small.Notice == "", "unter dem Cap keine Werbung");
                var back = WelcomeSheetModel.Create(0, 0, 0, 0, false, true, 4, 8, true);
                ok(back.Lines.Count == 0 && back.Notice.Contains("Uhr") && !back.AdVisible, "Uhr zurueck");
                foreach (var x in new[] { m, big, small, back })
                {
                    string all = x.Title + x.Notice + x.AdText;
                    foreach (var line in x.Lines) all += line.Label + line.Value;
                    ok(!all.Contains("\u2013") && !all.Contains("\u2014"), "keine Gedankenstriche");
                }
            });

            test("Zuruecksetzen: doppelte Bestaetigung", () =>
            {
                var f = new ResetConfirmFlow();
                ok(f.ButtonText == "Spielstand zurücksetzen" && !f.Asking, "Start");
                ok(!f.Press() && f.Step == ResetStep.AskFirst && f.QuestionText.Length > 0, "erste Frage");
                ok(!f.Press() && f.Step == ResetStep.AskSecond && f.ButtonText == "Endgültig löschen", "zweite Frage");
                ok(f.Press() && f.Step == ResetStep.Idle, "dritter Druck loescht");
                f.Press(); f.Cancel();
                ok(!f.Asking && !f.Press(), "Abbrechen setzt zurueck");
                f.Press(); f.Cancel();
                ok(!f.Press() && !f.Press() && f.Press(), "nach Abbruch wieder zwei Fragen");
            });

            test("Einstellungen: Panel Modell", () =>
            {
                var f = new ResetConfirmFlow();
                var m = SettingsPanelModel.Create(new GameSettings { Sound = false, Vibration = true }, "0.1.0", f);
                ok(m.SoundValue == "Aus" && m.VibrationValue == "An", "An und Aus");
                ok(m.InfoText.Contains("Arbeitstitel") && m.InfoText.Contains("Version 0.1.0"), "Info");
                ok(m.CloseText == "Fertig" && !m.ResetAsking, "Fertig");
                f.Press();
                m = SettingsPanelModel.Create(null, null, f);
                ok(m.ResetAsking && m.CloseText == "Abbrechen" && m.SoundValue == "An", "fragt, null gibt Standard");
                ok(m.InfoText.Contains("Version unbekannt"), "ohne Version");
            });

            test("Fenster Layout: Karte im Bild, keine Ueberlappung", () =>
            {
                foreach (float w in new[] { 900f, 1170f, 1600f })
                {
                    float h = 2532f;
                    var canvas = new UiRect(0f, 0f, w, h);
                    var s = UiModalLayout.Settings(w, h);
                    ok(canvas.Contains(s.Card), "Einstellungen im Bild w=" + w);
                    var inner = new UiRect(0f, 0f, s.Card.W, s.Card.H);
                    UiRect[] parts = { s.Title, s.SoundRow, s.VibrationRow, s.Info, s.Question, s.Reset, s.Close };
                    foreach (var p in parts) ok(inner.Contains(p), "in der Karte");
                    for (int a = 0; a < parts.Length; a++)
                        for (int b = a + 1; b < parts.Length; b++)
                            ok(!parts[a].Overlaps(parts[b]), "Einstellungen " + a + "/" + b);
                    var wr = UiModalLayout.Welcome(w, h, 4, true, true);
                    ok(canvas.Contains(wr.Card), "Willkommen im Bild w=" + w);
                    var wi = new UiRect(0f, 0f, wr.Card.W, wr.Card.H);
                    ok(wi.Contains(wr.Ad) && wi.Contains(wr.Collect) && !wr.Collect.Overlaps(wr.Ad) && !wr.Notice.Overlaps(wr.Collect), "Knoepfe");
                    var wn = UiModalLayout.Welcome(w, h, 0, true, false);
                    ok(wn.Card.H < wr.Card.H && wn.Ad.H == 0f, "ohne Zeilen und Werbung kleiner");
                    var tb = UiLayoutCalc.TopBar(w);
                    ok(tb.Wave.W > 100f && tb.Gear.Right <= w - UiMetrics.Margin + 0.01f, "Welle hat Platz, Zahnrad rechts w=" + w);
                }
            });
        }
    }
}
