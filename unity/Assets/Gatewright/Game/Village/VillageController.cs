using Gatewright.Core;
using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>
    /// Hält die Dorfszene aktuell: liest den GameState des Runners (nur lesen), baut daraus das VillageModel
    /// und übernimmt Änderungen. Reagiert auf neue Bildschirmgröße. Wartet, bis der Runner existiert.
    /// </summary>
    public sealed class VillageController : MonoBehaviour
    {
        public static VillageController Instance { get; private set; }

        readonly VillageModel _model = new VillageModel();
        VillageScene _scene;
        int _w = -1;
        int _h = -1;
        bool _applied;

        public VillageScene Scene { get { return _scene; } }

        public void Init(VillageScene scene)
        {
            Instance = this;
            _scene = scene;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (_scene == null) return;

            if (Screen.width != _w || Screen.height != _h)
            {
                _w = Screen.width;
                _h = Screen.height;
                _scene.Layout(_w, _h);
            }

            GameRunner runner = GameRunner.Instance;
            GameState g = runner != null ? runner.State : null;
            if (g == null) return;

            bool changed = _model.Refresh(g);
            if (changed || !_applied)
            {
                _scene.ApplyModel(_model, _applied);
                _applied = true;
            }
        }
    }
}
