using System;
using Gatewright.Core;

namespace Gatewright.Game
{
    /// <summary>
    /// Fuehrt den Ära Reset genau einmal aus und speichert direkt danach.
    /// Ohne CanPrestige passiert nichts (auch kein Speichern). Ein zweiter Aufruf direkt danach tut nichts,
    /// weil der frische Lauf CanPrestige nie erfuellt. Die Rechnung bleibt im Kern (GameState.EndRun).
    /// </summary>
    public static class EraResetAction
    {
        /// <summary>Gewinn an Siegeln, oder minus 1 wenn kein Reset erlaubt war.</summary>
        public static int TryReset(GameState g, double days, Action save)
        {
            if (g == null || !g.CanPrestige()) return -1;
            int gain = g.EndRun(days);
            if (save != null) save();
            return gain;
        }
    }
}
