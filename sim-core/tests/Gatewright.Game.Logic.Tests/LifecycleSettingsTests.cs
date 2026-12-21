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

            test("Willkommen: Werbe Knopf ueber OfflineAdController", () =>
            {
                var m = WelcomeSheetModel.Create(5.5, 4, 12345, 7, true, false, 4, 8, true);
                ok(m.AdVisible && !m.AdEnabled, "ohne Dienst sichtbar, aus");
                m.WithAd(true, false);
                ok(m.AdEnabled && m.AdText == "Länger sammeln, Werbung ansehen", "bereit: an");
                m.WithAd(false, true);
                ok(!m.AdEnabled && m.AdText == "Werbung läuft", "laeuft: aus");
                m.WithAd(true, false);
                var small = WelcomeSheetModel.Create(2, 2, 100, 0, false, false, 4, 8, true).WithAd(true, false);
                ok(!small.AdVisible && !small.AdEnabled, "ohne Maximum nie sichtbar, auch mit Dienst");
                var full = WelcomeSheetModel.Create(9, 4, 100, 0, true, false, 8, 8, true).WithAd(true, false);
                ok(!full.AdVisible && !full.AdEnabled, "Werbung bringt nichts: unsichtbar");

                var after = m.AfterAd(1.5, 5000, 2);
                ok(!after.AdVisible && !after.AdEnabled && after.AdExtraHours == 0, "danach kein Knopf");
                ok(after.Lines[1].Value == "5,5 Std.", "Angerechnet jetzt " + after.Lines[1].Value);
                ok(after.Lines[2].Value == "+17,3K", "Gold mit Nachschlag " + after.Lines[2].Value);
                ok(after.Lines[3].Value == "+9", "Wellen mit Nachschlag " + after.Lines[3].Value);
                ok(after.Notice == "", "alles angerechnet, kein Maximum Hinweis: " + after.Notice);
                var big = WelcomeSheetModel.Create(20, 4, 1, 0, true, false, 4, 8, true).AfterAd(4, 10, 0);
                ok(big.Lines[1].Value == "8 Std." && big.Notice.StartsWith("Maximum erreicht") && big.Notice.Contains("8"), "weiter am Maximum: " + big.Notice);
                ok(m.AfterAd(0, 10, 1) == m, "ohne Stunden unveraendert");

                // Mit echtem Controller: Completed liefert die Werte fuer AfterAd.
                var g = new GameState(new GatewrightParams(), new EraParams()) { PlayerMode = true };
                g.Own = new[] { 60, 40, 20, 5, 0 }; g.Mgr = new[] { true, true, true, false, false };
                g.Lw = 12; g.Lt = 12; g.Lg = 6;
                string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gatewright-welcome-" + Guid.NewGuid().ToString("N"));
                System.IO.Directory.CreateDirectory(dir);
                SaveService.Save(dir, g, T0);
                OfflineReport r;
                var g2 = SaveService.LoadOrNew(dir, new GatewrightParams(), new EraParams(), T0.AddHours(10), false, out r);
                System.IO.Directory.Delete(dir, true);
                int saves = 0;
                var ads = new FakeRewardedAds();
                var c = new OfflineAdController(() => g2, ads, () => saves++);
                c.OnOfflineReport(r);
                var w = WelcomeSheetModel.Create(r.HoursReal, r.HoursCredited, r.GoldEarned, r.WavesAdvanced, r.Capped, r.ClockWentBackwards,
                    g2.P.OffCapH, g2.P.AdCapH, true).WithAd(c.CanShow, c.IsShowing);
                ok(w.AdVisible && w.AdEnabled && Math.Abs(w.AdExtraHours - c.ExtraHours) < 1e-9, "Modell und Controller einig");
                OfflineAdOutcome o = null;
                ok(c.Request(x => o = x) && o.Applied && saves == 1, "Werbung verbucht und gespeichert");
                var w2 = w.AfterAd(o.HoursExtra, o.GoldEarned, o.WavesAdvanced).WithAd(c.CanShow, c.IsShowing);
                ok(!w2.AdVisible && !w2.AdEnabled, "Knopf weg");
                ok(w2.Lines[1].Value == NumberFormat.Hours(r.HoursCredited + o.HoursExtra), "Angerechnet aktualisiert");
            });

            test("Zuruecksetzen: doppelte Bestaetigung", () =>
            {
                const float wait = ResetConfirmFlow.StepLockSeconds + 0.01f;
                var f = new ResetConfirmFlow();
                ok(f.ButtonText == "Spielstand zurücksetzen" && !f.Asking, "Start");
                ok(!f.Press() && f.Step == ResetStep.AskFirst && f.QuestionText.Length > 0, "erste Frage");
                f.Tick(wait);
                ok(!f.Press() && f.Step == ResetStep.AskSecond && f.ButtonText == "Endgültig löschen", "zweite Frage");
                f.Tick(wait);
                ok(f.Press() && f.Step == ResetStep.Idle, "dritter Druck loescht");
                f.Press(); f.Cancel();
                ok(!f.Asking && !f.Locked && !f.Press(), "Abbrechen setzt zurueck");
                f.Cancel();
                ok(!f.Press(), "erste Frage"); f.Tick(wait);
                ok(!f.Press(), "zweite Frage"); f.Tick(wait);
                ok(f.Press(), "nach Abbruch wieder zwei Fragen");
            });

            test("Zuruecksetzen: Sperrzeit gegen schnellen Dreifachtipp", () =>
            {
                ok(ResetConfirmFlow.StepLockSeconds >= 0.3f && ResetConfirmFlow.StepLockSeconds <= 1f, "Sperrzeit");
                var f = new ResetConfirmFlow();
                ok(!f.Press() && !f.Press() && !f.Press(), "Dreifachtipp loescht nicht");
                ok(f.Step == ResetStep.AskFirst && f.Locked, "bleibt bei der ersten Frage, gesperrt");
                ok(!SettingsPanelModel.Create(null, null, f).ResetEnabled, "Knopf waehrend der Sperre aus");
                f.Tick(ResetConfirmFlow.StepLockSeconds * 0.5f);
                ok(!f.Press() && f.Step == ResetStep.AskFirst, "halbe Sperrzeit reicht nicht");
                f.Tick(ResetConfirmFlow.StepLockSeconds);
                ok(!f.Locked && SettingsPanelModel.Create(null, null, f).ResetEnabled, "danach frei");
                ok(!f.Press() && f.Step == ResetStep.AskSecond && f.Locked, "zweite Frage, wieder gesperrt");
                ok(!f.Press() && f.Step == ResetStep.AskSecond, "zu schnell");
                f.Tick(float.NaN); f.Tick(-1f);
                ok(f.Locked, "NaN und negativ zaehlen nicht");
                f.Tick(ResetConfirmFlow.StepLockSeconds);
                ok(f.Press() && f.Step == ResetStep.Idle && !f.Locked, "erst jetzt loeschen");
            });

            test("Einstellungen: Käufe wiederherstellen", () =>
            {
                var off = RestoreButtonModel.Create(false, false, RestoreOutcome.None);
                ok(!off.Enabled && off.Text == "Käufe wiederherstellen", "Dienst nicht bereit: aus");
                var on = RestoreButtonModel.Create(true, false, RestoreOutcome.None);
                ok(on.Enabled && on.Text == "Käufe wiederherstellen", "bereit: an");
                ok(!RestoreButtonModel.Create(true, true, RestoreOutcome.None).Enabled, "laeuft: aus");
                ok(RestoreButtonModel.FromResult(2, true) == RestoreOutcome.Restored, "wiederhergestellt");
                ok(RestoreButtonModel.FromResult(0, true) == RestoreOutcome.NothingNew, "nichts Neues");
                ok(RestoreButtonModel.FromResult(3, false) == RestoreOutcome.Failed, "Fehler");
                ok(RestoreButtonModel.Create(true, false, RestoreOutcome.Failed).Text.Contains("fehlgeschlagen"), "Fehlertext");
                var pm = SettingsPanelModel.Create(null, "1", new ResetConfirmFlow(), on);
                ok(pm.RestoreEnabled && pm.RestoreText == on.Text, "Panel uebernimmt Knopf");
                ok(!SettingsPanelModel.Create(null, "1", new ResetConfirmFlow()).RestoreEnabled, "ohne Modell aus");
                // Angeschlossen an PurchaseController.Restore
                var store = new FakePurchases();
                store.SetStatus(ProductIds.AdsFree, ProductStatus.Owned);
                var pc = new PurchaseController(store, new Entitlements(), null);
                ok(pc.CanRestore && !pc.Restoring, "bereit");
                RestoreOutcome got = RestoreOutcome.None;
                ok(pc.Restore((added, success) => got = RestoreButtonModel.FromResult(added, success)), "gestartet");
                ok(got == RestoreOutcome.Restored && pc.Entitlements.Has(ProductIds.AdsFree), "adsfree zurueck");
                ok(pc.Restore((added, success) => got = RestoreButtonModel.FromResult(added, success)) && got == RestoreOutcome.NothingNew, "zweites Mal nichts Neues");
                var down = new PurchaseController(new NullPurchases(), new Entitlements(), null);
                ok(!down.CanRestore && !down.Restore(null), "Null Dienst: nicht moeglich");
                foreach (string t in new[] { GameTexts.SettingsRestore, GameTexts.SettingsRestoreBusy, GameTexts.SettingsRestoreDone, GameTexts.SettingsRestoreNone, GameTexts.SettingsRestoreFailed })
                    ok(!t.Contains("-") && !t.Contains("\u2013") && !t.Contains("\u2014"), "keine Striche " + t);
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
                    UiRect[] parts = { s.Title, s.SoundRow, s.VibrationRow, s.Info, s.Restore, s.Question, s.Reset, s.Close };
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
