using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Gatewright.Core
{
    /// <summary>Goal check, sweep and seed robustness. Port of check(), sweep() and the seed loop in wall_sim_v2b.py.</summary>
    public static class Goals
    {
        public static readonly string[] Names = { "A1", "A2", "A3", "C1", "C2", "C3", "V", "M" };

        public static (Dictionary<string, bool> R, int N) Check(List<RunRecord> a, List<RunRecord> c)
        {
            var r = Names.ToDictionary(k => k, _ => false);
            if (a.Count < 6 || c.Count < 6) return (r, 0);
            r["A1"] = a[0].ActMin >= 60 && a[0].ActMin <= 120;
            var l = a.Select(x => x.ActMin).ToArray(); bool grow = true;
            for (int i = 1; i < 6; i++) if (!(l[i] >= l[i - 1] * 0.97)) grow = false;
            r["A2"] = grow && l[5] >= l[0] * 1.3;
            r["A3"] = a.Max(x => x.Stall) <= 120;
            r["C1"] = c[0].Day >= 1 && c[0].Day <= 3;
            r["C2"] = c[1].Day <= 5;
            r["C3"] = c[5].Day <= 21;
            bool v = true; for (int i = 0; i < 6; i++) if (c[i].Gain / (double)Math.Max(1, a[i].Gain) > 2) v = false;
            r["V"] = v;
            double fa = a.Sum(x => x.Falls) / (double)Math.Max(1, a.Sum(x => x.Attempts));
            double fc = c.Sum(x => x.Falls) / (double)Math.Max(1, c.Sum(x => x.Attempts));
            r["M"] = fa >= 0.10 && fa <= 0.30 && fc >= 0.10 && fc <= 0.30;
            return (r, r.Values.Count(x => x));
        }

        public sealed record SweepRow(char Set, double OfflineEff, double S, Dictionary<string, bool> R, int N, double Run1Min, double Run1Day, double Run2Day, double Run6Day);

        public static List<SweepRow> Sweep()
        {
            var jobs = new List<(char, double, double)>();
            foreach (var en in new[] { 'A', 'B', 'C' })
                foreach (var oe in new[] { 0.3, 0.4, 0.5 })
                    foreach (var ps in new[] { 0.7, 1.0, 1.4 }) jobs.Add((en, oe, ps));
            var res = new SweepRow[jobs.Count];
            Parallel.For(0, jobs.Count, i =>
            {
                var (en, oe, ps) = jobs[i];
                var p = new GatewrightParams { OfflineEff = oe, PrestigeS = ps };
                var e = en == 'A' ? EraParams.A : en == 'B' ? EraParams.B : EraParams.C;
                var a = Simulation.Active(p, e); var c = Simulation.Casual(p, e); var (r, n) = Check(a, c);
                res[i] = new SweepRow(en, oe, ps, r, n, a.Count > 0 ? a[0].ActMin : 0, c.Count > 0 ? c[0].Day : 0, c.Count > 1 ? c[1].Day : 0, c.Count > 5 ? c[5].Day : 0);
            });
            return res.ToList();
        }

        /// <summary>Runs seeds 0..count-1 and returns the number with 8/8 goals.</summary>
        public static int SeedRobustness(GatewrightParams p, EraParams e, int count = 20)
        {
            int ok = 0; object lk = new();
            Parallel.For(0, count, sd =>
            {
                var q = p.Clone(); q.Seed = sd;
                var (_, n) = Check(Simulation.Active(q, e), Simulation.Casual(q, e));
                if (n == 8) lock (lk) ok++;
            });
            return ok;
        }
    }
}
