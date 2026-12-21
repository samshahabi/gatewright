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
        /// <summary>Obere Kante des Bodens. Die Füße der vorderen Reihe stehen leicht darunter (FootSink).</summary>
        public float GroundY;
        public float HillsHeight;
        /// <summary>Mitte (x) und Fußlinie (y) je Betrieb, Index wie BuildingId.</summary>
        public float[] SlotX = new float[VillageConst.BuildingCount];
        public float[] SlotY = new float[VillageConst.BuildingCount];
        /// <summary>Box je Betrieb, in die ein echtes Gebäudebild (Stufe 5) passen muss. Hintere Reihe kleiner.</summary>
        public float[] SlotW = new float[VillageConst.BuildingCount];
        public float[] SlotH = new float[VillageConst.BuildingCount];
        /// <summary>Reihe je Betrieb: VillageLayout.FrontRow oder BackRow.</summary>
        public int[] SlotRow = new int[VillageConst.BuildingCount];
        /// <summary>Fußlinie der vorderen Reihe (auch die der Mauer). Gleich FrontBaseY, für ältere Aufrufer.</summary>
        public float BuildingBaseY;
        public float FrontBaseY, BackBaseY;
        public float WallX;
        /// <summary>Box der vorderen Reihe (größte Gebäude Box). Für ältere Aufrufer, pro Betrieb gilt SlotW und SlotH.</summary>
        public float SlotWidth, SlotMaxHeight;
        /// <summary>Box, in die ein echtes Mauerbild passen muss (hochformatig).</summary>
        public float WallMaxWidth, WallMaxHeight;
        /// <summary>Höhe der Szene in Pixeln auf dem Bildschirm (nur zur Information).</summary>
        public float ScenePixelHeight;
    }

    /// <summary>Rechteck in Weltkoordinaten (x0 links, y0 unten).</summary>
    public struct WorldRect
    {
        public float X0, Y0, X1, Y1;

        public WorldRect(float x0, float y0, float x1, float y1)
        {
            X0 = x0; Y0 = y0; X1 = x1; Y1 = y1;
        }

        public float Width { get { return X1 - X0; } }
        public float Height { get { return Y1 - Y0; } }

        public bool Contains(float x, float y)
        {
            return x >= X0 && x <= X1 && y >= Y0 && y <= Y1;
        }
    }

    /// <summary>
    /// Layout der Dorfszene aus der Bildschirmgröße. Rein, ohne UnityEngine, getestet.
    /// Die Szene füllt die oberen 70 Prozent der Bildhöhe. Die Breite zeigt immer mindestens WorldWidth Einheiten,
    /// auf sehr breiten Bildschirmen wird so weit herausgezoomt, dass MinVisibleHeight sichtbar bleibt.
    ///
    /// Zwei Reihen, Mauer rechts:
    ///   hinten (kleiner, höher):  Steinbruch   Markthalle   Burgfried
    ///   vorne (groß, am Boden):        Bauernhof      Schmiede          Mauer
    /// Hinten stehen der Burgfried (hoch, schaut über die vordere Reihe, neben der Mauer) und die beiden
    /// flachen Betriebe Steinbruch und Markthalle. Vorne stehen Bauernhof (breite Felder) und Schmiede (Rauch steigt frei auf).
    /// Die vordere Reihe wird später gezeichnet und gewinnt beim Tippen, die hintere steht um BackRowRise höher.
    /// </summary>
    public static class VillageLayout
    {
        public const float SceneFraction = 0.7f;
        public const float WorldWidth = 9f;
        public const float MinVisibleHeight = 7.5f;
        public const float GroundFraction = 0.2f;
        public const float HillsFraction = 0.22f;
        /// <summary>Füße stehen so weit unter der Bodenlinie ihrer Reihe (Welteinheiten).</summary>
        public const float FootSink = 0.1f;

        public const int FrontRow = 0;
        public const int BackRow = 1;
        /// <summary>Reihe je Betrieb (Index wie BuildingId: Bauernhof, Steinbruch, Schmiede, Markthalle, Burgfried).</summary>
        public static readonly int[] RowOf = { FrontRow, BackRow, FrontRow, BackRow, BackRow };
        /// <summary>Mitte je Betrieb als Anteil der sichtbaren Breite von links. Vorne versetzt zwischen den hinteren Plätzen.</summary>
        public static readonly float[] SlotU = { 0.20f, 0.12f, 0.52f, 0.36f, 0.60f };

        /// <summary>Breite der Box vorne als Anteil der sichtbaren Breite (heute 0.244, früher 0.138 für alle).</summary>
        public const float FrontSlotWidthU = 0.244f;
        /// <summary>Box höchstens so breit wie dieser Anteil ihrer Höhe (nur bei breiten Bildschirmen wirksam, 16:9 Bilder bleiben breitenbegrenzt).</summary>
        public const float SlotMaxAspect = 1.75f;
        /// <summary>Hintere Reihe relativ zur vorderen (Breite und Höhe der Box).</summary>
        public const float BackRowScale = 0.8f;
        /// <summary>Fußlinie hinten liegt so viel höher, als Anteil der vorderen Boxbreite.</summary>
        public const float BackRowRise = 0.6f;
        /// <summary>Obergrenze für den Höhenversatz als Anteil der sichtbaren Höhe (breite Bildschirme).</summary>
        public const float BackRowRiseMaxFraction = 0.16f;
        /// <summary>Größte Gebäudehöhe vorne als Anteil der sichtbaren Höhe (hinten mal BackRowScale).</summary>
        public const float BuildingMaxHeightFraction = 0.3f;

        /// <summary>Leerer Bauplatz: Anteil der Boxbreite, den der Erdfleck einnimmt.</summary>
        public const float PlotFill = 0.9f;
        /// <summary>Mindestgröße einer Tippfläche in Welteinheiten (ca. Fingerbreite).</summary>
        public const float MinTapSize = 1.0f;

        public const float WallU = 0.86f;
        /// <summary>Mauer Box: Breite als Anteil der sichtbaren Breite, Höhe als Anteil der sichtbaren Höhe.</summary>
        public const float WallWidthU = 0.24f;
        public const float WallHeightFraction = 0.4f;
        /// <summary>Mauer Box höchstens so breit wie dieser Anteil ihrer Höhe (bleibt auch im Querformat hochformatig).</summary>
        public const float WallMaxAspect = 0.75f;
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

            float frontH = visH * BuildingMaxHeightFraction;
            float frontW = Math.Min(visW * FrontSlotWidthU, frontH * SlotMaxAspect);
            float rise = Math.Min(frontW * BackRowRise, visH * BackRowRiseMaxFraction);
            g.FrontBaseY = g.GroundY - FootSink;
            g.BackBaseY = g.FrontBaseY + rise;
            g.BuildingBaseY = g.FrontBaseY;
            g.SlotWidth = frontW;
            g.SlotMaxHeight = frontH;

            for (int i = 0; i < VillageConst.BuildingCount; i++)
            {
                bool back = RowOf[i] == BackRow;
                g.SlotRow[i] = RowOf[i];
                g.SlotX[i] = g.Left + visW * SlotU[i];
                g.SlotY[i] = back ? g.BackBaseY : g.FrontBaseY;
                g.SlotW[i] = back ? frontW * BackRowScale : frontW;
                g.SlotH[i] = back ? frontH * BackRowScale : frontH;
            }

            g.WallX = g.Left + visW * WallU;
            g.WallMaxHeight = visH * WallHeightFraction;
            g.WallMaxWidth = Math.Min(visW * WallWidthU, g.WallMaxHeight * WallMaxAspect);
            return g;
        }

        /// <summary>Box (Stufe 5) eines Betriebs in Weltkoordinaten, Fuß auf der Reihe.</summary>
        public static WorldRect SlotBox(VillageGeometry g, int i)
        {
            float hw = g.SlotW[i] * 0.5f;
            return new WorldRect(g.SlotX[i] - hw, g.SlotY[i], g.SlotX[i] + hw, g.SlotY[i] + g.SlotH[i]);
        }

        public static WorldRect WallBox(VillageGeometry g)
        {
            float hw = g.WallMaxWidth * 0.5f;
            return new WorldRect(g.WallX - hw, g.FrontBaseY, g.WallX + hw, g.FrontBaseY + g.WallMaxHeight);
        }

        /// <summary>
        /// Sichtbares Bild eines echten Gebäudebilds (Seitenverhältnis Breite durch Höhe) auf Stufe 1 bis 5:
        /// seitentreu in die Box, mal ArtFit.StageScale, Pivot unten Mitte.
        /// </summary>
        public static WorldRect ArtRect(VillageGeometry g, int i, float imageAspect, int stage)
        {
            float s = ArtFit.Contain(imageAspect, 1f, g.SlotW[i], g.SlotH[i]) * ArtFit.StageScale(stage);
            float w = imageAspect * s;
            float h = s;
            return new WorldRect(g.SlotX[i] - w * 0.5f, g.SlotY[i], g.SlotX[i] + w * 0.5f, g.SlotY[i] + h);
        }

        /// <summary>Tippfläche zu einem Bildrechteck: mindestens MinTapSize breit und hoch, unten bündig, mittig.</summary>
        public static WorldRect TapRect(WorldRect art)
        {
            float w = Math.Max(art.Width, MinTapSize);
            float h = Math.Max(art.Height, MinTapSize);
            float cx = (art.X0 + art.X1) * 0.5f;
            return new WorldRect(cx - w * 0.5f, art.Y0, cx + w * 0.5f, art.Y0 + h);
        }

        /// <summary>Erdfleck des leeren Bauplatzes in Weltkoordinaten (Breite PlotFill der Box, Höhe aus dem Platzhalter).</summary>
        public static WorldRect PlotRect(VillageGeometry g, int i)
        {
            float w = g.SlotW[i] * PlotFill;
            float h = w * VillagePlaceholderPixels.PlotHeight / VillagePlaceholderPixels.PlotWidth;
            return new WorldRect(g.SlotX[i] - w * 0.5f, g.SlotY[i], g.SlotX[i] + w * 0.5f, g.SlotY[i] + h);
        }

        /// <summary>Sortierung: vordere Reihe vor hinterer, Bauplatz hinter Gebäude. Höhere Werte liegen vorn und gewinnen beim Tippen.</summary>
        public static int SortingOrder(int row, int stage)
        {
            bool back = row == BackRow;
            if (stage <= 0) return back ? VillageLayers.PlotBack : VillageLayers.Plot;
            return back ? VillageLayers.BuildingBack : VillageLayers.Building;
        }
    }
}
