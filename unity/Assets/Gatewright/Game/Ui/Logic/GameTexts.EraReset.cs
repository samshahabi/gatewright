namespace Gatewright.Game
{
    /// <summary>Texte fuer Bestaetigung und Uebergang des Ära Resets.</summary>
    public static partial class GameTexts
    {
        public const string EraConfirmTitle = "Neue Ära beginnen?";

        public static string EraConfirmGain(int gain)
        {
            return "Gewinn: +" + NumberFormat.Format(gain < 0 ? 0 : gain) + " Siegel";
        }

        public static string EraConfirmSeals(double before, double after)
        {
            return "Siegel: " + NumberFormat.Format(before) + " auf " + NumberFormat.Format(after);
        }

        /// <summary>Faktor wie im Kern (GameState.Gm), als "x1,5".</summary>
        public static string IncomeFactor(double factor)
        {
            return "x" + NumberFormat.Format(factor);
        }

        public static string EraConfirmBonus(double before, double after)
        {
            return "Dauerhafter Bonus: Einkommen " + IncomeFactor(before) + " auf " + IncomeFactor(after);
        }

        public static string EraCardTitle(int eraNumber)
        {
            return "Ära " + NumberFormat.Whole(eraNumber) + " beginnt";
        }

        public static string EraCardBody(int gain, double bonusAfter)
        {
            return "+" + NumberFormat.Format(gain < 0 ? 0 : gain) + " Siegel\nEinkommen dauerhaft " + IncomeFactor(bonusAfter);
        }
    }
}
