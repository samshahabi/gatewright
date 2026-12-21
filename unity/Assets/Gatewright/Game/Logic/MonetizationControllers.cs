using System;
using Gatewright.Core;
using Gatewright.Core.Persistence;

namespace Gatewright.Game
{
    /// <summary>Was die freiwillige Werbung "Offline Zeit verdoppeln" nachtraeglich gebracht hat.</summary>
    public sealed class OfflineAdOutcome
    {
        public AdResult Result;
        public bool Applied;
        public double HoursExtra;
        public double GoldEarned;
        public int WavesAdvanced;
    }

    /// <summary>
    /// "Offline Zeit verdoppeln": Die Offline Zeit wird beim Laden mit OffCapH verrechnet (SaveService, adBoost false).
    /// Nach einer vollstaendig angesehenen Werbung rechnet dieser Controller den Rest bis AdCapH mit dem bestehenden
    /// GameState.Offline(h, ad: true) nach. Zusammen ergibt das dasselbe wie ein Laden mit adBoost true:
    /// gleiche Stueckelung in WaveInt Schritten, und die Wellen Grenze OffWaveCap gilt fuer beide Teile zusammen.
    /// Nur nach Completed, nie bei Skipped oder Failed. Kaeufe (Entitlements) aendern daran nichts.
    /// </summary>
    public sealed class OfflineAdController
    {
        readonly Func<GameState> state;
        readonly IRewardedAds ads;
        readonly Action saveNow;
        double extraHours;
        int wavesAlready;
        bool showing;
        /// <summary>Gilt das Angebot noch? Invalidate erhoeht den Zaehler, eine laufende Werbung bucht danach nichts.</summary>
        int generation;

        /// <param name="saveNow">Speichert den Spielstand sofort. Wird direkt nach einer verbuchten Belohnung gerufen,
        /// damit ein Absturz oder Beenden direkt danach die Gutschrift nicht verliert. Darf null sein (Tests).</param>
        public OfflineAdController(Func<GameState> state, IRewardedAds ads, Action saveNow = null)
        {
            if (state == null) throw new ArgumentNullException("state");
            this.state = state;
            this.ads = ads ?? new NullRewardedAds();
            this.saveNow = saveNow;
        }

        /// <summary>Stunden, die die Werbung noch anrechnen wuerde (0 = kein Angebot).</summary>
        public double ExtraHours { get { return extraHours; } }
        public bool HasOffer { get { return extraHours > 0; } }
        public bool IsShowing { get { return showing; } }
        /// <summary>Dienst angebunden und bereit (oder zeigt gerade). Sonst bleibt der Shop Eintrag Platzhalter.</summary>
        public bool ServiceReady { get { return showing || ads.IsReady(AdPlacements.OfflineDouble); } }
        /// <summary>Knopf aktiv: Angebot da, Dienst bereit, keine Werbung laeuft.</summary>
        public bool CanShow { get { return HasOffer && !showing && ads.IsReady(AdPlacements.OfflineDouble); } }

        /// <summary>Stunden, die die Werbung nach diesem Bericht zusaetzlich anrechnet. Nur fuer Berichte ohne Werbung (adBoost false).</summary>
        public static double ExtraHoursFor(OfflineReport r, GatewrightParams p)
        {
            if (r == null || p == null || r.ClockWentBackwards || r.HoursCredited <= 0 || !r.Capped) return 0.0;
            double extra = Math.Min(r.HoursReal, p.AdCapH) - r.HoursCredited;
            return extra > 1e-9 ? extra : 0.0;
        }

        /// <summary>
        /// Nach jedem Laden mit Offline Bericht aufrufen. Ein Bericht ohne Angebot (z. B. die kurze Abwesenheit waehrend
        /// die Werbung selbst laeuft) laesst ein offenes Angebot stehen.
        /// </summary>
        public void OnOfflineReport(OfflineReport r)
        {
            GameState g = state();
            if (g == null) return;
            double extra = ExtraHoursFor(r, g.P);
            if (extra <= 0) return;
            extraHours = extra;
            wavesAlready = Math.Max(0, r.WavesAdvanced);
        }

        /// <summary>Angebot verwerfen (z. B. Willkommen Fenster geschlossen, falls Sam das so will).</summary>
        public void Dismiss() { if (!showing) { extraHours = 0; wavesAlready = 0; } }

