using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>Startet das Spiel automatisch nach dem Laden der ersten Szene. Keine Szenenaenderung noetig.</summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (GameRunner.Instance != null)
            {
                return;
            }
            GameObject go = new GameObject("GatewrightRunner");
            go.AddComponent<GameRunner>();
        }
    }
}
