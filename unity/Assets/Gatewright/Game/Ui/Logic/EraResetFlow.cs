using Gatewright.Core;

namespace Gatewright.Game
{
    /// <summary>
    /// Inhalt des Bestaetigungsdialogs vor dem Ära Reset. Alle Zahlen kommen aus dem Kern
    /// (Gain, Gm, GmAfterRun, CanPrestige), hier wird nichts nachgerechnet.
    /// </summary>
    public sealed class EraResetConfirmModel
    {
        public int NextEra;
        public int Gain;
        public double SealsBefore, SealsAfter;
        public double BonusBefore, BonusAfter;
        public bool CanConfirm;

        public string Title;
        public string GainText;
        public string SealsText;
        public string BonusText;
        public string KeepTitle, KeepBody;
        public string ResetTitle, ResetBody;
        public string ConfirmText;
        public string CancelText;

        public static EraResetConfirmModel Create(GameState g)
        {
            var m = new EraResetConfirmModel();
            m.NextEra = EraLogic.NextEraNumber(g);
            m.Title = GameTexts.EraConfirmTitle;
            m.KeepTitle = GameTexts.EraKeepTitle;
            m.KeepBody = GameTexts.EraKeepBody;
            m.ResetTitle = GameTexts.EraResetTitle;
            m.ResetBody = GameTexts.EraResetBody;
            m.ConfirmText = GameTexts.EraBegin(m.NextEra);
            m.CancelText = GameTexts.ConfirmCancel;
            if (g == null)
            {
                m.BonusBefore = m.BonusAfter = 1.0;
            }
            else
            {
                double days = ViewModelBuilder.RunDays(g);
                m.Gain = g.Gain(days);
                m.SealsBefore = g.Meta;
                m.SealsAfter = g.Meta + m.Gain;
                m.BonusBefore = g.Gm();
                m.BonusAfter = g.GmAfterRun(days);
                m.CanConfirm = g.CanPrestige();
            }
            m.GainText = GameTexts.EraConfirmGain(m.Gain);
            m.SealsText = GameTexts.EraConfirmSeals(m.SealsBefore, m.SealsAfter);
            m.BonusText = GameTexts.EraConfirmBonus(m.BonusBefore, m.BonusAfter);
            return m;
        }
    }

    /// <summary>
    /// Text der Vollbild Karte "Ära N beginnt". From() ist nur die Vorschau beim Tippen, die Karte zeigt nach dem Reset
    /// FromResult() mit dem tatsaechlichen Gewinn (Rueckgabewert des Resets) und dem Zustand danach.
    /// </summary>
    public sealed class EraTransitionCardModel
    {
        public string Title;
        public string Body;

        public static EraTransitionCardModel From(EraResetConfirmModel c)
        {
            var m = new EraTransitionCardModel();
            if (c == null) { m.Title = ""; m.Body = ""; return m; }
            m.Title = GameTexts.EraCardTitle(c.NextEra);
            m.Body = GameTexts.EraCardBody(c.Gain, c.BonusAfter);
            return m;
        }

        /// <summary>Karte aus dem echten Ergebnis: Gewinn aus dem Rueckgabewert des Resets, Ära und Bonus aus dem Zustand danach.</summary>
        public static EraTransitionCardModel FromResult(GameState after, int actualGain)
        {
            var m = new EraTransitionCardModel();
            if (after == null || actualGain < 0) { m.Title = ""; m.Body = ""; return m; }
            m.Title = GameTexts.EraCardTitle(EraLogic.EraNumber(after));
            m.Body = GameTexts.EraCardBody(actualGain, after.Gm());
            return m;
        }
    }

    public enum EraFlowStage { Idle = 0, Confirm = 1, CoverIn = 2, Hold = 3, Reveal = 4 }

    /// <summary>
    /// Ablauf des Ära Resets ohne UnityEngine: Dialog, dann Karte einblenden, Reset genau einmal bei voller Deckung,
    /// Karte halten (der neue Hintergrund wird dahinter gesetzt), Karte ausblenden.
    /// Doppeltes Tippen: Confirm wirkt nur im Dialog Zustand, Advance meldet den Reset nur einmal je Durchlauf.
    /// </summary>
    public sealed class EraResetFlow
    {
        public const float CoverInSeconds = 0.4f;
        public const float HoldSeconds = 1.6f;
        public const float RevealSeconds = 0.6f;
        public const float TextFadeSeconds = 0.3f;
        public const float TitlePopSeconds = 0.45f;
        public const float TitleStartScale = 0.85f;

