using System;

namespace Gatewright.Game
{
    public enum UiTab { Dorf = 0, Mauer = 1, Aera = 2, Shop = 3 }

    /// <summary>Welcher Tab ist aktiv. Reine Logik.</summary>
    public sealed class UiTabsModel
    {
        public const int Count = 4;

        UiTab active = UiTab.Dorf;

        public UiTab Active { get { return active; } }

        public bool IsActive(UiTab t)
        {
            return t == active;
        }

        /// <summary>Wechselt den Tab. Gibt true zurueck, wenn sich etwas geaendert hat. Ungueltige Werte werden ignoriert.</summary>
        public bool Select(UiTab t)
        {
            int i = (int)t;
            if (i < 0 || i >= Count) return false;
            if (t == active) return false;
            active = t;
            return true;
        }

        public static UiTab FromIndex(int i)
        {
            if (i < 0 || i >= Count) return UiTab.Dorf;
            return (UiTab)i;
        }
    }
}
