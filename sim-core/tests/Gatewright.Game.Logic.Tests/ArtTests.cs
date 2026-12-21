using System;
using Gatewright.Core;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    public static class ArtTests
    {
        static bool Near(float a, float b, float eps)
        {
            return Math.Abs(a - b) <= eps;
        }

        public static void Run(Action<string, Action> test, Action<bool, string> assertTrue)
        {
            // ---------------------------------------------------------------- Fit und Cover
            test("Art Fit: Contain nimmt den kleineren Faktor, Seitenverhältnis bleibt", () =>
            {
                // 16:9 Gebäude in eine schmale hohe Box: Breite begrenzt
                float s = ArtFit.Contain(16f, 9f, 1.6f, 4f);
                assertTrue(Near(s, 0.1f, 1e-6f), "nach Breite " + s);
                assertTrue(Near(16f * s, 1.6f, 1e-5f) && 9f * s <= 4f, "passt in die Box");
                // Hochformat Mauer in breite flache Box: Höhe begrenzt
                float w = ArtFit.Contain(2f, 3f, 10f, 1.5f);
                assertTrue(Near(w, 0.5f, 1e-6f), "nach Höhe " + w);
                assertTrue(2f * w <= 10f && Near(3f * w, 1.5f, 1e-5f), "passt");
            });

            test("Art Fit: Cover nimmt den größeren Faktor und bedeckt die Box", () =>
            {
                // 720x1280 Ära Bild in eine 9 x 11,2 Szene
                float s = ArtFit.Cover(7.2f, 12.8f, 9f, 11.2f);
                assertTrue(7.2f * s >= 9f - 1e-4f && 12.8f * s >= 11.2f - 1e-4f, "bedeckt");
                assertTrue(Near(s, 1.25f, 1e-5f), "Faktor nach Breite " + s);
                float t = ArtFit.Cover(16f, 9f, 9f, 11.2f);
                assertTrue(Near(t, 11.2f / 9f, 1e-5f), "Querformat nach Höhe " + t);
            });

            test("Art Fit: ungültige Maße ergeben 0", () =>
            {
                assertTrue(ArtFit.Contain(0f, 1f, 1f, 1f) == 0f, "Breite 0");
                assertTrue(ArtFit.Contain(1f, 1f, -1f, 1f) == 0f, "Box negativ");
                assertTrue(ArtFit.Cover(float.NaN, 1f, 1f, 1f) == 0f, "NaN");
                assertTrue(ArtFit.Cover(1f, float.PositiveInfinity, 1f, 1f) == 0f, "unendlich");
                assertTrue(ArtFit.Contain(1f, 1f, 0f, 0f) == 0f, "Box noch nicht gesetzt");
            });

            test("Art Fit: Stufengröße 0,7 bis 1, monoton", () =>
            {
                assertTrue(Near(ArtFit.StageScale(1), ArtFit.MinStageScale, 1e-6f), "Stufe 1");
                assertTrue(Near(ArtFit.StageScale(5), 1f, 1e-6f), "Stufe 5");
                assertTrue(Near(ArtFit.StageScale(0), 1f, 1e-6f), "Bauplatz");
                assertTrue(Near(ArtFit.StageScale(99), 1f, 1e-6f) && Near(ArtFit.StageScale(-2), 1f, 1e-6f), "begrenzt");
                for (int s = 2; s <= 5; s++) assertTrue(ArtFit.StageScale(s) > ArtFit.StageScale(s - 1), "steigt " + s);
            });

            // ---------------------------------------------------------------- Mauer Stufen
            test("Mauer Stufen: Grenzwerte und Monotonie", () =>
            {
                assertTrue(WallStages.StageFor(0) == 1, "Start Stufe 1");
                assertTrue(WallStages.StageFor(-5) == 1, "negativ");
                for (int s = 2; s <= 5; s++)
                {
                    int t = WallStages.Thresholds[s - 1];
                    assertTrue(WallStages.StageFor(t) == s, "genau Schwelle " + s);
                    assertTrue(WallStages.StageFor(t - 1) == s - 1, "eins darunter " + s);
                }
                assertTrue(WallStages.StageFor(int.MaxValue) == 5, "riesig");
                int prev = 1;
                for (int lw = 0; lw <= 100; lw++) { int st = WallStages.StageFor(lw); assertTrue(st >= prev && st <= 5, "monoton " + lw); prev = st; }
            });

            test("Mauer Stufen: Modell liest GameState.Lw und meldet Änderung", () =>
            {
                var g = new GameState(new GatewrightParams(), new EraParams());
                var m = new VillageModel();
                m.Refresh(g);
                assertTrue(m.WallStage == 1 && m.WallLevel == 0, "Start");
                assertTrue(!m.Refresh(g), "keine Änderung");
                g.Lw = 4;
                assertTrue(!m.Refresh(g) && m.WallLevel == 4, "gleiche Stufe");
                g.Lw = 15;
                assertTrue(m.Refresh(g) && m.WallStage == 3, "Stufe 3");
                assertTrue(g.Lw == 15, "GameState unverändert");
                assertTrue(VillageModel.Build(null).WallStage == 1, "null sicher");
            });

            // ---------------------------------------------------------------- Layout Boxen
            test("Dorf Layout: Gebäude Box passt zwischen die Bauplätze, Mauer Box hochformatig und sichtbar", () =>
            {
                float[][] sizes = { new[] { 1080f, 1920f }, new[] { 1170f, 2532f }, new[] { 750f, 1334f }, new[] { 1640f, 2360f }, new[] { 1920f, 1080f } };
                foreach (float[] sz in sizes)
                {
                    var g = VillageLayout.Compute(sz[0], sz[1]);
                    string k = sz[0] + "x" + sz[1];
                    // Zwei Reihen: innerhalb einer Reihe überlappen die Boxen nicht (früher: Breite kleiner als Platzabstand).
                    for (int i = 0; i < 5; i++)
                        for (int j = i + 1; j < 5; j++)
                        {
                            if (g.SlotRow[i] != g.SlotRow[j]) continue;
                            WorldRect a = VillageLayout.SlotBox(g, i), b = VillageLayout.SlotBox(g, j);
                            assertTrue(a.X1 < b.X0 || b.X1 < a.X0, "Gebäude einer Reihe überlappen nicht " + k + "/" + i + "/" + j);
                        }
                    for (int i = 0; i < 5; i++)
                    {
                        WorldRect r = VillageLayout.SlotBox(g, i);
                        assertTrue(g.SlotH[i] > 0f && r.Y1 < g.Top, "Gebäude oben sichtbar " + k + "/" + i);
                        assertTrue(r.X1 < VillageLayout.WallBox(g).X0, "Gebäude vor der Mauer " + k + "/" + i);
                        // 16:9 Gebäude füllt die Breite, Höhe passt
                        float s = ArtFit.Contain(16f, 9f, g.SlotW[i], g.SlotH[i]);
                        assertTrue(Near(16f * s, g.SlotW[i], 1e-4f), "16:9 nach Breite " + k + "/" + i);
                    }
                    assertTrue(g.WallMaxHeight > g.WallMaxWidth, "Mauer hochformatig " + k);
                    assertTrue(g.WallX + g.WallMaxWidth * 0.5f <= g.Right + 1e-4f, "Mauer rechts im Bild " + k);
                    assertTrue(g.BuildingBaseY + g.WallMaxHeight < g.Top, "Mauer oben sichtbar " + k);
                }
            });

            // ---------------------------------------------------------------- Import Regeln
            test("Art Import: Bildart aus dem Ordner, Reference und _src ausgeschlossen", () =>
            {
                assertTrue(ArtImportRules.KindOf("Assets/Gatewright/Art/Buildings/Farm_1.png") == ArtKind.Building, "Gebäude");
                assertTrue(ArtImportRules.KindOf("Assets/Gatewright/Art/Wall/Wall_3.png") == ArtKind.Wall, "Mauer");
                assertTrue(ArtImportRules.KindOf("Assets/Gatewright/Art/Eras/Era_2.png") == ArtKind.Era, "Ära");
                assertTrue(ArtImportRules.KindOf("Assets/Gatewright/Art/Ui/WoodPanel.png") == ArtKind.Ui, "UI");
                assertTrue(ArtImportRules.KindOf("Assets/Gatewright/Art/Icons/A_farm.png") == ArtKind.Icon, "Symbol");
                assertTrue(ArtImportRules.KindOf("Assets/Gatewright/Art/Sheets/Enemy_orc.PNG") == ArtKind.Sheet, "Sheet, Endung groß");
                assertTrue(ArtImportRules.KindOf("Assets/Gatewright/Art/Reference/StyleTarget_UI_a.png") == ArtKind.None, "Reference");
                assertTrue(ArtImportRules.KindOf("Assets/Gatewright/Art/Buildings/_src/Farm_1.png") == ArtKind.None, "_src");
                assertTrue(ArtImportRules.KindOf("Assets/Gatewright/Art/Ui/slices.json") == ArtKind.None, "json");
                assertTrue(ArtImportRules.KindOf("Assets/Other/Farm_1.png") == ArtKind.None, "außerhalb");
                assertTrue(ArtImportRules.KindOf(null) == ArtKind.None, "null");
                assertTrue(ArtImportRules.KindOf("Assets\\Gatewright\\Art\\Wall\\Wall_1.png") == ArtKind.Wall, "Backslash");
            });

            test("Art Import: Vorgaben je Bildart", () =>
            {
                ArtImportSpec b = ArtImportRules.SpecFor(ArtKind.Building);
                ArtImportSpec w = ArtImportRules.SpecFor(ArtKind.Wall);
                ArtImportSpec e = ArtImportRules.SpecFor(ArtKind.Era);
                ArtImportSpec u = ArtImportRules.SpecFor(ArtKind.Ui);
                assertTrue(b.PivotBottom && w.PivotBottom && !e.PivotBottom && !u.PivotBottom, "Pivot unten nur für Szene Objekte");
                assertTrue(u.UseSlices && !e.UseSlices && !b.UseSlices, "Border nur für UI");
                assertTrue(b.PixelsPerUnit > 0f && w.PixelsPerUnit > 0f && e.PixelsPerUnit > 0f, "PPU gesetzt");
                assertTrue(u.MaxTextureSize >= 1280, "UI nicht verkleinert");
                // Natürliche Größe eines 1280 breiten Gebäudes liegt nahe der Bauplatzbreite (Skalierung nahe 1)
                var g = VillageLayout.Compute(1080, 1920);
                float natural = 1100f / b.PixelsPerUnit;
                float ratio = g.SlotWidth / natural;
                // Zwei Reihen: vorne größer (früher Obergrenze 1.5 für die eine Reihe), hinten mal BackRowScale.
                assertTrue(ratio > 0.6f && ratio < 2.0f, "Gebäude Skalierung nahe 1: " + ratio);
            });

            test("Art Import: Dateinamen und Zahlen", () =>
            {
                assertTrue(ArtImportRules.BuildingFile(BuildingId.Keep, 5) == "Keep_5", "Keep_5");
                assertTrue(ArtImportRules.WallFile(2) == "Wall_2", "Wall_2");
                assertTrue(ArtImportRules.EraFile(0) == "Era_1", "Era_1");
                assertTrue(ArtImportRules.BaseName("Assets/Gatewright/Art/Ui/WoodPanel.png") == "WoodPanel", "BaseName");
                string n; int k;
                assertTrue(ArtImportRules.TrySplitIndexed("Defender_12", out n, out k) && n == "Defender" && k == 12, "Defender_12");
                assertTrue(!ArtImportRules.TrySplitIndexed("Enemy_orc", out n, out k), "kein Index");
                assertTrue(!ArtImportRules.TrySplitIndexed("Wall_", out n, out k) && !ArtImportRules.TrySplitIndexed("", out n, out k), "leer");
            });

            test("Art Import: Symbole nach Namen", () =>
            {
                assertTrue(ArtImportRules.IconName("A_farm") == "farm" && ArtImportRules.IconName("B_Shop") == "Shop" && ArtImportRules.IconName("coin") == "coin", "Präfix");
                assertTrue(ArtImportRules.BuildingIconIndex("A_farm") == 0, "farm");
                assertTrue(ArtImportRules.BuildingIconIndex("A_Quarry") == 1, "Quarry");
                assertTrue(ArtImportRules.BuildingIconIndex("B_anvil") == 2, "anvil");
                assertTrue(ArtImportRules.BuildingIconIndex("A_market") == 3, "market");
                assertTrue(ArtImportRules.BuildingIconIndex("A_castle") == 4, "castle");
                assertTrue(ArtImportRules.BuildingIconIndex("A_coin") == -1, "coin keiner");
                assertTrue(ArtImportRules.TabIconIndex("B_village") == 0, "village");
                assertTrue(ArtImportRules.TabIconIndex("B_shield") == 1, "shield");
                assertTrue(ArtImportRules.TabIconIndex("A_hourglass") == 2, "hourglass");
                assertTrue(ArtImportRules.TabIconIndex("A_chest") == 3, "chest");
                assertTrue(ArtImportRules.TabIconIndex("A_gem") == -1, "gem keiner");
            });

            test("Art Import: slices.json lesen", () =>
            {
                string json = "{ \"WoodPanel\": {\"border\": [40, 38, 40, 42]},\n \"BuyButton.png\":{\"border\":[24.5,20,24.5,20], \"note\": \"x\"},"
                            + " \"TopBar\": {\"other\": [1,2], \"border\": [10,0,10,0]}, \"Bad\": {\"border\": [1,2,3]}, \"Neg\": {\"border\": [-1,0,0,0]} }";
                var d = ArtImportRules.ParseSlices(json);
                assertTrue(d.Count == 3, "drei gültige Einträge, ist " + d.Count);
                assertTrue(d["WoodPanel"][0] == 40f && d["WoodPanel"][1] == 38f && d["WoodPanel"][3] == 42f, "Reihenfolge l, b, r, t");
                assertTrue(d.ContainsKey("BuyButton") && Near(d["BuyButton"][0], 24.5f, 1e-6f), "Endung entfernt, Komma Zahl");
                assertTrue(d["TopBar"][2] == 10f, "andere Felder übersprungen");
                assertTrue(ArtImportRules.ParseSlices("").Count == 0 && ArtImportRules.ParseSlices(null).Count == 0, "leer");
                assertTrue(ArtImportRules.ParseSlices("{\"A\":{\"border\":[1,2,").Count == 0, "kaputt wirft nicht");
                assertTrue(ArtImportRules.ParseSlices("[1,2]").Count == 0, "kein Objekt");
            });

            // ---------------------------------------------------------------- UI Bildmodus
            test("UI Bildmodus: Border ergibt Sliced, sonst seitentreu", () =>
            {
                assertTrue(UiImageModes.For(0f, 0f, 0f, 0f) == UiImageMode.PreserveAspect, "ohne Border");
                assertTrue(UiImageModes.For(12f, 0f, 0f, 0f) == UiImageMode.Sliced, "links");
                assertTrue(UiImageModes.For(0f, 0f, 0f, 3f) == UiImageMode.Sliced, "oben");
            });
        }
    }
}
