using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Gatewright.Game
{
    /// <summary>
    /// Parameter der Werbung (Entwurf, konservativ, spaeter ScriptableObject). Balance Werte der Gold Belohnung liegen in
    /// GatewrightParams (AdGoldMinutes, AdGoldMinAwayH), weil der Kern sie rechnet.
    /// </summary>
    public sealed class MonetizationParams
    {
        /// <summary>So viele Sitzungen muessen vorbei sein, bevor die erste Pflichtwerbung kommen darf (2 = fruehestens in Sitzung 3).</summary>
        public int InterstitialMinSessionsBeforeFirst = 2;
        /// <summary>Mindestabstand zwischen zwei Pflichtwerbungen in Sekunden (echte Uhr, ueber Sitzungen hinweg).</summary>
        public double InterstitialMinSecondsBetween = 300;
        /// <summary>So lange muss in der laufenden Sitzung gespielt worden sein (Sekunden im Vordergrund).</summary>
        public double InterstitialMinPlaySecondsInSession = 180;
        /// <summary>Hoechstens so viele Pflichtwerbungen pro Sitzung.</summary>
        public int InterstitialMaxPerSession = 3;
        /// <summary>Abstand nach einer freiwilligen Werbung in Sekunden.</summary>
        public double InterstitialMinSecondsAfterRewarded = 120;
        /// <summary>Tab Wechsel zu Shop oder Aera als Pause zulassen (Standard aus).</summary>
        public bool InterstitialOnTabSwitch = false;
        /// <summary>Rueckkehr nach mindestens so vielen Sekunden im Hintergrund beginnt eine neue Sitzung.</summary>
        public double SessionGapSeconds = 1800;

        public MonetizationParams Clone() { return (MonetizationParams)MemberwiseClone(); }
    }

    /// <summary>Natuerliche Pausen, an denen Pflichtwerbung abgefragt wird. Nie mitten in einer Aktion.</summary>
    public enum AdBreak
    {
        /// <summary>Willkommen Fenster mit "Einsammeln" geschlossen.</summary>
        WelcomeClosed = 0,
        /// <summary>Uebergangskarte "Aera N beginnt" ist ganz ausgeblendet.</summary>
        EraTransitionDone = 1,
        /// <summary>Tab Wechsel zum Shop (nur mit InterstitialOnTabSwitch).</summary>
        TabShop = 2,
        /// <summary>Tab Wechsel zur Aera (nur mit InterstitialOnTabSwitch).</summary>
        TabEra = 3,
    }

    /// <summary>Was gerade auf dem Bildschirm passiert. Jedes true sperrt die Pflichtwerbung.</summary>
    public struct AdBreakContext
    {
        /// <summary>Hinweisblase des Onboardings sichtbar.</summary>
        public bool OnboardingHint;
        /// <summary>Kauf oder Wiederherstellen laeuft.</summary>
        public bool PurchaseBusy;
        /// <summary>Ein Dialog oder Fenster ist offen (Willkommen, Einstellungen, Aera Dialog, Gebaeudekarte).</summary>
        public bool DialogOpen;
        /// <summary>Uebergangskarte des Aera Resets sichtbar.</summary>
        public bool TransitionCard;
        /// <summary>Eine Werbung laeuft (freiwillig oder Pflicht).</summary>
        public bool AdShowing;

        public bool AnyBusy { get { return OnboardingHint || PurchaseBusy || DialogOpen || TransitionCard || AdShowing; } }
    }

    public enum InterstitialDecision
    {
        Show = 0,
        /// <summary>Paket adsfree gekauft.</summary>
        AdsFree = 1,
        /// <summary>Ereignis ist keine zugelassene Pause (Tab Wechsel ohne Parameter).</summary>
        NotABreak = 2,
        /// <summary>Erste Sitzungen (InterstitialMinSessionsBeforeFirst).</summary>
        EarlySession = 3,
        /// <summary>In dieser Sitzung noch zu kurz gespielt.</summary>
        TooEarlyInSession = 4,
        /// <summary>InterstitialMaxPerSession erreicht.</summary>
        SessionCap = 5,
        /// <summary>Letzte Pflichtwerbung zu kurz her.</summary>
        TooSoon = 6,
        /// <summary>Freiwillige Werbung zu kurz her.</summary>
        AfterRewarded = 7,
        /// <summary>Onboarding, Kauf, Dialog, Uebergang oder Werbung aktiv.</summary>
        Busy = 8,
        /// <summary>Uhr wurde zurueckgestellt: Intervall beginnt neu.</summary>
        ClockBack = 9,
        /// <summary>Dienst nicht bereit.</summary>
        NotReady = 10,
    }

    /// <summary>
    /// Wann Pflichtwerbung kommen darf (unity frei, Zeit als Parameter in Unix Sekunden). Regeln:
    /// nicht in den ersten Sitzungen, erst nach Spielzeit in der Sitzung, Mindestabstand, Obergrenze je Sitzung,
    /// Abstand nach freiwilliger Werbung, nur an natuerlichen Pausen, nie mit adsfree, nie waehrend Onboarding Hinweis,
    /// Kauf, Dialog, Uebergangskarte oder Werbung. Uhr zurueck: nichts zeigen, Intervall startet neu.
    /// Sitzungszaehler und letzte Pflichtwerbung bleiben ueber Neustarts erhalten (ads_state.json, Serialize).
    /// </summary>
    public sealed class InterstitialPolicy
    {
        public const string FileName = "ads_state.json";
        const string TmpName = "ads_state.json.tmp";
        public const int CurrentVersion = 1;

        readonly MonetizationParams p;

        /// <summary>Begonnene Sitzungen insgesamt (persistent). Die laufende ist die Nummer Sessions.</summary>
        public int Sessions { get; private set; }
        /// <summary>Unix Sekunden der letzten gezeigten Pflichtwerbung (persistent), 0 = nie.</summary>
        public double LastInterstitialSec { get; private set; }
        /// <summary>Unix Sekunden der letzten freiwilligen Werbung (nur diese Laufzeit), 0 = nie.</summary>
        public double LastRewardedSec { get; private set; }
        public double PlaySecondsInSession { get; private set; }
        public int ShownThisSession { get; private set; }

        public InterstitialPolicy(MonetizationParams p = null)
        {
            this.p = p ?? new MonetizationParams();
        }

        public MonetizationParams Params { get { return p; } }

        /// <summary>App Start oder Rueckkehr nach langer Pause: neue Sitzung.</summary>
        public void StartSession()
        {
            if (Sessions < int.MaxValue) Sessions++;
            PlaySecondsInSession = 0;
            ShownThisSession = 0;
        }

        /// <summary>Rueckkehr aus dem Hintergrund. true, wenn dadurch eine neue Sitzung beginnt.</summary>
        public bool OnReturn(double awaySeconds)
        {
            if (double.IsNaN(awaySeconds) || awaySeconds < p.SessionGapSeconds) return false;
            StartSession();
            return true;
        }

        /// <summary>Pro Frame mit der echten Zeit im Vordergrund.</summary>
        public void AddPlaySeconds(double dt)
        {
            if (dt > 0 && !double.IsNaN(dt) && !double.IsInfinity(dt)) PlaySecondsInSession += dt;
        }

        /// <summary>Freiwillige Werbung wurde gezeigt (nicht bei instant_rewards, da gibt es keine Werbung).</summary>
        public void NoteRewarded(double nowSec)
        {
            if (!double.IsNaN(nowSec)) LastRewardedSec = nowSec;
        }

        /// <summary>Pflichtwerbung wurde gezeigt.</summary>
        public void NoteShown(double nowSec)
        {
            if (!double.IsNaN(nowSec)) LastInterstitialSec = nowSec;
            ShownThisSession++;
        }

        public static bool IsNaturalBreak(AdBreak b, MonetizationParams p)
        {
            switch (b)
            {
                case AdBreak.WelcomeClosed:
                case AdBreak.EraTransitionDone:
                    return true;
                case AdBreak.TabShop:
                case AdBreak.TabEra:
                    return p != null && p.InterstitialOnTabSwitch;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Entscheidung fuer diese Pause. Aendert den Zustand nur bei zurueckgestellter Uhr (Zeitpunkte werden auf jetzt
        /// gesetzt, damit das Intervall neu beginnt und nicht fuer immer sperrt).
        /// </summary>
        public InterstitialDecision Decide(AdBreak b, AdBreakContext ctx, bool adsFree, double nowSec)
        {
            if (adsFree) return InterstitialDecision.AdsFree;
            if (!IsNaturalBreak(b, p)) return InterstitialDecision.NotABreak;
            if (ctx.AnyBusy) return InterstitialDecision.Busy;
            if (double.IsNaN(nowSec) || double.IsInfinity(nowSec)) return InterstitialDecision.ClockBack;
            if (nowSec < LastInterstitialSec || nowSec < LastRewardedSec)
            {
                if (nowSec < LastInterstitialSec) LastInterstitialSec = nowSec;
                if (nowSec < LastRewardedSec) LastRewardedSec = nowSec;
                return InterstitialDecision.ClockBack;
            }
            if (Sessions <= p.InterstitialMinSessionsBeforeFirst) return InterstitialDecision.EarlySession;
            if (PlaySecondsInSession < p.InterstitialMinPlaySecondsInSession) return InterstitialDecision.TooEarlyInSession;
            if (ShownThisSession >= p.InterstitialMaxPerSession) return InterstitialDecision.SessionCap;
            if (LastInterstitialSec > 0 && nowSec - LastInterstitialSec < p.InterstitialMinSecondsBetween) return InterstitialDecision.TooSoon;
            if (LastRewardedSec > 0 && nowSec - LastRewardedSec < p.InterstitialMinSecondsAfterRewarded) return InterstitialDecision.AfterRewarded;
            return InterstitialDecision.Show;
        }

        // ------------------------------------------------------------------ Speichern

        /// <summary>{"Version":1,"Sessions":3,"LastInterstitial":1766300000}</summary>
        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("{\"Version\":").Append(CurrentVersion);
            sb.Append(",\"Sessions\":").Append(Sessions.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"LastInterstitial\":").Append(LastInterstitialSec.ToString("R", CultureInfo.InvariantCulture));
            sb.Append('}');
            return sb.ToString();
        }

        /// <summary>Liest Sessions und LastInterstitial. Fehlende Felder bleiben 0. Defekt: false, Zustand unveraendert.</summary>
        public bool TryLoad(string json)
        {
            if (string.IsNullOrEmpty(json) || !json.TrimStart().StartsWith("{", StringComparison.Ordinal)) return false;
            double sessions, last;
            bool hasS = TryNumber(json, "Sessions", out sessions);
            bool hasL = TryNumber(json, "LastInterstitial", out last);
            if (hasS && sessions >= 0 && sessions <= int.MaxValue) Sessions = (int)sessions;
            if (hasL && last >= 0 && !double.IsInfinity(last)) LastInterstitialSec = last;
            return true;
        }

        static bool TryNumber(string json, string key, out double v)
        {
            v = 0;
            int k = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (k < 0) return false;
            int c = json.IndexOf(':', k);
            if (c < 0) return false;
            int a = c + 1;
            while (a < json.Length && char.IsWhiteSpace(json[a])) a++;
            int b = a;
            while (b < json.Length && (char.IsDigit(json[b]) || json[b] == '.' || json[b] == '-' || json[b] == '+' || json[b] == 'e' || json[b] == 'E')) b++;
            return b > a && double.TryParse(json.Substring(a, b - a), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !double.IsNaN(v);
        }

        /// <summary>Liest dir/ads_state.json. Fehlt oder defekt: Startwerte (0 Sitzungen), wirft nicht.</summary>
        public static InterstitialPolicy Load(string dir, MonetizationParams p)
        {
            var pol = new InterstitialPolicy(p);
            try
            {
                if (string.IsNullOrEmpty(dir)) return pol;
                string path = Path.Combine(dir, FileName);
                if (File.Exists(path)) pol.TryLoad(File.ReadAllText(path, new UTF8Encoding(false)));
            }
            catch (Exception) { }
            return pol;
        }

        /// <summary>Atomar ueber eine Temp Datei. false bei Fehler, wirft nicht.</summary>
        public bool Save(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return false;
            try
            {
                Directory.CreateDirectory(dir);
                string main = Path.Combine(dir, FileName), tmp = Path.Combine(dir, TmpName);
                File.WriteAllText(tmp, Serialize(), new UTF8Encoding(false));
                if (File.Exists(main)) File.Delete(main);
                File.Move(tmp, main);
                return true;
            }
            catch (Exception) { return false; }
        }
    }

    /// <summary>
    /// Verbindet InterstitialPolicy, Dienst und Pakete. Zaehlt eine Pflichtwerbung nur, wenn sie zu sehen war
    /// (nicht bei Failed), und speichert dann den Zustand (persist).
    /// </summary>
    public sealed class InterstitialController
    {
        readonly IInterstitialAds ads;
        readonly InterstitialPolicy policy;
        readonly Func<Entitlements> entitlements;
        readonly Action<InterstitialPolicy> persist;
        bool showing;

        public InterstitialController(IInterstitialAds ads, InterstitialPolicy policy, Func<Entitlements> entitlements, Action<InterstitialPolicy> persist)
        {
            this.ads = ads ?? new NullInterstitialAds();
            this.policy = policy ?? new InterstitialPolicy();
            this.entitlements = entitlements;
            this.persist = persist;
        }

        public InterstitialPolicy Policy { get { return policy; } }
        public bool IsShowing { get { return showing; } }

        public InterstitialDecision Check(AdBreak b, AdBreakContext ctx, double nowSec)
        {
            if (showing) ctx.AdShowing = true;
            bool adsFree = !AdRewardRules.InterstitialsAllowed(entitlements != null ? entitlements() : null);
            InterstitialDecision d = policy.Decide(b, ctx, adsFree, nowSec);
            if (d == InterstitialDecision.Show && !ads.IsReady(AdPlacements.InterstitialBreak)) return InterstitialDecision.NotReady;
            return d;
        }

        /// <summary>An einer Pause abfragen und gegebenenfalls zeigen. true, wenn Show gerufen wurde (onDone kommt dann genau einmal).</summary>
        public bool TryShow(AdBreak b, AdBreakContext ctx, double nowSec, Action<AdResult> onDone)
        {
            if (Check(b, ctx, nowSec) != InterstitialDecision.Show) return false;
            showing = true;
            bool done = false;
            ads.Show(AdPlacements.InterstitialBreak, delegate (AdResult r)
            {
                if (done) return;
                done = true;
                showing = false;
                if (r != AdResult.Failed)
                {
                    policy.NoteShown(nowSec);
                    if (persist != null) persist(policy);
                }
                if (onDone != null) onDone(r);
            });
            return true;
        }
    }
}
