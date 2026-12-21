using System;
using Gatewright.Core;
using Gatewright.Core.Persistence;
using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>
    /// Spielschleife. Haelt den GameState, tickt je volle Sekunde, speichert und laedt.
    /// Die Rechenlogik (Ticks aus Delta, Intervall, Rueckkehr Merker) liegt in reinen Klassen (TimeLogic.cs).
    /// </summary>
    public sealed class GameRunner : MonoBehaviour
    {
        public static GameRunner Instance { get; private set; }

        const float RefreshSeconds = 0.1f;
        static readonly double[] SpeedFactors = { 1.0, 10.0, 60.0 };

        GameState _g;
        GatewrightParams _p;
        EraParams _e;
        string _dir;

        readonly TickAccumulator _acc = new TickAccumulator(TickAccumulator.DefaultMaxTicksPerFrame);
        // Speichern bei Verlassen, periodisch (Intervall als Parameter) und Beenden; Gutschrift bei Rueckkehr (AppLifecycle.cs).
        readonly AppLifecycle _life = new AppLifecycle(AppLifecycle.DefaultSaveIntervalSeconds);
        OfflineReport _pendingWelcome;

        GameView _view;
        int _speedIndex;
        float _refreshT;
        bool _dirty = true;

        /// <summary>Aktueller Spielzustand (nur lesen). Fuer die neue Oberflaeche unter Game/Ui.</summary>
        public GameState State { get { return _g; } }

        /// <summary>Bruchteil der laufenden Sekunde 0..1. Fuer die neue Oberflaeche unter Game/Ui.</summary>
        public double PartialSeconds { get { return _acc.Fraction; } }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _p = new GatewrightParams();
            _e = new EraParams();
            _dir = Application.persistentDataPath;

            OfflineReport report = null;
            _g = LoadState(out report);
            MonetizationRuntime.Init(_dir, delegate { return _g; }, SaveNow);

            GameView.EnsureEventSystem(transform);
            _view = new GameView(this);
            _view.Build(transform);
            Fx.EnsureRunner(transform);
            _view.SetSpeedLabel(SpeedFactors[_speedIndex]);
            _view.ResetTracking(_g);
            ShowWelcomeIfNeeded(report);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ------------------------------------------------------------ Laden und Speichern

        GameState LoadState(out OfflineReport report)
        {
            report = null;
            GameState g = null;
            try
            {
                g = SaveService.LoadOrNew(_dir, _p, _e, DateTime.UtcNow, false, out report);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Laden fehlgeschlagen, neues Spiel: " + ex.Message);
                report = null;
            }
            if (g == null)
            {
                g = new GameState(_p, _e);
            }
            // Das Spiel laeuft immer im Spieler Modus (kein automatisches Kaufen).
            g.PlayerMode = true;
            return g;
        }

        void SaveNow()
        {
            if (_g == null)
            {
                return;
            }
            try
            {
                if (!SaveService.Save(_dir, _g, DateTime.UtcNow)) Debug.LogWarning("Speichern fehlgeschlagen.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Speichern fehlgeschlagen: " + ex.Message);
            }
        }

        void ShowWelcomeIfNeeded(OfflineReport report)
        {
            MonetizationRuntime.OnOfflineReport(report);
            if (report == null || _view == null)
            {
                return;
            }
            if (!WelcomeModel.ShouldShow(report.HoursReal, report.ClockWentBackwards))
            {
                return;
            }
            _pendingWelcome = report;
            WelcomeModel m = WelcomeModel.Create(report.HoursReal, report.HoursCredited, report.GoldEarned,
                report.WavesAdvanced, report.Capped, report.ClockWentBackwards, _p.OffCapH, Array.Exists(_g.Mgr, delegate (bool x) { return x; }));
            _view.ShowWelcome(m);
        }

        /// <summary>Fuer die neue Oberflaeche: Bericht der letzten Abwesenheit, einmal abholbar (null wenn keiner).</summary>
        public OfflineReport TakeWelcomeReport()
        {
            OfflineReport r = _pendingWelcome;
            _pendingWelcome = null;
            return r;
        }

        static long NowMs()
        {
            return OfflineClock.ToUnixMs(DateTime.UtcNow);
        }

        void OnLeave()
        {
            if (_g != null && _life.Leave(NowMs())) SaveNow();
        }

        /// <summary>
        /// Rueckkehr in die App: Die Abwesenheit wird im Speicher angerechnet (kein Neuladen, kein Verlust wenn das
        /// Speichern beim Verlassen scheiterte). Live gespielte Zeit zaehlt nicht doppelt, Uhr zurueck gibt nichts.
        /// </summary>
        void OnReturn()
        {
            long since;
            if (_g == null || !_life.Return(NowMs(), out since)) return;
            OfflineReport report = SaveService.ApplyOfflineSince(_g, since, _p, DateTime.UtcNow, false);
            _acc.Reset();
            _view.ResetTracking(_g);
            _dirty = true;
            SaveNow();
            MonetizationRuntime.OnReturn(report);
            ShowWelcomeIfNeeded(report);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) OnLeave(); else OnReturn();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) OnLeave(); else OnReturn();
        }

        void OnApplicationQuit()
        {
            if (_life.Quit()) SaveNow();
        }

        /// <summary>Loescht den Spielstand (Hauptdatei und Backup) und startet ein neues Spiel. Einstellungen bleiben.</summary>
        public void ResetGame()
        {
            if (!SaveService.Delete(_dir)) Debug.LogWarning("Loeschen des Spielstands fehlgeschlagen.");
            _g = new GameState(_p, _e);
            _g.PlayerMode = true;
            _pendingWelcome = null;
            // Offene Werbe Angebote gehoeren zum alten Spiel (auch waehrend einer laufenden Werbung).
            MonetizationRuntime.InvalidateOffers();
            _acc.Reset();
            _life.ResetTimer();
            _view.ResetTracking(_g);
            _dirty = true;
            SaveNow();
        }

        // ------------------------------------------------------------ Schleife

        void Update()
        {
            if (_g == null || _view == null) return;

            double dt = Time.unscaledDeltaTime;
            int ticks = _acc.Advance(dt);
            for (int i = 0; i < ticks; i++)
            {
                _g.Tick();
            }

            if (!_life.IsAway) MonetizationRuntime.Frame(dt);
            if (_life.Frame(dt))
            {
                SaveNow();
            }

            _refreshT += (float)dt;
            if (ticks > 0 || _dirty || _refreshT >= RefreshSeconds)
            {
                _refreshT = 0f;
                _dirty = false;
                _view.Refresh(_g, _acc.Fraction);
            }
            _view.Update();
        }

        // ------------------------------------------------------------ Aktionen der Oberflaeche

        public void BuyBusiness(int i)
        {
            if (_g.TryBuyBusiness(i))
            {
                _dirty = true;
                _view.PlayPurchase(_view.GetBusinessRow(i), "+1", UiKit.ColGold);
            }
        }

        public void BuyManager(int i)
        {
            if (_g.TryBuyManager(i))
            {
                _dirty = true;
                _view.PlayPurchase(_view.GetBusinessRow(i), "Manager", UiKit.ColGoodLight);
            }
        }

        public void BuyDefense(int kind)
        {
            if (kind < 0 || kind > 2) return;
            if (_g.TryBuyDefense((DefenseKind)kind))
            {
                _dirty = true;
                _view.PlayPurchase(_view.GetDefenseRow(kind), "+1", UiKit.ColWave);
            }
        }

        public int ExpectedPrestigeGain()
        {
            return _g.Gain(ViewModelBuilder.RunDays(_g));
        }

        /// <summary>Alte Oberflaeche (GameView): Reset und danach das PrestigeDoneBanner.</summary>
        public void DoPrestige()
        {
            int gain = DoEraReset();
            if (gain >= 0) _view.ShowBanner(GameTexts.PrestigeDoneBanner(gain), UiKit.ColPrestige);
        }

        /// <summary>
        /// Genau ein Reset, nur mit CanPrestige, Speichern direkt danach (EraResetAction). Gewinn oder minus 1.
        /// Ohne Banner: die neue Oberflaeche zeigt das Ergebnis auf der Uebergangskarte.
        /// </summary>
        public int DoEraReset()
        {
            int gain = EraResetAction.TryReset(_g, ViewModelBuilder.RunDays(_g), SaveNow);
            if (gain < 0) return -1;
            MonetizationRuntime.InvalidateOffers();
            _life.ResetTimer();
            _view.ResetTracking(_g);
            _dirty = true;
            return gain;
        }

        public void CycleSpeed()
        {
            _speedIndex = (_speedIndex + 1) % SpeedFactors.Length;
            _acc.Factor = SpeedFactors[_speedIndex];
            _view.SetSpeedLabel(SpeedFactors[_speedIndex]);
        }
    }
}
