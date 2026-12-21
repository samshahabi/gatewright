using System;
using Gatewright.Core;

namespace Gatewright.Game
{
    public static class BuildingIds
    {
        public const int Count = 5;

        public static bool IsValid(BuildingId id)
        {
            int i = (int)id;
            return i >= 0 && i < Count;
        }

        public static string Name(BuildingId id)
        {
            return IsValid(id) ? GameTexts.BusinessNames[(int)id] : "";
        }
    }

    /// <summary>Einkommen eines Betriebs bei gegebener Stufe. Gleiche Formel wie GameState.Rate, nur fuer eine andere Stufe.</summary>
    public static class BuildingIncome
    {
        public static double AtLevel(GameState g, int index, int level)
        {
            if (g == null || index < 0 || index >= BuildingIds.Count || level <= 0) return 0.0;
            var b = GatewrightParams.Biz[index];
            return level * b.inc * GameState.Mult(level) / b.cyc * g.Gm();
        }
    }

    public sealed class UiBuildingRow
    {
        public BuildingId Id;
        public string Name;
        public int Level;
        public string LevelText;
        public double Cost;
        public string PriceText;
        public bool Affordable;
        /// <summary>Zustand ohne Druck: Normal oder Disabled.</summary>
        public ButtonVisual RestVisual;

        public static UiBuildingRow Create(BuildingId id, int level, double cost, double gold)
        {
            var r = new UiBuildingRow();
            r.Id = id;
            r.Name = BuildingIds.Name(id);
            r.Level = level;
            r.LevelText = level <= 0 ? GameTexts.NotBuiltYet : GameTexts.LevelText(level);
            r.Cost = cost;
            r.PriceText = NumberFormat.Format(cost);
            r.Affordable = BuyLogic.CanAfford(gold, cost);
            r.RestVisual = BuyLogic.Visual(r.Affordable, false);
            return r;
        }
    }

    /// <summary>Inhalt der Gebaeudekarte (Bottom Sheet).</summary>
    public sealed class BuildingSheetModel
    {
        public BuildingId Id;
        public string Title;
        public int Level;
        public int NextLevel;
        public string CurrentLevelText;
        public string NextLevelText;
        public double IncomeNow;
        public double IncomeAfter;
        public string IncomeNowText;
        public string IncomeAfterText;
        public string UpgradePriceText;
        public bool UpgradeAffordable;
        public string ManagerPriceText;
        public bool ManagerOwned;
        public bool ManagerAffordable;
        /// <summary>Beschriftung des Manager Knopfes: Anstellen oder "Manager aktiv".</summary>
        public string ManagerLabel;

        public static BuildingSheetModel Create(GameState g, BuildingId id)
        {
            var m = new BuildingSheetModel();
            m.Id = id;
            if (g == null || !BuildingIds.IsValid(id))
            {
                m.Title = "";
                m.CurrentLevelText = m.NextLevelText = "";
                m.IncomeNowText = m.IncomeAfterText = GameTexts.IncomePerSecond(0);
                m.UpgradePriceText = m.ManagerPriceText = "0";
                m.ManagerLabel = GameTexts.SheetHireManager;
                return m;
            }
            int i = (int)id;
            int level = g.Own[i];
            m.Title = BuildingIds.Name(id);
            m.Level = level;
            m.NextLevel = level + 1;
            m.CurrentLevelText = level <= 0 ? GameTexts.NotBuiltYet : GameTexts.LevelText(level);
            m.NextLevelText = GameTexts.LevelText(level + 1);
            m.IncomeNow = BuildingIncome.AtLevel(g, i, level);
            m.IncomeAfter = BuildingIncome.AtLevel(g, i, level + 1);
            m.IncomeNowText = GameTexts.IncomePerSecond(m.IncomeNow);
            m.IncomeAfterText = GameTexts.IncomePerSecond(m.IncomeAfter);
            double cost = g.CostBusiness(i);
            m.UpgradePriceText = NumberFormat.Format(cost);
            m.UpgradeAffordable = BuyLogic.CanAfford(g.Gold, cost);
            double mcost = g.CostManager(i);
            m.ManagerPriceText = NumberFormat.Format(mcost);
            m.ManagerOwned = g.Mgr[i];
            m.ManagerAffordable = !m.ManagerOwned && level > 0 && BuyLogic.CanAfford(g.Gold, mcost);
            m.ManagerLabel = m.ManagerOwned ? GameTexts.SheetManagerActive : GameTexts.SheetHireManager;
            return m;
        }
    }

