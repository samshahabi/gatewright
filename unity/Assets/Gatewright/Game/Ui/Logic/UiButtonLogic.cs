using System;

namespace Gatewright.Game
{
    public enum ButtonVisual { Normal = 0, Pressed = 1, Disabled = 2 }

    /// <summary>Kaufen Knopf: leistbar oder nicht, und welcher Zustand angezeigt wird. Reine Logik.</summary>
    public static class BuyLogic
    {
        /// <summary>Gold reicht fuer die Kosten? NaN und negative Kosten gelten als nicht leistbar, unendliche Kosten auch.</summary>
        public static bool CanAfford(double gold, double cost)
        {
            if (double.IsNaN(gold) || double.IsNaN(cost)) return false;
            if (cost < 0 || double.IsInfinity(cost)) return false;
            return gold >= cost;
        }

        /// <summary>Nicht leistbar gibt immer Disabled, auch wenn gerade gedrueckt wird.</summary>
        public static ButtonVisual Visual(bool affordable, bool pressed)
        {
            if (!affordable) return ButtonVisual.Disabled;
            return pressed ? ButtonVisual.Pressed : ButtonVisual.Normal;
        }

        public const float PressedScale = 0.96f;

        public static float ScaleFor(ButtonVisual v)
        {
            return v == ButtonVisual.Pressed ? PressedScale : 1f;
        }
    }
}
