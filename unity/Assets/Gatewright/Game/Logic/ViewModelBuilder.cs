using System;
using Gatewright.Core;

namespace Gatewright.Game
{
    /// <summary>Alles, was die Oberflaeche in einem Frame anzeigt. Reine Daten, kein UnityEngine.</summary>
    public sealed class HudModel
    {
        public string GoldText;
        public string IncomeText;

        public string WaveText;
        /// <summary>Ära (Lauf) und Abschnitt, z. B. "Ära 1, Abschnitt 3, Boss". Siehe EraLogic.</summary>
        public string EraText;
        /// <summary>Nur der Abschnitt (Wellenblock mit Boss), z. B. "Abschnitt 3".</summary>
        public string StageText;
        public string WaveTimeText;
        public float WaveFill;
        public bool IsBoss;

        public double DangerValue;
        public float DangerFill;
        public DangerBand DangerBand;
        public string DangerText;

        public string WallText;
        public string FallsText;
        public int Falls;

        public BusinessRowModel[] Businesses;
        public DefenseRowModel[] Defense;
        public PrestigeModel Prestige;

        /// <summary>Kurzer naechster Schritt (leer, wenn keiner).</summary>
        public string HintText = "";
    }

    /// <summary>Tutorial light: nennt den naechsten sinnvollen Schritt. Liest nur den GameState.</summary>
    public static class NextStepHint
    {
        public static string Get(GameState g)
        {
            if (g == null) return "";
            if (g.Own[0] <= 0) return "Kaufe deinen ersten Betrieb, den Bauernhof.";
            if (g.Own[1] <= 0 && g.Gold >= g.CostBusiness(1)) return "Kaufe den Steinbruch. Er bringt deutlich mehr Gold.";
            bool anyMgr = false;
            for (int i = 0; i < 5; i++) if (g.Mgr[i]) { anyMgr = true; break; }
            if (!anyMgr)
            {
                for (int i = 0; i < 5; i++)
                    if (g.Own[i] > 0 && g.Gold >= g.CostManager(i)) return "Kaufe einen Manager. Er arbeitet auch offline.";
            }
            if (g.Lw + g.Lt + g.Lg == 0 && g.DangerNextWave() > 0.5) return "Die nächste Welle wird gefährlich. Baue die Verteidigung aus.";
            if (g.CanPrestige()) return "Ein Ära Reset ist möglich. Er bringt dauerhaft Siegel.";
            return "";
        }
    }

    /// <summary>Baut das HudModel aus dem GameState. Liest nur, aendert nichts. Kein UnityEngine.</summary>
    public static class ViewModelBuilder
    {
        /// <summary>
        /// Tage seit Laufstart fuer Gain(days). Der Kern kennt keinen Kalender Zeitstempel des Laufstarts,
        /// daher wird die Spielzeit T (Sekunden aktiv getickt, ohne Offline) durch 24h geteilt.
        /// Das ist eine Untergrenze der echten Tage. Eine Stelle, damit sie leicht ersetzbar ist.
        /// </summary>
        public static double RunDays(GameState g)
        {
            if (g == null || double.IsNaN(g.T) || g.T <= 0) return 0;
            return g.T / 86400.0;
        }

        public static HudModel Build(GameState g, double partialSeconds)
        {
            var m = new HudModel();
            double part = double.IsNaN(partialSeconds) || partialSeconds < 0 ? 0 : (partialSeconds > 1 ? 1 : partialSeconds);
            int waveInt = g.P.WaveInt;

            m.GoldText = NumberFormat.Format(g.Gold);
            m.IncomeText = "+" + NumberFormat.Format(g.IncomePerSecond()) + "/s";

            double wt = g.Wt + part;
            m.WaveText = "Welle " + NumberFormat.Whole(g.Wave + 1);
            m.IsBoss = g.Boss(g.Wave);
            m.StageText = GameTexts.StageLabel(EraLogic.StageNumber(g)) + (m.IsBoss ? ", Boss" : "");
            m.EraText = GameTexts.EraLabel(EraLogic.EraNumber(g)) + ", " + m.StageText;
            m.WaveFill = WaveLogic.Fraction(wt, waveInt);
            m.WaveTimeText = "Nächste Welle in " + NumberFormat.Whole(WaveLogic.SecondsLeft(wt, waveInt)) + " s";

            m.DangerValue = g.DangerNextWave();
            m.DangerFill = DangerLogic.Fill(m.DangerValue);
            m.DangerBand = DangerLogic.Band(m.DangerValue);
            m.DangerText = "Gefahr der nächsten Welle " + NumberFormat.Percent(m.DangerValue)
                + (m.DangerValue >= 1.0 ? " (Mauer fällt)" : "");

            m.WallText = "Mauer HP " + NumberFormat.Format(g.WallHpCurrent()) + "/" + NumberFormat.Format(g.WallHpNow());
            m.Falls = g.Falls;
            m.FallsText = "Mauerfälle " + NumberFormat.Whole(g.Falls);

            m.Businesses = new BusinessRowModel[5];
            for (int i = 0; i < 5; i++)
            {
                double perSec = g.Rate(i) * g.Gm();
                m.Businesses[i] = BusinessRowModel.Create(i, GameTexts.BusinessNames[i], g.Own[i], g.CostBusiness(i), g.Gold,
                    g.Mgr[i], g.CostManager(i), perSec);
            }

            m.Defense = new DefenseRowModel[3];
            m.Defense[0] = DefenseRowModel.Create(0, GameTexts.DefenseNames[0], g.Lw, g.CostDefense(DefenseKind.Wall), g.Gold,
                "Lebenspunkte " + NumberFormat.Format(g.WallHpNow()));
            m.Defense[1] = DefenseRowModel.Create(1, GameTexts.DefenseNames[1], g.Lt, g.CostDefense(DefenseKind.Turret), g.Gold,
                "Schaden " + NumberFormat.Format(g.Dps()) + "/s");
            m.Defense[2] = DefenseRowModel.Create(2, GameTexts.DefenseNames[2], g.Lg, g.CostDefense(DefenseKind.Guard), g.Gold,
                "Senkt den Schaden an der Mauer");

            m.HintText = NextStepHint.Get(g);
            int gain = g.Gain(RunDays(g));
            m.Prestige = PrestigeModel.Create(g.Meta, gain, g.CanPrestige(), g.BossDone >= g.TargetEra(), g.BizOk(), EraLogic.TargetStageNumber(g));
            return m;
        }
    }
}
