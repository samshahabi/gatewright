using System;

namespace Gatewright.Game
{
    /// <summary>
    /// Lebenszyklus der App ohne UnityEngine: wann gespeichert wird und ab wann die Abwesenheit angerechnet wird.
    /// Zeiten kommen als Unix Millisekunden (UTC) von aussen.
    /// Regeln:
    /// 1. Verlassen (Pause oder Fokusverlust) speichert genau einmal, auch wenn beide Meldungen kommen.
    /// 2. Rueckkehr rechnet nur einmal an, auch wenn Pause(false) und Focus(true) beide kommen.
    /// 3. Lief das Spiel waehrend der Abwesenheit weiter (Editor, Fokus weg ohne Pause), zaehlt diese Zeit
    ///    nicht doppelt: Die Gutschrift beginnt erst nach der live gespielten Zeit.
    /// 4. Uhr zurueckgestellt: Der Beginn bleibt der Zeitpunkt des Verlassens, damit der Kern das erkennt.
    /// 5. Periodisch speichern im Intervall (Parameter), Beenden speichert genau einmal.
    /// </summary>
    public sealed class AppLifecycle
    {
        /// <summary>Standard Intervall fuer das periodische Speichern in Sekunden.</summary>
        public const double DefaultSaveIntervalSeconds = 20.0;

        readonly IntervalTimer _saveTimer;
        bool _away;
        bool _quitSaved;
        long _leaveMs;
        double _liveSecondsAway;

        public AppLifecycle() : this(DefaultSaveIntervalSeconds) { }

        public AppLifecycle(double saveIntervalSeconds)
        {
            SaveIntervalSeconds = saveIntervalSeconds > 0 && !double.IsNaN(saveIntervalSeconds) && !double.IsInfinity(saveIntervalSeconds)
                ? saveIntervalSeconds : DefaultSaveIntervalSeconds;
            _saveTimer = new IntervalTimer(SaveIntervalSeconds);
        }

        public double SaveIntervalSeconds { get; private set; }

        public bool IsAway { get { return _away; } }

        /// <summary>Live gespielte Sekunden seit dem Verlassen (nur zur Pruefung).</summary>
        public double LiveSecondsAway { get { return _liveSecondsAway; } }

        /// <summary>App geht in den Hintergrund oder verliert den Fokus. True: jetzt speichern.</summary>
        public bool Leave(long nowMs)
        {
            if (_away) return false;
            _away = true;
            _leaveMs = nowMs;
            _liveSecondsAway = 0;
            return true;
        }

        /// <summary>
        /// Pro Frame mit der echten Zeit seit dem letzten Frame. True: periodisch speichern.
        /// Laeuft der Frame waehrend der Abwesenheit, wird die Zeit als live gespielt gemerkt.
        /// </summary>
        public bool Frame(double realDeltaSeconds)
        {
            if (_away && realDeltaSeconds > 0 && !double.IsNaN(realDeltaSeconds) && !double.IsInfinity(realDeltaSeconds))
            {
                _liveSecondsAway += realDeltaSeconds;
            }
            return _saveTimer.Add(realDeltaSeconds);
        }

        /// <summary>
        /// App ist zurueck. True genau beim ersten Aufruf nach Leave; dann ist creditSinceMs der Beginn der
        /// anzurechnenden Abwesenheit (fuer SaveService.ApplyOfflineSince).
        /// </summary>
        public bool Return(long nowMs, out long creditSinceMs)
        {
            creditSinceMs = nowMs;
            if (!_away) return false;
            _away = false;
            _saveTimer.Reset();
            creditSinceMs = CreditStart(_leaveMs, _liveSecondsAway, nowMs);
            _liveSecondsAway = 0;
            return true;
        }

        /// <summary>Beenden: true nur beim ersten Mal.</summary>
        public bool Quit()
        {
            if (_quitSaved) return false;
            _quitSaved = true;
            return true;
        }

        /// <summary>Nach Laden oder Zuruecksetzen: Intervall neu starten.</summary>
        public void ResetTimer()
        {
            _saveTimer.Reset();
        }

        /// <summary>
        /// Beginn der Gutschrift: Verlassen plus live gespielte Zeit, hoechstens jetzt.
        /// Liegt jetzt vor dem Verlassen (Uhr zurueck), bleibt der Beginn beim Verlassen.
        /// </summary>
        public static long CreditStart(long leaveMs, double liveSeconds, long nowMs)
        {
            if (nowMs < leaveMs) return leaveMs;
            double live = liveSeconds > 0 && !double.IsNaN(liveSeconds) && !double.IsInfinity(liveSeconds) ? liveSeconds : 0;
            double start = leaveMs + Math.Floor(live * 1000.0);
            if (start >= nowMs) return nowMs;
            return (long)start;
        }
    }
}
