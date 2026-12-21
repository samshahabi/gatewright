using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    /// <summary>
    /// Spielgefuehl Effekte per Code: schwebender Text, Pulse, Shake, Flash.
    /// Alles aus Pools, ohne Allokation pro Frame, Zeit ueber unscaledDeltaTime,
    /// alle Effekt Elemente mit raycastTarget false. Benoetigt einen FxRunner (EnsureRunner).
    /// </summary>
    public static class Fx
    {
        const int FloatCount = 12;
        const int SlotCount = 16;
        const float FloatTime = 0.9f;
        const float FloatRise = 90f;
        const float PulseTime = 0.15f;
        const float PulsePeak = 1.06f;
        const float MaxDt = 0.1f;

        static FxRunner runner;
        static Font font;

        // Floating Text
        static readonly FloatItem[] floats = new FloatItem[FloatCount];
        static readonly bool[] floatBusy = new bool[FloatCount];
        static int floatCursor;
        static bool floatsBuilt;

        // Pulse
        static readonly RectTransform[] pulseTarget = new RectTransform[SlotCount];
        static readonly Vector3[] pulseBase = new Vector3[SlotCount];
        static readonly float[] pulseT = new float[SlotCount];
        static readonly bool[] pulseBusy = new bool[SlotCount];
        static int pulseCursor;

        // Shake
        static readonly RectTransform[] shakeTarget = new RectTransform[SlotCount];
        static readonly Vector2[] shakeBase = new Vector2[SlotCount];
        static readonly float[] shakeT = new float[SlotCount];
        static readonly float[] shakeDur = new float[SlotCount];
        static readonly float[] shakeStr = new float[SlotCount];
        static readonly bool[] shakeBusy = new bool[SlotCount];
        static int shakeCursor;
        static uint rng = 2463534242u;

        // Flash
        static RectTransform flashRt;
        static Image flashImg;
        static Color flashColor;
        static float flashMax, flashDur, flashT;
        static bool flashBusy;

        sealed class FloatItem
        {
            public RectTransform rt;
            public Text text;
            public Color color;
            public Vector2 start;
            public float t;
        }

        /// <summary>Legt den FxRunner unter parent an, falls noch keiner existiert. Einmal beim Start aufrufen.</summary>
        public static void EnsureRunner(Transform parent)
        {
            if (runner != null) return;
            GameObject go = new GameObject("FxRunner");
            if (parent != null) go.transform.SetParent(parent, false);
            runner = go.AddComponent<FxRunner>();
        }

        /// <summary>Schwebender Text. anchoredPos ist relativ zur Mitte von layer. Steigt auf und blendet in ca. 0,9 s aus.</summary>
        public static void Float(RectTransform layer, Vector2 anchoredPos, string text, Color color, float size)
        {
            if (layer == null) return;
            BuildFloats(layer);
            int i = FxMath.PickSlot(floatBusy, ref floatCursor);
            if (i < 0) return;
            FloatItem it = floats[i];
            if (it == null || it.rt == null) { it = MakeFloat(layer, i); if (it == null) return; }
            if (it.rt.parent != layer) it.rt.SetParent(layer, false);
            it.text.text = text ?? "";
            it.text.fontSize = size < 8f ? 8 : (int)size;
            it.rt.sizeDelta = new Vector2(600f, size * 1.6f + 8f);
            it.color = color;
            it.start = anchoredPos;
            it.t = 0f;
            it.rt.anchoredPosition = anchoredPos;
            it.rt.SetAsLastSibling();
            it.text.color = new Color(color.r, color.g, color.b, 0f);
            it.rt.gameObject.SetActive(true);
            floatBusy[i] = true;
        }

        /// <summary>Kurzes Aufpoppen (Skalierung 1 auf 1,06 und zurueck, ca. 0,15 s). Neu Ausloesen startet neu, die Grundskalierung bleibt erhalten.</summary>
        public static void Pulse(RectTransform target)
        {
            if (target == null) return;
            for (int i = 0; i < SlotCount; i++)
            {
                if (pulseBusy[i] && pulseTarget[i] == target) { pulseT[i] = 0f; return; }
            }
            int s = FxMath.PickSlot(pulseBusy, ref pulseCursor);
            if (s < 0) return;
            if (pulseBusy[s]) EndPulse(s);
            pulseTarget[s] = target;
            pulseBase[s] = target.localScale;
            pulseT[s] = 0f;
            pulseBusy[s] = true;
        }

        /// <summary>Wackeln mit abklingender Staerke (in Pixeln). Kehrt zur exakten Ausgangsposition zurueck, auch bei Abbruch. Waehrend des Wackelns wird anchoredPosition des Ziels ueberschrieben.</summary>
        public static void Shake(RectTransform target, float strength, float duration)
        {
            if (target == null || !(duration > 0f) || !(strength > 0f)) return;
            for (int i = 0; i < SlotCount; i++)
            {
                if (shakeBusy[i] && shakeTarget[i] == target)
                {
                    shakeT[i] = 0f; shakeDur[i] = duration; shakeStr[i] = strength; return;
                }
            }
            int s = FxMath.PickSlot(shakeBusy, ref shakeCursor);
            if (s < 0) return;
            if (shakeBusy[s]) EndShake(s);
            shakeTarget[s] = target;
            shakeBase[s] = target.anchoredPosition;
            shakeT[s] = 0f; shakeDur[s] = duration; shakeStr[s] = strength;
            shakeBusy[s] = true;
        }

        /// <summary>Vollbild Aufblitzen in color, das von maxAlpha auf 0 ausblendet. layer sollte den ganzen Bildschirm fuellen. raycastTarget false.</summary>
        public static void Flash(RectTransform layer, Color color, float maxAlpha, float duration)
        {
            if (layer == null || !(duration > 0f)) return;
            if (flashRt == null)
            {
                GameObject go = new GameObject("FxFlash");
                flashRt = go.AddComponent<RectTransform>();
                flashImg = go.AddComponent<Image>();
                flashImg.raycastTarget = false;
            }
            if (flashRt.parent != layer) flashRt.SetParent(layer, false);
            flashRt.anchorMin = Vector2.zero;
            flashRt.anchorMax = Vector2.one;
            flashRt.offsetMin = Vector2.zero;
            flashRt.offsetMax = Vector2.zero;
            flashRt.SetAsLastSibling();
            flashColor = color;
            flashMax = maxAlpha < 0f ? 0f : (maxAlpha > 1f ? 1f : maxAlpha);
            flashDur = duration;
            flashT = 0f;
            flashImg.color = new Color(color.r, color.g, color.b, flashMax);
            flashRt.gameObject.SetActive(true);
            flashBusy = true;
        }

        /// <summary>Bricht alle Effekte ab und stellt Position und Skalierung exakt wieder her.</summary>
        public static void CancelAll()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (pulseBusy[i]) EndPulse(i);
                if (shakeBusy[i]) EndShake(i);
            }
            for (int i = 0; i < FloatCount; i++)
            {
                if (floatBusy[i]) EndFloat(i);
            }
            EndFlash();
        }

        /// <summary>Wird vom FxRunner jeden Frame aufgerufen.</summary>
        internal static void Tick(float dt)
        {
            if (!(dt > 0f)) return;
            if (dt > MaxDt) dt = MaxDt;
            for (int i = 0; i < FloatCount; i++)
            {
                if (floatBusy[i]) TickFloat(i, dt);
            }
            for (int i = 0; i < SlotCount; i++)
            {
                if (pulseBusy[i]) TickPulse(i, dt);
                if (shakeBusy[i]) TickShake(i, dt);
            }
            if (flashBusy) TickFlash(dt);
        }

        static void TickFloat(int i, float dt)
        {
            FloatItem it = floats[i];
            if (it == null || it.rt == null) { floatBusy[i] = false; return; }
            it.t += dt / FloatTime;
            if (it.t >= 1f) { EndFloat(i); return; }
            float t = it.t;
            float rise = FxMath.EaseOutCubic(t) * FloatRise;
            it.rt.anchoredPosition = new Vector2(it.start.x, it.start.y + rise);
            float pop = t < 0.18f ? FxMath.EaseOutBack(t / 0.18f) : 1f;
            it.rt.localScale = new Vector3(pop, pop, 1f);
            float a = t < 0.1f ? t / 0.1f : (t < 0.55f ? 1f : 1f - (t - 0.55f) / 0.45f);
            it.text.color = new Color(it.color.r, it.color.g, it.color.b, it.color.a * FxMath.Clamp01(a));
        }

        static void TickPulse(int i, float dt)
        {
            RectTransform rt = pulseTarget[i];
            if (rt == null) { pulseBusy[i] = false; pulseTarget[i] = null; return; }
            pulseT[i] += dt / PulseTime;
            if (pulseT[i] >= 1f) { EndPulse(i); return; }
            float k = FxMath.PulseCurve(pulseT[i], PulsePeak);
            Vector3 b = pulseBase[i];
            rt.localScale = new Vector3(b.x * k, b.y * k, b.z);
        }

        static void TickShake(int i, float dt)
        {
            RectTransform rt = shakeTarget[i];
            if (rt == null) { shakeBusy[i] = false; shakeTarget[i] = null; return; }
            shakeT[i] += dt;
            if (shakeT[i] >= shakeDur[i]) { EndShake(i); return; }
            float fade = 1f - shakeT[i] / shakeDur[i];
            float amp = shakeStr[i] * fade;
            Vector2 b = shakeBase[i];
            rt.anchoredPosition = new Vector2(b.x + Rand11() * amp, b.y + Rand11() * amp);
        }

        static void TickFlash(float dt)
        {
            if (flashRt == null) { flashBusy = false; return; }
            flashT += dt / flashDur;
            if (flashT >= 1f) { EndFlash(); return; }
            float u = 1f - flashT;
            flashImg.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashMax * u * u);
        }

        static void EndPulse(int i)
        {
            if (pulseTarget[i] != null) pulseTarget[i].localScale = pulseBase[i];
            pulseTarget[i] = null;
            pulseBusy[i] = false;
        }

        static void EndShake(int i)
        {
            if (shakeTarget[i] != null) shakeTarget[i].anchoredPosition = shakeBase[i];
            shakeTarget[i] = null;
            shakeBusy[i] = false;
        }

        static void EndFloat(int i)
        {
            FloatItem it = floats[i];
            if (it != null && it.rt != null) it.rt.gameObject.SetActive(false);
            floatBusy[i] = false;
        }

        static void EndFlash()
        {
            if (flashRt != null) flashRt.gameObject.SetActive(false);
            flashBusy = false;
        }

        /// <summary>Zufallszahl von -1 bis 1, ohne Allokation (xorshift).</summary>
        static float Rand11()
        {
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            return (rng & 0xFFFFu) / 32767.5f - 1f;
        }

        static void BuildFloats(RectTransform layer)
        {
            if (floatsBuilt) return;
            for (int i = 0; i < FloatCount; i++) floats[i] = MakeFloat(layer, i);
            floatsBuilt = true;
        }

        static FloatItem MakeFloat(RectTransform layer, int i)
        {
            GameObject go = new GameObject("FxFloat");
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(layer, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            Text t = go.AddComponent<Text>();
            t.font = DefaultFont();
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            go.SetActive(false);
            FloatItem it = new FloatItem();
            it.rt = rt;
            it.text = t;
            floats[i] = it;
            return it;
        }

        // gleiche Beschaffung wie UiKit.DefaultFont (UiKit bleibt unberuehrt)
        static Font DefaultFont()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 32);
            return font;
        }

        internal static void OnRunnerGone()
        {
            CancelAll();
            runner = null;
        }
    }

    /// <summary>Aktualisiert alle laufenden Effekte pro Frame. Anlegen ueber Fx.EnsureRunner.</summary>
    public sealed class FxRunner : MonoBehaviour
    {
        void Update()
        {
            Fx.Tick(Time.unscaledDeltaTime);
        }

        void OnDestroy()
        {
            Fx.OnRunnerGone();
        }
    }
}
