using System;
using System.Collections.Generic;

namespace Gatewright.Game
{
    /// <summary>Texte fuer Willkommen und Einstellungen. Deutsch, keine Gedankenstriche, keine Bindestriche.</summary>
    public static partial class GameTexts
    {
        public const string WelcomeAway = "Abwesend";
        public const string WelcomeCredited = "Angerechnet";
        public const string WelcomeGold = "Gold";
        public const string WelcomeWaves = "Wellen";
        public const string WelcomeCollect = "Einsammeln";
        public const string WelcomeAdLonger = "Länger sammeln, Werbung ansehen";
        public const string WelcomeAdShowing = "Werbung läuft";

        public const string SettingsTitle = "Einstellungen";
        public const string SettingsSound = "Ton";
        public const string SettingsVibration = "Vibration";
        public const string SettingsOn = "An";
        public const string SettingsOff = "Aus";
        public const string SettingsClose = "Fertig";
        public const string SettingsWorkingTitle = "Gatewright (Arbeitstitel)";
        public const string SettingsReset = "Spielstand zurücksetzen";
        public const string SettingsResetAsk1 = "Wirklich zurücksetzen? Gold, Betriebe, Verteidigung, Wellen und Siegel gehen verloren.";
        public const string SettingsResetAsk2 = "Letzte Bestätigung. Das kann nicht rückgängig gemacht werden.";
        public const string SettingsResetNext = "Weiter";
        public const string SettingsResetGo = "Endgültig löschen";
        public const string SettingsResetDone = "Spielstand zurückgesetzt";
        public const string SettingsRestore = "Käufe wiederherstellen";
        public const string SettingsRestoreBusy = "Wird wiederhergestellt";
        public const string SettingsRestoreDone = "Käufe wiederhergestellt";
        public const string SettingsRestoreNone = "Keine neuen Käufe gefunden";
        public const string SettingsRestoreFailed = "Wiederherstellen fehlgeschlagen";

        public static string SettingsVersion(string version)
        {
            string v = string.IsNullOrEmpty(version) ? "unbekannt" : version;
            return "Version " + v;
        }

        public static string OnOff(bool on) { return on ? SettingsOn : SettingsOff; }
    }

    /// <summary>Eine Zeile im Willkommen Fenster, links Bezeichnung, rechts Wert.</summary>
    public sealed class WelcomeLine
    {
        public string Label;
        public string Value;
        public bool Highlight;
    }

    /// <summary>
    /// Willkommen Fenster der neuen Oberflaeche. Baut auf WelcomeModel auf (Titel und Hinweis kommen von dort).
    /// Werbe Knopf "Länger sammeln": sichtbar nur, wenn das Maximum erreicht wurde und Werbung mehr bringt.
    /// Aktiv nur mit bereitem Dienst (WithAd, Quelle OfflineAdController). Nach Completed zeigt AfterAd die neuen Werte.
    /// </summary>
    public sealed class WelcomeSheetModel
    {
        public string Title;
        /// <summary>Hinweis unter den Zeilen (Maximum, kein Gold, Uhr zurueckgestellt), leer wenn keiner.</summary>
        public string Notice = "";
        public readonly List<WelcomeLine> Lines = new List<WelcomeLine>();
        public string CollectText = GameTexts.WelcomeCollect;
        public string AdText = GameTexts.WelcomeAdLonger;
        public bool AdVisible;
        /// <summary>Knopf aktiv. Create setzt false, WithAd schaltet ihn mit bereitem Dienst ein.</summary>
        public bool AdEnabled;
        /// <summary>Stunden, die eine freiwillige Werbung zusaetzlich anrechnen wuerde (0 wenn keine).</summary>
        public double AdExtraHours;
        /// <summary>Paket Lage: Ad (Werbung), Instant (Sofort abholen), Hidden (nur Adsfree, Werbeknoepfe weg).</summary>
        public RewardMode Mode = RewardMode.Ad;

        /// <summary>Zweiter Knopf "Gold gegen Werbung" (WelcomeGoldController). Sichtbar nur mit Angebot und nicht Hidden.</summary>
        public bool GoldVisible;
        public bool GoldEnabled;
        public string GoldText = "";
        public double GoldAmount;

