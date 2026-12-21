using System;

namespace Gatewright.Game
{
    /// <summary>Rechteck in Canvas Einheiten. Ursprung links oben, Y waechst nach unten. Kein UnityEngine.</summary>
    public struct UiRect
    {
        public float X, Y, W, H;

        public UiRect(float x, float y, float w, float h)
        {
            X = x; Y = y; W = w; H = h;
        }

        public float Right { get { return X + W; } }
        public float Bottom { get { return Y + H; } }

        /// <summary>Liegt o komplett in diesem Rechteck (mit kleiner Toleranz)?</summary>
        public bool Contains(UiRect o)
        {
            const float e = 0.01f;
            return o.X >= X - e && o.Y >= Y - e && o.Right <= Right + e && o.Bottom <= Bottom + e;
        }

        /// <summary>Echte Ueberlappung (Beruehren zaehlt nicht).</summary>
        public bool Overlaps(UiRect o)
        {
            const float e = 0.01f;
            return o.X < Right - e && o.Right > X + e && o.Y < Bottom - e && o.Bottom > Y + e;
        }

        public UiRect Offset(float dx, float dy)
        {
            return new UiRect(X + dx, Y + dy, W, H);
        }
    }

    /// <summary>Abstaende der Safe Area in Bildschirm Pixeln (nie negativ).</summary>
    public struct SafeInsets
    {
        public float Left, Top, Right, Bottom;

        public SafeInsets(float l, float t, float r, float b)
        {
            Left = l; Top = t; Right = r; Bottom = b;
        }
    }

    public static class SafeAreaMath
    {
        /// <summary>
        /// Safe Area (Unity: Ursprung links unten, in Pixeln) in Abstaende zu den Raendern umrechnen.
        /// Ungueltige Werte (NaN, Bildschirm 0, Rechteck ausserhalb) ergeben 0.
        /// </summary>
        public static SafeInsets Insets(float screenW, float screenH, float sx, float sy, float sw, float sh)
        {
            if (!(screenW > 0f) || !(screenH > 0f) || float.IsNaN(sx) || float.IsNaN(sy) || float.IsNaN(sw) || float.IsNaN(sh))
            {
                return new SafeInsets(0f, 0f, 0f, 0f);
            }
            float left = Clamp(sx, 0f, screenW);
            float bottom = Clamp(sy, 0f, screenH);
            float right = Clamp(screenW - (sx + sw), 0f, screenW);
            float top = Clamp(screenH - (sy + sh), 0f, screenH);
            return new SafeInsets(left, top, right, bottom);
        }

        static float Clamp(float v, float lo, float hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }

    /// <summary>Rechnet wie der Unity Canvas Scaler (Scale With Screen Size, Match Width Or Height).</summary>
    public static class CanvasMath
    {
        public const float RefWidth = 1170f;
        public const float RefHeight = 2532f;
        public const float Match = 0.5f;

        /// <summary>Faktor Bildschirm Pixel je Canvas Einheit (Unity: logarithmisch zwischen Breite und Hoehe).</summary>
        public static float Scale(float screenW, float screenH, float refW, float refH, float match)
        {
            if (!(screenW > 0f) || !(screenH > 0f) || !(refW > 0f) || !(refH > 0f)) return 1f;
            double m = match < 0f ? 0.0 : (match > 1f ? 1.0 : match);
            double lw = Math.Log(screenW / refW, 2.0);
            double lh = Math.Log(screenH / refH, 2.0);
            return (float)Math.Pow(2.0, lw * (1.0 - m) + lh * m);
        }

        public static float Scale(float screenW, float screenH)
        {
            return Scale(screenW, screenH, RefWidth, RefHeight, Match);
        }

        /// <summary>Canvas Groesse in Canvas Einheiten.</summary>
        public static void CanvasSize(float screenW, float screenH, out float w, out float h)
        {
            float s = Scale(screenW, screenH);
            w = screenW / s;
            h = screenH / s;
        }
    }

    /// <summary>Feste Masse der Oberflaeche in Canvas Einheiten (Referenz 1170 x 2532, also dreifach der 390 x 844 Punkte Skizze).</summary>
    public static class UiMetrics
    {
        public const float TopBarH = 132f;
        public const float TabBarH = 168f;
        public const float RowH = 176f;
        public const float RowGap = 14f;
        public const int VisibleRows = 3;
        public const int MaxRows = 5;
        public const float PanelPadTop = 30f;
        public const float PanelPadBottom = 24f;
        public const float PanelPadSide = 36f;
        public const float Margin = 36f;

        public const float IconSize = 128f;
        public const float BuyButtonW = 340f;
        public const float BuyButtonH = 116f;

        public const float SheetContentH = 940f;
        public const float SheetMargin = 48f;
        public const float SheetMaxScrim = 0.45f;
    }

