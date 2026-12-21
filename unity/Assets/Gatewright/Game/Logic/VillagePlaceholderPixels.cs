using System;

namespace Gatewright.Game
{
    /// <summary>
    /// Erzeugt die Platzhalter Grafiken als RGBA Bytes (4 je Pixel, Zeile 0 ist unten, wie bei Texture2D).
    /// Rein, ohne UnityEngine, deterministisch. Echte Bilder ersetzen sie später über BuildingArt und EraArt.
    /// </summary>
    public static class VillagePlaceholderPixels
    {
        /// <summary>Pixel je Welteinheit für Gebäude und Mauer.</summary>
        public const float Ppu = 64f;
        /// <summary>Erdfleck des leeren Bauplatzes (flache Ellipse). Die Szene skaliert ihn auf die Breite des Bauplatzes.</summary>
        public const int PlotWidth = 80;
        public const int PlotHeight = 20;
        /// <summary>Deckkraft des Erdflecks innen und am Rand (dezent, Hintergrund scheint durch).</summary>
        public const byte PlotAlphaInner = 110;
        public const byte PlotAlphaRim = 170;
        public const int WallWidth = 60;
        public const int WallHeight = 210;

        // Breite und Höhe je Stufe 1 bis 5 (Index 0 bis 4). Die Höhe wächst deutlich, die Breite leicht.
        static readonly int[] StageW = { 54, 60, 66, 72, 77 };
        static readonly int[] StageH = { 40, 64, 92, 124, 154 };

        // Grundfarbe je Betrieb (RGB): Bauernhof gelb, Steinbruch grau, Schmiede rot, Markthalle grün, Burgfried blau.
        static readonly byte[][] BizColor =
        {
            new byte[] { 214, 178, 84 },
            new byte[] { 150, 150, 158 },
            new byte[] { 190, 84, 70 },
            new byte[] { 96, 160, 98 },
            new byte[] { 92, 120, 190 }
        };

        // Himmel je Ära: oben, unten (RGB).
        static readonly byte[][] SkyTop =
        {
            new byte[] { 120, 180, 236 }, new byte[] { 196, 170, 130 }, new byte[] { 236, 150, 100 },
            new byte[] { 120, 90, 160 }, new byte[] { 28, 30, 62 }
        };
        static readonly byte[][] SkyBottom =
        {
            new byte[] { 206, 232, 250 }, new byte[] { 244, 226, 190 }, new byte[] { 252, 214, 150 },
            new byte[] { 226, 150, 150 }, new byte[] { 120, 64, 90 }
        };
        static readonly byte[][] HillColor =
        {
            new byte[] { 120, 170, 120 }, new byte[] { 150, 150, 110 }, new byte[] { 150, 110, 90 },
            new byte[] { 96, 80, 120 }, new byte[] { 50, 40, 70 }
        };
        static readonly byte[][] GroundColor =
        {
            new byte[] { 104, 156, 84 }, new byte[] { 140, 140, 90 }, new byte[] { 150, 112, 80 },
            new byte[] { 100, 84, 104 }, new byte[] { 56, 50, 72 }
        };

        public static int StageWidth(int stage)
        {
            if (stage <= 0) return PlotWidth;
            return StageW[ClampStage(stage) - 1];
        }

        public static int StageHeight(int stage)
        {
            if (stage <= 0) return PlotHeight;
            return StageH[ClampStage(stage) - 1];
        }

        static int ClampStage(int s)
        {
            return s < 1 ? 1 : (s > VillageConst.StageCount ? VillageConst.StageCount : s);
        }

        static int ClampEra(int e)
        {
            return e < 0 ? 0 : (e >= VillageConst.EraCount ? VillageConst.EraCount - 1 : e);
        }

        static int ClampBiz(int b)
        {
            return b < 0 ? 0 : (b >= VillageConst.BuildingCount ? VillageConst.BuildingCount - 1 : b);
        }

        static byte Scale(byte c, float k)
        {
            float v = c * k;
            return (byte)(v < 0f ? 0f : (v > 255f ? 255f : v));
        }

        static void Put(byte[] px, int w, int h, int x, int y, byte r, byte g, byte b, byte a)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int i = (y * w + x) * 4;
            px[i] = r; px[i + 1] = g; px[i + 2] = b; px[i + 3] = a;
        }

