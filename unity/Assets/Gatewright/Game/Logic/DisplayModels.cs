using System;

namespace Gatewright.Game
{
    public enum DangerBand { Low = 0, Medium = 1, High = 2 }

    /// <summary>Gefahr Anzeige: gruen unter 0,5, gelb bis 0,75, rot darueber.</summary>
    public static class DangerLogic
    {
        public const double MediumFrom = 0.5;
        public const double HighAbove = 0.75;

        public static DangerBand Band(double danger)
        {
            if (double.IsNaN(danger) || danger < MediumFrom) return DangerBand.Low;
            if (danger <= HighAbove) return DangerBand.Medium;
            return DangerBand.High;
        }

        /// <summary>Balkenfuellung 0..1.</summary>
        public static float Fill(double danger)
        {
            if (double.IsNaN(danger) || danger <= 0) return 0f;
            if (danger >= 1) return 1f;
            return (float)danger;
        }
    }

    public static class WaveLogic
    {
        /// <summary>Fortschritt der laufenden Welle 0..1. wt in Sekunden (mit Bruchteil), waveInt Sekunden je Welle.</summary>
        public static float Fraction(double wt, int waveInt)
        {
            if (waveInt <= 0 || double.IsNaN(wt) || wt <= 0) return 0f;
            double f = wt / waveInt;
            if (f >= 1) return 1f;
            return (float)f;
        }

        /// <summary>Verbleibende ganze Sekunden bis zur naechsten Welle (aufgerundet, mindestens 0).</summary>
        public static int SecondsLeft(double wt, int waveInt)
        {
            if (waveInt <= 0) return 0;
            double left = waveInt - (double.IsNaN(wt) ? 0 : wt);
            if (left <= 0) return 0;
            return (int)Math.Ceiling(left);
        }
    }

    public sealed class BusinessRowModel
    {
        public int Index;
        public string Name;
        public string LevelText;
        public string InfoText;
        public string BuyText;
        public bool BuyEnabled;
        public string ManagerText;
        public bool ManagerEnabled;
        public bool ManagerOwned;

        public static BusinessRowModel Create(int index, string name, int level, double cost, double gold,
            bool managerOwned, double managerCost, double incomePerSecond)
        {
            var m = new BusinessRowModel();
            m.Index = index;
            m.Name = name;
            m.LevelText = level <= 0 ? "Noch nicht gekauft" : "Stufe " + level.ToString(System.Globalization.CultureInfo.InvariantCulture);
            m.InfoText = level <= 0 ? "Kosten " + NumberFormat.Format(cost) : "Ertrag " + NumberFormat.Format(incomePerSecond) + "/s";
            m.BuyText = "Kaufen\n" + NumberFormat.Format(cost);
            m.BuyEnabled = gold >= cost;
            m.ManagerOwned = managerOwned;
            if (managerOwned)
            {
                m.ManagerText = "Manager aktiv";
                m.ManagerEnabled = false;
            }
            else
            {
                m.ManagerText = "Manager\n" + NumberFormat.Format(managerCost);
                m.ManagerEnabled = level > 0 && gold >= managerCost;
            }
            return m;
        }
    }

    public sealed class DefenseRowModel
    {
        public int Kind;
        public string Name;
        public string LevelText;
        public string InfoText;
        public string BuyText;
        public bool BuyEnabled;

        public static DefenseRowModel Create(int kind, string name, int level, double cost, double gold, string info)
        {
            var m = new DefenseRowModel();
            m.Kind = kind;
            m.Name = name;
            m.LevelText = "Stufe " + level.ToString(System.Globalization.CultureInfo.InvariantCulture);
            m.InfoText = info;
            m.BuyText = "Ausbauen\n" + NumberFormat.Format(cost);
            m.BuyEnabled = gold >= cost;
            return m;
        }
    }

    public sealed class PrestigeModel
    {
        public string SealText;
        public string GainText;
        public string HintText;
        public bool CanReset;

        public static PrestigeModel Create(double seals, int gainAtReset, bool canPrestige, bool bossDone, bool businessesOk, int targetEraNumber)
        {
            var m = new PrestigeModel();
            m.SealText = "Siegel " + NumberFormat.Format(seals);
            m.GainText = "Gewinn bei Reset: +" + NumberFormat.Format(gainAtReset);
            m.CanReset = canPrestige;
            if (canPrestige)
            {
                m.HintText = "Bereit. Der Reset startet einen neuen Lauf.";
            }
            else
            {
                m.HintText = "Boss der Ära " + targetEraNumber.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + (bossDone ? "besiegt" : "offen")
                    + "\nMindeststufen der Betriebe: " + (businessesOk ? "erreicht" : "offen");
            }
            return m;
        }
    }

    public sealed class WelcomeModel
    {
        public string Title;
        public string Body;

        /// <summary>Soll das Fenster gezeigt werden? Erst ab einer Minute Abwesenheit oder bei zurueckgestellter Uhr.</summary>
        public static bool ShouldShow(double hoursReal, bool clockWentBackwards)
        {
            if (clockWentBackwards) return true;
            if (double.IsNaN(hoursReal)) return false;
            return hoursReal * 3600.0 >= 60.0;
        }

        public static WelcomeModel Create(double hoursReal, double hoursCredited, double gold, int waves, bool capped, bool clockWentBackwards, double capHours)
        {
            var m = new WelcomeModel();
            m.Title = "Willkommen zurück";
            var s = new System.Text.StringBuilder();
            if (clockWentBackwards)
            {
                s.Append("Die Uhr wurde zurückgestellt. Es wird keine Offline Zeit angerechnet.");
            }
            else
            {
                s.Append("Abwesend: ").Append(NumberFormat.Hours(hoursReal)).Append('\n');
                s.Append("Angerechnet: ").Append(NumberFormat.Hours(hoursCredited)).Append('\n');
                s.Append("Gold: +").Append(NumberFormat.Format(gold)).Append('\n');
                s.Append("Wellen: +").Append(NumberFormat.Whole(waves));
                if (capped)
                {
                    s.Append("\n\nMaximum erreicht: Mehr als ").Append(NumberFormat.Hours(capHours)).Append(" werden nicht angerechnet.");
                }
            }
            m.Body = s.ToString();
            return m;
        }
    }
}
