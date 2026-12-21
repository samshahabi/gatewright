using System;

namespace Gatewright.Game
{
    /// <summary>Masse der Hinweisblase in Canvas Einheiten.</summary>
    public static class OnboardingMetrics
    {
        public const float MaxBubbleW = 1000f;
        public const float Margin = 36f;
        public const float Pad = 36f;
        public const int FontSize = 44;
        /// <summary>Mittlere Zeichenbreite als Anteil der Schriftgröße (Schätzung für den Umbruch).</summary>
        public const float CharWidth = 0.55f;
        public const float LineHeight = 1.3f;
        public const float ButtonH = 110f;
        public const float ButtonGap = 24f;
        public const float TextButtonGap = 28f;
        /// <summary>Kantenlänge des Pfeil Quadrats (45 Grad gedreht).</summary>
        public const float Arrow = 44f;
        /// <summary>Abstand zwischen Pfeilspitze und Ziel.</summary>
        public const float Gap = 16f;
        public const float HighlightPad = 12f;
        public const float PulsePeriod = 1.2f;
        public const float PulsePeak = 1.06f;
        public const float PulseAlphaMin = 0.45f;
        public const float PulseAlphaMax = 0.95f;
    }

    public sealed class OnboardingBubbleRects
    {
        public UiRect Bubble;
        /// <summary>Relativ zur Blase.</summary>
        public UiRect Text;
        /// <summary>Relativ zur Blase. W = 0, wenn kein Knopf "Verstanden".</summary>
        public UiRect Ok;
        /// <summary>Relativ zur Blase.</summary>
        public UiRect Skip;
        public bool HasArrow;
        /// <summary>Mittelpunkt des Pfeils in Canvas Einheiten.</summary>
        public float ArrowX, ArrowY;
        /// <summary>true: Blase liegt über dem Ziel, Pfeil an der Unterkante.</summary>
        public bool Above;
        public bool HasHighlight;
        public UiRect Highlight;
    }

    /// <summary>Reine Layout Rechnung für Hinweisblase und Hervorhebung. Kein UnityEngine.</summary>
    public static class OnboardingLayout
    {
        /// <summary>
        /// Rechteck eines Ziels in Canvas Einheiten. scrollY = Verschiebung der Betriebsliste nach oben,
        /// sheetDown = Gebäudekarte unterhalb ihrer offenen Position (0 = ganz offen). false, wenn das Ziel nicht sichtbar ist.
        /// </summary>
        public static bool TargetRect(UiLayoutResult l, HintTarget t, float scrollY, float sheetDown, out UiRect r)
        {
            r = new UiRect(0f, 0f, 0f, 0f);
            if (l == null) return false;
            switch (t.Kind)
            {
                case HintTargetKind.BuildingRow:
                case HintTargetKind.BuildingBuy:
                {
                    if (t.Index < 0 || t.Index >= UiMetrics.MaxRows) return false;
                    UiRect row = new UiRect(l.Viewport.X, l.Viewport.Y + UiLayoutCalc.RowTop(t.Index) - scrollY, l.Viewport.W, UiMetrics.RowH);
                    if (t.Kind == HintTargetKind.BuildingBuy)
                    {
                        UiRect b = UiLayoutCalc.Row(l.Viewport.W).Button;
                        row = new UiRect(row.X + b.X, row.Y + b.Y, b.W, b.H);
                    }
                    if (!l.Viewport.Contains(row)) return false;
                    r = row;
                    return true;
                }
                case HintTargetKind.SheetUpgrade:
                case HintTargetKind.SheetManager:
                {
                    if (sheetDown > 1f) return false;
                    UiSheetRects s = UiLayoutCalc.Sheet(l.Sheet.W);
                    UiRect b = t.Kind == HintTargetKind.SheetUpgrade ? s.Upgrade : s.Manager;
                    r = b.Offset(l.Sheet.X, l.Sheet.Y + sheetDown);
                    return true;
                }
                case HintTargetKind.Tab:
                    if (l.Tabs == null || t.Index < 0 || t.Index >= l.Tabs.Length) return false;
                    r = l.Tabs[t.Index];
                    return true;
            }
            return false;
        }

        public static float BubbleWidth(float canvasW)
        {
            return Math.Max(200f, Math.Min(OnboardingMetrics.MaxBubbleW, canvasW - 2f * OnboardingMetrics.Margin));
        }

        /// <summary>Geschätzte Zeilenzahl für den Umbruch (mindestens 1).</summary>
        public static int Lines(int textLength, float textW)
        {
            float perLine = textW / (OnboardingMetrics.FontSize * OnboardingMetrics.CharWidth);
            if (perLine < 1f) perLine = 1f;
            int n = (int)Math.Ceiling(Math.Max(0, textLength) / perLine);
            return n < 1 ? 1 : n;
        }

