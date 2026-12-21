using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    /// <summary>
    /// Zahnrad in der oberen Leiste und kleines Einstellungs Panel: Ton, Vibration, Info, Käufe wiederherstellen
    /// (MonetizationRuntime, Apple Pflicht), Spielstand zuruecksetzen (doppelte Bestaetigung mit Sperrzeit ueber ResetConfirmFlow). Ton und Vibration sind gespeicherte Flags (SettingsStore).
    /// </summary>
    internal sealed class UiSettings
    {
        readonly UiArt art;
        readonly SettingsStore store;
        readonly IHaptics haptics;
        readonly IUiLifecycleSource source;
        readonly ResetConfirmFlow reset = new ResetConfirmFlow();

        GameObject overlay;
        RectTransform card, soundRow, vibrationRow;
        Text title, soundLabel, vibrationLabel, info, question;
        UiSkinButton soundToggle, vibrationToggle, restoreButton, resetButton, closeButton;
        float lastW = -1f, lastH = -1f;
        RestoreOutcome restoreOutcome;
        string refreshKey;

        public UiSettings(UiArt art, SettingsStore store, IHaptics haptics, IUiLifecycleSource source)
        {
            this.art = art;
            this.store = store;
            this.haptics = haptics;
            this.source = source;
        }

        public bool Visible { get { return overlay != null && overlay.activeSelf; } }

        public void Build(RectTransform root, RectTransform gearSlot)
        {
            if (gearSlot != null) BuildGear(gearSlot);

            overlay = UiModalKit.Overlay("Settings", root);
            // Eigene Flaeche hinter der Karte: ein Tipp daneben schliesst. Nicht auf dem Overlay selbst,
            // sonst wuerde ein Tipp auf die Karte bis zum Overlay hochgereicht und ebenfalls schliessen.
            Image dim = UiModalKit.NewImage("DimClose", overlay.transform);
            UiModalKit.Stretch(dim.rectTransform);
            dim.color = new Color(0f, 0f, 0f, 0f);
            dim.raycastTarget = true;
            Button dimClose = dim.gameObject.AddComponent<Button>();
            dimClose.transition = Selectable.Transition.None;
            dimClose.targetGraphic = dim;
            dimClose.onClick.AddListener(Close);

            card = UiModalKit.Card("Card", overlay.transform, art);
            title = UiText.Make("Title", card, GameTexts.SettingsTitle, 64, UiPalette.Gold, TextAnchor.MiddleLeft, true, true);

            soundRow = BuildRow("Sound", out soundLabel, out soundToggle);
            soundToggle.Button.onClick.AddListener(ToggleSound);
            vibrationRow = BuildRow("Vibration", out vibrationLabel, out vibrationToggle);
            vibrationToggle.Button.onClick.AddListener(ToggleVibration);

            info = UiText.Make("Info", card, "", 34, UiPalette.Muted, TextAnchor.MiddleLeft, false, true);
            restoreButton = new UiSkinButton("Restore", card, art, UiButtonKind.Neutral, UiButtonText.Single, 40, 40, 32);
            restoreButton.Button.onClick.AddListener(OnRestore);
            question = UiText.Make("Question", card, "", 36, UiPalette.DangerHigh, TextAnchor.MiddleCenter, true, true);
            resetButton = new UiSkinButton("Reset", card, art, UiButtonKind.Neutral, UiButtonText.Single, 40, 40, 32);
            resetButton.Button.onClick.AddListener(OnReset);
            closeButton = new UiSkinButton("Close", card, art, UiButtonKind.Gold, UiButtonText.Single, 44, 44, 32);
            closeButton.Button.onClick.AddListener(OnClose);
            overlay.SetActive(false);
        }

        RectTransform BuildRow(string name, out Text label, out UiSkinButton toggle)
        {
            RectTransform row = UiModalKit.NewRect(name, card);
            Image bg = row.gameObject.AddComponent<Image>();
            bg.raycastTarget = false;
            UiSprites.Apply(bg, art != null ? art.row : null, 28, UiPalette.Wood);
            label = UiText.Make("Label", row, "", 44, UiPalette.Text, TextAnchor.MiddleLeft, true, true);
            toggle = new UiSkinButton("Toggle", row, art, UiButtonKind.Neutral, UiButtonText.Single, 40, 40, 28);
            return row;
        }

        /// <summary>Zahnrad aus Platzhalter Formen: vier gedrehte Balken als Zaehne, Kreis, dunkles Loch.</summary>
        void BuildGear(RectTransform slot)
        {
            Image hit = slot.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            Button b = slot.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = hit;
            b.onClick.AddListener(Open);
            UiPressable press = slot.gameObject.AddComponent<UiPressable>();
            press.Init(slot);

            for (int i = 0; i < 4; i++)
            {
                Image tooth = UiModalKit.NewImage("Tooth" + i, slot);
                tooth.sprite = UiSprites.Placeholder(4);
                tooth.type = Image.Type.Sliced;
                tooth.color = UiSprites.ToColor(UiPalette.Muted);
                Center(tooth.rectTransform, 84f, 22f);
                tooth.rectTransform.localEulerAngles = new Vector3(0f, 0f, i * 45f);
            }
            Image ring = UiModalKit.NewImage("Ring", slot);
            ring.sprite = UiSprites.Placeholder(30);
            ring.type = Image.Type.Sliced;
            ring.color = UiSprites.ToColor(UiPalette.Muted);
            Center(ring.rectTransform, 60f, 60f);
            Image hole = UiModalKit.NewImage("Hole", slot);
            hole.sprite = UiSprites.Placeholder(12);
            hole.type = Image.Type.Sliced;
            hole.color = UiSprites.ToColor(UiPalette.WoodDark);
            Center(hole.rectTransform, 24f, 24f);
        }

        static void Center(RectTransform rt, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(w, h);
        }

        public void Open()
        {
            if (overlay == null) return;
            reset.Cancel();
            restoreOutcome = RestoreOutcome.None;
            Refresh();
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
        }

        public void Close()
        {
            reset.Cancel();
            if (overlay != null) overlay.SetActive(false);
        }

        void OnClose()
        {
            if (reset.Asking)
            {
                reset.Cancel();
                Refresh();
                return;
            }
            Close();
        }

        void ToggleSound()
        {
            GameSettings s = store.Current.Clone();
            s.Sound = !s.Sound;
            store.Save(s);
            Refresh();
        }

        void ToggleVibration()
        {
            GameSettings s = store.Current.Clone();
            s.Vibration = !s.Vibration;
            store.Save(s);
            Refresh();
            if (haptics != null) haptics.Tap(); // spuerbar nur, wenn gerade eingeschaltet
        }

        void OnRestore()
        {
            bool started = MonetizationRuntime.RestorePurchases(delegate (int added, bool ok)
            {
                restoreOutcome = RestoreButtonModel.FromResult(added, ok);
                if (haptics != null && ok) haptics.Tap();
                Refresh();
            });
            if (started) Refresh();
        }

        /// <summary>Jeden Frame: Sperrzeit des Zuruecksetzens und Status des Kauf Dienstes nachfuehren.</summary>
        public void Tick(float dt)
        {
            if (!Visible) return;
            reset.Tick(dt);
            string key = KeyOf(reset.Locked, MonetizationRuntime.PurchasesReady, MonetizationRuntime.Restoring);
            if (key != refreshKey) Refresh();
        }

        static string KeyOf(bool locked, bool ready, bool busy)
        {
            return (locked ? "L" : "l") + (ready ? "R" : "r") + (busy ? "B" : "b");
        }

        void OnReset()
        {
            if (reset.Press())
            {
                if (source != null) source.ResetGame();
                if (haptics != null) haptics.Tap();
                Close();
                return;
            }
            Refresh();
        }

        void Refresh()
        {
            bool ready = MonetizationRuntime.PurchasesReady, busy = MonetizationRuntime.Restoring;
            refreshKey = KeyOf(reset.Locked, ready, busy);
            RestoreButtonModel rm = RestoreButtonModel.Create(ready, busy, restoreOutcome);
            SettingsPanelModel m = SettingsPanelModel.Create(store.Current, Application.version, reset, rm);
            UiModalKit.SetText(title, m.Title);
            UiModalKit.SetText(soundLabel, m.SoundLabel);
            soundToggle.SetContent(m.SoundValue, "");
            UiModalKit.SetText(vibrationLabel, m.VibrationLabel);
            vibrationToggle.SetContent(m.VibrationValue, "");
            UiModalKit.SetText(info, m.InfoText);
            UiModalKit.SetText(question, m.ResetQuestion);
            question.gameObject.SetActive(m.ResetAsking);
            restoreButton.SetContent(m.RestoreText, "");
            restoreButton.SetEnabled(m.RestoreEnabled);
            resetButton.SetContent(m.ResetButton, "");
            resetButton.SetEnabled(m.ResetEnabled);
            closeButton.SetContent(m.CloseText, "");
        }

        /// <summary>Nur bei geaenderter Groesse neu anordnen.</summary>
        public void Layout(float canvasW, float canvasH)
        {
            if (card == null) return;
            if (canvasW == lastW && canvasH == lastH) return;
            lastW = canvasW; lastH = canvasH;
            UiSettingsRects r = UiModalLayout.Settings(canvasW, canvasH);
            UiModalKit.Place(card, r.Card);
            UiModalKit.Place(title.rectTransform, r.Title);
            PlaceRow(soundRow, soundLabel, soundToggle, r.SoundRow);
            PlaceRow(vibrationRow, vibrationLabel, vibrationToggle, r.VibrationRow);
            UiModalKit.Place(info.rectTransform, r.Info);
            UiModalKit.Place(restoreButton.Root, r.Restore);
            UiModalKit.Place(question.rectTransform, r.Question);
            UiModalKit.Place(resetButton.Root, r.Reset);
            UiModalKit.Place(closeButton.Root, r.Close);
        }

        static void PlaceRow(RectTransform row, Text label, UiSkinButton toggle, UiRect r)
        {
            UiModalKit.Place(row, r);
            const float toggleW = 260f, pad = 32f, inset = 14f;
            UiModalKit.Place(label.rectTransform, new UiRect(pad, 0f, r.W - toggleW - 2f * pad, r.H));
            UiModalKit.Place(toggle.Root, new UiRect(r.W - toggleW - inset, inset, toggleW, r.H - 2f * inset));
        }
    }
}
