using System;
using Gatewright.Core;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    /// <summary>Ära Reset als Spielerablauf: Dialog Modell, Ablauf und Zeitplan, sichere Ausfuehrung, Layout.</summary>
    public static class EraResetFlowTests
    {
        static GameState Ready()
        {
            var g = new GameState(new GatewrightParams(), new EraParams());
            g.PlayerMode = true;
            g.Own = new[] { 9999, 9999, 9999, 9999, 9999 };
            g.Mgr = new[] { true, true, true, true, true };
            g.EarnA = 1e30;
            g.BossDone = g.TargetEra();
            g.Meta = 20;
            g.Gold = 1e9;
            g.T = 86400.0 * 2;
            return g;
        }

        static bool NoDash(string s)
        {
            return s != null && !s.Contains("-") && !s.Contains("\u2013") && !s.Contains("\u2014");
        }

        static bool Near(double a, double b, double eps) { return Math.Abs(a - b) <= eps; }

        public static void Run(Action<string, Action> test, Action<bool, string> ok)
        {
            // ---------------------------------------------------------------- Dialog Modell
            test("Ära Reset Dialog: Werte aus dem Kern", () =>
            {
                var g = Ready();
                ok(g.CanPrestige(), "Testzustand erlaubt Reset");
                var m = EraResetConfirmModel.Create(g);
                double days = ViewModelBuilder.RunDays(g);
                ok(m.CanConfirm, "darf bestätigen");
                ok(m.NextEra == 2, "nächste Ära 2");
                ok(m.Gain == g.Gain(days) && m.Gain > 0, "Gewinn wie Kern Gain");
                ok(m.SealsBefore == 20 && m.SealsAfter == 20 + m.Gain, "Siegel vorher und nachher");
                ok(Near(m.BonusBefore, g.Gm(), 1e-12) && Near(m.BonusAfter, g.GmAfterRun(days), 1e-12), "Bonus wie Kern");
                ok(m.BonusAfter > m.BonusBefore, "Bonus steigt");
                ok(m.ConfirmText == "Ära 2 beginnen", "Knopf: " + m.ConfirmText);
                ok(m.CancelText == "Abbrechen", "Abbrechen");
                ok(m.Title == "Neue Ära beginnen?", "Titel");
                ok(g.NPrest == 0 && g.Meta == 20, "Modell ändert nichts");
                var copy = Ready(); int realGain = copy.EndRun(days);
                ok(realGain == m.Gain && Near(copy.Gm(), m.BonusAfter, 1e-12), "Vorschau gleich echtem Reset");
            });

            test("Ära Reset Dialog: Texte", () =>
            {
                var g = Ready();
                g.Meta = 10; g.EarnA = 4e8; g.T = 0;
                var m = EraResetConfirmModel.Create(g);
                ok(m.Gain == 6, "Gain 6 (sqrt 40, gerundet ab), ist " + m.Gain);
                ok(m.GainText == "Gewinn: +6 Siegel", m.GainText);
                ok(m.SealsText == "Siegel: 10 auf 16", m.SealsText);
                ok(m.BonusText == "Dauerhafter Bonus: Einkommen x1,5 auf x1,8", m.BonusText);
                ok(m.KeepBody == GameTexts.EraKeepBody && m.ResetBody == GameTexts.EraResetBody, "Bleibt und Zurückgesetzt");
                var c = EraTransitionCardModel.From(m);
                ok(c.Title == "Ära 2 beginnt", c.Title);
                ok(c.Body == "+6 Siegel\nEinkommen dauerhaft x1,8", c.Body);
                foreach (var s in new[] { m.Title, m.SealsText, m.BonusText, m.ConfirmText, m.CancelText, m.KeepBody, m.ResetBody, c.Title })
                    ok(NoDash(s), "ohne Gedankenstrich: " + s);
            });

            test("Ära Reset Dialog: ohne Freigabe und null", () =>
            {
                var g = new GameState(new GatewrightParams(), new EraParams());
                var m = EraResetConfirmModel.Create(g);
                ok(!m.CanConfirm, "frisch nicht bestätigbar");
                var n = EraResetConfirmModel.Create(null);
                ok(!n.CanConfirm && n.NextEra == 2 && n.Gain == 0 && n.BonusAfter == 1.0, "null sicher");
                ok(EraTransitionCardModel.From(null).Title == "", "Karte null");
            });

            // ---------------------------------------------------------------- Ablauf
            test("Ära Reset Ablauf: Öffnen nur mit Freigabe, Abbrechen", () =>
            {
                var f = new EraResetFlow();
                ok(!f.Open(false) && f.Stage == EraFlowStage.Idle, "ohne Freigabe kein Dialog");
                ok(f.Open(true) && f.DialogVisible && f.BlocksInput, "Dialog offen");
                ok(!f.Open(true), "zweites Öffnen ignoriert");
                f.Cancel();
                ok(f.Stage == EraFlowStage.Idle && !f.BlocksInput, "abgebrochen");
                ok(!f.Advance(5f) && f.ResetSignals == 0, "ohne Bestätigung nie Reset");
            });

            test("Ära Reset Ablauf: doppeltes Tippen gibt genau einen Reset", () =>
            {
                var f = new EraResetFlow();
                f.Open(true);
                ok(f.Confirm(true), "erstes Tippen");
                ok(!f.Confirm(true), "zweites Tippen ignoriert");
                ok(!f.Open(true), "Öffnen während Übergang ignoriert");
                int fired = 0;
                for (int i = 0; i < 400; i++) if (f.Advance(1f / 60f)) fired++;
                ok(fired == 1 && f.ResetSignals == 1, "genau ein Reset, ist " + fired);
                ok(f.Stage == EraFlowStage.Idle, "am Ende Idle");
                ok(!f.Confirm(true), "nach Ende kein Bestätigen ohne Dialog");
            });

            test("Ära Reset Ablauf: Bestätigen ohne Freigabe schließt", () =>
            {
                var f = new EraResetFlow();
                f.Open(true);
                ok(!f.Confirm(false) && f.Stage == EraFlowStage.Idle, "geschlossen ohne Reset");
            });

            test("Ära Reset Ablauf: Zeitplan und Deckkraft", () =>
            {
                var f = new EraResetFlow();
                f.Open(true); f.Confirm(true);
                ok(f.CardVisible && f.CardAlpha == 0f && f.TextAlpha == 0f, "Start unsichtbar");
                ok(!f.Advance(EraResetFlow.CoverInSeconds * 0.5f), "halb eingeblendet kein Reset");
                ok(f.CardAlpha > 0.5f && f.CardAlpha < 1f && f.TextAlpha == 0f, "Karte blendet ein, Text noch nicht");
                ok(f.Advance(EraResetFlow.CoverInSeconds * 0.5f + 0.001f), "Reset bei voller Deckung");
                ok(f.Stage == EraFlowStage.Hold && f.CardAlpha == 1f, "Halten, voll deckend");
                ok(f.TitleScale < 1f && f.TitleScale >= EraResetFlow.TitleStartScale, "Titel startet klein");
                f.Advance(EraResetFlow.TitlePopSeconds);
                ok(Near(f.TitleScale, 1f, 1e-4) && f.TextAlpha == 1f, "Titel voll, Text sichtbar");
                f.Advance(EraResetFlow.HoldSeconds - EraResetFlow.TitlePopSeconds - 0.01f);
                ok(f.Stage == EraFlowStage.Hold, "noch Halten");
                f.Advance(0.01f + 1e-4f);
                ok(f.Stage == EraFlowStage.Reveal, "Ausblenden");
                f.Advance(EraResetFlow.RevealSeconds * 0.5f);
                ok(Near(f.CardAlpha, 0.5f, 0.02) && Near(f.TextAlpha, f.CardAlpha, 1e-6), "halb ausgeblendet");
                f.Advance(EraResetFlow.RevealSeconds);
                ok(f.Stage == EraFlowStage.Idle && f.CardAlpha == 0f && !f.BlocksInput, "fertig");
                ok(Near(EraResetFlow.TotalSeconds, 2.6f, 1e-5), "Gesamtdauer 2,6 s");
            });

            test("Ära Reset Ablauf: großer Zeitsprung und ungültige Zeit", () =>
            {
                var f = new EraResetFlow();
                f.Open(true); f.Confirm(true);
                ok(!f.Advance(float.NaN) && !f.Advance(-1f) && !f.Advance(float.PositiveInfinity), "ungültig ändert nichts");
                ok(f.Stage == EraFlowStage.CoverIn && f.StageTime == 0f, "noch am Anfang");
                ok(f.Advance(100f), "Sprung meldet Reset trotzdem einmal");
                ok(f.Stage == EraFlowStage.Idle && f.ResetSignals == 1, "Ablauf beendet");
            });

            test("Ära Reset Ablauf: Abbruch nach fehlgeschlagenem Reset", () =>
            {
                var f = new EraResetFlow();
                f.Open(true); f.Confirm(true);
                ok(f.Advance(EraResetFlow.CoverInSeconds + 0.01f), "Reset gemeldet");
                f.Abort();
                ok(f.Stage == EraFlowStage.Reveal && f.CardAlpha == 1f, "blendet aus");
                f.Advance(EraResetFlow.RevealSeconds + 0.01f);
                ok(f.Stage == EraFlowStage.Idle && f.ResetSignals == 1, "Idle, kein zweiter Reset");
                f.Abort();
                ok(f.Stage == EraFlowStage.Idle, "Abbruch in Idle tut nichts");
            });

            test("Ära Reset Karte: Gewinn aus dem tatsächlichen Ergebnis", () =>
            {
                var g = Ready();
                g.Meta = 10; g.EarnA = 4e8; g.T = 0;
                var f = new EraResetFlow();
                var atTap = EraResetConfirmModel.Create(g);
                ok(f.Open(atTap.CanConfirm) && f.Confirm(atTap.CanConfirm), "bestätigt");
                var preview = EraTransitionCardModel.From(atTap);
                // Während der Karte läuft das Spiel weiter: der echte Gewinn ist höher als beim Tippen.
                g.EarnA = 9e8;
                ok(f.Advance(EraResetFlow.CoverInSeconds + 0.01f), "Reset fällig");
                int gain = EraResetAction.TryReset(g, ViewModelBuilder.RunDays(g), null);
                ok(gain > atTap.Gain, "echter Gewinn " + gain + " größer als beim Tippen " + atTap.Gain);
                ok(f.ResetResult(gain) && f.CardVisible, "Karte bleibt");
                var card = EraTransitionCardModel.FromResult(g, gain);
                ok(card.Title == "Ära 2 beginnt", card.Title);
                ok(card.Body == GameTexts.EraCardBody(gain, g.Gm()) && card.Body.StartsWith("+" + gain + " Siegel"), card.Body);
                ok(card.Body != preview.Body, "nicht die Vorschau vom Tippen");
                ok(NoDash(card.Title), "Titel ohne Striche");
                ok(EraLogic.EraNumber(g) == 2, "Zustand danach Ära 2");
            });

            test("Ära Reset Karte: kein Reset blendet aus", () =>
            {
                var f = new EraResetFlow();
                f.Open(true); f.Confirm(true);
                ok(f.Advance(EraResetFlow.CoverInSeconds + 0.01f), "Reset fällig");
                ok(!f.ResetResult(-1) && f.Stage == EraFlowStage.Reveal, "minus 1: ausblenden");
                ok(EraTransitionCardModel.FromResult(null, 5).Title == "" && EraTransitionCardModel.FromResult(Ready(), -1).Body == "", "leer ohne Ergebnis");
            });

            test("Ära Reset Ablauf: zweiter Durchlauf meldet wieder einen Reset", () =>
            {
                var f = new EraResetFlow();
                for (int k = 0; k < 2; k++) { f.Open(true); f.Confirm(true); f.Advance(10f); }
                ok(f.ResetSignals == 2, "zwei Durchläufe, zwei Resets");
            });

            // ---------------------------------------------------------------- Ausfuehrung und Speichern
            test("Ära Reset Ausführung: genau einmal, Speichern direkt danach", () =>
            {
                var g = Ready();
                double days = ViewModelBuilder.RunDays(g);
                int expected = g.Gain(days);
                int saves = 0; int nprestAtSave = -1; double metaAtSave = -1;
                Action save = () => { saves++; nprestAtSave = g.NPrest; metaAtSave = g.Meta; };
                int gain = EraResetAction.TryReset(g, days, save);
                ok(gain == expected, "Gewinn wie Kern");
                ok(g.NPrest == 1 && g.Meta == 20 + expected, "Reset ausgeführt");
                ok(saves == 1 && nprestAtSave == 1 && metaAtSave == 20 + expected, "nach dem Reset gespeichert");
                ok(g.Gold == 0 && g.Wave == 0 && g.Own[0] == 1, "Lauf zurückgesetzt");
                ok(EraLogic.EraNumber(g) == 2 && EraLogic.BackgroundIndex(g) == 1, "Ära 2, neuer Hintergrund");
                int again = EraResetAction.TryReset(g, ViewModelBuilder.RunDays(g), save);
                ok(again == -1 && g.NPrest == 1 && saves == 1, "zweiter Aufruf ohne Wirkung und ohne Speichern");
            });

            test("Ära Reset Ausführung: ohne Freigabe nichts", () =>
            {
                var g = new GameState(new GatewrightParams(), new EraParams());
                int saves = 0;
                ok(EraResetAction.TryReset(g, 1, () => saves++) == -1 && saves == 0 && g.NPrest == 0, "frisch");
                ok(EraResetAction.TryReset(null, 1, () => saves++) == -1 && saves == 0, "null");
                var r = Ready();
                ok(EraResetAction.TryReset(r, 0, null) > 0 && r.NPrest == 1, "ohne Speicher Aktion möglich");
            });

            test("Ära Reset Ausführung: Spielstand nach Reset im Speicher", () =>
            {
                var g = Ready();
                string saved = null;
                EraResetAction.TryReset(g, ViewModelBuilder.RunDays(g), () => saved = SaveData.Save(g));
                var l = SaveData.Load(saved, new GatewrightParams(), new EraParams());
                ok(l.NPrest == 1 && l.Meta == g.Meta && l.Gold == 0, "geladener Stand ist nach dem Reset");
            });

            // ---------------------------------------------------------------- Layout
            test("Ära Reset Layout: Dialog passt auf gängige Bildschirme", () =>
            {
                float[][] screens = { new[] { 1170f, 2532f }, new[] { 1080f, 1920f }, new[] { 750f, 1334f }, new[] { 1290f, 2796f }, new[] { 2048f, 2732f } };
                foreach (var s in screens)
                {
                    float cw, ch; CanvasMath.CanvasSize(s[0], s[1], out cw, out ch);
                    var r = EraResetLayout.Confirm(cw, ch);
                    var canvas = new UiRect(0f, 0f, cw, ch);
                    ok(canvas.Contains(r.Card), "Karte im Canvas " + s[0]);
                    ok(r.Card.W <= EraResetLayout.MaxCardW + 0.01f, "Breite gedeckelt");
                    var inner = new UiRect(0f, 0f, r.Card.W, r.Card.H);
                    var parts = new[] { r.Title, r.Gain, r.Seals, r.Bonus, r.KeepTitle, r.KeepBody, r.ResetTitle, r.ResetBody, r.Cancel, r.Go };
                    for (int i = 0; i < parts.Length; i++)
                    {
                        ok(inner.Contains(parts[i]), "Teil " + i + " in Karte " + s[0]);
                        for (int j = i + 1; j < parts.Length; j++) ok(!parts[i].Overlaps(parts[j]), "keine Überlappung " + i + "/" + j);
                    }
                    ok(r.Cancel.X < r.Go.X && r.Cancel.Y == r.Go.Y && r.Go.H >= 120f, "Knöpfe nebeneinander, groß genug");
                }
            });

            test("Ära Reset Layout: Vollbild Karte", () =>
            {
                var r = EraResetLayout.Card(1170f, 2532f);
                ok(r.Full.X == 0f && r.Full.Y == 0f && r.Full.W == 1170f && r.Full.H == 2532f, "Vollbild");
                ok(r.Full.Contains(r.Title) && r.Full.Contains(r.Body) && !r.Title.Overlaps(r.Body), "Titel und Text");
                var z = EraResetLayout.Card(0f, float.NaN);
                ok(z.Full.W == CanvasMath.RefWidth && z.Full.H == CanvasMath.RefHeight, "ungültig gibt Referenz");
            });
        }
    }
}
