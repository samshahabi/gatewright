namespace Gatewright.Game
{
    /// <summary>Alle Anzeigetexte an einer Stelle (Deutsch, keine Gedankenstriche).</summary>
    public static partial class GameTexts
    {
        public static readonly string[] BusinessNames = { "Bauernhof", "Steinbruch", "Schmiede", "Markthalle", "Burgfried" };
        public static readonly string[] DefenseNames = { "Mauer", "Türme", "Garde" };

        public static string Help(int waveSeconds, double goldKeptPercent)
        {
            return "Betriebe erzeugen Gold, jede Stufe erhöht das Einkommen. "
                + "Ein Manager lässt einen Betrieb auch offline weiterarbeiten. "
                + "Die Verteidigung schützt die Mauer: Die Mauer hält mehr aus, Türme machen Schaden, die Garde senkt den Schaden an der Mauer. "
                + "Alle " + NumberFormat.Whole(waveSeconds) + " Sekunden greift eine Welle an, die Gefahr zeigt, wie knapp es wird. "
                + "Fällt die Mauer, sinkt dein Einkommen kurz, aber du verlierst nie mehr als " + NumberFormat.Whole(goldKeptPercent) + " Prozent deines Goldes. "
                + "Der Ära Reset setzt den Lauf zurück und gibt Siegel, die dein Einkommen dauerhaft erhöhen.";
        }

        public static string WallFallBanner(double goldLossCapPercent)
        {
            return "Die Mauer ist gefallen\nDu verlierst nie mehr als " + NumberFormat.Whole(goldLossCapPercent) + "% deines Goldes.";
        }

        public static string PrestigeConfirmBody(int expectedGain)
        {
            return "Gold, Betriebe, Verteidigung und Wellen starten neu.\n"
                + "Du erhältst etwa " + NumberFormat.Format(expectedGain) + " Siegel. Siegel bleiben dauerhaft erhalten.";
        }

        /// <summary>Zwei kurze Saetze fuer das Prestige Panel.</summary>
        public static string PrestigeExplain()
        {
            return "Ein Ära Reset startet einen neuen Lauf und bringt Siegel, die dein Einkommen dauerhaft erhöhen. "
                + "Du behältst die Siegel, alles andere startet neu.";
        }

        /// <summary>Ära = Lauf zwischen zwei Resets (EraLogic.EraNumber).</summary>
        public static string EraLabel(int eraNumber)
        {
            return "Ära " + NumberFormat.Whole(eraNumber);
        }

        /// <summary>Abschnitt = Wellenblock mit Boss (EraLogic.StageNumber).</summary>
        public static string StageLabel(int stageNumber)
        {
            return "Abschnitt " + NumberFormat.Whole(stageNumber);
        }

        public static string BossOfStage(int stageNumber)
        {
            return "Boss von Abschnitt " + NumberFormat.Whole(stageNumber);
        }

        public static string PrestigeDoneBanner(int gain)
        {
            return "Ära Reset abgeschlossen\n+" + NumberFormat.Format(gain) + " Siegel";
        }
    }
}
