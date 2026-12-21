using System;
using System.Collections.Generic;

namespace Gatewright.Game
{
    // Monetarisierung als Schnittstellen, ohne echtes SDK. Regeln (CLAUDE.md, Entscheidung Sam 21.12.2026): Rewarded Ads
    // immer freiwillig, nie fuer Premium Waehrung. Pflichtwerbung (Interstitial) nur in Intervallen an natuerlichen Pausen
    // (InterstitialPolicy), kein Banner. Paket adsfree: keine Pflichtwerbung, Werbeknoepfe ausgeblendet.
    // Paket instant_rewards: Werbe Belohnungen per Klick ohne Werbung (EntitledRewardedAds).

    /// <summary>Ergebnis einer freiwilligen Werbung. Belohnt wird nur bei Completed.</summary>
    public enum AdResult { Completed = 0, Skipped = 1, Failed = 2 }

    /// <summary>Platzierungen fuer Rewarded Ads.</summary>
    public static class AdPlacements
    {
        /// <summary>Offline Obergrenze von OffCapH auf AdCapH heben (GatewrightParams).</summary>
        public const string OfflineDouble = "offline_double_ad";
        /// <summary>Gold gegen Werbung im Willkommen Fenster, nur nach laengerer Abwesenheit (GatewrightParams.AdGoldMinAwayH).</summary>
        public const string WelcomeGold = "welcome_gold";
        /// <summary>Pflichtwerbung an einer natuerlichen Pause (IInterstitialAds).</summary>
        public const string InterstitialBreak = "interstitial_break";
    }

    /// <summary>
    /// Freiwillige Werbung mit Belohnung. Pflichtwerbung laeuft ueber IInterstitialAds, Banner gibt es nicht.
    /// Vertrag: onDone muss auf dem Unity Main Thread kommen (die Belohnung aendert den GameState und speichert).
    /// Ein SDK, das auf einem eigenen Thread meldet, muss den Aufruf selbst auf den Main Thread zurueckholen.
    /// </summary>
    public interface IRewardedAds
    {
        bool IsReady(string placement);
        /// <summary>Zeigt die Werbung. onDone kommt genau einmal, auch bei Fehlern (dann Failed), immer auf dem Unity Main Thread.</summary>
        void Show(string placement, Action<AdResult> onDone);
    }

    /// <summary>Produkt Ids im App Store. Passend zu den Shop Eintraegen (ShopPageModel).</summary>
    public static class ProductIds
    {
        /// <summary>Keine Pflichtwerbung, Werbeknoepfe ausgeblendet.</summary>
        public const string AdsFree = "adsfree";
        /// <summary>Werbe Belohnungen per Klick ohne Werbung.</summary>
        public const string InstantRewards = "instant_rewards";
        public const string StarterPack = "starter_pack";
        public const string SupporterPack = "supporter_pack";
        /// <summary>Alte Id vor dem 21.12.2026. Wird beim Lesen und Gutschreiben zu AdsFree.</summary>
        public const string LegacyNoAds = "no_ads";
        public static readonly string[] All = { AdsFree, InstantRewards, StarterPack, SupporterPack };

        public static bool IsKnown(string id) { return Array.IndexOf(All, Normalize(id)) >= 0; }

        /// <summary>Alte Ids auf die aktuellen abbilden (no_ads wird adsfree). Andere Ids unveraendert.</summary>
        public static string Normalize(string id) { return id == LegacyNoAds ? AdsFree : id; }
    }

    public enum ProductStatus { Unavailable = 0, Available = 1, Owned = 2, Pending = 3 }

    public enum PurchaseResult { Purchased = 0, Cancelled = 1, Failed = 2, Pending = 3 }

    /// <summary>Produkt aus Sicht des Shops. PriceText kommt nur vom Dienst, null = kein Preis bekannt.</summary>
    public sealed class ProductInfo
    {
        public string Id;
        public ProductStatus Status;
        public string PriceText;
    }

    /// <summary>In App Kaeufe. Alle Produkte sind vorerst einmalige Kaeufe (non consumable). Callbacks wie bei IRewardedAds nur auf dem Unity Main Thread.</summary>
    public interface IPurchases
    {
        bool IsReady { get; }
        /// <summary>null, wenn der Dienst das Produkt nicht kennt.</summary>
        ProductInfo GetProduct(string id);
        /// <summary>onDone(id, Ergebnis) kommt genau einmal.</summary>
        void Buy(string id, Action<string, PurchaseResult> onDone);
        /// <summary>Kaeufe wiederherstellen. onDone(wiederhergestellte Ids, Erfolg).</summary>
        void Restore(Action<string[], bool> onDone);
    }

