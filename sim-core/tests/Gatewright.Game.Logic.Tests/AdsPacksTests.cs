using System;
using System.IO;
using Gatewright.Core;
using Gatewright.Core.Persistence;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    /// <summary>Pakete adsfree und instant_rewards, Pflichtwerbung (InterstitialPolicy), Gold gegen Werbung, Invalidate bei Reset.</summary>
    public static class AdsPacksTests
    {
        static string TempDir()
        {
            string d = Path.Combine(Path.GetTempPath(), "gatewright-ads-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            return d;
        }

        static GameState Prepared()
        {
            var g = new GameState(new GatewrightParams(), new EraParams());
            g.PlayerMode = true;
            g.Own = new[] { 60, 40, 20, 5, 0 };
            g.Mgr = new[] { true, true, true, false, false };
            g.Lw = 12; g.Lt = 12; g.Lg = 6;
            g.Gold = 1000;
            return g;
        }

        static readonly DateTime T0 = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        static GameState LoadAfter(GameState src, double hours, out OfflineReport r)
        {
            string d = TempDir();
            SaveService.Save(d, src, T0);
            var g = SaveService.LoadOrNew(d, new GatewrightParams(), new EraParams(), T0.AddHours(hours), false, out r);
            Directory.Delete(d, true);
            return g;
        }

        static Entitlements Ent(bool adsFree, bool instant)
        {
            var e = new Entitlements();
            if (adsFree) e.Grant(ProductIds.AdsFree);
            if (instant) e.Grant(ProductIds.InstantRewards);
            return e;
        }

        /// <summary>Policy in Sitzung 3 mit genug Spielzeit: bereit fuer die erste Pflichtwerbung.</summary>
        static InterstitialPolicy Warm(MonetizationParams p = null)
        {
            var pol = new InterstitialPolicy(p);
            pol.StartSession(); pol.StartSession(); pol.StartSession();
            pol.AddPlaySeconds(pol.Params.InterstitialMinPlaySecondsInSession);
            return pol;
        }

        const double Now = 1766300000.0;

        public static void Run(Action<string, Action> test, Action<bool, string> ok)
        {
            // ---------------------------------------------------------------- Produkte
            test("Pakete: Produkt Ids und alte no_ads Datei gilt als adsfree", () =>
            {
                ok(ProductIds.All.Length == 4 && ProductIds.IsKnown("adsfree") && ProductIds.IsKnown("instant_rewards"), "neue Ids");
                ok(ProductIds.IsKnown("no_ads") && ProductIds.Normalize("no_ads") == "adsfree" && ProductIds.Normalize("starter_pack") == "starter_pack", "Legacy");
                Entitlements e;
                ok(Entitlements.TryParse("{\"Version\":1,\"Owned\":[\"no_ads\"]}", out e) && e.AdsFree && e.Count == 1 && !e.InstantRewards, "alte Datei");
                ok(e.ToJson() == "{\"Version\":1,\"Owned\":[\"adsfree\"]}", "neu geschrieben als adsfree " + e.ToJson());
                ok(!e.Grant("no_ads") && e.Count == 1 && e.Has("no_ads"), "no_ads nicht doppelt");
                string d = TempDir();
                File.WriteAllText(Path.Combine(d, Entitlements.FileName), "{\"Version\":1,\"Owned\":[\"no_ads\",\"supporter_pack\"]}");
                var l = Entitlements.Load(d);
                ok(l.AdsFree && l.Has(ProductIds.SupporterPack) && l.Count == 2, "Datei mit no_ads");
                Directory.Delete(d, true);
                var store = new FakePurchases();
                foreach (string id in ProductIds.All) ok(store.GetProduct(id) != null && store.GetProduct(id).PriceText == null, "Fake kennt " + id);
            });

            test("Pakete: Shop Texte ehrlich, ohne Preis und ohne Striche", () =>
            {
                string[] all = { GameTexts.ShopAdsFreeTitle, GameTexts.ShopAdsFreeBody, GameTexts.ShopInstantTitle, GameTexts.ShopInstantBody,
                    GameTexts.ShopRulesText, GameTexts.ShopButtonInstant, GameTexts.ShopStatusInstantReady,
                    GameTexts.WelcomeAdLongerInstant, GameTexts.WelcomeGoldAd(12345), GameTexts.WelcomeGoldInstant(12345) };
                foreach (var s in all) ok(s.IndexOf('-') < 0 && s.IndexOf('\u2013') < 0 && s.IndexOf('\u2014') < 0, "Strich in " + s);
                ok(GameTexts.ShopAdsFreeBody.Contains("Pflichtwerbung") && !GameTexts.ShopAdsFreeBody.Contains("ausgeblendet"), "Adsfree sagt was es tut, Werbeknoepfe bleiben");
                ok(GameTexts.ShopInstantBody.Contains("ohne Werbung"), "Sofort sagt ohne Werbung");
                ok(GameTexts.ShopRulesText.Contains("Premium") && GameTexts.ShopRulesText.Contains("Pflichtwerbung"), "Regeltext nennt Pflichtwerbung ehrlich");
                ok(GameTexts.WelcomeGoldAd(12345).Contains("12,3K"), "Betrag im Knopf");
            });

            // ---------------------------------------------------------------- Matrix
            test("Pakete: Matrix der vier Kombinationen", () =>
            {
                ok(AdRewardRules.Mode(Ent(false, false)) == RewardMode.Ad && AdRewardRules.InterstitialsAllowed(Ent(false, false)), "keins");
                // Entscheidung Sam 21.12.2026: adsfree entfernt nur die Pflichtwerbung, die Werbeknoepfe bleiben mit Werbung.
                ok(AdRewardRules.Mode(Ent(true, false)) == RewardMode.Ad && !AdRewardRules.InterstitialsAllowed(Ent(true, false)), "nur adsfree");
                ok(AdRewardRules.Mode(Ent(false, true)) == RewardMode.Instant && AdRewardRules.InterstitialsAllowed(Ent(false, true)), "nur sofort");
                ok(AdRewardRules.Mode(Ent(true, true)) == RewardMode.Instant && !AdRewardRules.InterstitialsAllowed(Ent(true, true)), "beide");
                ok(AdRewardRules.Mode(null) == RewardMode.Ad, "null");
            });

            test("Pakete: Werbe Belohnung je Kombination (Offline, Gold, Shop, Willkommen)", () =>
            {
                foreach (bool af in new[] { false, true })
                    foreach (bool ir in new[] { false, true })
                    {
                        string tag = "adsfree=" + af + " sofort=" + ir;
                        var ent = Ent(af, ir);
                        var inner = new FakeRewardedAds();
                        int realAds = 0;
                        var ads = new EntitledRewardedAds(inner, () => ent, () => realAds++);
                        RewardMode mode = ads.Mode;
                        OfflineReport r;
                        var g = LoadAfter(Prepared(), 10, out r);
                        var off = new OfflineAdController(() => g, ads);
                        var gold = new WelcomeGoldController(() => g, ads);
                        off.OnOfflineReport(r); gold.OnOfflineReport(r);
                        ok(off.HasOffer && gold.HasOffer, "Angebote " + tag);

                        var shop = ShopPageModel.Create(new PurchaseController(new FakePurchases(), ent, null), off).Entries[2];
                        var w = WelcomeSheetModel.Create(r.HoursReal, r.HoursCredited, r.GoldEarned, r.WavesAdvanced, r.Capped, false, 4, 8, true)
                            .WithAd(off.CanShow, off.IsShowing, mode).WithGold(gold.HasOffer, gold.Amount, gold.CanShow, gold.IsShowing, mode);
                        ok(mode == (ir ? RewardMode.Instant : RewardMode.Ad), "Modus " + tag);
                        ok(shop.ButtonVisible && shop.ButtonEnabled, "Shop Knopf " + tag);
                        ok(w.AdVisible && w.AdEnabled && w.GoldVisible && w.GoldEnabled, "Willkommen zwei Knoepfe " + tag);
                        if (mode == RewardMode.Instant)
                        {
                            ok(shop.ButtonText == "Sofort abholen" && w.AdText == GameTexts.WelcomeAdLongerInstant && w.GoldText.Contains("sofort abholen"), "Texte sofort " + tag);
                            inner.Ready = false; // ohne SDK geht es trotzdem
                            ok(off.CanShow && gold.CanShow, "ohne Werbe Dienst bereit " + tag);
                        }
                        else ok(shop.ButtonText == "Ansehen" && w.AdText == GameTexts.WelcomeAdLonger && w.GoldText.Contains("Werbung ansehen"), "Texte Werbung " + tag);
                        double g0 = g.Gold, amount = gold.Amount;
                        OfflineAdOutcome o = null; GoldAdOutcome go = null;
                        ok(off.Request(x => o = x) && o.Applied, "Offline gebucht " + tag);
                        ok(gold.Request(x => go = x) && go.Applied && Math.Abs(go.Gold - amount) < 1e-9, "Gold gebucht " + tag);
                        ok(g.Gold >= g0 + amount - 1e-6 * amount, "Gold im Zustand " + tag);
                        ok(inner.ShowCount == (mode == RewardMode.Instant ? 0 : 2) && realAds == inner.ShowCount, "Werbung gezeigt nur ohne sofort " + tag);
                        ok(!gold.HasOffer && !gold.Request(null), "Gold nur einmal " + tag);
                    }
            });

            // ---------------------------------------------------------------- Gold gegen Werbung
            test("Gold Werbung: Schwelle, Uhr zurueck, Skipped, Speichern, Dismiss", () =>
            {
                var p = new GatewrightParams();
                ok(!WelcomeGoldController.Qualifies(new OfflineReport { HoursReal = 0.49 }, p) && WelcomeGoldController.Qualifies(new OfflineReport { HoursReal = 0.5 }, p), "ab 30 min");
                ok(!WelcomeGoldController.Qualifies(new OfflineReport { HoursReal = 5, ClockWentBackwards = true }, p) && !WelcomeGoldController.Qualifies(null, p), "Uhr zurueck, null");
                OfflineReport r;
                var g = LoadAfter(Prepared(), 2, out r);
                int saves = 0;
                var ads = new FakeRewardedAds { NextResult = AdResult.Skipped };
                var c = new WelcomeGoldController(() => g, ads, () => saves++);
                c.OnOfflineReport(new OfflineReport { HoursReal = 0.2 });
                ok(!c.HasOffer, "kurz kein Angebot");
                c.OnOfflineReport(r);
                ok(c.HasOffer && Math.Abs(c.Amount - g.AdGoldReward()) < 1e-9, "Betrag aus dem Kern");
                string before = SaveData.Save(g);
                GoldAdOutcome o = null;
                ok(c.Request(x => o = x) && !o.Applied && saves == 0 && SaveData.Save(g) == before, "Skipped nichts");
                ads.NextResult = AdResult.Failed;
                ok(c.Request(x => o = x) && !o.Applied && saves == 0, "Failed nichts");
                ads.NextResult = AdResult.Completed; ads.AutoResolve = false;
                ok(c.Request(x => o = x) && c.IsShowing && !c.Request(null), "laeuft");
                c.Dismiss();
                c.OnOfflineReport(new OfflineReport { HoursReal = 0.01 });
                ok(c.HasOffer, "Dismiss und kurzer Bericht waehrend der Werbung wirken nicht");
                double ea = g.EarnA, eo = g.EarnO; int pend = g.Pending();
                ads.Resolve(AdResult.Completed);
                ok(o.Applied && saves == 1 && g.EarnA == ea && g.EarnO == eo && g.Pending() == pend, "gebucht, gespeichert, Siegel gleich");
                c.OnOfflineReport(r); c.Dismiss();
                ok(!c.HasOffer, "Dismiss beim Schliessen");
                var w = WelcomeSheetModel.Create(2, 2, 100, 0, false, false, 4, 8, true).WithGold(true, 500, true, false, RewardMode.Ad);
                var after = w.AfterGold(500);
                ok(after.Lines[2].Value == "+600" && !after.GoldVisible, "Gold Zeile mit Bonus " + after.Lines[2].Value);
                var back = WelcomeSheetModel.Create(2, 0, 0, 0, false, true, 4, 8, true).WithGold(true, 500, true, false, RewardMode.Ad);
                ok(!back.GoldVisible, "Uhr zurueck kein Gold Knopf");
            });

            test("Gold Werbung: Einsammeln waehrend der Werbung, dann Skipped oder Failed, Angebot verfaellt", () =>
            {
                foreach (AdResult res in new[] { AdResult.Skipped, AdResult.Failed })
                {
                    OfflineReport r;
                    var g = LoadAfter(Prepared(), 2, out r);
                    int saves = 0;
                    var ads = new FakeRewardedAds { AutoResolve = false };
                    var c = new WelcomeGoldController(() => g, ads, () => saves++);
                    c.OnOfflineReport(r);
                    GoldAdOutcome o = null;
                    ok(c.Request(x => o = x) && c.IsShowing, "laeuft " + res);
                    c.Dismiss();
                    ok(c.HasOffer, "waehrend der Werbung noch da " + res);
                    double g0 = g.Gold;
                    ads.Resolve(res);
                    ok(o != null && !o.Applied && g.Gold == g0 && saves == 0, "nichts gebucht " + res);
                    ok(!c.HasOffer && c.Amount == 0 && !c.CanShow && !c.Request(null), "Angebot verfallen " + res);
                    c.OnOfflineReport(r);
                    ok(c.HasOffer, "neue Abwesenheit gibt wieder ein Angebot " + res);
                }
                // Ohne Dismiss bleibt das Angebot nach Skipped bestehen (Spieler darf es noch einmal versuchen).
                OfflineReport r2;
                var g2 = LoadAfter(Prepared(), 2, out r2);
                var ads2 = new FakeRewardedAds { NextResult = AdResult.Skipped };
                var c2 = new WelcomeGoldController(() => g2, ads2);
                c2.OnOfflineReport(r2);
                ok(c2.Request(null) && c2.HasOffer && c2.CanShow, "ohne Einsammeln bleibt das Angebot");
            });

            test("Gold Werbung: nur Betriebe mit Manager, ohne Manager kein Angebot", () =>
            {
                OfflineReport r;
                var g = LoadAfter(Prepared(), 2, out r);
                var c = new WelcomeGoldController(() => g, new FakeRewardedAds());
                c.OnOfflineReport(r);
                ok(c.HasOffer && Math.Abs(c.Amount - g.BaseIncome(true) * g.P.AdGoldMinutes * 60) < 1e-9 * c.Amount, "Betrag nur aus Betrieben mit Manager");
                ok(c.Amount < g.BaseIncome() * g.P.AdGoldMinutes * 60, "kleiner als alle Betriebe");
                var src = Prepared(); src.Mgr = new bool[5];
                var n = LoadAfter(src, 2, out r);
                var cn = new WelcomeGoldController(() => n, new FakeRewardedAds());
                cn.OnOfflineReport(r);
                ok(n.BaseIncome() > 0 && !cn.HasOffer && cn.Amount == 0 && !cn.CanShow && !cn.Request(null), "ohne Manager kein Angebot");
                var w = WelcomeSheetModel.Create(r.HoursReal, r.HoursCredited, r.GoldEarned, r.WavesAdvanced, r.Capped, false, 4, 8, true)
                    .WithGold(cn.HasOffer, cn.Amount, cn.CanShow, cn.IsShowing, RewardMode.Ad);
                ok(!w.GoldVisible, "kein Gold Knopf ohne Manager");
            });

            test("Gold Werbung: Layout mit beiden Knoepfen ohne Ueberlappung", () =>
            {
                foreach (float[] sc in new[] { new[] { 1170f, 2532f }, new[] { 1170f, 2000f }, new[] { 1500f, 2400f } })
                    foreach (bool ad in new[] { false, true })
                        foreach (bool gold in new[] { false, true })
                        {
                            var r = UiModalLayout.Welcome(sc[0], sc[1], 4, true, ad, gold);
                            var card = new UiRect(0f, 0f, r.Card.W, r.Card.H);
                            var parts = new System.Collections.Generic.List<UiRect> { r.Title, r.Notice, r.Collect };
                            parts.AddRange(r.Lines);
                            if (ad) parts.Add(r.Ad);
                            if (gold) parts.Add(r.Gold);
                            foreach (var p in parts) ok(card.Contains(p), "in der Karte");
                            for (int a = 0; a < parts.Count; a++)
                                for (int b = a + 1; b < parts.Count; b++) ok(!parts[a].Overlaps(parts[b]), "Ueberlappung " + a + "/" + b);
                            ok((gold ? r.Gold.H > 0 : r.Gold.H == 0) && r.Card.Y + r.Card.H <= sc[1] + 1f, "Hoehe und auf dem Schirm");
                        }
                var old = UiModalLayout.Welcome(1170f, 2532f, 3, false, true);
                ok(old.Gold.H == 0, "alte Signatur ohne Gold");
            });

            // ---------------------------------------------------------------- Pflichtwerbung
            test("Interstitial: Startwerte konservativ", () =>
            {
                var p = new MonetizationParams();
                ok(p.InterstitialMinSessionsBeforeFirst == 2 && p.InterstitialMinSecondsBetween == 300 && p.InterstitialMinPlaySecondsInSession == 180
                    && p.InterstitialMaxPerSession == 3 && p.InterstitialMinSecondsAfterRewarded == 120 && !p.InterstitialOnTabSwitch && p.SessionGapSeconds == 1800, "Werte");
                var q = p.Clone(); q.InterstitialMaxPerSession = 9;
                ok(p.InterstitialMaxPerSession == 3, "Clone");
            });

            test("Interstitial: erste Sitzungen nie", () =>
            {
                var pol = new InterstitialPolicy();
                var ctx = new AdBreakContext();
                for (int s = 1; s <= 2; s++)
                {
                    pol.StartSession(); pol.AddPlaySeconds(10000);
                    ok(pol.Decide(AdBreak.WelcomeClosed, ctx, false, Now) == InterstitialDecision.EarlySession, "Sitzung " + s);
                }
                pol.StartSession(); pol.AddPlaySeconds(10000);
                ok(pol.Sessions == 3 && pol.Decide(AdBreak.WelcomeClosed, ctx, false, Now) == InterstitialDecision.Show, "Sitzung 3");
                var none = new InterstitialPolicy(); none.AddPlaySeconds(10000);
                ok(none.Decide(AdBreak.WelcomeClosed, ctx, false, Now) == InterstitialDecision.EarlySession, "ohne Sitzung nie");
            });

            test("Interstitial: Spielzeit, Abstand, Obergrenze je Sitzung", () =>
            {
                var pol = new InterstitialPolicy();
                pol.StartSession(); pol.StartSession(); pol.StartSession();
                var ctx = new AdBreakContext();
                pol.AddPlaySeconds(179);
                ok(pol.Decide(AdBreak.EraTransitionDone, ctx, false, Now) == InterstitialDecision.TooEarlyInSession, "zu frueh");
                pol.AddPlaySeconds(1); pol.AddPlaySeconds(double.NaN); pol.AddPlaySeconds(-50);
                ok(pol.Decide(AdBreak.EraTransitionDone, ctx, false, Now) == InterstitialDecision.Show, "nach 180 s");
                pol.NoteShown(Now);
                ok(pol.Decide(AdBreak.WelcomeClosed, ctx, false, Now + 299) == InterstitialDecision.TooSoon, "Abstand 300 s");
                ok(pol.Decide(AdBreak.WelcomeClosed, ctx, false, Now + 300) == InterstitialDecision.Show, "nach 300 s");
                pol.NoteShown(Now + 300); pol.NoteShown(Now + 600);
                ok(pol.ShownThisSession == 3 && pol.Decide(AdBreak.WelcomeClosed, ctx, false, Now + 5000) == InterstitialDecision.SessionCap, "hoechstens drei");
                ok(!pol.OnReturn(1799) && pol.Decide(AdBreak.WelcomeClosed, ctx, false, Now + 5000) == InterstitialDecision.SessionCap, "kurze Pause keine neue Sitzung");
                ok(pol.OnReturn(1800) && pol.Sessions == 4 && pol.ShownThisSession == 0, "neue Sitzung nach langer Pause");
                ok(pol.Decide(AdBreak.WelcomeClosed, ctx, false, Now + 5000) == InterstitialDecision.TooEarlyInSession, "neue Sitzung braucht wieder Spielzeit");
            });

            test("Interstitial: nur an natuerlichen Pausen, nie bei Beschaeftigung", () =>
            {
                var pol = Warm();
                ok(pol.Decide(AdBreak.TabShop, new AdBreakContext(), false, Now) == InterstitialDecision.NotABreak, "Tab aus");
                ok(pol.Decide(AdBreak.TabEra, new AdBreakContext(), false, Now) == InterstitialDecision.NotABreak, "Tab Aera aus");
                ok(pol.Decide((AdBreak)99, new AdBreakContext(), false, Now) == InterstitialDecision.NotABreak, "unbekannt");
                var withTabs = Warm(new MonetizationParams { InterstitialOnTabSwitch = true });
                ok(withTabs.Decide(AdBreak.TabShop, new AdBreakContext(), false, Now) == InterstitialDecision.Show, "Tab mit Parameter");
                var busy = new[]
                {
                    new AdBreakContext { OnboardingHint = true }, new AdBreakContext { PurchaseBusy = true }, new AdBreakContext { DialogOpen = true },
                    new AdBreakContext { TransitionCard = true }, new AdBreakContext { AdShowing = true },
                };
                foreach (var c in busy) ok(pol.Decide(AdBreak.WelcomeClosed, c, false, Now) == InterstitialDecision.Busy, "gesperrt");
                ok(pol.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, Now) == InterstitialDecision.Show, "frei");
            });

            test("Interstitial: adsfree nie, Abstand zu freiwilliger Werbung", () =>
            {
                var pol = Warm();
                ok(pol.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), true, Now) == InterstitialDecision.AdsFree, "adsfree");
                pol.NoteRewarded(Now);
                ok(pol.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, Now + 119) == InterstitialDecision.AfterRewarded, "direkt nach Rewarded");
                ok(pol.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, Now + 120) == InterstitialDecision.Show, "nach 120 s");
                foreach (bool af in new[] { false, true })
                    foreach (bool ir in new[] { false, true })
                    {
                        var ent = Ent(af, ir);
                        var ads = new FakeInterstitialAds();
                        var c = new InterstitialController(ads, Warm(), () => ent, null);
                        bool shown = c.TryShow(AdBreak.WelcomeClosed, new AdBreakContext(), Now, null);
                        ok(shown == !af && ads.ShowCount == (af ? 0 : 1), "Pflichtwerbung adsfree=" + af + " sofort=" + ir);
                    }
            });

            test("Interstitial: echte Rewarded Werbung haelt Abstand, sofort nicht", () =>
            {
                var pol = Warm();
                var ent = new Entitlements();
                var ads = new EntitledRewardedAds(new FakeRewardedAds(), () => ent, () => pol.NoteRewarded(Now));
                ads.Show(AdPlacements.OfflineDouble, null);
                ok(pol.LastRewardedSec == Now && pol.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, Now + 10) == InterstitialDecision.AfterRewarded, "Abstand");
                var pol2 = Warm();
                var ent2 = Ent(false, true);
                var ads2 = new EntitledRewardedAds(new FakeRewardedAds(), () => ent2, () => pol2.NoteRewarded(Now));
                AdResult got = AdResult.Failed;
                ads2.Show(AdPlacements.OfflineDouble, x => got = x);
                ok(got == AdResult.Completed && pol2.LastRewardedSec == 0, "sofort ohne Werbung zaehlt nicht");
                var pol3 = Warm();
                var ads3 = new EntitledRewardedAds(new FakeRewardedAds { Ready = false }, () => ent, () => pol3.NoteRewarded(Now));
                ads3.Show(AdPlacements.OfflineDouble, x => got = x);
                ok(got == AdResult.Failed && pol3.LastRewardedSec == 0, "Failed zaehlt nicht");
            });

            test("Interstitial: Uhr rueckwaerts sperrt und startet Intervall neu", () =>
            {
                var pol = Warm();
                pol.NoteShown(Now);
                ok(pol.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, Now - 3600) == InterstitialDecision.ClockBack, "zurueck");
                ok(pol.LastInterstitialSec == Now - 3600, "auf jetzt gesetzt");
                ok(pol.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, Now - 3600 + 299) == InterstitialDecision.TooSoon, "Intervall neu");
                ok(pol.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, Now - 3600 + 300) == InterstitialDecision.Show, "danach wieder");
                var r = Warm(); r.NoteRewarded(Now);
                ok(r.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, Now - 10) == InterstitialDecision.ClockBack && r.LastRewardedSec == Now - 10, "Rewarded Zeit zurueck");
                ok(Warm().Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, double.NaN) == InterstitialDecision.ClockBack, "NaN");
            });

            test("Interstitial: Controller zaehlt nur gezeigte, sperrt waehrend der Werbung, speichert", () =>
            {
                var pol = Warm();
                var ads = new FakeInterstitialAds { AutoResolve = false };
                int persisted = 0;
                var c = new InterstitialController(ads, pol, () => new Entitlements(), x => persisted++);
                AdResult got = AdResult.Failed;
                ok(c.TryShow(AdBreak.WelcomeClosed, new AdBreakContext(), Now, x => got = x) && c.IsShowing, "laeuft");
                ok(c.Check(AdBreak.WelcomeClosed, new AdBreakContext(), Now) == InterstitialDecision.Busy, "nicht doppelt");
                ads.Resolve(AdResult.Completed);
                ok(got == AdResult.Completed && pol.ShownThisSession == 1 && pol.LastInterstitialSec == Now && persisted == 1, "gezaehlt und gespeichert");
                var pol2 = Warm();
                var failing = new FakeInterstitialAds { NextResult = AdResult.Failed };
                var c2 = new InterstitialController(failing, pol2, null, x => persisted++);
                ok(c2.TryShow(AdBreak.WelcomeClosed, new AdBreakContext(), Now, null) && pol2.ShownThisSession == 0 && persisted == 1, "Failed zaehlt nicht");
                var c3 = new InterstitialController(new FakeInterstitialAds { Ready = false }, Warm(), null, null);
                ok(c3.Check(AdBreak.WelcomeClosed, new AdBreakContext(), Now) == InterstitialDecision.NotReady && !c3.TryShow(AdBreak.WelcomeClosed, new AdBreakContext(), Now, null), "nicht bereit");
                var c4 = new InterstitialController(null, Warm(), null, null);
                ok(!c4.TryShow(AdBreak.WelcomeClosed, new AdBreakContext(), Now, null), "Null Dienst");
                AdResult n = AdResult.Completed;
                new NullInterstitialAds().Show(AdPlacements.InterstitialBreak, x => n = x);
                ok(n == AdResult.Failed, "Null meldet Failed");
            });

            test("Interstitial: Sitzungszaehler persistent und rueckwaertskompatibel", () =>
            {
                string d = TempDir();
                var a = InterstitialPolicy.Load(d, null);
                ok(a.Sessions == 0 && a.LastInterstitialSec == 0, "ohne Datei Startwerte");
                a.StartSession(); a.NoteShown(Now);
                ok(a.Save(d), "gespeichert");
                var b = InterstitialPolicy.Load(d, null);
                ok(b.Sessions == 1 && b.LastInterstitialSec == Now && b.ShownThisSession == 0 && b.PlaySecondsInSession == 0, "geladen " + b.Serialize());
                b.StartSession(); b.StartSession(); b.AddPlaySeconds(500);
                ok(b.Decide(AdBreak.WelcomeClosed, new AdBreakContext(), false, Now + 100) == InterstitialDecision.TooSoon, "Abstand ueber Neustart");
                File.WriteAllText(Path.Combine(d, InterstitialPolicy.FileName), "kaputt");
                ok(InterstitialPolicy.Load(d, null).Sessions == 0, "defekt Startwerte");
                File.WriteAllText(Path.Combine(d, InterstitialPolicy.FileName), "{\"Version\":7,\"Sessions\":5,\"Neu\":true}");
                var c = InterstitialPolicy.Load(d, null);
                ok(c.Sessions == 5 && c.LastInterstitialSec == 0, "fehlende und neue Felder");
                ok(!new InterstitialPolicy().Save(null) && InterstitialPolicy.Load(null, null).Sessions == 0, "ohne Ordner");
                var prev = System.Globalization.CultureInfo.CurrentCulture;
                foreach (var cn in new[] { "de-DE", "en-US" })
                {
                    System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(cn);
                    var x = new InterstitialPolicy(); x.NoteShown(1766300000.5);
                    var y = new InterstitialPolicy(); ok(y.TryLoad(x.Serialize()) && y.LastInterstitialSec == 1766300000.5, "Kultur " + cn);
                }
                System.Globalization.CultureInfo.CurrentCulture = prev;
                Directory.Delete(d, true);
            });
        }
    }
}
