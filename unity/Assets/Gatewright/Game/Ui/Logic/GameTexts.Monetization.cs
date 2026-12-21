namespace Gatewright.Game
{
    /// <summary>Texte fuer Shop Status mit angebundenem Dienst. Keine Preise, keine Ziffern, keine Striche.</summary>
    public static partial class GameTexts
    {
        public const string ShopStatusAvailable = "Verfügbar";
        public const string ShopStatusOwned = "Gekauft";
        public const string ShopStatusUnavailable = "Nicht verfügbar";
        public const string ShopStatusPending = "Kauf läuft";
        public const string ShopStatusAdReady = "Bereit";
        public const string ShopStatusAdShowing = "Werbung läuft";
        public const string ShopStatusAdNoOffer = "Nur nach langer Abwesenheit";
        public const string ShopButtonBuy = "Kaufen";
        public const string ShopButtonOwned = "Gekauft";
        public const string ShopButtonWatch = "Ansehen";
        public const string ShopButtonWait = "Warten";
        public const string ShopButtonLocked = "Gesperrt";
        /// <summary>Knopf mit Paket "Werbebelohnungen sofort": Belohnung ohne Werbung.</summary>
        public const string ShopButtonInstant = "Sofort abholen";
        public const string ShopStatusInstantReady = "Ohne Werbung";
        /// <summary>Nur Adsfree: Werbeknoepfe ausgeblendet.</summary>
        public const string ShopStatusAdHidden = "Mit Adsfree ausgeblendet";

        public const string WelcomeAdLongerInstant = "Länger sammeln, sofort abholen";

        /// <summary>Knopf Gold gegen Werbung im Willkommen Fenster.</summary>
        public static string WelcomeGoldAd(double gold) { return "+" + NumberFormat.Format(gold) + " Gold, Werbung ansehen"; }
        public static string WelcomeGoldInstant(double gold) { return "+" + NumberFormat.Format(gold) + " Gold, sofort abholen"; }
    }
}
