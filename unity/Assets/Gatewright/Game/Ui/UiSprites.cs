using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    /// <summary>
    /// Platzhalter Sprites (abgerundete Farbflaechen, 9 Slice) und das Anwenden eines UiArt Slots auf ein Image.
    /// Ist im Slot ein Sprite gesetzt, ersetzt es den Platzhalter. Die Farbe des Images wird dann Weiss (die Grafik bringt ihre Farbe mit).
    /// </summary>
    internal static class UiSprites
    {
        const float Ppu = 100f;

        static readonly Dictionary<int, Sprite> placeholders = new Dictionary<int, Sprite>();
        static readonly Dictionary<Sprite, Dictionary<Vector4, Sprite>> bordered = new Dictionary<Sprite, Dictionary<Vector4, Sprite>>();
        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 32);
                return font;
            }
        }

        public static Color ToColor(Rgba c)
        {
            return new Color(c.R, c.G, c.B, c.A);
        }

        /// <summary>Weisses abgerundetes Rechteck mit 9 Slice Rand (radius + 1). Die Farbe kommt ueber Image.color.</summary>
        public static Sprite Placeholder(int radius)
        {
            if (radius < 1) radius = 1;
            Sprite sp;
            if (placeholders.TryGetValue(radius, out sp) && sp != null) return sp;

            int b = radius + 1;
            int s = 2 * b + 2;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[s * s];
            float half = s * 0.5f;
            float flat = half - radius;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - flat;
                    float dy = Mathf.Abs(y + 0.5f - half) - flat;
                    float ox = Mathf.Max(dx, 0f);
                    float oy = Mathf.Max(dy, 0f);
                    float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * s + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            placeholders[radius] = sp;
            return sp;
        }

        /// <summary>Liefert das Sprite des Slots, mit der Border aus dem Slot, falls dort eine gesetzt ist.</summary>
        static Sprite Resolve(UiArt.Slot slot)
        {
            if (slot == null || slot.sprite == null) return null;
            Vector4 b = slot.border;
            if (b.x <= 0f && b.y <= 0f && b.z <= 0f && b.w <= 0f) return slot.sprite;

            Dictionary<Vector4, Sprite> perBorder;
            if (!bordered.TryGetValue(slot.sprite, out perBorder))
            {
                perBorder = new Dictionary<Vector4, Sprite>();
                bordered[slot.sprite] = perBorder;
            }
            Sprite cached;
            if (perBorder.TryGetValue(b, out cached) && cached != null) return cached;
            Sprite src = slot.sprite;
            Sprite made = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect, b);
            perBorder[b] = made;
            return made;
        }

        public static bool HasArt(UiArt.Slot slot)
        {
            return slot != null && slot.sprite != null;
        }

        /// <summary>
        /// Setzt Sprite und Farbe. Mit Grafik im Slot: Grafik (9 Slice) und Weiss, sonst Platzhalter mit placeholderColor.
        /// </summary>
        public static void Apply(Image img, UiArt.Slot slot, int radius, Rgba placeholderColor)
        {
            Sprite art = Resolve(slot);
            if (art != null)
            {
                img.sprite = art;
                // 9 Slice nur mit Border, sonst ganzes Bild im Seitenverhaeltnis (nicht verzerrt).
                Vector4 border = art.border;
                bool sliced = UiImageModes.For(border.x, border.y, border.z, border.w) == UiImageMode.Sliced;
                img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                img.preserveAspect = !sliced;
                img.color = Color.white;
                float m = slot.pixelsPerUnitMultiplier;
                img.pixelsPerUnitMultiplier = (m > 0.01f) ? m : 1f;
            }
            else
            {
                img.sprite = Placeholder(radius);
                img.type = Image.Type.Sliced;
                img.preserveAspect = false;
                img.color = ToColor(placeholderColor);
                img.pixelsPerUnitMultiplier = 1f;
            }
        }
    }
}
