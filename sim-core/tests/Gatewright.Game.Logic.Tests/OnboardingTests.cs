using System;
using Gatewright.Core;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    /// <summary>Tests des Onboardings (Zustandsmaschine, Speichern, Ziele, Layout).</summary>
    public static class OnboardingTests
    {
        static GameState NewState()
        {
            var g = new GameState(new GatewrightParams(), new EraParams());
            g.PlayerMode = true;
            return g;
        }

        static OnboardingUiState Dorf() { return new OnboardingUiState(UiTab.Dorf, false, 0); }
        static OnboardingUiState Tab(UiTab t) { return new OnboardingUiState(t, false, 0); }
        static OnboardingUiState Sheet(int b) { return new OnboardingUiState(UiTab.Dorf, true, b); }

        /// <summary>Wartezeiten abwarten (Start und Pause).</summary>
        static void Settle(OnboardingMachine m, GameState g, OnboardingUiState ui)
        {
            for (int i = 0; i < 10; i++) m.Update(g, ui, 1.0);
        }

        static bool NoDash(string s)
        {
            return s != null && !s.Contains("-") && !s.Contains("\u2013") && !s.Contains("\u2014");
        }

        public static void Run(Action<string, Action> test, Action<bool, string> ok)
        {
            // ---------------------------------------------------------------- Speichern
            test("Onboarding: Fortschritt Roundtrip", () =>
            {
                var p = new OnboardingProgress { DoneMask = 5, Skipped = true };
                OnboardingProgress q;
                ok(OnboardingProgress.TryParse(p.Serialize(), out q), "parse");
                ok(q.DoneMask == 5 && q.Skipped, "werte");
                ok(p.Serialize() == "onboarding1 5 1", "format " + p.Serialize());
            });
            test("Onboarding: kaputter Text wird abgelehnt", () =>
            {
                OnboardingProgress q;
                ok(!OnboardingProgress.TryParse(null, out q), "null");
                ok(!OnboardingProgress.TryParse("", out q), "leer");
                ok(!OnboardingProgress.TryParse("xyz 1 0", out q), "fremd");
                ok(!OnboardingProgress.TryParse("onboarding1 -1 0", out q), "negativ");
                ok(!OnboardingProgress.TryParse("onboarding1 3 2", out q), "skip 2");
                ok(!OnboardingProgress.TryParse("onboarding1 3", out q), "zu kurz");
                ok(OnboardingProgress.TryParse("onboarding1 255 0\n", out q) && q.DoneMask == OnboardingConfig.AllDoneMask, "fremde Bits gekappt");
            });
            test("Onboarding: fehlender Fortschritt, neuer Spieler bekommt es", () =>
            {
                var p = OnboardingProgress.Load(null, NewState());
                ok(p.DoneMask == 0 && !p.Skipped && !p.Finished, "neu");
                var g = NewState(); g.Wave = 3; g.Wt = 30; g.Gold = 50;
                ok(!OnboardingProgress.Load(null, g).Finished, "nur Wellen und Gold sind kein Fortschritt");
            });
            test("Onboarding: fehlender Fortschritt, bestehender Spielstand gilt als erledigt", () =>
            {
                var a = NewState(); a.NPrest = 1;
                ok(OnboardingProgress.Load(null, a).Finished, "NPrest");
                var b = NewState(); b.Own[0] = 2;
                ok(OnboardingProgress.Load(null, b).Finished, "Stufe");
                var c = NewState(); c.Mgr[0] = true;
                ok(OnboardingProgress.Load("kaputt", c).Finished, "Manager, kaputter Text");
                var d = NewState(); d.Lw = 1;
                ok(OnboardingProgress.Load(null, d).Finished, "Verteidigung");
            });
            test("Onboarding: gespeicherter Fortschritt gewinnt gegen den Spielstand", () =>
            {
                var g = NewState(); g.Own[0] = 10;
                var p = OnboardingProgress.Load("onboarding1 3 0", g);
                ok(p.DoneMask == 3 && !p.Finished, "maske");
                var m = new OnboardingMachine(p);
                g.Gold = 1e9;
                Settle(m, g, Dorf());
                ok(m.Current == OnboardingStep.NewBusiness, "weiter bei Schritt 3: " + m.Current);
            });
            test("Onboarding: Laden per Fortschritt, Spielstand bleibt unverändert", () =>
            {
                var g = NewState(); g.Gold = 1e9; g.Wt = 50;
                string before = SaveData.Save(g);
                var m = new OnboardingMachine(OnboardingProgress.New());
                for (int i = 0; i < 20; i++) { m.Update(g, Dorf(), 1.0); m.Bubble(g, Dorf()); }
                m.Dismiss(); m.SkipAll();
                ok(SaveData.Save(g) == before, "GameState nie geaendert");
            });

            // ---------------------------------------------------------------- Ablauf
            test("Onboarding: Startverzoegerung, dann Schritt 1", () =>
            {
                var g = NewState();
                var m = new OnboardingMachine(OnboardingProgress.New());
                m.Update(g, Dorf(), 0.5);
                ok(m.Current == null, "noch nichts");
                m.Update(g, Dorf(), 0.6);
                ok(m.Current == OnboardingStep.TapFarm, "Schritt 1");
                var b = m.Bubble(g, Dorf());
                ok(b.Text == "Tippe auf den Bauernhof.", b.Text);
                ok(!b.ShowOk, "kein Verstanden");
                ok(b.Target.Kind == HintTargetKind.BuildingRow && b.Target.Index == 0, "Ziel Zeile " + b.Target);
            });
            test("Onboarding: Karte auf, dann sofort Schritt 2, Kauf beendet ihn", () =>
            {
                var g = NewState();
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                bool save = m.Update(g, Sheet(0), 0.0);
                ok(save, "speichern");
                ok(m.Current == OnboardingStep.BuyLevel, "Schritt 2 ohne Pause: " + m.Current);
                var b = m.Bubble(g, Sheet(0));
                ok(b.Target.Kind == HintTargetKind.SheetUpgrade, "Ausbauen Knopf " + b.Target);
                ok(m.Bubble(g, Dorf()).Target.Kind == HintTargetKind.BuildingBuy, "ohne Karte der Kaufen Knopf");
                g.Own[0] = 2;
                ok(m.Update(g, Sheet(0), 0.1), "speichern nach Kauf");
                ok(m.Current == null && m.Progress.IsDone(OnboardingStep.BuyLevel), "fertig");
            });
            test("Onboarding: Tipp in der Dorfszene zaehlt fuer Schritt 1", () =>
            {
                var g = NewState();
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                m.NotifyBuildingTapped(2);
                m.Update(g, Dorf(), 0.1);
                ok(m.Current == OnboardingStep.TapFarm, "anderes Gebaeude zaehlt nicht");
                m.NotifyBuildingTapped(0);
                m.Update(g, Dorf(), 0.1);
                ok(m.Progress.IsDone(OnboardingStep.TapFarm), "Bauernhof zaehlt");
            });
            test("Onboarding: direkter Kauf ueberspringt Schritt 1 und 2 still", () =>
            {
                var g = NewState(); g.Own[0] = 3;
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                ok(m.Progress.IsDone(OnboardingStep.TapFarm) && m.Progress.IsDone(OnboardingStep.BuyLevel), "beide erledigt");
                ok(m.Current == null, "nichts zu zeigen");
            });
            test("Onboarding: Schritt 3 erst mit genug Gold fuer den Steinbruch", () =>
            {
                var g = NewState(); g.Own[0] = 2;
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                ok(m.Current == null, "zu wenig Gold");
                g.Gold = g.CostBusiness(1);
                Settle(m, g, Dorf());
                ok(m.Current == OnboardingStep.NewBusiness, "jetzt");
                var b = m.Bubble(g, Dorf());
                ok(b.ShowOk && b.Text.Contains("Steinbruch"), b.Text);
                ok(b.Target.Kind == HintTargetKind.BuildingBuy && b.Target.Index == 1, "Ziel " + b.Target);
                g.Own[1] = 1;
                ok(m.Update(g, Dorf(), 0.1) && m.Current == null, "Kauf beendet");
            });
            test("Onboarding: Hinweis verschwindet, wenn die Gelegenheit vorbei ist, und kommt nicht wieder", () =>
            {
                var g = NewState(); g.Own[0] = 2; g.Gold = 100;
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                ok(m.Current == OnboardingStep.NewBusiness, "da");
                g.Gold = 0;
                m.Update(g, Dorf(), 0.1);
                ok(m.Current == null && m.Progress.IsDone(OnboardingStep.NewBusiness), "weg und erledigt");
                g.Gold = 100;
                Settle(m, g, Dorf());
                ok(m.Current == null, "hoechstens einmal");
            });
            test("Onboarding: kurz gesehener Hinweis bleibt offen und kommt wieder", () =>
            {
                ok(OnboardingConfig.MinVisibleSeconds > 0.0 && OnboardingConfig.MinVisibleSeconds < 10.0, "Mindestdauer");
                var g = NewState(); g.Own[0] = 2; g.Gold = 100;
                var m = new OnboardingMachine(OnboardingProgress.New());
                m.Update(g, Dorf(), OnboardingConfig.StartDelaySeconds);
                ok(m.Current == OnboardingStep.NewBusiness, "da");
                m.Update(g, Dorf(), OnboardingConfig.MinVisibleSeconds * 0.4);
                ok(m.ShownSeconds > 0.0 && m.ShownSeconds < OnboardingConfig.MinVisibleSeconds, "kurz sichtbar " + m.ShownSeconds);
                g.Gold = 0;
                m.Update(g, Dorf(), 0.1);
                ok(m.Current == null && !m.Progress.IsDone(OnboardingStep.NewBusiness), "weg, aber offen");
                g.Gold = 100;
                m.Update(g, Dorf(), OnboardingConfig.GapSeconds);
                ok(m.Current == OnboardingStep.NewBusiness && m.ShownSeconds == 0.0, "kommt wieder: " + m.Current);
                // Blockierte Zeit zählt nicht.
                var blocked = Dorf(); blocked.Blocked = true;
                m.Update(g, blocked, 100.0);
                ok(m.ShownSeconds < OnboardingConfig.MinVisibleSeconds, "blockiert zählt nicht " + m.ShownSeconds);
                m.Update(g, Dorf(), OnboardingConfig.MinVisibleSeconds);
                g.Gold = 0;
                m.Update(g, Dorf(), 0.1);
                ok(m.Current == null && m.Progress.IsDone(OnboardingStep.NewBusiness), "lange genug: erledigt");
            });
            test("Onboarding: Datei fehlt, gesperrt oder gelesen", () =>
            {
                var fresh = NewState();
                var old = NewState(); old.Own[0] = 5;
                bool wb, persist;
                var p = OnboardingProgress.Load(OnboardingFileRead.Missing, null, old, out wb, out persist);
                ok(p.Finished && wb && persist, "fehlt: aus Spielstand ableiten und schreiben");
                p = OnboardingProgress.Load(OnboardingFileRead.Missing, null, fresh, out wb, out persist);
                ok(!p.Finished && wb && persist, "fehlt, neuer Spieler");
                p = OnboardingProgress.Load(OnboardingFileRead.Failed, null, old, out wb, out persist);
                ok(!wb && !persist, "gesperrt: nie überschreiben");
                p = OnboardingProgress.Load(OnboardingFileRead.Ok, "onboarding1 3 0", old, out wb, out persist);
                ok(p.DoneMask == 3 && !wb && persist, "gelesen: Inhalt gewinnt");
                p = OnboardingProgress.Load(OnboardingFileRead.Ok, "kaputt", fresh, out wb, out persist);
                ok(!p.Finished && !wb && persist, "kaputter Inhalt: ableiten, nicht sofort schreiben");
            });
            test("Onboarding: Welle naht, Ziel Tab Mauer, endet mit der Welle", () =>
            {
                var g = NewState(); g.Own[0] = 2;
                var m = new OnboardingMachine(OnboardingProgress.New());
                g.Wt = g.P.WaveInt - OnboardingConfig.WaveWarnSeconds - 1;
                Settle(m, g, Dorf());
                ok(m.Current == null, "noch zu frueh");
                g.Wt = g.P.WaveInt - OnboardingConfig.WaveWarnSeconds;
                Settle(m, g, Dorf());
                ok(m.Current == OnboardingStep.WaveSoon, "naht");
                var b = m.Bubble(g, Dorf());
                ok(b.Target.Kind == HintTargetKind.Tab && b.Target.Index == (int)UiTab.Mauer, "Tab Mauer");
                g.Wt = 0;
                m.Update(g, Dorf(), 0.1);
                ok(m.Current == null && m.Progress.IsDone(OnboardingStep.WaveSoon), "Welle vorbei");
            });
            test("Onboarding: Mauer Tab besucht erledigt den Wellen Hinweis still", () =>
            {
                var g = NewState(); g.Own[0] = 2;
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Tab(UiTab.Mauer));
                ok(m.Progress.IsDone(OnboardingStep.WaveSoon), "erledigt");
            });
            test("Onboarding: Manager Hinweis zeigt auf den leistbaren Betrieb", () =>
            {
                var g = NewState(); g.Own[0] = 2; g.Own[1] = 1;
                g.Gold = g.CostManager(0);
                var m = new OnboardingMachine(OnboardingProgress.New());
                m.Progress.MarkDone(OnboardingStep.WaveSoon);
                Settle(m, g, Dorf());
                ok(m.Current == OnboardingStep.Manager, "da: " + m.Current);
                var b = m.Bubble(g, Dorf());
                ok(b.Text.Contains("offline"), b.Text);
                ok(b.Target.Kind == HintTargetKind.BuildingRow && b.Target.Index == 0, "erst Zeile " + b.Target);
                ok(m.Bubble(g, Sheet(0)).Target.Kind == HintTargetKind.SheetManager, "dann Manager Knopf");
                ok(m.Bubble(g, Sheet(1)).Target.Kind == HintTargetKind.None, "andere Karte: nur Blase");
                g.Mgr[0] = true;
                m.Update(g, Dorf(), 0.1);
                ok(m.Current == null && m.Progress.IsDone(OnboardingStep.Manager), "gekauft");
            });
            test("Onboarding: Ära Hinweis, frueher Blick in den Tab zaehlt nicht", () =>
            {
                var g = NewState(); g.Own[0] = 2; g.Own[1] = 1;
                var m = new OnboardingMachine(OnboardingProgress.New());
                m.Progress.MarkDone(OnboardingStep.WaveSoon);
                m.Progress.MarkDone(OnboardingStep.Manager);
                Settle(m, g, Tab(UiTab.Aera));
                ok(!m.Progress.IsDone(OnboardingStep.EraReset), "nicht erledigt");
                // Reset moeglich machen
                for (int i = 0; i < 5; i++) g.Own[i] = g.LMinOf(i);
                g.BossDone = g.TargetEra(); g.EarnA = 1e12;
                ok(g.CanPrestige(), "Vorbedingung CanPrestige");
                Settle(m, g, Dorf());
                ok(m.Current == OnboardingStep.EraReset, "da: " + m.Current);
                var b = m.Bubble(g, Dorf());
                ok(b.Target.Kind == HintTargetKind.Tab && b.Target.Index == (int)UiTab.Aera, "Tab Ära");
                m.Update(g, Tab(UiTab.Aera), 0.1);
                ok(m.Current == null && m.Progress.IsDone(OnboardingStep.EraReset), "Tab geoeffnet");
            });
            test("Onboarding: Pause zwischen Hinweisen ab Schritt 3", () =>
            {
                var g = NewState(); g.Own[0] = 2; g.Gold = 100;
                g.Wt = g.P.WaveInt - 10;
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                ok(m.Current == OnboardingStep.NewBusiness, "erst Schritt 3");
                m.Dismiss();
                m.Update(g, Dorf(), 1.0);
                ok(m.Current == null, "Pause");
                m.Update(g, Dorf(), OnboardingConfig.GapSeconds);
                ok(m.Current == OnboardingStep.WaveSoon, "dann Schritt 4: " + m.Current);
            });
            test("Onboarding: Verstanden erledigt nur den aktuellen Schritt", () =>
            {
                var g = NewState(); g.Own[0] = 2; g.Gold = 100;
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                ok(m.Dismiss(), "speichern");
                ok(m.Progress.DoneMask == 7, "Maske " + m.Progress.DoneMask);
                ok(!m.Dismiss(), "nichts aktiv");
            });
            test("Onboarding: Ueberspringen beendet alles", () =>
            {
                var g = NewState();
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                ok(m.SkipAll(), "speichern");
                ok(m.Current == null && m.Progress.Finished, "fertig");
                g.Gold = 1e9; g.Wt = 55;
                Settle(m, g, Dorf());
                ok(m.Current == null, "bleibt aus");
                OnboardingProgress q;
                ok(OnboardingProgress.TryParse(m.Progress.Serialize(), out q) && q.Finished, "gespeichert");
                ok(!m.SkipAll(), "zweimal nichts");
            });
            test("Onboarding: blockiert durch anderes Fenster", () =>
            {
                var g = NewState();
                var m = new OnboardingMachine(OnboardingProgress.New());
                var ui = Dorf(); ui.Blocked = true;
                Settle(m, g, ui);
                ok(m.Current == null, "wartet");
                Settle(m, g, Dorf());
                ok(m.Current == OnboardingStep.TapFarm, "danach");
                ok(m.Bubble(g, ui) == null, "Blase versteckt, solange blockiert");
                ok(m.Bubble(g, Dorf()) != null, "Blase wieder da");
            });
            test("Onboarding: Ära Ablauf, Willkommen und Einstellungen blockieren", () =>
            {
                ok(!OnboardingBlockers.IsBlocked(false, false, false, false), "nichts offen");
                ok(OnboardingBlockers.IsBlocked(true, false, false, false), "alte Bestätigung");
                ok(OnboardingBlockers.IsBlocked(false, true, false, false), "Ära Ablauf");
                ok(OnboardingBlockers.IsBlocked(false, false, true, false), "Willkommen");
                ok(OnboardingBlockers.IsBlocked(false, false, false, true), "Einstellungen");
                // Ablauf mit echtem EraResetFlow: Dialog und Karte blockieren, danach wieder frei.
                var f = new EraResetFlow();
                ok(f.Open(true) && OnboardingBlockers.IsBlocked(false, f.BlocksInput, false, false), "Dialog blockiert");
                ok(f.Confirm(true) && OnboardingBlockers.IsBlocked(false, f.BlocksInput, false, false), "Karte blockiert");
                f.Advance(EraResetFlow.TotalSeconds + 1f);
                ok(!OnboardingBlockers.IsBlocked(false, f.BlocksInput, false, false), "nach dem Ablauf frei");
                // Ein laufender Hinweis verschwindet, solange ein Fenster offen ist, und kommt danach wieder.
                var g = NewState();
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                ok(m.Current == OnboardingStep.TapFarm, "Hinweis aktiv");
                var ui = Dorf(); ui.Blocked = OnboardingBlockers.IsBlocked(false, false, true, false);
                m.Update(g, ui, 0.1);
                ok(m.Bubble(g, ui) == null && m.Current == OnboardingStep.TapFarm, "versteckt, nicht erledigt");
                ok(m.Bubble(g, Dorf()) != null, "danach wieder da");
            });
            test("Onboarding: anderer Tab fuehrt erst zum Dorf", () =>
            {
                var g = NewState();
                var m = new OnboardingMachine(OnboardingProgress.New());
                Settle(m, g, Dorf());
                var b = m.Bubble(g, Tab(UiTab.Shop));
                ok(b.Target.Kind == HintTargetKind.Tab && b.Target.Index == (int)UiTab.Dorf, "Tab Dorf " + b.Target);
                ok(OnboardingTargets.Resolve(new HintTarget(HintTargetKind.Tab, 1), Sheet(0)).Kind == HintTargetKind.None, "Karte verdeckt Tabs");
            });
            test("Onboarding: Texte deutsch, kurz, ohne Striche", () =>
            {
                for (int i = 0; i < OnboardingConfig.StepCount; i++)
                {
                    string t = GameTexts.OnboardingText((OnboardingStep)i);
                    ok(t.Length > 0 && t.Length <= 120, "Laenge " + i);
                    ok(NoDash(t), "Strich " + i);
                }
                ok(NoDash(GameTexts.OnboardingOk) && NoDash(GameTexts.OnboardingSkip), "Knoepfe");
                ok(GameTexts.OnboardingText(OnboardingStep.EraReset).Contains("Ära"), "Ära");
            });

            // ---------------------------------------------------------------- Layout
            test("Onboarding Layout: Ziele liegen im Canvas", () =>
            {
                var l = UiLayoutCalc.Compute(1170f, 2532f, 141f, 102f);
                UiRect r;
                ok(OnboardingLayout.TargetRect(l, new HintTarget(HintTargetKind.BuildingRow, 0), 0f, 0f, out r), "Zeile 0");
                ok(l.Viewport.Contains(r) && r.H == UiMetrics.RowH, "im Viewport");
                ok(OnboardingLayout.TargetRect(l, new HintTarget(HintTargetKind.BuildingBuy, 1), 0f, 0f, out r), "Kaufen 1");
                ok(r.W == UiMetrics.BuyButtonW && l.Viewport.Contains(r), "Knopf");
                ok(!OnboardingLayout.TargetRect(l, new HintTarget(HintTargetKind.BuildingRow, 4), 0f, 0f, out r), "Zeile 4 ausserhalb");
                float scroll = UiLayoutCalc.RowTop(4) - UiLayoutCalc.RowTop(2);
                ok(OnboardingLayout.TargetRect(l, new HintTarget(HintTargetKind.BuildingRow, 4), scroll, 0f, out r), "Zeile 4 gescrollt");
                ok(OnboardingLayout.TargetRect(l, new HintTarget(HintTargetKind.Tab, 1), 0f, 0f, out r) && r.X == l.Tabs[1].X, "Tab");
                ok(OnboardingLayout.TargetRect(l, new HintTarget(HintTargetKind.SheetManager, 0), 0f, 0f, out r), "Manager");
                ok(l.Sheet.Contains(r), "in der Karte");
                ok(!OnboardingLayout.TargetRect(l, new HintTarget(HintTargetKind.SheetUpgrade, 0), 0f, 300f, out r), "Karte unterwegs");
                ok(!OnboardingLayout.TargetRect(l, HintTarget.None, 0f, 0f, out r), "keins");
                ok(!OnboardingLayout.TargetRect(null, new HintTarget(HintTargetKind.Tab, 0), 0f, 0f, out r), "ohne Layout");
            });
            test("Onboarding Layout: Blase ueber dem Ziel, Pfeil zeigt hin, alles im Bildschirm", () =>
            {
                float[][] screens = { new[] { 1170f, 2532f, 141f, 102f }, new[] { 750f, 1334f, 0f, 0f }, new[] { 2048f, 2732f, 40f, 40f } };
                foreach (var s in screens)
                {
                    float cw, ch; CanvasMath.CanvasSize(s[0], s[1], out cw, out ch);
                    var l = UiLayoutCalc.Compute(cw, ch, s[2], s[3]);
                    var targets = new[] { new HintTarget(HintTargetKind.BuildingRow, 0), new HintTarget(HintTargetKind.BuildingBuy, 1),
                        new HintTarget(HintTargetKind.Tab, 1), new HintTarget(HintTargetKind.Tab, 3), new HintTarget(HintTargetKind.SheetUpgrade, 0), new HintTarget(HintTargetKind.SheetManager, 0) };
                    var canvas = new UiRect(0f, 0f, l.CanvasW, l.CanvasH);
                    foreach (var t in targets)
                    {
                        UiRect r;
                        ok(OnboardingLayout.TargetRect(l, t, 0f, 0f, out r), "sichtbar " + t);
                        string text = GameTexts.OnboardingText(OnboardingStep.EraReset);
                        var b = OnboardingLayout.Place(l, true, r, text.Length, true);
                        ok(canvas.Contains(b.Bubble), "im Canvas " + t + " " + s[0]);
                        ok(b.Bubble.Y >= l.TopBar.Bottom, "unter der Leiste " + t);
                        ok(!b.Bubble.Overlaps(r), "verdeckt das Ziel nicht " + t);
                        ok(b.HasArrow && b.Above, "darueber mit Pfeil " + t);
                        ok(b.ArrowX >= b.Bubble.X && b.ArrowX <= b.Bubble.Right, "Pfeil in der Blase");
                        ok(Math.Abs(b.ArrowY - b.Bubble.Bottom) < 0.01f, "Pfeil an der Unterkante");
                        ok(b.HasHighlight && b.Highlight.Contains(r), "Hervorhebung umschliesst Ziel");
                        var inner = new UiRect(0f, 0f, b.Bubble.W, b.Bubble.H);
                        ok(inner.Contains(b.Text) && inner.Contains(b.Ok) && inner.Contains(b.Skip), "Inhalt in der Blase");
                        ok(!b.Ok.Overlaps(b.Skip) && !b.Text.Overlaps(b.Ok), "keine Ueberlappung");
                    }
                }
            });
            test("Onboarding Layout: Ziel oben, Blase darunter; ohne Ziel mittig in der Szene", () =>
            {
                var l = UiLayoutCalc.Compute(1170f, 2532f, 141f, 102f);
                var high = new UiRect(100f, l.TopBar.Bottom + 10f, 200f, 100f);
                var b = OnboardingLayout.Place(l, true, high, 40, false);
                ok(!b.Above && b.HasArrow && b.Bubble.Y >= high.Bottom, "darunter");
                ok(b.Ok.W == 0f && b.Skip.W > 0f, "nur Ueberspringen");
                var n = OnboardingLayout.Place(l, false, new UiRect(), 40, true);
                ok(!n.HasArrow && !n.HasHighlight, "kein Pfeil");
                ok(n.Bubble.Bottom <= l.Scene.Bottom && n.Bubble.Y >= l.TopBar.Bottom, "in der Szene");
                ok(Math.Abs(n.Bubble.X + n.Bubble.W * 0.5f - l.CanvasW * 0.5f) < 0.01f, "mittig");
            });
            test("Onboarding Layout: Hoehe waechst mit dem Text, Puls bleibt im Rahmen", () =>
            {
                float w = OnboardingLayout.BubbleWidth(1170f);
                ok(w <= OnboardingMetrics.MaxBubbleW && w > 0f, "Breite");
                ok(OnboardingLayout.BubbleHeight(200, w) > OnboardingLayout.BubbleHeight(20, w), "mehr Text, hoeher");
                ok(OnboardingLayout.Lines(0, 500f) == 1, "mindestens eine Zeile");
                for (float t = -1f; t < 3f; t += 0.07f)
                {
                    float sc, a; OnboardingLayout.Pulse(t, out sc, out a);
                    ok(sc >= 1f - 1e-4f && sc <= OnboardingMetrics.PulsePeak + 1e-4f, "Skalierung " + t);
                    ok(a >= OnboardingMetrics.PulseAlphaMin - 1e-4f && a <= OnboardingMetrics.PulseAlphaMax + 1e-4f, "Deckkraft " + t);
                }
                float s0, a0; OnboardingLayout.Pulse(float.NaN, out s0, out a0);
                ok(Math.Abs(s0 - 1f) < 1e-4f, "NaN");
            });
        }
    }
}
