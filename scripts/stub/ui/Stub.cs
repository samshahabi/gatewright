// Handgeschriebene Attrappe der benutzten Unity Typen, NUR um Tipp und Typfehler in den Unity Dateien zu finden.
// Sie beweist nicht, dass die echten Unity Signaturen so aussehen.
using System;
using System.Collections.Generic;
namespace UnityEngine
{
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0); public static Vector2 one => new Vector2(1, 1);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float f) => new Vector2(a.x * f, a.y * f);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0); }
    public struct Vector3 { public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 one => new Vector3(1, 1, 1);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static Vector3 operator *(Vector3 a, float f) => new Vector3(a.x * f, a.y * f, a.z * f); }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Rect { public Vector2 position, size; public Rect(float x, float y, float w, float h) { position = new Vector2(x, y); size = new Vector2(w, h); }
        public static bool operator ==(Rect a, Rect b) => a.position.x == b.position.x && a.position.y == b.position.y && a.size.x == b.size.x && a.size.y == b.size.y;
        public static bool operator !=(Rect a, Rect b) => !(a == b); public override bool Equals(object o) => o is Rect r && r == this; public override int GetHashCode() => 0; }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1); public static Color black => new Color(0, 0, 0, 1);
        public static Color Lerp(Color a, Color b, float t) => a; }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public static class Mathf { public static float Abs(float f) => Math.Abs(f); public static float Max(float a, float b) => Math.Max(a, b); public static float Min(float a, float b) => Math.Min(a, b);
        public static float Sqrt(float f) => (float)Math.Sqrt(f); public static float Clamp01(float f) => f < 0 ? 0 : f > 1 ? 1 : f; public static int RoundToInt(float f) => (int)Math.Round(f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t; public static float Floor(float f) => (float)Math.Floor(f);
        public static int Max(int a, int b) => Math.Max(a, b); public static float Sin(float f) => (float)Math.Sin(f); public static float Cos(float f) => (float)Math.Cos(f); public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; }
    public class Object { public static void Destroy(Object o) { } public static void DontDestroyOnLoad(Object o) { } public int GetInstanceID() => 0;
        public static implicit operator bool(Object o) => !ReferenceEquals(o, null); public string name; }
    public class ScriptableObject : Object { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; }
    [AttributeUsage(AttributeTargets.Field)] public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class Component : Object { public GameObject gameObject; public Transform transform; public T GetComponent<T>() => gameObject == null ? default(T) : gameObject.GetComponent<T>(); }
    public class Transform : Component { public List<Transform> children = new List<Transform>(); public Transform parent; public Vector3 localScale; public Vector3 localEulerAngles; public Vector3 position;
        public void SetParent(Transform p, bool worldPositionStays) { parent = p; if (p != null) p.children.Add(this); } public void SetAsLastSibling() { } public Vector3 InverseTransformPoint(Vector3 v) => v; }
    public class RectTransform : Transform { public Vector2 anchorMin, anchorMax, offsetMin, offsetMax, pivot, sizeDelta, anchoredPosition; public Rect rect; }
    public class GameObject : Object { public List<Component> comps = new List<Component>();
        public GameObject() { transform = new Transform(); transform.gameObject = this; comps.Add(transform); activeSelf = true; }
        public GameObject(string n, params Type[] c) { name = n; activeSelf = true; foreach (var t in c) { if (t == typeof(RectTransform)) { var rt = new RectTransform(); rt.gameObject = this; rt.transform = rt; transform = rt; comps.Add(rt); } } if (transform == null) { transform = new Transform(); transform.gameObject = this; comps.Add(transform); } }
        public Transform transform; public bool activeSelf;
        public T AddComponent<T>() where T : Component, new() { var c = new T(); c.gameObject = this; c.transform = transform; comps.Add(c); return c; }
        public Component AddComponent(Type t) { var c = (Component)Activator.CreateInstance(t); c.gameObject = this; c.transform = transform; comps.Add(c); return c; }
        public T GetComponent<T>() { foreach (var c in comps) if (c is T t) return t; return default(T); }
        public void SetActive(bool b) { activeSelf = b; } public static GameObject Find(string n) => null; }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    public class Canvas : Behaviour { public RenderMode renderMode; public int sortingOrder; }
    public enum RenderMode { ScreenSpaceOverlay }
    public class Font : Object { public static Font CreateDynamicFontFromOSFont(string n, int s) => null; }
    public enum FontStyle { Normal, Bold }
    public static class Resources { public static T GetBuiltinResource<T>(string p) where T : Object => null; public static T Load<T>(string p) where T : Object => null; }
    public static class Screen { public static int width, height; public static Rect safeArea; }
    public static class Time { public static float unscaledDeltaTime, unscaledTime; }
    public static class Application { public static string persistentDataPath; public static string version; }
    public static class Handheld { public static void Vibrate() { } }
    public static class Debug { public static void LogWarning(object o) { } }
    public class RectOffset { public RectOffset(int l, int r, int t, int b) { } }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, SubsystemRegistration }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp, Repeat }
    public enum FilterMode { Bilinear }
    public enum SpriteMeshType { FullRect }
    public class Texture : Object { public TextureWrapMode wrapMode; public FilterMode filterMode; }
    public class Texture2D : Texture { public Texture2D(int w, int h, TextureFormat f, bool mip) { } public void SetPixels32(Color32[] px) { } public void Apply() { } }
    public class Sprite : Object { public Texture2D texture; public Rect rect; public float pixelsPerUnit; public Vector4 border;
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType m, Vector4 border) => new Sprite();
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType m) => new Sprite();
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot) => new Sprite(); public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu) => new Sprite(); }
}
namespace UnityEngine.Events { public delegate void UnityAction(); public class UnityEvent { public List<UnityAction> l = new List<UnityAction>(); public void AddListener(UnityAction a) { l.Add(a); } public void Invoke() { foreach (var a in l.ToArray()) a(); } } }
namespace UnityEngine.EventSystems {
    public class EventSystem : MonoBehaviour { public static EventSystem current; } public class StandaloneInputModule : MonoBehaviour { }
    public class PointerEventData { }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerExitHandler { void OnPointerExit(PointerEventData e); } }
