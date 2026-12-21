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

        const double SaveIntervalSeconds = 20.0;
        const float RefreshSeconds = 0.1f;
        static readonly double[] SpeedFactors = { 1.0, 10.0, 60.0 };

        GameState _g;
        GatewrightParams _p;
        EraParams _e;
        string _dir;

        readonly TickAccumulator _acc = new TickAccumulator(TickAccumulator.DefaultMaxTicksPerFrame);
        readonly IntervalTimer _saveTimer = new IntervalTimer(SaveIntervalSeconds);
        readonly ReturnTracker _return = new ReturnTracker();

        GameView _view;
        int _speedIndex;
        float _refreshT;
        bool _dirty = true;
        bool _quitSaved;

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
            MonetizationRuntime.Init(_dir, delegate { return _g; });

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
                SaveService.Save(_dir, _g, DateTime.UtcNow);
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
            WelcomeModel m = WelcomeModel.Create(report.HoursReal, report.HoursCredited, report.GoldEarned,
                report.WavesAdvanced, report.Capped, report.ClockWentBackwards, _p.OffCapH, Array.Exists(_g.Mgr, delegate (bool x) { return x; }));
            _view.ShowWelcome(m);
        }

        /// <summary>
        /// Rueckkehr in die App: Beim Verlassen wurde gespeichert. Hier wird der Stand neu ueber
        /// SaveService.LoadOrNew eingelesen, das die Abwesenheit als Offline Zeit verrechnet.
        /// </summary>
        void ReloadAfterReturn()
        {
            OfflineReport report = null;
            _g = LoadState(out report);
            _acc.Reset();
            _saveTimer.Reset();
            _view.ResetTracking(_g);
            _dirty = true;
            ShowWelcomeIfNeeded(report);
        }

        void OnApplicationPause(bool paused)
        {
            if (_g == null) return;
            if (paused)
            {
                SaveNow();
                _return.Leave();
            }
            else if (_return.Return())
            {
                ReloadAfterReturn();
            }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (_g == null) return;
            if (!hasFocus)
            {
                SaveNow();
                _return.Leave();
            }
            else if (_return.Return())
            {
                ReloadAfterReturn();
            }
        }

        void OnApplicationQuit()
        {
            if (_quitSaved) return;
            _quitSaved = true;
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

            if (_saveTimer.Add(dt))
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

        public void DoPrestige()
        {
            // Genau ein Reset, nur mit CanPrestige, Speichern direkt danach (EraResetAction).
            int gain = EraResetAction.TryReset(_g, ViewModelBuilder.RunDays(_g), SaveNow);
            if (gain < 0) return;
            _saveTimer.Reset();
            _view.ResetTracking(_g);
            _view.ShowBanner(GameTexts.PrestigeDoneBanner(gain), UiKit.ColPrestige);
            _dirty = true;
        }

        public void CycleSpeed()
        {
            _speedIndex = (_speedIndex + 1) % SpeedFactors.Length;
            _acc.Factor = SpeedFactors[_speedIndex];
            _view.SetSpeedLabel(SpeedFactors[_speedIndex]);
        }
    }
}
