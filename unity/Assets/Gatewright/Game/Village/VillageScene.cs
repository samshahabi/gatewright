using UnityEngine;
using UnityEngine.EventSystems;

namespace Gatewright.Game
{
    /// <summary>
    /// Baut die Dorfszene per Code und legt sie nach VillageLayout aus: Kamera (oben 70 Prozent), Himmel, Hügel und Boden
    /// je Ära, fünf Bauplätze von links Richtung Mitte, Mauer rechts. Keine .unity Datei nötig.
    /// Echte Bilder: Resources/Village/BuildingArt_* und EraArt_* (siehe BuildingArt, EraArt).
    /// </summary>
    public sealed class VillageScene
    {
        sealed class EraLayer
        {
            public GameObject Root;
            public SpriteRenderer Sky, Hills, Ground;
            public bool SkyCustom, HillsCustom, GroundCustom;
        }

        public Transform Root { get; private set; }
        public Camera SceneCamera { get; private set; }
        public BuildingView[] Buildings { get; private set; }
        public VillageGeometry Geometry { get; private set; }
        public int ShownEra { get; private set; } = -1;

        Camera _backdrop;
        EraLayer[] _eras;
        Transform _wall;

        public static VillageScene Build(Transform parent)
        {
            VillageScene s = new VillageScene();
            s.Create(parent);
            return s;
        }

        void Create(Transform parent)
        {
            GameObject rootGo = new GameObject("Dorfszene");
            Root = rootGo.transform;
            if (parent != null) Root.SetParent(parent, false);

            CreateCameras();
            EnsureEventSystem(Root);

            _eras = new EraLayer[VillageConst.EraCount];
            for (int e = 0; e < VillageConst.EraCount; e++) _eras[e] = CreateEra(e);

            Buildings = new BuildingView[VillageConst.BuildingCount];
            for (int i = 0; i < VillageConst.BuildingCount; i++)
            {
                BuildingId id = (BuildingId)i;
                string name = i < GameTexts.BusinessNames.Length ? GameTexts.BusinessNames[i] : VillageConst.BuildingKeys[i];
                GameObject go = new GameObject(name);
                go.transform.SetParent(Root, false);
                BuildingView v = go.AddComponent<BuildingView>();
                v.Init(id, Resources.Load<BuildingArt>(VillageConst.BuildingArtResource(id)));
                Buildings[i] = v;
            }

            GameObject wallGo = new GameObject("Mauer");
            wallGo.transform.SetParent(Root, false);
            SpriteRenderer wr = wallGo.AddComponent<SpriteRenderer>();
            wr.sprite = PlaceholderSprites.Wall();
            wr.sortingOrder = VillageLayers.Wall;
            _wall = wallGo.transform;

            Layout(Screen.width, Screen.height);
            ShowEra(0);
        }

        void CreateCameras()
        {
            // Hintergrund Kamera: füllt den ganzen Bildschirm einfarbig, damit unter der Szene nichts flackert.
            GameObject bg = new GameObject("DorfHintergrundKamera");
            bg.transform.SetParent(Root, false);
            _backdrop = bg.AddComponent<Camera>();
            _backdrop.orthographic = true;
            _backdrop.clearFlags = CameraClearFlags.SolidColor;
            _backdrop.backgroundColor = new Color(0.09f, 0.09f, 0.12f, 1f);
            _backdrop.cullingMask = 0;
            _backdrop.depth = -10f;

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject cg = new GameObject("DorfKamera");
                cg.tag = "MainCamera";
                cg.transform.SetParent(Root, false);
                cam = cg.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.47f, 0.7f, 0.92f, 1f);
            cam.depth = 0f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            // Tippen auf Gebäude: Physics2DRaycaster an der Kamera, das EventSystem liefert OnPointerClick.
            if (cam.GetComponent<Physics2DRaycaster>() == null) cam.gameObject.AddComponent<Physics2DRaycaster>();
            SceneCamera = cam;
        }

        // Gleiche Beschaffung wie GameView.EnsureEventSystem, damit die Szene nicht von der Oberfläche abhängt.
        static void EnsureEventSystem(Transform parent)
        {
            if (EventSystem.current != null) return;
            GameObject go = new GameObject("EventSystem");
            go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();
            System.Type t = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (t != null)
            {
                Component module = go.AddComponent(t);
                System.Reflection.MethodInfo assign = t.GetMethod("AssignDefaultActions");
                if (assign != null) assign.Invoke(module, null);
            }
            else
            {
                go.AddComponent<StandaloneInputModule>();
            }
        }