        EraFlowStage stage = EraFlowStage.Idle;
        float t;
        bool resetSignalled;
        int resets;

        public EraFlowStage Stage { get { return stage; } }
        /// <summary>Sekunden in der aktuellen Phase.</summary>
        public float StageTime { get { return t; } }
        /// <summary>Wie oft Advance in diesem Objekt den Reset gemeldet hat (fuer Tests).</summary>
        public int ResetSignals { get { return resets; } }

        public bool DialogVisible { get { return stage == EraFlowStage.Confirm; } }
        public bool CardVisible { get { return stage == EraFlowStage.CoverIn || stage == EraFlowStage.Hold || stage == EraFlowStage.Reveal; } }
        /// <summary>Waehrend Dialog und Uebergang darf nichts anderes angetippt werden.</summary>
        public bool BlocksInput { get { return stage != EraFlowStage.Idle; } }

        /// <summary>Dialog oeffnen. Nur aus Idle und nur wenn ein Reset erlaubt ist.</summary>
        public bool Open(bool canPrestige)
        {
            if (stage != EraFlowStage.Idle || !canPrestige) return false;
            stage = EraFlowStage.Confirm;
            t = 0f;
            return true;
        }

        public void Cancel()
        {
            if (stage == EraFlowStage.Confirm) stage = EraFlowStage.Idle;
        }

        /// <summary>Bestaetigen. true genau einmal, danach laeuft der Uebergang. Ohne CanPrestige schliesst der Dialog.</summary>
        public bool Confirm(bool canPrestige)
        {
            if (stage != EraFlowStage.Confirm) return false;
            if (!canPrestige)
            {
                stage = EraFlowStage.Idle;
                return false;
            }
            stage = EraFlowStage.CoverIn;
            t = 0f;
            resetSignalled = false;
            return true;
        }

        /// <summary>Zeit weiterschieben. true genau einmal je Durchlauf, wenn die Karte voll deckt: jetzt den Reset ausfuehren.</summary>
        public bool Advance(float dt)
        {
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt <= 0f) return false;
            bool fire = false;
            float left = dt;
            while (left > 0f && CardVisible)
            {
                float dur = StageDuration(stage);
                float step = dur - t;
                if (left < step)
                {
                    t += left;
                    left = 0f;
                    break;
                }
                left -= step;
                t = 0f;
                if (stage == EraFlowStage.CoverIn)
                {
                    stage = EraFlowStage.Hold;
                    if (!resetSignalled)
                    {
                        resetSignalled = true;
                        resets++;
                        fire = true;
                    }
                }
                else if (stage == EraFlowStage.Hold) stage = EraFlowStage.Reveal;
                else stage = EraFlowStage.Idle;
            }
            return fire;
        }

        /// <summary>
        /// Ergebnis des Resets nach Advance true: Gewinn oder minus 1 (kein Reset). Ohne Reset blendet die Karte sofort aus.
        /// true, wenn der Reset erfolgt ist und die Karte das Ergebnis zeigen soll.
        /// </summary>
        public bool ResetResult(int gain)
        {
            if (gain >= 0) return CardVisible;
            Abort();
            return false;
        }

        /// <summary>Reset ist doch nicht erfolgt: Karte sofort ausblenden.</summary>
        public void Abort()
        {
            if (!CardVisible) return;
            stage = EraFlowStage.Reveal;
            t = 0f;
        }

        static float StageDuration(EraFlowStage s)
        {
            switch (s)
            {
                case EraFlowStage.CoverIn: return CoverInSeconds;
                case EraFlowStage.Hold: return HoldSeconds;
                case EraFlowStage.Reveal: return RevealSeconds;
                default: return 0f;
            }
        }

        /// <summary>Deckkraft der Vollbild Karte 0..1.</summary>
        public float CardAlpha
        {
            get
            {
                switch (stage)
                {
                    case EraFlowStage.CoverIn: return FxMath.EaseOutCubic(FxMath.Clamp01(t / CoverInSeconds));
                    case EraFlowStage.Hold: return 1f;
                    case EraFlowStage.Reveal: return 1f - FxMath.Clamp01(t / RevealSeconds);
                    default: return 0f;
                }
            }
        }

        /// <summary>Deckkraft von Titel und Text: erst nach dem Reset sichtbar, blenden mit der Karte aus.</summary>
        public float TextAlpha
        {
            get
            {
                switch (stage)
                {
                    case EraFlowStage.Hold: return FxMath.Clamp01(t / TextFadeSeconds);
                    case EraFlowStage.Reveal: return CardAlpha;
                    default: return 0f;
                }
            }
        }

