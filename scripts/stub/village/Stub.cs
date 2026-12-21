// Handgeschriebene Attrappe der benutzten Unity Typen, NUR um Tippfehler und Typfehler in den Unity Dateien zu finden.
// Sie beweist nicht, dass die echten Unity Signaturen so aussehen.
using System;
namespace UnityEngine
{
    [System.AttributeUsage(System.AttributeTargets.Field)] public sealed class TooltipAttribute : System.Attribute { public TooltipAttribute(string s) { } }
    [System.AttributeUsage(System.AttributeTargets.Field)] public sealed class HeaderAttribute : System.Attribute { public HeaderAttribute(string s) { } }
}
namespace UnityEngine
{
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public static class Mathf { public const float PI = 3.14159274f; public static float Abs(float a) => System.Math.Abs(a); public static float Max(float a, float b) => System.Math.Max(a, b); public static float Min(float a, float b) => System.Math.Min(a, b); public static float Sqrt(float a) => (float)System.Math.Sqrt(a); public static float Sin(float a) => (float)System.Math.Sin(a); public static float Floor(float a) => (float)System.Math.Floor(a); public static float Clamp01(float a) => a < 0 ? 0 : (a > 1 ? 1 : a); public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static int RoundToInt(float a) => (int)System.Math.Round(a); }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear }
    public enum SpriteMeshType { FullRect, Tight }
    public enum FontStyle { Normal, Bold }
    public class Texture : Object { public TextureWrapMode wrapMode; public FilterMode filterMode; }
    public class Texture2D : Texture { public Texture2D(int w, int h, TextureFormat f, bool mip) { } public void SetPixels32(Color32[] c) { } public void Apply() { } }
    public struct Bounds { public Vector3 size; }
    public class Sprite : Object { public Bounds bounds; public Rect rect; public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType mt, Vector4 border) => null; public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType mt) => null; }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0); public static Vector2 one => new Vector2(1, 1);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator *(Vector2 a, float f) => new Vector2(a.x * f, a.y * f); }
    public struct Rect { public Vector2 position, size; public float width => size.x; public float height => size.y; public Rect(float x, float y, float w, float h) { position = new Vector2(x, y); size = new Vector2(w, h); } public static bool operator ==(Rect a, Rect b) => true; public static bool operator !=(Rect a, Rect b) => false;
        public override bool Equals(object o) => true; public override int GetHashCode() => 0; }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1); public static Color black => new Color(0, 0, 0, 1); public static Color Lerp(Color a, Color b, float t) => a; }
    public class Object { public static void Destroy(Object o) { } public static void DontDestroyOnLoad(Object o) { }
        public static implicit operator bool(Object o) => o != null; }
    public class Component : Object { public GameObject gameObject; public Transform transform; public T GetComponent<T>() => default(T); }
    public struct Vector3 { public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public static Vector3 zero => new Vector3(0, 0, 0); public static implicit operator Vector2(Vector3 v) { return new Vector2(v.x, v.y); } }
    public class Transform : Component { public Transform parent; public Vector3 localScale; public Vector3 position; public Vector3 localPosition; public void SetParent(Transform p, bool worldPositionStays) { parent = p; } public void SetAsLastSibling() { } public Vector3 InverseTransformPoint(Vector3 p) { return p; } public Vector3 TransformPoint(Vector3 p) { return p; } }
    public class RectTransform : Transform { public Vector2 anchorMin, anchorMax, offsetMin, offsetMax, pivot, sizeDelta, anchoredPosition; }
    public class GameObject : Object { public string tag; public GameObject() { } public GameObject(string n, params Type[] c) { } public Transform transform; public bool activeSelf;
        public T AddComponent<T>() where T : Component, new() => new T(); public Component AddComponent(Type t) => null; public T GetComponent<T>() => default(T); public void SetActive(bool b) { } }
    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour { }
    public class Canvas : Behaviour { public RenderMode renderMode; public int sortingOrder; }
    public enum RenderMode { ScreenSpaceOverlay }
    public class Font : Object { public static Font CreateDynamicFontFromOSFont(string n, int s) => null; }
    public static class Resources { public static T GetBuiltinResource<T>(string p) where T : Object => null; public static T Load<T>(string p) where T : Object => null; }
    public class ScriptableObject : Object { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; }
    public enum CameraClearFlags { Skybox, SolidColor }
    public class Camera : Behaviour { public static Camera main; public bool orthographic; public float orthographicSize, depth; public Rect rect; public Color backgroundColor; public CameraClearFlags clearFlags; public int cullingMask; public Vector3 WorldToScreenPoint(Vector3 p) { return p; } }
    public class Renderer : Behaviour { public int sortingOrder; }
    public class SpriteRenderer : Renderer { public Sprite sprite; public Color color; }
    public class Collider2D : Behaviour { public Vector2 offset; }
    public class BoxCollider2D : Collider2D { public Vector2 size; }
    public static class Screen { public static int width, height; public static Rect safeArea; }
    public static class Time { public static float unscaledDeltaTime, unscaledTime; }
    public static class Application { public static string persistentDataPath; }
    public static class Debug { public static void LogWarning(object o) { } }
    public class RectOffset { public RectOffset(int l, int r, int t, int b) { } }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Overflow, Wrap }
    public enum VerticalWrapMode { Overflow, Truncate }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, SubsystemRegistration }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
}
namespace UnityEngine.Events { public delegate void UnityAction(); public class UnityEvent { public void AddListener(UnityAction a) { } } }
namespace UnityEngine.EventSystems { public class PointerEventData { } public interface IPointerClickHandler { void OnPointerClick(PointerEventData eventData); } public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); } public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); } public interface IPointerExitHandler { void OnPointerExit(PointerEventData e); } public class Physics2DRaycaster : MonoBehaviour { } public class EventSystem : MonoBehaviour { public static EventSystem current; } public class StandaloneInputModule : MonoBehaviour { } }
namespace UnityEngine.UI
{
    public class Graphic : MonoBehaviour { public Color color; public bool raycastTarget; public RectTransform rectTransform; }
    public class Image : Graphic { public enum Type { Simple, Sliced, Tiled, Filled } public Sprite sprite; public Type type; }
    public class Text : Graphic { public Font font; public int fontSize; public TextAnchor alignment; public string text; public bool supportRichText, resizeTextForBestFit; public FontStyle fontStyle;
        public int resizeTextMinSize, resizeTextMaxSize; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; }
    public struct ColorBlock { public Color normalColor, highlightedColor, selectedColor, pressedColor, disabledColor; public float colorMultiplier, fadeDuration; }
    public class Shadow : MonoBehaviour { public Color effectColor; public Vector2 effectDistance; }
    public class Selectable : MonoBehaviour { public enum Transition { None, ColorTint } public Transition transition; public bool interactable; public Graphic targetGraphic; public ColorBlock colors; }
    public class Button : Selectable { public UnityEngine.Events.UnityEvent onClick; }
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
