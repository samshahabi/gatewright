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
    /// Der Werbe Knopf ist nur ein Platzhalter: sichtbar wenn das Maximum erreicht wurde und Werbung mehr bringen wuerde, nie aktiv.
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
        /// <summary>Platzhalter: immer false, bis die Monetarisierungs Schnittstelle angeschlossen ist.</summary>
        public bool AdEnabled;
        /// <summary>Stunden, die eine freiwillige Werbung zusaetzlich anrechnen wuerde (0 wenn keine).</summary>
        public double AdExtraHours;

        public static WelcomeSheetModel Create(double hoursReal, double hoursCredited, double gold, int waves, bool capped,
            bool clockWentBackwards, double capHours, double adCapHours, bool hasManager)
        {
            WelcomeModel w = WelcomeModel.Create(hoursReal, hoursCredited, gold, waves, capped, clockWentBackwards, capHours, hasManager);
            var m = new WelcomeSheetModel();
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
            m.AdVisible = capped && extra > 0;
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

    /// <summary>Doppelte Bestaetigung fuer "Spielstand zuruecksetzen". Erst der dritte Druck auf den Hauptknopf loescht.</summary>
    public sealed class ResetConfirmFlow
    {
        public ResetStep Step { get; private set; }

        /// <summary>Hauptknopf gedrueckt. True genau dann, wenn jetzt geloescht werden soll (danach wieder Idle).</summary>
        public bool Press()
        {
            switch (Step)
            {
                case ResetStep.Idle: Step = ResetStep.AskFirst; return false;
                case ResetStep.AskFirst: Step = ResetStep.AskSecond; return false;
                default: Step = ResetStep.Idle; return true;
            }
        }

        public void Cancel() { Step = ResetStep.Idle; }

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
        public string CloseText;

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
    }

    /// <summary>Teile des Einstellungs Panels, relativ zur Karte (0,0 = links oben).</summary>
    public sealed class UiSettingsRects
    {
        public UiRect Card;
        public UiRect Title;
        public UiRect SoundRow;
        public UiRect VibrationRow;
        public UiRect Info;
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