        /// <summary>Skalierung des Titels: kleiner Sprung beim Erscheinen.</summary>
        public float TitleScale
        {
            get
            {
                if (stage == EraFlowStage.Hold)
                {
                    float k = FxMath.EaseOutBack(FxMath.Clamp01(t / TitlePopSeconds));
                    return TitleStartScale + (1f - TitleStartScale) * k;
                }
                return stage == EraFlowStage.Reveal ? 1f : TitleStartScale;
            }
        }

        public static float TotalSeconds { get { return CoverInSeconds + HoldSeconds + RevealSeconds; } }
    }

    public sealed class EraConfirmRects
    {
        /// <summary>Dialog Karte in Canvas Einheiten (links oben).</summary>
        public UiRect Card;
        /// <summary>Alles Weitere relativ zur Karte.</summary>
        public UiRect Title, Gain, Seals, Bonus, KeepTitle, KeepBody, ResetTitle, ResetBody, Cancel, Go;
    }

    public sealed class EraCardRects
    {
        public UiRect Full, Title, Body;
    }

    /// <summary>Layout von Dialog und Vollbild Karte (reine Rechnung, Canvas Einheiten).</summary>
    public static class EraResetLayout
    {
        public const float MaxCardW = 1000f;
        public const float Margin = 48f;
        public const float Pad = 40f;
        public const float Gap = 16f;
        public const float SectionGap = 32f;
        public const float TitleH = 90f;
        public const float GainH = 72f;
        public const float LineH = 56f;
        public const float BonusH = 96f;
        public const float HeadH = 52f;
        public const float BodyH = 96f;
        public const float ButtonH = 130f;
        public const float ButtonGap = 40f;

        /// <summary>Natuerliche Hoehe des Dialogs.</summary>
        public static float CardHeight
        {
            get
            {
                return Pad + TitleH + Gap + GainH + Gap + LineH + Gap + BonusH + SectionGap
                    + HeadH + Gap + BodyH + SectionGap + HeadH + Gap + BodyH + SectionGap + ButtonH + Pad;
            }
        }

        public static EraConfirmRects Confirm(float canvasW, float canvasH)
        {
            if (!(canvasW > 0f)) canvasW = CanvasMath.RefWidth;
            if (!(canvasH > 0f)) canvasH = CanvasMath.RefHeight;
            var r = new EraConfirmRects();
            float w = canvasW - 2f * Margin;
            if (w > MaxCardW) w = MaxCardW;
            float h = CardHeight;
            float x = (canvasW - w) * 0.5f;
            float y = (canvasH - h) * 0.5f;
            if (y < Margin) y = Margin;
            r.Card = new UiRect(x, y, w, h);

            float iw = w - 2f * Pad;
            float cy = Pad;
            r.Title = new UiRect(Pad, cy, iw, TitleH); cy += TitleH + Gap;
            r.Gain = new UiRect(Pad, cy, iw, GainH); cy += GainH + Gap;
            r.Seals = new UiRect(Pad, cy, iw, LineH); cy += LineH + Gap;
            r.Bonus = new UiRect(Pad, cy, iw, BonusH); cy += BonusH + SectionGap;
            r.KeepTitle = new UiRect(Pad, cy, iw, HeadH); cy += HeadH + Gap;
            r.KeepBody = new UiRect(Pad, cy, iw, BodyH); cy += BodyH + SectionGap;
            r.ResetTitle = new UiRect(Pad, cy, iw, HeadH); cy += HeadH + Gap;
            r.ResetBody = new UiRect(Pad, cy, iw, BodyH); cy += BodyH + SectionGap;
            float bw = (iw - ButtonGap) * 0.5f;
            r.Cancel = new UiRect(Pad, cy, bw, ButtonH);
            r.Go = new UiRect(Pad + bw + ButtonGap, cy, bw, ButtonH);
            return r;
        }

        public static EraCardRects Card(float canvasW, float canvasH)
        {
            if (!(canvasW > 0f)) canvasW = CanvasMath.RefWidth;
            if (!(canvasH > 0f)) canvasH = CanvasMath.RefHeight;
            var r = new EraCardRects();
            r.Full = new UiRect(0f, 0f, canvasW, canvasH);
            float iw = canvasW - 2f * Margin;
            float ty = canvasH * 0.38f;
            r.Title = new UiRect(Margin, ty, iw, 140f);
            r.Body = new UiRect(Margin, ty + 140f + 24f, iw, 150f);
            return r;
        }
    }
}
