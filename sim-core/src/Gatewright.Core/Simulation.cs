using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Gatewright.Core
{
    public sealed record RunRecord(double ActMin, double Day, int Era, int Falls, int Attempts, double Stall, int MaxRow, int Retreats, int Extras, int Gain, double OffShare);

    public static class Simulation
    {
        static RunRecord Rec(GameState g, double act, double day, int gn) =>
            new(act, day, g.BossDone, g.Falls, g.Attempts, Math.Max(g.MaxStall, g.CurStall) / 60, g.MaxRow, g.Retreats, gn - g.Pending(), gn, g.EarnO / Math.Max(1, g.EarnA + g.EarnO));

        public static List<RunRecord> Active(GatewrightParams p, EraParams e, int nruns = 6, double maxH = 40)
        {
            var g = new GameState(p, e); var o = new List<RunRecord>();
            while (o.Count < nruns && g.T < maxH * 3600)
            {
                g.Tick();
                if ((int)g.T % 5 == 0 && g.CanPrestige())
                {
                    double days = g.T / 3600 / p.ActiveHoursPerDay; int gn = g.Gain(days);
                    var r = Rec(g, g.T / 60, 0, gn); g.EndRun(days); o.Add(r);
                }
            }
            return o;
        }

        /// <param name="adGold">Nach jeder Abwesenheit "Gold gegen Werbung" nehmen (AdGoldReward). Nur fuer die Balance Pruefung.</param>
        public static List<RunRecord> Casual(GatewrightParams p, EraParams e, int nruns = 6, int maxDays = 60, bool adGold = false)
        {
            var g = new GameState(p, e); var o = new List<RunRecord>(); int day = 0, ad = 0; double act = 0, startDay = 0;
            while (o.Count < nruns && day < maxDays)
            {
                for (int s = 0; s < 2; s++)
                {
                    if (day > 0 || s > 0) { ad ^= 1; g.Offline(12.0, ad == 1); if (adGold && 12.0 >= p.AdGoldMinAwayH) g.GrantGiftGold(g.AdGoldReward()); }
                    for (int k = 0; k < 300; k++) { g.Tick(); act += 1.0 / 60; if (g.CanPrestige()) break; }
                    if (g.CanPrestige())
                    {
                        double real = day + s * 0.5 + 5.0 / 1440, days = real - startDay; int gn = g.Gain(days);
                        var r = Rec(g, act, real, gn); g.EndRun(days); o.Add(r); act = 0; startDay = real;
                        if (o.Count >= nruns) break;
                    }
                }
                day++;
            }
            return o;
        }
    }
}