    /// <summary>Dienst nicht vorhanden: nie bereit, Show meldet sofort Failed.</summary>
    public sealed class NullRewardedAds : IRewardedAds
    {
        public bool IsReady(string placement) { return false; }
        public void Show(string placement, Action<AdResult> onDone) { if (onDone != null) onDone(AdResult.Failed); }
    }

    /// <summary>Dienst nicht vorhanden: nie bereit, Kauf meldet sofort Failed.</summary>
    public sealed class NullPurchases : IPurchases
    {
        public bool IsReady { get { return false; } }
        public ProductInfo GetProduct(string id) { return null; }
        public void Buy(string id, Action<string, PurchaseResult> onDone) { if (onDone != null) onDone(id, PurchaseResult.Failed); }
        public void Restore(Action<string[], bool> onDone) { if (onDone != null) onDone(new string[0], false); }
    }

    /// <summary>Deterministische Werbung fuer Editor und Tests. Ohne AutoResolve wartet Show auf Resolve().</summary>
    public sealed class FakeRewardedAds : IRewardedAds
    {
        public bool Ready = true;
        public AdResult NextResult = AdResult.Completed;
        public bool AutoResolve = true;
        public int ShowCount;
        public string LastPlacement;
        Action<AdResult> pending;

        public bool IsReady(string placement) { return Ready && pending == null && !string.IsNullOrEmpty(placement); }
        public bool IsShowing { get { return pending != null; } }

        public void Show(string placement, Action<AdResult> onDone)
        {
            ShowCount++;
            LastPlacement = placement;
            if (!IsReady(placement)) { if (onDone != null) onDone(AdResult.Failed); return; }
            pending = onDone ?? delegate { };
            if (AutoResolve) Resolve(NextResult);
        }

        /// <summary>Beendet eine laufende Werbung mit dem Ergebnis. false, wenn keine laeuft.</summary>
        public bool Resolve(AdResult r)
        {
            if (pending == null) return false;
            Action<AdResult> cb = pending;
            pending = null;
            cb(r);
            return true;
        }
    }

    /// <summary>Deterministische Kaeufe fuer Editor und Tests. Liefert keine Preise, ausser ein Test setzt einen.</summary>
    public sealed class FakePurchases : IPurchases
    {
        public bool Ready = true;
        public PurchaseResult NextResult = PurchaseResult.Purchased;
        public bool RestoreSucceeds = true;
        public int BuyCount;
        readonly Dictionary<string, ProductInfo> products = new Dictionary<string, ProductInfo>();

        public FakePurchases()
        {
            foreach (string id in ProductIds.All) products[id] = new ProductInfo { Id = id, Status = ProductStatus.Available };
        }

        public bool IsReady { get { return Ready; } }

        public ProductInfo GetProduct(string id)
        {
            ProductInfo p;
            if (id == null || !products.TryGetValue(id, out p)) return null;
            return new ProductInfo { Id = p.Id, Status = p.Status, PriceText = p.PriceText };
        }

        public void SetStatus(string id, ProductStatus s) { ProductInfo p; if (id != null && products.TryGetValue(id, out p)) p.Status = s; }

        /// <summary>Nur fuer Tests des Preis Pfads. Die Fake Implementierung selbst erfindet keinen Preis.</summary>
        public void SetPrice(string id, string price) { ProductInfo p; if (id != null && products.TryGetValue(id, out p)) p.PriceText = price; }

        public void Buy(string id, Action<string, PurchaseResult> onDone)
        {
            BuyCount++;
            ProductInfo p;
            PurchaseResult r;
            if (!Ready || id == null || !products.TryGetValue(id, out p) || p.Status == ProductStatus.Unavailable || p.Status == ProductStatus.Pending) r = PurchaseResult.Failed;
            else if (p.Status == ProductStatus.Owned) r = PurchaseResult.Purchased; // Store meldet bereits gekauft
            else
            {
                r = NextResult;
                if (r == PurchaseResult.Purchased) p.Status = ProductStatus.Owned;
                else if (r == PurchaseResult.Pending) p.Status = ProductStatus.Pending;
            }
            if (onDone != null) onDone(id, r);
        }

        public void Restore(Action<string[], bool> onDone)
        {
            var ids = new List<string>();
            if (Ready && RestoreSucceeds)
                foreach (string id in ProductIds.All) if (products[id].Status == ProductStatus.Owned) ids.Add(id);
            if (onDone != null) onDone(ids.ToArray(), Ready && RestoreSucceeds);
        }
    }

    /// <summary>
    /// Pflichtwerbung (Interstitial). Wann sie kommen darf, entscheidet InterstitialPolicy, nie das SDK allein.
    /// Vertrag wie IRewardedAds: onDone genau einmal, auch bei Fehlern (Failed), immer auf dem Unity Main Thread.
    /// Completed oder Skipped heisst: die Werbung war zu sehen.
    /// </summary>
    public interface IInterstitialAds
    {
        bool IsReady(string placement);
        void Show(string placement, Action<AdResult> onDone);
    }