        public static float BubbleHeight(int textLength, float bubbleW)
        {
            float textW = bubbleW - 2f * OnboardingMetrics.Pad;
            float textH = Lines(textLength, textW) * OnboardingMetrics.FontSize * OnboardingMetrics.LineHeight;
            return OnboardingMetrics.Pad + textH + OnboardingMetrics.TextButtonGap + OnboardingMetrics.ButtonH + OnboardingMetrics.Pad;
        }

        /// <summary>
        /// Platziert die Blase. Mit Ziel bevorzugt darüber, sonst darunter, sonst so gut es geht.
        /// Ohne Ziel mittig im freien Bereich der Dorfszene. Bleibt immer zwischen oberer Leiste und Canvas Unterkante.
        /// </summary>
        public static OnboardingBubbleRects Place(UiLayoutResult l, bool hasTarget, UiRect target, int textLength, bool showOk)
        {
            var o = new OnboardingBubbleRects();
            if (l == null) return o;
            float m = OnboardingMetrics.Margin;
            float w = BubbleWidth(l.CanvasW);
            float h = BubbleHeight(textLength, w);
            float top = l.TopBar.Bottom + m;
            float bottom = l.CanvasH - m;
            float reach = OnboardingMetrics.Arrow * 0.5f + OnboardingMetrics.Gap;
            float x = (l.CanvasW - w) * 0.5f;
            float y;

            if (!hasTarget)
            {
                float sceneBottom = Math.Max(top + h, l.Scene.Bottom - m);
                y = top + (sceneBottom - top - h) * 0.5f;
            }
            else
            {
                float cx = target.X + target.W * 0.5f;
                x = Clamp(cx - w * 0.5f, m, l.CanvasW - m - w);
                float above = target.Y - reach - h;
                float below = target.Bottom + reach;
                if (above >= top) { y = above; o.Above = true; }
                else if (below + h <= bottom) { y = below; o.Above = false; }
                else { y = top; o.Above = false; }
                // Pfeil nur, wenn er wirklich an das Ziel grenzt (nicht im Notfall Fall).
                o.HasArrow = y == above || y == below;
                o.ArrowX = Clamp(cx, x + OnboardingMetrics.Pad + OnboardingMetrics.Arrow, x + w - OnboardingMetrics.Pad - OnboardingMetrics.Arrow);
                o.ArrowY = o.Above ? y + h : y;
                o.HasHighlight = true;
                float p = OnboardingMetrics.HighlightPad;
                o.Highlight = new UiRect(target.X - p, target.Y - p, target.W + 2f * p, target.H + 2f * p);
            }
            if (y + h > bottom) y = Math.Max(top, bottom - h);
            if (y < top) y = top;
            o.Bubble = new UiRect(x, y, w, h);

            float pad = OnboardingMetrics.Pad;
            float inner = w - 2f * pad;
            float by = h - pad - OnboardingMetrics.ButtonH;
            o.Text = new UiRect(pad, pad, inner, by - OnboardingMetrics.TextButtonGap - pad);
            if (showOk)
            {
                float bw = (inner - OnboardingMetrics.ButtonGap) * 0.5f;
                o.Skip = new UiRect(pad, by, bw, OnboardingMetrics.ButtonH);
                o.Ok = new UiRect(pad + bw + OnboardingMetrics.ButtonGap, by, bw, OnboardingMetrics.ButtonH);
            }
            else
            {
                float bw = (inner - OnboardingMetrics.ButtonGap) * 0.5f;
                o.Skip = new UiRect(w - pad - bw, by, bw, OnboardingMetrics.ButtonH);
                o.Ok = new UiRect(0f, 0f, 0f, 0f);
            }
            return o;
        }

        /// <summary>Puls der Hervorhebung zur Zeit t (Sekunden): Skalierung 1 bis PulsePeak, Deckkraft dazwischen.</summary>
        public static void Pulse(float t, out float scale, out float alpha)
        {
            float period = OnboardingMetrics.PulsePeriod;
            float phase = t <= 0f || float.IsNaN(t) ? 0f : (t % period) / period;
            scale = FxMath.PulseCurve(phase, OnboardingMetrics.PulsePeak);
            float k = (scale - 1f) / (OnboardingMetrics.PulsePeak - 1f);
            alpha = FxMath.Lerp(OnboardingMetrics.PulseAlphaMin, OnboardingMetrics.PulseAlphaMax, k);
        }

        static float Clamp(float v, float lo, float hi)
        {
            if (hi < lo) return lo;
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
