using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    /// <summary>
    /// Willkommen Fenster der neuen Oberflaeche nach einer Abwesenheit (Modell: WelcomeSheetModel).
    /// "Einsammeln" schliesst das Fenster (die Gutschrift ist schon verbucht). "Länger sammeln, Werbung ansehen" laeuft ueber
    /// MonetizationRuntime.OfflineAd (OfflineAdController): sichtbar nur bei erreichtem Maximum mit Mehrwert, aktiv mit bereitem
    /// Dienst, nach Completed zeigt das Fenster die neuen Werte (WelcomeSheetModel.AfterAd). Gespeichert wird im Controller.
    /// Zweiter Knopf "Gold gegen Werbung" ueber MonetizationRuntime.WelcomeGold (WelcomeSheetModel.WithGold, AfterGold).
    /// Pakete (MonetizationRuntime.Mode): nur Adsfree blendet beide Werbeknoepfe aus, Werbebelohnungen sofort zeigt "sofort abholen".
    /// "Einsammeln" meldet Collected (natuerliche Pause fuer die Pflichtwerbung) und verwirft das Gold Angebot.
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
        UiSkinButton collect, ad, gold;
        WelcomeSheetModel model;
        float lastW = -1f, lastH = -1f;
        bool lastAdEnabled, lastAdVisible, lastGoldEnabled, lastGoldVisible;
        string lastAdText, lastGoldText;

        /// <summary>"Einsammeln" gedrueckt, Fenster geschlossen.</summary>
        public event System.Action Collected;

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
            ad = new UiSkinButton("AdLonger", card, art, UiButtonKind.Neutral, UiButtonText.Single, 38, 38, 32);
            ad.SetContent(GameTexts.WelcomeAdLonger, "");
            ad.SetEnabled(false);
            ad.Button.onClick.AddListener(OnAd);
            gold = new UiSkinButton("AdGold", card, art, UiButtonKind.Neutral, UiButtonText.Single, 38, 38, 32);
            gold.SetContent("", "");
            gold.SetEnabled(false);
            gold.Button.onClick.AddListener(OnGold);
            overlay.SetActive(false);
        }

        public void Show(WelcomeSheetModel m, float canvasW, float canvasH)
        {
            if (overlay == null || m == null) return;
            model = m;
            ApplyAdState();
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
            ApplyButtons();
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
            UiWelcomeRects r = UiModalLayout.Welcome(canvasW, canvasH, n, !string.IsNullOrEmpty(model.Notice), model.AdVisible, model.GoldVisible);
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
            UiModalKit.Place(gold.Root, r.Gold);
        }

        /// <summary>Knopf Zustand aus den Controllern ins Modell uebernehmen.</summary>
        void ApplyAdState()
        {
            if (model == null) return;
            RewardMode mode = MonetizationRuntime.Mode;
            OfflineAdController c = MonetizationRuntime.OfflineAd;
            model.WithAd(c != null && c.CanShow, c != null && c.IsShowing, mode);
            WelcomeGoldController gc = MonetizationRuntime.WelcomeGold;
            model.WithGold(gc != null && gc.HasOffer, gc != null ? gc.Amount : 0, gc != null && gc.CanShow, gc != null && gc.IsShowing, mode);
        }

        void ApplyButtons()
        {
            ad.SetContent(model.AdText, "");
            ad.SetEnabled(model.AdEnabled);
            ad.SetVisible(model.AdVisible);
            gold.SetContent(model.GoldText, "");
            gold.SetEnabled(model.GoldEnabled);
            gold.SetVisible(model.GoldVisible);
            lastAdEnabled = model.AdEnabled; lastAdVisible = model.AdVisible; lastAdText = model.AdText;
            lastGoldEnabled = model.GoldEnabled; lastGoldVisible = model.GoldVisible; lastGoldText = model.GoldText;
        }

        /// <summary>Jeden Frame: Dienst kann spaeter bereit werden, waehrend der Werbung ist der Knopf gesperrt, ein Kauf kann die Knoepfe aendern.</summary>
        public void Tick()
        {
            if (!Visible || model == null) return;
            ApplyAdState();
            if (model.AdEnabled == lastAdEnabled && model.AdText == lastAdText && model.AdVisible == lastAdVisible
                && model.GoldEnabled == lastGoldEnabled && model.GoldText == lastGoldText && model.GoldVisible == lastGoldVisible) return;
            bool relayout = model.AdVisible != lastAdVisible || model.GoldVisible != lastGoldVisible;
            ApplyButtons();
            if (relayout && lastW > 0f)
            {
                float w = lastW, h = lastH;
                lastW = -1f;
                Layout(w, h);
            }
        }

        void OnGold()
        {
            WelcomeGoldController c = MonetizationRuntime.WelcomeGold;
            if (c == null || model == null || !model.GoldVisible) return;
            bool started = c.Request(delegate (GoldAdOutcome o)
            {
                if (model == null) return;
                if (o != null && o.Applied)
                {
                    WelcomeSheetModel next = model.AfterGold(o.Gold);
                    if (Visible) Show(next, lastW > 0f ? lastW : 0f, lastH > 0f ? lastH : 0f);
                    else model = next;
                    if (haptics != null) haptics.Tap();
                    return;
                }
                if (Visible) Tick();
            });
            if (started) Tick();
        }

        void OnAd()
        {
            OfflineAdController c = MonetizationRuntime.OfflineAd;
            if (c == null || model == null || !model.AdVisible) return;
            bool started = c.Request(delegate (OfflineAdOutcome o)
            {
                if (model == null) return;
                if (o != null && o.Applied)
                {
                    WelcomeSheetModel next = model.AfterAd(o.HoursExtra, o.GoldEarned, o.WavesAdvanced);
                    if (Visible) Show(next, lastW > 0f ? lastW : 0f, lastH > 0f ? lastH : 0f);
                    else model = next;
                    if (haptics != null) haptics.Tap();
                    return;
                }
                if (Visible) Tick();
            });
            if (started) Tick();
        }

        void OnCollect()
        {
            Hide();
            if (MonetizationRuntime.WelcomeGold != null) MonetizationRuntime.WelcomeGold.Dismiss();
            if (haptics != null) haptics.Tap();
            if (Collected != null) Collected();
        }
    }
}