namespace UnityEngine.UI
{
    // Hinweis: using System.Collections.Generic oben fuer UnityEvent

    public class Graphic : MonoBehaviour { public Color color; public bool raycastTarget; public RectTransform rectTransform => (RectTransform)gameObject.transform; }
    public class Shadow : MonoBehaviour { public Color effectColor; public Vector2 effectDistance; }
    public class Image : Graphic { public enum Type { Simple, Sliced, Tiled } public Sprite sprite; public Type type; public bool preserveAspect; public float pixelsPerUnitMultiplier; }
    public class Text : Graphic { public Font font; public int fontSize; public TextAnchor alignment; public string text; public bool supportRichText, resizeTextForBestFit;
        public int resizeTextMinSize, resizeTextMaxSize; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; public FontStyle fontStyle; }
    public struct ColorBlock { public Color normalColor, highlightedColor, selectedColor, pressedColor, disabledColor; public float colorMultiplier, fadeDuration; }
    public class Selectable : MonoBehaviour { public enum Transition { None, ColorTint } public Transition transition; public bool interactable = true; public Graphic targetGraphic; public ColorBlock colors; }
    public class Button : Selectable { public UnityEngine.Events.UnityEvent onClick = new UnityEngine.Events.UnityEvent(); }
    public class CanvasScaler : MonoBehaviour { public enum ScaleMode { ScaleWithScreenSize } public enum ScreenMatchMode { MatchWidthOrHeight }
        public ScaleMode uiScaleMode; public Vector2 referenceResolution; public ScreenMatchMode screenMatchMode; public float matchWidthOrHeight; }
    public class GraphicRaycaster : MonoBehaviour { }
    public class RectMask2D : MonoBehaviour { }
    public class LayoutGroup : MonoBehaviour { public RectOffset padding; }
    public class HorizontalOrVerticalLayoutGroup : LayoutGroup { public float spacing; public bool childControlWidth, childControlHeight, childForceExpandWidth, childForceExpandHeight; }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class ContentSizeFitter : MonoBehaviour { public enum FitMode { Unconstrained, PreferredSize } public FitMode verticalFit, horizontalFit; }
    public class LayoutElement : MonoBehaviour { public float preferredHeight, minHeight; }
    public class ScrollRect : MonoBehaviour { public enum MovementType { Elastic } public RectTransform viewport, content; public bool horizontal, vertical; public MovementType movementType; public float scrollSensitivity; }
}
