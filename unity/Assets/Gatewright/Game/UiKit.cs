using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    internal sealed class ButtonParts
    {
        public Button Button;
        public Image Bg;
        public Text Label;
    }

    internal sealed class BarParts
    {
        public Image Bg;
        public Image Fill;
    }

    /// <summary>Kleine Fabrik fuer uGUI Bausteine. Nur Farbflaechen und die eingebaute Schrift.</summary>
    internal static class UiKit
    {
        public static readonly Color ColBg = new Color(0.07f, 0.08f, 0.10f, 1f);
        public static readonly Color ColCard = new Color(0.13f, 0.14f, 0.17f, 1f);
        public static readonly Color ColText = new Color(0.94f, 0.94f, 0.96f, 1f);
        public static readonly Color ColMuted = new Color(0.62f, 0.64f, 0.70f, 1f);
        public static readonly Color ColBar = new Color(0.22f, 0.23f, 0.27f, 1f);
        public static readonly Color ColBuy = new Color(0.16f, 0.52f, 0.46f, 1f);
        public static readonly Color ColManager = new Color(0.62f, 0.44f, 0.14f, 1f);
        public static readonly Color ColDefense = new Color(0.22f, 0.40f, 0.70f, 1f);
        public static readonly Color ColPrestige = new Color(0.52f, 0.32f, 0.76f, 1f);
        public static readonly Color ColNeutral = new Color(0.30f, 0.32f, 0.38f, 1f);
        public static readonly Color ColDisabled = new Color(0.22f, 0.23f, 0.26f, 1f);
        public static readonly Color ColDisabledText = new Color(0.50f, 0.52f, 0.56f, 1f);
        public static readonly Color ColGood = new Color(0.25f, 0.70f, 0.40f, 1f);
        public static readonly Color ColWarn = new Color(0.92f, 0.76f, 0.20f, 1f);
        public static readonly Color ColBad = new Color(0.85f, 0.28f, 0.25f, 1f);
        public static readonly Color ColWave = new Color(0.30f, 0.60f, 0.90f, 1f);

        static Font _font;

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

        /// <summary>Feste Groesse, verankert an einer Ecke oder Mitte (Anker gleich Pivot).</summary>
        public static void Fixed(RectTransform rt, Vector2 anchorAndPivot, Vector2 size, Vector2 position)
        {
            rt.anchorMin = anchorAndPivot;
            rt.anchorMax = anchorAndPivot;
            rt.pivot = anchorAndPivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        public static Image NewImage(string name, Transform parent, Color color)
        {
            RectTransform rt = NewRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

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

        public static ButtonParts NewButton(string name, Transform parent, string label, int fontSize, Color color)
        {
            Image bg = NewImage(name, parent, color);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            cb.disabledColor = Color.white;
            btn.colors = cb;

            Text t = NewText("Label", bg.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 6f);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = fontSize;

            ButtonParts p = new ButtonParts();
            p.Button = btn;
            p.Bg = bg;
            p.Label = t;
            return p;
        }

        /// <summary>Setzt Text, Klickbarkeit und Farbe. Nicht bezahlbar gleich grau und nicht klickbar.</summary>
        public static void SetButton(ButtonParts b, string label, bool enabled, Color onColor)
        {
            b.Label.text = label;
            b.Button.interactable = enabled;
            b.Bg.color = enabled ? onColor : ColDisabled;
            b.Label.color = enabled ? Color.white : ColDisabledText;
        }

        public static BarParts NewBar(string name, Transform parent)
        {
            Image bg = NewImage(name, parent, ColBar);
            Image fill = NewImage("Fill", bg.transform, ColGood);
            RectTransform f = fill.rectTransform;
            f.anchorMin = Vector2.zero;
            f.anchorMax = new Vector2(0f, 1f);
            f.offsetMin = Vector2.zero;
            f.offsetMax = Vector2.zero;
            BarParts p = new BarParts();
            p.Bg = bg;
            p.Fill = fill;
            return p;
        }

        public static void SetBar(BarParts bar, float fraction, Color color)
        {
            float f = fraction < 0f ? 0f : (fraction > 1f ? 1f : fraction);
            bar.Fill.rectTransform.anchorMax = new Vector2(f, 1f);
            bar.Fill.color = color;
        }
    }
}
