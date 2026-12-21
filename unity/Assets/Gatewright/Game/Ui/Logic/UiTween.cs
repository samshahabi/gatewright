using System;

namespace Gatewright.Game
{
    public enum Ease { Linear = 0, OutCubic = 1, InCubic = 2, OutBack = 3 }

    public static class Easing
    {
        public static float Apply(Ease e, float t)
        {
            t = FxMath.Clamp01(t);
            switch (e)
            {
                case Ease.OutCubic: return FxMath.EaseOutCubic(t);
                case Ease.InCubic: return t * t * t;
                case Ease.OutBack: return FxMath.EaseOutBack(t);
                default: return t;
            }
        }
    }

    /// <summary>
    /// Kleine Tween Hilfe ohne UnityEngine: ein Wert wandert in einer Dauer von From nach To.
    /// Der Aufrufer ruft Advance(dt) je Frame. Ungueltige Eingaben (NaN, negative Zeit) aendern nichts.
    /// </summary>
    public sealed class TweenState
    {
        float from, to, duration, elapsed;
        Ease ease = Ease.Linear;
        float value;
        bool running;

        public float Value { get { return value; } }
        public bool Running { get { return running; } }
        public float Target { get { return to; } }

        public void Snap(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) v = 0f;
            from = to = value = v;
            elapsed = duration = 0f;
            running = false;
        }

        public void Start(float fromValue, float toValue, float seconds, Ease e)
        {
            if (float.IsNaN(fromValue) || float.IsInfinity(fromValue)) fromValue = 0f;
            if (float.IsNaN(toValue) || float.IsInfinity(toValue)) toValue = fromValue;
            from = fromValue;
            to = toValue;
            ease = e;
            elapsed = 0f;
            duration = (float.IsNaN(seconds) || seconds < 0f) ? 0f : seconds;
            value = from;
            running = true;
            if (duration <= 0f) Finish();
        }

        /// <summary>Startet vom aktuellen Wert aus neu (zum Beispiel wenn ein Sheet mitten im Oeffnen geschlossen wird).</summary>
        public void RetargetTo(float toValue, float seconds, Ease e)
        {
            Start(value, toValue, seconds, e);
        }

        public void Finish()
        {
            value = to;
            elapsed = duration;
            running = false;
        }

        public float Advance(float dt)
        {
            if (!running) return value;
            if (float.IsNaN(dt) || dt <= 0f) return value;
            elapsed += dt;
            if (elapsed >= duration)
            {
                Finish();
                return value;
            }
            float t = elapsed / duration;
            value = from + (to - from) * Easing.Apply(ease, t);
            return value;
        }
    }

    /// <summary>Zustand des Bottom Sheets. Progress 0 = ganz unten (weg), 1 = voll eingefahren.</summary>
    public sealed class SheetState
    {
        public const float OpenSeconds = 0.30f;
        public const float CloseSeconds = 0.22f;

        readonly TweenState tween = new TweenState();
        bool wantOpen;

        public bool WantsOpen { get { return wantOpen; } }
        public float Progress { get { return tween.Value; } }
        /// <summary>Sheet muss gezeichnet werden (offen oder noch auf dem Weg).</summary>
        public bool Visible { get { return wantOpen || tween.Value > 0.001f; } }
        public bool Animating { get { return tween.Running; } }

        public void Open()
        {
            if (wantOpen) return;
            wantOpen = true;
            float remaining = 1f - tween.Value;
            tween.Start(tween.Value, 1f, OpenSeconds * remaining, Ease.OutCubic);
        }

        public void Close()
        {
            if (!wantOpen && tween.Value <= 0f) return;
            wantOpen = false;
            float remaining = tween.Value;
            tween.Start(tween.Value, 0f, CloseSeconds * remaining, Ease.InCubic);
        }

        public void Advance(float dt)
        {
            tween.Advance(dt);
        }

        /// <summary>Verschiebung nach unten in Canvas Einheiten (0 = voll sichtbar, sheetHeight = weg).</summary>
        public float OffsetDown(float sheetHeight)
        {
            return (1f - FxMath.Clamp01(tween.Value)) * sheetHeight;
        }

        public float ScrimAlpha(float maxAlpha)
        {
            return FxMath.Clamp01(tween.Value) * maxAlpha;
        }
    }
}
