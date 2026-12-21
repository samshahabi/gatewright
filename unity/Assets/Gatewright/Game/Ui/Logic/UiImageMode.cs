using System;

namespace Gatewright.Game
{
    /// <summary>Wie ein UI Bild gezeichnet wird.</summary>
    public enum UiImageMode
    {
        /// <summary>9 Slice: Ecken fest, Mitte gestreckt (Image.Type.Sliced).</summary>
        Sliced = 0,
        /// <summary>Ganzes Bild im Seitenverhältnis (Image.Type.Simple mit preserveAspect).</summary>
        PreserveAspect = 1
    }

    /// <summary>Entscheidet aus der Sprite Border, ob ein UI Bild gesliced oder seitentreu gezeichnet wird. Rein, getestet.</summary>
    public static class UiImageModes
    {
        /// <summary>Border links, unten, rechts, oben in Pixeln. Mindestens ein Rand größer 0 heißt 9 Slice.</summary>
        public static UiImageMode For(float left, float bottom, float right, float top)
        {
            return (left > 0f || bottom > 0f || right > 0f || top > 0f) ? UiImageMode.Sliced : UiImageMode.PreserveAspect;
        }
    }
}
