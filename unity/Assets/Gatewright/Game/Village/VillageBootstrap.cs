using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>Baut die Dorfszene automatisch nach dem Laden der ersten Szene, wie Bootstrap für das Spiel. Keine Szenenänderung nötig.</summary>
    public static class VillageBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (VillageController.Instance != null) return;
            GameObject go = new GameObject("GatewrightVillage");
            Object.DontDestroyOnLoad(go);
            VillageScene scene = VillageScene.Build(go.transform);
            VillageController c = go.AddComponent<VillageController>();
            c.Init(scene);
        }
    }
}
