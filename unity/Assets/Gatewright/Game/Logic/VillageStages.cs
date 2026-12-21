using System;

namespace Gatewright.Game
{
    /// <summary>
    /// Reiner Anzeigewert: Ausbaustufe 0 bis 5 eines Betriebs aus der Anzahl gekaufter Einheiten (GameState.Own).
    /// Der Kern kennt keinen Stufenbegriff, deshalb liegen die Schwellen hier und ändern die Simulation nicht.
    /// Stufe s ist erreicht, sobald Own mindestens Thresholds[Betrieb][s - 1] beträgt. Stufe 0 heißt: noch nicht gekauft.
    /// Stufe 4 entspricht der Mindeststufe des Kerns (GatewrightParams.LMin), Stufe 5 liegt darüber.
    /// </summary>
    public static class VillageStages
    {
        public static readonly int[][] Thresholds =
        {
            new[] { 1, 10, 25, 40, 80 },  // Bauernhof,  LMin 40
            new[] { 1, 8, 20, 30, 60 },   // Steinbruch, LMin 30
            new[] { 1, 6, 15, 25, 50 },   // Schmiede,   LMin 25
            new[] { 1, 5, 10, 18, 40 },   // Markthalle, LMin 18
            new[] { 1, 3, 6, 10, 25 }     // Burgfried,  LMin 10
        };

        /// <summary>Stufe 0 bis 5 für Betrieb index bei own gekauften Einheiten. Ungültige Werte geben 0.</summary>
        public static int StageFor(int index, int own)
        {
            if (index < 0 || index >= Thresholds.Length || own <= 0) return 0;
            int[] t = Thresholds[index];
            int stage = 0;
            for (int i = 0; i < t.Length; i++)
            {
                if (own >= t[i]) stage = i + 1;
            }
            return stage;
        }

        public static int StageFor(BuildingId id, int own)
        {
            return StageFor((int)id, own);
        }

        /// <summary>Einheiten, ab denen die nächste Stufe beginnt, oder -1 bei Höchststufe oder ungültigem Betrieb.</summary>
        public static int NextThreshold(int index, int own)
        {
            if (index < 0 || index >= Thresholds.Length) return -1;
            int stage = StageFor(index, own);
            if (stage >= VillageConst.StageCount) return -1;
            return Thresholds[index][stage];
        }
    }
}
