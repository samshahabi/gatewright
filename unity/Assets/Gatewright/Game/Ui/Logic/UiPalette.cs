using System;

namespace Gatewright.Game
{
    /// <summary>Farbe ohne UnityEngine, Werte 0..1.</summary>
    public struct Rgba
    {
        public float R, G, B, A;

        public Rgba(float r, float g, float b, float a)
        {
            R = r; G = g; B = b; A = a;
        }

        public static Rgba FromHex(int rgb, float alpha)
        {
            return new Rgba(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
        }

        public static Rgba FromHex(int rgb)
        {
            return FromHex(rgb, 1f);
        }

        public Rgba WithAlpha(float a)
        {
            return new Rgba(R, G, B, a);
        }

        /// <summary>Faktor kleiner 1 dunkelt ab, groesser 1 hellt auf (Alpha bleibt).</summary>
        public Rgba Scale(float f)
        {
            return new Rgba(Clamp(R * f), Clamp(G * f), Clamp(B * f), A);
        }

        public static Rgba Lerp(Rgba a, Rgba b, float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return new Rgba(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
        }

        /// <summary>Relative Leuchtdichte nach WCAG (sRGB).</summary>
        public float Luminance()
        {
            return 0.2126f * Lin(R) + 0.7152f * Lin(G) + 0.0722f * Lin(B);
        }

        /// <summary>Kontrastverhaeltnis nach WCAG, 1 bis 21.</summary>
        public static float Contrast(Rgba a, Rgba b)
        {
            float la = a.Luminance(), lb = b.Luminance();
            float hi = Math.Max(la, lb), lo = Math.Min(la, lb);
            return (hi + 0.05f) / (lo + 0.05f);
        }

        static float Lin(float c)
        {
            return c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055f) / 1.055f, 2.4);
        }

        static float Clamp(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }

    /// <summary>Farben des neuen Oberflaechen Geruests. Gruen nur fuer Kaufen, Gold fuer Auszeichnung und Aera.</summary>
    public static class UiPalette
    {
        public static readonly Rgba WoodDark = Rgba.FromHex(0x1B1612);
        public static readonly Rgba Wood = Rgba.FromHex(0x241B15);
        public static readonly Rgba WoodLight = Rgba.FromHex(0x33271D);
        public static readonly Rgba WoodEdge = Rgba.FromHex(0x4A3A2B);
        public static readonly Rgba Gold = Rgba.FromHex(0xE0B24A);
        public static readonly Rgba Buy = Rgba.FromHex(0x8DBF6F);
        public static readonly Rgba Text = Rgba.FromHex(0xF4ECDC);
        public static readonly Rgba Muted = Rgba.FromHex(0xC9BCA6);
        public static readonly Rgba DisabledFill = Rgba.FromHex(0x3A3027);
        public static readonly Rgba DisabledText = Rgba.FromHex(0x9B8F7C);
        public static readonly Rgba TopBarFill = Rgba.FromHex(0x1B1612, 0.72f);
        public static readonly Rgba Scrim = Rgba.FromHex(0x000000, 0.45f);

        /// <summary>Gefahr Balken: ruhig, warnend, kritisch. Kein Gruen, das bleibt dem Kaufen vorbehalten.</summary>
        public static readonly Rgba DangerLow = Rgba.FromHex(0x8FAFC8);
        public static readonly Rgba DangerMedium = Rgba.FromHex(0xE09A3A);
        public static readonly Rgba DangerHigh = Rgba.FromHex(0xD9614C);
        /// <summary>Leere Spur unter Balken.</summary>
        public static readonly Rgba BarTrack = WoodDark;

        public static Rgba DangerColor(DangerBand band)
        {
            switch (band)
            {
                case DangerBand.High: return DangerHigh;
                case DangerBand.Medium: return DangerMedium;
                default: return DangerLow;
            }
        }

        public static readonly Rgba OnBuy = WoodDark;
        public static readonly Rgba OnGold = WoodDark;

        /// <summary>
        /// Textfarbe auf einem Knopf. Die Grafiken (UiArt) sind dunkel gemalt, dort braucht es helle Schrift.
        /// Ohne Grafik bleibt die Farbe aus dem Zustand (dunkle Schrift auf hellem Platzhalter).
        /// </summary>
        public static Rgba ButtonText(ButtonVisual v, Rgba stateText, bool hasArt)
        {
            if (!hasArt) return stateText;
            return v == ButtonVisual.Disabled ? DisabledText : Text;
        }

        /// <summary>Farben eines Kaufen Knopfes je Zustand.</summary>
        public static void BuyColors(ButtonVisual v, out Rgba fill, out Rgba text)
        {
            switch (v)
            {
                case ButtonVisual.Pressed:
                    fill = Buy.Scale(0.82f);
                    text = OnBuy;
                    break;
                case ButtonVisual.Disabled:
                    fill = DisabledFill;
                    text = DisabledText;
                    break;
                default:
                    fill = Buy;
                    text = OnBuy;
                    break;
            }
        }

        /// <summary>Farben eines ruhigen Knopfes (zum Beispiel Abbrechen), weder gruen noch gold.</summary>
        public static void NeutralColors(ButtonVisual v, out Rgba fill, out Rgba text)
        {
            switch (v)
            {
                case ButtonVisual.Pressed:
                    fill = WoodEdge.Scale(0.82f);
                    text = Text;
                    break;
                case ButtonVisual.Disabled:
                    fill = DisabledFill;
                    text = DisabledText;
                    break;
                default:
                    fill = WoodEdge;
                    text = Text;
                    break;
            }
        }

        /// <summary>Farben des Gold Knopfes (Aera) je Zustand.</summary>
        public static void GoldColors(ButtonVisual v, out Rgba fill, out Rgba text)
        {
            switch (v)
            {
                case ButtonVisual.Pressed:
                    fill = Gold.Scale(0.82f);
                    text = OnGold;
                    break;
                case ButtonVisual.Disabled:
                    fill = DisabledFill;
                    text = DisabledText;
                    break;
                default:
                    fill = Gold;
                    text = OnGold;
                    break;
            }
        }
    }
}
