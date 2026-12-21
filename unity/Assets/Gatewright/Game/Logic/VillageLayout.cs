using System;

namespace Gatewright.Game
{
    /// <summary>Ergebnis der Layout Berechnung. Weltkoordinaten in Einheiten, Kamera bei (0, 0).</summary>
    public sealed class VillageGeometry
    {
        // Viewport der Szenenkamera (0 bis 1, Ursprung unten links). Die Szene liegt oben, die UI darunter.
        public float ViewX, ViewY, ViewW, ViewH;
        public float OrthoSize;
        public float VisibleWidth, VisibleHeight;
        public float Left, Right, Bottom, Top;
        /// <summary>Obere Kante des Bodens. Die Füße der Gebäude stehen leicht darunter (FootSink).</summary>
        public float GroundY;
        public float HillsHeight;
        public float[] SlotX = new float[VillageConst.BuildingCount];
        public float BuildingBaseY;
        public float WallX;
        /// <summary>Höhe der Szene in Pixeln auf dem Bildschirm (nur zur Information).</summary>
        public float ScenePixelHeight;
    }

    /// <summary>
    /// Layout der Dorfszene aus der Bildschirmgröße. Rein, ohne UnityEngine, getestet.
    /// Die Szene füllt die oberen 70 Prozent der Bildhöhe. Die Breite zeigt immer mindestens WorldWidth Einheiten,
    /// auf sehr breiten Bildschirmen wird so weit herausgezoomt, dass MinVisibleHeight sichtbar bleibt.
    /// </summary>
    public static class VillageLayout
    {
        public const float SceneFraction = 0.7f;
        public const float WorldWidth = 9f;
        public const float MinVisibleHeight = 7.5f;
        public const float GroundFraction = 0.2f;
        public const float HillsFraction = 0.22f;
        public const float FootSink = 0.1f;
        /// <summary>Erster Bauplatz und Abstand als Anteil der sichtbaren Breite (von links Richtung Mitte).</summary>
        public const float SlotStartU = 0.13f;
        public const float SlotStepU = 0.15f;
        public const float WallU = 0.9f;
        public const float DefaultWidth = 1080f;
        public const float DefaultHeight = 1920f;

        public static VillageGeometry Compute(float screenW, float screenH)
        {
            if (!(screenW > 0f) || !(screenH > 0f) || float.IsInfinity(screenW) || float.IsInfinity(screenH))
            {
                screenW = DefaultWidth;
                screenH = DefaultHeight;
            }

            var g = new VillageGeometry();
            g.ViewX = 0f;
            g.ViewW = 1f;
            g.ViewH = SceneFraction;
            g.ViewY = 1f - SceneFraction;
            g.ScenePixelHeight = screenH * SceneFraction;

            float aspect = screenW / g.ScenePixelHeight;
            float visW = WorldWidth;
            float visH = visW / aspect;
            if (visH < MinVisibleHeight)
            {
                visH = MinVisibleHeight;
                visW = visH * aspect;
            }

            g.VisibleWidth = visW;
            g.VisibleHeight = visH;
            g.OrthoSize = visH * 0.5f;
            g.Left = -visW * 0.5f;
            g.Right = visW * 0.5f;
            g.Bottom = -visH * 0.5f;
            g.Top = visH * 0.5f;
            g.GroundY = g.Bottom + visH * GroundFraction;
            g.HillsHeight = visH * HillsFraction;
            g.BuildingBaseY = g.GroundY - FootSink;
            for (int i = 0; i < VillageConst.BuildingCount; i++)
            {
                g.SlotX[i] = g.Left + visW * (SlotStartU + SlotStepU * i);
            }
            g.WallX = g.Left + visW * WallU;
            return g;
        }
    }
}
