using System;
using Gatewright.Core;
using Gatewright.Core.Persistence;

namespace Gatewright.Game
{
    /// <summary>
    /// Verdrahtung der Monetarisierung ohne MonoBehaviour. GameRunner ruft Init nach dem Laden, OnOfflineReport nach jedem
    /// Laden, OnReturn bei Rueckkehr, Frame jeden Frame. Ohne echtes SDK sind die Dienste nicht bereit, die Shop Knoepfe
    /// bleiben gesperrt. Mit dem Scripting Define GATEWRIGHT_FAKE_STORE gelten die Fake Dienste, aber nur im Editor und in
    /// Development Builds (ein Release Build mit versehentlich gesetztem Define bekommt trotzdem die Null Dienste).
    /// Callbacks der Dienste muessen auf dem Unity Main Thread kommen (Vertrag von IRewardedAds, IInterstitialAds, IPurchases).
    /// Ein echtes SDK registriert spaeter eigene Dienste ueber Register, vor Init.
    /// Pakete: EntitledRewardedAds legt adsfree und instant_rewards vor die freiwillige Werbung. Pflichtwerbung nur ueber
    /// RequestBreak an natuerlichen Pausen, entschieden von InterstitialPolicy (UiHost liefert den AdBreakContext).
    /// </summary>
    public static class MonetizationRuntime
    {
        static IRewardedAds ads;
        static IInterstitialAds interstitials;
        static IPurchases purchases;
        static string dir;
        static AdBreak? pendingBreak;

        public static OfflineAdController OfflineAd { get; private set; }
        public static WelcomeGoldController WelcomeGold { get; private set; }
        public static PurchaseController Purchases { get; private set; }
        public static InterstitialController Interstitial { get; private set; }
        /// <summary>Werbe Dienst mit Paketen davor (EntitledRewardedAds).</summary>
        public static IRewardedAds Ads { get { return ads; } }
        public static bool UsesFake { get; private set; }

        /// <summary>Echte Dienste setzen. null laesst den Standard (Null oder Fake) stehen.</summary>
        public static void Register(IRewardedAds rewardedAds, IPurchases store)
        {
            Register(rewardedAds, store, null);
        }

        public static void Register(IRewardedAds rewardedAds, IPurchases store, IInterstitialAds interstitialAds)
        {
            if (rewardedAds != null) ads = rewardedAds;
            if (store != null) purchases = store;
            if (interstitialAds != null) interstitials = interstitialAds;
        }

        static double NowSec()
        {
            return OfflineClock.ToUnixMs(DateTime.UtcNow) / 1000.0;
        }

        /// <summary>Aktuelle Paket Lage fuer Knoepfe (Ad, Instant, Hidden).</summary>
        public static RewardMode Mode { get { return AdRewardRules.Mode(Purchases != null ? Purchases.Entitlements : null); } }

        /// <param name="saveNow">Sofort speichern (GameRunner.SaveNow), z. B. direkt nach einer Werbe Belohnung.</param>
        public static void Init(string saveDir, Func<GameState> state, Action saveNow)
        {
            dir = saveDir;
            if (ads == null || purchases == null || interstitials == null)
            {
#if GATEWRIGHT_FAKE_STORE && (UNITY_EDITOR || DEVELOPMENT_BUILD)
                if (ads == null) ads = new FakeRewardedAds();
                if (purchases == null) purchases = new FakePurchases();
                if (interstitials == null) interstitials = new FakeInterstitialAds();
                UsesFake = true;
#else
                if (ads == null) ads = new NullRewardedAds();
                if (purchases == null) purchases = new NullPurchases();
                if (interstitials == null) interstitials = new NullInterstitialAds();
#endif
            }
            Purchases = new PurchaseController(purchases, Entitlements.Load(dir), delegate (Entitlements e) { e.Save(dir); });
            InterstitialPolicy policy = InterstitialPolicy.Load(dir, new MonetizationParams());
            policy.StartSession();
            policy.Save(dir);
            Func<Entitlements> ent = delegate { return Purchases.Entitlements; };
            Interstitial = new InterstitialController(interstitials, policy, ent, delegate (InterstitialPolicy p) { p.Save(dir); });
            IRewardedAds entitled = new EntitledRewardedAds(ads, ent, delegate { policy.NoteRewarded(NowSec()); });
            OfflineAd = new OfflineAdController(state, entitled, saveNow);
            WelcomeGold = new WelcomeGoldController(state, entitled, saveNow);
            pendingBreak = null;
        }

