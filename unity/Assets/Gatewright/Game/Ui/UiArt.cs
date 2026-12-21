using System;
using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>
    /// Austauschbare Grafiken der Oberflaeche. Ein Slot ohne Sprite zeigt weiter die Farbflaeche aus dem Code.
    /// Anlegen: Project Fenster, Rechtsklick, Create, Gatewright, UI Art. Datei nach Assets/Resources/UiArt.asset legen
    /// (oder im UiHost zuweisen). Border Werte (links, unten, rechts, oben in Pixeln der Grafik) gelten fuer 9 Slice;
    /// bleibt Border auf 0, wird die Border aus dem Sprite Import (Sprite Editor) genommen.
    /// </summary>
    [CreateAssetMenu(fileName = "UiArt", menuName = "Gatewright/UI Art")]
    public sealed class UiArt : ScriptableObject
    {
        [Serializable]
        public sealed class Slot
        {
            public Sprite sprite;
            [Tooltip("9 Slice Rand in Pixeln: links, unten, rechts, oben. 0 = Border aus dem Sprite Import.")]
            public Vector4 border;
            [Tooltip("Skaliert die Rand Groesse auf dem Bildschirm (1 = wie importiert). Groesser macht die Ecken kleiner.")]
            public float pixelsPerUnitMultiplier = 1f;

            public bool HasSprite { get { return sprite != null; } }
        }

        [Header("Obere Leiste und Panel")]
        public Slot topBar = new Slot();
        public Slot woodPanel = new Slot();
        public Slot row = new Slot();
        public Slot iconFrame = new Slot();

        [Header("Kaufen Knopf (gruen)")]
        public Slot buyNormal = new Slot();
        public Slot buyPressed = new Slot();
        public Slot buyDisabled = new Slot();

        [Header("Gold Knopf (Aera)")]
        public Slot goldNormal = new Slot();
        public Slot goldPressed = new Slot();
        public Slot goldDisabled = new Slot();

        [Header("Tab Leiste")]
        public Slot tabBar = new Slot();
        public Slot tabInactive = new Slot();
        public Slot tabActive = new Slot();
        [Tooltip("Optionale Symbole in der Reihenfolge Dorf, Mauer, Aera, Shop.")]
        public Sprite[] tabIcons = new Sprite[4];

        [Header("Bottom Sheet und Karten")]
        public Slot sheet = new Slot();
        public Slot card = new Slot();
        public Slot page = new Slot();

        [Header("Symbole der Betriebe (Bauernhof, Steinbruch, Schmiede, Markthalle, Burgfried)")]
        public Sprite[] buildingIcons = new Sprite[5];

        const string ResourceName = "UiArt";

        /// <summary>Laedt Assets/Resources/UiArt.asset, falls vorhanden. Sonst null (dann gelten die Platzhalter).</summary>
        public static UiArt LoadDefault()
        {
            return Resources.Load<UiArt>(ResourceName);
        }

        public Sprite BuildingIcon(int index)
        {
            if (buildingIcons == null || index < 0 || index >= buildingIcons.Length) return null;
            return buildingIcons[index];
        }

        public Sprite TabIcon(int index)
        {
            if (tabIcons == null || index < 0 || index >= tabIcons.Length) return null;
            return tabIcons[index];
        }
    }
}