    /// <summary>Inhalt des Aera Tabs. Texte kommen aus GameTexts, die Bedingungen aus dem vorhandenen PrestigeModel.</summary>
    public sealed class EraPageModel
    {
        public string Title;
        public string SealLabel;
        public string SealValueText;
        public string GainText;
        public string ButtonText;
        public bool ButtonEnabled;
        public string HintText;
        public string KeepTitle;
        public string KeepBody;
        public string ResetTitle;
        public string ResetBody;

        /// <summary>Nummer der Aera, die der Reset beginnt: erster Reset gibt 2.</summary>
        public static int NextEraNumber(GameState g)
        {
            return EraLogic.NextEraNumber(g);
        }

        public static EraPageModel Create(GameState g)
        {
            var m = new EraPageModel();
            m.Title = GameTexts.EraPageTitle;
            m.SealLabel = GameTexts.EraSealLabel;
            m.KeepTitle = GameTexts.EraKeepTitle;
            m.KeepBody = GameTexts.EraKeepBody;
            m.ResetTitle = GameTexts.EraResetTitle;
            m.ResetBody = GameTexts.EraResetBody;
            if (g == null)
            {
                m.SealValueText = "0";
                m.GainText = "";
                m.HintText = "";
                m.ButtonText = GameTexts.EraBegin(EraLogic.NextEraNumber(null));
                return m;
            }
            int gain = g.Gain(ViewModelBuilder.RunDays(g));
            PrestigeModel pm = PrestigeModel.Create(g.Meta, gain, g.CanPrestige(), g.BossDone >= g.TargetEra(), g.BizOk(), EraLogic.TargetStageNumber(g));
            m.SealValueText = NumberFormat.Format(g.Meta);
            m.GainText = pm.GainText;
            m.HintText = pm.HintText;
            m.ButtonEnabled = pm.CanReset;
            m.ButtonText = GameTexts.EraBegin(NextEraNumber(g));
            return m;
        }
    }

    /// <summary>
    /// Rechnet Werte der Verteidigung fuer eine Stufe mehr, ohne den echten Zustand zu aendern:
    /// eine Kopie der fuer Mauer und Gefahr noetigen Felder, die Formeln bleiben im Kern.
    /// </summary>
    public static class DefenseProbe
    {
        public static GameState Copy(GameState g)
        {
            var c = new GameState();
            c.P = g.P; c.E = g.E;
            c.Lw = g.Lw; c.Lt = g.Lt; c.Lg = g.Lg;
            c.Wave = g.Wave; c.Row = g.Row; c.NPrest = g.NPrest; c.Meta = g.Meta;
            return c;
        }

        /// <summary>Kopie mit einer Stufe mehr fuer die gewaehlte Verteidigung (ungueltige Art: unveraendert).</summary>
        public static GameState NextLevel(GameState g, DefenseKind k)
        {
            var c = Copy(g);
            if (k == DefenseKind.Wall) c.Lw++;
            else if (k == DefenseKind.Turret) c.Lt++;
            else if (k == DefenseKind.Guard) c.Lg++;
            return c;
        }
    }

    /// <summary>Eine Zeile im Mauer Tab: Mauer, Tuerme oder Garde.</summary>
    public sealed class WallDefenseRow
    {
        public DefenseKind Kind;
        public string Name;
        public int Level;
        public string LevelText;
        public double Cost;
        public string PriceText;
        public bool Affordable;
        public ButtonVisual RestVisual;
        /// <summary>Eigener Wert jetzt und nach dem Ausbau, zum Beispiel "Lebenspunkte 150 > 170".</summary>
        public string EffectText;
        public double DangerAfter;
        /// <summary>Gefahr der naechsten Welle nach dem Ausbau.</summary>
        public string DangerAfterText;

