namespace Gatewright.Game
{
    /// <summary>Texte des Onboardings. Deutsch, knapp, keine Gedankenstriche, keine Bindestriche.</summary>
    public static partial class GameTexts
    {
        public const string OnboardingOk = "Verstanden";
        public const string OnboardingSkip = "Überspringen";

        public static string OnboardingText(OnboardingStep s)
        {
            switch (s)
            {
                case OnboardingStep.TapFarm:
                    return "Tippe auf den " + BusinessNames[OnboardingConfig.FirstBusiness] + ".";
                case OnboardingStep.BuyLevel:
                    return "Kaufe eine Stufe. Jede Stufe bringt mehr Gold.";
                case OnboardingStep.NewBusiness:
                    return "Neuer Betrieb verfügbar: " + BusinessNames[OnboardingConfig.NextBusiness] + ". Er bringt deutlich mehr Gold.";
                case OnboardingStep.WaveSoon:
                    return "Gleich greift eine Welle an. Im Tab Mauer siehst du die Gefahr und baust die Verteidigung aus.";
                case OnboardingStep.Manager:
                    return "Du kannst einen Manager anstellen. Manager arbeiten auch offline weiter.";
                case OnboardingStep.EraReset:
                    return "Ein Ära Reset ist möglich. Im Tab Ära tauschst du den Lauf gegen Siegel, die dein Einkommen dauerhaft erhöhen.";
            }
            return "";
        }
    }
}
