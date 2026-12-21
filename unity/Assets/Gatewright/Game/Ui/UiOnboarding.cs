using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    /// <summary>
    /// Onboarding der ersten Sitzung: Hinweisblase mit Pfeil und pulsierender Hervorhebung des Ziels.
    /// Eigener Canvas über der Oberfläche, nur die Blase nimmt Berührungen an, alles andere geht durch.
    /// Logik in OnboardingMachine und OnboardingLayout (Game/Ui/Logic). Fortschritt in onboarding.txt im Speicherordner.
    /// </summary>
    internal sealed class UiOnboarding
    {
        const string FileName = "onboarding.txt";
        const int SortingOrder = 115;
        const float Border = 6f;
        /// <summary>Dicke des pulsierenden Rahmens um das Ziel. Nur ein Rahmen, damit Text und Preis lesbar bleiben.</summary>
        const float RingThickness = 10f;

        readonly UiShell shell;
        readonly UiLifecycleUi lifecycle;
        OnboardingMachine machine;
        string path;
        /// <summary>false, wenn onboarding.txt existiert, aber nicht lesbar war: dann diese Sitzung nie schreiben.</summary>
        bool persist = true;

        GameObject canvasGo;
        RectTransform root, highlight, arrow, bubbleEdge, bubble;
        readonly Image[] ring = new Image[4];
        Text text;
        UiSkinButton ok, skip;
        float time;
        bool built;

        /// <param name="lifecycle">Willkommen Fenster und Einstellungen. Solange eines offen ist, wartet das Onboarding.</param>
        public UiOnboarding(UiShell shell, UiLifecycleUi lifecycle)
        {
            this.shell = shell;
            this.lifecycle = lifecycle;
        }

        // ------------------------------------------------------------------ Aufbau

        public void Build(Transform parent)
        {
            canvasGo = new GameObject("GatewrightOnboardingCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(parent, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CanvasMath.RefWidth, CanvasMath.RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = CanvasMath.Match;
            canvasGo.AddComponent<GraphicRaycaster>();
            root = canvasGo.GetComponent<RectTransform>();

            GameObject hl = new GameObject("Highlight", typeof(RectTransform));
            highlight = hl.GetComponent<RectTransform>();
            highlight.SetParent(root, false);
            for (int i = 0; i < ring.Length; i++) ring[i] = NewImage("Ring" + i, highlight, 4, UiPalette.Gold);

            Image edge = NewImage("BubbleEdge", root, 34, UiPalette.Gold);
            bubbleEdge = edge.rectTransform;
            Image arrowImg = NewImage("Arrow", root, 4, UiPalette.Gold);
            arrow = arrowImg.rectTransform;
            arrow.localEulerAngles = new Vector3(0f, 0f, 45f);

            Image bg = NewImage("Bubble", root, 30, UiPalette.WoodLight);
            bg.raycastTarget = true; // Tipps auf die Blase gehen nicht an die Oberfläche dahinter
            bubble = bg.rectTransform;

            text = UiText.Make("Text", bubble, "", OnboardingMetrics.FontSize, UiPalette.Text, TextAnchor.MiddleLeft, false, true);
            skip = new UiSkinButton("Skip", bubble, null, UiButtonKind.Neutral, UiButtonText.Single, 38, 38, 24);
            skip.SetContent(GameTexts.OnboardingSkip, "");
            skip.Button.onClick.AddListener(OnSkip);
            ok = new UiSkinButton("Ok", bubble, null, UiButtonKind.Gold, UiButtonText.Single, 40, 40, 24);
            ok.SetContent(GameTexts.OnboardingOk, "");
            ok.Button.onClick.AddListener(OnOk);

            VillageEvents.OnBuildingTapped += OnBuildingTapped;
            built = true;
            SetShown(false);
        }

        public void Destroy()
        {
            if (built) VillageEvents.OnBuildingTapped -= OnBuildingTapped;
            if (canvasGo != null) UnityEngine.Object.Destroy(canvasGo);
            canvasGo = null;
            built = false;
        }

        static Image NewImage(string name, Transform parent, int radius, Rgba color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.sprite = UiSprites.Placeholder(radius);
            img.type = Image.Type.Sliced;
            img.color = UiSprites.ToColor(color);
            return img;
        }

        /// <summary>Links oben verankert, Position und Größe in Canvas Einheiten (wie UiShell).</summary>
        static void Place(RectTransform rt, UiRect r)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(r.X, -r.Y);
            rt.sizeDelta = new Vector2(r.W, r.H);
        }

        /// <summary>Mittelpunkt (cx, cy) in Canvas Einheiten, Pivot in der Mitte (für Drehen und Skalieren).</summary>
        static void PlaceCentered(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void SetActive(Component c, bool on)
        {
            if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }

        /// <summary>Hinweisblase sichtbar (sperrt die Pflichtwerbung).</summary>
        public bool HintVisible { get { return built && bubble != null && bubble.gameObject.activeSelf; } }

        void SetShown(bool on)
        {
            SetActive(bubble, on);
            SetActive(bubbleEdge, on);
            if (!on)
            {
                SetActive(arrow, false);
                SetActive(highlight, false);
            }
        }

        // ------------------------------------------------------------------ Fortschritt

        void EnsureMachine(Gatewright.Core.GameState g)
        {
            if (machine != null || g == null) return;
            path = Path.Combine(Application.persistentDataPath, FileName);
            string saved = null;
            OnboardingFileRead read = OnboardingFileRead.Missing;
            try
            {
                if (File.Exists(path))
                {
                    saved = File.ReadAllText(path);
                    read = OnboardingFileRead.Ok;
                }
            }
            catch (Exception ex)
            {
                // Datei da, aber nicht lesbar: nicht überschreiben (OnboardingProgress.Load).
                read = OnboardingFileRead.Failed;
                Debug.LogWarning("Onboarding laden fehlgeschlagen, Datei bleibt unverändert: " + ex.Message);
            }
            bool writeBack;
            OnboardingProgress p = OnboardingProgress.Load(read, saved, g, out writeBack, out persist);
            machine = new OnboardingMachine(p);
            // Alte Spielstände ohne Datei: Ergebnis gleich festhalten, damit es nicht später neu entschieden wird.
            if (writeBack) SaveProgress();
        }

        void SaveProgress()
        {
            if (machine == null || !persist || string.IsNullOrEmpty(path)) return;
            try
            {
                File.WriteAllText(path, machine.Progress.Serialize());
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Onboarding speichern fehlgeschlagen: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------ Ereignisse

        void OnBuildingTapped(BuildingId id)
        {
            if (machine != null) machine.NotifyBuildingTapped((int)id);
        }

        void OnOk()
        {
            if (machine != null && machine.Dismiss()) SaveProgress();
            SetShown(false);
        }

        void OnSkip()
        {
            if (machine != null && machine.SkipAll()) SaveProgress();
            SetShown(false);
        }

        // ------------------------------------------------------------------ Jeden Frame

        public void Tick(float dt)
        {
            if (!built || shell == null) return;
            GameRunner runner = GameRunner.Instance;
            Gatewright.Core.GameState g = runner == null ? null : runner.State;
            if (g == null) return;
            EnsureMachine(g);
            time += dt;

            OnboardingUiState ui = shell.OnboardingState(lifecycle != null && lifecycle.WelcomeOpen, lifecycle != null && lifecycle.SettingsOpen);
            if (machine.Update(g, ui, dt)) SaveProgress();

            HintBubbleModel m = machine.Bubble(g, ui);
            UiLayoutResult layout = shell.Layout;
            if (m == null || layout == null)
            {
                SetShown(false);
                return;
            }
            Render(m, ui, layout);
        }

        void Render(HintBubbleModel m, OnboardingUiState ui, UiLayoutResult layout)
        {
            if (text.text != m.Text) text.text = m.Text;
            UiRect target = new UiRect(0f, 0f, 0f, 0f);
            bool hasTarget = m.Target.Kind != HintTargetKind.None && shell.TryGetHintRect(m.Target, out target);
            OnboardingBubbleRects r = OnboardingLayout.Place(layout, hasTarget, target, m.Text.Length, m.ShowOk);

            SetShown(true);
            Place(bubble, r.Bubble);
            Place(bubbleEdge, new UiRect(r.Bubble.X - Border, r.Bubble.Y - Border, r.Bubble.W + 2f * Border, r.Bubble.H + 2f * Border));
            Place(text.rectTransform, r.Text);
            Place(skip.Root, r.Skip);
            if (m.ShowOk) Place(ok.Root, r.Ok);
            ok.SetVisible(m.ShowOk);

            SetActive(arrow, r.HasArrow);
            if (r.HasArrow)
            {
                PlaceCentered(arrow, r.ArrowX, r.ArrowY, OnboardingMetrics.Arrow, OnboardingMetrics.Arrow);
            }

            SetActive(highlight, r.HasHighlight);
            if (r.HasHighlight)
            {
                float scale, alpha;
                OnboardingLayout.Pulse(time, out scale, out alpha);
                UiRect h = r.Highlight;
                PlaceCentered(highlight, h.X + h.W * 0.5f, h.Y + h.H * 0.5f, h.W, h.H);
                highlight.localScale = new Vector3(scale, scale, 1f);
                float t = RingThickness;
                Place(ring[0].rectTransform, new UiRect(0f, 0f, h.W, t));
                Place(ring[1].rectTransform, new UiRect(0f, h.H - t, h.W, t));
                Place(ring[2].rectTransform, new UiRect(0f, t, t, h.H - 2f * t));
                Place(ring[3].rectTransform, new UiRect(h.W - t, t, t, h.H - 2f * t));
                Color c = UiSprites.ToColor(UiPalette.Gold);
                c.a = alpha;
                for (int i = 0; i < ring.Length; i++) ring[i].color = c;
            }
        }
    }
}