        public static WallDefenseRow Create(GameState g, DefenseKind k)
        {
            var r = new WallDefenseRow();
            r.Kind = k;
            int i = (int)k;
            r.Name = i >= 0 && i < GameTexts.DefenseNames.Length ? GameTexts.DefenseNames[i] : "";
            r.Level = k == DefenseKind.Wall ? g.Lw : (k == DefenseKind.Turret ? g.Lt : g.Lg);
            r.LevelText = GameTexts.LevelText(r.Level);
            r.Cost = g.CostDefense(k);
            r.PriceText = NumberFormat.Format(r.Cost);
            r.Affordable = BuyLogic.CanAfford(g.Gold, r.Cost);
            r.RestVisual = BuyLogic.Visual(r.Affordable, false);
            GameState next = DefenseProbe.NextLevel(g, k);
            if (k == DefenseKind.Wall) r.EffectText = GameTexts.WallEffectHp(g.WallHpNow(), next.WallHpNow());
            else if (k == DefenseKind.Turret) r.EffectText = GameTexts.WallEffectDps(g.Dps(), next.Dps());
            else r.EffectText = GameTexts.WallEffectGuard;
            r.DangerAfter = next.DangerNextWave();
            r.DangerAfterText = GameTexts.WallDangerAfter(r.DangerAfter);
            return r;
        }
    }

    /// <summary>
    /// Inhalt des Mauer Tabs. Liest nur den GameState. Der Kern fuehrt laufende Lebenspunkte (GameState.WallHpCurrent):
    /// Wellen ziehen Schaden ab, zwischen den Wellen regeneriert die Mauer langsam. Angezeigt werden die aktuellen HP
    /// von den maximalen HP. Die Gefahr ist der erwartete Schaden der naechsten Welle als Anteil der maximalen HP.
    /// </summary>
    public sealed class WallPageModel
    {
        public const int RowCount = 3;

        public string Title;
        public string HpLabel;
        public double HpMax;
        /// <summary>Aktuelle laufende Lebenspunkte aus dem Kern.</summary>
        public double HpNow;
        /// <summary>Prognose: aktuelle HP minus erwarteter Schaden der naechsten Welle, mindestens 0.</summary>
        public double HpAfterWave;
        public float HpFill;
        public string HpText;

        public string WaveText;
        public bool IsBoss;
        public string DangerLabel;
        public double DangerValue;
        public float DangerFill;
        public DangerBand DangerBand;
        public string DangerText;

        /// <summary>Gefahr der naechsten Welle inklusive Vorschaden der Mauer (Kern: DangerNextWaveWithDamage).</summary>
        public double LoadValue;
        /// <summary>Gefahr mit Vorschaden ab 1,0: die beschaedigte Mauer haelt die naechste Welle voraussichtlich nicht.</summary>
        public bool LoadFalls;
        public DangerBand LoadBand;
        public string LoadText;

        public int Falls;
        public int FallsInRow;
        public int RetreatAfter;
        public string FallsText;
        public string RetreatText;
        /// <summary>Nur noch ein Mauerfall bis zum Rueckzug.</summary>
        public bool RetreatWarning;

        public WallDefenseRow[] Rows;

