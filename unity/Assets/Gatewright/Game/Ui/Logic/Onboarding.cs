using System;
using System.Globalization;
using Gatewright.Core;

namespace Gatewright.Game
{
    /// <summary>Die sechs Hinweise der ersten Sitzung, in dieser Reihenfolge. Der Wert ist das Bit im Fortschritt.</summary>
    public enum OnboardingStep
    {
        TapFarm = 0,
        BuyLevel = 1,
        NewBusiness = 2,
        WaveSoon = 3,
        Manager = 4,
        EraReset = 5
    }

    /// <summary>Schwellen und Zeiten des Onboardings. Reine Darstellung, keine Economy Werte.</summary>
    public static class OnboardingConfig
    {
        public const int StepCount = 6;
        /// <summary>Bitmaske mit allen Schritten.</summary>
        public const int AllDoneMask = (1 << StepCount) - 1;
        /// <summary>Betrieb, auf den Schritt 1 und 2 zeigen (Bauernhof).</summary>
        public const int FirstBusiness = 0;
        /// <summary>Betrieb, den Schritt 3 ankündigt (Steinbruch).</summary>
        public const int NextBusiness = 1;
        /// <summary>Hinweis "Welle naht", wenn bis zur nächsten Welle höchstens so viele Sekunden bleiben.</summary>
        public const double WaveWarnSeconds = 15.0;
        /// <summary>Pause nach einem Hinweis, bevor der nächste Hinweis ab Schritt 3 erscheint.</summary>
        public const double GapSeconds = 3.0;
        /// <summary>Wartezeit nach dem Start, bevor der erste Hinweis erscheint.</summary>
        public const double StartDelaySeconds = 1.0;
        /// <summary>
        /// Ein Hinweis ab Schritt 3, dessen Gelegenheit vorbei ist, gilt nur als erledigt, wenn er so lange sichtbar war.
        /// Sonst verschwindet er und bleibt offen (kommt bei der nächsten Gelegenheit wieder).
        /// </summary>
        public const double MinVisibleSeconds = 2.5;
    }

    /// <summary>Was die Oberfläche gerade zeigt (Eingabe für das Onboarding, nur lesen).</summary>
    public struct OnboardingUiState
    {
        public UiTab ActiveTab;
        /// <summary>Gebäudekarte offen oder auf dem Weg nach oben.</summary>
        public bool SheetOpen;
        /// <summary>Betrieb der Gebäudekarte (0 bis 4), nur gültig wenn SheetOpen.</summary>
        public int SheetBuilding;
        /// <summary>Ein anderes Fenster liegt oben (Bestätigung, Willkommen). Dann wartet das Onboarding.</summary>
        public bool Blocked;

        public OnboardingUiState(UiTab tab, bool sheetOpen, int sheetBuilding)
        {
            ActiveTab = tab;
            SheetOpen = sheetOpen;
            SheetBuilding = sheetBuilding;
            Blocked = false;
        }
    }

    /// <summary>
    /// Wann das Onboarding wartet: solange ein anderes Fenster oben liegt. Dazu zählen die alte Ära Bestätigung,
    /// der Ära Reset Ablauf (Dialog oder Übergangskarte), das Willkommen Fenster und die Einstellungen.
    /// Die Blase liegt auf einem eigenen Canvas ganz oben, deshalb muss sie in diesen Fällen verschwinden.
    /// </summary>
    public static class OnboardingBlockers
    {
        public static bool IsBlocked(bool legacyConfirmOpen, bool eraFlowBusy, bool welcomeOpen, bool settingsOpen)
        {
            return legacyConfirmOpen || eraFlowBusy || welcomeOpen || settingsOpen;
        }
    }

    /// <summary>Gespeicherter Fortschritt: erledigte Schritte als Bitmaske und ob alles übersprungen wurde.</summary>
    public sealed class OnboardingProgress
    {
        const string Prefix = "onboarding1";

        public int DoneMask;
        public bool Skipped;

        public bool IsDone(OnboardingStep s)
        {
            return (DoneMask & (1 << (int)s)) != 0;
        }

        public void MarkDone(OnboardingStep s)
        {
            DoneMask |= 1 << (int)s;
        }

