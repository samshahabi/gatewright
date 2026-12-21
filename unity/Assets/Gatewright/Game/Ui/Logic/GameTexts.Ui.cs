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

        public const string WallHpLabel = "Lebenspunkte der Mauer";
        public const string WallDangerLabel = "Gefahr der nächsten Welle";
        public const string WallEffectGuard = "Senkt den Schaden an der Mauer";

        // Shop: alles Platzhalter, keine Preise, keine echten Käufe.
        public const string ShopNotice = "Platzhalter. Hier gibt es noch nichts zu kaufen.";
        public const string ShopAdsFreeTitle = "Adsfree";
        public const string ShopAdsFreeBody = "Platzhalter: einmaliger Kauf. Keine Pflichtwerbung, Werbeknöpfe ausgeblendet.";
        public const string ShopInstantTitle = "Werbebelohnungen sofort";
        public const string ShopInstantBody = "Platzhalter: einmaliger Kauf. Werbe Belohnungen per Klick, ohne Werbung.";
        public const string ShopOfflineDoubleTitle = "Offline Zeit verdoppeln";
        public const string ShopOfflineDoubleBody = "Platzhalter: offline doppelt so lange sammeln. Werbung ansehen, freiwillig.";
        public const string ShopStarterTitle = "Startpaket";
        public const string ShopStarterBody = "Platzhalter: einmaliges Paket für den Anfang. Inhalt und Preis folgen.";
        public const string ShopSupporterTitle = "Unterstützerpaket";
        public const string ShopSupporterBody = "Platzhalter: unterstützt die Entwicklung. Inhalt und Preis folgen.";
        public const string ShopStatusPlaceholder = "Noch nicht verfügbar";
        public const string ShopButtonSoon = "Bald";
        public const string ShopRulesText = "Werbung mit Belohnung ist freiwillig und gibt nie Premium Währung. Pflichtwerbung nur selten in Pausen.";

        public static string WallHpValue(double now, double max)
        {
            return NumberFormat.Format(now) + " von " + NumberFormat.Format(max);
        }

        public static string WallDangerValue(double danger)
        {
            return NumberFormat.Percent(danger) + (danger >= 1.0 ? ", Mauer fällt" : "");
        }

        /// <summary>Zusaetzliche Zeile im Mauer Tab: Gefahr der naechsten Welle mit Vorschaden, ab 100 Prozent klare Warnung.</summary>
        public static string WallLoadValue(double load)
        {
            return "Mit Vorschaden " + NumberFormat.Percent(load) + (load >= 1.0 ? ", " + WallLoadFallsWarning : "");
        }

        public const string WallLoadFallsWarning = "Mauer fällt in der nächsten Welle";

        public static string WallDangerAfter(double danger)
        {
            return "Gefahr danach " + NumberFormat.Percent(danger);
        }

        public static string WallWave(int waveNumber, bool boss)
        {
            return "Welle " + NumberFormat.Whole(waveNumber) + (boss ? ", Boss" : "");
        }

        public static string WallEffectHp(double now, double after)
        {
            return "Lebenspunkte " + NumberFormat.Format(now) + " > " + NumberFormat.Format(after);
        }

        public static string WallEffectDps(double now, double after)
        {
            return "Schaden " + NumberFormat.Format(now) + "/s > " + NumberFormat.Format(after) + "/s";
        }

        public static string WallFalls(int total, int inRow, int retreatAfter)
        {
            return "Mauerfälle " + NumberFormat.Whole(total) + ", in Folge " + NumberFormat.Whole(inRow) + " von " + NumberFormat.Whole(retreatAfter);
        }

        public static string WallRetreatRule(int retreatAfter, int retreatWaves)
        {
            return "Nach " + NumberFormat.Whole(retreatAfter) + " Mauerfällen in Folge geht es " + NumberFormat.Whole(retreatWaves) + " Wellen zurück.";
        }

        public static string WallRetreatWarning(int retreatWaves)
        {
            return "Achtung: Noch ein Mauerfall, dann geht es " + NumberFormat.Whole(retreatWaves) + " Wellen zurück.";
        }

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