        public static WallPageModel Create(GameState g)
        {
            var m = new WallPageModel();
            m.Title = GameTexts.WallPageTitle;
            m.HpLabel = GameTexts.WallHpLabel;
            m.DangerLabel = GameTexts.WallDangerLabel;
            if (g == null)
            {
                m.HpText = GameTexts.WallHpValue(0, 0);
                m.WaveText = "";
                m.DangerText = GameTexts.WallDangerValue(0);
                m.LoadText = GameTexts.WallLoadValue(0);
                m.FallsText = GameTexts.WallFalls(0, 0, 0);
                m.RetreatText = "";
                m.Rows = new WallDefenseRow[0];
                return m;
            }
            m.HpMax = g.WallHpNow();
            m.DangerValue = g.DangerNextWave();
            m.DangerFill = DangerLogic.Fill(m.DangerValue);
            m.DangerBand = DangerLogic.Band(m.DangerValue);
            m.DangerText = GameTexts.WallDangerValue(m.DangerValue);
            m.HpNow = g.WallHpCurrent();
            m.HpAfterWave = g.WallHpAfterNextWave();
            m.LoadValue = g.DangerNextWaveWithDamage();
            m.LoadFalls = m.LoadValue >= 1.0;
            m.LoadBand = m.LoadFalls ? DangerBand.High : DangerLogic.Band(m.LoadValue);
            m.LoadText = GameTexts.WallLoadValue(m.LoadValue);
            m.HpFill = m.HpMax > 0 ? (float)Math.Min(1.0, Math.Max(0.0, m.HpNow / m.HpMax)) : 0f;
            m.HpText = GameTexts.WallHpValue(m.HpNow, m.HpMax);

            m.IsBoss = g.Boss(g.Wave);
            m.WaveText = GameTexts.WallWave(g.Wave + 1, m.IsBoss);

            m.Falls = g.Falls;
            m.FallsInRow = g.Row;
            m.RetreatAfter = g.P.RetreatAfter;
            m.FallsText = GameTexts.WallFalls(g.Falls, g.Row, g.P.RetreatAfter);
            m.RetreatWarning = g.P.RetreatAfter > 0 && g.Row == g.P.RetreatAfter - 1;
            m.RetreatText = m.RetreatWarning
                ? GameTexts.WallRetreatWarning(g.P.RetreatWaves)
                : GameTexts.WallRetreatRule(g.P.RetreatAfter, g.P.RetreatWaves);

            m.Rows = new WallDefenseRow[RowCount];
            for (int i = 0; i < RowCount; i++) m.Rows[i] = WallDefenseRow.Create(g, (DefenseKind)i);
            return m;
        }
    }

    public enum ShopEntryKind { Iap = 0, RewardedAd = 1 }

    /// <summary>Zustand eines Shop Eintrags. Placeholder = kein Dienst angebunden oder nicht bereit.</summary>
    public enum ShopEntryState { Placeholder = 0, Available = 1, Owned = 2, Unavailable = 3, Pending = 4 }

    /// <summary>Ein Eintrag im Shop. Nur Struktur: kein Preis, kein echter Kauf.</summary>
    public sealed class ShopEntry
    {
        public string Id;
        public ShopEntryKind Kind;
        public string Title;
        public string Body;
        public string StatusText;
        public string ButtonText;
        /// <summary>Platzhalter: immer false. Mit bereitem Dienst nur true, wenn Kauf oder Werbung wirklich moeglich ist.</summary>
        public bool ButtonEnabled;
        public bool IsPlaceholder;
        /// <summary>Werbung ist immer freiwillig.</summary>
        public bool Voluntary;
        /// <summary>Gibt Premium Waehrung. Fuer Werbung nie erlaubt.</summary>
        public bool GrantsPremium;
        public ShopEntryState State;
        /// <summary>false: Knopf ausgeblendet (Werbe Eintrag mit nur Adsfree).</summary>
        public bool ButtonVisible = true;
        /// <summary>Preis nur, wenn der Dienst einen liefert. Sonst null (die Fake Implementierung liefert keinen).</summary>
        public string PriceText;
    }

    /// <summary>Regeln der Economy fuer Shop Eintraege (siehe CLAUDE.md).</summary>
    public static class ShopRules
    {
        /// <summary>Werbung mit Belohnung nur freiwillig und nie fuer Premium Waehrung. Pflichtwerbung ist nie ein Shop Eintrag.</summary>
        public static bool IsAllowed(ShopEntry e)
        {
            if (e == null) return false;
            if (e.Kind == ShopEntryKind.RewardedAd) return e.Voluntary && !e.GrantsPremium;
            return true;
        }
    }

