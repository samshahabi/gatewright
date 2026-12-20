using System;

namespace Gatewright.Game
{
    /// <summary>
    /// Wandelt Frame Zeit in volle Sekunden Ticks um. Reine Logik, kein UnityEngine.
    /// Mehr als MaxTicksPerFrame Ticks in einem Frame werden verworfen (ganze Sekunden), der Bruchteil bleibt.
    /// </summary>
    public sealed class TickAccumulator
    {
        public const int DefaultMaxTicksPerFrame = 5;

        readonly int _maxTicks;
        double _acc;

        /// <summary>Debug Zeitfaktor, Standard 1.</summary>
        public double Factor = 1.0;

        /// <summary>Im letzten Advance verworfene Ticks.</summary>
        public double DroppedLast { get; private set; }

        /// <summary>Bruchteil einer Sekunde, der noch auf den naechsten Tick wartet (0 bis kleiner 1).</summary>
        public double Fraction { get { return _acc; } }

        public TickAccumulator() : this(DefaultMaxTicksPerFrame) { }

        public TickAccumulator(int maxTicksPerFrame)
        {
            _maxTicks = maxTicksPerFrame < 1 ? 1 : maxTicksPerFrame;
        }

        public void Reset()
        {
            _acc = 0;
            DroppedLast = 0;
        }

        /// <summary>Gibt zurueck, wie viele Ticks in diesem Frame auszufuehren sind.</summary>
        public int Advance(double deltaSeconds)
        {
            DroppedLast = 0;
            double dt = deltaSeconds;
            if (double.IsNaN(dt) || double.IsInfinity(dt) || dt <= 0) return 0;
            double f = Factor;
            if (double.IsNaN(f) || double.IsInfinity(f) || f <= 0) f = 1.0;

            _acc += dt * f;
            double whole = Math.Floor(_acc);
            _acc -= whole;
            if (whole <= 0) return 0;
            if (whole > _maxTicks)
            {
                DroppedLast = whole - _maxTicks;
                return _maxTicks;
            }
            return (int)whole;
        }
    }

    /// <summary>Feste Intervall Uhr (zum Beispiel Speichern alle 20 s).</summary>
    public sealed class IntervalTimer
    {
        readonly double _interval;
        double _t;

        public IntervalTimer(double intervalSeconds)
        {
            _interval = intervalSeconds <= 0 ? 1 : intervalSeconds;
        }

        public void Reset() { _t = 0; }

        /// <summary>True genau dann, wenn das Intervall abgelaufen ist (danach neu gestartet).</summary>
        public bool Add(double deltaSeconds)
        {
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds <= 0) return false;
            _t += deltaSeconds;
            if (_t < _interval) return false;
            _t = 0;
            return true;
        }
    }

    /// <summary>
    /// Merkt, ob die App im Hintergrund war. Pause(false) und Focus(true) kommen auf iOS oft beide,
    /// aber nur der erste Aufruf nach dem Verlassen meldet true (so wird nur einmal neu geladen).
    /// </summary>
    public sealed class ReturnTracker
    {
        bool _away;

        public bool IsAway { get { return _away; } }

        public void Leave() { _away = true; }

        public bool Return()
        {
            if (!_away) return false;
            _away = false;
            return true;
        }
    }
}
