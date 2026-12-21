using System;
using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>Ereignisse der Dorfszene. Die Szene öffnet selbst keine Oberfläche, sie meldet nur.</summary>
    public static class VillageEvents
    {
        /// <summary>Ein Gebäude wurde angetippt (Bauplatz eingeschlossen).</summary>
        public static event Action<BuildingId> OnBuildingTapped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            OnBuildingTapped = null;
        }

        internal static void RaiseBuildingTapped(BuildingId id)
        {
            Action<BuildingId> h = OnBuildingTapped;
            if (h != null) h(id);
        }
    }
}