        /// <summary>
        /// Spielstand zurueckgesetzt oder Aera Reset: Das Angebot gehoert zur alten Abwesenheit und wird ungueltig,
        /// auch wenn gerade eine Werbung laeuft (deren Completed bucht dann nichts).
        /// </summary>
        public void Invalidate() { generation++; extraHours = 0; wavesAlready = 0; }

        /// <summary>Werbung zeigen. false, wenn nicht moeglich. onDone kommt genau einmal, wenn true zurueckkommt.</summary>
        public bool Request(Action<OfflineAdOutcome> onDone)
        {
            if (!CanShow) return false;
            showing = true;
            bool done = false;
            int gen = generation;
            ads.Show(AdPlacements.OfflineDouble, delegate (AdResult res)
            {
                if (done) return;
                done = true;
                showing = false;
                var o = new OfflineAdOutcome { Result = res };
                if (res == AdResult.Completed && gen == generation) Apply(o);
                if (o.Applied && saveNow != null) saveNow();
                if (onDone != null) onDone(o);
            });
            return true;
        }

        void Apply(OfflineAdOutcome o)
        {
            GameState g = state();
            if (g == null || extraHours <= 0) return;
            double h = extraHours;
            int capLeft = Math.Max(0, g.P.OffWaveCap - wavesAlready);
            extraHours = 0;
            wavesAlready = 0;
            double gold0 = g.EarnO;
            int wave0 = g.Wave, cap0 = g.P.OffWaveCap;
            try
            {
                // OffWaveCap gilt fuer die ganze Abwesenheit, der erste Teil hat davon schon verbraucht.
                g.P.OffWaveCap = capLeft;
                g.Offline(h, true);
            }
            finally { g.P.OffWaveCap = cap0; }
            o.Applied = true;
            o.HoursExtra = h;
            o.GoldEarned = g.EarnO - gold0;
            o.WavesAdvanced = Math.Max(0, g.Wave - wave0);
        }
    }

    /// <summary>Was "Gold gegen Werbung" gebracht hat.</summary>
    public sealed class GoldAdOutcome
    {
        public AdResult Result;
        public bool Applied;
        public double Gold;
    }

    /// <summary>
    /// "Gold gegen Werbung" im Willkommen Fenster (Platzierung welcome_gold). Angebot nur nach einer echten Abwesenheit
    /// ab GatewrightParams.AdGoldMinAwayH, nie bei zurueckgestellter Uhr. Betrag = GameState.AdGoldReward() beim Angebot
    /// (der Knopf zeigt ihn, gebucht wird genau dieser Betrag). Hoechstens einmal pro Willkommen Fenster: Dismiss beim
    /// Schliessen, nach der Gutschrift ist das Angebot weg. Gutschrift nur nach Completed (mit instant_rewards meldet
    /// EntitledRewardedAds sofort Completed), danach sofort saveNow. Das Gold zaehlt nicht fuer die Siegel (GrantGiftGold).
    /// </summary>
    public sealed class WelcomeGoldController
    {
        readonly Func<GameState> state;
        readonly IRewardedAds ads;
        readonly Action saveNow;
        double amount;
        bool showing;
        /// <summary>Fenster wurde geschlossen, waehrend die Werbung lief: Angebot verfaellt nach dem Ergebnis, auch bei Skipped oder Failed.</summary>
        bool dismissPending;
        int generation;

        public WelcomeGoldController(Func<GameState> state, IRewardedAds ads, Action saveNow = null)
        {
            if (state == null) throw new ArgumentNullException("state");
            this.state = state;
            this.ads = ads ?? new NullRewardedAds();
            this.saveNow = saveNow;
        }

        /// <summary>Gold, das der Knopf verspricht (0 = kein Angebot).</summary>
        public double Amount { get { return amount; } }
        public bool HasOffer { get { return amount > 0; } }
        public bool IsShowing { get { return showing; } }
        public bool CanShow { get { return HasOffer && !showing && ads.IsReady(AdPlacements.WelcomeGold); } }

        /// <summary>Abwesenheit lang genug fuer das Angebot (echte Zeit, Uhr nicht zurueck).</summary>
        public static bool Qualifies(OfflineReport r, GatewrightParams p)
        {
            if (r == null || p == null || r.ClockWentBackwards) return false;
            return !double.IsNaN(r.HoursReal) && r.HoursReal >= p.AdGoldMinAwayH;
        }

