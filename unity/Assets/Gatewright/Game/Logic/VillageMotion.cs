using System;

namespace Gatewright.Game
{
    /// <summary>
    /// Kleine Tween Hilfe: ein Zeitgeber von 0 bis 1 über eine Dauer. Keine Allokation pro Frame,
    /// kein UnityEngine. Die Kurven stehen in VillageMotion, die Easings in FxMath.
    /// </summary>
    public sealed class Tween
    {
        public const float MaxDt = 0.1f;

        float _duration = 1f;
        float _time;
        bool _active;

        public bool Active { get { return _active; } }
        public float Duration { get { return _duration; } }

        /// <summary>Fortschritt 0 bis 1. Ohne laufenden Tween 1.</summary>
        public float Progress
        {
            get { return _active ? FxMath.Clamp01(_time / _duration) : 1f; }
        }

        public void Start(float duration)
        {
            _duration = duration > 0.0001f ? duration : 0.0001f;
            _time = 0f;
            _active = true;
        }

        public void Stop()
        {
            _active = false;
            _time = 0f;
        }

        /// <summary>Rückt die Zeit vor. Gibt true zurück, solange der Tween läuft. Große dt werden auf MaxDt begrenzt.</summary>
        public bool Advance(float dt)
        {
            if (!_active) return false;
            if (float.IsNaN(dt) || dt <= 0f) return true;
            _time += dt > MaxDt ? MaxDt : dt;
            if (_time >= _duration)
            {
                _active = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>Kurven für die sanften Animationen der Dorfszene. Reine Mathe, kein UnityEngine.</summary>
    public static class VillageMotion
    {
        public const float TapDuration = 0.45f;
        public const float PopDuration = 0.35f;
        public const float TapSquash = 0.07f;
        public const float PopStartScale = 0.6f;
        public const int SmokePuffs = 5;
        public const float SmokeCycleSeconds = 2.6f;
        public const float SmokeRise = 1.0f;

        /// <summary>
        /// Wippen beim Tippen: erst leicht gestaucht, dann gestreckt, abklingend. Bei t = 0 und t = 1 genau (1, 1).
        /// Höhe und Breite gegenläufig, damit das Volumen ungefähr gleich bleibt.
        /// </summary>
        public static void TapScale(float t, out float sx, out float sy)
        {
            t = FxMath.Clamp01(t);
            if (t <= 0f || t >= 1f)
            {
                sx = 1f;
                sy = 1f;
                return;
            }
            float u = 1f - t;
            float w = (float)Math.Sin(t * Math.PI * 4.0) * u * u;
            sy = 1f - TapSquash * w;
            sx = 1f + TapSquash * 0.5f * w;
        }

        /// <summary>Aufpoppen bei Stufenwechsel: Skalierung von PopStartScale über leichtes Überschwingen auf 1.</summary>
        public static float PopScale(float t)
        {
            t = FxMath.Clamp01(t);
            return PopStartScale + (1f - PopStartScale) * FxMath.EaseOutBack(t);
        }

        /// <summary>Phase 0 bis 1 eines Rauchpuffs. Index versetzt die Puffs gleichmäßig.</summary>
        public static float SmokePhase(float time, int index)
        {
            float p = time / SmokeCycleSeconds + (float)index / SmokePuffs;
            p -= (float)Math.Floor(p);
            return p;
        }

        /// <summary>Zustand eines Puffs: steigt, driftet leicht, wird größer und blendet ein und aus (Alpha 0 an beiden Enden).</summary>
        public static void SmokeState(float phase, out float x, out float y, out float scale, out float alpha)
        {
            phase = FxMath.Clamp01(phase);
            x = (float)Math.Sin(phase * 3.0) * 0.12f;
            y = SmokeRise * FxMath.EaseOutCubic(phase);
            scale = 0.35f + 0.65f * phase;
            alpha = 0.55f * (float)Math.Sin(phase * Math.PI);
        }
    }
}