        // Eingaben von Create, damit AfterAd das Fenster mit den neuen Werten neu bauen kann.
        double inReal, inCredited, inGold, inCap, inAdCap;
        int inWaves;
        bool inCapped, inClockBack, inManager;
        /// <summary>Angebot "Länger sammeln" vorhanden (unabhaengig vom Paket). AdVisible = adOffer und nicht Hidden.</summary>
        bool adOffer;

        /// <summary>
        /// Knopf Zustand aus dem OfflineAdController: aktiv nur wenn sichtbar, Dienst bereit (canShow) und keine Werbung laeuft.
        /// Waehrend die Werbung laeuft, steht "Werbung läuft" auf dem gesperrten Knopf.
        /// </summary>
        public WelcomeSheetModel WithAd(bool canShow, bool showing)
        {
            return WithAd(canShow, showing, Mode);
        }

        /// <summary>
        /// Wie WithAd, mit Paket Lage. Hidden blendet den Knopf aus (AdVisible false, auch fuer das Layout).
        /// Instant: Text "Länger sammeln, sofort abholen".
        /// </summary>
        public WelcomeSheetModel WithAd(bool canShow, bool showing, RewardMode mode)
        {
            Mode = mode;
            AdVisible = adOffer && mode != RewardMode.Hidden;
            AdEnabled = AdVisible && canShow && !showing;
            if (AdVisible && showing) AdText = GameTexts.WelcomeAdShowing;
            else AdText = mode == RewardMode.Instant ? GameTexts.WelcomeAdLongerInstant : GameTexts.WelcomeAdLonger;
            return this;
        }

        /// <summary>
        /// Knopf "Gold gegen Werbung" aus dem WelcomeGoldController: sichtbar mit Angebot (oder waehrend die Werbung laeuft),
        /// nie bei Hidden oder zurueckgestellter Uhr. Aktiv nur mit canShow.
        /// </summary>
        public WelcomeSheetModel WithGold(bool hasOffer, double amount, bool canShow, bool showing, RewardMode mode)
        {
            GoldVisible = !inClockBack && mode != RewardMode.Hidden && (showing || (hasOffer && amount > 0));
            GoldEnabled = GoldVisible && canShow && !showing;
            if (amount > 0) GoldAmount = amount;
            if (!GoldVisible) { GoldText = ""; return this; }
            if (showing) GoldText = GameTexts.WelcomeAdShowing;
            else GoldText = mode == RewardMode.Instant ? GameTexts.WelcomeGoldInstant(GoldAmount) : GameTexts.WelcomeGoldAd(GoldAmount);
            return this;
        }

        /// <summary>Neues Modell nach gutgeschriebenem Gold: Zeile Gold enthaelt den Bonus, der Gold Knopf ist weg.</summary>
        public WelcomeSheetModel AfterGold(double gold)
        {
            if (inClockBack || !(gold > 0)) return this;
            WelcomeSheetModel m = Create(inReal, inCredited, inGold + gold, inWaves, inCapped, false, inCap, inAdCap, inManager);
            m.adOffer = adOffer;
            m.AdExtraHours = AdExtraHours;
            m.WithAd(false, false, Mode);
            m.GoldVisible = false;
            m.GoldEnabled = false;
            m.GoldText = "";
            return m;
        }

        /// <summary>
        /// Neues Modell nach einer verbuchten Werbung (OfflineAdOutcome.Applied): Angerechnet, Gold und Wellen enthalten
        /// den Nachschlag, die Obergrenze ist jetzt adCapHours, der Werbe Knopf verschwindet.
        /// </summary>
        public WelcomeSheetModel AfterAd(double hoursExtra, double goldEarned, int wavesAdvanced)
        {
            if (inClockBack || !(hoursExtra > 0)) return this;
            double credited = inCredited + hoursExtra;
            bool stillCapped = inReal > credited + 1e-9;
            int waves = inWaves + (wavesAdvanced > 0 ? wavesAdvanced : 0);
            double gold = inGold + (goldEarned > 0 ? goldEarned : 0);
            WelcomeSheetModel m = Create(inReal, credited, gold, waves, stillCapped, false, inAdCap, inAdCap, inManager);
            m.adOffer = false;
            m.Mode = Mode;
            m.AdVisible = false;
            m.AdEnabled = false;
            m.AdExtraHours = 0;
            return m;
        }

