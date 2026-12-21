using Gatewright.Core;

namespace Gatewright.Game
{
    /// <summary>
    /// Einzige Stelle fuer die Ära Zählung der Anzeige (alte und neue Oberfläche, Dorfszene).
    ///
    /// Begriffe (Entscheidung Sam, Option A):
    /// Ära: ein Lauf zwischen zwei Ära Resets. Ära 1 ist der erste Lauf, nach jedem Reset +1 (NPrest + 1).
    /// Abschnitt: EraLen Wellen, die letzte davon ist die Bosswelle. In reference/wall_sim_v2b.py und im Kern
    /// heißt das "Aera" bzw. "era" (era = wave // era_len, boss_done, target_era). Für Spieler heißt es Abschnitt.
    /// Die fünf Ära Hintergründe folgen den Läufen, ab dem fünften Lauf bleibt das letzte Bild.
    /// Liest nur den GameState, ändert nichts.
    /// </summary>
    public static class EraLogic
    {
        /// <summary>Ära des laufenden Laufs, 1 basiert.</summary>
        public static int EraNumber(GameState g)
        {
            return EraNumberFor(g == null ? 0 : g.NPrest);
        }

        public static int EraNumberFor(int nprest)
        {
            return (nprest < 0 ? 0 : nprest) + 1;
        }

        /// <summary>Ära, die der nächste Reset beginnt (erster Reset gibt 2).</summary>
        public static int NextEraNumber(GameState g)
        {
            return EraNumber(g) + 1;
        }

        /// <summary>Abschnitt der aktuellen Welle, 1 basiert (Kern Wave ist 0 basiert).</summary>
        public static int StageNumber(GameState g)
        {
            if (g == null || g.P == null) return 1;
            return StageNumberFor(g.Wave, g.P.EraLen);
        }

        public static int StageNumberFor(int wave, int eraLen)
        {
            if (wave <= 0 || eraLen <= 0) return 1;
            return wave / eraLen + 1;
        }

        /// <summary>Abschnitt, dessen Boss für den nächsten Reset besiegt sein muss, 1 basiert (TargetEra + 1).</summary>
        public static int TargetStageNumber(GameState g)
        {
            if (g == null || g.P == null) return 1;
            return g.TargetEra() + 1;
        }

        /// <summary>Index des Dorf Hintergrunds 0 bis EraCount minus 1, nach Läufen, oben gedeckelt.</summary>
        public static int BackgroundIndex(GameState g)
        {
            return BackgroundIndexFor(g == null ? 0 : g.NPrest);
        }

        public static int BackgroundIndexFor(int nprest)
        {
            if (nprest <= 0) return 0;
            return nprest >= VillageConst.EraCount ? VillageConst.EraCount - 1 : nprest;
        }
    }
}
