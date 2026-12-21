using Gatewright.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gatewright.Game
{
    internal sealed class RowParts
    {
        public RectTransform Root;
        public CardParts Badge;
        public Text BadgeLetter;
        public Text Name;
        public Text Level;
        public Text Info;
        public ButtonParts Buy;
        public ButtonParts Manager;
    }

    /// <summary>
    /// Baut die gesamte Oberflaeche per Code und zeigt ein HudModel an.
    /// Aendert die Simulation nie selbst, alle Aktionen laufen ueber den GameRunner.
    /// Stil: Festung aus Stein und Gold. Hochformat, Referenz 1080 x 1920, Safe Area bleibt erhalten.
    /// Reihenfolge von oben: Kopf (Gold, Einkommen, Menue), Statuskarte (Welle, Gefahr, Mauer), Liste, Ära Reset Karte unten.
    /// </summary>
    internal sealed class GameView
    {
        const float HeaderH = 214f;
        const float StatusTop = HeaderH + 16f;
        const float StatusH = 332f;
        const float ListTop = StatusTop + StatusH + 12f;
        const float PrestigeIdleH = 214f;
        const float PrestigeReadyH = 306f;
        const float PrestigeBottom = 14f;
        const float RowH = 282f;

        readonly GameRunner _runner;

        GameObject _canvasGo;
        RectTransform _safe;
        Rect _lastSafe;
        int _lastW;
        int _lastH;

        RectTransform _goldAnchor;
        RectTransform _waveAnchor;
        RectTransform _wallAnchor;
        RectTransform _effectLayer;

        Text _gold;
        Text _income;
        Text _waveText;
        Text _eraText;
        Text _waveTime;
        Text _dangerText;
        Text _wallText;
        Text _fallsText;
        BarParts _waveBar;
        BarParts _dangerBar;
        CardParts _statusCard;
        ButtonParts _speedBtn;
        ButtonParts _menuBtn;
        ButtonParts _prestigeBtn;
        CardParts _prestigeCard;
        RectTransform _scrollRt;
        Text _sealText;
        Text _gainText;
        Text _hintText;
        GameObject _tipBox;
        Text _tipText;
        int _prestigeState = -1;
        bool _prestigeReady;
        RowParts[] _biz = new RowParts[5];
        RowParts[] _def = new RowParts[3];

        GameObject _banner;
        CardParts _bannerCard;
        Text _bannerText;
        float _bannerUntil;
        int _lastFalls;

        GameObject _menu;
        GameObject _help;
        Text _helpBody;
        GameObject _welcome;
        Text _welcomeTitle;
        Text _welcomeBody;
        GameObject _confirm;
        Text _confirmBody;

        public GameView(GameRunner runner)
        {
            _runner = runner;
        }

        // ------------------------------------------------------------ Anker fuer Effekte (nur lesen)

        /// <summary>Kasten um Muenze und Goldzahl im Kopf.</summary>
        public RectTransform GoldAnchor { get { return _goldAnchor; } }
        /// <summary>Zeile Mauer in der Statuskarte (Symbol und Text).</summary>
        public RectTransform WallAnchor { get { return _wallAnchor; } }
        /// <summary>Wellenbalken in der Statuskarte.</summary>
        public RectTransform WaveAnchor { get { return _waveAnchor; } }
        /// <summary>Leere Ebene ganz oben im Canvas, ueber allem, ohne Grafik, faengt keine Eingaben ab.</summary>
        public Transform EffectLayer { get { return _effectLayer; } }

        /// <summary>Karte des Betriebs i (0 bis 4) oder null.</summary>
        public RectTransform GetBusinessRow(int i)
        {
            if (i < 0 || i >= _biz.Length || _biz[i] == null) return null;
            return _biz[i].Root;
        }

        /// <summary>Karte der Verteidigung i (0 bis 2) oder null.</summary>
        public RectTransform GetDefenseRow(int i)
        {
            if (i < 0 || i >= _def.Length || _def[i] == null) return null;
            return _def[i].Root;
        }

        // ------------------------------------------------------------ Aufbau

        public void Build(Transform parent)
        {
            _canvasGo = new GameObject("GatewrightCanvas", typeof(RectTransform));
            _canvasGo.transform.SetParent(parent, false);
            Canvas canvas = _canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = _canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _canvasGo.AddComponent<GraphicRaycaster>();

            RectTransform canvasRt = _canvasGo.GetComponent<RectTransform>();

            // Hintergrund ueber den ganzen Bildschirm, auch hinter Notch und Home Balken.
            Image bg = UiKit.NewStoneBackground("Background", canvasRt, UiKit.ColBg);
            UiKit.Stretch(bg.rectTransform, 0f);

            _safe = UiKit.NewRect("SafeArea", canvasRt);
            UiKit.Stretch(_safe, 0f);
            ApplySafeArea();

            BuildHeader(_safe);
            BuildStatus(_safe);
            BuildList(_safe);
            BuildPrestige(_safe);

            BuildBanner(_safe);
            BuildMenu(_safe);
            BuildHelp(canvasRt);
            BuildWelcome(canvasRt);
            BuildConfirm(canvasRt);

            // Effektebene zuletzt, damit sie ueber allem liegt. Ohne Grafik, also ohne Raycast.
            _effectLayer = UiKit.NewRect("EffectLayer", canvasRt);
            UiKit.Stretch(_effectLayer, 0f);
            _effectLayer.SetAsLastSibling();

            ApplyPrestigeLayout(false);
        }

        void BuildHeader(RectTransform parent)
        {
            // Steinplatte, reicht nach oben ueber die Safe Area hinaus (hinter die Notch).
            Image slab = UiKit.NewImage("HeaderSlab", parent, UiKit.ColHeader);
            slab.raycastTarget = false;
            RectTransform sr = slab.rectTransform;
            sr.anchorMin = new Vector2(0f, 1f);
            sr.anchorMax = new Vector2(1f, 1f);
            sr.pivot = new Vector2(0.5f, 1f);
            sr.offsetMin = new Vector2(0f, -HeaderH);
            sr.offsetMax = new Vector2(0f, 600f);
            Image line = UiKit.NewImage("GoldLine", sr, UiKit.ColHeaderLine);
            line.raycastTarget = false;
            UiKit.BottomSlot(line.rectTransform, 0f, 1f, 0f, 3f, 0f, 0f);

            RectTransform header = UiKit.NewRect("Header", parent);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(0f, -HeaderH);
            header.offsetMax = Vector2.zero;

            // Gold: Muenze und grosse Zahl.
            RectTransform goldBox = UiKit.NewRect("GoldBox", header);
            UiKit.TopSlot(goldBox, 0f, 1f, 18f, 128f, 28f, 200f);
            _goldAnchor = goldBox;

            Image coinOuter = UiKit.NewCircle("CoinOuter", goldBox, new Color(0.62f, 0.45f, 0.12f, 1f));
            UiKit.Fixed(coinOuter.rectTransform, new Vector2(0f, 0.5f), new Vector2(80f, 80f), Vector2.zero);
            Image coinInner = UiKit.NewCircle("CoinInner", coinOuter.transform, UiKit.ColGold);
            UiKit.Stretch(coinInner.rectTransform, 9f);
            Image coinShine = UiKit.NewCircle("CoinShine", coinInner.transform, new Color(1f, 0.93f, 0.62f, 0.55f));
            UiKit.Fixed(coinShine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(22f, 22f), new Vector2(-7f, 8f));

            _gold = UiKit.NewFitText("Gold", goldBox, "0", 104, 44, UiKit.ColGold, TextAnchor.MiddleLeft, true);
            _gold.rectTransform.anchorMin = Vector2.zero;
            _gold.rectTransform.anchorMax = Vector2.one;
            _gold.rectTransform.offsetMin = new Vector2(100f, 0f);
            _gold.rectTransform.offsetMax = Vector2.zero;
            Shadow sh = _gold.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
            sh.effectDistance = new Vector2(0f, -4f);

            _income = UiKit.NewFitText("Income", header, "+0/s", 46, 28, UiKit.ColGoldDim, TextAnchor.MiddleLeft, true);
            UiKit.TopSlot(_income.rectTransform, 0f, 1f, 148f, 54f, 128f, 200f);

            _menuBtn = UiKit.NewButton("MenuButton", header, "Menü", 40, UiKit.ColNeutral);
            UiKit.Fixed(_menuBtn.Root, new Vector2(1f, 1f), new Vector2(160f, 120f), new Vector2(-24f, -26f));
            _menuBtn.Button.onClick.AddListener(OnMenuClicked);
        }

        void BuildStatus(RectTransform parent)
        {
            _statusCard = UiKit.NewCard("Status", parent, 30, UiKit.ColCard, UiKit.ColCardBorder, true);
            RectTransform rt = _statusCard.Root;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(24f, -(StatusTop + StatusH));
            rt.offsetMax = new Vector2(-24f, -StatusTop);

            _waveText = UiKit.NewFitText("Wave", rt, "Welle 1", 54, 32, UiKit.ColText, TextAnchor.MiddleLeft, true);
            UiKit.TopSlot(_waveText.rectTransform, 0f, 0.62f, 16f, 62f, 28f, 0f);

            CardParts chip = UiKit.NewCard("EraChip", rt, 26, new Color(0.10f, 0.11f, 0.13f, 1f), UiKit.ColGoldDim, false);
            UiKit.Fixed(chip.Root, new Vector2(1f, 1f), new Vector2(210f, 58f), new Vector2(-24f, -18f));
            _eraText = UiKit.NewFitText("Era", chip.Root, "Ära 1", 36, 24, UiKit.ColGold, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(_eraText.rectTransform, 8f);

            _waveBar = UiKit.NewBar("WaveBar", rt);
            UiKit.TopSlot(_waveBar.Root, 0f, 1f, 86f, 30f, 28f, 28f);
            _waveAnchor = _waveBar.Root;
            _waveTime = UiKit.NewFitText("WaveTime", rt, "", 32, 24, UiKit.ColMuted, TextAnchor.MiddleLeft, false);
            UiKit.TopSlot(_waveTime.rectTransform, 0f, 1f, 120f, 40f, 28f, 28f);

            _dangerText = UiKit.NewFitText("DangerText", rt, "", 38, 26, UiKit.ColText, TextAnchor.MiddleLeft, true);
            UiKit.TopSlot(_dangerText.rectTransform, 0f, 1f, 166f, 48f, 28f, 28f);
            _dangerBar = UiKit.NewBar("DangerBar", rt);
            UiKit.TopSlot(_dangerBar.Root, 0f, 1f, 216f, 30f, 28f, 28f);

            Image divider = UiKit.NewImage("Divider", rt, new Color(1f, 1f, 1f, 0.07f));
            divider.raycastTarget = false;
            UiKit.TopSlot(divider.rectTransform, 0f, 1f, 260f, 2f, 28f, 28f);

            RectTransform wallRow = UiKit.NewRect("WallRow", rt);
            UiKit.TopSlot(wallRow, 0f, 1f, 270f, 54f, 28f, 28f);
            _wallAnchor = wallRow;

            // Mauer Symbol aus Rechtecken: Zinnen oben, Block darunter.
            RectTransform icon = UiKit.NewRect("WallIcon", wallRow);
            UiKit.Fixed(icon, new Vector2(0f, 0.5f), new Vector2(52f, 42f), Vector2.zero);
            Color stone = new Color(0.62f, 0.60f, 0.54f, 1f);
            for (int i = 0; i < 3; i++)
            {
                Image m = UiKit.NewImage("Merlon" + i, icon, stone);
                m.raycastTarget = false;
                UiKit.Fixed(m.rectTransform, new Vector2(0f, 1f), new Vector2(12f, 12f), new Vector2(i * 20f, 0f));
            }
            Image body = UiKit.NewRounded("Body", icon, 4, 1f, 0.75f, stone);
            body.rectTransform.anchorMin = new Vector2(0f, 0f);
            body.rectTransform.anchorMax = new Vector2(1f, 1f);
            body.rectTransform.offsetMin = Vector2.zero;
            body.rectTransform.offsetMax = new Vector2(0f, -14f);

            _wallText = UiKit.NewFitText("Wall", wallRow, "", 38, 26, UiKit.ColText, TextAnchor.MiddleLeft, true);
            UiKit.TopSlot(_wallText.rectTransform, 0f, 0.62f, 0f, 54f, 72f, 0f);
            _fallsText = UiKit.NewFitText("Falls", wallRow, "", 32, 24, UiKit.ColMuted, TextAnchor.MiddleRight, false);
            UiKit.TopSlot(_fallsText.rectTransform, 0.6f, 1f, 0f, 54f, 0f, 0f);
        }

        void BuildList(RectTransform parent)
        {
            RectTransform scrollRt = UiKit.NewRect("Scroll", parent);
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(0f, PrestigeBottom + PrestigeIdleH + 12f);
            scrollRt.offsetMax = new Vector2(0f, -ListTop);
            _scrollRt = scrollRt;

            Image viewportImg = UiKit.NewImage("Viewport", scrollRt, new Color(0f, 0f, 0f, 0f));
            RectTransform viewport = viewportImg.rectTransform;
            UiKit.Stretch(viewport, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = UiKit.NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 6, 40);
            vlg.spacing = 24f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            ScrollRect sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 40f;

            BuildTip(content);
            AddSectionTitle(content, "Betriebe");
            for (int i = 0; i < 5; i++)
            {
                _biz[i] = BuildRow(content, "Biz" + i, true, UiKit.ColBuy, UiKit.ColGoldDim, i);
            }
            AddSectionTitle(content, "Verteidigung");
            for (int k = 0; k < 3; k++)
            {
                _def[k] = BuildRow(content, "Def" + k, false, UiKit.ColDefense, UiKit.ColWave, k);
            }
        }

        /// <summary>Eine Zeile mit dem naechsten Schritt, ganz oben in der Liste. Leer heisst ausgeblendet.</summary>
        void BuildTip(RectTransform content)
        {
            CardParts card = UiKit.NewCard("Tip", content, 24, new Color(0.20f, 0.19f, 0.15f, 1f), UiKit.ColGoldDim, false);
            LayoutElement le = card.Root.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 108f;
            le.minHeight = 108f;
            _tipText = UiKit.NewFitText("Text", card.Root, "", 36, 26, UiKit.ColGoldLight, TextAnchor.MiddleLeft, false);
            UiKit.Stretch(_tipText.rectTransform, 22f);
            _tipBox = card.Root.gameObject;
            _tipBox.SetActive(false);
        }

        void AddSectionTitle(RectTransform content, string title)
        {
            RectTransform box = UiKit.NewRect("Title " + title, content);
            LayoutElement le = box.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 72f;
            le.minHeight = 72f;
            Text t = UiKit.NewFitText("Text", box, title, 40, 28, UiKit.ColGoldDim, TextAnchor.LowerLeft, true);
            UiKit.TopSlot(t.rectTransform, 0f, 0.7f, 0f, 62f, 8f, 0f);
            Image line = UiKit.NewImage("Line", box, new Color(0.79f, 0.64f, 0.29f, 0.35f));
            line.raycastTarget = false;
            UiKit.BottomSlot(line.rectTransform, 0f, 1f, 0f, 2f, 8f, 8f);
        }

        RowParts BuildRow(RectTransform content, string name, bool withManager, Color buyColor, Color accent, int index)
        {
            CardParts card = UiKit.NewCard(name, content, 30, UiKit.ColCard, UiKit.ColCardBorder, true);
            LayoutElement le = card.Root.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = RowH;
            le.minHeight = RowH;
            RectTransform rt = card.Root;

            RowParts p = new RowParts();
            p.Root = rt;

            p.Badge = UiKit.NewCard("Badge", rt, 24, new Color(0.11f, 0.12f, 0.14f, 1f), accent, false);
            UiKit.Fixed(p.Badge.Root, new Vector2(0f, 1f), new Vector2(96f, 96f), new Vector2(24f, -24f));
            p.BadgeLetter = UiKit.NewFitText("Letter", p.Badge.Root, "", 58, 30, accent, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(p.BadgeLetter.rectTransform, 6f);

            p.Name = UiKit.NewFitText("Name", rt, "", 48, 28, UiKit.ColText, TextAnchor.MiddleLeft, true);
            UiKit.TopSlot(p.Name.rectTransform, 0f, 0.56f, 22f, 58f, 136f, 0f);
            p.Level = UiKit.NewFitText("Level", rt, "", 34, 24, UiKit.ColGold, TextAnchor.MiddleLeft, true);
            UiKit.TopSlot(p.Level.rectTransform, 0f, 0.56f, 82f, 40f, 136f, 0f);
            p.Info = UiKit.NewFitText("Info", rt, "", 32, 24, UiKit.ColMuted, TextAnchor.UpperRight, false);
            UiKit.TopSlot(p.Info.rectTransform, 0.56f, 1f, 24f, 96f, 0f, 28f);

            if (withManager)
            {
                p.Buy = UiKit.NewButton("Buy", rt, "Kaufen", 38, buyColor);
                UiKit.BottomSlot(p.Buy.Root, 0f, 0.6f, 22f, 124f, 22f, 8f);
                p.Manager = UiKit.NewButton("Manager", rt, "Manager", 34, UiKit.ColManager);
                p.Manager.LabelShare = 0.5f;
                UiKit.BottomSlot(p.Manager.Root, 0.6f, 1f, 22f, 124f, 8f, 22f);
                int bi = index;
                p.Buy.Button.onClick.AddListener(delegate { _runner.BuyBusiness(bi); });
                p.Manager.Button.onClick.AddListener(delegate { _runner.BuyManager(bi); });
            }
            else
            {
                p.Buy = UiKit.NewButton("Buy", rt, "Ausbauen", 38, buyColor);
                UiKit.BottomSlot(p.Buy.Root, 0f, 1f, 22f, 124f, 22f, 22f);
                int di = index;
                p.Buy.Button.onClick.AddListener(delegate { _runner.BuyDefense(di); });
            }
            return p;
        }

        void BuildPrestige(RectTransform parent)
        {
            _prestigeCard = UiKit.NewCard("Prestige", parent, 32, UiKit.ColCard, UiKit.ColCardBorder, true);
            RectTransform rt = _prestigeCard.Root;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);

            _sealText = UiKit.NewFitText("Seals", rt, "", 46, 28, UiKit.ColGoldLight, TextAnchor.MiddleLeft, true);
            UiKit.TopSlot(_sealText.rectTransform, 0f, 0.46f, 16f, 60f, 28f, 0f);
            _gainText = UiKit.NewFitText("Gain", rt, "", 34, 24, UiKit.ColGoldDim, TextAnchor.MiddleRight, true);
            UiKit.TopSlot(_gainText.rectTransform, 0.44f, 1f, 18f, 56f, 0f, 28f);
            _hintText = UiKit.NewFitText("Hint", rt, "", 32, 24, UiKit.ColMuted, TextAnchor.UpperLeft, false);

            _prestigeBtn = UiKit.NewButton("PrestigeButton", rt, "Ära Reset", 46, UiKit.ColPrestige);
            UiKit.BottomSlot(_prestigeBtn.Root, 0f, 1f, 22f, 132f, 22f, 22f);
            _prestigeBtn.Button.onClick.AddListener(OnPrestigeClicked);
        }

        /// <summary>Ruhige kompakte Karte, solange der Reset nicht moeglich ist. Gross und golden, wenn er bereit ist.</summary>
        void ApplyPrestigeLayout(bool ready)
        {
            int state = ready ? 1 : 0;
            if (_prestigeState == state)
            {
                return;
            }
            _prestigeState = state;
            _prestigeReady = ready;
            float h = ready ? PrestigeReadyH : PrestigeIdleH;
            RectTransform rt = _prestigeCard.Root;
            rt.offsetMin = new Vector2(24f, PrestigeBottom);
            rt.offsetMax = new Vector2(-24f, PrestigeBottom + h);
            _scrollRt.offsetMin = new Vector2(0f, PrestigeBottom + h + 12f);

            if (ready)
            {
                _prestigeCard.Fill.color = UiKit.ColReadyCard;
                _prestigeCard.Border.color = UiKit.ColGold;
                UiKit.TopSlot(_hintText.rectTransform, 0f, 1f, 80f, 44f, 28f, 28f);
            }
            else
            {
                _prestigeCard.Fill.color = UiKit.ColCard;
                _prestigeCard.Border.color = UiKit.ColCardBorder;
                UiKit.TopSlot(_hintText.rectTransform, 0f, 1f, 84f, 110f, 28f, 28f);
            }
            _prestigeBtn.Root.gameObject.SetActive(ready);
        }

        void BuildBanner(RectTransform parent)
        {
            _bannerCard = UiKit.NewCard("Banner", parent, 30, UiKit.ColBad, UiKit.ColBadLight, true);
            RectTransform rt = _bannerCard.Root;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(36f, -(ListTop + 190f));
            rt.offsetMax = new Vector2(-36f, -(ListTop + 20f));
            _bannerText = UiKit.NewFitText("Text", rt, "", 38, 26, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(_bannerText.rectTransform, 18f);
            _banner = rt.gameObject;
            _banner.SetActive(false);
        }

        void BuildMenu(RectTransform parent)
        {
            // Vollbild Flaeche faengt Klicks ausserhalb ab und schliesst das Menue.
            Image blocker = UiKit.NewImage("MenuBlocker", parent, new Color(0f, 0f, 0f, 0.45f));
            Button blockBtn = blocker.gameObject.AddComponent<Button>();
            blockBtn.targetGraphic = blocker;
            blockBtn.transition = Selectable.Transition.None;
            UiKit.Stretch(blocker.rectTransform, 0f);
            blockBtn.onClick.AddListener(delegate { _menu.SetActive(false); });
            _menu = blocker.gameObject;

            float h = 32f + 124f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            h += 16f + 124f;
#endif
            CardParts panel = UiKit.NewCard("MenuPanel", _menu.transform, 30, UiKit.ColCard, UiKit.ColCardBorder, true);
            UiKit.Fixed(panel.Root, new Vector2(1f, 1f), new Vector2(480f, h), new Vector2(-24f, -(26f + 120f + 12f)));

            ButtonParts help = UiKit.NewButton("HelpItem", panel.Root, "Hilfe", 42, UiKit.ColNeutral);
            UiKit.TopSlot(help.Root, 0f, 1f, 16f, 124f, 16f, 16f);
            help.Button.onClick.AddListener(delegate { _menu.SetActive(false); _help.SetActive(true); });

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _speedBtn = UiKit.NewButton("SpeedButton", panel.Root, "Zeit x1", 40, UiKit.ColNeutral);
            UiKit.TopSlot(_speedBtn.Root, 0f, 1f, 16f + 124f + 16f, 124f, 16f, 16f);
            _speedBtn.Button.onClick.AddListener(OnSpeedClicked);
#endif
            _menu.SetActive(false);
        }

        RectTransform NewModal(string name, Transform parent, float height, out GameObject root)
        {
            Image dim = UiKit.NewImage(name, parent, new Color(0f, 0f, 0f, 0.78f));
            UiKit.Stretch(dim.rectTransform, 0f);
            root = dim.gameObject;
            CardParts panel = UiKit.NewCard("Panel", dim.transform, 36, UiKit.ColCard, UiKit.ColGoldDim, true);
            RectTransform rt = panel.Root;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(36f, -height * 0.5f);
            rt.offsetMax = new Vector2(-36f, height * 0.5f);
            return rt;
        }

        Text AddModalTitle(RectTransform panel, string title)
        {
            Text t = UiKit.NewFitText("Title", panel, title, 58, 36, UiKit.ColGold, TextAnchor.MiddleCenter, true);
            UiKit.TopSlot(t.rectTransform, 0f, 1f, 30f, 80f, 32f, 32f);
            Image line = UiKit.NewImage("TitleLine", panel, new Color(0.79f, 0.64f, 0.29f, 0.45f));
            line.raycastTarget = false;
            UiKit.TopSlot(line.rectTransform, 0f, 1f, 118f, 2f, 48f, 48f);
            return t;
        }

        void BuildHelp(RectTransform parent)
        {
            GameObject root;
            RectTransform panel = NewModal("HelpModal", parent, 1240f, out root);
            AddModalTitle(panel, "Hilfe");
            _helpBody = UiKit.NewFitText("Body", panel, "", 38, 24, UiKit.ColText, TextAnchor.UpperLeft, false);
            UiKit.TopSlot(_helpBody.rectTransform, 0f, 1f, 140f, 890f, 44f, 44f);
            ButtonParts ok = UiKit.NewButton("Close", panel, "Schließen", 44, UiKit.ColNeutral);
            UiKit.BottomSlot(ok.Root, 0.1f, 0.9f, 32f, 128f, 0f, 0f);
            ok.Button.onClick.AddListener(delegate { _help.SetActive(false); });
            _help = root;
            _help.SetActive(false);
        }

        void BuildWelcome(RectTransform parent)
        {
            GameObject root;
            RectTransform panel = NewModal("WelcomeModal", parent, 820f, out root);
            _welcomeTitle = AddModalTitle(panel, "Willkommen zurück");
            _welcomeBody = UiKit.NewFitText("Body", panel, "", 46, 28, UiKit.ColText, TextAnchor.UpperLeft, false);
            UiKit.TopSlot(_welcomeBody.rectTransform, 0f, 1f, 150f, 450f, 52f, 52f);
            ButtonParts ok = UiKit.NewButton("Close", panel, "Weiter", 46, UiKit.ColBuy);
            UiKit.BottomSlot(ok.Root, 0.1f, 0.9f, 32f, 132f, 0f, 0f);
            ok.Button.onClick.AddListener(delegate { _welcome.SetActive(false); });
            _welcome = root;
            _welcome.SetActive(false);
        }

        void BuildConfirm(RectTransform parent)
        {
            GameObject root;
            RectTransform panel = NewModal("ConfirmModal", parent, 700f, out root);
            AddModalTitle(panel, "Ära Reset?");
            _confirmBody = UiKit.NewFitText("Body", panel, "", 40, 26, UiKit.ColText, TextAnchor.UpperLeft, false);
            UiKit.TopSlot(_confirmBody.rectTransform, 0f, 1f, 150f, 350f, 52f, 52f);
            ButtonParts cancel = UiKit.NewButton("Cancel", panel, "Abbrechen", 40, UiKit.ColNeutral);
            UiKit.BottomSlot(cancel.Root, 0f, 0.5f, 32f, 128f, 36f, 10f);
            ButtonParts go = UiKit.NewButton("Confirm", panel, "Reset", 42, UiKit.ColPrestige);
            UiKit.BottomSlot(go.Root, 0.5f, 1f, 32f, 128f, 10f, 36f);
            go.Border.color = UiKit.ColGold;
            cancel.Button.onClick.AddListener(delegate { _confirm.SetActive(false); });
            go.Button.onClick.AddListener(delegate { _confirm.SetActive(false); _runner.DoPrestige(); });
            _confirm = root;
            _confirm.SetActive(false);
        }

        // ------------------------------------------------------------ Ereignisse

        void OnMenuClicked()
        {
            _menu.SetActive(!_menu.activeSelf);
        }

        void OnSpeedClicked()
        {
            _runner.CycleSpeed();
        }

        void OnPrestigeClicked()
        {
            _confirmBody.text = GameTexts.PrestigeConfirmBody(_runner.ExpectedPrestigeGain());
            _confirm.SetActive(true);
        }

        // ------------------------------------------------------------ Anzeige

        public void SetSpeedLabel(double factor)
        {
            if (_speedBtn == null) return;
            _speedBtn.Label.text = "Zeit x" + NumberFormat.Whole(factor);
        }

        public void ShowBanner(string text, Color color)
        {
            _bannerText.text = text;
            _bannerCard.Fill.color = Color.Lerp(color, Color.black, 0.15f);
            _bannerCard.Border.color = Color.Lerp(color, Color.white, 0.55f);
            _banner.SetActive(true);
            _bannerUntil = Time.unscaledTime + 3f;
        }

        /// <summary>Rueckmeldung nach einem Kauf: Karte poppt auf, kleine Zahl steigt auf.</summary>
        public void PlayPurchase(RectTransform row, string text, Color color)
        {
            if (row == null || _effectLayer == null) return;
            Fx.Pulse(row);
            Vector3 w = row.position;
            Vector3 local = _effectLayer.InverseTransformPoint(w);
            Fx.Float(_effectLayer, new Vector2(local.x, local.y + 40f), text, color, 56f);
        }

        public void ShowWelcome(WelcomeModel m)
        {
            _welcomeTitle.text = m.Title;
            _welcomeBody.text = m.Body;
            _welcome.SetActive(true);
        }

        /// <summary>Nach einem Neuladen: Mauerfall Zaehler angleichen, ohne Banner.</summary>
        public void ResetTracking(GameState g)
        {
            _lastFalls = g.Falls;
        }

        public void Refresh(GameState g, double partialSeconds)
        {
            HudModel m = ViewModelBuilder.Build(g, partialSeconds);

            _gold.text = m.GoldText;
            _income.text = m.IncomeText;
            _waveText.text = m.WaveText;
            _eraText.text = m.EraText;
            _waveTime.text = m.WaveTimeText;
            UiKit.SetBar(_waveBar, m.WaveFill, UiKit.ColWave);
            _dangerText.text = m.DangerText;
            _dangerText.color = DangerTextColor(m.DangerBand);
            UiKit.SetBar(_dangerBar, m.DangerFill, DangerColor(m.DangerBand));
            _statusCard.Border.color = m.DangerBand == DangerBand.High ? UiKit.ColBad : UiKit.ColCardBorder;
            _wallText.text = m.WallText;
            _fallsText.text = m.FallsText;

            for (int i = 0; i < 5; i++)
            {
                BusinessRowModel b = m.Businesses[i];
                RowParts r = _biz[i];
                r.Name.text = b.Name;
                r.BadgeLetter.text = FirstLetter(b.Name);
                r.Level.text = b.LevelText;
                r.Info.text = b.InfoText;
                UiKit.SetButton(r.Buy, b.BuyText, b.BuyEnabled, UiKit.ColBuy);
                if (b.ManagerOwned)
                {
                    UiKit.SetButtonDone(r.Manager, b.ManagerText);
                }
                else
                {
                    UiKit.SetButton(r.Manager, b.ManagerText, b.ManagerEnabled, UiKit.ColManager);
                }
            }

            for (int k = 0; k < 3; k++)
            {
                DefenseRowModel d = m.Defense[k];
                RowParts r = _def[k];
                r.Name.text = d.Name;
                r.BadgeLetter.text = FirstLetter(d.Name);
                r.Level.text = d.LevelText;
                r.Info.text = d.InfoText;
                UiKit.SetButton(r.Buy, d.BuyText, d.BuyEnabled, UiKit.ColDefense);
            }

            bool hasTip = !string.IsNullOrEmpty(m.HintText);
            if (hasTip) _tipText.text = m.HintText;
            if (_tipBox.activeSelf != hasTip) _tipBox.SetActive(hasTip);

            _sealText.text = m.Prestige.SealText;
            _gainText.text = m.Prestige.GainText;
            _hintText.text = m.Prestige.HintText;
            ApplyPrestigeLayout(m.Prestige.CanReset);
            _gainText.color = m.Prestige.CanReset ? UiKit.ColGold : UiKit.ColGoldDim;
            _hintText.color = m.Prestige.CanReset ? UiKit.ColGoldLight : UiKit.ColMuted;
            if (m.Prestige.CanReset)
            {
                _prestigeBtn.Button.interactable = true;
                _prestigeBtn.Bg.color = UiKit.ColPrestige;
                _prestigeBtn.Border.color = UiKit.ColGold;
                _prestigeBtn.Label.color = Color.white;
            }

            if (g.Falls > _lastFalls)
            {
                ShowBanner(GameTexts.WallFallBanner(g.P.RepCap * 100.0), UiKit.ColBad);
                Fx.Shake(_wallAnchor, 14f, 0.45f);
                Fx.Flash(_effectLayer, UiKit.ColBad, 0.30f, 0.5f);
            }
            _lastFalls = g.Falls;

            if (_helpBody.text.Length == 0)
            {
                _helpBody.text = GameTexts.Help(g.P.WaveInt, g.P.RepCap * 100.0);
            }
        }

        static string FirstLetter(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Substring(0, 1);
        }

        static Color DangerColor(DangerBand band)
        {
            if (band == DangerBand.High) return UiKit.ColBad;
            if (band == DangerBand.Medium) return UiKit.ColWarn;
            return UiKit.ColGood;
        }

        static Color DangerTextColor(DangerBand band)
        {
            if (band == DangerBand.High) return UiKit.ColBadLight;
            if (band == DangerBand.Medium) return UiKit.ColWarn;
            return UiKit.ColGoodLight;
        }

        public void Update()
        {
            if (_banner.activeSelf && Time.unscaledTime >= _bannerUntil)
            {
                _banner.SetActive(false);
            }
            if (_prestigeReady)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
                _prestigeCard.Border.color = Color.Lerp(UiKit.ColGoldDim, UiKit.ColGoldLight, pulse);
            }
            if (Screen.width != _lastW || Screen.height != _lastH || Screen.safeArea != _lastSafe)
            {
                ApplySafeArea();
            }
        }

        void ApplySafeArea()
        {
            _lastW = Screen.width;
            _lastH = Screen.height;
            _lastSafe = Screen.safeArea;
            if (_lastW <= 0 || _lastH <= 0)
            {
                return;
            }
            Vector2 min = _lastSafe.position;
            Vector2 max = _lastSafe.position + _lastSafe.size;
            min.x /= _lastW;
            min.y /= _lastH;
            max.x /= _lastW;
            max.y /= _lastH;
            _safe.anchorMin = min;
            _safe.anchorMax = max;
            _safe.offsetMin = Vector2.zero;
            _safe.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------ Eingabe System

        public static void EnsureEventSystem(Transform parent)
        {
            if (EventSystem.current != null)
            {
                return;
            }
            GameObject go = new GameObject("EventSystem");
            go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();

            // Neues Input System, wenn vorhanden (per Typname, damit keine Assembly Referenz noetig ist).
            System.Type t = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (t != null)
            {
                Component module = go.AddComponent(t);
                System.Reflection.MethodInfo assign = t.GetMethod("AssignDefaultActions");
                if (assign != null)
                {
                    assign.Invoke(module, null);
                }
            }
            else
            {
                go.AddComponent<StandaloneInputModule>();
            }
        }
    }
}
