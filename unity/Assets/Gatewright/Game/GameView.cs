using Gatewright.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gatewright.Game
{
    internal sealed class RowParts
    {
        public Text Name;
        public Text Level;
        public Text Info;
        public ButtonParts Buy;
        public ButtonParts Manager;
    }

    /// <summary>
    /// Baut die gesamte Oberflaeche per Code und zeigt ein HudModel an.
    /// Aendert die Simulation nie selbst, alle Aktionen laufen ueber den GameRunner.
    /// </summary>
    internal sealed class GameView
    {
        const float HeaderH = 230f;
        const float StatusH = 336f;
        const float PrestigeH = 260f;
        const float Gap = 12f;

        readonly GameRunner _runner;

        GameObject _canvasGo;
        RectTransform _safe;
        Rect _lastSafe;
        int _lastW;
        int _lastH;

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
        ButtonParts _speedBtn;
        ButtonParts _menuBtn;
        ButtonParts _prestigeBtn;
        Text _sealText;
        Text _gainText;
        Text _hintText;
        RowParts[] _biz = new RowParts[5];
        RowParts[] _def = new RowParts[3];

        GameObject _banner;
        Image _bannerBg;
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
            Image bg = UiKit.NewImage("Background", canvasRt, UiKit.ColBg);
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
        }

        void BuildHeader(RectTransform parent)
        {
            RectTransform header = UiKit.NewRect("Header", parent);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(0f, -HeaderH);
            header.offsetMax = Vector2.zero;

            Text label = UiKit.NewText("GoldLabel", header, "Gold", 32, UiKit.ColMuted, TextAnchor.MiddleLeft);
            UiKit.TopSlot(label.rectTransform, 0f, 0.62f, 16f, 40f, 32f, 0f);
            _gold = UiKit.NewText("Gold", header, "0", 92, UiKit.ColWarn, TextAnchor.MiddleLeft);
            UiKit.TopSlot(_gold.rectTransform, 0f, 0.62f, 54f, 110f, 32f, 0f);
            _income = UiKit.NewText("Income", header, "+0/s", 42, UiKit.ColText, TextAnchor.MiddleLeft);
            UiKit.TopSlot(_income.rectTransform, 0f, 0.62f, 166f, 52f, 32f, 0f);

            _menuBtn = UiKit.NewButton("MenuButton", header, "Menü", 38, UiKit.ColNeutral);
            UiKit.Fixed(_menuBtn.Bg.rectTransform, new Vector2(1f, 1f), new Vector2(220f, 90f), new Vector2(-24f, -20f));
            _menuBtn.Button.onClick.AddListener(OnMenuClicked);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _speedBtn = UiKit.NewButton("SpeedButton", header, "Zeit x1", 36, UiKit.ColNeutral);
            UiKit.Fixed(_speedBtn.Bg.rectTransform, new Vector2(1f, 1f), new Vector2(220f, 90f), new Vector2(-24f, -120f));
            _speedBtn.Button.onClick.AddListener(OnSpeedClicked);
#endif
        }

        void BuildStatus(RectTransform parent)
        {
            Image card = UiKit.NewImage("Status", parent, UiKit.ColCard);
            RectTransform rt = card.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(24f, -(HeaderH + StatusH));
            rt.offsetMax = new Vector2(-24f, -HeaderH);

            _waveText = UiKit.NewText("Wave", rt, "Welle 1", 46, UiKit.ColText, TextAnchor.MiddleLeft);
            UiKit.TopSlot(_waveText.rectTransform, 0f, 0.5f, 12f, 56f, 24f, 0f);
            _eraText = UiKit.NewText("Era", rt, "Ära 1", 40, UiKit.ColMuted, TextAnchor.MiddleRight);
            UiKit.TopSlot(_eraText.rectTransform, 0.5f, 1f, 12f, 56f, 0f, 24f);

            _waveBar = UiKit.NewBar("WaveBar", rt);
            UiKit.TopSlot(_waveBar.Bg.rectTransform, 0f, 1f, 76f, 28f, 24f, 24f);
            _waveTime = UiKit.NewText("WaveTime", rt, "", 30, UiKit.ColMuted, TextAnchor.MiddleLeft);
            UiKit.TopSlot(_waveTime.rectTransform, 0f, 1f, 110f, 40f, 24f, 24f);

            _dangerText = UiKit.NewText("DangerText", rt, "", 32, UiKit.ColText, TextAnchor.MiddleLeft);
            UiKit.TopSlot(_dangerText.rectTransform, 0f, 1f, 162f, 44f, 24f, 24f);
            _dangerBar = UiKit.NewBar("DangerBar", rt);
            UiKit.TopSlot(_dangerBar.Bg.rectTransform, 0f, 1f, 210f, 28f, 24f, 24f);

            _wallText = UiKit.NewText("Wall", rt, "", 36, UiKit.ColText, TextAnchor.MiddleLeft);
            UiKit.TopSlot(_wallText.rectTransform, 0f, 0.6f, 262f, 56f, 24f, 0f);
            _fallsText = UiKit.NewText("Falls", rt, "", 30, UiKit.ColMuted, TextAnchor.MiddleRight);
            UiKit.TopSlot(_fallsText.rectTransform, 0.6f, 1f, 262f, 56f, 0f, 24f);
        }

        void BuildList(RectTransform parent)
        {
            RectTransform scrollRt = UiKit.NewRect("Scroll", parent);
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(0f, PrestigeH + Gap);
            scrollRt.offsetMax = new Vector2(0f, -(HeaderH + StatusH + Gap));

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
            vlg.padding = new RectOffset(24, 24, 8, 24);
            vlg.spacing = 14f;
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

            AddSectionTitle(content, "Betriebe");
            for (int i = 0; i < 5; i++)
            {
                _biz[i] = BuildRow(content, "Biz" + i, true, UiKit.ColBuy, i, false);
            }
            AddSectionTitle(content, "Verteidigung");
            for (int k = 0; k < 3; k++)
            {
                _def[k] = BuildRow(content, "Def" + k, false, UiKit.ColDefense, k, true);
            }
        }

        void AddSectionTitle(RectTransform content, string title)
        {
            Text t = UiKit.NewText("Title " + title, content, title, 44, UiKit.ColMuted, TextAnchor.LowerLeft);
            LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 76f;
            le.minHeight = 76f;
        }

        RowParts BuildRow(RectTransform content, string name, bool withManager, Color buyColor, int index, bool isDefense)
        {
            Image card = UiKit.NewImage(name, content, UiKit.ColCard);
            LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = withManager ? 216f : 160f;
            le.minHeight = le.preferredHeight;
            RectTransform rt = card.rectTransform;

            RowParts p = new RowParts();
            p.Name = UiKit.NewText("Name", rt, "", 46, UiKit.ColText, TextAnchor.MiddleLeft);
            UiKit.TopSlot(p.Name.rectTransform, 0f, 0.5f, 14f, 60f, 24f, 0f);
            p.Level = UiKit.NewText("Level", rt, "", 34, UiKit.ColWarn, TextAnchor.MiddleLeft);
            UiKit.TopSlot(p.Level.rectTransform, 0f, 0.5f, 78f, 48f, 24f, 0f);
            p.Info = UiKit.NewText("Info", rt, "", 30, UiKit.ColMuted, TextAnchor.UpperLeft);
            UiKit.TopSlot(p.Info.rectTransform, 0f, 0.5f, 128f, 80f, 24f, 0f);

            if (withManager)
            {
                p.Buy = UiKit.NewButton("Buy", rt, "Kaufen", 36, buyColor);
                UiKit.Fixed(p.Buy.Bg.rectTransform, new Vector2(1f, 1f), new Vector2(420f, 92f), new Vector2(-16f, -14f));
                p.Manager = UiKit.NewButton("Manager", rt, "Manager", 34, UiKit.ColManager);
                UiKit.Fixed(p.Manager.Bg.rectTransform, new Vector2(1f, 1f), new Vector2(420f, 92f), new Vector2(-16f, -110f));
                int bi = index;
                p.Buy.Button.onClick.AddListener(delegate { _runner.BuyBusiness(bi); });
                p.Manager.Button.onClick.AddListener(delegate { _runner.BuyManager(bi); });
            }
            else
            {
                p.Buy = UiKit.NewButton("Buy", rt, "Ausbauen", 36, buyColor);
                UiKit.Fixed(p.Buy.Bg.rectTransform, new Vector2(1f, 0.5f), new Vector2(420f, 120f), new Vector2(-16f, 0f));
                int di = index;
                p.Buy.Button.onClick.AddListener(delegate { _runner.BuyDefense(di); });
            }
            return p;
        }

        void BuildPrestige(RectTransform parent)
        {
            Image card = UiKit.NewImage("Prestige", parent, UiKit.ColCard);
            RectTransform rt = card.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(24f, 12f);
            rt.offsetMax = new Vector2(-24f, PrestigeH);

            _sealText = UiKit.NewText("Seals", rt, "", 44, UiKit.ColText, TextAnchor.MiddleLeft);
            UiKit.TopSlot(_sealText.rectTransform, 0f, 0.62f, 12f, 56f, 24f, 0f);
            _gainText = UiKit.NewText("Gain", rt, "", 32, UiKit.ColWarn, TextAnchor.MiddleLeft);
            UiKit.TopSlot(_gainText.rectTransform, 0f, 0.62f, 70f, 44f, 24f, 0f);
            _hintText = UiKit.NewText("Hint", rt, "", 28, UiKit.ColMuted, TextAnchor.UpperLeft);
            UiKit.TopSlot(_hintText.rectTransform, 0f, 0.62f, 118f, 120f, 24f, 0f);

            _prestigeBtn = UiKit.NewButton("PrestigeButton", rt, "Ära Reset", 38, UiKit.ColPrestige);
            UiKit.Fixed(_prestigeBtn.Bg.rectTransform, new Vector2(1f, 0.5f), new Vector2(320f, 120f), new Vector2(-16f, 0f));
            _prestigeBtn.Button.onClick.AddListener(OnPrestigeClicked);
        }

        void BuildBanner(RectTransform parent)
        {
            _bannerBg = UiKit.NewImage("Banner", parent, UiKit.ColBad);
            RectTransform rt = _bannerBg.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(24f, -(HeaderH + 190f));
            rt.offsetMax = new Vector2(-24f, -(HeaderH + 40f));
            _bannerText = UiKit.NewText("Text", rt, "", 36, Color.white, TextAnchor.MiddleCenter);
            UiKit.Stretch(_bannerText.rectTransform, 12f);
            _banner = rt.gameObject;
            _banner.SetActive(false);
        }

        void BuildMenu(RectTransform parent)
        {
            // Unsichtbarer Vollbild Knopf faengt Klicks ausserhalb ab und schliesst das Menue.
            ButtonParts blocker = UiKit.NewButton("MenuBlocker", parent, "", 20, new Color(0f, 0f, 0f, 0.35f));
            blocker.Button.transition = Selectable.Transition.None;
            UiKit.Stretch(blocker.Bg.rectTransform, 0f);
            blocker.Button.onClick.AddListener(delegate { _menu.SetActive(false); });
            _menu = blocker.Bg.gameObject;

            Image panel = UiKit.NewImage("MenuPanel", _menu.transform, UiKit.ColCard);
            UiKit.Fixed(panel.rectTransform, new Vector2(1f, 1f), new Vector2(420f, 130f), new Vector2(-24f, -120f));
            ButtonParts help = UiKit.NewButton("HelpItem", panel.transform, "Hilfe", 40, UiKit.ColNeutral);
            UiKit.Stretch(help.Bg.rectTransform, 16f);
            help.Button.onClick.AddListener(delegate { _menu.SetActive(false); _help.SetActive(true); });
            _menu.SetActive(false);
        }

        RectTransform NewModal(string name, Transform parent, float width, float height, out GameObject root)
        {
            Image dim = UiKit.NewImage(name, parent, new Color(0f, 0f, 0f, 0.75f));
            UiKit.Stretch(dim.rectTransform, 0f);
            root = dim.gameObject;
            Image panel = UiKit.NewImage("Panel", dim.transform, UiKit.ColCard);
            UiKit.Fixed(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(width, height), Vector2.zero);
            return panel.rectTransform;
        }

        void BuildHelp(RectTransform parent)
        {
            GameObject root;
            RectTransform panel = NewModal("HelpModal", parent, 940f, 1180f, out root);
            Text title = UiKit.NewText("Title", panel, "Hilfe", 56, UiKit.ColText, TextAnchor.MiddleCenter);
            UiKit.TopSlot(title.rectTransform, 0f, 1f, 24f, 80f, 32f, 32f);
            _helpBody = UiKit.NewText("Body", panel, "", 36, UiKit.ColText, TextAnchor.UpperLeft);
            UiKit.TopSlot(_helpBody.rectTransform, 0f, 1f, 120f, 880f, 40f, 40f);
            ButtonParts ok = UiKit.NewButton("Close", panel, "Schließen", 40, UiKit.ColNeutral);
            UiKit.Fixed(ok.Bg.rectTransform, new Vector2(0.5f, 0f), new Vector2(520f, 110f), new Vector2(0f, 32f));
            ok.Button.onClick.AddListener(delegate { _help.SetActive(false); });
            _help = root;
            _help.SetActive(false);
        }

        void BuildWelcome(RectTransform parent)
        {
            GameObject root;
            RectTransform panel = NewModal("WelcomeModal", parent, 940f, 820f, out root);
            _welcomeTitle = UiKit.NewText("Title", panel, "Willkommen zurück", 56, UiKit.ColText, TextAnchor.MiddleCenter);
            UiKit.TopSlot(_welcomeTitle.rectTransform, 0f, 1f, 24f, 80f, 32f, 32f);
            _welcomeBody = UiKit.NewText("Body", panel, "", 40, UiKit.ColText, TextAnchor.UpperLeft);
            UiKit.TopSlot(_welcomeBody.rectTransform, 0f, 1f, 130f, 500f, 48f, 48f);
            ButtonParts ok = UiKit.NewButton("Close", panel, "Weiter", 42, UiKit.ColBuy);
            UiKit.Fixed(ok.Bg.rectTransform, new Vector2(0.5f, 0f), new Vector2(520f, 120f), new Vector2(0f, 32f));
            ok.Button.onClick.AddListener(delegate { _welcome.SetActive(false); });
            _welcome = root;
            _welcome.SetActive(false);
        }

        void BuildConfirm(RectTransform parent)
        {
            GameObject root;
            RectTransform panel = NewModal("ConfirmModal", parent, 940f, 720f, out root);
            Text title = UiKit.NewText("Title", panel, "Ära Reset?", 56, UiKit.ColText, TextAnchor.MiddleCenter);
            UiKit.TopSlot(title.rectTransform, 0f, 1f, 24f, 80f, 32f, 32f);
            _confirmBody = UiKit.NewText("Body", panel, "", 38, UiKit.ColText, TextAnchor.UpperLeft);
            UiKit.TopSlot(_confirmBody.rectTransform, 0f, 1f, 130f, 380f, 48f, 48f);
            ButtonParts cancel = UiKit.NewButton("Cancel", panel, "Abbrechen", 40, UiKit.ColNeutral);
            UiKit.Fixed(cancel.Bg.rectTransform, new Vector2(0f, 0f), new Vector2(400f, 120f), new Vector2(40f, 32f));
            ButtonParts go = UiKit.NewButton("Confirm", panel, "Reset", 40, UiKit.ColPrestige);
            UiKit.Fixed(go.Bg.rectTransform, new Vector2(1f, 0f), new Vector2(400f, 120f), new Vector2(-40f, 32f));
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
            _bannerBg.color = color;
            _banner.SetActive(true);
            _bannerUntil = Time.unscaledTime + 3f;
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
            UiKit.SetBar(_dangerBar, m.DangerFill, DangerColor(m.DangerBand));
            _wallText.text = m.WallText;
            _fallsText.text = m.FallsText;

            for (int i = 0; i < 5; i++)
            {
                BusinessRowModel b = m.Businesses[i];
                RowParts r = _biz[i];
                r.Name.text = b.Name;
                r.Level.text = b.LevelText;
                r.Info.text = b.InfoText;
                UiKit.SetButton(r.Buy, b.BuyText, b.BuyEnabled, UiKit.ColBuy);
                if (b.ManagerOwned)
                {
                    r.Manager.Label.text = b.ManagerText;
                    r.Manager.Button.interactable = false;
                    r.Manager.Bg.color = UiKit.ColDisabled;
                    r.Manager.Label.color = UiKit.ColGood;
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
                r.Level.text = d.LevelText;
                r.Info.text = d.InfoText;
                UiKit.SetButton(r.Buy, d.BuyText, d.BuyEnabled, UiKit.ColDefense);
            }

            _sealText.text = m.Prestige.SealText;
            _gainText.text = m.Prestige.GainText;
            _hintText.text = m.Prestige.HintText;
            _prestigeBtn.Bg.gameObject.SetActive(m.Prestige.CanReset);

            if (g.Falls > _lastFalls)
            {
                ShowBanner(GameTexts.WallFallBanner(g.P.RepCap * 100.0), UiKit.ColBad);
            }
            _lastFalls = g.Falls;

            if (_helpBody.text.Length == 0)
            {
                _helpBody.text = GameTexts.Help(g.P.WaveInt, g.P.RepCap * 100.0);
            }
        }

        static Color DangerColor(DangerBand band)
        {
            if (band == DangerBand.High) return UiKit.ColBad;
            if (band == DangerBand.Medium) return UiKit.ColWarn;
            return UiKit.ColGood;
        }

        public void Update()
        {
            if (_banner.activeSelf && Time.unscaledTime >= _bannerUntil)
            {
                _banner.SetActive(false);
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
