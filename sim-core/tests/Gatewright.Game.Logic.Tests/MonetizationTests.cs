using System;
using System.IO;
using Gatewright.Core;
using Gatewright.Core.Persistence;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    /// <summary>Monetarisierung ohne SDK: Fake Dienste, Entitlements, Offline Werbung, Shop Status.</summary>
    public static class MonetizationTests
    {
        static string TempDir()
        {
            string d = Path.Combine(Path.GetTempPath(), "gatewright-mon-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            return d;
        }

        /// <summary>Spielstand mit Managern, damit offline Gold entsteht und Wellen weiterlaufen.</summary>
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

        /// <summary>Speichert den Stand und laedt ihn nach hours wieder (adBoost wie angegeben).</summary>
        static GameState LoadAfter(GameState src, double hours, bool adBoost, out OfflineReport r)
        {
            string d = TempDir();
            SaveService.Save(d, src, T0);
            var g = SaveService.LoadOrNew(d, new GatewrightParams(), new EraParams(), T0.AddHours(hours), adBoost, out r);
            Directory.Delete(d, true);
            return g;
        }

        static bool NoDigits(string s)
        {
            if (s == null) return true;
            foreach (char c in s) if (char.IsDigit(c)) return false;
            return true;
        }

        public static void Run(Action<string, Action> test, Action<bool, string> ok)
        {
            // ---------------------------------------------------------------- Fake Dienste
            test("Monetarisierung: Fake Werbung Ergebnisse", () =>
            {
                var ads = new FakeRewardedAds();
                ok(ads.IsReady(AdPlacements.OfflineDouble), "bereit");
                AdResult got = AdResult.Failed;
                ads.NextResult = AdResult.Skipped;
                ads.Show(AdPlacements.OfflineDouble, r => got = r);
                ok(got == AdResult.Skipped && ads.ShowCount == 1, "Skipped");
                ads.Ready = false;
                ads.NextResult = AdResult.Completed;
                ads.Show(AdPlacements.OfflineDouble, r => got = r);
                ok(got == AdResult.Failed, "nicht bereit gibt Failed");
                ads.Ready = true; ads.AutoResolve = false;
                int calls = 0;
                ads.Show(AdPlacements.OfflineDouble, r => { calls++; got = r; });
                ok(calls == 0 && ads.IsShowing && !ads.IsReady(AdPlacements.OfflineDouble), "wartet auf Resolve");
                ok(ads.Resolve(AdResult.Completed) && calls == 1 && got == AdResult.Completed, "Resolve");
                ok(!ads.Resolve(AdResult.Completed) && calls == 1, "nur einmal");
                AdResult n = AdResult.Completed;
                new NullRewardedAds().Show(AdPlacements.OfflineDouble, r => n = r);
                ok(n == AdResult.Failed && !new NullRewardedAds().IsReady(AdPlacements.OfflineDouble), "Null Werbung");
            });

            test("Monetarisierung: Produkt Ids passen zum Shop", () =>
            {
                ok(ProductIds.AdsFree == "adsfree" && ProductIds.InstantRewards == "instant_rewards" && ProductIds.StarterPack == "starter_pack" && ProductIds.SupporterPack == "supporter_pack", "Ids");
                ok(ShopPageModel.AdsFreeId == ProductIds.AdsFree && ShopPageModel.InstantRewardsId == ProductIds.InstantRewards && ShopPageModel.StarterId == ProductIds.StarterPack && ShopPageModel.SupporterId == ProductIds.SupporterPack, "Shop Ids");
                ok(ShopPageModel.OfflineDoubleId == AdPlacements.OfflineDouble, "Werbung Id");
                var fp = new FakePurchases();
                foreach (string id in ProductIds.All)
                {
                    var p = fp.GetProduct(id);
                    ok(p != null && p.Status == ProductStatus.Available && p.PriceText == null, "Fake ohne Preis " + id);
                }
                ok(fp.GetProduct("gems_100") == null, "unbekannt null");
            });

            // ---------------------------------------------------------------- Entitlements
            test("Monetarisierung: Entitlements speichern und laden", () =>
            {
                var e = new Entitlements();
                ok(!e.AdsFree && e.Count == 0, "leer");
                ok(e.Grant(ProductIds.AdsFree) && !e.Grant(ProductIds.AdsFree), "Grant einmal");
                ok(!e.Grant("gems_100") && !e.Grant(null), "unbekannt ignoriert");
                Entitlements back;
                ok(Entitlements.TryParse(e.ToJson(), out back) && back.AdsFree && back.Count == 1, "Roundtrip");
                ok(e.ToJson() == "{\"Version\":1,\"Owned\":[\"adsfree\"]}", "Format " + e.ToJson());
                ok(Entitlements.TryParse("{\"Version\":1}", out back) && back.Count == 0, "ohne Owned leer");
                ok(Entitlements.TryParse("{\"Version\":2,\"Owned\":[\"starter_pack\",\"x\"],\"Neu\":1}", out back) && back.Has(ProductIds.StarterPack) && back.Count == 1, "unbekannte Felder und Ids");
                ok(!Entitlements.TryParse("Muell", out back) && back.Count == 0, "defekt leer");
                ok(!Entitlements.TryParse("{\"Owned\":[no_ads]}", out back) && back.Count == 0, "ohne Anfuehrung leer");

                string d = TempDir();
                ok(Entitlements.Load(d).Count == 0, "fehlende Datei leer (alter Spielstand)");
                ok(e.Save(d) && Entitlements.Load(d).AdsFree, "Datei Roundtrip");
                File.WriteAllText(Path.Combine(d, Entitlements.FileName), "{kaputt");
                ok(Entitlements.Load(d).Count == 0, "defekte Datei leer");
                ok(Entitlements.Load(null).Count == 0 && !e.Save(null), "ohne Ordner");
                ok(File.Exists(Path.Combine(d, SaveService.FileName)) == false, "save.json bleibt unberuehrt");
                Directory.Delete(d, true);
            });

            // ---------------------------------------------------------------- Offline Werbung
            test("Monetarisierung: Offline Werbung Zusatzstunden", () =>
            {
                var p = new GatewrightParams();
                ok(OfflineAdController.ExtraHoursFor(new OfflineReport { HoursReal = 10, HoursCredited = 4, Capped = true }, p) == 4, "10 h gibt 4 extra");
                ok(Math.Abs(OfflineAdController.ExtraHoursFor(new OfflineReport { HoursReal = 6, HoursCredited = 4, Capped = true }, p) - 2) < 1e-9, "6 h gibt 2 extra");
                ok(OfflineAdController.ExtraHoursFor(new OfflineReport { HoursReal = 3, HoursCredited = 3, Capped = false }, p) == 0, "unter Cap kein Angebot");
                ok(OfflineAdController.ExtraHoursFor(new OfflineReport { HoursReal = 10, HoursCredited = 8, Capped = true }, p) == 0, "schon mit Werbung geladen");
                ok(OfflineAdController.ExtraHoursFor(new OfflineReport { ClockWentBackwards = true }, p) == 0, "Uhr zurueck");
                ok(OfflineAdController.ExtraHoursFor(null, p) == 0, "null");
            });

            test("Monetarisierung: Werbung Completed gleich Laden mit adBoost", () =>
            {
                foreach (double hours in new[] { 5.0, 6.5, 10.0, 30.0 })
                {
                    OfflineReport rA, rB;
                    var gA = LoadAfter(Prepared(), hours, false, out rA);
                    var gB = LoadAfter(Prepared(), hours, true, out rB);
                    var ads = new FakeRewardedAds();
                    var c = new OfflineAdController(() => gA, ads);
                    c.OnOfflineReport(rA);
                    ok(c.HasOffer && c.CanShow, "Angebot " + hours);
                    OfflineAdOutcome o = null;
                    ok(c.Request(x => o = x), "Request " + hours);
                    ok(o != null && o.Applied && o.Result == AdResult.Completed, "angewendet " + hours);
                    ok(Math.Abs(o.HoursExtra - (Math.Min(hours, 8) - 4)) < 1e-6, "Stunden " + hours);
                    ok(SaveData.Save(gA) == SaveData.Save(gB), "gleicher Zustand wie adBoost " + hours);
                    ok(Math.Abs(rA.GoldEarned + o.GoldEarned - rB.GoldEarned) <= 1e-9 * Math.Max(1, rB.GoldEarned), "Gold Summe " + hours);
                    ok(rA.WavesAdvanced + o.WavesAdvanced == rB.WavesAdvanced, "Wellen Summe " + hours + ": " + rA.WavesAdvanced + "+" + o.WavesAdvanced + " gegen " + rB.WavesAdvanced);
                    ok(gA.P.OffWaveCap == new GatewrightParams().OffWaveCap, "OffWaveCap zurueckgesetzt");
                    ok(!c.HasOffer && !c.Request(null), "nur einmal " + hours);
                }
            });

            test("Monetarisierung: Wellen Grenze gilt fuer die ganze Abwesenheit", () =>
            {
                // Schwache Gegner: Wellen laufen offline bis OffWaveCap. Ohne Korrektur gaebe es zweimal OffWaveCap.
                var src = Prepared(); src.Lw = 80; src.Lt = 80; src.Lg = 40;
                OfflineReport rA, rB;
                var gA = LoadAfter(src, 24, false, out rA);
                var gB = LoadAfter(src, 24, true, out rB);
                var c = new OfflineAdController(() => gA, new FakeRewardedAds());
                c.OnOfflineReport(rA);
                c.Request(null);
                ok(rB.WavesAdvanced > 0, "Testaufbau: Wellen laufen offline (" + rB.WavesAdvanced + ")");
                ok(gA.Wave == gB.Wave && gA.Wave - src.Wave <= src.P.OffWaveCap, "hoechstens OffWaveCap Wellen: " + (gA.Wave - src.Wave));
            });

            test("Monetarisierung: Skipped und Failed belohnen nie", () =>
            {
                foreach (AdResult bad in new[] { AdResult.Skipped, AdResult.Failed })
                {
                    OfflineReport r;
                    var g = LoadAfter(Prepared(), 10, false, out r);
                    string before = SaveData.Save(g);
                    var ads = new FakeRewardedAds { NextResult = bad };
                    var c = new OfflineAdController(() => g, ads);
                    c.OnOfflineReport(r);
                    OfflineAdOutcome o = null;
                    ok(c.Request(x => o = x), "gezeigt " + bad);
                    ok(o != null && !o.Applied && o.Result == bad && o.GoldEarned == 0, "keine Belohnung " + bad);
                    ok(SaveData.Save(g) == before, "Zustand gleich " + bad);
                    ok(c.HasOffer && c.CanShow, "freiwillig erneut moeglich " + bad);
                    ads.NextResult = AdResult.Completed;
                    ok(c.Request(x => o = x) && o.Applied, "danach Completed " + bad);
                }
            });

            test("Monetarisierung: nach verbuchter Belohnung sofort speichern", () =>
            {
                OfflineReport r;
                var g = LoadAfter(Prepared(), 10, false, out r);
                int saves = 0;
                var ads = new FakeRewardedAds { NextResult = AdResult.Skipped };
                var c = new OfflineAdController(() => g, ads, () => saves++);
                c.OnOfflineReport(r);
                OfflineAdOutcome o = null;
                ok(c.Request(x => o = x) && !o.Applied && saves == 0, "Skipped speichert nicht");
                ads.NextResult = AdResult.Failed;
                ok(c.Request(x => o = x) && !o.Applied && saves == 0, "Failed speichert nicht");
                ads.NextResult = AdResult.Completed;
                int savesAtCallback = -1;
                ok(c.Request(x => { o = x; savesAtCallback = saves; }) && o.Applied, "Completed verbucht");
                ok(saves == 1 && savesAtCallback == 1, "genau einmal gespeichert, vor dem Rueckruf: " + saves);
                ok(!c.Request(null) && saves == 1, "kein zweites Angebot, kein zweites Speichern");
            });

            test("Monetarisierung: Werbung nicht bereit", () =>
            {
                OfflineReport r;
                var g = LoadAfter(Prepared(), 10, false, out r);
                string before = SaveData.Save(g);
                var ads = new FakeRewardedAds { Ready = false };
                var c = new OfflineAdController(() => g, ads);
                c.OnOfflineReport(r);
                ok(c.HasOffer && !c.CanShow && !c.ServiceReady, "Angebot, aber gesperrt");
                ok(!c.Request(null) && ads.ShowCount == 0, "kein Show");
                var cn = new OfflineAdController(() => g, null);
                cn.OnOfflineReport(r);
                ok(!cn.Request(null) && SaveData.Save(g) == before, "Null Dienst aendert nichts");
                ok(!new OfflineAdController(() => g, ads).HasOffer, "ohne Bericht kein Angebot");
            });

            test("Monetarisierung: Angebot ueberlebt Neuladen waehrend der Werbung", () =>
            {
                OfflineReport r;
                var g1 = LoadAfter(Prepared(), 10, false, out r);
                GameState cur = g1;
                var ads = new FakeRewardedAds { AutoResolve = false };
                var c = new OfflineAdController(() => cur, ads);
                c.OnOfflineReport(r);
                OfflineAdOutcome o = null;
                ok(c.Request(x => o = x) && c.IsShowing, "laeuft");
                ok(!c.Request(null), "kein zweites Show");
                c.Dismiss();
                ok(c.HasOffer, "Dismiss waehrend Werbung wirkt nicht");
                // iOS pausiert die App fuer die Werbung: GameRunner speichert und laedt neu (kurze Abwesenheit).
                OfflineReport rShort;
                var g2 = LoadAfter(g1, 0.01, false, out rShort);
                cur = g2;
                c.OnOfflineReport(rShort);
                ok(c.HasOffer, "kurzer Bericht laesst Angebot stehen");
                double gold0 = g2.EarnO;
                ads.Resolve(AdResult.Completed);
                ok(o != null && o.Applied && g2.EarnO > gold0, "auf neuen Zustand angewendet");
                c.OnOfflineReport(new OfflineReport { HoursReal = 12, HoursCredited = 4, Capped = true });
                ok(c.HasOffer && c.ExtraHours == 4, "neue lange Abwesenheit neues Angebot");
                c.Dismiss();
                ok(!c.HasOffer, "Dismiss");
            });

            test("Monetarisierung: Kauf aendert die Offline Obergrenze nicht", () =>
            {
                OfflineReport r;
                var g = LoadAfter(Prepared(), 10, false, out r);
                string before = SaveData.Save(g);
                var ent = new Entitlements(); ent.Grant(ProductIds.AdsFree); ent.Grant(ProductIds.SupporterPack);
                var pc = new PurchaseController(new FakePurchases(), ent, null);
                var c = new OfflineAdController(() => g, new NullRewardedAds());
                c.OnOfflineReport(r);
                ok(!c.Request(null) && SaveData.Save(g) == before, "keine Werbung, keine Zusatzstunden trotz Kauf");
                ok(r.HoursCredited == g.P.OffCapH, "Cap ohne Werbung bleibt OffCapH");
                ok(pc.Entitlements.AdsFree, "Kauf da");
            });

            // ---------------------------------------------------------------- Reset verwirft Angebote
            test("Reset: Spielstand zuruecksetzen verwirft Offline und Gold Angebot", () =>
            {
                OfflineReport r;
                var g = LoadAfter(Prepared(), 10, false, out r);
                GameState cur = g;
                var ads = new FakeRewardedAds();
                var off = new OfflineAdController(() => cur, ads);
                var gold = new WelcomeGoldController(() => cur, ads);
                off.OnOfflineReport(r); gold.OnOfflineReport(r);
                cur = new GameState(new GatewrightParams(), new EraParams()) { PlayerMode = true };
                off.Invalidate(); gold.Invalidate();
                string before = SaveData.Save(cur);
                ok(!off.HasOffer && !gold.HasOffer && !off.Request(null) && !gold.Request(null), "kein Angebot");
                ok(SaveData.Save(cur) == before && ads.ShowCount == 0, "neues Spiel unberuehrt");
            });

            test("Reset: waehrend laufender Werbung bucht nichts", () =>
            {
                OfflineReport r;
                var g = LoadAfter(Prepared(), 10, false, out r);
                GameState cur = g;
                var ads = new FakeRewardedAds { AutoResolve = false };
                int saves = 0;
                var off = new OfflineAdController(() => cur, ads, () => saves++);
                var gold = new WelcomeGoldController(() => cur, ads, () => saves++);
                off.OnOfflineReport(r); gold.OnOfflineReport(r);
                OfflineAdOutcome o = null;
                ok(off.Request(x => o = x) && off.IsShowing, "Offline Werbung laeuft");
                cur = new GameState(new GatewrightParams(), new EraParams()) { PlayerMode = true };
                off.Invalidate(); gold.Invalidate();
                string before = SaveData.Save(cur);
                ads.Resolve(AdResult.Completed);
                ok(o != null && o.Result == AdResult.Completed && !o.Applied && saves == 0, "Completed bucht nicht");
                ok(SaveData.Save(cur) == before && !off.HasOffer, "neues Spiel unberuehrt");
                // Gold: dieselbe Lage
                var cur2 = LoadAfter(Prepared(), 10, false, out r);
                cur = cur2;
                gold.OnOfflineReport(r);
                GoldAdOutcome go = null;
                ok(gold.Request(x => go = x) && gold.IsShowing, "Gold Werbung laeuft");
                gold.Invalidate();
                double g0 = cur2.Gold;
                ads.Resolve(AdResult.Completed);
                ok(go != null && !go.Applied && cur2.Gold == g0 && saves == 0, "Gold nicht gebucht");
            });

            test("Reset: Aera Reset verwirft Angebot (gleicher GameState)", () =>
            {
                OfflineReport r;
                var g = LoadAfter(Prepared(), 10, false, out r);
                var ads = new FakeRewardedAds();
                var off = new OfflineAdController(() => g, ads);
                var gold = new WelcomeGoldController(() => g, ads);
                off.OnOfflineReport(r); gold.OnOfflineReport(r);
                ok(off.HasOffer && gold.HasOffer, "Angebote vorher");
                g.EndRun(1.0);
                off.Invalidate(); gold.Invalidate();
                string before = SaveData.Save(g);
                ok(!off.Request(null) && !gold.Request(null) && SaveData.Save(g) == before, "nach Aera Reset nichts");
                off.OnOfflineReport(r); gold.OnOfflineReport(r);
                ok(off.HasOffer && !gold.HasOffer, "neue Abwesenheit: Offline Angebot, Gold erst mit Manager");
                g.Mgr[0] = true; gold.OnOfflineReport(r);
                ok(gold.HasOffer, "mit Manager wieder Gold Angebot");
            });

            // ---------------------------------------------------------------- Kaeufe
            test("Monetarisierung: Kaufen und Wiederherstellen", () =>
            {
                var store = new FakePurchases();
                int saves = 0;
                var pc = new PurchaseController(store, new Entitlements(), e => saves++);
                PurchaseResult got = PurchaseResult.Failed;
                store.NextResult = PurchaseResult.Cancelled;
                ok(pc.Buy(ProductIds.AdsFree, (id, r) => got = r) && got == PurchaseResult.Cancelled, "abgebrochen");
                ok(!pc.Entitlements.AdsFree && saves == 0, "nichts gespeichert");
                store.NextResult = PurchaseResult.Failed;
                pc.Buy(ProductIds.AdsFree, (id, r) => got = r);
                ok(got == PurchaseResult.Failed && !pc.Entitlements.AdsFree, "Fehler");
                store.NextResult = PurchaseResult.Purchased;
                ok(pc.Buy(ProductIds.AdsFree, (id, r) => got = r) && got == PurchaseResult.Purchased, "gekauft");
                ok(pc.Entitlements.AdsFree && saves == 1, "Berechtigung gespeichert");
                ok(!pc.CanBuy(ProductIds.AdsFree) && !pc.Buy(ProductIds.AdsFree, null), "nicht doppelt");
                store.NextResult = PurchaseResult.Pending;
                pc.Buy(ProductIds.StarterPack, (id, r) => got = r);
                ok(got == PurchaseResult.Pending && !pc.Entitlements.Has(ProductIds.StarterPack), "ausstehend ohne Berechtigung");
                ok(store.GetProduct(ProductIds.StarterPack).Status == ProductStatus.Pending && !pc.CanBuy(ProductIds.StarterPack), "ausstehend gesperrt");
                ok(!pc.Buy("gems_100", null), "unbekannt");

                // Wiederherstellen auf neuem Geraet
                var pc2 = new PurchaseController(store, new Entitlements(), e => saves++);
                int added = -1; bool okRestore = false;
                ok(pc2.Restore((n, s) => { added = n; okRestore = s; }), "Restore");
                ok(okRestore && added == 1 && pc2.Entitlements.AdsFree && saves == 2, "adsfree wiederhergestellt");
                store.RestoreSucceeds = false;
                pc2.Restore((n, s) => { added = n; okRestore = s; });
                ok(!okRestore && added == 0, "Restore Fehler");
                var pcNull = new PurchaseController(null, null, null);
                ok(!pcNull.CanBuy(ProductIds.AdsFree) && !pcNull.Buy(ProductIds.AdsFree, null) && !pcNull.Restore(null), "Null Dienst");
            });

            // ---------------------------------------------------------------- Shop
            test("Monetarisierung: Shop ohne Dienst bleibt Platzhalter", () =>
            {
                var ent = new Entitlements();
                var shops = new[]
                {
                    ShopPageModel.Create(null, null),
                    ShopPageModel.Create(new PurchaseController(new NullPurchases(), ent, null), new OfflineAdController(() => null, new NullRewardedAds())),
                    ShopPageModel.Create(new PurchaseController(new FakePurchases { Ready = false }, ent, null), new OfflineAdController(() => null, new FakeRewardedAds { Ready = false })),
                };
                var plain = ShopPageModel.Create();
                foreach (var s in shops)
                {
                    ok(s.Entries.Length == plain.Entries.Length, "gleiche Eintraege");
                    for (int i = 0; i < s.Entries.Length; i++)
                    {
                        var e = s.Entries[i];
                        ok(e.IsPlaceholder && !e.ButtonEnabled && e.State == ShopEntryState.Placeholder && e.PriceText == null, "Platzhalter " + e.Id);
                        ok(e.StatusText == plain.Entries[i].StatusText && e.ButtonText == plain.Entries[i].ButtonText, "Texte wie bisher " + e.Id);
                    }
                }
            });

            test("Monetarisierung: Shop mit Fake Diensten", () =>
            {
                OfflineReport r;
                var g = LoadAfter(Prepared(), 10, false, out r);
                var store = new FakePurchases();
                var ads = new FakeRewardedAds();
                var pc = new PurchaseController(store, new Entitlements(), null);
                var oc = new OfflineAdController(() => g, ads);

                var s = ShopPageModel.Create(pc, oc);
                foreach (var e in s.Entries)
                {
                    string all = e.Title + e.Body + e.StatusText + e.ButtonText + (e.PriceText ?? "");
                    ok(NoDigits(all) && !all.Contains("€") && !all.Contains("$"), "kein erfundener Preis " + e.Id);
                    ok(!all.Contains("Juwel") && !all.Contains("Diamant") && !all.Contains("Premium") && !e.GrantsPremium, "keine Premium Waehrung " + e.Id);
                    ok(ShopRules.IsAllowed(e) && !e.IsPlaceholder, "Regeln " + e.Id);
                    ok(!e.StatusText.Contains("-") && !e.ButtonText.Contains("-"), "ohne Striche " + e.Id);
                }
                var noAds = s.Entries[0];
                ok(noAds.State == ShopEntryState.Available && noAds.ButtonEnabled && noAds.ButtonText == "Kaufen" && noAds.PriceText == null, "Adsfree kaufbar ohne Preis");
                var ad = s.Entries[2];
                ok(ad.State == ShopEntryState.Unavailable && !ad.ButtonEnabled && ad.Voluntary, "ohne Abwesenheit kein Angebot");

                oc.OnOfflineReport(r);
                ad = ShopPageModel.Create(pc, oc).Entries[2];
                ok(ad.State == ShopEntryState.Available && ad.ButtonEnabled && ad.ButtonText == "Ansehen", "Angebot nach langer Abwesenheit");
                ads.AutoResolve = false;
                oc.Request(null);
                ad = ShopPageModel.Create(pc, oc).Entries[2];
                ok(ad.State == ShopEntryState.Pending && !ad.ButtonEnabled, "Werbung laeuft");
                ads.Resolve(AdResult.Completed);
                ad = ShopPageModel.Create(pc, oc).Entries[2];
                ok(ad.State == ShopEntryState.Unavailable && !ad.ButtonEnabled, "verbraucht");

                pc.Buy(ProductIds.AdsFree, null);
                noAds = ShopPageModel.Create(pc, oc).Entries[0];
                ok(noAds.State == ShopEntryState.Owned && !noAds.ButtonEnabled && noAds.StatusText == "Gekauft", "gekauft");

                store.SetStatus(ProductIds.SupporterPack, ProductStatus.Unavailable);
                var sup = ShopPageModel.Create(pc, oc).Entries[4];
                ok(sup.State == ShopEntryState.Unavailable && !sup.ButtonEnabled, "nicht verfuegbar");

                store.SetPrice(ProductIds.StarterPack, "1,99 €");
                var st = ShopPageModel.Create(pc, oc).Entries[3];
                ok(st.PriceText == "1,99 €" && st.ButtonEnabled, "Preis nur vom Dienst");
                ok(ShopPageModel.Create().Entries[3].PriceText == null, "Platzhalter ohne Preis");
            });
        }
    }
}
