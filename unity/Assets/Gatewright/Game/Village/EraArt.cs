using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>
    /// Hintergrund einer Ära. Ablegen unter Resources/Village/EraArt_1 bis EraArt_5. Leere Felder behalten den Platzhalter.
    /// Himmel: Pivot Mitte, wird den sichtbaren Bereich füllend skaliert. Hügel und Boden: Pivot unten Mitte,
    /// werden auf die Breite skaliert.
    /// </summary>
    [CreateAssetMenu(fileName = "EraArt_1", menuName = "Gatewright/Ära Art")]
    public sealed class EraArt : ScriptableObject
    {
        public Sprite sky;
        public Sprite hills;
        public Sprite ground;
    }
}
