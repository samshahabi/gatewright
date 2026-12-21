using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    internal enum UiButtonKind { Buy, Gold, Neutral }
    internal enum UiButtonText { Stacked, Inline, Single }

    /// <summary>
    /// Knopf mit Zustaenden Normal, Gedrueckt, Deaktiviert. Farben kommen aus UiPalette, Grafiken aus UiArt.
    /// Zustand Deaktiviert bedeutet: nicht leistbar oder nicht verfuegbar, nicht klickbar.
    /// </summary>
    internal sealed class UiSkinButton
    {
        public RectTransform Root;
        public Image Bg;
        public Text Label;
        public Text Price;
        public Button Button;

        readonly UiPressable press;
        readonly UiButtonKind kind;
        readonly UiArt.Slot normal, pressedSlot, disabledSlot;
        readonly int radius;
        bool enabled = true;
        bool isPressed;
        ButtonVisual shown = (ButtonVisual)(-1);

        public UiSkinButton(string name, Transform parent, UiArt art, UiButtonKind kind, UiButtonText textMode, int labelSize, int priceSize, int radius)
        {
            this.kind = kind;
            this.radius = radius;
            if (art != null)
            {
                if (kind == UiButtonKind.Buy) { normal = art.buyNormal; pressedSlot = art.buyPressed; disabledSlot = art.buyDisabled; }
                else if (kind == UiButtonKind.Gold) { normal = art.goldNormal; pressedSlot = art.goldPressed; disabledSlot = art.goldDisabled; }
            }

            GameObject go = new GameObject(name, typeof(RectTransform));
            Root = go.GetComponent<RectTransform>();
            Root.SetParent(parent, false);
            Bg = go.AddComponent<Image>();
            Bg.raycastTarget = true;
            Button = go.AddComponent<Button>();
            Button.transition = Selectable.Transition.None;
            Button.targetGraphic = Bg;

            press = go.AddComponent<UiPressable>();
            press.Init(Root);
            press.OnPressedChanged = delegate (bool p) { isPressed = p; Refresh(); };

            Label = UiText.Make("Label", Root, "", labelSize, UiPalette.OnBuy, TextAnchor.MiddleCenter, true, true);
            Price = UiText.Make("Price", Root, "", priceSize, UiPalette.OnBuy, TextAnchor.MiddleCenter, true, true);
            LayoutText(textMode);
            Refresh();
        }

        void LayoutText(UiButtonText mode)
        {
            RectTransform l = Label.rectTransform;
            RectTransform p = Price.rectTransform;
            switch (mode)
            {
                case UiButtonText.Stacked:
                    l.anchorMin = new Vector2(0f, 0.56f); l.anchorMax = new Vector2(1f, 0.96f);
                    p.anchorMin = new Vector2(0f, 0.06f); p.anchorMax = new Vector2(1f, 0.60f);
                    l.offsetMin = l.offsetMax = p.offsetMin = p.offsetMax = Vector2.zero;
                    Label.alignment = TextAnchor.MiddleCenter;
                    Price.alignment = TextAnchor.MiddleCenter;
                    break;
                case UiButtonText.Inline:
                    l.anchorMin = new Vector2(0f, 0f); l.anchorMax = new Vector2(0.62f, 1f);
                    p.anchorMin = new Vector2(0.55f, 0f); p.anchorMax = new Vector2(1f, 1f);
                    l.offsetMin = new Vector2(44f, 8f); l.offsetMax = new Vector2(0f, -8f);
                    p.offsetMin = new Vector2(0f, 8f); p.offsetMax = new Vector2(-44f, -8f);
                    Label.alignment = TextAnchor.MiddleLeft;
                    Price.alignment = TextAnchor.MiddleRight;
                    break;
                default:
                    l.anchorMin = Vector2.zero; l.anchorMax = Vector2.one;
                    l.offsetMin = new Vector2(24f, 8f); l.offsetMax = new Vector2(-24f, -8f);
                    Label.alignment = TextAnchor.MiddleCenter;
                    Price.gameObject.SetActive(false);
                    break;
            }
        }

        /// <summary>Beschriftung und Preis (leer = kein Preis).</summary>
        public void SetContent(string label, string price)
        {
            if (Label.text != label) Label.text = label;
            string p = price == null ? "" : price;
            if (Price.text != p) Price.text = p;
        }

        /// <summary>true = leistbar und klickbar, false = deaktiviert.</summary>
        public void SetEnabled(bool on)
        {
            if (enabled == on) return;
            enabled = on;
            Button.interactable = on;
            press.Active = on;
            if (!on) isPressed = false;
            Refresh();
        }

        public void SetVisible(bool on)
        {
            if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on);
        }

        void Refresh()
        {
            ButtonVisual v = BuyLogic.Visual(enabled, isPressed);
            if (v == shown) return;
            shown = v;

            Rgba fill, text;
            switch (kind)
            {
                case UiButtonKind.Gold: UiPalette.GoldColors(v, out fill, out text); break;
                case UiButtonKind.Neutral: UiPalette.NeutralColors(v, out fill, out text); break;
                default: UiPalette.BuyColors(v, out fill, out text); break;
            }

            UiArt.Slot slot = normal;
            if (v == ButtonVisual.Pressed && UiSprites.HasArt(pressedSlot)) slot = pressedSlot;
            else if (v == ButtonVisual.Disabled && UiSprites.HasArt(disabledSlot)) slot = disabledSlot;
            UiSprites.Apply(Bg, slot, radius, fill);

            // Mit Grafik: fehlt das Sprite fuer den Zustand, wird die normale Grafik abgedunkelt.
            if (UiSprites.HasArt(slot) && ReferenceEquals(slot, normal))
            {
                if (v == ButtonVisual.Pressed) Bg.color = new Color(0.82f, 0.82f, 0.82f, 1f);
                else if (v == ButtonVisual.Disabled) Bg.color = new Color(0.5f, 0.5f, 0.5f, 1f);
            }

            Color tc = UiSprites.ToColor(UiPalette.ButtonText(v, text, UiSprites.HasArt(slot)));
            Label.color = tc;
            Price.color = tc;
        }
    }

    /// <summary>Kleine Fabrik fuer Text Objekte (eingebaute Schrift, kein Raycast).</summary>
    internal static class UiText
    {
        public static Text Make(string name, Transform parent, string text, int size, Rgba color, TextAnchor anchor, bool bold, bool fit)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = UiSprites.Font;
            t.fontSize = size;
            t.color = UiSprites.ToColor(color);
            t.alignment = anchor;
            t.text = text;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            if (bold) t.fontStyle = FontStyle.Bold;
            if (fit)
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = Mathf.Max(12, size / 2);
                t.resizeTextMaxSize = size;
            }
            return t;
        }
    }
}
