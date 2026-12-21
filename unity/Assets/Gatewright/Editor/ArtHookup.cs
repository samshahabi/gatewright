using System.Collections.Generic;
using System.IO;
using System.Text;
using Gatewright.Game;
using UnityEditor;
using UnityEngine;

namespace Gatewright.EditorTools
{
    /// <summary>
    /// Menü Gatewright/Art verbinden: setzt die Import Einstellungen aller Bilder unter Assets/Gatewright/Art
    /// (außer Reference und _src) und legt die ScriptableObjects für Dorf und Oberfläche an oder aktualisiert sie.
    /// Mehrfach ausführbar: unveränderte Importer werden nicht neu importiert, vorhandene Assets werden überschrieben.
    /// Regeln (Ordner, Pixel pro Einheit, Pivot, Namen) stehen getestet in ArtImportRules.
    /// </summary>
    public static class ArtHookup
    {
        const string ArtDir = "Assets/Gatewright/Art";
        const string ResourcesDir = "Assets/Gatewright/Resources";
        const string VillageResDir = ResourcesDir + "/Village";
        const string SlicesPath = ArtDir + "/Ui/slices.json";
        const string IosPlatform = "iPhone";

        [MenuItem("Gatewright/Art verbinden")]
        public static void Run()
        {
            var log = new StringBuilder();
            int warnings = 0;

            // a) Import Einstellungen
            Dictionary<string, float[]> slices = LoadSlices(log, ref warnings);
            int seen = 0, changed = 0;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    ArtKind kind = ArtImportRules.KindOf(path);
                    if (kind == ArtKind.None) continue;
                    TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (imp == null) continue;
                    seen++;
                    if (Configure(imp, path, kind, slices))
                    {
                        imp.SaveAndReimport();
                        changed++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();
            log.AppendLine("Import: " + seen + " Bilder geprüft, " + changed + " neu eingestellt.");

            // b) ScriptableObjects
            EnsureFolder(ResourcesDir);
            EnsureFolder(VillageResDir);
            int missing = 0;
            for (int i = 0; i < VillageConst.BuildingCount; i++)
            {
                BuildingId id = (BuildingId)i;
                BuildingArt art = LoadOrCreate<BuildingArt>(VillageResDir + "/BuildingArt_" + VillageConst.BuildingKeys[i] + ".asset");
                if (art.stages == null || art.stages.Length != VillageConst.StageCount) art.stages = new Sprite[VillageConst.StageCount];
                for (int s = 1; s <= VillageConst.StageCount; s++)
                {
                    art.stages[s - 1] = FindSprite("Buildings", ArtImportRules.BuildingFile(id, s), log, ref missing);
                }
                EditorUtility.SetDirty(art);
            }

            BuildingArt wall = LoadOrCreate<BuildingArt>(VillageResDir + "/WallArt.asset");
            if (wall.stages == null || wall.stages.Length != VillageConst.StageCount) wall.stages = new Sprite[VillageConst.StageCount];
            for (int s = 1; s <= VillageConst.StageCount; s++)
            {
                wall.stages[s - 1] = FindSprite("Wall", ArtImportRules.WallFile(s), log, ref missing);
            }
            EditorUtility.SetDirty(wall);

            for (int e = 0; e < VillageConst.EraCount; e++)
            {
                EraArt era = LoadOrCreate<EraArt>(VillageResDir + "/EraArt_" + (e + 1) + ".asset");
                // Das Ära Bild ist eine ganze Landschaft: als Himmel (Cover), Hügel und Boden bleiben leer und werden ausgeblendet.
                era.sky = FindSprite("Eras", ArtImportRules.EraFile(e), log, ref missing);
                EditorUtility.SetDirty(era);
            }

            UiArt ui = LoadOrCreate<UiArt>(ResourcesDir + "/UiArt.asset");
            SetSlot(ui.woodPanel, FindSprite("Ui", "WoodPanel", log, ref missing));
            SetSlot(ui.buyNormal, FindSprite("Ui", "BuyButton", log, ref missing));
            SetSlot(ui.topBar, FindSprite("Ui", "TopBar", log, ref missing));
            SetSlot(ui.tabBar, FindSprite("Ui", "TabBar", log, ref missing));
            int icons = AssignIcons(ui, log, ref warnings);
            EditorUtility.SetDirty(ui);

            AssetDatabase.SaveAssets();
            warnings += missing;
            log.Insert(0, "Gatewright Art verbinden fertig. Symbole zugeordnet: " + icons + ", fehlende Bilder: " + missing + ", Warnungen gesamt: " + warnings + "\n");
            Debug.Log(log.ToString());
        }

        // ------------------------------------------------------------------ Import

        /// <summary>Für den AssetPostprocessor: dieselben Regeln auf ein neues Bild anwenden (ohne Reimport, läuft im Import).</summary>
        internal static void ConfigureNew(TextureImporter imp, string path)
        {
            ArtKind kind = ArtImportRules.KindOf(path);
            if (kind == ArtKind.None) return;
            Dictionary<string, float[]> slices = null;
            if (kind == ArtKind.Ui)
            {
                int w = 0;
                slices = LoadSlices(null, ref w);
            }
            Configure(imp, path, kind, slices);
        }

        /// <summary>Setzt die Werte und meldet, ob sich etwas geändert hat.</summary>
        static bool Configure(TextureImporter imp, string path, ArtKind kind, Dictionary<string, float[]> slices)
        {
            ArtImportSpec spec = ArtImportRules.SpecFor(kind);
            bool changed = false;

            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
            if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (imp.maxTextureSize != spec.MaxTextureSize) { imp.maxTextureSize = spec.MaxTextureSize; changed = true; }
            if (!Mathf.Approximately(imp.spritePixelsPerUnit, spec.PixelsPerUnit)) { imp.spritePixelsPerUnit = spec.PixelsPerUnit; changed = true; }

            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            int align = spec.PivotBottom ? (int)SpriteAlignment.BottomCenter : (int)SpriteAlignment.Center;
            if (st.spriteAlignment != align) { st.spriteAlignment = align; changed = true; }
            Vector2 pivot = spec.PivotBottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
            if (st.spritePivot != pivot) { st.spritePivot = pivot; changed = true; }
            // FullRect: Pivot liegt exakt an der Bildkante (Füße am Boden), 9 Slice braucht ohnehin FullRect.
            if (st.spriteMeshType != SpriteMeshType.FullRect) { st.spriteMeshType = SpriteMeshType.FullRect; changed = true; }
            imp.SetTextureSettings(st);

            Vector4 border = Vector4.zero;
            if (spec.UseSlices && slices != null)
            {
                float[] b;
                if (slices.TryGetValue(ArtImportRules.BaseName(path), out b)) border = new Vector4(b[0], b[1], b[2], b[3]);
            }
            if (imp.spriteBorder != border) { imp.spriteBorder = border; changed = true; }

            // iOS: ASTC, UI feiner (4x4) wegen der Kanten, Szene 6x6.
            TextureImporterPlatformSettings ios = imp.GetPlatformTextureSettings(IosPlatform);
            TextureImporterFormat fmt = (kind == ArtKind.Ui || kind == ArtKind.Icon) ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
            if (!ios.overridden || ios.format != fmt || ios.maxTextureSize != spec.MaxTextureSize)
            {
                ios.name = IosPlatform;
                ios.overridden = true;
                ios.format = fmt;
                ios.maxTextureSize = spec.MaxTextureSize;
                imp.SetPlatformTextureSettings(ios);
                changed = true;
            }
            return changed;
        }

        static Dictionary<string, float[]> LoadSlices(StringBuilder log, ref int warnings)
        {
            string full = Path.Combine(Directory.GetCurrentDirectory(), SlicesPath);
            if (!File.Exists(full))
            {
                if (log != null) { log.AppendLine("Warnung: " + SlicesPath + " fehlt, UI Teile ohne 9 Slice Border."); warnings++; }
                return new Dictionary<string, float[]>();
            }
            Dictionary<string, float[]> d = ArtImportRules.ParseSlices(File.ReadAllText(full));
            if (log != null) log.AppendLine("slices.json: " + d.Count + " Einträge.");
            return d;
        }

        // ------------------------------------------------------------------ Assets

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static Sprite FindSprite(string folder, string baseName, StringBuilder log, ref int missing)
        {
            string path = ArtDir + "/" + folder + "/" + baseName + ".png";
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
            {
                missing++;
                string msg = "Art verbinden: " + path + " fehlt oder ist kein Sprite, Platzhalter bleibt.";
                Debug.LogWarning(msg);
                log.AppendLine("Warnung: " + msg);
            }
            return sp;
        }

        static void SetSlot(UiArt.Slot slot, Sprite sp)
        {
            if (slot == null) return;
            slot.sprite = sp;
            // Border kommt aus dem Import (slices.json), der Slot überschreibt nichts.
            slot.border = Vector4.zero;
        }

        /// <summary>Ordnet Icons/A_*.png und B_*.png nach Namen den Betriebs und Tab Symbolen zu. A vor B.</summary>
        static int AssignIcons(UiArt ui, StringBuilder log, ref int warnings)
        {
            if (ui.buildingIcons == null || ui.buildingIcons.Length != VillageConst.BuildingCount) ui.buildingIcons = new Sprite[VillageConst.BuildingCount];
            if (ui.tabIcons == null || ui.tabIcons.Length != 4) ui.tabIcons = new Sprite[4];
            for (int i = 0; i < ui.buildingIcons.Length; i++) ui.buildingIcons[i] = null;
            for (int i = 0; i < ui.tabIcons.Length; i++) ui.tabIcons[i] = null;

            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir + "/Icons" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (ArtImportRules.KindOf(p) == ArtKind.Icon) paths.Add(p);
            }
            paths.Sort(System.StringComparer.Ordinal); // A_ vor B_

            int assigned = 0;
            var unused = new List<string>();
            foreach (string p in paths)
            {
                string name = ArtImportRules.BaseName(p);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (sp == null) continue;
                int b = ArtImportRules.BuildingIconIndex(name);
                int t = ArtImportRules.TabIconIndex(name);
                bool used = false;
                if (b >= 0 && ui.buildingIcons[b] == null) { ui.buildingIcons[b] = sp; used = true; }
                else if (t >= 0 && ui.tabIcons[t] == null) { ui.tabIcons[t] = sp; used = true; }
                if (used) assigned++; else unused.Add(name);
            }
            for (int i = 0; i < ui.buildingIcons.Length; i++)
            {
                if (ui.buildingIcons[i] == null) { warnings++; log.AppendLine("Warnung: kein Symbol für Betrieb " + VillageConst.BuildingKeys[i] + "."); }
            }
            string[] tabs = { "Dorf", "Mauer", "Ära", "Shop" };
            for (int i = 0; i < ui.tabIcons.Length; i++)
            {
                if (ui.tabIcons[i] == null) { warnings++; log.AppendLine("Warnung: kein Symbol für Tab " + tabs[i] + "."); }
            }
            if (unused.Count > 0) log.AppendLine("Nicht zugeordnete Symbole (" + unused.Count + "): " + string.Join(", ", unused.ToArray()));
            return assigned;
        }
    }

    /// <summary>Wendet die Import Regeln automatisch auf neue Bilder unter Assets/Gatewright/Art an (nur beim ersten Import).</summary>
    public sealed class ArtImportPostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (ArtImportRules.KindOf(assetPath) == ArtKind.None) return;
            TextureImporter imp = assetImporter as TextureImporter;
            if (imp == null || !imp.importSettingsMissing) return;
            ArtHookup.ConfigureNew(imp, assetPath);
        }
    }
}