        /// <summary>Spielstand zurueckgesetzt oder Aera Reset: offene Werbe Angebote ungueltig, laufende Werbung bucht nichts.</summary>
        public static void InvalidateOffers()
        {
            if (OfflineAd != null) OfflineAd.Invalidate();
            if (WelcomeGold != null) WelcomeGold.Invalidate();
        }

        public static void OnOfflineReport(OfflineReport report)
        {
            if (OfflineAd != null) OfflineAd.OnOfflineReport(report);
            if (WelcomeGold != null) WelcomeGold.OnOfflineReport(report);
        }

        /// <summary>Rueckkehr aus dem Hintergrund: nach langer Pause beginnt eine neue Sitzung (SessionGapSeconds).</summary>
        public static void OnReturn(OfflineReport report)
        {
            if (Interstitial == null || report == null || report.ClockWentBackwards) return;
            if (Interstitial.Policy.OnReturn(report.HoursReal * 3600.0)) Interstitial.Policy.Save(dir);
        }

        /// <summary>Jeden Frame mit der echten Zeit (Spielzeit in der Sitzung).</summary>
        public static void Frame(double dt)
        {
            if (Interstitial != null) Interstitial.Policy.AddPlaySeconds(dt);
        }

        /// <summary>Irgendeine Werbung laeuft gerade.</summary>
        public static bool AnyAdShowing
        {
            get
            {
                return (OfflineAd != null && OfflineAd.IsShowing) || (WelcomeGold != null && WelcomeGold.IsShowing)
                    || (Interstitial != null && Interstitial.IsShowing);
            }
        }

        public static bool PurchaseBusy { get { return Purchases != null && Purchases.BusyId != null; } }

        /// <summary>Eine natuerliche Pause ist eingetreten (Willkommen geschlossen, Aera Uebergang beendet). UiHost prueft sie im naechsten Frame.</summary>
        public static void RequestBreak(AdBreak b)
        {
            pendingBreak = b;
        }

        /// <summary>Von UiHost jeden Frame: offene Pause einmal pruefen, danach verwerfen (keine Warteschlange fuer spaeter).</summary>
        public static void ProcessBreak(AdBreakContext ctx)
        {
            if (pendingBreak == null) return;
            AdBreak b = pendingBreak.Value;
            pendingBreak = null;
            if (Interstitial == null) return;
            ctx.AdShowing |= AnyAdShowing;
            ctx.PurchaseBusy |= PurchaseBusy;
            Interstitial.TryShow(b, ctx, NowSec(), null);
        }

        /// <summary>Kauf Dienst bereit (Knopf "Käufe wiederherstellen" aktiv).</summary>
        public static bool PurchasesReady { get { return Purchases != null && Purchases.Store != null && Purchases.Store.IsReady; } }
        public static bool Restoring { get { return Purchases != null && Purchases.Restoring; } }

        /// <summary>Käufe wiederherstellen (Einstellungen). false, wenn gerade nicht moeglich. onDone(neu freigeschaltet, Erfolg).</summary>
        public static bool RestorePurchases(Action<int, bool> onDone)
        {
            return Purchases != null && Purchases.Restore(onDone);
        }

        /// <summary>Knopf im Shop gedrueckt. Tut nichts, wenn der Eintrag gerade nicht moeglich ist.</summary>
        public static void OnShopButton(string id, Action changed)
        {
            if (id == AdPlacements.OfflineDouble)
            {
                if (OfflineAd != null) OfflineAd.Request(delegate (OfflineAdOutcome o) { if (changed != null) changed(); });
                return;
            }
            if (Purchases != null) Purchases.Buy(id, delegate (string pid, PurchaseResult r) { if (changed != null) changed(); });
        }
    }
}