    public sealed class UiRowRects
    {
        public UiRect Icon;
        public UiRect Text;
        public UiRect Button;
    }

    public sealed class UiSheetRects
    {
        public UiRect Handle;
        public UiRect Title;
        public UiRect Close;
        public UiRect CurrentCard;
        public UiRect Arrow;
        public UiRect NextCard;
        public UiRect Upgrade;
        public UiRect Manager;
    }

    public sealed class UiTopBarRects
    {
        public UiRect Coin;
        public UiRect Gold;
        public UiRect Income;
        public UiRect Wave;
        /// <summary>Zahnrad fuer die Einstellungen, ganz rechts.</summary>
        public UiRect Gear;
    }

    public sealed class UiEraRects
    {
        public UiRect Title;
        public UiRect SealCard;
        public UiRect Button;
        public UiRect Hint;
        public UiRect KeepCard;
        public UiRect ResetCard;
    }

    public sealed class UiWallRowRects
    {
        public UiRect Name;
        public UiRect Level;
        public UiRect Effect;
        public UiRect DangerAfter;
        public UiRect Button;
    }

    public sealed class UiWallRects
    {
        public UiRect Title;
        public UiRect HpCard;
        public UiRect DangerCard;
        public UiRect[] Rows;
    }

    public sealed class UiShopRects
    {
        public UiRect Title;
        public UiRect Notice;
        public UiRect[] Entries;
        public UiRect Rules;
    }

    public sealed class UiShopEntryRects
    {
        public UiRect Title;
        public UiRect Body;
        public UiRect Status;
        public UiRect Button;
    }

    public sealed class UiLayoutResult
    {
        public float CanvasW, CanvasH;
        /// <summary>Hintergrund der oberen Leiste inklusive Bereich hinter der Notch.</summary>
        public UiRect TopBar;
        /// <summary>Inhalt der oberen Leiste (unterhalb der Notch).</summary>
        public UiRect TopBarContent;
        /// <summary>Freie Flaeche fuer die Dorfszene: ganze Breite von oben bis zur Oberkante des Holzpanels.</summary>
        public UiRect Scene;
        public UiRect Panel;
        public UiRect Viewport;
        /// <summary>Seitenflaeche fuer Mauer, Aera und Shop: zwischen oberer Leiste und Tab Leiste.</summary>
        public UiRect Page;
        public UiRect TabBar;
        public UiRect[] Tabs;
        /// <summary>Bottom Sheet im offenen Zustand.</summary>
        public UiRect Sheet;
        public float SheetInsetBottom;

        /// <summary>Anteil der Canvas Hoehe, den die Szene frei hat (0..1).</summary>
        public float SceneFraction { get { return CanvasH > 0f ? Scene.H / CanvasH : 0f; } }
    }

    /// <summary>Reine Layout Rechnung. Alle Positionen in Canvas Einheiten, Ursprung links oben.</summary>
    public static class UiLayoutCalc
    {
        public const int TabCount = 4;

        public static UiLayoutResult Compute(float canvasW, float canvasH, float insetTop, float insetBottom)
        {
            if (!(canvasW > 0f)) canvasW = CanvasMath.RefWidth;
            if (!(canvasH > 0f)) canvasH = CanvasMath.RefHeight;
            if (!(insetTop > 0f)) insetTop = 0f;
            if (!(insetBottom > 0f)) insetBottom = 0f;

            var r = new UiLayoutResult();
            r.CanvasW = canvasW;
            r.CanvasH = canvasH;

            r.TopBar = new UiRect(0f, 0f, canvasW, insetTop + UiMetrics.TopBarH);
            r.TopBarContent = new UiRect(0f, insetTop, canvasW, UiMetrics.TopBarH);

            float tabTotal = UiMetrics.TabBarH + insetBottom;
            r.TabBar = new UiRect(0f, canvasH - tabTotal, canvasW, tabTotal);

            float viewportH = UiMetrics.VisibleRows * UiMetrics.RowH + (UiMetrics.VisibleRows - 1) * UiMetrics.RowGap;
            float panelH = UiMetrics.PanelPadTop + viewportH + UiMetrics.PanelPadBottom;
            r.Panel = new UiRect(0f, r.TabBar.Y - panelH, canvasW, panelH);
            r.Viewport = new UiRect(UiMetrics.PanelPadSide, r.Panel.Y + UiMetrics.PanelPadTop, canvasW - 2f * UiMetrics.PanelPadSide, viewportH);

            r.Scene = new UiRect(0f, 0f, canvasW, r.Panel.Y);
            r.Page = new UiRect(0f, r.TopBar.Bottom, canvasW, r.TabBar.Y - r.TopBar.Bottom);

            r.Tabs = new UiRect[TabCount];
            float tw = canvasW / TabCount;
            for (int i = 0; i < TabCount; i++)
            {
                r.Tabs[i] = new UiRect(i * tw, r.TabBar.Y, tw, UiMetrics.TabBarH);
            }

            r.SheetInsetBottom = insetBottom;
            float sheetH = UiMetrics.SheetContentH + insetBottom;
            r.Sheet = new UiRect(0f, canvasH - sheetH, canvasW, sheetH);
            return r;
        }

