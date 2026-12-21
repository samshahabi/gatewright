using UnityEngine;
using UnityEngine.UI;

namespace Gatewright.Game
{
    /// <summary>
    /// Ära Reset fuer Spieler: Bestaetigungsdialog, dann Vollbild Karte "Ära N beginnt".
    /// Ablauf und Zeitplan aus EraResetFlow, Texte aus EraResetConfirmModel, Layout aus EraResetLayout (alles unity frei).
    /// Der Reset selbst laeuft ueber IUiGameSource.DoPrestige (GameRunner.DoEraReset: EraResetAction, speichert direkt danach,
    /// ohne das alte PrestigeDoneBanner), sobald die Karte voll deckt. Die Karte zeigt den Rueckgabewert. Das Dorf wechselt dahinter den Hintergrund (VillageModel liest EraLogic.BackgroundIndex).
    /// </summary>
    internal sealed class UiEraResetFlow
    {
        readonly IUiGameSource source;
        readonly UiArt art;
        readonly EraResetFlow flow = new EraResetFlow();

        RectTransform dialogRt, dialogCard;
        Text dTitle, dGain, dSeals, dBonus, dKeepTitle, dKeepBody, dResetTitle, dResetBody;
        UiSkinButton dCancel, dGo;

        RectTransform cardRt;
        Image cardBg;
        Text cTitle, cBody;
        Color cardBase, titleBase, bodyBase;

        EraResetConfirmModel model;
        bool built;
        /// <summary>Reset dieses Durchlaufs erfolgt: am Ende der Karte eine natuerliche Pause melden.</summary>
        bool resetOk;

        public UiEraResetFlow(IUiGameSource source, UiArt art)
        {
            this.source = source;
            this.art = art;
        }

        /// <summary>Dialog oder Uebergang aktiv: der Rest der Oberflaeche ist gesperrt.</summary>
        public bool Busy { get { return flow.BlocksInput; } }

        // ------------------------------------------------------------------ Aufbau

