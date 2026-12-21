using Gatewright.Core.Persistence;
using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>
    /// Haengt Willkommen Fenster und Einstellungen an die neue Oberflaeche. UiHost ruft nur Build und Tick auf,
    /// damit UiShell und UiHost fast unveraendert bleiben.
    /// </summary>
    internal sealed class UiLifecycleUi
    {
        readonly UiArt art;
        readonly IUiLifecycleSource source = new GameRunnerLifecycleSource();
        SettingsStore store;
        IHaptics haptics;
        UiWelcome welcome;
        UiSettings settings;

        public UiLifecycleUi(UiArt art)
        {
            this.art = art;
        }

        /// <summary>Einstellungen fuer andere Teile (zum Beispiel spaeter Audio). Null vor Build.</summary>
        public SettingsStore Settings { get { return store; } }
        public IHaptics Haptics { get { return haptics; } }

        /// <summary>Willkommen Fenster offen (blockiert das Onboarding).</summary>
        public bool WelcomeOpen { get { return welcome != null && welcome.Visible; } }
        /// <summary>Einstellungen offen (blockiert das Onboarding).</summary>
        public bool SettingsOpen { get { return settings != null && settings.Visible; } }

        public void Build(UiShell shell)
        {
            store = new SettingsStore(Application.persistentDataPath);
            haptics = new DeviceHaptics(store);
            welcome = new UiWelcome(art, haptics);
            welcome.Collected += delegate { MonetizationRuntime.RequestBreak(AdBreak.WelcomeClosed); };
            welcome.Build(shell.Root);
            settings = new UiSettings(art, store, haptics, source);
            settings.Build(shell.Root, shell.GearSlot);
        }

        public void Tick(UiShell shell)
        {
            UiLayoutResult l = shell.Layout;
            if (l == null || welcome == null) return;
            float w = l.CanvasW, h = l.CanvasH;
            settings.Layout(w, h);
            settings.Tick(Time.unscaledDeltaTime);
            welcome.Layout(w, h);
            welcome.Tick();
            OfflineReport r = source.TakeWelcomeReport();
            if (r != null) ShowWelcome(r, w, h);
        }

        void ShowWelcome(OfflineReport r, float w, float h)
        {
            Gatewright.Core.GameState g = source.State;
            if (g == null) return;
            bool hasManager = false;
            for (int i = 0; i < g.Mgr.Length; i++) if (g.Mgr[i]) { hasManager = true; break; }
            WelcomeSheetModel m = WelcomeSheetModel.Create(r.HoursReal, r.HoursCredited, r.GoldEarned, r.WavesAdvanced,
                r.Capped, r.ClockWentBackwards, g.P.OffCapH, g.P.AdCapH, hasManager);
            if (settings.Visible) settings.Close();
            welcome.Show(m, w, h);
        }
    }
}
