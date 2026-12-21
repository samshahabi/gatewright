using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>Macht aus den Platzhalter Pixeln Sprites. Zwischengespeichert, je Sprite nur einmal erzeugt.</summary>
    public static class PlaceholderSprites
    {
        static Sprite[,] buildings;
        static Sprite puff;
        static Sprite wall;

        public static Sprite FromPixels(byte[] rgba, int w, int h, float ppu, Vector2 pivot, FilterMode filter)
        {
            Color32[] colors = new Color32[w * h];
            for (int i = 0; i < colors.Length; i++)
            {
                int k = i * 4;
                colors[i] = new Color32(rgba[k], rgba[k + 1], rgba[k + 2], rgba[k + 3]);
            }
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = filter;
            tex.SetPixels32(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), pivot, ppu, 0u, SpriteMeshType.FullRect);
        }

        /// <summary>Gebäude Platzhalter für Betrieb und Stufe 0 bis 5. Pivot unten Mitte.</summary>
        public static Sprite Building(BuildingId id, int stage)
        {
            if (buildings == null) buildings = new Sprite[VillageConst.BuildingCount, VillageConst.StageCount + 1];
            int b = (int)id;
            if (!VillageConst.IsValid(id)) b = 0;
            int s = stage < 0 ? 0 : (stage > VillageConst.StageCount ? VillageConst.StageCount : stage);
            Sprite sp = buildings[b, s];
            if (sp == null)
            {
                int w, h;
                byte[] px = VillagePlaceholderPixels.Building(b, s, out w, out h);
                sp = FromPixels(px, w, h, VillagePlaceholderPixels.Ppu, new Vector2(0.5f, 0f), FilterMode.Point);
                buildings[b, s] = sp;
            }
            return sp;
        }

        public static Sprite Wall()
        {
            if (wall == null)
            {
                int w, h;
                byte[] px = VillagePlaceholderPixels.Wall(out w, out h);
                wall = FromPixels(px, w, h, VillagePlaceholderPixels.Ppu, new Vector2(0.5f, 0f), FilterMode.Point);
            }
            return wall;
        }

        public static Sprite Puff()
        {
            if (puff == null)
            {
                byte[] px = VillagePlaceholderPixels.Puff(16);
                puff = FromPixels(px, 16, 16, 32f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear);
            }
            return puff;
        }

        // Hintergründe: 1 Pixel je Einheit, die Szene skaliert sie auf den sichtbaren Bereich.
        public const int SkyW = 4, SkyH = 64, HillsW = 64, HillsH = 16, GroundW = 4, GroundH = 16;

        public static Sprite Sky(int era)
        {
            byte[] px = VillagePlaceholderPixels.Sky(era, SkyW, SkyH);
            return FromPixels(px, SkyW, SkyH, 1f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear);
        }

        public static Sprite Hills(int era)
        {
            byte[] px = VillagePlaceholderPixels.Hills(era, HillsW, HillsH);
            return FromPixels(px, HillsW, HillsH, 1f, new Vector2(0.5f, 0f), FilterMode.Bilinear);
        }

        public static Sprite Ground(int era)
        {
            byte[] px = VillagePlaceholderPixels.Ground(era, GroundW, GroundH);
            return FromPixels(px, GroundW, GroundH, 1f, new Vector2(0.5f, 0f), FilterMode.Point);
        }
    }
}