        /// <summary>Gesamthoehe des scrollbaren Inhalts fuer n Zeilen (n wird auf 0 bis MaxRows begrenzt).</summary>
        public static float ContentHeight(int count)
        {
            int n = ClampRows(count);
            if (n == 0) return 0f;
            return n * UiMetrics.RowH + (n - 1) * UiMetrics.RowGap;
        }

        public static int ClampRows(int count)
        {
            return count < 0 ? 0 : (count > UiMetrics.MaxRows ? UiMetrics.MaxRows : count);
        }

        /// <summary>Mehr Zeilen als sichtbar: dann scrollt die Liste.</summary>
        public static bool NeedsScroll(int count)
        {
            return ClampRows(count) > UiMetrics.VisibleRows;
        }

        /// <summary>Oberkante der Zeile i im Inhalt der Liste (0 = Oberkante des Inhalts).</summary>
        public static float RowTop(int index)
        {
            return index * (UiMetrics.RowH + UiMetrics.RowGap);
        }

        /// <summary>Innenaufbau einer Zeile, relativ zur Zeile (0,0 = links oben).</summary>
        public static UiRowRects Row(float rowW)
        {
            const float pad = 24f;
            var r = new UiRowRects();
            float h = UiMetrics.RowH;
            r.Icon = new UiRect(pad, (h - UiMetrics.IconSize) * 0.5f, UiMetrics.IconSize, UiMetrics.IconSize);
            r.Button = new UiRect(rowW - pad - UiMetrics.BuyButtonW, (h - UiMetrics.BuyButtonH) * 0.5f, UiMetrics.BuyButtonW, UiMetrics.BuyButtonH);
            float tx = r.Icon.Right + 24f;
            r.Text = new UiRect(tx, 16f, r.Button.X - 20f - tx, h - 32f);
            return r;
        }

        /// <summary>Inhalt der oberen Leiste, relativ zum Inhaltsbereich (0,0 = links oben der Leiste unter der Notch).</summary>
        public static UiTopBarRects TopBar(float w)
        {
            float m = UiMetrics.Margin;
            float h = UiMetrics.TopBarH;
            var r = new UiTopBarRects();
            r.Coin = new UiRect(m, (h - 60f) * 0.5f, 60f, 60f);
            float goldX = m + 60f + 16f;
            r.Gold = new UiRect(goldX, 0f, 0.42f * w - goldX, h);
            r.Income = new UiRect(0.44f * w, 0f, 0.24f * w, h);
            r.Gear = new UiRect(w - m - UiModalLayout.GearSize, (h - UiModalLayout.GearSize) * 0.5f, UiModalLayout.GearSize, UiModalLayout.GearSize);
            r.Wave = new UiRect(0.70f * w, 0f, r.Gear.X - 16f - 0.70f * w, h);
            return r;
        }

        /// <summary>Hoehe, die der Aera Tab von oben braucht.</summary>
        public const float EraPageNeededH = 1330f;

        /// <summary>Aufbau des Aera Tabs, relativ zur Seite (0,0 = links oben).</summary>
        public static UiEraRects EraPage(float pageW)
        {
            float m = UiMetrics.SheetMargin;
            float inner = pageW - 2f * m;
            var r = new UiEraRects();
            r.Title = new UiRect(m, 60f, inner, 100f);
            r.SealCard = new UiRect(m, 190f, inner, 260f);
            r.Button = new UiRect(m, 490f, inner, 150f);
            r.Hint = new UiRect(m, 664f, inner, 150f);
            r.KeepCard = new UiRect(m, 850f, inner, 220f);
            r.ResetCard = new UiRect(m, 1090f, inner, 220f);
            return r;
        }

        /// <summary>Hoehe, die der Mauer Tab von oben braucht (wie der Aera Tab).</summary>
        public const float WallPageNeededH = 1330f;
        public const float WallRowH = 190f;
        public const float WallRowGap = 20f;
        /// <summary>Gefahr Karte: Label, Wert, Balken, Gefahr mit Vorschaden, Mauerfaelle, Rueckzug.</summary>
        public const float WallDangerCardH = 330f;