        public static WelcomeSheetModel Create(double hoursReal, double hoursCredited, double gold, int waves, bool capped,
            bool clockWentBackwards, double capHours, double adCapHours, bool hasManager)
        {
            WelcomeModel w = WelcomeModel.Create(hoursReal, hoursCredited, gold, waves, capped, clockWentBackwards, capHours, hasManager);
            var m = new WelcomeSheetModel();
            m.inReal = hoursReal; m.inCredited = hoursCredited; m.inGold = gold; m.inWaves = waves;
            m.inCapped = capped; m.inClockBack = clockWentBackwards; m.inCap = capHours; m.inAdCap = adCapHours; m.inManager = hasManager;
            m.Title = w.Title;
            if (clockWentBackwards)
            {
                m.Notice = w.Body;
                return m;
            }
            m.Lines.Add(new WelcomeLine { Label = GameTexts.WelcomeAway, Value = NumberFormat.Hours(hoursReal) });
            m.Lines.Add(new WelcomeLine { Label = GameTexts.WelcomeCredited, Value = NumberFormat.Hours(hoursCredited) });
            m.Lines.Add(new WelcomeLine { Label = GameTexts.WelcomeGold, Value = "+" + NumberFormat.Format(gold), Highlight = true });
            if (w.ShowWavesLine)
            {
                m.Lines.Add(new WelcomeLine { Label = GameTexts.WelcomeWaves, Value = "+" + NumberFormat.Whole(waves) });
            }
            m.Notice = w.HintText ?? "";
            double extra = ExtraHoursWithAd(hoursReal, capHours, adCapHours);
            m.AdExtraHours = capped ? extra : 0;
            m.adOffer = capped && extra > 0;
            m.AdVisible = m.adOffer;
            m.AdEnabled = false;
            return m;
        }

        /// <summary>Zusaetzliche Stunden mit Werbung: min(echt, AdCap) minus Cap, nie negativ.</summary>
        public static double ExtraHoursWithAd(double hoursReal, double capHours, double adCapHours)
        {
            if (double.IsNaN(hoursReal) || double.IsNaN(capHours) || double.IsNaN(adCapHours)) return 0;
            double e = Math.Min(hoursReal, adCapHours) - capHours;
            return e > 0 ? e : 0;
        }
    }

    public enum ResetStep { Idle = 0, AskFirst = 1, AskSecond = 2 }

    /// <summary>
    /// Doppelte Bestaetigung fuer "Spielstand zuruecksetzen". Erst der dritte Druck auf den Hauptknopf loescht.
    /// Nach jedem Stufenwechsel ist der Knopf StepLockSeconds gesperrt, damit ein schneller Dreifachtipp nicht loescht.
    /// </summary>
    public sealed class ResetConfirmFlow
    {
        /// <summary>Sperrzeit nach jedem Stufenwechsel in Sekunden.</summary>
        public const float StepLockSeconds = 0.6f;

        float lockLeft;

        public ResetStep Step { get; private set; }

        /// <summary>Knopf gerade gesperrt (Druecke werden ignoriert).</summary>
        public bool Locked { get { return lockLeft > 0f; } }

        /// <summary>Jeden Frame mit der echten Zeit (unscaled) aufrufen.</summary>
        public void Tick(float dt)
        {
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt <= 0f || lockLeft <= 0f) return;
            lockLeft -= dt;
            if (lockLeft < 0f) lockLeft = 0f;
        }

        /// <summary>Hauptknopf gedrueckt. True genau dann, wenn jetzt geloescht werden soll (danach wieder Idle).</summary>
        public bool Press()
        {
            if (Locked) return false;
            switch (Step)
            {
                case ResetStep.Idle: Step = ResetStep.AskFirst; lockLeft = StepLockSeconds; return false;
                case ResetStep.AskFirst: Step = ResetStep.AskSecond; lockLeft = StepLockSeconds; return false;
                default: Step = ResetStep.Idle; lockLeft = 0f; return true;
            }
        }

        public void Cancel() { Step = ResetStep.Idle; lockLeft = 0f; }

        public bool Asking { get { return Step != ResetStep.Idle; } }

        public string ButtonText
        {
            get
            {
                switch (Step)
                {
                    case ResetStep.AskFirst: return GameTexts.SettingsResetNext;
                    case ResetStep.AskSecond: return GameTexts.SettingsResetGo;
                    default: return GameTexts.SettingsReset;
                }
            }
        }

