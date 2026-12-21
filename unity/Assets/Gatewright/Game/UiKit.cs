using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    internal sealed class ButtonParts
    {
        public Button Button;
        public RectTransform Root;
        public Image Border;
        public Image Bg;
        public Text Label;
        public Text Cost;
        public float LabelShare = 0.42f;
        public int LayoutMode = -1;
    }

    internal sealed class BarParts
    {
        public RectTransform Root;
        public Image Bg;
        public Image Fill;
    }

    internal sealed class CardParts
    {
        public RectTransform Root;
        public Image Shadow;
        public Image Border;
        public Image Fill;
    }

    /// <summary>
    /// Kleine Fabrik fuer uGUI Bausteine im Stil Festung aus Stein und Gold.
    /// Alle Formen (abgerundete Ecken, Schatten, Verlaeufe) werden zur Laufzeit als Sprites erzeugt.
    /// Es gibt keine externen Dateien. Schrift: die eingebaute Standard Schrift, nur Buchstaben und Ziffern.
    /// </summary>
    internal static class UiKit
    {
        static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        // Palette. Die alten Namen bleiben bestehen, damit andere Dateien weiter kompilieren.
        public static readonly Color ColBg = Hex(0x111316);
        public static readonly Color ColHeader = Hex(0x1A1D22);
        public static readonly Color ColHeaderLine = Hex(0x7A6330);
        public static readonly Color ColCard = Hex(0x262A31);
        public static readonly Color ColCardBorder = Hex(0x434955);
        public static readonly Color ColText = Hex(0xEFE9DA);
        public static readonly Color ColMuted = Hex(0xA29E92);
        public static readonly Color ColBar = Hex(0x14161A);
        public static readonly Color ColGold = Hex(0xF2C14E);
        public static readonly Color ColGoldLight = Hex(0xFFE7A6);
        public static readonly Color ColGoldDim = Hex(0xC9A24A);
        public static readonly Color ColBuy = Hex(0x2F7D5A);
        public static readonly Color ColManager = Hex(0x3D6C7E);
        public static readonly Color ColDefense = Hex(0x3B68A0);
        public static readonly Color ColPrestige = Hex(0x6C4E9E);
        public static readonly Color ColNeutral = Hex(0x3B404A);
        public static readonly Color ColDisabled = Hex(0x2A2D33);
        public static readonly Color ColDisabledBorder = Hex(0x383C44);
        public static readonly Color ColDisabledText = Hex(0x767A82);
        public static readonly Color ColGood = Hex(0x4E9F6E);
        public static readonly Color ColGoodLight = Hex(0x8FD6A8);
        public static readonly Color ColWarn = Hex(0xE2A93B);
        public static readonly Color ColBad = Hex(0xC8453D);
        public static readonly Color ColBadLight = Hex(0xF08A80);
        public static readonly Color ColWave = Hex(0x5B91C2);
        public static readonly Color ColReadyCard = Hex(0x2D2738);

        const float Ppu = 100f;

        static Font _font;
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        public static Font DefaultFont
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                if (_font == null)
                {
                    _font = Font.CreateDynamicFontFromOSFont("Arial", 32);
                }
                return _font;
            }
        }

        // ------------------------------------------------------------ Sprites

        /// <summary>
        /// Weisses abgerundetes Rechteck, 9 Slice. Die Helligkeit laeuft von oben (topL) nach unten (botL),
        /// die Farbe kommt ueber Image.color.
        /// </summary>
        public static Sprite Rounded(int radius, float topL, float botL)
        {
            string key = "r" + radius + "_" + (int)(topL * 100f) + "_" + (int)(botL * 100f);
            Sprite sp;
            if (_sprites.TryGetValue(key, out sp) && sp != null)
            {
                return sp;
            }
            int b = radius + 1;
            int s = 2 * b + 2;
            Texture2D tex = NewTexture(s, s);
            Color32[] px = new Color32[s * s];
            float half = s * 0.5f;
            float flat = half - radius;
            for (int y = 0; y < s; y++)
            {
                float t = y / (float)(s - 1);
                float lum = Mathf.Lerp(botL, topL, t);
                byte v = (byte)Mathf.RoundToInt(Mathf.Clamp01(lum) * 255f);
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - flat;
                    float dy = Mathf.Abs(y + 0.5f - half) - flat;
                    float ox = Mathf.Max(dx, 0f);
                    float oy = Mathf.Max(dy, 0f);
                    float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * s + x] = new Color32(v, v, v, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            _sprites[key] = sp;
            return sp;
        }

        /// <summary>Weicher Schatten fuer 9 Slice. Sichtbarer Rand liegt 16 Pixel innerhalb der Textur.</summary>
        static Sprite ShadowSprite()
        {
            Sprite sp;
            if (_sprites.TryGetValue("shadow", out sp) && sp != null)
            {
                return sp;
            }
            const int s = 64;
            const int blur = 16;
            const int radius = 12;
            Texture2D tex = NewTexture(s, s);
            Color32[] px = new Color32[s * s];
            float half = s * 0.5f;
            float flat = half - blur - radius;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - flat;
                    float dy = Mathf.Abs(y + 0.5f - half) - flat;
                    float ox = Mathf.Max(dx, 0f);
                    float oy = Mathf.Max(dy, 0f);
                    float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    float t = Mathf.Clamp01(1f - d / blur);
                    float a = t * t * (3f - 2f * t);
                    px[y * s + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect, new Vector4(28f, 28f, 28f, 28f));
            _sprites["shadow"] = sp;
            return sp;
        }

        /// <summary>Feine Steinkoernung als kachelbare Textur (nur Alpha, weiss).</summary>
        static Sprite NoiseSprite()
        {
            Sprite sp;
            if (_sprites.TryGetValue("noise", out sp) && sp != null)
            {
                return sp;
            }
            const int s = 128;
            const int cells = 16;
            System.Random rnd = new System.Random(1234);
            float[] grid = new float[cells * cells];
            for (int i = 0; i < grid.Length; i++)
            {
                grid[i] = (float)rnd.NextDouble();
            }
            Texture2D tex = NewTexture(s, s);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color32[] px = new Color32[s * s];
            float cs = s / (float)cells;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float gx = x / cs;
                    float gy = y / cs;
                    int x0 = (int)Mathf.Floor(gx);
                    int y0 = (int)Mathf.Floor(gy);
                    float fx = gx - x0;
                    float fy = gy - y0;
                    int x1 = (x0 + 1) % cells;
                    int y1 = (y0 + 1) % cells;
                    x0 = x0 % cells;
                    y0 = y0 % cells;
                    float top = Mathf.Lerp(grid[y0 * cells + x0], grid[y0 * cells + x1], fx);
                    float bot = Mathf.Lerp(grid[y1 * cells + x0], grid[y1 * cells + x1], fx);
                    float coarse = Mathf.Lerp(top, bot, fy);
                    float fine = (float)rnd.NextDouble();
                    float a = 0.010f * coarse + 0.020f * fine;
                    px[y * s + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
            _sprites["noise"] = sp;
            return sp;
        }

        static Texture2D NewTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        // ------------------------------------------------------------ Rechtecke und Anker

        public static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>Streifen vom oberen Rand: x0 bis x1 als Anteil der Breite, top und height in Pixeln.</summary>
        public static void TopSlot(RectTransform rt, float x0, float x1, float top, float height, float padLeft, float padRight)
        {
            rt.anchorMin = new Vector2(x0, 1f);
            rt.anchorMax = new Vector2(x1, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(padLeft, -(top + height));
            rt.offsetMax = new Vector2(-padRight, -top);
        }

        /// <summary>Streifen vom unteren Rand: x0 bis x1 als Anteil der Breite, bottom und height in Pixeln.</summary>
        public static void BottomSlot(RectTransform rt, float x0, float x1, float bottom, float height, float padLeft, float padRight)
        {
            rt.anchorMin = new Vector2(x0, 0f);
            rt.anchorMax = new Vector2(x1, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(padLeft, bottom);
            rt.offsetMax = new Vector2(-padRight, bottom + height);
        }

        /// <summary>Feste Groesse, verankert an einer Ecke oder Mitte (Anker gleich Pivot).</summary>
        public static void Fixed(RectTransform rt, Vector2 anchorAndPivot, Vector2 size, Vector2 position)
        {
            rt.anchorMin = anchorAndPivot;
            rt.anchorMax = anchorAndPivot;
            rt.pivot = anchorAndPivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        // ------------------------------------------------------------ Bilder

        public static Image NewImage(string name, Transform parent, Color color)
        {
            RectTransform rt = NewRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        /// <summary>Abgerundetes Bild (9 Slice). Reine Deko, faengt keine Eingaben ab.</summary>
        public static Image NewRounded(string name, Transform parent, int radius, float topL, float botL, Color color)
        {
            Image img = NewImage(name, parent, color);
            img.sprite = Rounded(radius, topL, botL);
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        public static Image NewCircle(string name, Transform parent, Color color)
        {
            Image img = NewImage(name, parent, color);
            img.sprite = Rounded(32, 1f, 0.72f);
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Hintergrund Flaeche mit feiner Koernung.</summary>
        public static Image NewStoneBackground(string name, Transform parent, Color baseColor)
        {
            Image bg = NewImage(name, parent, baseColor);
            bg.raycastTarget = false;
            Image grain = NewImage("Grain", bg.transform, Color.white);
            grain.sprite = NoiseSprite();
            grain.type = Image.Type.Tiled;
            grain.raycastTarget = false;
            Stretch(grain.rectTransform, 0f);
            return bg;
        }

        /// <summary>
        /// Karte: Schatten, Rand, Fuellung mit feinem Verlauf. Inhalte werden an Root gehaengt.
        /// </summary>
        public static CardParts NewCard(string name, Transform parent, int radius, Color fill, Color border, bool shadow)
        {
            CardParts c = new CardParts();
            c.Root = NewRect(name, parent);
            if (shadow)
            {
                c.Shadow = NewImage("Shadow", c.Root, new Color(0f, 0f, 0f, 0.55f));
                c.Shadow.sprite = ShadowSprite();
                c.Shadow.type = Image.Type.Sliced;
                c.Shadow.raycastTarget = false;
                RectTransform sr = c.Shadow.rectTransform;
                sr.anchorMin = Vector2.zero;
                sr.anchorMax = Vector2.one;
                sr.offsetMin = new Vector2(-18f, -28f);
                sr.offsetMax = new Vector2(18f, 8f);
            }
            c.Border = NewRounded("Border", c.Root, radius, 1f, 0.55f, border);
            Stretch(c.Border.rectTransform, 0f);
            c.Fill = NewRounded("Fill", c.Root, radius - 2, 1f, 0.84f, fill);
            Stretch(c.Fill.rectTransform, 2f);
            return c;
        }

        // ------------------------------------------------------------ Text

        public static Text NewText(string name, Transform parent, string text, int size, Color color, TextAnchor anchor)
        {
            RectTransform rt = NewRect(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.text = text;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        /// <summary>Text mit Best Fit: schrumpft bis minSize, damit Zahlen nie ueberlaufen.</summary>
        public static Text NewFitText(string name, Transform parent, string text, int maxSize, int minSize, Color color, TextAnchor anchor, bool bold)
        {
            Text t = NewText(name, parent, text, maxSize, color, anchor);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = minSize;
            t.resizeTextMaxSize = maxSize;
            if (bold)
            {
                t.fontStyle = FontStyle.Bold;
            }
            return t;
        }

        // ------------------------------------------------------------ Knoepfe

        /// <summary>
        /// Knopf mit Rand und Fuellung. Wirkt als Ganzes auf Eingaben (Root). Die Fuellung wird beim Druecken abgedunkelt.
        /// Kosten stehen rechts im Knopf (Cost), die Beschriftung links (Label).
        /// </summary>
        public static ButtonParts NewButton(string name, Transform parent, string label, int fontSize, Color color)
        {
            ButtonParts p = new ButtonParts();
            Image border = NewImage(name, parent, Color.Lerp(color, Color.white, 0.5f));
            border.sprite = Rounded(24, 1f, 0.6f);
            border.type = Image.Type.Sliced;
            border.raycastTarget = true;
            Image fill = NewRounded("Fill", border.transform, 21, 1f, 0.80f, color);
            Stretch(fill.rectTransform, 3f);

            Button btn = border.gameObject.AddComponent<Button>();
            btn.targetGraphic = fill;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.62f, 0.62f, 0.62f, 1f);
            cb.disabledColor = Color.white;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.04f;
            btn.colors = cb;

            Text t = NewFitText("Label", fill.transform, label, fontSize, 24, Color.white, TextAnchor.MiddleCenter, true);
            Text cost = NewFitText("Cost", fill.transform, "", fontSize, 24, ColGoldLight, TextAnchor.MiddleRight, true);
            cost.gameObject.SetActive(false);

            p.Button = btn;
            p.Root = border.rectTransform;
            p.Border = border;
            p.Bg = fill;
            p.Label = t;
            p.Cost = cost;
            ApplyButtonLayout(p, false);
            return p;
        }

        static void ApplyButtonLayout(ButtonParts b, bool hasCost)
        {
            int mode = hasCost ? 1 : 0;
            if (b.LayoutMode == mode)
            {
                return;
            }
            b.LayoutMode = mode;
            RectTransform l = b.Label.rectTransform;
            RectTransform c = b.Cost.rectTransform;
            if (hasCost)
            {
                l.anchorMin = new Vector2(0f, 0f);
                l.anchorMax = new Vector2(b.LabelShare, 1f);
                l.offsetMin = new Vector2(24f, 6f);
                l.offsetMax = new Vector2(0f, -6f);
                b.Label.alignment = TextAnchor.MiddleLeft;
                c.anchorMin = new Vector2(b.LabelShare, 0f);
                c.anchorMax = new Vector2(1f, 1f);
                c.offsetMin = new Vector2(0f, 6f);
                c.offsetMax = new Vector2(-24f, -6f);
                b.Cost.gameObject.SetActive(true);
            }
            else
            {
                Stretch(l, 8f);
                b.Label.alignment = TextAnchor.MiddleCenter;
                b.Cost.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Setzt Text, Klickbarkeit und Farben. Ein Zeilenumbruch im Text trennt Beschriftung (links) und Kosten (rechts).
        /// Nicht bezahlbar: gedaempft und nicht klickbar.
        /// </summary>
        public static void SetButton(ButtonParts b, string text, bool enabled, Color onColor)
        {
            string label = text == null ? "" : text;
            string cost = null;
            int nl = label.IndexOf('\n');
            if (nl >= 0)
            {
                cost = label.Substring(nl + 1).Replace('\n', ' ');
                label = label.Substring(0, nl);
            }
            bool hasCost = !string.IsNullOrEmpty(cost);
            ApplyButtonLayout(b, hasCost);
            b.Label.text = label;
            b.Cost.text = hasCost ? cost : "";
            b.Button.interactable = enabled;
            if (enabled)
            {
                b.Bg.color = onColor;
                b.Border.color = Color.Lerp(onColor, Color.white, 0.5f);
                b.Label.color = Color.white;
                b.Cost.color = ColGoldLight;
            }
            else
            {
                b.Bg.color = ColDisabled;
                b.Border.color = ColDisabledBorder;
                b.Label.color = ColDisabledText;
                b.Cost.color = ColDisabledText;
            }
        }

        /// <summary>Erledigter Zustand (zum Beispiel Manager aktiv): ruhig gruen, nicht klickbar.</summary>
        public static void SetButtonDone(ButtonParts b, string text)
        {
            ApplyButtonLayout(b, false);
            b.Label.text = text;
            b.Button.interactable = false;
            b.Bg.color = new Color(0.12f, 0.19f, 0.15f, 1f);
            b.Border.color = new Color(0.22f, 0.40f, 0.29f, 1f);
            b.Label.color = ColGoodLight;
        }

        // ------------------------------------------------------------ Balken

        public static BarParts NewBar(string name, Transform parent)
        {
            BarParts p = new BarParts();
            Image bg = NewRounded(name, parent, 14, 0.78f, 1f, ColBar);
            Image fill = NewRounded("Fill", bg.transform, 11, 1f, 0.70f, ColGood);
            RectTransform f = fill.rectTransform;
            f.anchorMin = Vector2.zero;
            f.anchorMax = new Vector2(0f, 1f);
            f.offsetMin = new Vector2(3f, 3f);
            f.offsetMax = new Vector2(-3f, -3f);
            p.Root = bg.rectTransform;
            p.Bg = bg;
            p.Fill = fill;
            return p;
        }

        public static void SetBar(BarParts bar, float fraction, Color color)
        {
            float f = fraction < 0f ? 0f : (fraction > 1f ? 1f : fraction);
            bar.Fill.rectTransform.anchorMax = new Vector2(f, 1f);
            bar.Fill.enabled = f > 0.012f;
            bar.Fill.color = color;
        }
    }
}
