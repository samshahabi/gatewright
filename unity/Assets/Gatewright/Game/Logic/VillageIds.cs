using System;

namespace Gatewright.Game
{
    /// <summary>Die fünf Betriebe. Der Wert ist der Index in GameState.Own, Mgr und GameTexts.BusinessNames.</summary>
    public enum BuildingId
    {
        Farm = 0,
        Quarry = 1,
        Smithy = 2,
        Market = 3,
        Keep = 4
    }

    /// <summary>Konstanten der Dorfszene. Kein UnityEngine.</summary>
    public static class VillageConst
    {
        public const int BuildingCount = 5;
        /// <summary>Ausbaustufen eines Betriebs (1 bis 5). Stufe 0 ist der leere Bauplatz.</summary>
        public const int StageCount = 5;
        public const int EraCount = 5;

        /// <summary>Schlüssel für Resources.Load, z. B. Resources/Village/BuildingArt_Farm.</summary>
        public static readonly string[] BuildingKeys = { "Farm", "Quarry", "Smithy", "Market", "Keep" };

        public static string BuildingArtResource(BuildingId id)
        {
            return "Village/BuildingArt_" + BuildingKeys[(int)id];
        }

        /// <summary>Mauer Stufen 1 bis 5 als BuildingArt (gleiches Muster wie die Betriebe): Resources/Village/WallArt.</summary>
        public const string WallArtResource = "Village/WallArt";

        /// <summary>Ära 1 bis 5, z. B. Resources/Village/EraArt_1.</summary>
        public static string EraArtResource(int eraIndex)
        {
            return "Village/EraArt_" + (eraIndex + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public static bool IsValid(BuildingId id)
        {
            int i = (int)id;
            return i >= 0 && i < BuildingCount;
        }
    }

    /// <summary>
    /// Zeichenreihenfolge (Sorting Order). Eigene Sorting Layer lassen sich nicht per Code anlegen,
    /// deshalb zählt hier nur die Ordnung. Später können echte Sorting Layer dieselbe Reihenfolge übernehmen.
    /// </summary>
    public static class VillageLayers
    {
        public const int Sky = -100;
        public const int Hills = -90;
        public const int Ground = -80;
        /// <summary>Bauplatz und Gebäude der hinteren Reihe liegen hinter denen der vorderen.</summary>
        public const int PlotBack = -6;
        public const int Plot = -5;
        public const int BuildingBack = -2;
        public const int Building = 0;
        public const int Wall = 10;
        public const int Smoke = 20;
    }
}
