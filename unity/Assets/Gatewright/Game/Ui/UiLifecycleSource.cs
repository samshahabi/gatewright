using System;
using System.IO;
using Gatewright.Core;
using Gatewright.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    /// <summary>Was Willkommen Fenster und Einstellungen vom Spiel brauchen. Getrennt von IUiGameSource, damit UiShell unberuehrt bleibt.</summary>
    internal interface IUiLifecycleSource
    {
        GameState State { get; }
        /// <summary>Bericht der letzten Abwesenheit, einmal abholbar, null wenn keiner zu zeigen ist.</summary>
        OfflineReport TakeWelcomeReport();
        void ResetGame();
    }

    internal sealed class GameRunnerLifecycleSource : IUiLifecycleSource
    {
        public GameState State { get { GameRunner r = GameRunner.Instance; return r == null ? null : r.State; } }
        public OfflineReport TakeWelcomeReport() { GameRunner r = GameRunner.Instance; return r == null ? null : r.TakeWelcomeReport(); }
        public void ResetGame() { GameRunner r = GameRunner.Instance; if (r != null) r.ResetGame(); }
    }

    /// <summary>Kleine Schnittstelle fuer Vibration. Vibriert nur, wenn in den Einstellungen an.</summary>
    internal interface IHaptics
    {
        void Tap();
    }

    /// <summary>Vibration ueber Handheld.Vibrate, nur auf iOS Geraeten und nur wenn die Einstellung an ist.</summary>
    internal sealed class DeviceHaptics : IHaptics
    {
        readonly SettingsStore store;

        public DeviceHaptics(SettingsStore store) { this.store = store; }

        public void Tap()
        {
            if (store == null || !store.Current.Vibration) return;
#if UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }

    /// <summary>Laedt und speichert GameSettings in Application.persistentDataPath (eigene Datei, nicht im Spielstand).</summary>
    internal sealed class SettingsStore
    {
        readonly string path;

        public GameSettings Current { get; private set; }

        public SettingsStore(string dir)
        {
            path = string.IsNullOrEmpty(dir) ? null : Path.Combine(dir, GameSettings.FileName);
            Current = Load();
        }

        GameSettings Load()
        {
            if (path == null) return GameSettings.Defaults();
            try
            {
                return File.Exists(path) ? GameSettings.Parse(File.ReadAllText(path)) : GameSettings.Defaults();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Einstellungen nicht lesbar, Standard: " + ex.Message);
                return GameSettings.Defaults();
            }
        }

        public void Save(GameSettings s)
        {
            if (s == null) return;
            Current = s.Clone();
            if (path == null) return;
            try
            {
                File.WriteAllText(path, Current.ToJson());
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Einstellungen nicht gespeichert: " + ex.Message);
            }
        }
    }

    /// <summary>Gemeinsame Bausteine fuer die Fenster (gleicher Stil wie UiShell).</summary>
    internal static class UiModalKit
    {
        public static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static Image NewImage(string name, Transform parent)
        {
            RectTransform rt = NewRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        public static void Place(RectTransform rt, UiRect r)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(r.X, -r.Y);
            rt.sizeDelta = new Vector2(r.W, r.H);
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Ganzflaechige Abdunkelung, schluckt Beruehrungen. Liefert das Wurzel GameObject.</summary>
        public static GameObject Overlay(string name, RectTransform root)
        {
            RectTransform rt = NewRect(name, root);
            Stretch(rt);
            Image dim = rt.gameObject.AddComponent<Image>();
            dim.color = UiSprites.ToColor(UiPalette.Scrim);
            dim.raycastTarget = true;
            return rt.gameObject;
        }

        public static RectTransform Card(string name, Transform parent, UiArt art)
        {
            RectTransform rt = NewRect(name, parent);
            Image bg = rt.gameObject.AddComponent<Image>();
            bg.raycastTarget = true;
            UiSprites.Apply(bg, art != null ? art.card : null, 28, UiPalette.WoodLight);
            return rt;
        }

        public static void SetText(Text t, string s)
        {
            if (t.text != s) t.text = s;
        }
    }
}
