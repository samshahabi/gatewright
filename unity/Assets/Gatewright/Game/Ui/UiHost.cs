using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>Verbindet die neue Oberflaeche mit dem GameRunner (Zustand lesen, Kaeufe, Ausbau der Verteidigung und Aera Reset ausloesen).</summary>
    internal sealed class GameRunnerSource : IUiGameSource
    {
        public Gatewright.Core.GameState State { get { GameRunner r = GameRunner.Instance; return r == null ? null : r.State; } }
        public double PartialSeconds { get { GameRunner r = GameRunner.Instance; return r == null ? 0.0 : r.PartialSeconds; } }
        public void BuyBusiness(int index) { GameRunner r = GameRunner.Instance; if (r != null) r.BuyBusiness(index); }
        public void BuyManager(int index) { GameRunner r = GameRunner.Instance; if (r != null) r.BuyManager(index); }
        public void BuyDefense(int kind) { GameRunner r = GameRunner.Instance; if (r != null) r.BuyDefense(kind); }
        public int ExpectedPrestigeGain() { GameRunner r = GameRunner.Instance; return r == null ? 0 : r.ExpectedPrestigeGain(); }
        public int DoPrestige() { GameRunner r = GameRunner.Instance; return r != null ? r.DoEraReset() : -1; }
    }

    /// <summary>
    /// Einstiegspunkt der neuen Oberflaeche. Als Komponente auf ein leeres GameObject legen (oder Scripting Define
    /// GATEWRIGHT_LEGACY_UI setzen, dann bleibt die alte Oberflaeche aktiv). Wartet, bis der GameRunner da ist.
    /// Die Dorfszene ruft OpenBuildingSheet(BuildingId) auf.
    /// </summary>
    public sealed class UiHost : MonoBehaviour
    {
        public static UiHost Instance { get; private set; }

        [Tooltip("Optional. Leer: Assets/Resources/UiArt.asset wird gesucht, sonst gelten die Farbflaechen Platzhalter.")]
        public UiArt art;

        [Tooltip("Blendet die alte Oberflaeche (GatewrightCanvas) aus, damit sich nichts ueberlagert.")]
        public bool hideLegacyUi = true;

        const float RefreshSeconds = 0.1f;

        UiShell shell;
        UiOnboarding onboarding;
        IUiGameSource source;
        UiLifecycleUi lifecycleUi; // Willkommen Fenster und Einstellungen (UiLifecycleUi.cs)
        float refreshT;
        bool legacyHidden;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            VillageEvents.OnBuildingTapped += OnVillageTapped;
        }

        void OnVillageTapped(BuildingId id)
        {
            OpenBuildingSheet(id);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                VillageEvents.OnBuildingTapped -= OnVillageTapped;
            }
            if (onboarding != null) onboarding.Destroy();
            onboarding = null;
            if (shell != null) shell.Destroy();
            shell = null;
        }

        /// <summary>Fuer die Szene: Gebaeudekarte von unten einfahren.</summary>
        public void OpenBuildingSheet(BuildingId id)
        {
            if (shell != null) shell.OpenBuildingSheet(id);
        }

        public void CloseBuildingSheet()
        {
            if (shell != null) shell.CloseSheet();
        }

        public void SelectTab(UiTab tab)
        {
            if (shell != null) shell.SelectTab(tab);
        }

        void TryInit()
        {
            GameRunner runner = GameRunner.Instance;
            if (runner == null || runner.State == null) return;
            source = new GameRunnerSource();
            UiArt use = art != null ? art : UiArt.LoadDefault();
            shell = new UiShell(source, use);
            shell.Build(transform);
            shell.Refresh();
            lifecycleUi = new UiLifecycleUi(use);
            lifecycleUi.Build(shell);
            onboarding = new UiOnboarding(shell, lifecycleUi);
            onboarding.Build(transform);
            HideLegacy();
        }

        void HideLegacy()
        {
            if (!hideLegacyUi || legacyHidden) return;
            GameObject old = GameObject.Find("GatewrightCanvas");
            if (old != null)
            {
                old.SetActive(false);
                legacyHidden = true;
            }
        }

        /// <summary>Offene natuerliche Pause an die Pflichtwerbung geben, mit allem, was gerade sperrt.</summary>
        void ProcessAdBreak()
        {
            bool welcomeOpen = lifecycleUi != null && lifecycleUi.WelcomeOpen;
            bool settingsOpen = lifecycleUi != null && lifecycleUi.SettingsOpen;
            OnboardingUiState ui = shell.OnboardingState(welcomeOpen, settingsOpen);
            AdBreakContext ctx = new AdBreakContext();
            ctx.OnboardingHint = onboarding != null && onboarding.HintVisible;
            ctx.DialogOpen = ui.Blocked || ui.SheetOpen;
            ctx.TransitionCard = shell.EraFlowBusy;
            MonetizationRuntime.ProcessBreak(ctx);
        }

        void Update()
        {
            if (shell == null)
            {
                TryInit();
                return;
            }
            float dt = Time.unscaledDeltaTime;
            shell.Tick(dt);
            if (lifecycleUi != null) lifecycleUi.Tick(shell);
            if (onboarding != null) onboarding.Tick(dt);
            ProcessAdBreak();
            refreshT += dt;
            if (refreshT >= RefreshSeconds)
            {
                refreshT = 0f;
                shell.Refresh();
            }
        }
    }

#if !GATEWRIGHT_LEGACY_UI
    /// <summary>Startet den UiHost automatisch. Mit dem Scripting Define GATEWRIGHT_LEGACY_UI bleibt die alte Oberflaeche aktiv.</summary>
    internal static class UiBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (UiHost.Instance != null) return;
            GameObject go = new GameObject("GatewrightUiHost");
            go.AddComponent<UiHost>();
        }
    }
#endif
}
