using System;
using Gatewright.Core;

namespace Gatewright.Game
{
    /// <summary>
    /// Anzeigemodell der Dorfszene. Liest nur den GameState (wie ViewModelBuilder), ändert nichts.
    /// Das HudModel enthält nur fertige Texte, deshalb gibt es hier die Zahlen: Stufe je Betrieb und Ära Index.
    /// </summary>
    public sealed class VillageModel
    {
        public readonly int[] Owned = new int[VillageConst.BuildingCount];
        public readonly int[] Stages = new int[VillageConst.BuildingCount];
        /// <summary>Ära 0 bis 4 (Welle geteilt durch Wellen je Ära, auf 0 bis 4 begrenzt).</summary>
        public int EraIndex;

        /// <summary>Ära Index aus Welle und Ära Länge. Ungültige Werte geben 0, zu große die letzte Ära.</summary>
        public static int EraIndexFor(int wave, int eraLen)
        {
            if (wave <= 0 || eraLen <= 0) return 0;
            int e = wave / eraLen;
            return e >= VillageConst.EraCount ? VillageConst.EraCount - 1 : e;
        }

        public static VillageModel Build(GameState g)
        {
            var m = new VillageModel();
            m.Refresh(g);
            return m;
        }

        /// <summary>Liest den Stand ein, ohne etwas anzulegen. Gibt true zurück, wenn sich Stufe oder Ära geändert haben.</summary>
        public bool Refresh(GameState g)
        {
            bool changed = false;
            int era = 0;
            for (int i = 0; i < VillageConst.BuildingCount; i++)
            {
                int own = 0;
                if (g != null && g.Own != null && i < g.Own.Length) own = g.Own[i];
                int stage = VillageStages.StageFor(i, own);
                Owned[i] = own;
                if (Stages[i] != stage)
                {
                    Stages[i] = stage;
                    changed = true;
                }
            }
            if (g != null && g.P != null) era = EraIndexFor(g.Wave, g.P.EraLen);
            if (era != EraIndex)
            {
                EraIndex = era;
                changed = true;
            }
            return changed;
        }
    }
}
