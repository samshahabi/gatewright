using UnityEngine;
using UnityEngine.EventSystems;

namespace Gatewright.Game
{
    /// <summary>
    /// Ein Bauplatz mit Gebäude. SetStage(0 bis 5): 0 ist der leere Bauplatz, 1 bis 5 sind die Ausbaustufen.
    /// Bilder: BuildingArt (echte Sprites) oder Platzhalter. Antippen löst VillageEvents.OnBuildingTapped aus
    /// (über EventSystem und Physics2DRaycaster an der Szenenkamera) und lässt das Gebäude sanft wippen.
    /// Ein Stufenwechsel poppt kurz auf. Alle Animationen laufen mit unscaledDeltaTime über die Tween Hilfe.
    /// </summary>
    public sealed class BuildingView : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>Mindestgröße der Tippfläche in Welteinheiten (ca. Fingerbreite).</summary>
        public const float MinTapSize = 1.0f;

        public BuildingId Id { get; private set; }
        public int Stage { get; private set; } = -1;
        public BuildingArt Art { get; private set; }

        /// <summary>Instanz Ereignis, zusätzlich zum statischen VillageEvents.OnBuildingTapped.</summary>
        public event System.Action<BuildingId> Tapped;

        readonly Tween _tap = new Tween();
        readonly Tween _pop = new Tween();
        SpriteRenderer _renderer;
        BoxCollider2D _collider;
        SmokeEmitter _smoke;
        // Bauplatz Box für echte Bilder (Weltmaße). 0 = noch nicht gesetzt, dann bleibt die natürliche Größe.
        float _boxW, _boxH;
        // Grundskalierung des echten Bildes (Contain in die Box mal Stufengröße), Platzhalter immer 1.
        float _baseScale = 1f;

        public SmokeEmitter Smoke { get { return _smoke; } }

        public void Init(BuildingId id, BuildingArt art)
        {
            Id = id;
            Art = art;
            _renderer = gameObject.AddComponent<SpriteRenderer>();
            _collider = gameObject.AddComponent<BoxCollider2D>();
            if (id == BuildingId.Smithy)
            {
                GameObject s = new GameObject("Rauch");
                s.transform.SetParent(transform, false);
                _smoke = s.AddComponent<SmokeEmitter>();
                _smoke.Build(VillageLayers.Smoke);
            }
            SetStage(0, false);
        }

        /// <summary>Tauscht die echten Bilder aus (oder null für Platzhalter) und zeigt die aktuelle Stufe neu.</summary>
        public void SetArt(BuildingArt art)
        {
            Art = art;
            int s = Stage < 0 ? 0 : Stage;
            Stage = -1;
            SetStage(s, false);
        }

        /// <summary>Setzt die Box, in die ein echtes Bild (seitentreu, am Boden stehend) passen muss. Von VillageScene.Layout.</summary>
        public void SetSlotBox(float width, float height)
        {
            _boxW = width;
            _boxH = height;
            if (Stage >= 0 && _renderer != null && _renderer.sprite != null) ApplyScale(_renderer.sprite, Stage, Art != null && Art.Get(Stage) != null);
        }

        public void SetStage(int stage)
        {
            SetStage(stage, true);
        }

        public void SetStage(int stage, bool animate)
        {
            if (stage < 0) stage = 0;
            if (stage > VillageConst.StageCount) stage = VillageConst.StageCount;
            if (stage == Stage) return;
            bool grew = animate && Stage >= 0 && stage > Stage;
            Stage = stage;

            Sprite sp = Art != null ? Art.Get(stage) : null;
            bool custom = sp != null;
            if (sp == null) sp = PlaceholderSprites.Building(Id, stage);
            _renderer.sprite = sp;
            _renderer.sortingOrder = stage == 0 ? VillageLayers.Plot : VillageLayers.Building;
            ApplyScale(sp, stage, custom);

            if (_smoke != null)
            {
                _smoke.SetRunning(stage >= 1);
            }

            if (grew)
            {
                _pop.Start(VillageMotion.PopDuration);
            }
        }

        /// <summary>
        /// Echte Bilder: seitentreu in die Bauplatz Box (ArtFit.Contain mal ArtFit.StageScale), Pivot unten Mitte, also am Boden.
        /// Platzhalter behalten ihre Größe. Collider und Rauch werden in lokalen Maßen nachgeführt.
        /// </summary>
        void ApplyScale(Sprite sp, int stage, bool custom)
        {
            Vector3 size = sp.bounds.size;
            float scale = 1f;
            if (custom)
            {
                float fit = ArtFit.Contain(size.x, size.y, _boxW, _boxH);
                if (fit > 0f) scale = fit * ArtFit.StageScale(stage);
            }
            _baseScale = scale;
            if (!_tap.Active && !_pop.Active) transform.localScale = new Vector3(scale, scale, 1f);

            // Tippfläche mindestens MinTapSize in Weltmaßen, deshalb durch die Skalierung teilen.
            float minLocal = MinTapSize / scale;
            float w = size.x < minLocal ? minLocal : size.x;
            float h = size.y < minLocal ? minLocal : size.y;
            _collider.size = new Vector2(w, h);
            _collider.offset = new Vector2(0f, size.y * 0.5f);

            if (_smoke != null)
            {
                _smoke.transform.localPosition = new Vector3(size.x * 0.22f, size.y, 0f);
                // Rauch in Weltmaßen gleich groß halten, egal wie stark das Bild skaliert ist.
                float inv = 1f / scale;
                _smoke.transform.localScale = new Vector3(inv, inv, 1f);
            }
        }

        /// <summary>Löst dieselbe Wirkung aus wie ein Tippen. Für Tests im Editor.</summary>
        public void Tap()
        {
            _tap.Start(VillageMotion.TapDuration);
            if (Tapped != null) Tapped(Id);
            VillageEvents.RaiseBuildingTapped(Id);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Tap();
        }

        void Update()
        {
            if (!_tap.Active && !_pop.Active) return;
            float dt = Time.unscaledDeltaTime;
            float sx = 1f, sy = 1f;
            if (_pop.Active)
            {
                _pop.Advance(dt);
                float p = _pop.Active ? VillageMotion.PopScale(_pop.Progress) : 1f;
                sx = p;
                sy = p;
            }
            if (_tap.Active)
            {
                _tap.Advance(dt);
                if (_tap.Active)
                {
                    float tx, ty;
                    VillageMotion.TapScale(_tap.Progress, out tx, out ty);
                    sx *= tx;
                    sy *= ty;
                }
            }
            transform.localScale = new Vector3(sx * _baseScale, sy * _baseScale, 1f);
        }
    }
}
