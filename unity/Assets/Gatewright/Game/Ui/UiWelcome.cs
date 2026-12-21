using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    /// <summary>
    /// Willkommen Fenster der neuen Oberflaeche nach einer Abwesenheit (Modell: WelcomeSheetModel).
    /// "Einsammeln" schliesst das Fenster (die Gutschrift ist schon verbucht). Der Werbe Knopf ist ein deaktivierter Platzhalter.
    /// </summary>
    internal sealed class UiWelcome
    {
        const int MaxLines = 4;

        readonly UiArt art;
        readonly IHaptics haptics;
        GameObject overlay;
        RectTransform card;
        Text title, notice;
        readonly Text[] labels = new Text[MaxLines];
        readonly Text[] values = new Text[MaxLines];
        UiSkinButton collect, ad;
        WelcomeSheetModel model;
        float lastW = -1f, lastH = -1f;

        public UiWelcome(UiArt art, IHaptics haptics)
        {
            this.art = art;
            this.haptics = haptics;
        }

        public bool Visible { get { return overlay != null && overlay.activeSelf; } }

        public void Build(RectTransform root)
        {
            overlay = UiModalKit.Overlay("Welcome", root);
            card = UiModalKit.Card("Card", overlay.transform, art);
            title = UiText.Make("Title", card, "", 64, UiPalette.Gold, TextAnchor.MiddleCenter, true, true);
            for (int i = 0; i < MaxLines; i++)
            {
                labels[i] = UiText.Make("Label" + i, card, "", 40, UiPalette.Muted, TextAnchor.MiddleLeft, false, true);
                values[i] = UiText.Make("Value" + i, card, "", 44, UiPalette.Text, TextAnchor.MiddleRight, true, true);
            }
            notice = UiText.Make("Notice", card, "", 34, UiPalette.Muted, TextAnchor.MiddleCenter, false, true);
            collect = new UiSkinButton("Collect", card, art, UiButtonKind.Gold, UiButtonText.Single, 48, 48, 32);
            collect.SetContent(GameTexts.WelcomeCollect, "");
            collect.Button.onClick.AddListener(OnCollect);
            // Platzhalter: kein Listener. Die Monetarisierung schliesst ihn spaeter an.
            ad = new UiSkinButton("AdLonger", card, art, UiButtonKind.Neutral, UiButtonText.Single, 38, 38, 32);
            ad.SetContent(GameTexts.WelcomeAdLonger, "");
            ad.SetEnabled(false);
            overlay.SetActive(false);
        }

        public void Show(WelcomeSheetModel m, float canvasW, float canvasH)
        {
            if (overlay == null || m == null) return;
            model = m;
            UiModalKit.SetText(title, m.Title);
            for (int i = 0; i < MaxLines; i++)
            {
                bool on = i < m.Lines.Count;
                labels[i].gameObject.SetActive(on);
                values[i].gameObject.SetActive(on);
                if (!on) continue;
                UiModalKit.SetText(labels[i], m.Lines[i].Label);
                UiModalKit.SetText(values[i], m.Lines[i].Value);
                values[i].color = UiSprites.ToColor(m.Lines[i].Highlight ? UiPalette.Gold : UiPalette.Text);
            }
            UiModalKit.SetText(notice, m.Notice);
            notice.gameObject.SetActive(!string.IsNullOrEmpty(m.Notice));
            ad.SetContent(m.AdText, "");
            ad.SetEnabled(m.AdEnabled);
            ad.SetVisible(m.AdVisible);
            lastW = -1f;
            Layout(canvasW, canvasH);
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (overlay != null) overlay.SetActive(false);
        }

        /// <summary>Nur bei geaenderter Groesse neu anordnen.</summary>
        public void Layout(float canvasW, float canvasH)
        {
            if (model == null || card == null) return;
            if (canvasW == lastW && canvasH == lastH) return;
            lastW = canvasW; lastH = canvasH;
            int n = model.Lines.Count < MaxLines ? model.Lines.Count : MaxLines;
            UiWelcomeRects r = UiModalLayout.Welcome(canvasW, canvasH, n, !string.IsNullOrEmpty(model.Notice), model.AdVisible);
            UiModalKit.Place(card, r.Card);
            UiModalKit.Place(title.rectTransform, r.Title);
            for (int i = 0; i < n; i++)
            {
                UiRect l = r.Lines[i];
                UiModalKit.Place(labels[i].rectTransform, new UiRect(l.X, l.Y, l.W * 0.5f, l.H));
                UiModalKit.Place(values[i].rectTransform, new UiRect(l.X + l.W * 0.5f, l.Y, l.W * 0.5f, l.H));
            }
            UiModalKit.Place(notice.rectTransform, r.Notice);
            UiModalKit.Place(collect.Root, r.Collect);
            UiModalKit.Place(ad.Root, r.Ad);
        }

        void OnCollect()
        {
            Hide();
            if (haptics != null) haptics.Tap();
        }
    }
}