    /// <summary>Inhalt des Shop Tabs. Reine Platzhalter, keine Preise, keine Kaeufe.</summary>
    public sealed class ShopPageModel
    {
        public const string AdsFreeId = ProductIds.AdsFree;
        public const string InstantRewardsId = ProductIds.InstantRewards;
        /// <summary>Werbung hebt die Offline Obergrenze von OffCapH auf AdCapH (GatewrightParams).</summary>
        public const string OfflineDoubleId = AdPlacements.OfflineDouble;
        public const string StarterId = ProductIds.StarterPack;
        public const string SupporterId = ProductIds.SupporterPack;

        public string Title;
        public string NoticeText;
        public string RulesText;
        public ShopEntry[] Entries;

        /// <summary>Reihenfolge: Adsfree, Werbebelohnungen sofort, Offline Werbung, Startpaket, Unterstuetzerpaket.</summary>
        public static ShopPageModel Create()
        {
            var m = new ShopPageModel();
            m.Title = GameTexts.ShopPageTitle;
            m.NoticeText = GameTexts.ShopNotice;
            m.RulesText = GameTexts.ShopRulesText;

            var offline = new ShopEntry();
            offline.Id = OfflineDoubleId;
            offline.Kind = ShopEntryKind.RewardedAd;
            offline.Title = GameTexts.ShopOfflineDoubleTitle;
            offline.Body = GameTexts.ShopOfflineDoubleBody;
            offline.StatusText = GameTexts.ShopStatusPlaceholder;
            offline.ButtonText = GameTexts.ShopButtonSoon;
            offline.IsPlaceholder = true;
            offline.Voluntary = true;

            m.Entries = new[]
            {
                Iap(AdsFreeId, GameTexts.ShopAdsFreeTitle, GameTexts.ShopAdsFreeBody),
                Iap(InstantRewardsId, GameTexts.ShopInstantTitle, GameTexts.ShopInstantBody),
                offline,
                Iap(StarterId, GameTexts.ShopStarterTitle, GameTexts.ShopStarterBody),
                Iap(SupporterId, GameTexts.ShopSupporterTitle, GameTexts.ShopSupporterBody),
            };
            return m;
        }

        /// <summary>
        /// Wie Create(), aber Status und Knoepfe kommen aus den Diensten. Ohne bereiten Dienst bleibt der Platzhalter.
        /// Ein Preis erscheint nur, wenn der Dienst einen liefert. Der Werbe Eintrag folgt den Paketen
        /// (AdRewardRules.Mode aus purchases.Entitlements): Sofort abholen, ausgeblendet oder Werbung.
        /// </summary>
        public static ShopPageModel Create(PurchaseController purchases, OfflineAdController offlineAd)
        {
            ShopPageModel m = Create();
            RewardMode mode = AdRewardRules.Mode(purchases != null ? purchases.Entitlements : null);
            foreach (ShopEntry e in m.Entries)
            {
                if (e.Kind == ShopEntryKind.Iap) ApplyPurchase(e, purchases);
                else if (e.Id == OfflineDoubleId) ApplyOfflineAd(e, offlineAd, mode);
            }
            return m;
        }

        static void ApplyPurchase(ShopEntry e, PurchaseController pc)
        {
            if (pc == null || pc.Store == null || !pc.Store.IsReady) return;
            e.IsPlaceholder = false;
            ProductInfo info = pc.Store.GetProduct(e.Id);
            ProductStatus st = info == null ? ProductStatus.Unavailable : info.Status;
            if (pc.Entitlements.Has(e.Id)) st = ProductStatus.Owned;
            else if (pc.BusyId == e.Id) st = ProductStatus.Pending;
            e.PriceText = info != null && st == ProductStatus.Available && !string.IsNullOrEmpty(info.PriceText) ? info.PriceText : null;
            switch (st)
            {
                case ProductStatus.Available:
                    e.State = ShopEntryState.Available;
                    e.StatusText = GameTexts.ShopStatusAvailable;
                    e.ButtonText = GameTexts.ShopButtonBuy;
                    e.ButtonEnabled = pc.CanBuy(e.Id);
                    break;
                case ProductStatus.Owned:
                    e.State = ShopEntryState.Owned;
                    e.StatusText = GameTexts.ShopStatusOwned;
                    e.ButtonText = GameTexts.ShopButtonOwned;
                    break;
                case ProductStatus.Pending:
                    e.State = ShopEntryState.Pending;
                    e.StatusText = GameTexts.ShopStatusPending;
                    e.ButtonText = GameTexts.ShopButtonWait;
                    break;
                default:
                    e.State = ShopEntryState.Unavailable;
                    e.StatusText = GameTexts.ShopStatusUnavailable;
                    e.ButtonText = GameTexts.ShopButtonLocked;
                    break;
            }
        }

