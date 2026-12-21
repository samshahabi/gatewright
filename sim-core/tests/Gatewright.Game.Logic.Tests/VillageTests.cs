using System;
using Gatewright.Core;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    public static class VillageTests
    {
        static bool Near(float a, float b, float eps)
        {
            return Math.Abs(a - b) <= eps;
        }

        public static void Run(Action<string, Action> test, Action<bool, string> assertTrue)
        {
            // ---------------------------------------------------------------- Stufen
            test("Dorf Stufen: Schwellen aufsteigend, erste Schwelle 1", () =>
            {
                assertTrue(VillageStages.Thresholds.Length == VillageConst.BuildingCount, "5 Betriebe");
                for (int b = 0; b < VillageConst.BuildingCount; b++)
                {
                    int[] t = VillageStages.Thresholds[b];
                    assertTrue(t.Length == VillageConst.StageCount, "5 Schwellen " + b);
                    assertTrue(t[0] == 1, "Stufe 1 ab 1 gekauft " + b);
                    for (int i = 1; i < t.Length; i++) assertTrue(t[i] > t[i - 1], "streng aufsteigend " + b + "/" + i);
                }
            });

            test("Dorf Stufen: Stufe 4 entspricht LMin des Kerns", () =>
            {
                var p = new GatewrightParams();
                for (int b = 0; b < VillageConst.BuildingCount; b++)
                    assertTrue(VillageStages.Thresholds[b][3] == p.LMin[b], "LMin " + b + " = " + p.LMin[b] + " ist " + VillageStages.Thresholds[b][3]);
            });

            test("Dorf Stufen: Grenzwerte", () =>
            {
                for (int b = 0; b < VillageConst.BuildingCount; b++)
                {
                    int[] t = VillageStages.Thresholds[b];
                    assertTrue(VillageStages.StageFor(b, 0) == 0, "0 gekauft " + b);
                    assertTrue(VillageStages.StageFor(b, -5) == 0, "negativ " + b);
                    for (int s = 1; s <= 5; s++)
                    {
                        assertTrue(VillageStages.StageFor(b, t[s - 1]) == s, "genau Schwelle " + b + "/" + s);
                        if (t[s - 1] > 1) assertTrue(VillageStages.StageFor(b, t[s - 1] - 1) == s - 1, "eins darunter " + b + "/" + s);
                    }
                    assertTrue(VillageStages.StageFor(b, int.MaxValue) == 5, "riesig " + b);
                }
                assertTrue(VillageStages.StageFor(-1, 10) == 0 && VillageStages.StageFor(9, 10) == 0, "ungültiger Betrieb");
                assertTrue(VillageStages.StageFor(BuildingId.Smithy, 15) == 3, "Enum Überladung");
            });

            test("Dorf Stufen: Stufe wächst monoton mit der Anzahl", () =>
            {
                for (int b = 0; b < VillageConst.BuildingCount; b++)
                {
                    int prev = 0;
                    for (int own = 0; own <= 200; own++)
                    {
                        int s = VillageStages.StageFor(b, own);
                        assertTrue(s >= prev && s <= 5, "monoton " + b + "/" + own);
                        prev = s;
                    }
                }
            });

            test("Dorf Stufen: NextThreshold", () =>
            {
                assertTrue(VillageStages.NextThreshold(0, 0) == 1, "vor dem Kauf");
                assertTrue(VillageStages.NextThreshold(0, 1) == 10, "Bauernhof Stufe 1");
                assertTrue(VillageStages.NextThreshold(0, 80) == -1, "Höchststufe");
                assertTrue(VillageStages.NextThreshold(7, 1) == -1, "ungültig");
            });

            // ---------------------------------------------------------------- Modell
            test("Dorf Modell: Stufen aus GameState.Own, Startzustand", () =>
            {
                var g = new GameState(new GatewrightParams(), new EraParams());
                var m = VillageModel.Build(g);
                assertTrue(m.Stages[0] == 1, "Bauernhof ist beim Start Stufe 1");
                for (int i = 1; i < 5; i++) assertTrue(m.Stages[i] == 0, "Rest unbebaut " + i);
                assertTrue(m.EraIndex == 0, "Ära 0");
            });

            test("Dorf Modell: Refresh meldet Änderungen und liest nur", () =>
            {
                var g = new GameState(new GatewrightParams(), new EraParams());
                var m = new VillageModel();
                assertTrue(m.Refresh(g), "erste Übernahme ändert (Bauernhof Stufe 1)");
                assertTrue(!m.Refresh(g), "zweite Übernahme ohne Änderung");
                int before = g.Own[2];
                g.Own[2] = 6;
                assertTrue(m.Refresh(g), "Schmiede Stufe 2");
                assertTrue(m.Stages[2] == 2 && m.Owned[2] == 6, "Wert");
                g.Own[2] = 7;
                assertTrue(!m.Refresh(g), "gleiche Stufe, andere Zahl, keine Stufenänderung");
                assertTrue(m.Owned[2] == 7, "Anzahl wird trotzdem übernommen");
                assertTrue(before == 0 && g.Own[2] == 7, "GameState nicht verändert");
                g.Wave = g.P.EraLen * 2;
                assertTrue(!m.Refresh(g) && m.EraIndex == 0, "Welle ändert das Ära Bild nicht");
                g.NPrest = 2;
                assertTrue(m.Refresh(g) && m.EraIndex == 2, "Ära 3 (zwei Resets) zeigt Bild 2");
            });

            test("Dorf Modell: Ära Index begrenzt, null sicher", () =>
            {
                assertTrue(EraLogic.BackgroundIndexFor(0) == 0, "kein Reset");
                assertTrue(EraLogic.BackgroundIndexFor(1) == 1, "ein Reset");
                assertTrue(EraLogic.BackgroundIndexFor(4) == 4, "vier Resets");
                assertTrue(EraLogic.BackgroundIndexFor(500) == 4, "weit darüber");
                assertTrue(EraLogic.BackgroundIndexFor(-3) == 0, "negativ");
                var m = VillageModel.Build(null);
                assertTrue(m.EraIndex == 0 && m.Stages[0] == 0, "null GameState");
            });

            // ---------------------------------------------------------------- Layout
            test("Dorf Layout: 9:16, Szene oben 70 Prozent", () =>
            {
                var g = VillageLayout.Compute(1080, 1920);
                assertTrue(Near(g.ViewH, 0.7f, 1e-6f) && Near(g.ViewY, 0.3f, 1e-6f) && g.ViewX == 0f && g.ViewW == 1f, "Viewport oben 70 Prozent");
                assertTrue(Near(g.VisibleWidth, 9f, 1e-4f), "9 Einheiten breit");
                assertTrue(Near(g.VisibleHeight, 9f * 1344f / 1080f, 1e-3f), "Höhe aus Seitenverhältnis");
                assertTrue(Near(g.OrthoSize * 2f, g.VisibleHeight, 1e-5f), "Ortho Größe ist halbe Höhe");
                assertTrue(Near(g.ScenePixelHeight, 1344f, 1e-3f), "1344 Pixel");
                // Pixel je Einheit horizontal und vertikal gleich (nicht verzerrt)
                float ppuX = 1080f / g.VisibleWidth;
                float ppuY = g.ScenePixelHeight / g.VisibleHeight;
                assertTrue(Near(ppuX, ppuY, 1e-2f), "quadratische Pixel");
            });

            test("Dorf Layout: Bauplätze in zwei Reihen, innerhalb der Sicht, Mauer rechts", () =>
            {
                float[][] sizes = { new[] { 1080f, 1920f }, new[] { 1170f, 2532f }, new[] { 750f, 1334f }, new[] { 1640f, 2360f }, new[] { 1920f, 1080f } };
                foreach (float[] s in sizes)
                {
                    var g = VillageLayout.Compute(s[0], s[1]);
                    for (int i = 0; i < 5; i++)
                    {
                        assertTrue(g.SlotX[i] > g.Left && g.SlotX[i] < g.Right, "Slot sichtbar " + s[0] + "x" + s[1] + "/" + i);
                        assertTrue(g.SlotX[i] < g.WallX, "Mauer rechts vom Platz " + i);
                    }
                    // Innerhalb einer Reihe von links nach rechts mit Abstand größer als 1.2 (früher: alle fünf in einer Reihe).
                    int[] back = { (int)BuildingId.Quarry, (int)BuildingId.Market, (int)BuildingId.Keep };
                    int[] front = { (int)BuildingId.Farm, (int)BuildingId.Smithy };
                    for (int k = 1; k < back.Length; k++) assertTrue(g.SlotX[back[k]] - g.SlotX[back[k - 1]] > 1.2f, "Abstand hinten " + s[0] + "x" + s[1]);
                    for (int k = 1; k < front.Length; k++) assertTrue(g.SlotX[front[k]] - g.SlotX[front[k - 1]] > 1.2f, "Abstand vorne " + s[0] + "x" + s[1]);
                    assertTrue(g.WallX < g.Right, "Mauer im Bild");
                    assertTrue(g.SlotX[0] < 0f && g.SlotX[1] < 0f, "beginnt links");
                    assertTrue(g.GroundY > g.Bottom && g.GroundY < g.Top, "Boden im Bild");
                    assertTrue(g.BuildingBaseY < g.GroundY, "Füße stehen im Boden");
                    assertTrue(g.Left == -g.Right && g.Bottom == -g.Top, "Kamera mittig");
                }
            });

            test("Dorf Layout: schmale und breite Bildschirme", () =>
            {
                var tall = VillageLayout.Compute(1080, 2400);
                assertTrue(Near(tall.VisibleWidth, 9f, 1e-4f), "hoch: Breite fix");
                assertTrue(tall.VisibleHeight > VillageLayout.Compute(1080, 1920).VisibleHeight, "hoch: mehr Höhe sichtbar");
                var wide = VillageLayout.Compute(1920, 1080);
                assertTrue(Near(wide.VisibleHeight, VillageLayout.MinVisibleHeight, 1e-4f), "breit: Mindesthöhe");
                assertTrue(wide.VisibleWidth > 9f, "breit: wird herausgezoomt");
                assertTrue(Near(wide.VisibleWidth / wide.VisibleHeight, 1920f / (1080f * 0.7f), 1e-3f), "breit: Seitenverhältnis stimmt");
            });

            test("Dorf Layout: ungültige Größen fallen auf 1080 x 1920", () =>
            {
                var d = VillageLayout.Compute(1080, 1920);
                float[][] bad = { new[] { 0f, 0f }, new[] { -1f, 100f }, new[] { float.NaN, 100f }, new[] { 100f, float.PositiveInfinity }, new[] { 100f, 0f } };
                foreach (float[] s in bad)
                {
                    var g = VillageLayout.Compute(s[0], s[1]);
                    assertTrue(Near(g.OrthoSize, d.OrthoSize, 1e-5f) && Near(g.WallX, d.WallX, 1e-5f), "Fallback " + s[0] + "/" + s[1]);
                }
            });

            // ---------------------------------------------------------------- Zwei Reihen
            test("Dorf Zwei Reihen: Zuordnung, hinten kleiner und höher, vorne vor hinten", () =>
            {
                var g = VillageLayout.Compute(1170, 2532);
                int[] back = { (int)BuildingId.Quarry, (int)BuildingId.Market, (int)BuildingId.Keep };
                int[] front = { (int)BuildingId.Farm, (int)BuildingId.Smithy };
                foreach (int b in back) assertTrue(g.SlotRow[b] == VillageLayout.BackRow, "hinten " + b);
                foreach (int f in front) assertTrue(g.SlotRow[f] == VillageLayout.FrontRow, "vorne " + f);
                foreach (int b in back)
                {
                    assertTrue(Near(g.SlotY[b], g.BackBaseY, 1e-6f) && g.BackBaseY > g.FrontBaseY + 0.5f, "hinten höher " + b);
                    assertTrue(Near(g.SlotW[b], g.SlotWidth * VillageLayout.BackRowScale, 1e-5f), "hinten kleiner " + b);
                    assertTrue(Near(g.SlotH[b], g.SlotMaxHeight * VillageLayout.BackRowScale, 1e-5f), "hinten niedriger " + b);
                    foreach (int f in front)
                    {
                        assertTrue(VillageLayout.SortingOrder(g.SlotRow[b], 5) < VillageLayout.SortingOrder(g.SlotRow[f], 5), "Gebäude hinten zuerst");
                        assertTrue(VillageLayout.SortingOrder(g.SlotRow[b], 0) < VillageLayout.SortingOrder(g.SlotRow[f], 0), "Bauplatz hinten zuerst");
                    }
                }
                foreach (int f in front)
                {
                    assertTrue(Near(g.SlotY[f], g.GroundY - VillageLayout.FootSink, 1e-6f), "vorne auf dem Boden " + f);
                    assertTrue(Near(g.SlotW[f], g.SlotWidth, 1e-6f), "vorne volle Box " + f);
                }
                assertTrue(VillageLayout.SortingOrder(VillageLayout.FrontRow, 0) < VillageLayout.SortingOrder(VillageLayout.BackRow, 1), "Gebäude hinten vor Bauplatz vorne");
                assertTrue(VillageLayout.WallBox(g).Y0 == g.FrontBaseY, "Mauer steht vorne am Boden");
                assertTrue(VillageLayout.WallBox(g).Y1 > g.BackBaseY + g.SlotH[(int)BuildingId.Keep] * 0.5f, "Mauer reicht über beide Reihen");
            });

            test("Dorf Zwei Reihen: Gebäude etwa doppelt so groß wie in einer Reihe", () =>
            {
                // Eine Reihe vorher: Box 9 * 0.15 * 0.92 breit, Stufe 1 bei 0.7.
                const float oldW = 9f * 0.15f * 0.92f;
                const float oldMin = 0.7f;
                foreach (float[] sz in new[] { new[] { 1170f, 2532f }, new[] { 1080f, 1920f }, new[] { 1536f, 2048f } })
                {
                    var g = VillageLayout.Compute(sz[0], sz[1]);
                    float oldArea = 0f, newArea = 0f;
                    for (int i = 0; i < 5; i++)
                    {
                        // querformatiges Bild 1.8 : 1, Breite begrenzt
                        WorldRect r = VillageLayout.ArtRect(g, i, 1.8f, 5);
                        newArea += r.Width * r.Height;
                        oldArea += oldW * oldW / 1.8f;
                        assertTrue(r.Width >= oldW * 1.3f, "jedes Gebäude deutlich größer " + sz[0] + "/" + i);
                        WorldRect r1 = VillageLayout.ArtRect(g, i, 1.8f, 1);
                        assertTrue(r1.Width >= oldW * oldMin * 1.4f, "Stufe 1 nicht winzig " + sz[0] + "/" + i);
                    }
                    assertTrue(newArea >= 2f * oldArea, "mindestens doppelte Fläche " + sz[0] + ": " + newArea / oldArea);
                    assertTrue(g.WallMaxWidth >= 9f * 0.16f * 1.4f || g.VisibleWidth > 9.01f, "Mauer größer " + sz[0]);
                }
                assertTrue(Near(ArtFit.MinStageScale, 0.8f, 1e-6f), "Stufe 1 bei 80 Prozent");
            });

            test("Dorf Zwei Reihen: alles sichtbar und unverzerrt bei 9:19.5, 9:16, 3:4 und quer", () =>
            {
                float[][] sizes = { new[] { 1170f, 2532f }, new[] { 1179f, 2556f }, new[] { 1080f, 1920f }, new[] { 750f, 1334f }, new[] { 1536f, 2048f }, new[] { 1640f, 2360f }, new[] { 2048f, 1536f }, new[] { 1920f, 1080f } };
                float[] aspects = { 1.0f, 1.08f, 1.5f, 2.2f, 2.82f };
                foreach (float[] sz in sizes)
                {
                    var g = VillageLayout.Compute(sz[0], sz[1]);
                    string k = sz[0] + "x" + sz[1];
                    assertTrue(Near(sz[0] / g.VisibleWidth, g.ScenePixelHeight / g.VisibleHeight, 1e-2f), "unverzerrt " + k);
                    for (int i = 0; i < 5; i++)
                    {
                        WorldRect box = VillageLayout.SlotBox(g, i);
                        assertTrue(box.X0 > g.Left && box.X1 < g.Right && box.Y0 > g.Bottom && box.Y1 < g.Top, "Box im Bild " + k + "/" + i);
                        WorldRect plot = VillageLayout.PlotRect(g, i);
                        assertTrue(plot.X0 >= box.X0 && plot.X1 <= box.X1 && plot.Y1 <= box.Y1, "Bauplatz in der Box " + k + "/" + i);
                        foreach (float a in aspects)
                            for (int st = 1; st <= 5; st++)
                            {
                                WorldRect r = VillageLayout.ArtRect(g, i, a, st);
                                assertTrue(r.X0 >= box.X0 - 1e-4f && r.X1 <= box.X1 + 1e-4f && r.Y1 <= box.Y1 + 1e-4f, "Bild in der Box " + k + "/" + i);
                                assertTrue(Near(r.Width / r.Height, a, 1e-3f), "Seitenverhältnis bleibt " + k + "/" + i);
                            }
                    }
                    WorldRect w = VillageLayout.WallBox(g);
                    assertTrue(w.X0 > g.Left && w.X1 <= g.Right + 1e-4f && w.Y1 < g.Top && w.Y0 > g.Bottom, "Mauer im Bild " + k);
                    assertTrue(w.Width > 0.2f * g.VisibleWidth || g.VisibleWidth > 9.01f, "Mauer groß " + k);
                }
            });

            test("Dorf Zwei Reihen: jedes Gebäude bleibt sichtbar und antippbar", () =>
            {
                // Vorne stehen Bauernhof und Schmiede, deren Bilder mindestens 1.43 : 1 querformatig sind (hier 1.4).
                // Hinten alles von hochformatnah (Burgfried 1.08) bis sehr flach (Markthalle 2.82).
                float[] frontAspects = { 1.4f, 2.2f };
                float[] backAspects = { 1.08f, 2.82f };
                int[] stages = { 0, 1, 3, 5 };
                float[][] sizes = { new[] { 1170f, 2532f }, new[] { 1080f, 1920f }, new[] { 1536f, 2048f } };
                const int N = 16;
                foreach (float[] sz in sizes)
                {
                    var g = VillageLayout.Compute(sz[0], sz[1]);
                    var art = new WorldRect[5];
                    var tap = new WorldRect[5];
                    var order = new int[5];
                    var st = new int[5];
                    foreach (float fa in frontAspects)
                        foreach (float ba in backAspects)
                            for (int combo = 0; combo < 1024; combo++)
                            {
                                int c = combo;
                                for (int i = 0; i < 5; i++)
                                {
                                    st[i] = stages[c % 4];
                                    c /= 4;
                                    float a = g.SlotRow[i] == VillageLayout.BackRow ? ba : fa;
                                    art[i] = st[i] == 0 ? VillageLayout.PlotRect(g, i) : VillageLayout.ArtRect(g, i, a, st[i]);
                                    tap[i] = VillageLayout.TapRect(art[i]);
                                    order[i] = VillageLayout.SortingOrder(g.SlotRow[i], st[i]);
                                }
                                for (int i = 0; i < 5; i++)
                                {
                                    int wonTap = 0, seenArt = 0;
                                    for (int y = 0; y < N; y++)
                                        for (int x = 0; x < N; x++)
                                        {
                                            float px = tap[i].X0 + (x + 0.5f) * tap[i].Width / N;
                                            float py = tap[i].Y0 + (y + 0.5f) * tap[i].Height / N;
                                            bool lost = false;
                                            for (int j = 0; j < 5 && !lost; j++)
                                                if (j != i && order[j] >= order[i] && tap[j].Contains(px, py)) lost = true;
                                            if (!lost) wonTap++;
                                            float ax = art[i].X0 + (x + 0.5f) * art[i].Width / N;
                                            float ay = art[i].Y0 + (y + 0.5f) * art[i].Height / N;
                                            bool hidden = false;
                                            for (int j = 0; j < 5 && !hidden; j++)
                                                if (j != i && order[j] > order[i] && st[j] > 0 && art[j].Contains(ax, ay)) hidden = true;
                                            if (!hidden) seenArt++;
                                        }
                                    float wonArea = wonTap / (float)(N * N) * tap[i].Width * tap[i].Height;
                                    string k = sz[0] + "x" + sz[1] + " b" + i + " " + st[0] + st[1] + st[2] + st[3] + st[4] + " " + fa + "/" + ba;
                                    assertTrue(wonArea >= 0.5f * VillageLayout.MinTapSize * VillageLayout.MinTapSize, "antippbar " + k + ": " + wonArea);
                                    assertTrue(seenArt >= N * N / 2, "mindestens halb sichtbar " + k + ": " + seenArt);
                                }
                            }
                }
            });

            test("Dorf Zwei Reihen: Fuß, Bauplatz und Platzhalter Skalierung", () =>
            {
                assertTrue(Near(ArtFit.FootDrop(465f, 1.2f), 1.2f * 8f / 465f, 1e-6f), "Rand unter dem Fuß");
                assertTrue(ArtFit.FootDrop(0f, 1f) == 0f && ArtFit.FootDrop(100f, float.NaN) == 0f, "ungültig");
                assertTrue(ArtFit.FootDrop(6f, 1f) == 0f, "Bild kleiner als der Rand");
                var g = VillageLayout.Compute(1170, 2532);
                for (int i = 0; i < 5; i++)
                {
                    WorldRect plot = VillageLayout.PlotRect(g, i);
                    float natural = VillagePlaceholderPixels.PlotWidth / VillagePlaceholderPixels.Ppu;
                    assertTrue(Near(ArtFit.PlotScale(g.SlotW[i]) * natural, plot.Width, 1e-4f), "Erdfleck Skalierung passt zum Layout " + i);
                    assertTrue(Near(plot.Width, g.SlotW[i] * VillageLayout.PlotFill, 1e-4f), "Erdfleck füllt den Bauplatz " + i);
                    float ps = ArtFit.PlaceholderScale(g.SlotW[i], g.SlotH[i]);
                    float w5 = VillagePlaceholderPixels.StageWidth(5) / VillagePlaceholderPixels.Ppu * ps;
                    float h5 = VillagePlaceholderPixels.StageHeight(5) / VillagePlaceholderPixels.Ppu * ps;
                    assertTrue(w5 <= g.SlotW[i] + 1e-4f && h5 <= g.SlotH[i] + 1e-4f && (Near(w5, g.SlotW[i], 1e-4f) || Near(h5, g.SlotH[i], 1e-4f)), "Platzhalter Stufe 5 füllt die Box " + i);
                }
                assertTrue(ArtFit.PlotScale(0f) == 0f && ArtFit.PlaceholderScale(0f, 1f) == 0f, "ohne Box keine Skalierung");
                WorldRect t = VillageLayout.TapRect(new WorldRect(0f, 2f, 0.4f, 2.2f));
                assertTrue(Near(t.Width, 1f, 1e-6f) && Near(t.Height, 1f, 1e-6f) && t.Y0 == 2f && Near((t.X0 + t.X1) * 0.5f, 0.2f, 1e-6f), "Tippfläche mindestens Fingerbreite, unten bündig");
            });

            // ---------------------------------------------------------------- Ebenen
            test("Dorf Ebenen: Zeichenreihenfolge", () =>
            {
                assertTrue(VillageLayers.Sky < VillageLayers.Hills, "Himmel hinter Hügeln");
                assertTrue(VillageLayers.Hills < VillageLayers.Ground, "Hügel hinter Boden");
                assertTrue(VillageLayers.Ground < VillageLayers.Plot, "Boden hinter Bauplatz");
                assertTrue(VillageLayers.Plot < VillageLayers.Building, "Bauplatz hinter Gebäude");
                assertTrue(VillageLayers.Ground < VillageLayers.PlotBack && VillageLayers.PlotBack < VillageLayers.Plot, "Bauplatz hinten hinter vorne");
                assertTrue(VillageLayers.Plot < VillageLayers.BuildingBack && VillageLayers.BuildingBack < VillageLayers.Building, "Gebäude hinten hinter vorne");
                assertTrue(VillageLayers.Building < VillageLayers.Wall, "Mauer vor Gebäude");
                assertTrue(VillageLayers.Wall < VillageLayers.Smoke, "Rauch ganz oben");
            });

            test("Dorf Ids: Index passt zu Betriebsnamen und Pfade", () =>
            {
                assertTrue((int)BuildingId.Farm == 0 && (int)BuildingId.Keep == 4, "Indizes");
                assertTrue(GameTexts.BusinessNames[(int)BuildingId.Smithy] == "Schmiede", "Schmiede");
                assertTrue(GameTexts.BusinessNames[(int)BuildingId.Keep] == "Burgfried", "Burgfried");
                assertTrue(VillageConst.BuildingArtResource(BuildingId.Quarry) == "Village/BuildingArt_Quarry", "Pfad Gebäude");
                assertTrue(VillageConst.EraArtResource(0) == "Village/EraArt_1" && VillageConst.EraArtResource(4) == "Village/EraArt_5", "Pfad Ära");
                assertTrue(VillageConst.IsValid(BuildingId.Keep) && !VillageConst.IsValid((BuildingId)5), "IsValid");
            });

            // ---------------------------------------------------------------- Bewegung
            test("Dorf Tween: Ablauf, Fortschritt und große dt", () =>
            {
                var t = new Tween();
                assertTrue(!t.Active && t.Progress == 1f, "ruhend");
                t.Start(1f);
                assertTrue(t.Active && t.Progress == 0f, "gestartet");
                assertTrue(t.Advance(0.05f) && Near(t.Progress, 0.05f, 1e-5f), "Schritt");
                t.Advance(5f);
                assertTrue(Near(t.Progress, 0.15f, 1e-5f), "dt wird auf 0,1 begrenzt");
                t.Advance(float.NaN);
                t.Advance(-1f);
                assertTrue(Near(t.Progress, 0.15f, 1e-5f), "NaN und negativ ändern nichts");
                int guard = 0;
                while (t.Advance(0.1f) && guard++ < 100) { }
                assertTrue(!t.Active && guard < 100, "endet");
                assertTrue(t.Progress == 1f, "danach 1");
                t.Start(0f);
                assertTrue(t.Active && t.Duration > 0f, "Dauer 0 wird geschützt");
                t.Advance(0.1f);
                assertTrue(!t.Active, "endet sofort");
                t.Start(1f); t.Stop();
                assertTrue(!t.Active, "Stop");
            });

            test("Dorf Bewegung: Wippen beginnt und endet bei Skalierung 1, bleibt sanft", () =>
            {
                float sx, sy;
                VillageMotion.TapScale(0f, out sx, out sy);
                assertTrue(sx == 1f && sy == 1f, "t 0");
                VillageMotion.TapScale(1f, out sx, out sy);
                assertTrue(sx == 1f && sy == 1f, "t 1");
                VillageMotion.TapScale(float.NaN, out sx, out sy);
                assertTrue(sx == 1f && sy == 1f, "NaN");
                bool squashed = false, stretched = false, bounded = true;
                for (int i = 1; i < 100; i++)
                {
                    VillageMotion.TapScale(i / 100f, out sx, out sy);
                    if (sy < 1f) squashed = true;
                    if (sy > 1f) stretched = true;
                    if (sy < 0.9f || sy > 1.1f || sx < 0.9f || sx > 1.1f) bounded = false;
                    assertTrue((sy - 1f) * (sx - 1f) <= 1e-6f, "gegenläufig " + i);
                }
                assertTrue(squashed && stretched, "staucht und streckt");
                assertTrue(bounded, "höchstens 10 Prozent");
                VillageMotion.TapScale(0.1f, out sx, out sy);
                assertTrue(sy < 1f, "beginnt mit Stauchen");
            });

            test("Dorf Bewegung: Aufpoppen startet klein und endet bei 1", () =>
            {
                assertTrue(Near(VillageMotion.PopScale(0f), VillageMotion.PopStartScale, 1e-6f), "Start");
                assertTrue(Near(VillageMotion.PopScale(1f), 1f, 1e-5f), "Ende");
                float max = 0f;
                for (int i = 0; i <= 100; i++) max = Math.Max(max, VillageMotion.PopScale(i / 100f));
                assertTrue(max > 1f && max < 1.06f, "kleines Überschwingen");
                assertTrue(VillageMotion.PopScale(-1f) == VillageMotion.PopScale(0f) && VillageMotion.PopScale(9f) == VillageMotion.PopScale(1f), "begrenzt");
            });

            test("Dorf Bewegung: Rauch blendet an den Enden aus und steigt", () =>
            {
                float x, y, s, a;
                VillageMotion.SmokeState(0f, out x, out y, out s, out a);
                assertTrue(a == 0f && y == 0f, "Start unsichtbar am Kamin");
                VillageMotion.SmokeState(1f, out x, out y, out s, out a);
                assertTrue(Math.Abs(a) < 1e-5f && Near(y, VillageMotion.SmokeRise, 1e-5f), "Ende unsichtbar, oben");
                float prevY = -1f;
                for (int i = 0; i <= 50; i++)
                {
                    VillageMotion.SmokeState(i / 50f, out x, out y, out s, out a);
                    assertTrue(y >= prevY && a >= -1e-6f && a <= 0.6f && s > 0f, "Verlauf " + i);
                    prevY = y;
                }
                for (int i = 0; i < VillageMotion.SmokePuffs; i++)
                {
                    float p = VillageMotion.SmokePhase(123.456f, i);
                    assertTrue(p >= 0f && p < 1f, "Phase im Bereich " + i);
                }
                assertTrue(Math.Abs(VillageMotion.SmokePhase(0f, 1) - VillageMotion.SmokePhase(0f, 0) - 1f / VillageMotion.SmokePuffs) < 1e-5f, "Puffs versetzt");
            });

            // ---------------------------------------------------------------- Platzhalter Pixel
            test("Dorf Platzhalter: Gebäude wachsen mit der Stufe, Größe passt zum Puffer", () =>
            {
                for (int b = 0; b < 5; b++)
                {
                    int prevH = 0;
                    for (int s = 0; s <= 5; s++)
                    {
                        int w, h;
                        byte[] px = VillagePlaceholderPixels.Building(b, s, out w, out h);
                        assertTrue(px.Length == w * h * 4, "Puffergröße " + b + "/" + s);
                        assertTrue(w == VillagePlaceholderPixels.StageWidth(s) && h == VillagePlaceholderPixels.StageHeight(s), "Maße " + b + "/" + s);
                        assertTrue(h > prevH, "Höhe wächst " + b + "/" + s);
                        prevH = h;
                        int opaque = 0;
                        for (int i = 3; i < px.Length; i += 4) if (px[i] > 0) opaque++;
                        assertTrue(opaque > w * h / 3, "gefüllt " + b + "/" + s);
                        float width = w / VillagePlaceholderPixels.Ppu;
                        // Früher gegen SlotStepU (eine Reihe). Platzhalter werden jetzt auf die Box skaliert, natürliche Größe bleibt klein.
                        assertTrue(width <= 1.25f, "natürliche Größe klein " + b + "/" + s);
                    }
                }
            });

            test("Dorf Platzhalter: Betriebe und Stufen unterscheiden sich, deterministisch", () =>
            {
                int w, h;
                byte[] a = VillagePlaceholderPixels.Building(0, 3, out w, out h);
                byte[] a2 = VillagePlaceholderPixels.Building(0, 3, out w, out h);
                assertTrue(Equal(a, a2), "gleich bei gleichem Aufruf");
                int w2, h2;
                byte[] other = VillagePlaceholderPixels.Building(2, 3, out w2, out h2);
                assertTrue(!Equal(a, other), "anderer Betrieb");
                byte[] s2 = VillagePlaceholderPixels.Building(0, 2, out w2, out h2);
                assertTrue(!Equal(a, s2), "andere Stufe");
                int ww, hh;
                byte[] clampLow = VillagePlaceholderPixels.Building(-4, 1, out ww, out hh);
                byte[] clampHigh = VillagePlaceholderPixels.Building(99, 9, out ww, out hh);
                assertTrue(clampLow.Length > 0 && clampHigh.Length == ww * hh * 4, "ungültige Werte werden begrenzt");
            });

            test("Dorf Platzhalter: Hintergründe je Ära verschieden und vollständig", () =>
            {
                for (int e = 0; e < VillageConst.EraCount; e++)
                {
                    byte[] sky = VillagePlaceholderPixels.Sky(e, 4, 64);
                    byte[] hills = VillagePlaceholderPixels.Hills(e, 64, 16);
                    byte[] ground = VillagePlaceholderPixels.Ground(e, 4, 16);
                    assertTrue(sky.Length == 4 * 64 * 4 && hills.Length == 64 * 16 * 4 && ground.Length == 4 * 16 * 4, "Größen " + e);
                    for (int i = 3; i < sky.Length; i += 4) if (sky[i] != 255) { assertTrue(false, "Himmel deckend " + e); break; }
                    for (int i = 3; i < ground.Length; i += 4) if (ground[i] != 255) { assertTrue(false, "Boden deckend " + e); break; }
                    if (e > 0)
                    {
                        assertTrue(!Equal(sky, VillagePlaceholderPixels.Sky(e - 1, 4, 64)), "Himmel anders " + e);
                        assertTrue(!Equal(ground, VillagePlaceholderPixels.Ground(e - 1, 4, 16)), "Boden anders " + e);
                    }
                    // Hügel: unten gefüllt, ganz oben (Oberkante) mindestens an einer Stelle durchsichtig
                    bool bottomFilled = true, topClear = false;
                    for (int x = 0; x < 64; x++)
                    {
                        if (hills[(0 * 64 + x) * 4 + 3] != 255) bottomFilled = false;
                        if (hills[(15 * 64 + x) * 4 + 3] == 0) topClear = true;
                    }
                    assertTrue(bottomFilled && topClear, "Hügel Silhouette " + e);
                }
                byte[] clamp = VillagePlaceholderPixels.Sky(99, 2, 2);
                assertTrue(clamp.Length == 16, "Ära begrenzt, Größe");
                assertTrue(VillagePlaceholderPixels.Sky(0, 0, 0).Length == 4, "Mindestgröße 1x1");
            });

            test("Dorf Platzhalter: Mauer und Rauch", () =>
            {
                int w, h;
                byte[] wall = VillagePlaceholderPixels.Wall(out w, out h);
                assertTrue(wall.Length == w * h * 4 && h > 150, "Mauer hoch");
                // Zinnen: in der obersten Zeile abwechselnd Stein und Lücke
                bool stone = false, gap = false;
                for (int x = 0; x < w; x++) { if (wall[((h - 1) * w + x) * 4 + 3] == 255) stone = true; else gap = true; }
                assertTrue(stone && gap, "Zinnen");
                byte[] puff = VillagePlaceholderPixels.Puff(16);
                assertTrue(puff.Length == 16 * 16 * 4, "Puff Größe");
                assertTrue(puff[(8 * 16 + 8) * 4 + 3] > 200 && puff[3] == 0, "Mitte deckend, Ecke leer");
            });
        }

        static bool Equal(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
