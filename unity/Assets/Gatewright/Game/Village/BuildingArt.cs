using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>
    /// Echte Bilder eines Betriebs. Anlegen über Assets, Create, Gatewright, Gebäude Art und unter
    /// Resources/Village/BuildingArt_Farm, _Quarry, _Smithy, _Market, _Keep ablegen. Fehlt ein Eintrag,
    /// bleibt der Platzhalter. Alle Sprites: Pivot unten Mitte, gleiche Pixel pro Einheit.
    /// </summary>
    [CreateAssetMenu(fileName = "BuildingArt_Farm", menuName = "Gatewright/Gebäude Art")]
    public sealed class BuildingArt : ScriptableObject
    {
        /// <summary>Stufe 1 bis 5 auf Index 0 bis 4.</summary>
        public Sprite[] stages = new Sprite[VillageConst.StageCount];
        /// <summary>Leerer Bauplatz (Stufe 0), optional.</summary>
        public Sprite plot;

        /// <summary>Sprite für die Stufe 0 bis 5 oder null, wenn für diese Stufe kein Bild gesetzt ist.</summary>
        public Sprite Get(int stage)
        {
            if (stage <= 0) return plot;
            if (stages == null || stage > stages.Length) return null;
            return stages[stage - 1];
        }
    }
}
