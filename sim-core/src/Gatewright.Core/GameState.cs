using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Gatewright.Core
{
    public enum DefenseKind { Wall = 0, Turret = 1, Guard = 2 }

    /// <summary>One simulation (run + meta). Port of class G plus tick/spend/resolve_wave/offline.</summary>
    public sealed class GameState
    {
        public GatewrightParams P = new(); public EraParams E = new();
        /// <summary>false = bot mode (auto spend), true = the player buys.</summary>
        public bool PlayerMode;
        public GameState() { }
        public double Meta; public int NPrest;
        public double Gold, EarnA, EarnO;
        public int[] Own = new int[5]; public bool[] Mgr = new bool[5];
        public int Lw, Lt, Lg, Wave, Falls, Attempts, Row, MaxRow, Retreats, BossDone;
        public double Wt, FallT, T, MaxStall, CurStall;
        /// <summary>Fehlende Mauer HP (Schaden seit dem letzten vollen Stand). 0 = volle Mauer. Gespeichert wird der Schaden,
        /// damit ein fehlendes Feld und ein frischer Zustand volle HP bedeuten und ein Mauer Ausbau die Differenz sofort gutschreibt.</summary>
        public double WallDmg;
        public GameState(GatewrightParams p, EraParams e) { P = p; E = e; Reset(); }

        public void Reset()
        {
            Gold = EarnA = EarnO = 0; Own = new[] { 1, 0, 0, 0, 0 }; Mgr = new bool[5];
            Lw = Lt = Lg = 0; Wave = 0; Wt = 0; FallT = 0; Falls = 0; Attempts = 0;
            Row = 0; T = 0; MaxStall = 0; CurStall = 0; MaxRow = 0; Retreats = 0; BossDone = -1; WallDmg = 0;
        }
        public static double Mult(int n) { int c = 0; foreach (var m in GatewrightParams.Miles) if (n >= m) c++; return Math.Pow(2, c); }
        public double Gm() => GmFor(Meta);
        /// <summary>Dauerhafter Einkommensfaktor fuer einen Siegel Stand (wie gm() der Referenz).</summary>
        public double GmFor(double meta) => 1 + P.MetaBonus * meta;
        public double Rate(int i, bool mo = false)
        {
            if (mo && !Mgr[i]) return 0; var b = GatewrightParams.Biz[i];
            return Own[i] * b.inc * Mult(Own[i]) / b.cyc;
        }
        /// <summary>Einkommen je Sekunde ohne Abzug durch einen Mauerfall (mo: nur Betriebe mit Manager).</summary>
        public double BaseIncome(bool mo = false)
        {
            double r = 0; for (int i = 0; i < 5; i++) r += Rate(i, mo); return r * Gm();
        }
        public double Income(bool mo = false)
        {
            double r = BaseIncome(mo);
            if (FallT > 0 && !mo) r *= P.FallIncomeFactor; return r;
        }
        /// <summary>Gold gegen Werbung: AdGoldMinutes Minuten BaseIncome(mo: true), also nur Betriebe mit Manager wie die
        /// Offline Produktion (Entscheidung Sam, 21.12.2026). Ohne Manager 0 (kein Angebot). Nie negativ, aendert den Zustand nicht.</summary>
        public double AdGoldReward()
        {
            double v = BaseIncome(true) * P.AdGoldMinutes * 60.0;
            return v > 0 && !double.IsInfinity(v) ? v : 0.0;
        }
        /// <summary>Geschenktes Gold (Werbe Belohnung): nur Gold, nicht EarnA oder EarnO, aendert also die Siegel nicht.
        /// Gibt den gutgeschriebenen Betrag zurueck (0 bei ungueltigem Wert).</summary>
        public double GrantGiftGold(double amount)
        {
            if (!(amount > 0) || double.IsInfinity(amount)) return 0.0;
            Gold += amount; return amount;
        }
        public double Cb(int i) => GatewrightParams.Biz[i].c0 * Math.Pow(GatewrightParams.Biz[i].g, Own[i]);
        public double Cd(int k)
        {
            double q = P.DefScale, g = P.DefG;
            return q * (k == 0 ? 40 * Math.Pow(g, Lw) : k == 1 ? 60 * Math.Pow(g, Lt) : 80 * Math.Pow(g, Lg));
        }
        public double WallHp() => 150 * Math.Pow(1.13, Lw);
        /// <summary>true wenn die Mauer laufende HP fuehrt (siehe GatewrightParams.WallHpMode).</summary>
        public bool WallHpRunning() => P.WallHpMode == 2 || (P.WallHpMode == 1 && PlayerMode);
        /// <summary>Aktuelle Mauer HP (0..WallHp()). Ohne laufende HP immer voll.</summary>
        public double WallHpCurrent() => WallHpRunning() ? Math.Max(0.0, WallHp() - WallDmg) : WallHp();
        void RegenWall(double seconds)
        {
            if (WallDmg <= 0 || seconds <= 0) return;
            WallDmg = Math.Max(0.0, WallDmg - P.WallRegenPerSec * WallHp() * seconds);
        }
        public double Dps() => 6 * Math.Pow(1.13, Lt) * (1 + 0.02 * Lg);
        public double Strength(int w, int row = 0)
        {
            int era = w / P.EraLen, k = w % P.EraLen;
            double v = E.Z0 * Math.Pow(E.Stufe, era) * (1 + E.Slope * k);
            return v * (1 - P.Mercy * Math.Min(row, 3));
        }
        public bool Boss(int w) => w % P.EraLen == P.EraLen - 1;
        public double WVar(int w)
        {
            ulong seed = (ulong)(((long)NPrest * 1000003 + w) * 7919 + P.Seed);
            return P.VarW[new MersenneTwister(seed).RandBelow(P.VarW.Length)];
        }
        public double Danger(int w, int row = 0, double var = 1.0)
        {
            double v = Strength(w, row) * var; int era = w / P.EraLen;
            int n = 4 + era; double hp = 20 * v, dmg = 1.2 * v;
            if (Boss(w)) { hp *= n * E.BossHp; dmg *= n * 1.2; n = 1; }
            double D = Dps(), tot = n * hp, rem = Math.Max(0.0, tot - 8 * D);
            if (rem <= 0) return 0;
            double tk = Math.Min(rem / D, 120);
            return n * dmg / (1 + 0.04 * Lg) * tk / 2 / WallHp();
        }
        public int TargetEra() => P.E0Era + (int)(P.EStep * NPrest);
        public int Pending()
        {
            double off = Math.Min(P.OffWeight * EarnO, P.OffCapMult * EarnA), eff = EarnA + off;
            double rf = P.CapK * P.RefE0 * Math.Pow(P.RefG, TargetEra() - P.E0Era) * Gm();
            eff = Math.Min(eff, rf);
            return (int)Math.Floor(P.PrestigeS * Math.Sqrt(eff / P.E0));
        }
        public int LMinOf(int i) => (int)(P.LMin[i] * (1 + P.LMinStep * NPrest));
        public bool BizOk() { for (int i = 0; i < 5; i++) if (Own[i] < LMinOf(i)) return false; return true; }
        public bool CanPrestige() => BossDone >= TargetEra() && BizOk() && Pending() >= Math.Max(3, 0.3 * Meta);

        // ---- policy (spend) ----
        public void Spend()
        {
            while (true)
            {
                bool did = false;
                for (int i = 0; i < 5; i++)
                    if (Own[i] > 0 && !Mgr[i] && Gold >= GatewrightParams.Biz[i].mgr) { Gold -= GatewrightParams.Biz[i].mgr; Mgr[i] = true; did = true; }
                if (did) continue;
                double d = Danger(Wave, Row, Row > 0 ? WVar(Wave) : 1.0);
                if (d > P.Risk)
                {
                    int k = Lt <= Lw ? 1 : 0;
                    if (d > 0.9 && Lg * 2 < Lt) k = 2;
                    double c = Cd(k);
                    if (Gold >= c) { Gold -= c; if (k == 0) Lw++; else if (k == 1) Lt++; else Lg++; continue; }
                }
                int best = -1; double bp = 1e30;
                for (int i = 0; i < 5; i++)
                {
                    double c = Cb(i); if (Gold < c) continue;
                    int n1 = Own[i] + 1; var b = GatewrightParams.Biz[i];
                    double gain = b.inc * (n1 * Mult(n1) - Own[i] * Mult(Own[i])) / b.cyc;
                    double pb = c / gain * (Own[i] < LMinOf(i) ? 0.6 : 1.0);
                    if (pb < bp) { bp = pb; best = i; }
                }
                if (best < 0) return;
                Gold -= Cb(best); Own[best]++;
            }
        }

        public bool ResolveWave(bool online = true)
        {
            double d = Danger(Wave, Row, WVar(Wave));
            if (online) Attempts++;
            bool run = WallHpRunning();
            // Laufende HP: Schaden der Welle (d als Anteil der Max HP) kommt auf den bisherigen Schaden. Ohne Vorschaden gleich d >= 1.
            double load = run ? d + WallDmg / WallHp() : d;
            if (load >= 1.0)
            {
                WallDmg = 0;
                Falls++; Row++; MaxRow = Math.Max(MaxRow, Row);
                double rep = 1.2 * Cd(0), pay = Math.Min(Gold * P.RepCap, rep); Gold -= pay; FallT = P.FallSeconds;
                if (Row >= P.RetreatAfter) { Wave = Math.Max(0, Wave - P.RetreatWaves); Row = 0; Retreats++; }
                if (CurStall == 0) CurStall = 1e-9;
                return false;
            }
            Row = 0;
            if (run) WallDmg += d * WallHp();
            if (Boss(Wave)) BossDone = Wave / P.EraLen;
            Wave++; return true;
        }

        /// <summary>Fixed tick of 1 second.</summary>
        public void Tick()
        {
            T += 1.0; double a = Income(); Gold += a; EarnA += a;
            if (FallT > 0) FallT = Math.Max(0.0, FallT - 1);
            if (CurStall > 0) CurStall += 1;
            if (WallHpRunning()) RegenWall(1.0);
            Wt += 1;
            if (Wt >= P.WaveInt)
            {
                Wt = 0;
                if (ResolveWave() && CurStall > 0) { MaxStall = Math.Max(MaxStall, CurStall); CurStall = 0; }
            }
            if (!PlayerMode) Spend();
        }

        // ---- player actions ----
        public double CostBusiness(int i) => Cb(i);
        public double CostManager(int i) => GatewrightParams.Biz[i].mgr;
        public double CostDefense(DefenseKind k) => Cd((int)k);
        public bool TryBuyBusiness(int i)
        {
            if (i < 0 || i >= 5) return false;
            double c = Cb(i); if (Gold < c) return false;
            Gold -= c; Own[i]++; return true;
        }
        public bool TryBuyManager(int i)
        {
            if (i < 0 || i >= 5 || Mgr[i] || Own[i] <= 0) return false;
            double c = GatewrightParams.Biz[i].mgr; if (Gold < c) return false;
            Gold -= c; Mgr[i] = true; return true;
        }
        public bool TryBuyDefense(DefenseKind k)
        {
            int n = (int)k; if (n < 0 || n > 2) return false;
            double c = Cd(n); if (Gold < c) return false;
            Gold -= c; if (n == 0) Lw++; else if (n == 1) Lt++; else Lg++; return true;
        }
        /// <summary>Maximale Mauer HP (Stufe). Laufende HP: WallHpCurrent().</summary>
        public double WallHpNow() => WallHp();
        public double DangerNextWave() => Danger(Wave, Row, 1.0);
        /// <summary>Gefahr der naechsten Welle inklusive Vorschaden: DangerNextWave() + WallDmg / Max HP (ohne laufende HP = DangerNextWave()).
        /// Ab 1,0 faellt die Mauer in der naechsten Welle (ohne Varianz, nur Anzeige).</summary>
        public double DangerNextWaveWithDamage() => DangerNextWave() + (WallHpRunning() ? WallDmg / WallHp() : 0.0);
        /// <summary>Prognose: aktuelle HP minus erwarteter Schaden der naechsten Welle (ohne Varianz), mindestens 0. Nur Anzeige.</summary>
        public double WallHpAfterNextWave() => Math.Max(0.0, WallHpCurrent() - DangerNextWave() * WallHp());
        public double IncomePerSecond() => Income();

        /// <summary>Player mode offline: only automatic defense, no businesses, no managers.</summary>
        void SpendDefenseOnly()
        {
            while (true)
            {
                double d = Danger(Wave, Row, Row > 0 ? WVar(Wave) : 1.0);
                if (d <= P.Risk) return;
                int k = Lt <= Lw ? 1 : 0;
                if (d > 0.9 && Lg * 2 < Lt) k = 2;
                double c = Cd(k);
                if (Gold < c) return;
                Gold -= c; if (k == 0) Lw++; else if (k == 1) Lt++; else Lg++;
            }
        }
        void AutoSpend() { if (PlayerMode) SpendDefenseOnly(); else Spend(); }

        public void Offline(double hours, bool ad)
        {
            // Offline kaempft niemand: die Mauer nimmt keinen Schaden und regeneriert ueber die echte Abwesenheit (nicht gekappt).
            if (WallHpRunning() && hours > 0) RegenWall(hours * 3600);
            double h = Math.Min(hours, ad ? P.AdCapH : P.OffCapH), te = P.OfflineEff * h * 3600; int nw = 0;
            while (te > 0)
            {
                double dt = Math.Min(te, P.WaveInt); te -= dt;
                double inc = Income(true) * dt; Gold += inc; EarnO += inc; AutoSpend();
                if (dt < P.WaveInt) break;
                bool bs = Boss(Wave);
                if (nw < P.OffWaveCap && Danger(Wave, 0) <= (bs ? P.OffSafeBoss : P.OffSafe))
                {
                    if (bs) BossDone = Wave / P.EraLen;
                    Row = 0; Wave++; nw++; AutoSpend();
                }
            }
        }

        public double Extras(double days, double b) => Math.Min(days * P.SiegeDaily * (1 + P.SiegeMetaFrac * Meta), P.ExtrasCap * b);
        public int Gain(double days) { int b = Pending(); return b + (int)Extras(days, b); }
        /// <summary>Vorschau: Einkommensfaktor nach EndRun(days), ohne den Zustand zu aendern.</summary>
        public double GmAfterRun(double days) => GmFor(Meta + Gain(days));
        public int EndRun(double days) { int gn = Gain(days); Meta += gn; NPrest++; Reset(); return gn; }
    }
}
