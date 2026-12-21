using UnityEngine;

namespace Gatewright.Game
{
    /// <summary>Rauch Platzhalter: wenige weiche Kreise, die aufsteigen und ausblenden. Reine Code Animation.</summary>
    public sealed class SmokeEmitter : MonoBehaviour
    {
        SpriteRenderer[] _puffs;
        bool _running = true;

        public void Build(int sortingOrder)
        {
            _puffs = new SpriteRenderer[VillageMotion.SmokePuffs];
            Sprite sp = PlaceholderSprites.Puff();
            for (int i = 0; i < _puffs.Length; i++)
            {
                GameObject go = new GameObject("Puff");
                go.transform.SetParent(transform, false);
                SpriteRenderer r = go.AddComponent<SpriteRenderer>();
                r.sprite = sp;
                r.sortingOrder = sortingOrder;
                r.color = new Color(1f, 1f, 1f, 0f);
                _puffs[i] = r;
            }
        }

        public void SetRunning(bool running)
        {
            _running = running;
            if (!running && _puffs != null)
            {
                for (int i = 0; i < _puffs.Length; i++) _puffs[i].color = new Color(1f, 1f, 1f, 0f);
            }
        }

        void Update()
        {
            if (!_running || _puffs == null) return;
            float time = Time.unscaledTime;
            for (int i = 0; i < _puffs.Length; i++)
            {
                float x, y, scale, alpha;
                VillageMotion.SmokeState(VillageMotion.SmokePhase(time, i), out x, out y, out scale, out alpha);
                Transform t = _puffs[i].transform;
                t.localPosition = new Vector3(x, y, 0f);
                t.localScale = new Vector3(scale, scale, 1f);
                _puffs[i].color = new Color(1f, 1f, 1f, alpha);
            }
        }
    }
}
