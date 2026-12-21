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
            return m;
        }
    }
}