        /// <summary>Aufbau des Mauer Tabs, relativ zur Seite (0,0 = links oben). Drei Zeilen: Mauer, Tuerme, Garde.</summary>
        public static UiWallRects WallPage(float pageW)
        {
            float m = UiMetrics.SheetMargin;
            float inner = pageW - 2f * m;
            var r = new UiWallRects();
            r.Title = new UiRect(m, 40f, inner, 100f);
            r.HpCard = new UiRect(m, 160f, inner, 190f);
            r.DangerCard = new UiRect(m, 370f, inner, WallDangerCardH);
            r.Rows = new UiRect[3];
            for (int i = 0; i < r.Rows.Length; i++)
            {
                r.Rows[i] = new UiRect(m, 370f + WallDangerCardH + 20f + i * (WallRowH + WallRowGap), inner, WallRowH);
            }
            return r;
        }

        /// <summary>Innenaufbau einer Verteidigungszeile, relativ zur Zeile.</summary>
        public static UiWallRowRects WallRow(float rowW)
        {
            const float pad = 28f;
            float h = WallRowH;
            var r = new UiWallRowRects();
            r.Button = new UiRect(rowW - pad - UiMetrics.BuyButtonW, (h - UiMetrics.BuyButtonH) * 0.5f, UiMetrics.BuyButtonW, UiMetrics.BuyButtonH);
            float tw = r.Button.X - 20f - pad;
            float nameW = tw * 0.55f;
            r.Name = new UiRect(pad, 14f, nameW, 60f);
            r.Level = new UiRect(pad + nameW, 14f, tw - nameW, 60f);
            r.Effect = new UiRect(pad, 80f, tw, 46f);
            r.DangerAfter = new UiRect(pad, 130f, tw, 46f);
            return r;
        }

        public const float ShopPageNeededH = 1330f;
        /// <summary>Fuenf Karten: Adsfree, Werbebelohnungen sofort, Offline Werbung, Startpaket, Unterstuetzerpaket.</summary>
        public const int ShopMaxEntries = 5;
        public const float ShopEntryH = 182f;
        public const float ShopEntryGap = 14f;
        const float ShopEntriesTop = 240f;

        /// <summary>Aufbau des Shop Tabs, relativ zur Seite. count wird auf 0 bis ShopMaxEntries begrenzt.</summary>
        public static UiShopRects ShopPage(float pageW, int count)
        {
            int n = count < 0 ? 0 : (count > ShopMaxEntries ? ShopMaxEntries : count);
            float m = UiMetrics.SheetMargin;
            float inner = pageW - 2f * m;
            var r = new UiShopRects();
            r.Title = new UiRect(m, 40f, inner, 100f);
            r.Notice = new UiRect(m, 146f, inner, 84f);
            r.Entries = new UiRect[n];
            for (int i = 0; i < n; i++)
            {
                r.Entries[i] = new UiRect(m, ShopEntriesTop + i * (ShopEntryH + ShopEntryGap), inner, ShopEntryH);
            }
            r.Rules = new UiRect(m, ShopEntriesTop + ShopMaxEntries * (ShopEntryH + ShopEntryGap), inner, 110f);
            return r;
        }

        /// <summary>Innenaufbau einer Shop Karte, relativ zur Karte. Knopf rechts mittig, Text links (wie die Mauer Zeile).</summary>
        public static UiShopEntryRects ShopEntry(float cardW)
        {
            const float pad = 28f;
            float h = ShopEntryH;
            var r = new UiShopEntryRects();
            r.Button = new UiRect(cardW - pad - UiMetrics.BuyButtonW, (h - UiMetrics.BuyButtonH) * 0.5f, UiMetrics.BuyButtonW, UiMetrics.BuyButtonH);
            float tw = r.Button.X - 20f - pad;
            r.Title = new UiRect(pad, 8f, tw, 52f);
            r.Body = new UiRect(pad, 60f, tw, 78f);
            r.Status = new UiRect(pad, 138f, tw, 38f);
            return r;
        }

        /// <summary>Innenaufbau des Bottom Sheets, relativ zum Sheet (0,0 = links oben).</summary>
        public static UiSheetRects Sheet(float sheetW)
        {
            float m = UiMetrics.SheetMargin;
            float inner = sheetW - 2f * m;
            var r = new UiSheetRects();
            r.Handle = new UiRect((sheetW - 120f) * 0.5f, 20f, 120f, 10f);
            r.Close = new UiRect(sheetW - m - 96f, 52f, 96f, 96f);
            r.Title = new UiRect(m, 52f, inner - 96f - 24f, 96f);
            float arrowW = 100f;
            float cardW = (inner - arrowW) * 0.5f;
            const float cardY = 190f;
            const float cardH = 340f;
            r.CurrentCard = new UiRect(m, cardY, cardW, cardH);
            r.Arrow = new UiRect(m + cardW, cardY, arrowW, cardH);
            r.NextCard = new UiRect(m + cardW + arrowW, cardY, cardW, cardH);
            r.Upgrade = new UiRect(m, 580f, inner, 140f);
            r.Manager = new UiRect(m, 744f, inner, 140f);
            return r;
        }
    }
}