        static void Rect(byte[] px, int w, int h, int x0, int y0, int rw, int rh, byte r, byte g, byte b, byte a)
        {
            for (int y = y0; y < y0 + rh; y++)
                for (int x = x0; x < x0 + rw; x++)
                    Put(px, w, h, x, y, r, g, b, a);
        }

        /// <summary>
        /// Bauplatz (Stufe 0): halbtransparenter Erdfleck als flache Ellipse mit etwas hellerem Rand und
        /// zwei dunklen Furchen, leicht in der Farbe des Betriebs getönt. Außerhalb der Ellipse durchsichtig.
        /// </summary>
        public static byte[] Plot(int biz, out int w, out int h)
        {
            biz = ClampBiz(biz);
            w = PlotWidth;
            h = PlotHeight;
            byte[] px = new byte[w * h * 4];
            byte[] c = BizColor[biz];
            // Erdbraun, zu 20 Prozent zur Betriebsfarbe gemischt.
            byte er = (byte)(118 * 0.8f + c[0] * 0.2f);
            byte eg = (byte)(90 * 0.8f + c[1] * 0.2f);
            byte eb = (byte)(62 * 0.8f + c[2] * 0.2f);
            float rx = w * 0.5f, ry = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - rx) / rx, dy = (y + 0.5f - ry) / ry;
                    float d = dx * dx + dy * dy;
                    if (d > 1f) continue;
                    bool rim = d > 0.72f;
                    bool furrow = !rim && (y == h / 3 || y == (2 * h) / 3);
                    if (rim) Put(px, w, h, x, y, Scale(er, 1.3f), Scale(eg, 1.3f), Scale(eb, 1.3f), PlotAlphaRim);
                    else if (furrow) Put(px, w, h, x, y, Scale(er, 0.7f), Scale(eg, 0.7f), Scale(eb, 0.7f), PlotAlphaInner);
                    else Put(px, w, h, x, y, er, eg, eb, PlotAlphaInner);
                }
            }
            return px;
        }

        /// <summary>Gebäude Stufe 1 bis 5 (Stufe 0 gibt den Bauplatz). Pivot gedacht unten Mitte.</summary>
        public static byte[] Building(int biz, int stage, out int w, out int h)
        {
            if (stage <= 0) return Plot(biz, out w, out h);
            biz = ClampBiz(biz);
            stage = ClampStage(stage);
            w = StageW[stage - 1];
            h = StageH[stage - 1];
            byte[] px = new byte[w * h * 4];
            byte[] c = BizColor[biz];
            float k = 0.7f + 0.075f * stage;
            byte br = Scale(c[0], k), bg = Scale(c[1], k), bb = Scale(c[2], k);
            byte dr = Scale(c[0], 0.45f), dg = Scale(c[1], 0.45f), db = Scale(c[2], 0.45f);

            int roofH = h / 4 < 8 ? 8 : h / 4;
            int bodyH = h - roofH;

            // Rahmen und Wand
            Rect(px, w, h, 0, 0, w, bodyH, dr, dg, db, 255);
            Rect(px, w, h, 1, 1, w - 2, bodyH - 1, br, bg, bb, 255);

            // Dach als Dreieck, verjüngt sich nach oben
            for (int row = 0; row < roofH; row++)
            {
                int y = bodyH + row;
                float f = (float)row / roofH;
                int inset = (int)(f * (w * 0.5f - 2f));
                Rect(px, w, h, inset, y, w - 2 * inset, 1, dr, dg, db, 255);
                if (w - 2 * inset > 2) Rect(px, w, h, inset + 1, y, w - 2 * inset - 2, 1, Scale(dr, 1.4f), Scale(dg, 1.4f), Scale(db, 1.4f), 255);
            }

            // Tür unten Mitte
            int doorW = w / 6 < 6 ? 6 : w / 6;
            int doorH = bodyH / 3 < 8 ? 8 : bodyH / 3;
            Rect(px, w, h, (w - doorW) / 2, 1, doorW, doorH, 60, 44, 36, 255);

            // Fenster: ab Stufe 2, mehr mit der Stufe
            int windows = stage - 1;
            for (int i = 0; i < windows && i < 4; i++)
            {
                int row = i / 2;
                int col = i % 2;
                int wx = col == 0 ? w / 6 : w - w / 6 - 7;
                int wy = doorH + 6 + row * 14;
                if (wy + 7 < bodyH) Rect(px, w, h, wx, wy, 7, 7, 250, 232, 150, 255);
            }
            return px;
        }

        /// <summary>Himmel: senkrechter Verlauf von unten (Horizont) nach oben. Ärafarben.</summary>
        public static byte[] Sky(int era, int w, int h)
        {
            era = ClampEra(era);
            if (w < 1) w = 1;
            if (h < 1) h = 1;
            byte[] px = new byte[w * h * 4];
            byte[] top = SkyTop[era];
            byte[] bot = SkyBottom[era];
            for (int y = 0; y < h; y++)
            {
                float t = h == 1 ? 0f : (float)y / (h - 1);
                byte r = (byte)(bot[0] + (top[0] - bot[0]) * t);
                byte g = (byte)(bot[1] + (top[1] - bot[1]) * t);
                byte b = (byte)(bot[2] + (top[2] - bot[2]) * t);
                for (int x = 0; x < w; x++) Put(px, w, h, x, y, r, g, b, 255);
            }
            return px;
        }

        /// <summary>Ferne Hügel: Silhouette mit weicher Wellenlinie, darüber durchsichtig.</summary>
        public static byte[] Hills(int era, int w, int h)
        {
            era = ClampEra(era);
            if (w < 1) w = 1;
            if (h < 2) h = 2;
            byte[] px = new byte[w * h * 4];
            byte[] c = HillColor[era];
            for (int x = 0; x < w; x++)
            {
                double u = (double)x / w * Math.PI * 2.0;
                double v = 0.62 + 0.22 * Math.Sin(u * 2.0 + era) + 0.12 * Math.Sin(u * 5.0 + 1.3 * era);
                int top = (int)(v * (h - 1));
                if (top < 1) top = 1;
                for (int y = 0; y <= top && y < h; y++) Put(px, w, h, x, y, c[0], c[1], c[2], 255);
            }
            return px;
        }

        /// <summary>Boden: Farbfläche mit hellerer Oberkante (oberste Zeile).</summary>
        public static byte[] Ground(int era, int w, int h)
        {
            era = ClampEra(era);
            if (w < 1) w = 1;
            if (h < 2) h = 2;
            byte[] px = new byte[w * h * 4];
            byte[] c = GroundColor[era];
            Rect(px, w, h, 0, 0, w, h, c[0], c[1], c[2], 255);
            Rect(px, w, h, 0, h - 1, w, 1, Scale(c[0], 1.25f), Scale(c[1], 1.25f), Scale(c[2], 1.25f), 255);
            return px;
        }

        /// <summary>Mauer: Steinfläche mit Fugen und Zinnen oben.</summary>
        public static byte[] Wall(out int w, out int h)
        {
            w = WallWidth;
            h = WallHeight;
            byte[] px = new byte[w * h * 4];
            int merlonH = 14;
            int bodyH = h - merlonH;
            Rect(px, w, h, 0, 0, w, bodyH, 120, 120, 130, 255);
            Rect(px, w, h, 0, 0, 2, bodyH, 84, 84, 94, 255);
            Rect(px, w, h, w - 2, 0, 2, bodyH, 84, 84, 94, 255);
            for (int y = 10; y < bodyH; y += 14) Rect(px, w, h, 0, y, w, 1, 90, 90, 100, 255);
            for (int x = 0; x < w; x += 20) Rect(px, w, h, x, bodyH, 10, merlonH, 120, 120, 130, 255);
            return px;
        }

        /// <summary>Weicher Kreis für Rauch (weiß, Alpha fällt zum Rand).</summary>
        public static byte[] Puff(int size)
        {
            if (size < 2) size = 2;
            byte[] px = new byte[size * size * 4];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy) / r;
                    float a = d >= 1f ? 0f : 1f - d;
                    Put(px, size, size, x, y, 235, 235, 240, (byte)(a * 255f));
                }
            }
            return px;
        }
    }
}
