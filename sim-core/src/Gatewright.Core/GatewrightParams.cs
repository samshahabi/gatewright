using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Gatewright.Core
{
    /// <summary>Era parameter set (later ScriptableObject). Port of ERA_SETS in wall_sim_v2b.py.</summary>
    public sealed class EraParams
    {
        public double Stufe = 2.0, Slope = 0.04, Z0 = 1.0, BossHp = 3.0;
        public static EraParams A => new() { Stufe = 1.9, Slope = 0.05 };
        public static EraParams B => new() { Stufe = 2.0, Slope = 0.04 };
        public static EraParams C => new() { Stufe = 2.1, Slope = 0.03 };
    }

    /// <summary>Balance parameters (later ScriptableObject). Port of P0, ALL VALUES DRAFT.</summary>
    public sealed class GatewrightParams
    {
        public double OfflineEff = 0.4, PrestigeS = 1.0, MetaBonus = 0.05, E0 = 1e7;
        public int WaveInt = 60, EraLen = 10;
        public double OffCapH = 4, AdCapH = 8, OffWeight = 0.25;
        public int E0Era = 6, EStep = 1;
        public int[] LMin = { 40, 30, 25, 18, 10 };
        public double LMinStep = 0.08, Risk = 0.75, WaveOffRate = 1.0;
        public double SiegeDaily = 2.0, SiegeMetaFrac = 0.01, ExtrasCap = 0.35, ActiveHoursPerDay = 2.0;
        public double Mercy = 0.12, RepCap = 0.5, OffSafe = 0.85, OffSafeBoss = 0.75, OffCapMult = 1.0;
        public double DefScale = 30.0, DefG = 1.15;
        public int OffWaveCap = 25;
        public double RefE0 = 3.5e8, RefG = 1.5, CapK = 2.0;
        public int Seed = 17;
        public double[] VarW = { 0.9, 1.0, 1.0, 1.1, 1.2, 1.35 };

        // Businesses: (base cost, growth, cycle seconds, income per cycle, manager cost)
        public static readonly (double c0, double g, double cyc, double inc, double mgr)[] Biz =
        {
            (4, 1.07, 2, 1, 200), (60, 1.09, 6, 30, 3e3), (720, 1.11, 12, 400, 4e4),
            (8640, 1.13, 24, 6000, 6e5), (103680, 1.15, 48, 1e5, 1e7)
        };
        public static readonly int[] Miles = { 25, 50, 100, 200, 300 };
        public int RetreatAfter = 3, RetreatWaves = 3;   // python: hard coded 3 / 3
        public double FallSeconds = 30, FallIncomeFactor = 0.25;  // python: hard coded

        // Laufende Mauer HP (nicht im Referenzmodell wall_sim_v2b.py, eigene Mechanik, ENTWURF).
        /// <summary>0 = aus (Referenz, Mauer startet jede Welle voll), 1 = nur im Spielermodus (Standard), 2 = immer (auch Bot, nur fuer Balance Pruefung).</summary>
        public int WallHpMode = 1;
        /// <summary>Regeneration je Sekunde als Anteil der maximalen Mauer HP. 0,01 = voll nach 100 s, 60 Prozent je Wellenabstand (60 s).
        /// Wellen bis 60 Prozent Gefahr heilen bis zur naechsten Welle aus, nur dicht folgende harte Wellen summieren sich.</summary>
        public double WallRegenPerSec = 0.01;

        // Freiwillige Werbung "Gold gegen Werbung" (Willkommen Fenster, nicht im Referenzmodell, ENTWURF).
        /// <summary>Belohnung in Minuten des aktuellen Einkommens (BaseIncome nur der Betriebe mit Manager wie offline, ohne Abzug durch Mauerfall).</summary>
        public double AdGoldMinutes = 30;
        /// <summary>Angebot erst ab dieser echten Abwesenheit in Stunden (0,5 = 30 min).</summary>
        public double AdGoldMinAwayH = 0.5;

        public GatewrightParams Clone()
        {
            var p = (GatewrightParams)MemberwiseClone();
            p.LMin = (int[])LMin.Clone(); p.VarW = (double[])VarW.Clone(); return p;
        }
    }
}