        static void ApplyOfflineAd(ShopEntry e, OfflineAdController c, RewardMode mode)
        {
            if (mode == RewardMode.Hidden)
            {
                e.IsPlaceholder = false;
                e.State = ShopEntryState.Unavailable;
                e.StatusText = GameTexts.ShopStatusAdHidden;
                e.ButtonText = GameTexts.ShopButtonLocked;
                e.ButtonVisible = false;
                return;
            }
            if (c == null || !c.ServiceReady) return;
            e.IsPlaceholder = false;
            bool instant = mode == RewardMode.Instant;
            if (c.IsShowing)
            {
                e.State = ShopEntryState.Pending;
                e.StatusText = GameTexts.ShopStatusAdShowing;
                e.ButtonText = GameTexts.ShopButtonWait;
            }
            else if (c.CanShow)
            {
                e.State = ShopEntryState.Available;
                e.StatusText = instant ? GameTexts.ShopStatusInstantReady : GameTexts.ShopStatusAdReady;
                e.ButtonText = instant ? GameTexts.ShopButtonInstant : GameTexts.ShopButtonWatch;
                e.ButtonEnabled = true;
            }
            else
            {
                e.State = ShopEntryState.Unavailable;
                e.StatusText = GameTexts.ShopStatusAdNoOffer;
                e.ButtonText = instant ? GameTexts.ShopButtonInstant : GameTexts.ShopButtonWatch;
            }
        }

        static ShopEntry Iap(string id, string title, string body)
        {
            var e = new ShopEntry();
            e.Id = id;
            e.Kind = ShopEntryKind.Iap;
            e.Title = title;
            e.Body = body;
            e.StatusText = GameTexts.ShopStatusPlaceholder;
            e.ButtonText = GameTexts.ShopButtonSoon;
            e.IsPlaceholder = true;
            return e;
        }
    }

    /// <summary>Alles, was die neue Oberflaeche pro Aktualisierung anzeigt.</summary>
    public sealed class UiShellModel
    {
        public HudModel Hud;
        public double Gold;
        public double IncomePerSecond;
        public string GoldText;
        public string IncomeText;
        public string WaveText;
        public UiBuildingRow[] Rows;
        public EraPageModel Era;
        public WallPageModel Wall;
        public ShopPageModel Shop;
    }

    public static class UiModelBuilder
    {
        public static UiShellModel Build(GameState g, double partialSeconds)
        {
            var m = new UiShellModel();
            m.Hud = ViewModelBuilder.Build(g, partialSeconds);
            m.Gold = g.Gold;
            m.IncomePerSecond = g.IncomePerSecond();
            m.GoldText = m.Hud.GoldText;
            m.IncomeText = m.Hud.IncomeText;
            m.WaveText = m.Hud.WaveText;
            m.Rows = new UiBuildingRow[BuildingIds.Count];
            for (int i = 0; i < BuildingIds.Count; i++)
            {
                m.Rows[i] = UiBuildingRow.Create((BuildingId)i, g.Own[i], g.CostBusiness(i), g.Gold);
            }
            m.Era = EraPageModel.Create(g);
            m.Wall = WallPageModel.Create(g);
            m.Shop = ShopPageModel.Create();
            return m;
        }
    }
}