        public string QuestionText
        {
            get
            {
                switch (Step)
                {
                    case ResetStep.AskFirst: return GameTexts.SettingsResetAsk1;
                    case ResetStep.AskSecond: return GameTexts.SettingsResetAsk2;
                    default: return "";
                }
            }
        }
    }

    /// <summary>Letztes Ergebnis von "Käufe wiederherstellen" in dieser Sitzung des Panels.</summary>
    public enum RestoreOutcome { None = 0, Restored = 1, NothingNew = 2, Failed = 3 }

    /// <summary>Knopf "Käufe wiederherstellen" (Apple Pflicht, Entscheidung Sam: im Einstellungs Panel).</summary>
    public sealed class RestoreButtonModel
    {
        public string Text;
        public bool Enabled;

        /// <summary>Ergebnis aus dem Rueckruf von PurchaseController.Restore (neu freigeschaltete Ids, Erfolg).</summary>
        public static RestoreOutcome FromResult(int added, bool ok)
        {
            if (!ok) return RestoreOutcome.Failed;
            return added > 0 ? RestoreOutcome.Restored : RestoreOutcome.NothingNew;
        }

        /// <summary>Deaktiviert, wenn der Kauf Dienst nicht bereit ist oder gerade etwas laeuft.</summary>
        public static RestoreButtonModel Create(bool serviceReady, bool busy, RestoreOutcome last)
        {
            var m = new RestoreButtonModel();
            m.Enabled = serviceReady && !busy;
            if (busy) m.Text = GameTexts.SettingsRestoreBusy;
            else if (last == RestoreOutcome.Restored) m.Text = GameTexts.SettingsRestoreDone;
            else if (last == RestoreOutcome.NothingNew) m.Text = GameTexts.SettingsRestoreNone;
            else if (last == RestoreOutcome.Failed) m.Text = GameTexts.SettingsRestoreFailed;
            else m.Text = GameTexts.SettingsRestore;
            return m;
        }
    }

    /// <summary>Anzeige des Einstellungs Panels.</summary>
    public sealed class SettingsPanelModel
    {
        public string Title = GameTexts.SettingsTitle;
        public string SoundLabel = GameTexts.SettingsSound;
        public string SoundValue;
        public string VibrationLabel = GameTexts.SettingsVibration;
        public string VibrationValue;
        public string InfoText;
        public string ResetButton;
        public string ResetQuestion;
        public bool ResetAsking;
        /// <summary>false waehrend der Sperrzeit zwischen den Stufen.</summary>
        public bool ResetEnabled = true;
        public string CloseText;
        public string RestoreText = GameTexts.SettingsRestore;
        public bool RestoreEnabled;

        public static SettingsPanelModel Create(GameSettings s, string version, ResetConfirmFlow reset, RestoreButtonModel restore)
        {
            SettingsPanelModel m = Create(s, version, reset);
            if (restore != null)
            {
                m.RestoreText = restore.Text;
                m.RestoreEnabled = restore.Enabled;
            }
            return m;
        }

        public static SettingsPanelModel Create(GameSettings s, string version, ResetConfirmFlow reset)
        {
            GameSettings use = s ?? GameSettings.Defaults();
            var m = new SettingsPanelModel();
            m.SoundValue = GameTexts.OnOff(use.Sound);
            m.VibrationValue = GameTexts.OnOff(use.Vibration);
            m.InfoText = GameTexts.SettingsWorkingTitle + "\n" + GameTexts.SettingsVersion(version);
            ResetStep step = reset == null ? ResetStep.Idle : reset.Step;
            m.ResetAsking = step != ResetStep.Idle;
            m.ResetButton = reset == null ? GameTexts.SettingsReset : reset.ButtonText;
            m.ResetQuestion = reset == null ? "" : reset.QuestionText;
            m.ResetEnabled = reset == null || !reset.Locked;
            m.CloseText = m.ResetAsking ? GameTexts.ConfirmCancel : GameTexts.SettingsClose;
            return m;
        }
    }

    /// <summary>Teile des Willkommen Fensters, relativ zur Karte (0,0 = links oben).</summary>
    public sealed class UiWelcomeRects
    {
        public UiRect Card;
        public UiRect Title;
        public UiRect[] Lines;
        public UiRect Notice;
        public UiRect Collect;
        public UiRect Ad;
        /// <summary>Knopf Gold gegen Werbung (Hoehe 0, wenn nicht sichtbar).</summary>
        public UiRect Gold;
    }

    /// <summary>Teile des Einstellungs Panels, relativ zur Karte (0,0 = links oben).</summary>
    public sealed class UiSettingsRects
    {
        public UiRect Card;
        public UiRect Title;
        public UiRect SoundRow;
        public UiRect VibrationRow;
        public UiRect Info;
        public UiRect Restore;
        public UiRect Question;
        public UiRect Reset;
        public UiRect Close;
    }

    /// <summary>Layout der Fenster (reine Logik). Karte mittig, hoechstens 1000 breit, 48 Rand.</summary>
    public static class UiModalLayout
    {
        public const float MaxCardW = 1000f;
        public const float SideMargin = 48f;
        public const float Pad = 40f;
        public const float LineH = 76f;
        public const float ButtonH = 130f;
        public const float Gap = 24f;
        public const float GearSize = 96f;

        public static float CardWidth(float canvasW)
        {
            float w = Math.Min(MaxCardW, canvasW - 2f * SideMargin);
            return w < 200f ? 200f : w;
        }

        static UiRect Center(float canvasW, float canvasH, float w, float h)
        {
            float y = (canvasH - h) * 0.5f;
            if (y < 0f) y = 0f;
            return new UiRect((canvasW - w) * 0.5f, y, w, h);
        }

        public static UiWelcomeRects Welcome(float canvasW, float canvasH, int lineCount, bool hasNotice, bool adVisible)
        {
            return Welcome(canvasW, canvasH, lineCount, hasNotice, adVisible, false);
        }

        /// <summary>Reihenfolge: Titel, Zeilen, Hinweis, Einsammeln, Gold (falls sichtbar), Länger sammeln (falls sichtbar).</summary>
        public static UiWelcomeRects Welcome(float canvasW, float canvasH, int lineCount, bool hasNotice, bool adVisible, bool goldVisible)
        {
            int n = lineCount < 0 ? 0 : lineCount;
            float w = CardWidth(canvasW);
            float inner = w - 2f * Pad;
            var r = new UiWelcomeRects();
            float y = Pad;
            r.Title = new UiRect(Pad, y, inner, 90f);
            y += 90f + Gap;
            r.Lines = new UiRect[n];
            for (int i = 0; i < n; i++)
            {
                r.Lines[i] = new UiRect(Pad, y, inner, LineH);
                y += LineH;
            }
            float noticeH = hasNotice ? 150f : 0f;
            r.Notice = new UiRect(Pad, y + Gap, inner, noticeH);
            y += Gap + noticeH + Gap;
            r.Collect = new UiRect(Pad, y, inner, ButtonH);
            y += ButtonH;
            if (goldVisible)
            {
                y += Gap;
                r.Gold = new UiRect(Pad, y, inner, ButtonH);
                y += ButtonH;
            }
            else
            {
                r.Gold = new UiRect(Pad, y, inner, 0f);
            }
            if (adVisible)
            {
                y += Gap;
                r.Ad = new UiRect(Pad, y, inner, ButtonH);
                y += ButtonH;
            }
            else
            {
                r.Ad = new UiRect(Pad, y, inner, 0f);
            }
            y += Pad;
            r.Card = Center(canvasW, canvasH, w, y);
            return r;
        }

        public static UiSettingsRects Settings(float canvasW, float canvasH)
        {
            float w = CardWidth(canvasW);
            float inner = w - 2f * Pad;
            var r = new UiSettingsRects();
            float y = Pad;
            r.Title = new UiRect(Pad, y, inner, 90f);
            y += 90f + Gap;
            r.SoundRow = new UiRect(Pad, y, inner, ButtonH);
            y += ButtonH + Gap;
            r.VibrationRow = new UiRect(Pad, y, inner, ButtonH);
            y += ButtonH + Gap;
            r.Info = new UiRect(Pad, y, inner, 110f);
            y += 110f + Gap;
            r.Restore = new UiRect(Pad, y, inner, ButtonH);
            y += ButtonH + Gap;
            r.Question = new UiRect(Pad, y, inner, 130f);
            y += 130f + Gap;
            r.Reset = new UiRect(Pad, y, inner, ButtonH);
            y += ButtonH + Gap;
            r.Close = new UiRect(Pad, y, inner, ButtonH);
            y += ButtonH + Pad;
            r.Card = Center(canvasW, canvasH, w, y);
            return r;
        }
    }
}
