using System;
using Gatewright.Core;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    /// <summary>Tests der reinen Logik des neuen UI Geruests (Game/Ui/Logic).</summary>
    public static class UiLogicTests
    {
        static bool Near(float a, float b, float eps) { return Math.Abs(a - b) <= eps; }

        static GameState NewState()
        {
            var g = new GameState(new GatewrightParams(), new EraParams());
            g.PlayerMode = true;
            return g;
        }

        static bool NoDash(string s)
        {
            return s != null && !s.Contains("-") && !s.Contains("\u2013") && !s.Contains("\u2014");
        }

        public static void Run(Action<string, Action> test, Action<bool, string> ok)
        {
            // ---------------------------------------------------------------- Canvas und Safe Area
            test("UI Canvas: Referenz gibt Scale 1", () =>
            {
                ok(Near(CanvasMath.Scale(1170f, 2532f), 1f, 1e-5f), "scale ref");
                float w, h; CanvasMath.CanvasSize(1170f, 2532f, out w, out h);
                ok(Near(w, 1170f, 0.01f) && Near(h, 2532f, 0.01f), "size ref");
            });
            test("UI Canvas: andere Bildschirme behalten das Seitenverhaeltnis", () =>
            {
                float[][] screens = { new[] { 1080f, 1920f }, new[] { 750f, 1334f }, new[] { 1290f, 2796f }, new[] { 2048f, 2732f } };
                foreach (var s in screens)
                {
                    float w, h; CanvasMath.CanvasSize(s[0], s[1], out w, out h);
                    ok(Near(w / h, s[0] / s[1], 1e-4f), "aspect " + s[0]);
                    ok(w > 0f && h > 0f, "positiv");
                }
                // Match 0,5 liegt zwischen reiner Breite und reiner Hoehe
                float sc = CanvasMath.Scale(1080f, 1920f);
                float sw = 1080f / 1170f, sh = 1920f / 2532f;
                ok(sc >= Math.Min(sw, sh) - 1e-5f && sc <= Math.Max(sw, sh) + 1e-5f, "zwischen");
                ok(Near(sc, (float)Math.Sqrt(sw * sh), 1e-4f), "geometrisches Mittel bei 0,5");
            });
            test("UI Canvas: ungueltige Eingaben", () =>
            {
                ok(CanvasMath.Scale(0f, 0f) == 1f, "0");
                ok(CanvasMath.Scale(float.NaN, 100f) == 1f, "NaN");
                ok(CanvasMath.Scale(-5f, 100f) == 1f, "negativ");
            });
            test("UI Safe Area: Insets aus Unity Rechteck", () =>
            {
                var i = SafeAreaMath.Insets(1170f, 2532f, 0f, 102f, 1170f, 2532f - 102f - 177f);
                ok(Near(i.Top, 177f, 0.01f) && Near(i.Bottom, 102f, 0.01f), "top bottom");
                ok(i.Left == 0f && i.Right == 0f, "seiten");
                var full = SafeAreaMath.Insets(1170f, 2532f, 0f, 0f, 1170f, 2532f);
                ok(full.Top == 0f && full.Bottom == 0f, "voll");
            });
            test("UI Safe Area: ungueltig gibt 0", () =>
            {
                var a = SafeAreaMath.Insets(0f, 0f, 0f, 0f, 0f, 0f);
                var b = SafeAreaMath.Insets(1170f, 2532f, float.NaN, 0f, 10f, 10f);
                var c = SafeAreaMath.Insets(1170f, 2532f, -50f, -50f, 5000f, 9000f);
                ok(a.Top == 0f && a.Bottom == 0f && a.Left == 0f && a.Right == 0f, "screen 0");
                ok(b.Top == 0f && b.Bottom == 0f, "NaN");
                ok(c.Top >= 0f && c.Bottom >= 0f && c.Left >= 0f && c.Right >= 0f, "nie negativ");
            });

            // ---------------------------------------------------------------- Layout
            test("UI Layout: Referenz, Szene ca. 70 Prozent", () =>
            {
                var l = UiLayoutCalc.Compute(1170f, 2532f, 0f, 0f);
                ok(l.SceneFraction >= 0.68f && l.SceneFraction <= 0.72f, "Szene " + l.SceneFraction);
                ok(l.TopBar.Y == 0f && l.TopBar.H == UiMetrics.TopBarH, "obere Leiste");
                ok(Near(l.TabBar.Bottom, 2532f, 0.01f), "Tab Leiste unten");
                ok(Near(l.Panel.Bottom, l.TabBar.Y, 0.01f), "Panel liegt auf der Tab Leiste");
                ok(!l.Scene.Overlaps(l.Panel) && !l.Scene.Overlaps(l.TabBar), "Szene frei von Panel und Tabs");
                ok(Near(l.Scene.Bottom, l.Panel.Y, 0.01f), "Szene reicht bis zum Panel");
                ok(!l.Panel.Overlaps(l.TabBar), "Panel und Tabs ueberlappen nicht");
            });
            test("UI Layout: Viewport zeigt genau drei Zeilen im Panel", () =>
            {
                var l = UiLayoutCalc.Compute(1170f, 2532f, 0f, 0f);
                ok(l.Panel.Contains(l.Viewport), "Viewport im Panel");
                float three = 3f * UiMetrics.RowH + 2f * UiMetrics.RowGap;
                ok(Near(l.Viewport.H, three, 0.01f), "Hoehe drei Zeilen");
                ok(UiLayoutCalc.ContentHeight(3) <= l.Viewport.H + 0.01f, "drei Zeilen passen");
                ok(UiLayoutCalc.ContentHeight(4) > l.Viewport.H, "vier Zeilen scrollen");
            });
            test("UI Layout: vier Tabs decken die Breite ab", () =>
            {
                var l = UiLayoutCalc.Compute(1170f, 2532f, 0f, 34f * 3f);
                ok(l.Tabs.Length == 4, "vier");
                float sum = 0f;
                for (int i = 0; i < 4; i++)
                {
                    sum += l.Tabs[i].W;
                    ok(l.TabBar.Contains(l.Tabs[i]), "Tab " + i + " in Leiste");
                    if (i > 0) ok(!l.Tabs[i - 1].Overlaps(l.Tabs[i]) && Near(l.Tabs[i - 1].Right, l.Tabs[i].X, 0.01f), "lueckenlos " + i);
                }
                ok(Near(sum, 1170f, 0.01f), "Summe Breite");
                ok(Near(l.Tabs[0].H, UiMetrics.TabBarH, 0.01f), "Tab Hoehe ohne Home Balken");
            });
            test("UI Layout: Notch und Home Balken", () =>
            {
                var l = UiLayoutCalc.Compute(1170f, 2532f, 177f, 102f);
                ok(Near(l.TopBar.H, 177f + UiMetrics.TopBarH, 0.01f), "obere Leiste reicht hinter die Notch");
                ok(Near(l.TopBarContent.Y, 177f, 0.01f) && Near(l.TopBarContent.H, UiMetrics.TopBarH, 0.01f), "Inhalt unter der Notch");
                ok(Near(l.TabBar.H, UiMetrics.TabBarH + 102f, 0.01f), "Tab Leiste reicht hinter den Home Balken");
                ok(l.SceneFraction > 0.62f, "Szene bleibt gross " + l.SceneFraction);
                ok(l.Sheet.Bottom == 2532f && Near(l.Sheet.H, UiMetrics.SheetContentH + 102f, 0.01f), "Sheet unten");
            });
            test("UI Layout: viele Bildschirme, nichts rutscht heraus", () =>
            {
                float[][] screens = { new[] { 750f, 1334f }, new[] { 1080f, 1920f }, new[] { 1170f, 2532f }, new[] { 1179f, 2556f },
                    new[] { 1290f, 2796f }, new[] { 1284f, 2778f }, new[] { 2048f, 2732f } };
                foreach (var s in screens)
                {
                    float w, h; CanvasMath.CanvasSize(s[0], s[1], out w, out h);
                    float sc = CanvasMath.Scale(s[0], s[1]);
                    var l = UiLayoutCalc.Compute(w, h, 59f * 3f / sc * 0.5f, 34f * 3f / sc * 0.5f);
                    var all = new UiRect(0f, 0f, w, h);
                    ok(all.Contains(l.Panel) && all.Contains(l.TabBar) && all.Contains(l.TopBar) && all.Contains(l.Viewport), "in Canvas " + s[0] + "x" + s[1]);
                    ok(l.Scene.H > 0f && l.SceneFraction >= 0.5f, "Szene " + s[0] + "x" + s[1] + " = " + l.SceneFraction);
                    ok(l.Panel.Y >= l.TopBar.Bottom - 0.01f || l.SceneFraction < 0.5f, "Panel unter oberer Leiste " + s[0]);
                    ok(!l.Panel.Overlaps(l.TabBar), "Panel Tabs " + s[0]);
                    ok(l.Page.H > 0f && Near(l.Page.Bottom, l.TabBar.Y, 0.01f), "Seite " + s[0]);
                }
            });
            test("UI Layout: ungueltige Groessen fallen auf Referenz", () =>
            {
                var l = UiLayoutCalc.Compute(float.NaN, -1f, float.NaN, -5f);
                ok(l.CanvasW == 1170f && l.CanvasH == 2532f, "Referenz");
                ok(l.TopBar.H == UiMetrics.TopBarH && l.TabBar.H == UiMetrics.TabBarH, "keine negativen Insets");
            });
            test("UI Layout: Zeilenzahl 0 bis 5, Scroll", () =>
            {
                ok(UiLayoutCalc.ContentHeight(0) == 0f, "0");
                ok(UiLayoutCalc.ContentHeight(-3) == 0f, "negativ");
                ok(Near(UiLayoutCalc.ContentHeight(1), UiMetrics.RowH, 0.01f), "1");
                ok(Near(UiLayoutCalc.ContentHeight(5), 5f * UiMetrics.RowH + 4f * UiMetrics.RowGap, 0.01f), "5");
                ok(UiLayoutCalc.ContentHeight(99) == UiLayoutCalc.ContentHeight(5), "Deckel bei 5");
                ok(!UiLayoutCalc.NeedsScroll(3) && UiLayoutCalc.NeedsScroll(4) && UiLayoutCalc.NeedsScroll(5), "Scroll ab 4");
                ok(UiLayoutCalc.RowTop(0) == 0f && Near(UiLayoutCalc.RowTop(2), 2f * (UiMetrics.RowH + UiMetrics.RowGap), 0.01f), "RowTop");
            });
            test("UI Layout: Zeile Icon, Text, Knopf ohne Ueberlappung", () =>
            {
                float rowW = 1170f - 2f * UiMetrics.PanelPadSide;
                var r = UiLayoutCalc.Row(rowW);
                var row = new UiRect(0f, 0f, rowW, UiMetrics.RowH);
                ok(row.Contains(r.Icon) && row.Contains(r.Text) && row.Contains(r.Button), "alles in der Zeile");
                ok(!r.Icon.Overlaps(r.Text) && !r.Text.Overlaps(r.Button) && !r.Icon.Overlaps(r.Button), "keine Ueberlappung");
                ok(r.Icon.X < r.Text.X && r.Text.X < r.Button.X, "links Icon, Mitte Text, rechts Knopf");
                ok(r.Text.W > 300f, "Text hat Platz " + r.Text.W);
                ok(r.Button.H >= 88f, "Knopf gross genug zum Tippen");
                // schmale Zeile (kleiner Bildschirm) bleibt gueltig
                var narrow = UiLayoutCalc.Row(900f);
                ok(narrow.Text.W > 100f && !narrow.Text.Overlaps(narrow.Button), "schmal");
            });
            test("UI Layout: Sheet Innenaufbau", () =>
            {
                var s = UiLayoutCalc.Sheet(1170f);
                var sheet = new UiRect(0f, 0f, 1170f, UiMetrics.SheetContentH);
                UiRect[] parts = { s.Handle, s.Title, s.Close, s.CurrentCard, s.Arrow, s.NextCard, s.Upgrade, s.Manager };
                foreach (var p in parts) ok(sheet.Contains(p), "im Sheet");
                for (int a = 0; a < parts.Length; a++)
                    for (int b = a + 1; b < parts.Length; b++)
                        ok(!parts[a].Overlaps(parts[b]), "Teile " + a + " und " + b);
                ok(s.CurrentCard.X < s.NextCard.X, "aktuell links, naechste rechts");
                ok(s.Upgrade.Y < s.Manager.Y, "Ausbauen vor Manager");
                ok(s.Upgrade.H >= 88f && s.Manager.H >= 88f, "Knoepfe gross genug");
                ok(sheet.H - s.Manager.Bottom >= UiMetrics.SheetMargin - 0.01f, "Rand unten");
            });

            test("UI Layout: obere Leiste Muenze, Gold, Einkommen, Welle ohne Ueberlappung", () =>
            {
                foreach (float w in new[] { 900f, 1080f, 1170f, 1290f, 1600f })
                {
                    var t = UiLayoutCalc.TopBar(w);
                    var bar = new UiRect(0f, 0f, w, UiMetrics.TopBarH);
                    UiRect[] parts = { t.Coin, t.Gold, t.Income, t.Wave, t.Gear };
                    foreach (var p in parts) ok(bar.Contains(p), "in der Leiste w=" + w);
                    for (int a = 0; a < parts.Length; a++)
                        for (int b = a + 1; b < parts.Length; b++)
                            ok(!parts[a].Overlaps(parts[b]), "Teile " + a + "/" + b + " w=" + w);
                    ok(t.Coin.X < t.Gold.X && t.Gold.X < t.Income.X && t.Income.X < t.Wave.X, "Reihenfolge links nach rechts w=" + w);
                    ok(t.Gold.W > 250f, "Gold hat Platz w=" + w + " " + t.Gold.W);
                }
            });
            test("UI Layout: Aera Seite", () =>
            {
                var e = UiLayoutCalc.EraPage(1170f);
                var page = new UiRect(0f, 0f, 1170f, UiLayoutCalc.EraPageNeededH);
                UiRect[] parts = { e.Title, e.SealCard, e.Button, e.Hint, e.KeepCard, e.ResetCard };
                foreach (var p in parts) ok(page.Contains(p), "auf der Seite");
                for (int a = 0; a < parts.Length; a++)
                    for (int b = a + 1; b < parts.Length; b++)
                        ok(!parts[a].Overlaps(parts[b]), "Teile " + a + "/" + b);
                ok(e.Button.H >= 88f, "Gold Knopf gross genug");
                // Seitenhoehe auf allen Referenzgeraeten ausreichend
                float[][] screens = { new[] { 750f, 1334f }, new[] { 1170f, 2532f }, new[] { 2048f, 2732f } };
                foreach (var sc in screens)
                {
                    float cw, ch; CanvasMath.CanvasSize(sc[0], sc[1], out cw, out ch);
                    var l = UiLayoutCalc.Compute(cw, ch, 177f, 102f);
                    ok(l.Page.H >= UiLayoutCalc.EraPageNeededH, "Seite hoch genug " + sc[0] + ": " + l.Page.H);
                }
            });

            // ---------------------------------------------------------------- Knopf, Palette
            test("UI Kaufen: leistbar", () =>
            {
                ok(BuyLogic.CanAfford(100, 100), "gleich");
                ok(BuyLogic.CanAfford(100.5, 100), "mehr");
                ok(!BuyLogic.CanAfford(99.999, 100), "weniger");
                ok(BuyLogic.CanAfford(0, 0), "gratis");
                ok(!BuyLogic.CanAfford(double.NaN, 1), "NaN Gold");
                ok(!BuyLogic.CanAfford(1, double.NaN), "NaN Kosten");
                ok(!BuyLogic.CanAfford(1e300, double.PositiveInfinity), "unendliche Kosten");
                ok(!BuyLogic.CanAfford(1, -5), "negative Kosten");
                ok(BuyLogic.CanAfford(1e300, 1e299), "grosse Zahlen");
            });
            test("UI Kaufen: Zustand und Druck", () =>
            {
                ok(BuyLogic.Visual(true, false) == ButtonVisual.Normal, "normal");
                ok(BuyLogic.Visual(true, true) == ButtonVisual.Pressed, "gedrueckt");
                ok(BuyLogic.Visual(false, false) == ButtonVisual.Disabled, "deaktiviert");
                ok(BuyLogic.Visual(false, true) == ButtonVisual.Disabled, "deaktiviert gewinnt");
                ok(BuyLogic.ScaleFor(ButtonVisual.Pressed) < 1f && BuyLogic.ScaleFor(ButtonVisual.Pressed) > 0.9f, "leichtes Eindruecken");
                ok(BuyLogic.ScaleFor(ButtonVisual.Normal) == 1f && BuyLogic.ScaleFor(ButtonVisual.Disabled) == 1f, "sonst 1");
            });
            test("UI Palette: Hex Werte laut Vorgabe", () =>
            {
                var g = Rgba.FromHex(0xE0B24A);
                ok(Near(g.R, 224f / 255f, 1e-5f) && Near(g.G, 178f / 255f, 1e-5f) && Near(g.B, 74f / 255f, 1e-5f) && g.A == 1f, "Gold");
                ok(Near(UiPalette.Buy.G, 191f / 255f, 1e-5f), "Gruen");
                ok(Near(UiPalette.WoodDark.R, 27f / 255f, 1e-5f) && Near(UiPalette.Wood.R, 36f / 255f, 1e-5f), "Braun");
                ok(Near(UiPalette.Text.R, 244f / 255f, 1e-5f) && Near(UiPalette.Muted.R, 201f / 255f, 1e-5f), "Text");
                ok(Near(UiPalette.TopBarFill.A, 0.72f, 1e-5f), "halbtransparent");
            });
            test("UI Palette: Knopf Farben und Kontrast", () =>
            {
                Rgba f, t;
                UiPalette.BuyColors(ButtonVisual.Normal, out f, out t);
                ok(Rgba.Contrast(f, t) >= 4.5f, "normal lesbar " + Rgba.Contrast(f, t));
                ok(Near(f.G, UiPalette.Buy.G, 1e-6f), "normal ist Gruen");
                var normalFill = f;
                UiPalette.BuyColors(ButtonVisual.Pressed, out f, out t);
                ok(Rgba.Contrast(f, t) >= 4.5f, "gedrueckt lesbar");
                ok(f.G < normalFill.G, "gedrueckt dunkler");
                UiPalette.BuyColors(ButtonVisual.Disabled, out f, out t);
                ok(Rgba.Contrast(f, t) >= 3f, "deaktiviert noch erkennbar " + Rgba.Contrast(f, t));
                ok(!(Near(f.R, UiPalette.Buy.R, 0.05f) && Near(f.G, UiPalette.Buy.G, 0.05f)), "deaktiviert nicht gruen");
                UiPalette.GoldColors(ButtonVisual.Normal, out f, out t);
                ok(Rgba.Contrast(f, t) >= 4.5f && Near(f.R, UiPalette.Gold.R, 1e-6f), "Gold Knopf");
                ok(Rgba.Contrast(UiPalette.Text, UiPalette.Wood) >= 7f, "Text auf Holz");
                ok(Rgba.Contrast(UiPalette.Muted, UiPalette.Wood) >= 4.5f, "gedaempfter Text auf Holz");
            });
            test("UI Palette: Knopf Text auf gemalter Grafik", () =>
            {
                Rgba f, t;
                UiPalette.BuyColors(ButtonVisual.Normal, out f, out t);
                ok(UiPalette.ButtonText(ButtonVisual.Normal, t, false).Equals(t), "ohne Grafik unveraendert");
                Rgba onArt = UiPalette.ButtonText(ButtonVisual.Normal, t, true);
                ok(onArt.Equals(UiPalette.Text), "mit Grafik helle Schrift");
                // Mittelton des gemalten gruenen Kaufknopfs (Art/Ui/BuyButton.png), grob gemessen.
                Rgba paintedGreen = Rgba.FromHex(0x2E4F2A);
                ok(Rgba.Contrast(paintedGreen, onArt) >= 4.5f, "lesbar auf Gruen " + Rgba.Contrast(paintedGreen, onArt));
                ok(UiPalette.ButtonText(ButtonVisual.Pressed, t, true).Equals(UiPalette.Text), "gedrueckt hell");
                ok(UiPalette.ButtonText(ButtonVisual.Disabled, t, true).Equals(UiPalette.DisabledText), "deaktiviert gedaempft");
            });

            // ---------------------------------------------------------------- Tween, Sheet
            test("UI Tween: Easing Randwerte", () =>
            {
                foreach (Ease e in new[] { Ease.Linear, Ease.OutCubic, Ease.InCubic, Ease.OutBack })
                {
                    ok(Near(Easing.Apply(e, 0f), 0f, 1e-5f), "0 " + e);
                    ok(Near(Easing.Apply(e, 1f), 1f, 1e-5f), "1 " + e);
                    ok(Near(Easing.Apply(e, float.NaN), 0f, 1e-5f), "NaN " + e);
                }
                ok(Easing.Apply(Ease.OutCubic, 0.5f) > 0.5f && Easing.Apply(Ease.InCubic, 0.5f) < 0.5f, "Richtung");
            });
            test("UI Tween: laeuft zum Ziel, monoton, endet genau", () =>
            {
                var t = new TweenState();
                t.Start(10f, 20f, 0.5f, Ease.OutCubic);
                ok(t.Running && t.Value == 10f, "Start");
                float prev = t.Value;
                for (int i = 0; i < 100 && t.Running; i++)
                {
                    float v = t.Advance(0.01f);
                    ok(v >= prev - 1e-6f && v <= 20f + 1e-6f, "monoton");
                    prev = v;
                }
                ok(!t.Running && t.Value == 20f, "Ende genau " + t.Value);
            });
            test("UI Tween: Sonderfaelle", () =>
            {
                var t = new TweenState();
                t.Start(0f, 5f, 0f, Ease.Linear);
                ok(!t.Running && t.Value == 5f, "Dauer 0 springt");
                t.Start(0f, 1f, 1f, Ease.Linear);
                t.Advance(float.NaN); t.Advance(-1f); t.Advance(0f);
                ok(t.Value == 0f && t.Running, "NaN, negativ, 0 aendern nichts");
                t.Advance(100f);
                ok(t.Value == 1f && !t.Running, "riesiger dt");
                t.Start(float.NaN, float.PositiveInfinity, -2f, Ease.Linear);
                ok(!float.IsNaN(t.Value) && !float.IsInfinity(t.Value), "ungueltige Werte");
                t.Snap(3f);
                ok(t.Value == 3f && !t.Running, "Snap");
                t.Start(0f, 10f, 1f, Ease.Linear);
                t.Advance(0.5f);
                t.RetargetTo(0f, 1f, Ease.Linear);
                ok(Near(t.Value, 5f, 1e-4f), "Retarget startet beim aktuellen Wert");
            });
            test("UI Sheet: oeffnet und schliesst sanft", () =>
            {
                var s = new SheetState();
                ok(!s.Visible && s.Progress == 0f, "anfangs zu");
                ok(s.OffsetDown(900f) == 900f && s.ScrimAlpha(0.5f) == 0f, "anfangs unten");
                s.Open();
                ok(s.Visible && s.WantsOpen, "sichtbar");
                s.Advance(SheetState.OpenSeconds * 0.5f);
                ok(s.Progress > 0f && s.Progress < 1f && s.Animating, "unterwegs");
                float mid = s.Progress;
                s.Advance(SheetState.OpenSeconds);
                ok(s.Progress == 1f && !s.Animating, "offen");
                ok(s.OffsetDown(900f) == 0f && Near(s.ScrimAlpha(0.45f), 0.45f, 1e-5f), "offen: Offset 0");
                ok(mid < 1f, "Mitte vor Ende");
                s.Close();
                ok(!s.WantsOpen && s.Visible, "schliesst, noch sichtbar");
                s.Advance(SheetState.CloseSeconds + 0.01f);
                ok(s.Progress == 0f && !s.Visible, "zu");
            });
            test("UI Sheet: Umkehren mitten in der Bewegung ohne Sprung", () =>
            {
                var s = new SheetState();
                s.Open();
                s.Advance(0.1f);
                float p = s.Progress;
                s.Close();
                ok(Near(s.Progress, p, 1e-6f), "kein Sprung");
                s.Advance(0.01f);
                ok(s.Progress < p, "faellt");
                s.Open();
                float q = s.Progress;
                s.Advance(0.01f);
                ok(s.Progress > q, "steigt wieder");
                // doppeltes Open und Close ist harmlos
                var t = new SheetState();
                t.Close();
                ok(!t.Visible, "Close auf geschlossenem Sheet");
                t.Open(); t.Open();
                t.Advance(5f);
                ok(t.Progress == 1f, "doppelt Open");
            });

            // ---------------------------------------------------------------- Tabs
            test("UI Tabs: Auswahl", () =>
            {
                var m = new UiTabsModel();
                ok(m.Active == UiTab.Dorf && m.IsActive(UiTab.Dorf), "Start Dorf");
                ok(!m.Select(UiTab.Dorf), "gleicher Tab aendert nichts");
                ok(m.Select(UiTab.Aera) && m.Active == UiTab.Aera && !m.IsActive(UiTab.Dorf), "Aera");
                ok(!m.Select((UiTab)9) && m.Active == UiTab.Aera, "ungueltig ignoriert");
                ok(UiTabsModel.FromIndex(3) == UiTab.Shop && UiTabsModel.FromIndex(-1) == UiTab.Dorf && UiTabsModel.FromIndex(4) == UiTab.Dorf, "FromIndex");
                ok(UiTabsModel.Count == 4 && UiLayoutCalc.TabCount == 4, "vier Tabs");
            });

            // ---------------------------------------------------------------- Texte
            test("UI Texte: Tabs und Muster", () =>
            {
                ok(GameTexts.TabLabel(0) == "Dorf" && GameTexts.TabLabel(1) == "Mauer" && GameTexts.TabLabel(2) == "Ära" && GameTexts.TabLabel(3) == "Shop", "Tab Namen");
                ok(GameTexts.TabLabel(-1) == "" && GameTexts.TabLabel(4) == "", "ausserhalb");
                ok(GameTexts.EraBegin(2) == "Ära 2 beginnen", "Ära 2 beginnen");
                ok(GameTexts.LevelText(7) == "Stufe 7", "Stufe");
                ok(GameTexts.IncomePerSecond(1200) == "+1,2K/s", "Einkommen " + GameTexts.IncomePerSecond(1200));
                ok(GameTexts.SheetUpgrade == "Ausbauen" && GameTexts.SheetHireManager == "Manager anstellen", "Sheet Knoepfe");
            });
            test("UI Texte: keine Gedankenstriche und keine Bindestriche", () =>
            {
                string[] all = { GameTexts.BuyLabel, GameTexts.SheetUpgrade, GameTexts.SheetHireManager, GameTexts.SheetManagerActive, GameTexts.SheetCurrent,
                    GameTexts.SheetNext, GameTexts.SheetIncome, GameTexts.SheetClose, GameTexts.NotBuiltYet, GameTexts.WallPageTitle, GameTexts.ShopPageTitle,
                    GameTexts.PagePlaceholder, GameTexts.EraPageTitle, GameTexts.EraSealLabel, GameTexts.EraKeepTitle, GameTexts.EraKeepBody,
                    GameTexts.EraResetTitle, GameTexts.EraResetBody, GameTexts.LevelText(3), GameTexts.IncomePerSecond(5), GameTexts.EraBegin(3),
                    GameTexts.TabLabel(0), GameTexts.TabLabel(1), GameTexts.TabLabel(2), GameTexts.TabLabel(3) };
                foreach (var s in all) ok(NoDash(s), "Strich in: " + s);
            });
            test("UI Zahlen: Anzeige wie 1,2K", () =>
            {
                ok(NumberFormat.Format(1200) == "1,2K", "1200");
                ok(NumberFormat.Format(1234567) == "1,23M", "1234567");
                ok(NumberFormat.Format(999) == "999", "999");
                ok(NumberFormat.Format(4) == "4", "4");
            });

            // ---------------------------------------------------------------- Modelle
            test("UI Modell: BuildingId und Namen", () =>
            {
                ok(BuildingIds.Count == 5, "fuenf");
                ok(BuildingIds.Name(BuildingId.Farm) == "Bauernhof" && BuildingIds.Name(BuildingId.Keep) == "Burgfried", "Namen");
                ok(!BuildingIds.IsValid((BuildingId)5) && !BuildingIds.IsValid((BuildingId)(-1)) && BuildingIds.IsValid(BuildingId.Market), "gueltig");
                ok(BuildingIds.Name((BuildingId)42) == "", "ungueltiger Name leer");
            });
            test("UI Modell: Zeilen aus dem GameState", () =>
            {
                var g = NewState();
                g.Gold = 50;
                var m = UiModelBuilder.Build(g, 0);
                ok(m.Rows.Length == 5, "fuenf Zeilen");
                ok(m.Rows[0].Name == "Bauernhof" && m.Rows[0].Level == 1 && m.Rows[0].LevelText == "Stufe 1", "Zeile 0");
                ok(m.Rows[1].LevelText == "Noch nicht gebaut", "Zeile 1 nicht gebaut");
                ok(m.Rows[0].Affordable && m.Rows[0].RestVisual == ButtonVisual.Normal, "Bauernhof leistbar");
                ok(!m.Rows[1].Affordable && m.Rows[1].RestVisual == ButtonVisual.Disabled, "Steinbruch nicht leistbar");
                ok(m.Rows[1].PriceText == NumberFormat.Format(g.CostBusiness(1)), "Preis Text");
                g.Gold = g.CostBusiness(1);
                ok(UiModelBuilder.Build(g, 0).Rows[1].Affordable, "genau leistbar");
                g.Gold = g.CostBusiness(1) - 0.01;
                ok(!UiModelBuilder.Build(g, 0).Rows[1].Affordable, "knapp daneben");
            });
            test("UI Modell: Kopfzeile nutzt das vorhandene HudModel", () =>
            {
                var g = NewState();
                g.Gold = 1234; g.Wave = 4;
                var hud = ViewModelBuilder.Build(g, 0);
                var m = UiModelBuilder.Build(g, 0);
                ok(m.GoldText == hud.GoldText && m.IncomeText == hud.IncomeText && m.WaveText == hud.WaveText, "gleich");
                ok(m.WaveText == "Welle 5", "Welle " + m.WaveText);
                ok(m.Gold == 1234 && Near((float)m.IncomePerSecond, (float)g.IncomePerSecond(), 1e-6f), "Rohwerte");
            });
            test("UI Modell: Einkommen vorher nachher stimmt mit dem Kern ueberein", () =>
            {
                for (int i = 0; i < 5; i++)
                {
                    foreach (int start in new[] { 0, 1, 7, 24, 49, 99 })
                    {
                        var g = NewState();
                        g.Meta = 4; // Siegel Bonus muss mitgerechnet werden
                        g.Own[i] = start;
                        g.Gold = 1e300;
                        var sheet = BuildingSheetModel.Create(g, (BuildingId)i);
                        ok(Near((float)(sheet.IncomeNow / Math.Max(g.Rate(i) * g.Gm(), 1e-30)), 1f, 1e-6f) || (start == 0 && sheet.IncomeNow == 0), "jetzt i=" + i + " s=" + start);
                        g.TryBuyBusiness(i);
                        double after = g.Rate(i) * g.Gm();
                        ok(Math.Abs(sheet.IncomeAfter - after) <= 1e-9 * Math.Max(1.0, after), "danach i=" + i + " s=" + start + " " + sheet.IncomeAfter + " vs " + after);
                        ok(sheet.IncomeAfter > sheet.IncomeNow, "waechst");
                    }
                }
            });
            test("UI Modell: Meilenstein verdoppelt (Stufe 24 zu 25)", () =>
            {
                var g = NewState();
                g.Own[0] = 24;
                var sheet = BuildingSheetModel.Create(g, BuildingId.Farm);
                ok(sheet.IncomeAfter > 1.9 * sheet.IncomeNow * 25.0 / 24.0, "doppelt ab 25");
            });
            test("UI Modell: Gebaeudekarte Texte und Zustaende", () =>
            {
                var g = NewState();
                g.Gold = 0;
                var s = BuildingSheetModel.Create(g, BuildingId.Farm);
                ok(s.Title == "Bauernhof" && s.Level == 1 && s.NextLevel == 2, "Stufen");
                ok(s.CurrentLevelText == "Stufe 1" && s.NextLevelText == "Stufe 2", "Stufen Text");
                ok(s.IncomeNowText.StartsWith("+") && s.IncomeNowText.EndsWith("/s"), "Einkommen Text");
                ok(!s.UpgradeAffordable, "Ausbauen nicht leistbar");
                ok(!s.ManagerAffordable && !s.ManagerOwned && s.ManagerLabel == "Manager anstellen", "Manager nicht leistbar");
                g.Gold = g.CostBusiness(0);
                ok(BuildingSheetModel.Create(g, BuildingId.Farm).UpgradeAffordable, "Ausbauen leistbar");
                g.Gold = g.CostManager(0);
                ok(BuildingSheetModel.Create(g, BuildingId.Farm).ManagerAffordable, "Manager leistbar");
                g.TryBuyManager(0);
                var o = BuildingSheetModel.Create(g, BuildingId.Farm);
                ok(o.ManagerOwned && !o.ManagerAffordable && o.ManagerLabel == "Manager aktiv", "Manager aktiv");
                // Betrieb noch nicht gebaut: kein Manager, "Noch nicht gebaut", Einkommen jetzt 0
                g.Gold = 1e300;
                var n = BuildingSheetModel.Create(g, BuildingId.Quarry);
                ok(n.CurrentLevelText == "Noch nicht gebaut" && n.IncomeNow == 0 && !n.ManagerAffordable, "nicht gebaut");
                ok(n.IncomeNowText == "+0/s", "0 Einkommen " + n.IncomeNowText);
            });
            test("UI Modell: Gebaeudekarte robust bei null und ungueltiger Id", () =>
            {
                var a = BuildingSheetModel.Create(null, BuildingId.Farm);
                var b = BuildingSheetModel.Create(NewState(), (BuildingId)17);
                ok(a.Title == "" && b.Title == "", "leer");
                ok(!a.UpgradeAffordable && !b.UpgradeAffordable && !a.ManagerAffordable, "nichts leistbar");
                ok(BuildingIncome.AtLevel(null, 0, 3) == 0.0 && BuildingIncome.AtLevel(NewState(), 9, 3) == 0.0 && BuildingIncome.AtLevel(NewState(), 0, -1) == 0.0, "AtLevel sicher");
            });
            test("UI Modell: Aera Tab", () =>
            {
                var g = NewState();
                var e = EraPageModel.Create(g);
                ok(e.ButtonText == "Ära 2 beginnen" && !e.ButtonEnabled, "Start gesperrt");
                ok(e.HintText.Contains("Boss von Abschnitt 7") && e.HintText.Contains("Mindeststufen"), "Hinweis Bedingungen");
                ok(e.SealValueText == "0" && e.SealLabel == "Siegel", "Siegel 0");
                ok(e.KeepBody == GameTexts.EraKeepBody && e.ResetBody == GameTexts.EraResetBody, "Texte aus GameTexts");
                g.Meta = 1500;
                ok(EraPageModel.Create(g).SealValueText == "1,5K", "Siegel gross");
                g.NPrest = 1;
                ok(EraPageModel.Create(g).ButtonText == "Ära 3 beginnen", "zweiter Reset");
                var hp = NewState();
                hp.Own = new[] { 9999, 9999, 9999, 9999, 9999 }; hp.Mgr = new[] { true, true, true, true, true };
                hp.Lw = hp.Lt = hp.Lg = 5; hp.EarnA = 1e30; hp.BossDone = hp.TargetEra();
                var ready = EraPageModel.Create(hp);
                ok(hp.CanPrestige() && ready.ButtonEnabled, "bereit: Knopf aktiv");
                ok(ready.GainText.StartsWith("Gewinn bei Reset: +"), "Gewinn " + ready.GainText);
                var nul = EraPageModel.Create(null);
                ok(!nul.ButtonEnabled && nul.ButtonText == "Ära 2 beginnen", "null sicher");
            });

            // ---------------------------------------------------------------- Mauer Tab
            test("UI Modell: Mauer Tab Grundwerte aus dem Kern", () =>
            {
                var g = NewState();
                var m = WallPageModel.Create(g);
                // Referenz wall_sim_v2b.py: wallhp = 150 * 1.13 ** lw, dps = 6 * 1.13 ** lt * (1 + 0.02 * lg)
                ok(m.HpMax == 150.0, "HP max Stufe 0: " + m.HpMax);
                ok(m.Title == "Mauer" && m.HpLabel == GameTexts.WallHpLabel && m.DangerLabel == GameTexts.WallDangerLabel, "Titel und Labels");
                ok(m.DangerValue == g.DangerNextWave(), "Gefahr wie Kern");
                ok(m.DangerBand == DangerLogic.Band(m.DangerValue) && m.DangerFill == DangerLogic.Fill(m.DangerValue), "Band und Fuellung");
                // Prognose kommt aus dem Kern (double), DangerFill ist float gerundet: daher mit der Gefahr selbst vergleichen.
                ok(Math.Abs(m.HpAfterWave - m.HpMax * (1.0 - Math.Min(1.0, m.DangerValue))) < 1e-9, "HP nach Welle");
                ok(m.HpFill >= 0f && m.HpFill <= 1f, "HP Fuellung 0..1");
                ok(m.WaveText == "Welle 1" && !m.IsBoss, "Welle " + m.WaveText);
                ok(m.Rows.Length == 3, "drei Zeilen");
                ok(m.Rows[0].Name == "Mauer" && m.Rows[1].Name == "Türme" && m.Rows[2].Name == "Garde", "Namen");
                ok(m.Rows[0].Kind == DefenseKind.Wall && m.Rows[1].Kind == DefenseKind.Turret && m.Rows[2].Kind == DefenseKind.Guard, "Arten");
                for (int k = 0; k < 3; k++)
                {
                    ok(m.Rows[k].Cost == g.CostDefense((DefenseKind)k), "Kosten wie Kern " + k);
                    ok(m.Rows[k].PriceText == NumberFormat.Format(g.CostDefense((DefenseKind)k)), "Preis Text " + k);
                    ok(m.Rows[k].LevelText == "Stufe 0" && m.Rows[k].Level == 0, "Stufe 0 " + k);
                }
                // Referenz: cd(0) = 30 * 40 = 1200
                ok(m.Rows[0].Cost == 1200.0, "Mauer kostet 1200: " + m.Rows[0].Cost);
            });
            test("UI Modell: Mauer Tab Ausbau Effekt stimmt mit dem Kauf ueberein", () =>
            {
                for (int k = 0; k < 3; k++)
                {
                    foreach (int lvl in new[] { 0, 3, 12 })
                    {
                        var g = NewState();
                        g.Wave = 14; g.Lw = lvl; g.Lt = lvl; g.Lg = lvl; g.Gold = 1e300;
                        var row = WallPageModel.Create(g).Rows[k];
                        double hp0 = g.WallHpNow(), dps0 = g.Dps(), lw = g.Lw, lt = g.Lt, lg = g.Lg, gold = g.Gold;
                        // Modell aendert den Zustand nicht
                        ok(g.Lw == lw && g.Lt == lt && g.Lg == lg && g.Gold == gold, "Zustand unveraendert");
                        ok(g.TryBuyDefense((DefenseKind)k), "Kauf geht");
                        ok(Math.Abs(row.DangerAfter - g.DangerNextWave()) <= 1e-12, "Gefahr danach k=" + k + " l=" + lvl);
                        if (k == 0) ok(row.EffectText == GameTexts.WallEffectHp(hp0, g.WallHpNow()), "HP Effekt " + row.EffectText);
                        if (k == 1) ok(row.EffectText == GameTexts.WallEffectDps(dps0, g.Dps()), "DPS Effekt " + row.EffectText);
                        if (k == 2) ok(row.EffectText == GameTexts.WallEffectGuard, "Garde Effekt");
                    }
                }
                var r = NewState();
                r.Lw = 1;
                ok(Math.Abs(WallPageModel.Create(r).HpMax - 150.0 * 1.13) < 1e-9, "HP Stufe 1 = 169,5");
                ok(WallPageModel.Create(r).Rows[0].EffectText == "Lebenspunkte 169,5 > 191,53", "Effekt Text " + WallPageModel.Create(r).Rows[0].EffectText);
            });
            test("UI Modell: Mauer Tab kaufbar", () =>
            {
                var g = NewState();
                g.Gold = 0;
                var m = WallPageModel.Create(g);
                for (int k = 0; k < 3; k++) ok(!m.Rows[k].Affordable && m.Rows[k].RestVisual == ButtonVisual.Disabled, "nicht leistbar " + k);
                g.Gold = g.CostDefense(DefenseKind.Turret);
                m = WallPageModel.Create(g);
                ok(m.Rows[0].Affordable && m.Rows[1].Affordable && !m.Rows[2].Affordable, "Mauer und Tuerme leistbar, Garde nicht");
                ok(m.Rows[1].RestVisual == ButtonVisual.Normal, "Normal");
                g.Gold = g.CostDefense(DefenseKind.Turret) - 0.01;
                ok(!WallPageModel.Create(g).Rows[1].Affordable, "knapp daneben");
            });
            test("UI Modell: Mauer Tab Mauerfaelle und Rueckzug", () =>
            {
                var g = NewState();
                var m = WallPageModel.Create(g);
                ok(m.RetreatAfter == 3 && m.FallsInRow == 0 && !m.RetreatWarning, "Start");
                ok(m.FallsText == "Mauerfälle 0, in Folge 0 von 3", "Text " + m.FallsText);
                ok(m.RetreatText == "Nach 3 Mauerfällen in Folge geht es 3 Wellen zurück.", "Regel " + m.RetreatText);
                g.Falls = 7; g.Row = 2;
                m = WallPageModel.Create(g);
                ok(m.Falls == 7 && m.FallsInRow == 2 && m.RetreatWarning, "Warnung bei 2 von 3");
                ok(m.RetreatText == "Achtung: Noch ein Mauerfall, dann geht es 3 Wellen zurück.", "Warnung " + m.RetreatText);
                // Rueckzug im Kern: dritte Niederlage setzt Row zurueck, Modell folgt
                var f = NewState();
                f.Wave = 40; f.Row = 2;
                f.ResolveWave();
                var after = WallPageModel.Create(f);
                ok(f.Row == 0 && after.FallsInRow == 0 && !after.RetreatWarning, "nach Rueckzug zurueckgesetzt");
                ok(f.Wave == 37 && after.WaveText == "Welle 38", "drei Wellen zurueck " + after.WaveText);
            });
            test("UI Modell: Mauer Tab Gefahr und Boss", () =>
            {
                var g = NewState();
                g.Wave = 9;
                var m = WallPageModel.Create(g);
                ok(m.IsBoss && m.WaveText == "Welle 10, Boss", "Boss " + m.WaveText);
                // Laufende HP: der Balken zeigt die aktuellen HP (frisch voll), die Prognose nach der Welle bleibt 0.
                ok(m.DangerValue >= 1.0 && m.DangerText.EndsWith(", Mauer fällt") && m.HpAfterWave == 0.0 && m.HpFill == 1f, "Boss ohne Verteidigung");
                ok(m.DangerBand == DangerBand.High, "rot");
                var safe = NewState();
                safe.Lt = 60;
                var s = WallPageModel.Create(safe);
                ok(s.DangerValue == 0.0 && s.HpAfterWave == s.HpMax && s.DangerText == "0%", "sicher " + s.DangerText);
            });
            test("UI Modell: Mauer Tab zeigt laufende HP aus dem Kern", () =>
            {
                var g = NewState();
                var m = WallPageModel.Create(g);
                ok(m.HpNow == 150.0 && m.HpFill == 1f && m.HpText == "150 von 150", "frisch voll " + m.HpText);
                g.WallDmg = 60;
                m = WallPageModel.Create(g);
                ok(m.HpNow == 90.0 && m.HpNow == g.WallHpCurrent(), "HP jetzt " + m.HpNow);
                ok(m.HpText == "90 von 150", "Text " + m.HpText);
                ok(Near(m.HpFill, 0.6f, 1e-6f), "Fuellung " + m.HpFill);
                ok(Math.Abs(m.HpAfterWave - Math.Max(0.0, 90.0 - 150.0 * m.DangerValue)) < 1e-9, "Prognose von aktuellen HP");
                g.WallDmg = 1e9;
                m = WallPageModel.Create(g);
                ok(m.HpNow == 0.0 && m.HpFill == 0f && m.HpAfterWave == 0.0, "nie negativ");
                // Modell aendert den Zustand nicht
                ok(g.WallDmg == 1e9, "Zustand unveraendert");
                // Referenz Modus: keine laufenden HP, immer voll
                var r = NewState(); r.P = new GatewrightParams { WallHpMode = 0 }; r.WallDmg = 60;
                ok(WallPageModel.Create(r).HpNow == 150.0, "Modus 0 voll");
            });
            test("UI Modell: Mauer Tab Gefahr mit Vorschaden", () =>
            {
                var g = NewState();
                var m = WallPageModel.Create(g);
                ok(m.LoadValue == m.DangerValue && m.LoadValue == g.DangerNextWaveWithDamage(), "ohne Vorschaden gleich");
                ok(m.HpAfterWave == g.WallHpAfterNextWave(), "Prognose aus dem Kern");
                ok(m.LoadText == "Mit Vorschaden " + NumberFormat.Percent(m.LoadValue) && !m.LoadFalls, "Text " + m.LoadText);
                g.WallDmg = 0.5 * g.WallHp();
                m = WallPageModel.Create(g);
                ok(Math.Abs(m.LoadValue - (m.DangerValue + 0.5)) < 1e-12, "Vorschaden addiert " + m.LoadValue);
                ok(m.DangerText == GameTexts.WallDangerValue(m.DangerValue), "bestehende Zeile nur Wellenstaerke");
                ok(m.LoadBand == DangerLogic.Band(m.LoadValue) || m.LoadFalls, "Band");
                g.WallDmg = g.WallHp();
                m = WallPageModel.Create(g);
                ok(m.LoadFalls && m.LoadBand == DangerBand.High, "faellt: rot");
                ok(m.LoadText.EndsWith(", Mauer fällt in der nächsten Welle"), "Warnung " + m.LoadText);
                ok(!m.DangerText.EndsWith(", Mauer fällt") || m.DangerValue >= 1.0, "Wellenzeile warnt nur bei eigener Gefahr");
                ok(GameTexts.WallLoadValue(1.0) == "Mit Vorschaden 100%, Mauer fällt in der nächsten Welle", "Text bei 100 " + GameTexts.WallLoadValue(1.0));
                // Grenze: knapp unter 1 rot oder orange, aber keine Fall Warnung
                var b = NewState(); b.Lt = 60; b.WallDmg = 0.99 * b.WallHp();
                var bm = WallPageModel.Create(b);
                ok(!bm.LoadFalls && bm.LoadBand == DangerBand.High && !bm.LoadText.Contains("fällt"), "99 Prozent " + bm.LoadText);
                ok(WallPageModel.Create(null).LoadText == GameTexts.WallLoadValue(0), "null sicher");
            });
            test("HUD: Mauer HP zeigt aktuell von maximal", () =>
            {
                var g = NewState(); g.WallDmg = 30;
                var h = ViewModelBuilder.Build(g, 0);
                ok(h.WallText == "Mauer HP 120/150", "HUD " + h.WallText);
            });
            test("UI Modell: Mauer Tab robust bei null", () =>
            {
                var n = WallPageModel.Create(null);
                ok(n.Rows.Length == 0 && n.HpMax == 0 && n.DangerFill == 0f && n.Title == "Mauer", "null sicher");
                var p = DefenseProbe.NextLevel(NewState(), (DefenseKind)9);
                ok(p.Lw == 0 && p.Lt == 0 && p.Lg == 0, "ungueltige Art unveraendert");
            });
            test("UI Layout: Mauer Seite", () =>
            {
                foreach (float w in new[] { 1170f, 1000f, 1400f })
                {
                    var e = UiLayoutCalc.WallPage(w);
                    var page = new UiRect(0f, 0f, w, UiLayoutCalc.WallPageNeededH);
                    var parts = new System.Collections.Generic.List<UiRect> { e.Title, e.HpCard, e.DangerCard };
                    parts.AddRange(e.Rows);
                    ok(e.Rows.Length == 3, "drei Zeilen");
                    foreach (var p in parts) ok(page.Contains(p), "auf der Seite w=" + w);
                    for (int a = 0; a < parts.Count; a++)
                        for (int b = a + 1; b < parts.Count; b++)
                            ok(!parts[a].Overlaps(parts[b]), "Teile " + a + "/" + b + " w=" + w);
                    var rr = UiLayoutCalc.WallRow(e.Rows[0].W);
                    var row = new UiRect(0f, 0f, e.Rows[0].W, UiLayoutCalc.WallRowH);
                    UiRect[] inner = { rr.Name, rr.Level, rr.Effect, rr.DangerAfter, rr.Button };
                    foreach (var p in inner) ok(row.Contains(p), "in der Zeile w=" + w);
                    for (int a = 0; a < inner.Length; a++)
                        for (int b = a + 1; b < inner.Length; b++)
                            ok(!inner[a].Overlaps(inner[b]), "Zeile " + a + "/" + b + " w=" + w);
                    ok(rr.Button.H >= 88f, "Knopf gross genug");
                }
                float[][] screens = { new[] { 750f, 1334f }, new[] { 1170f, 2532f }, new[] { 2048f, 2732f } };
                foreach (var sc in screens)
                {
                    float cw, ch; CanvasMath.CanvasSize(sc[0], sc[1], out cw, out ch);
                    var l = UiLayoutCalc.Compute(cw, ch, 177f, 102f);
                    ok(l.Page.H >= UiLayoutCalc.WallPageNeededH, "Mauer Seite hoch genug " + sc[0]);
                    ok(l.Page.H >= UiLayoutCalc.ShopPageNeededH, "Shop Seite hoch genug " + sc[0]);
                }
            });

            // ---------------------------------------------------------------- Shop Tab
            test("UI Modell: Shop Tab nur Platzhalter", () =>
            {
                var s = ShopPageModel.Create();
                ok(s.Title == "Shop" && s.Entries.Length == 5, "fuenf Eintraege");
                ok(s.Entries[0].Id == ShopPageModel.AdsFreeId && s.Entries[0].Kind == ShopEntryKind.Iap && s.Entries[0].Title == "Adsfree", "Adsfree");
                ok(s.Entries[1].Id == ShopPageModel.InstantRewardsId && s.Entries[1].Kind == ShopEntryKind.Iap && s.Entries[1].Title == "Werbebelohnungen sofort", "Werbebelohnungen sofort");
                ok(s.Entries[2].Id == ShopPageModel.OfflineDoubleId && s.Entries[2].Kind == ShopEntryKind.RewardedAd, "Offline Werbung");
                ok(s.Entries[3].Id == ShopPageModel.StarterId && s.Entries[3].Kind == ShopEntryKind.Iap && s.Entries[3].Title == "Startpaket", "Startpaket");
                ok(s.Entries[4].Id == ShopPageModel.SupporterId && s.Entries[4].Kind == ShopEntryKind.Iap && s.Entries[4].Title == "Unterstützerpaket", "Unterstuetzerpaket");
                ok(s.Entries.Length <= UiLayoutCalc.ShopMaxEntries, "alle Eintraege haben Platz");
                var ids = new System.Collections.Generic.HashSet<string>();
                foreach (var e in s.Entries) ok(ids.Add(e.Id), "Id eindeutig " + e.Id);
                foreach (var e in s.Entries)
                {
                    ok(e.IsPlaceholder && !e.ButtonEnabled, "Platzhalter ohne Kauf " + e.Id);
                    ok(e.Body.StartsWith("Platzhalter"), "als Platzhalter markiert " + e.Id);
                    ok(ShopRules.IsAllowed(e), "Regeln eingehalten " + e.Id);
                    // keine erfundenen Preise: keine Ziffern und keine Waehrung
                    string all = e.Title + e.Body + e.StatusText + e.ButtonText;
                    bool digit = false; foreach (char c in all) if (char.IsDigit(c)) digit = true;
                    ok(!digit && !all.Contains("€") && !all.Contains("$"), "kein Preis " + e.Id);
                    ok(!all.Contains("Juwel") && !all.Contains("Diamant") && !all.Contains("Premium"), "keine erfundene Premium Waehrung " + e.Id);
                    ok(!e.GrantsPremium, "keine Premium Waehrung " + e.Id);
                }
                ok(s.Entries[2].Voluntary && !s.Entries[2].GrantsPremium, "Werbung freiwillig, keine Premium Waehrung");
                ok(s.NoticeText.StartsWith("Platzhalter"), "Hinweis");
            });
            test("UI Modell: Shop Offline Werbung verdoppelt die Obergrenze", () =>
            {
                // Der Text sagt "doppelt so lange": das muss zu den Params passen (OffCapH 4, AdCapH 8).
                var p = new GatewrightParams();
                ok(p.AdCapH == 2 * p.OffCapH, "AdCapH ist doppelt OffCapH");
                ok(GameTexts.ShopOfflineDoubleBody.Contains("doppelt") && GameTexts.ShopOfflineDoubleBody.Contains("freiwillig"), "Text sagt doppelt und freiwillig");
            });
            test("UI Modell: Shop Regeln fuer Werbung", () =>
            {
                var bad = new ShopEntry { Kind = ShopEntryKind.RewardedAd, Voluntary = true, GrantsPremium = true };
                ok(!ShopRules.IsAllowed(bad), "Werbung fuer Premium verboten");
                var forced = new ShopEntry { Kind = ShopEntryKind.RewardedAd, Voluntary = false };
                ok(!ShopRules.IsAllowed(forced), "Pflicht Werbung verboten");
                ok(ShopRules.IsAllowed(new ShopEntry { Kind = ShopEntryKind.Iap }), "IAP erlaubt");
                ok(!ShopRules.IsAllowed(null), "null");
            });
            test("UI Layout: Shop Seite", () =>
            {
                foreach (float w in new[] { 1170f, 1000f, 1400f })
                {
                    var e = UiLayoutCalc.ShopPage(w, 5);
                    ok(e.Entries.Length == 5, "fuenf Karten");
                    ok(UiLayoutCalc.ShopPage(w, 99).Entries.Length == UiLayoutCalc.ShopMaxEntries && UiLayoutCalc.ShopPage(w, -1).Entries.Length == 0, "begrenzt");
                    var full = UiLayoutCalc.ShopPage(w, UiLayoutCalc.ShopMaxEntries);
                    var page = new UiRect(0f, 0f, w, UiLayoutCalc.ShopPageNeededH);
                    var parts = new System.Collections.Generic.List<UiRect> { full.Title, full.Notice, full.Rules };
                    parts.AddRange(full.Entries);
                    foreach (var p in parts) ok(page.Contains(p), "auf der Seite w=" + w);
                    for (int a = 0; a < parts.Count; a++)
                        for (int b = a + 1; b < parts.Count; b++)
                            ok(!parts[a].Overlaps(parts[b]), "Teile " + a + "/" + b + " w=" + w);
                    var cr = UiLayoutCalc.ShopEntry(e.Entries[0].W);
                    var card = new UiRect(0f, 0f, e.Entries[0].W, UiLayoutCalc.ShopEntryH);
                    UiRect[] inner = { cr.Title, cr.Body, cr.Status, cr.Button };
                    foreach (var p in inner) ok(card.Contains(p), "in der Karte w=" + w);
                    for (int a = 0; a < inner.Length; a++)
                        for (int b = a + 1; b < inner.Length; b++)
                            ok(!inner[a].Overlaps(inner[b]), "Karte " + a + "/" + b + " w=" + w);
                }
            });
            test("UI Texte: Mauer und Shop ohne Striche", () =>
            {
                string[] all = { GameTexts.WallHpLabel, GameTexts.WallDangerLabel, GameTexts.WallEffectGuard, GameTexts.ShopNotice,
                    GameTexts.ShopAdsFreeTitle, GameTexts.ShopAdsFreeBody, GameTexts.ShopInstantTitle, GameTexts.ShopInstantBody, GameTexts.ShopOfflineDoubleTitle, GameTexts.ShopOfflineDoubleBody,
                    GameTexts.ShopStatusPlaceholder, GameTexts.ShopButtonSoon, GameTexts.ShopRulesText,
                    GameTexts.ShopStarterTitle, GameTexts.ShopStarterBody, GameTexts.ShopSupporterTitle, GameTexts.ShopSupporterBody,
                    GameTexts.WallHpValue(120, 150), GameTexts.WallDangerValue(1.2), GameTexts.WallDangerAfter(0.4), GameTexts.WallWave(10, true),
                    GameTexts.WallEffectHp(150, 169.5), GameTexts.WallEffectDps(6, 6.78), GameTexts.WallFalls(4, 1, 3),
                    GameTexts.WallRetreatRule(3, 3), GameTexts.WallRetreatWarning(3), GameTexts.WallLoadValue(0.4), GameTexts.WallLoadValue(1.3) };
                foreach (var s in all) ok(NoDash(s), "Strich in: " + s);
            });
            test("UI Modell: Shell enthaelt Mauer und Shop", () =>
            {
                var m = UiModelBuilder.Build(NewState(), 0);
                ok(m.Wall != null && m.Wall.Rows.Length == 3 && m.Shop != null && m.Shop.Entries.Length == 5, "Seiten da");
            });
        }
    }
}