        /// <summary>
        /// Nach jedem Laden oder jeder Rueckkehr. Ein kurzer Bericht (z. B. die App Pause waehrend der Werbung) laesst ein
        /// offenes Angebot stehen. Waehrend eine Werbung laeuft, bleibt der versprochene Betrag gleich.
        /// </summary>
        public void OnOfflineReport(OfflineReport r)
        {
            GameState g = state();
            if (g == null || showing || !Qualifies(r, g.P)) return;
            double a = g.AdGoldReward();
            if (a <= 0) return;
            amount = a;
        }

        /// <summary>
        /// Willkommen Fenster geschlossen: Angebot weg. Laeuft gerade eine Werbung, bleibt der Betrag bis zum Ergebnis
        /// (Completed bucht ihn noch), danach verfaellt das Angebot in jedem Fall (einmal pro Willkommen Fenster).
        /// </summary>
        public void Dismiss() { if (showing) dismissPending = true; else amount = 0; }

        /// <summary>Spielstand zurueckgesetzt oder Aera Reset: Angebot ungueltig, auch waehrend einer laufenden Werbung.</summary>
        public void Invalidate() { generation++; amount = 0; dismissPending = false; }

        /// <summary>Werbung zeigen (oder mit instant_rewards sofort gutschreiben). onDone genau einmal, wenn true.</summary>
        public bool Request(Action<GoldAdOutcome> onDone)
        {
            if (!CanShow) return false;
            showing = true;
            bool done = false;
            int gen = generation;
            ads.Show(AdPlacements.WelcomeGold, delegate (AdResult res)
            {
                if (done) return;
                done = true;
                showing = false;
                var o = new GoldAdOutcome { Result = res };
                GameState g = state();
                if (res == AdResult.Completed && gen == generation && amount > 0 && g != null)
                {
                    o.Gold = g.GrantGiftGold(amount);
                    o.Applied = o.Gold > 0;
                    amount = 0;
                }
                if (dismissPending) { amount = 0; dismissPending = false; }
                if (o.Applied && saveNow != null) saveNow();
                if (onDone != null) onDone(o);
            });
            return true;
        }
    }

    /// <summary>Kaeufe und Wiederherstellen. Gekaufte Produkte landen in Entitlements und werden gespeichert.</summary>
    public sealed class PurchaseController
    {
        readonly IPurchases store;
        readonly Entitlements entitlements;
        readonly Action<Entitlements> persist;
        string busyId;

        /// <summary>BusyId waehrend Wiederherstellen.</summary>
        public const string RestoreBusyId = "restore";

        public PurchaseController(IPurchases store, Entitlements entitlements, Action<Entitlements> persist)
        {
            this.store = store ?? new NullPurchases();
            this.entitlements = entitlements ?? new Entitlements();
            this.persist = persist;
        }

        public Entitlements Entitlements { get { return entitlements; } }
        public IPurchases Store { get { return store; } }
        public string BusyId { get { return busyId; } }

        public bool CanBuy(string id)
        {
            if (busyId != null || !store.IsReady || entitlements.Has(id)) return false;
            ProductInfo p = store.GetProduct(id);
            return p != null && p.Status == ProductStatus.Available;
        }

        public bool Buy(string id, Action<string, PurchaseResult> onDone)
        {
            if (!CanBuy(id)) return false;
            busyId = id;
            bool done = false;
            store.Buy(id, delegate (string pid, PurchaseResult r)
            {
                if (done) return;
                done = true;
                busyId = null;
                if (r == PurchaseResult.Purchased && entitlements.Grant(pid) && persist != null) persist(entitlements);
                if (onDone != null) onDone(pid, r);
            });
            return true;
        }

        /// <summary>Wiederherstellen jetzt moeglich (Dienst bereit, nichts laeuft).</summary>
        public bool CanRestore { get { return busyId == null && store.IsReady; } }
        public bool Restoring { get { return busyId == RestoreBusyId; } }

        public bool Restore(Action<int, bool> onDone)
        {
            if (!CanRestore) return false;
            busyId = RestoreBusyId;
            store.Restore(delegate (string[] ids, bool ok)
            {
                busyId = null;
                int added = 0;
                if (ids != null) foreach (string id in ids) if (entitlements.Grant(id)) added++;
                if (added > 0 && persist != null) persist(entitlements);
                if (onDone != null) onDone(added, ok);
            });
            return true;
        }
    }
}