        EraLayer CreateEra(int era)
        {
            EraLayer l = new EraLayer();
            GameObject go = new GameObject("Aera" + (era + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
            go.transform.SetParent(Root, false);
            l.Root = go;
            EraArt art = Resources.Load<EraArt>(VillageConst.EraArtResource(era));

            Sprite sky = art != null ? art.sky : null;
            l.SkyCustom = sky != null;
            l.Sky = MakeLayer(go.transform, "Himmel", sky != null ? sky : PlaceholderSprites.Sky(era), VillageLayers.Sky);
            Sprite hills = art != null ? art.hills : null;
            l.HillsCustom = hills != null;
            l.Hills = MakeLayer(go.transform, "Huegel", hills != null ? hills : PlaceholderSprites.Hills(era), VillageLayers.Hills);
            Sprite ground = art != null ? art.ground : null;
            l.GroundCustom = ground != null;
            l.Ground = MakeLayer(go.transform, "Boden", ground != null ? ground : PlaceholderSprites.Ground(era), VillageLayers.Ground);
            go.SetActive(false);
            return l;
        }

        static SpriteRenderer MakeLayer(Transform parent, string name, Sprite sprite, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        /// <summary>Skaliert einen Hintergrund. Platzhalter werden gestreckt, echte Bilder bleiben im Seitenverhältnis.</summary>
        static void Fit(SpriteRenderer r, float w, float h, bool custom, bool cover)
        {
            if (r == null || r.sprite == null) return;
            Vector3 b = r.sprite.bounds.size;
            if (!(b.x > 0f) || !(b.y > 0f)) return;
            float sx = w / b.x;
            float sy = h / b.y;
            if (custom)
            {
                float s = cover ? Mathf.Max(sx, sy) : sx;
                sx = s;
                sy = s;
            }
            r.transform.localScale = new Vector3(sx, sy, 1f);
        }

        /// <summary>Legt alles nach der Bildschirmgröße aus. Bei Drehung oder neuer Größe erneut aufrufen.</summary>
        public void Layout(float screenW, float screenH)
        {
            VillageGeometry g = VillageLayout.Compute(screenW, screenH);
            Geometry = g;

            SceneCamera.rect = new Rect(g.ViewX, g.ViewY, g.ViewW, g.ViewH);
            SceneCamera.orthographicSize = g.OrthoSize;
            SceneCamera.transform.position = new Vector3(0f, 0f, -10f);

            for (int e = 0; e < _eras.Length; e++)
            {
                EraLayer l = _eras[e];
                Fit(l.Sky, g.VisibleWidth, g.VisibleHeight, l.SkyCustom, true);
                l.Sky.transform.localPosition = new Vector3(0f, 0f, 0f);
                Fit(l.Hills, g.VisibleWidth, g.HillsHeight, l.HillsCustom, false);
                l.Hills.transform.localPosition = new Vector3(0f, g.GroundY - 0.05f, 0f);
                Fit(l.Ground, g.VisibleWidth, g.GroundY - g.Bottom, l.GroundCustom, false);
                l.Ground.transform.localPosition = new Vector3(0f, g.Bottom, 0f);
            }

            for (int i = 0; i < Buildings.Length; i++)
            {
                Buildings[i].transform.localPosition = new Vector3(g.SlotX[i], g.BuildingBaseY, 0f);
            }
            _wall.localPosition = new Vector3(g.WallX, g.BuildingBaseY, 0f);
        }

        public void ShowEra(int era)
        {
            if (era < 0) era = 0;
            if (era >= _eras.Length) era = _eras.Length - 1;
            if (era == ShownEra) return;
            for (int e = 0; e < _eras.Length; e++) _eras[e].Root.SetActive(e == era);
            ShownEra = era;
        }

        /// <summary>Übernimmt Stufen und Ära aus dem Anzeigemodell. animate false beim ersten Einlesen.</summary>
        public void ApplyModel(VillageModel m, bool animate)
        {
            if (m == null) return;
            for (int i = 0; i < Buildings.Length; i++) Buildings[i].SetStage(m.Stages[i], animate);
            ShowEra(m.EraIndex);
        }
    }
}