        static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, UiRect r)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(r.X, -r.Y);
            rt.sizeDelta = new Vector2(r.W, r.H);
        }

        public void Build(RectTransform root)
        {
            BuildDialog(root);
            BuildCard(root);
            built = true;
            Apply();
        }

        void BuildDialog(RectTransform root)
        {
            dialogRt = NewRect("EraResetDialog", root);
            Stretch(dialogRt);
            Image dim = dialogRt.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);
            dim.raycastTarget = true; // schluckt alle Beruehrungen hinter dem Dialog

            dialogCard = NewRect("Card", dialogRt);
            Image bg = dialogCard.gameObject.AddComponent<Image>();
            bg.raycastTarget = true;
            UiSprites.Apply(bg, art != null ? art.card : null, 28, UiPalette.WoodLight);

            dTitle = UiText.Make("Title", dialogCard, GameTexts.EraConfirmTitle, 60, UiPalette.Gold, TextAnchor.MiddleCenter, true, true);
            dGain = UiText.Make("Gain", dialogCard, "", 52, UiPalette.Gold, TextAnchor.MiddleCenter, true, true);
            dSeals = UiText.Make("Seals", dialogCard, "", 38, UiPalette.Text, TextAnchor.MiddleCenter, false, true);
            dBonus = UiText.Make("Bonus", dialogCard, "", 38, UiPalette.Text, TextAnchor.MiddleCenter, false, true);
            dKeepTitle = UiText.Make("KeepTitle", dialogCard, GameTexts.EraKeepTitle, 40, UiPalette.Gold, TextAnchor.MiddleLeft, true, true);
            dKeepBody = UiText.Make("KeepBody", dialogCard, GameTexts.EraKeepBody, 36, UiPalette.Text, TextAnchor.UpperLeft, false, true);
            dResetTitle = UiText.Make("ResetTitle", dialogCard, GameTexts.EraResetTitle, 40, UiPalette.Gold, TextAnchor.MiddleLeft, true, true);
            dResetBody = UiText.Make("ResetBody", dialogCard, GameTexts.EraResetBody, 36, UiPalette.Text, TextAnchor.UpperLeft, false, true);

            dCancel = new UiSkinButton("Cancel", dialogCard, art, UiButtonKind.Neutral, UiButtonText.Single, 44, 44, 28);
            dCancel.SetContent(GameTexts.ConfirmCancel, "");
            dCancel.Button.onClick.AddListener(OnCancel);
            dGo = new UiSkinButton("Go", dialogCard, art, UiButtonKind.Gold, UiButtonText.Single, 44, 44, 28);
            dGo.Button.onClick.AddListener(OnGo);
        }

        void BuildCard(RectTransform root)
        {
            cardRt = NewRect("EraResetCard", root);
            cardBg = cardRt.gameObject.AddComponent<Image>();
            cardBg.raycastTarget = true; // waehrend des Uebergangs nichts antippen
            cardBase = UiSprites.ToColor(UiPalette.WoodDark);
            cardBg.color = cardBase;
            cTitle = UiText.Make("Title", cardRt, "", 96, UiPalette.Gold, TextAnchor.MiddleCenter, true, true);
            cBody = UiText.Make("Body", cardRt, "", 48, UiPalette.Text, TextAnchor.UpperCenter, false, true);
            titleBase = cTitle.color;
            bodyBase = cBody.color;
            cTitle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>Nach jeder Aenderung von Bildschirm oder Safe Area (Canvas Einheiten).</summary>
        public void Layout(float canvasW, float canvasH)
        {
            if (!built) return;
            EraConfirmRects d = EraResetLayout.Confirm(canvasW, canvasH);
            Place(dialogCard, d.Card);
            Place(dTitle.rectTransform, d.Title);
            Place(dGain.rectTransform, d.Gain);
            Place(dSeals.rectTransform, d.Seals);
            Place(dBonus.rectTransform, d.Bonus);
            Place(dKeepTitle.rectTransform, d.KeepTitle);
            Place(dKeepBody.rectTransform, d.KeepBody);
            Place(dResetTitle.rectTransform, d.ResetTitle);
            Place(dResetBody.rectTransform, d.ResetBody);
            Place(dCancel.Root, d.Cancel);
            Place(dGo.Root, d.Go);

            EraCardRects c = EraResetLayout.Card(canvasW, canvasH);
            Place(cardRt, c.Full);
            Place(cTitle.rectTransform, c.Title);
            // Pivot Mitte fuer die Skalierung: Position auf die Mitte des Rechtecks schieben.
            cTitle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            cTitle.rectTransform.anchoredPosition = new Vector2(c.Title.X + c.Title.W * 0.5f, -(c.Title.Y + c.Title.H * 0.5f));
            Place(cBody.rectTransform, c.Body);
        }

        // ------------------------------------------------------------------ Ablauf

        /// <summary>Vom Knopf "Ära N beginnen" im Ära Tab.</summary>
        public void Open()
        {
            if (!built || source == null || source.State == null) return;
            EraResetConfirmModel m = EraResetConfirmModel.Create(source.State);
            if (!flow.Open(m.CanConfirm)) return;
            model = m;
            FillDialog(m);
            dialogRt.SetAsLastSibling();
            cardRt.SetAsLastSibling();
            Apply();
        }

        void OnCancel()
        {
            flow.Cancel();
            Apply();
        }

        void OnGo()
        {
            if (source == null || source.State == null) return;
            // Werte frisch lesen: der Gewinn kann waehrend des Dialogs gestiegen sein.
            EraResetConfirmModel m = EraResetConfirmModel.Create(source.State);
            if (flow.Confirm(m.CanConfirm))
            {
                model = m;
                EraTransitionCardModel c = EraTransitionCardModel.From(m);
                cTitle.text = c.Title;
                cBody.text = c.Body;
            }
            Apply();
        }

        void FillDialog(EraResetConfirmModel m)
        {
            SetText(dGain, m.GainText);
            SetText(dSeals, m.SealsText);
            SetText(dBonus, m.BonusText);
            dGo.SetContent(m.ConfirmText, "");
            dGo.SetEnabled(m.CanConfirm);
        }

        static void SetText(Text t, string s)
        {
            if (t.text != s) t.text = s;
        }

        /// <summary>Etwa 10 Mal pro Sekunde: Dialog Werte aktuell halten.</summary>
        public void Refresh()
        {
            if (!built || !flow.DialogVisible || source == null || source.State == null) return;
            model = EraResetConfirmModel.Create(source.State);
            FillDialog(model);
        }

        /// <summary>Jeden Frame.</summary>
        public void Tick(float dt)
        {
            if (!built || !flow.CardVisible) return;
            if (flow.Advance(dt))
            {
                // Karte zeigt das tatsaechliche Ergebnis (Rueckgabewert), nicht die Vorschau vom Tippen.
                int gain = source != null ? source.DoPrestige() : -1;
                if (flow.ResetResult(gain))
                {
                    resetOk = true;
                    EraTransitionCardModel c = EraTransitionCardModel.FromResult(source.State, gain);
                    cTitle.text = c.Title;
                    cBody.text = c.Body;
                }
            }
            Apply();
            // Uebergang ganz vorbei: natuerliche Pause fuer die Pflichtwerbung (nur nach einem echten Reset).
            if (!flow.CardVisible && resetOk)
            {
                resetOk = false;
                MonetizationRuntime.RequestBreak(AdBreak.EraTransitionDone);
            }
        }

        void Apply()
        {
            if (!built) return;
            bool dialogOn = flow.DialogVisible;
            if (dialogRt.gameObject.activeSelf != dialogOn) dialogRt.gameObject.SetActive(dialogOn);
            bool cardOn = flow.CardVisible;
            if (cardRt.gameObject.activeSelf != cardOn) cardRt.gameObject.SetActive(cardOn);
            if (!cardOn) return;
            float a = flow.CardAlpha;
            float ta = flow.TextAlpha;
            cardBg.color = new Color(cardBase.r, cardBase.g, cardBase.b, cardBase.a * a);
            cTitle.color = new Color(titleBase.r, titleBase.g, titleBase.b, titleBase.a * ta);
            cBody.color = new Color(bodyBase.r, bodyBase.g, bodyBase.b, bodyBase.a * ta);
            float s = flow.TitleScale;
            cTitle.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }
}