    /// <summary>Dienst nicht vorhanden: nie bereit, Show meldet sofort Failed.</summary>
    public sealed class NullInterstitialAds : IInterstitialAds
    {
        public bool IsReady(string placement) { return false; }
        public void Show(string placement, Action<AdResult> onDone) { if (onDone != null) onDone(AdResult.Failed); }
    }

    /// <summary>Deterministische Pflichtwerbung fuer Editor und Tests. Ohne AutoResolve wartet Show auf Resolve().</summary>
    public sealed class FakeInterstitialAds : IInterstitialAds
    {
        public bool Ready = true;
        public AdResult NextResult = AdResult.Completed;
        public bool AutoResolve = true;
        public int ShowCount;
        public string LastPlacement;
        Action<AdResult> pending;

        public bool IsReady(string placement) { return Ready && pending == null && !string.IsNullOrEmpty(placement); }
        public bool IsShowing { get { return pending != null; } }

        public void Show(string placement, Action<AdResult> onDone)
        {
            ShowCount++;
            LastPlacement = placement;
            if (!IsReady(placement)) { if (onDone != null) onDone(AdResult.Failed); return; }
            pending = onDone ?? delegate { };
            if (AutoResolve) Resolve(NextResult);
        }

        public bool Resolve(AdResult r)
        {
            if (pending == null) return false;
            Action<AdResult> cb = pending;
            pending = null;
            cb(r);
            return true;
        }
    }

    /// <summary>Wie Werbe Belohnungen angeboten werden, abhaengig von den Paketen.</summary>
    public enum RewardMode
    {
        /// <summary>Kein Paket: Werbung ansehen, Belohnung nach Completed.</summary>
        Ad = 0,
        /// <summary>instant_rewards (mit oder ohne adsfree): Knopf "Sofort abholen", keine Werbung, Belohnung sofort.</summary>
        Instant = 1,
        /// <summary>Nur adsfree: Werbeknoepfe ausgeblendet, keine Werbe Belohnungen.</summary>
        Hidden = 2,
    }

    /// <summary>Matrix der Pakete fuer Werbe Belohnungen und Pflichtwerbung.</summary>
    public static class AdRewardRules
    {
        public static RewardMode Mode(Entitlements e)
        {
            if (e == null) return RewardMode.Ad;
            if (e.InstantRewards) return RewardMode.Instant;
            if (e.AdsFree) return RewardMode.Hidden;
            return RewardMode.Ad;
        }

        /// <summary>Pflichtwerbung erlaubt: nur ohne adsfree. instant_rewards allein entfernt keine Pflichtwerbung.</summary>
        public static bool InterstitialsAllowed(Entitlements e) { return e == null || !e.AdsFree; }
    }

    /// <summary>
    /// Haengt die Pakete vor einen IRewardedAds Dienst, damit die Controller (OfflineAdController, WelcomeGoldController)
    /// unveraendert bleiben. Instant: immer bereit, Show meldet sofort Completed ohne Werbung. Hidden: nie bereit, Failed.
    /// Ad: der echte Dienst. Nach einer echten Werbung (jedes Ergebnis ausser Failed) ruft er rewardedShown, damit die
    /// Pflichtwerbung Abstand haelt.
    /// </summary>
    public sealed class EntitledRewardedAds : IRewardedAds
    {
        readonly IRewardedAds inner;
        readonly Func<Entitlements> entitlements;
        readonly Action rewardedShown;

        public EntitledRewardedAds(IRewardedAds inner, Func<Entitlements> entitlements, Action rewardedShown = null)
        {
            this.inner = inner ?? new NullRewardedAds();
            this.entitlements = entitlements;
            this.rewardedShown = rewardedShown;
        }

        public RewardMode Mode { get { return AdRewardRules.Mode(entitlements != null ? entitlements() : null); } }

        public bool IsReady(string placement)
        {
            switch (Mode)
            {
                case RewardMode.Instant: return !string.IsNullOrEmpty(placement);
                case RewardMode.Hidden: return false;
                default: return inner.IsReady(placement);
            }
        }

        public void Show(string placement, Action<AdResult> onDone)
        {
            RewardMode m = Mode;
            if (m == RewardMode.Instant)
            {
                if (onDone != null) onDone(string.IsNullOrEmpty(placement) ? AdResult.Failed : AdResult.Completed);
                return;
            }
            if (m == RewardMode.Hidden) { if (onDone != null) onDone(AdResult.Failed); return; }
            inner.Show(placement, delegate (AdResult r)
            {
                if (r != AdResult.Failed && rewardedShown != null) rewardedShown();
                if (onDone != null) onDone(r);
            });
        }
    }
}
