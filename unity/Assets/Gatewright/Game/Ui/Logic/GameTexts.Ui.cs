namespace Gatewright.Game
{
    /// <summary>Texte des neuen Oberflaechen Geruests. Deutsch, keine Gedankenstriche, keine Bindestriche.</summary>
    public static partial class GameTexts
    {
        public static readonly string[] TabLabels = { "Dorf", "Mauer", "Ära", "Shop" };

        public static string TabLabel(int index)
        {
            if (index < 0 || index >= TabLabels.Length) return "";
            return TabLabels[index];
        }

        public const string BuyLabel = "Kaufen";
        public const string SheetUpgrade = "Ausbauen";
        public const string SheetHireManager = "Manager anstellen";
        public const string SheetManagerActive = "Manager aktiv";
        public const string SheetCurrent = "Jetzt";
        public const string SheetNext = "Nächste Stufe";
        public const string SheetIncome = "Einkommen";
        public const string SheetClose = "Schließen";
        public const string ConfirmCancel = "Abbrechen";
        public const string ConfirmGo = "Beginnen";
        public const string NotBuiltYet = "Noch nicht gebaut";

        public const string WallPageTitle = "Mauer";
        public const string ShopPageTitle = "Shop";
        public const string PagePlaceholder = "Kommt bald.";

        public const string EraPageTitle = "Ära";
        public const string EraSealLabel = "Siegel";
        public const string EraKeepTitle = "Bleibt";
        public const string EraKeepBody = "Siegel und ihr dauerhafter Einkommensbonus";
        public const string EraResetTitle = "Wird zurückgesetzt";
        public const string EraResetBody = "Gold, Betriebe, Manager, Verteidigung und Wellen";

        public static string LevelText(int level)
        {
            return "Stufe " + NumberFormat.Whole(level);
        }

        public static string IncomePerSecond(double income)
        {
            return "+" + NumberFormat.Format(income) + "/s";
        }

        public static string EraBegin(int eraNumber)
        {
            return "Ära " + NumberFormat.Whole(eraNumber) + " beginnen";
        }
    }
}