        /// <summary>Nichts mehr zu zeigen (alles erledigt oder übersprungen).</summary>
        public bool Finished
        {
            get { return Skipped || (DoneMask & OnboardingConfig.AllDoneMask) == OnboardingConfig.AllDoneMask; }
        }

        public static OnboardingProgress New()
        {
            return new OnboardingProgress();
        }

        public static OnboardingProgress AllDone()
        {
            var p = new OnboardingProgress();
            p.DoneMask = OnboardingConfig.AllDoneMask;
            return p;
        }

        /// <summary>Kurzer Text für die Datei, z. B. "onboarding1 5 0".</summary>
        public string Serialize()
        {
            return Prefix + " " + DoneMask.ToString(CultureInfo.InvariantCulture) + " " + (Skipped ? "1" : "0");
        }

        /// <summary>Liest den Text von Serialize. false bei leerem oder fremdem Inhalt.</summary>
        public static bool TryParse(string text, out OnboardingProgress result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string[] parts = text.Trim().Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3 || parts[0] != Prefix) return false;
            int mask;
            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out mask) || mask < 0) return false;
            if (parts[2] != "0" && parts[2] != "1") return false;
            result = new OnboardingProgress();
            result.DoneMask = mask & OnboardingConfig.AllDoneMask;
            result.Skipped = parts[2] == "1";
            return true;
        }

        /// <summary>
        /// Fortschritt beim Start. Gültiger Text gewinnt. Fehlt er (oder ist er kaputt), entscheidet der Spielstand:
        /// neuer Spieler bekommt das Onboarding, ein Spielstand mit Fortschritt gilt als erledigt.
        /// </summary>
        public static OnboardingProgress Load(string textOrNull, GameState g)
        {
            OnboardingProgress p;
            if (TryParse(textOrNull, out p)) return p;
            return OnboardingRules.HasProgress(g) ? AllDone() : New();
        }

        /// <summary>
        /// Fortschritt aus dem Ergebnis des Dateizugriffs. Nur bei fehlender Datei wird aus dem Spielstand abgeleitet
        /// und geschrieben (writeBack). Wirft das Lesen eine Ausnahme (Datei da, aber gesperrt), darf die Datei in
        /// dieser Sitzung nicht überschrieben werden (persist false): sonst ginge echter Fortschritt verloren.
        /// </summary>
        public static OnboardingProgress Load(OnboardingFileRead read, string text, GameState g, out bool writeBack, out bool persist)
        {
            switch (read)
            {
                case OnboardingFileRead.Missing:
                    writeBack = true;
                    persist = true;
                    return Load(null, g);
                case OnboardingFileRead.Failed:
                    writeBack = false;
                    persist = false;
                    return Load(null, g);
                default:
                    writeBack = false;
                    persist = true;
                    return Load(text, g);
            }
        }
    }

    /// <summary>Ergebnis beim Lesen von onboarding.txt.</summary>
    public enum OnboardingFileRead
    {
        /// <summary>Datei gelesen (Inhalt kann trotzdem kaputt sein).</summary>
        Ok = 0,
        /// <summary>Datei existiert nicht.</summary>
        Missing = 1,
        /// <summary>Datei existiert, Lesen warf eine Ausnahme (z. B. gesperrt).</summary>
        Failed = 2
    }

    /// <summary>Bedingungen der Schritte aus dem Spielzustand. Liest nur, ändert nie.</summary>
    public static class OnboardingRules
    {
        /// <summary>Summe aller Betriebsstufen. Ein neues Spiel hat 1 (Bauernhof Stufe 1).</summary>
        public static int TotalLevels(GameState g)
        {
            int n = 0;
            if (g == null || g.Own == null) return 0;
            for (int i = 0; i < g.Own.Length; i++) n += g.Own[i];
            return n;
        }

        public static bool AnyManager(GameState g)
        {
            if (g == null || g.Mgr == null) return false;
            for (int i = 0; i < g.Mgr.Length; i++) if (g.Mgr[i]) return true;
            return false;
        }

        /// <summary>Spielstand mit echtem Fortschritt (Reset, Kauf, Manager oder Verteidigung). Wellen allein zählen nicht.</summary>
        public static bool HasProgress(GameState g)
        {
            if (g == null) return false;
            return g.NPrest > 0 || g.Meta > 0 || TotalLevels(g) > 1 || AnyManager(g) || g.Lw + g.Lt + g.Lg > 0;
        }

        /// <summary>Erster Betrieb, dessen Manager jetzt leistbar ist, sonst -1.</summary>
        public static int AffordableManager(GameState g)
        {
            if (g == null) return -1;
            for (int i = 0; i < BuildingIds.Count && i < g.Own.Length; i++)
            {
                if (g.Own[i] > 0 && !g.Mgr[i] && g.Gold >= g.CostManager(i)) return i;
            }
            return -1;
        }

        public static double SecondsToWave(GameState g)
        {
            if (g == null) return double.MaxValue;
            return Math.Max(0.0, g.P.WaveInt - g.Wt);
        }

        /// <summary>Schritt würde jetzt erscheinen (ohne Rücksicht auf Reihenfolge und Pausen).</summary>
        public static bool Trigger(OnboardingStep s, GameState g, OnboardingUiState ui)
        {
            if (g == null) return false;
            switch (s)
            {
                case OnboardingStep.TapFarm:
                case OnboardingStep.BuyLevel:
                    return true;
                case OnboardingStep.NewBusiness:
                    int nb = OnboardingConfig.NextBusiness;
                    return g.Own[nb] == 0 && g.Gold >= g.CostBusiness(nb);
                case OnboardingStep.WaveSoon:
                    double left = SecondsToWave(g);
                    return left > 0.0 && left <= OnboardingConfig.WaveWarnSeconds;
                case OnboardingStep.Manager:
                    return !AnyManager(g) && AffordableManager(g) >= 0;
                case OnboardingStep.EraReset:
                    return g.CanPrestige();
            }
            return false;
        }

        /// <summary>Ziel des Schritts erreicht (Spieler hat getan, wozu der Hinweis auffordert).</summary>
        public static bool Achieved(OnboardingStep s, GameState g, OnboardingUiState ui)
        {
            if (g == null) return false;
            switch (s)
            {
                case OnboardingStep.TapFarm:
                    return (ui.SheetOpen && ui.SheetBuilding == OnboardingConfig.FirstBusiness) || TotalLevels(g) > 1;
                case OnboardingStep.BuyLevel:
                    return TotalLevels(g) > 1;
                case OnboardingStep.NewBusiness:
                    return g.Own[OnboardingConfig.NextBusiness] > 0;
                case OnboardingStep.WaveSoon:
                    return ui.ActiveTab == UiTab.Mauer;
                case OnboardingStep.Manager:
                    return AnyManager(g);
                case OnboardingStep.EraReset:
                    // Ein früher Blick in den Ära Tab zählt nicht, erst wenn der Reset wirklich möglich ist.
                    return (ui.ActiveTab == UiTab.Aera && g.CanPrestige()) || g.NPrest > 0;
            }
            return false;
        }
    }

    /// <summary>Wohin der Hinweis zeigt.</summary>
    public enum HintTargetKind
    {
        None = 0,
        /// <summary>Zeile des Betriebs im Dorf Panel (Index = Betrieb).</summary>
        BuildingRow = 1,
        /// <summary>Kaufen Knopf in der Zeile des Betriebs (Index = Betrieb).</summary>
        BuildingBuy = 2,
        /// <summary>Ausbauen Knopf der offenen Gebäudekarte.</summary>
        SheetUpgrade = 3,
        /// <summary>Manager Knopf der offenen Gebäudekarte.</summary>
        SheetManager = 4,
        /// <summary>Tab in der unteren Leiste (Index = UiTab).</summary>
        Tab = 5
    }

    public struct HintTarget
    {
        public HintTargetKind Kind;
        public int Index;

        public HintTarget(HintTargetKind kind, int index)
        {
            Kind = kind;
            Index = index;
        }

        public static HintTarget None { get { return new HintTarget(HintTargetKind.None, 0); } }

        public override string ToString()
        {
            return Kind + ":" + Index.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Was die Hinweisblase zeigt.</summary>
    public sealed class HintBubbleModel
    {
        public OnboardingStep Step;
        public string Text;
        /// <summary>Knopf "Verstanden" (nur Hinweise ab Schritt 3, die ersten beiden enden durch die Aktion).</summary>
        public bool ShowOk;
        public string OkLabel;
        public string SkipLabel;
        public HintTarget Target;
    }

    /// <summary>
    /// Zustandsmaschine des Onboardings. Liest GameState und Oberflächenzustand, ändert den Spielstand nie.
    /// Höchstens ein Hinweis gleichzeitig, jeder Schritt höchstens einmal. Schritt 1 und 2 laufen zuerst,
    /// danach erscheinen 3 bis 6, sobald ihre Bedingung gilt.
    /// </summary>
    public sealed class OnboardingMachine
    {
        readonly OnboardingProgress progress;
        int current = -1;
        double wait;
        double shown;
        bool farmTapped;

        public OnboardingMachine(OnboardingProgress progress)
        {
            this.progress = progress ?? OnboardingProgress.New();
            wait = OnboardingConfig.StartDelaySeconds;
        }

        public OnboardingProgress Progress { get { return progress; } }

        /// <summary>Aktiver Schritt oder null.</summary>
        public OnboardingStep? Current
        {
            get { return current < 0 ? (OnboardingStep?)null : (OnboardingStep)current; }
        }

        /// <summary>Sekunden, die der aktive Hinweis bisher sichtbar war (nicht blockiert).</summary>
        public double ShownSeconds { get { return current < 0 ? 0.0 : shown; } }

        /// <summary>Tipp auf ein Gebäude in der Dorfszene (VillageEvents.OnBuildingTapped).</summary>
        public void NotifyBuildingTapped(int building)
        {
            if (building == OnboardingConfig.FirstBusiness) farmTapped = true;
        }

        /// <summary>Knopf "Verstanden": aktueller Hinweis gilt als erledigt. true wenn gespeichert werden soll.</summary>
        public bool Dismiss()
        {
            if (current < 0) return false;
            Complete((OnboardingStep)current);
            return true;
        }

        /// <summary>Knopf "Überspringen": beendet das ganze Onboarding. true wenn gespeichert werden soll.</summary>
        public bool SkipAll()
        {
            if (progress.Skipped) return false;
            progress.Skipped = true;
            current = -1;
            return true;
        }

        void Complete(OnboardingStep s)
        {
            progress.MarkDone(s);
            if (current == (int)s)
            {
                current = -1;
                // Nach dem Tipp auf den Bauernhof folgt "Kaufe eine Stufe" sofort, sonst kurze Pause.
                wait = s == OnboardingStep.TapFarm ? 0.0 : OnboardingConfig.GapSeconds;
            }
        }

        bool AchievedNow(OnboardingStep s, GameState g, OnboardingUiState ui)
        {
            if (s == OnboardingStep.TapFarm && farmTapped) return true;
            return OnboardingRules.Achieved(s, g, ui);
        }

        /// <summary>Einmal je Aktualisierung aufrufen. true wenn sich der Fortschritt geändert hat (speichern).</summary>
        public bool Update(GameState g, OnboardingUiState ui, double dt)
        {
            if (g == null || progress.Finished)
            {
                current = -1;
                return false;
            }
            int before = progress.DoneMask;
            // Sichtbare Zeit des aktiven Hinweises zählt nur, solange kein anderes Fenster oben liegt.
            if (current >= 0 && !ui.Blocked && dt > 0.0 && !double.IsNaN(dt) && !double.IsInfinity(dt)) shown += dt;

            // Erledigtes still abhaken, auch wenn der Hinweis noch nicht kam (z. B. Mauer Tab schon besucht).
            for (int i = 0; i < OnboardingConfig.StepCount; i++)
            {
                var s = (OnboardingStep)i;
                if (!progress.IsDone(s) && AchievedNow(s, g, ui)) Complete(s);
            }

            // Aktiver Hinweis ab Schritt 3 verschwindet, sobald seine Bedingung nicht mehr gilt (Gelegenheit vorbei).
            // Erledigt ist er nur, wenn er lange genug zu sehen war. Sonst bleibt er offen und kommt später wieder.
            if (current >= (int)OnboardingStep.NewBusiness && !OnboardingRules.Trigger((OnboardingStep)current, g, ui))
            {
                if (shown >= OnboardingConfig.MinVisibleSeconds) Complete((OnboardingStep)current);
                else
                {
                    current = -1;
                    wait = OnboardingConfig.GapSeconds;
                }
            }

            if (current < 0 && !progress.Finished && !ui.Blocked)
            {
                if (wait > 0.0) wait = Math.Max(0.0, wait - Math.Max(0.0, dt));
                if (wait <= 0.0)
                {
                    current = PickNext(g, ui);
                    shown = 0.0;
                }
            }
            return progress.DoneMask != before;
        }

        int PickNext(GameState g, OnboardingUiState ui)
        {
            for (int i = 0; i < OnboardingConfig.StepCount; i++)
            {
                var s = (OnboardingStep)i;
                if (progress.IsDone(s)) continue;
                // Schritt 1 und 2 strikt nacheinander, vorher kommt nichts anderes.
                if (i <= (int)OnboardingStep.BuyLevel) return i;
                if (OnboardingRules.Trigger(s, g, ui)) return i;
            }
            return -1;
        }

        /// <summary>Blase für den aktiven Schritt oder null.</summary>
        public HintBubbleModel Bubble(GameState g, OnboardingUiState ui)
        {
            if (current < 0 || g == null || ui.Blocked) return null;
            var s = (OnboardingStep)current;
            var m = new HintBubbleModel();
            m.Step = s;
            m.Text = GameTexts.OnboardingText(s);
            m.ShowOk = current >= (int)OnboardingStep.NewBusiness;
            m.OkLabel = GameTexts.OnboardingOk;
            m.SkipLabel = GameTexts.OnboardingSkip;
            m.Target = OnboardingTargets.Resolve(WantedTarget(s, g), ui);
            return m;
        }

        static HintTarget WantedTarget(OnboardingStep s, GameState g)
        {
            switch (s)
            {
                case OnboardingStep.TapFarm: return new HintTarget(HintTargetKind.BuildingRow, OnboardingConfig.FirstBusiness);
                case OnboardingStep.BuyLevel: return new HintTarget(HintTargetKind.BuildingBuy, OnboardingConfig.FirstBusiness);
                case OnboardingStep.NewBusiness: return new HintTarget(HintTargetKind.BuildingBuy, OnboardingConfig.NextBusiness);
                case OnboardingStep.WaveSoon: return new HintTarget(HintTargetKind.Tab, (int)UiTab.Mauer);
                case OnboardingStep.Manager:
                    int i = OnboardingRules.AffordableManager(g);
                    return new HintTarget(HintTargetKind.SheetManager, i < 0 ? OnboardingConfig.FirstBusiness : i);
                case OnboardingStep.EraReset: return new HintTarget(HintTargetKind.Tab, (int)UiTab.Aera);
            }
            return HintTarget.None;
        }
    }

    /// <summary>Löst das gewünschte Ziel gegen den Oberflächenzustand auf (z. B. erst zum Dorf Tab führen).</summary>
    public static class OnboardingTargets
    {
        public static HintTarget Resolve(HintTarget wanted, OnboardingUiState ui)
        {
            switch (wanted.Kind)
            {
                case HintTargetKind.Tab:
                    // Die offene Gebäudekarte verdeckt die Tab Leiste: dann nur die Blase.
                    return ui.SheetOpen ? HintTarget.None : wanted;
                case HintTargetKind.BuildingRow:
                case HintTargetKind.BuildingBuy:
                case HintTargetKind.SheetManager:
                    if (ui.SheetOpen)
                    {
                        if (ui.SheetBuilding != wanted.Index) return HintTarget.None;
                        if (wanted.Kind == HintTargetKind.BuildingRow) return HintTarget.None;
                        return new HintTarget(wanted.Kind == HintTargetKind.SheetManager ? HintTargetKind.SheetManager : HintTargetKind.SheetUpgrade, wanted.Index);
                    }
                    if (ui.ActiveTab != UiTab.Dorf) return new HintTarget(HintTargetKind.Tab, (int)UiTab.Dorf);
                    // Manager gibt es nur in der Gebäudekarte: erst die Zeile antippen.
                    if (wanted.Kind == HintTargetKind.SheetManager) return new HintTarget(HintTargetKind.BuildingRow, wanted.Index);
                    return wanted;
            }
            return HintTarget.None;
        }
    }
}
