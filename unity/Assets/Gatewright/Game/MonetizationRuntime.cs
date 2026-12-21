using System;
using Gatewright.Core;
using Gatewright.Core.Persistence;

namespace Gatewright.Game
{
    /// <summary>
    /// Verdrahtung der Monetarisierung ohne MonoBehaviour. GameRunner ruft Init nach dem Laden und OnOfflineReport
    /// nach jedem Laden. Ohne echtes SDK sind die Dienste nicht bereit, die Shop Knoepfe bleiben gesperrt.
    /// Mit dem Scripting Define GATEWRIGHT_FAKE_STORE gelten die Fake Dienste, aber nur im Editor und in Development Builds
    /// (ein Release Build mit versehentlich gesetztem Define bekommt trotzdem die Null Dienste).
    /// Callbacks der Dienste muessen auf dem Unity Main Thread kommen (Vertrag von IRewardedAds und IPurchases).
    /// Ein echtes SDK registriert spaeter eigene IRewardedAds und IPurchases ueber Register, vor Init.
    /// </summary>
    public static class MonetizationRuntime
    {
        static IRewardedAds ads;
        static IPurchases purchases;
        static string dir;

        public static OfflineAdController OfflineAd { get; private set; }
        public static PurchaseController Purchases { get; private set; }
        public static IRewardedAds Ads { get { return ads; } }
        public static bool UsesFake { get; private set; }

        /// <summary>Echte Dienste setzen. null laesst den Standard (Null oder Fake) stehen.</summary>
        public static void Register(IRewardedAds rewardedAds, IPurchases store)
        {
            if (rewardedAds != null) ads = rewardedAds;
            if (store != null) purchases = store;
        }

        /// <param name="saveNow">Sofort speichern (GameRunner.SaveNow), z. B. direkt nach einer Werbe Belohnung.</param>
        public static void Init(string saveDir, Func<GameState> state, Action saveNow)
        {
            dir = saveDir;
            if (ads == null || purchases == null)
            {
#if GATEWRIGHT_FAKE_STORE && (UNITY_EDITOR || DEVELOPMENT_BUILD)
                if (ads == null) ads = new FakeRewardedAds();
                if (purchases == null) purchases = new FakePurchases();
                UsesFake = true;
#else
                if (ads == null) ads = new NullRewardedAds();
                if (purchases == null) purchases = new NullPurchases();
#endif
            }
            OfflineAd = new OfflineAdController(state, ads, saveNow);
            Purchases = new PurchaseController(purchases, Entitlements.Load(dir), delegate (Entitlements e) { e.Save(dir); });
        }

        /// <summary>Spielstand zurueckgesetzt oder Aera Reset: offene Werbe Angebote ungueltig, laufende Werbung bucht nichts.</summary>
        public static void InvalidateOffers()
        {
            if (OfflineAd != null) OfflineAd.Invalidate();
        }

        public static void OnOfflineReport(OfflineReport report)
        {
            if (OfflineAd != null) OfflineAd.OnOfflineReport(report);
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
