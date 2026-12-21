using System;

namespace Gatewright.Game
{
    /// <summary>
    /// Skalierung echter Bilder ohne Verzerren. Rein, ohne UnityEngine, getestet.
    /// Contain: das Bild passt ganz in die Box (kleinerer Faktor). Cover: das Bild füllt die Box ganz (größerer Faktor).
    /// Ungültige Maße (0, negativ, NaN, unendlich) geben 0, die Darstellung lässt die Skalierung dann unverändert.
    /// </summary>
    public static class ArtFit
    {
        /// <summary>Kleinste Stufe eines Gebäudes relativ zur vollen Bauplatzgröße (Stufe 5 = 1).</summary>
        public const float MinStageScale = 0.8f;
        /// <summary>Transparenter Rand unter dem Fuß der freigestellten Gebäudebilder (Pixel im Quellbild).</summary>
        public const float BottomPaddingPx = 8f;

        static bool Valid(float v)
        {
            return v > 0f && !float.IsInfinity(v) && !float.IsNaN(v);
        }

        /// <summary>Gleichmäßiger Faktor, mit dem src ganz in die Box passt. 0 bei ungültigen Werten.</summary>
        public static float Contain(float srcW, float srcH, float boxW, float boxH)
        {
            if (!Valid(srcW) || !Valid(srcH) || !Valid(boxW) || !Valid(boxH)) return 0f;
            float sx = boxW / srcW;
            float sy = boxH / srcH;
            return sx < sy ? sx : sy;
        }

        /// <summary>Gleichmäßiger Faktor, mit dem src die Box ganz bedeckt (Überstand wird abgeschnitten). 0 bei ungültigen Werten.</summary>
        public static float Cover(float srcW, float srcH, float boxW, float boxH)
        {
            if (!Valid(srcW) || !Valid(srcH) || !Valid(boxW) || !Valid(boxH)) return 0f;
            float sx = boxW / srcW;
            float sy = boxH / srcH;
            return sx > sy ? sx : sy;
        }

        /// <summary>
        /// Größe einer Gebäudestufe relativ zum Bauplatz: Stufe 1 = MinStageScale, Stufe 5 = 1, linear dazwischen.
        /// Stufe 0 (Bauplatz) und alles außerhalb 1 bis 5 wird begrenzt.
        /// </summary>
        public static float StageScale(int stage)
        {
            if (stage <= 1) return stage <= 0 ? 1f : MinStageScale;
            if (stage >= VillageConst.StageCount) return 1f;
            return MinStageScale + (1f - MinStageScale) * (stage - 1) / (VillageConst.StageCount - 1);
        }

        /// <summary>
        /// Wie weit ein Bild nach unten rückt, damit der sichtbare Fuß (über BottomPaddingPx) auf der Fußlinie steht.
        /// spritePixelHeight ist die Höhe des Quellbilds in Pixeln, worldHeight die gezeichnete Höhe. 0 bei ungültigen Werten.
        /// </summary>
        public static float FootDrop(float spritePixelHeight, float worldHeight)
        {
            if (!Valid(spritePixelHeight) || !Valid(worldHeight)) return 0f;
            float pad = BottomPaddingPx < spritePixelHeight ? BottomPaddingPx : 0f;
            return worldHeight * pad / spritePixelHeight;
        }

        /// <summary>
        /// Skalierung der Platzhalter Gebäude (natürliche Größe in Welteinheiten): die Stufe 5 füllt die Box,
        /// kleinere Stufen sind durch ihre Pixelmaße kleiner. 0 bei ungültiger Box.
        /// </summary>
        public static float PlaceholderScale(float boxW, float boxH)
        {
            float w = VillagePlaceholderPixels.StageWidth(VillageConst.StageCount) / VillagePlaceholderPixels.Ppu;
            float h = VillagePlaceholderPixels.StageHeight(VillageConst.StageCount) / VillagePlaceholderPixels.Ppu;
            return Contain(w, h, boxW, boxH);
        }

        /// <summary>Skalierung des Platzhalter Bauplatzes: Erdfleck so breit wie VillageLayout.PlotFill der Box. 0 bei ungültiger Box.</summary>
        public static float PlotScale(float boxW)
        {
            if (!Valid(boxW)) return 0f;
            return boxW * VillageLayout.PlotFill / (VillagePlaceholderPixels.PlotWidth / VillagePlaceholderPixels.Ppu);
        }
    }

    /// <summary>
    /// Ausbaustufe 1 bis 5 der Mauer aus der Mauer Stufe der Verteidigung (GameState.Lw). Nur Anzeige.
    /// Schwellen grob nach dem Bot Lauf der Referenz (Lw ca. 2 bei Welle 10, 15 bei Welle 30, 40 bei Welle 70).
    /// </summary>
    public static class WallStages
    {
        public static readonly int[] Thresholds = { 0, 5, 15, 25, 40 };

        /// <summary>Stufe 1 bis 5. Die Mauer steht immer, deshalb ist die kleinste Stufe 1, auch für ungültige Werte.</summary>
        public static int StageFor(int wallLevel)
        {
            int stage = 1;
            for (int i = 1; i < Thresholds.Length; i++)
            {
                if (wallLevel >= Thresholds[i]) stage = i + 1;
            }
            return stage;
        }
    }
}
