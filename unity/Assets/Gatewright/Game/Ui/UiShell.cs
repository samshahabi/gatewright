using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gatewright.Game
{
    /// <summary>Was die Oberflaeche vom Spiel braucht. Der UiHost verbindet das mit dem GameRunner.</summary>
    public interface IUiGameSource
    {
        Gatewright.Core.GameState State { get; }
        double PartialSeconds { get; }
        void BuyBusiness(int index);
        void BuyManager(int index);
        void BuyDefense(int kind);
        int ExpectedPrestigeGain();
        /// <summary>Ära Reset. Gewinn an Siegeln, oder minus 1 wenn kein Reset erfolgt ist. Zeigt kein eigenes Banner.</summary>
        int DoPrestige();
    }

    /// <summary>
    /// Baut die neue Oberflaeche per Code (uGUI) und aktualisiert sie. Layout kommt aus UiLayoutCalc (reine Logik),
    /// Farben aus UiPalette, Texte aus GameTexts, Grafiken optional aus UiArt.
    /// </summary>
    internal sealed partial class UiShell
    {
        sealed class RowView
        {
            public RectTransform Root;
            public Image Bg;
            public Button Open;
            public Image IconFrame;
            public Image IconArt;
            public Text IconLetter;
            public Text Name;
            public Text Level;
            public UiSkinButton Buy;
        }

        sealed class CardView
        {
            public RectTransform Root;
            public Text Heading;
            public Text Level;
            public Text IncomeLabel;
            public Text Income;
        }

        sealed class WallRowView
        {
            public RectTransform Root;
            public Text Name;
            public Text Level;
            public Text Effect;
            public Text DangerAfter;
            public UiSkinButton Buy;
        }

        sealed class ShopCardView
        {
            public RectTransform Root;
            public Text Title;
            public Text Body;
            public Text Status;
            public UiSkinButton Button;
        }

        /// <summary>Balken aus Spur und Fuellung. Die Breite der Fuellung setzt Refresh.</summary>
        sealed class BarView
        {
            public RectTransform Track;
            public Image Fill;
            public float W, H;
        }

        readonly IUiGameSource source;
        readonly UiArt art;

        GameObject canvasGo;
        RectTransform root;

        // Obere Leiste
        RectTransform topBar, topContent, coin;
        Image topBarBg, coinImg;
        Text goldText, incomeText, waveText;
        RectTransform gearSlot; // Platz fuer das Zahnrad, gefuellt von UiSettings

        // Panel mit Zeilen
        RectTransform panel, viewport, content;
        Image panelBg;
        ScrollRect scroll;
        readonly List<RowView> rows = new List<RowView>();

        // Tabs
        RectTransform tabBar;
        Image tabBarBg;
        readonly List<RectTransform> tabRoots = new List<RectTransform>();
        readonly List<Image> tabBgs = new List<Image>();
        readonly List<Image> tabMarks = new List<Image>();
        readonly List<Text> tabLabels = new List<Text>();
        readonly List<Image> tabIcons = new List<Image>();

        // Seiten
        RectTransform pageWall, pageEra, pageShop;
        Text eraTitle, eraSealLabel, eraSealValue, eraGain, eraHint, eraKeepTitle, eraKeepBody, eraResetTitle, eraResetBody;
        RectTransform eraSealCard, eraKeepCard, eraResetCard;
        UiSkinButton eraButton;

        // Mauer Seite
        Text wallTitle, wallHpLabel, wallHpValue, wallDangerLabel, wallDangerValue, wallLoad, wallWave, wallFalls, wallRetreat;
        RectTransform wallHpCard, wallDangerCard;
        BarView wallHpBar, wallDangerBar;
        readonly List<WallRowView> wallRows = new List<WallRowView>();

        // Shop Seite
        Text shopTitle, shopNotice, shopRules;
        readonly List<ShopCardView> shopCards = new List<ShopCardView>();

        // Bottom Sheet
        RectTransform sheetRt;
        Image sheetBg, scrim;
        RectTransform scrimRt;
        Text sheetTitle;
        CardView cardNow, cardNext;
        Text arrowText;
        UiSkinButton sheetUpgrade, sheetManager;
        RectTransform sheetHandle, sheetClose;
        Image handleImg;
        Image[] closeBars = new Image[2];

        // Bestaetigung Aera
        GameObject confirmGo;
        Text confirmTitle, confirmBody;
        UiSkinButton confirmCancel, confirmGoBtn;
        RectTransform confirmCard;

        // Ära Reset Ablauf (Dialog und Uebergang, eigene Datei UiEraResetFlow.cs)
        UiEraResetFlow eraFlow;

        readonly UiTabsModel tabs = new UiTabsModel();
        readonly SheetState sheet = new SheetState();
        readonly SmoothValue goldSmooth = new SmoothValue();
        readonly SmoothValue incomeSmooth = new SmoothValue();
        UiLayoutResult layout;
        BuildingId sheetBuilding;
        string lastGoldText = "", lastIncomeText = "";

        float lastW, lastH;
        Rect lastSafe;
        bool built;

        public UiShell(IUiGameSource source, UiArt art)
        {
            this.source = source;
            this.art = art;
        }

        public bool SheetOpen { get { return sheet.WantsOpen; } }
        public UiTab ActiveTab { get { return tabs.Active; } }

        /// <summary>Fuer Fenster ueber der Oberflaeche (UiWelcome, UiSettings).</summary>
        public RectTransform Root { get { return root; } }
        public RectTransform GearSlot { get { return gearSlot; } }
        public UiLayoutResult Layout { get { return layout; } }
        /// <summary>Aera Reset Dialog oder Uebergangskarte aktiv.</summary>
        internal bool EraFlowBusy { get { return eraFlow != null && eraFlow.Busy; } }

        // ------------------------------------------------------------------ Onboarding (nur lesen)

        /// <summary>
        /// Was gerade sichtbar ist, für UiOnboarding. Blockiert, solange die alte Ära Bestätigung, der Ära Reset Ablauf
        /// (Dialog oder Übergangskarte), das Willkommen Fenster oder die Einstellungen offen sind (OnboardingBlockers).
        /// </summary>
        internal OnboardingUiState OnboardingState(bool welcomeOpen, bool settingsOpen)
        {
            OnboardingUiState s = new OnboardingUiState(tabs.Active, built && sheet.WantsOpen, (int)sheetBuilding);
            s.Blocked = OnboardingBlockers.IsBlocked(confirmGo != null && confirmGo.activeSelf, eraFlow != null && eraFlow.Busy,
                welcomeOpen, settingsOpen);
            return s;
        }

        /// <summary>Rechteck eines Onboarding Ziels in Canvas Einheiten. false, wenn nicht sichtbar.</summary>
        internal bool TryGetHintRect(HintTarget t, out UiRect r)
        {
            r = new UiRect(0f, 0f, 0f, 0f);
            if (!built || layout == null) return false;
            return OnboardingLayout.TargetRect(layout, t, content.anchoredPosition.y, sheet.OffsetDown(layout.Sheet.H), out r);
        }

        // ------------------------------------------------------------------ Aufbau

        public void Build(Transform parent)
        {
            canvasGo = new GameObject("GatewrightUiCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(parent, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CanvasMath.RefWidth, CanvasMath.RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = CanvasMath.Match;
            canvasGo.AddComponent<GraphicRaycaster>();
            root = canvasGo.GetComponent<RectTransform>();

            EnsureEventSystem(parent);

            BuildTopBar();
            BuildPanel();
            BuildPages();
            BuildTabBar();
            BuildSheet();
            BuildConfirm();
            eraFlow = new UiEraResetFlow(source, art);
            eraFlow.Build(root);

            built = true;
            ApplyLayout(true);
            SelectTab(UiTab.Dorf);
            sheetRt.gameObject.SetActive(false);
            scrimRt.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            if (canvasGo != null) UnityEngine.Object.Destroy(canvasGo);
            canvasGo = null;
            built = false;
        }

        static void EnsureEventSystem(Transform parent)
        {
            if (EventSystem.current != null) return;
            GameObject go = new GameObject("EventSystem");
            go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();
            Type t = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (t != null)
            {
                Component module = go.AddComponent(t);
                System.Reflection.MethodInfo assign = t.GetMethod("AssignDefaultActions");
                if (assign != null) assign.Invoke(module, null);
            }
            else
            {
                go.AddComponent<StandaloneInputModule>();
            }
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        static Image NewImage(string name, Transform parent)
        {
            RectTransform rt = NewRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Links oben verankert, Position und Groesse in Canvas Einheiten.</summary>
        static void Place(RectTransform rt, UiRect r)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(r.X, -r.Y);
            rt.sizeDelta = new Vector2(r.W, r.H);
        }

        void BuildTopBar()
        {
            topBar = NewRect("TopBar", root);
            topBarBg = topBar.gameObject.AddComponent<Image>();
            topBarBg.raycastTarget = false; // Beruehrungen gehen an die Szene durch
            UiSprites.Apply(topBarBg, art != null ? art.topBar : null, 1, UiPalette.TopBarFill);

            topContent = NewRect("Content", topBar);
            coinImg = NewImage("Coin", topContent);
            coinImg.sprite = UiSprites.Placeholder(30);
            coinImg.type = Image.Type.Sliced;
            coinImg.color = UiSprites.ToColor(UiPalette.Gold);
            coin = coinImg.rectTransform;

            goldText = UiText.Make("Gold", topContent, "0", 64, UiPalette.Gold, TextAnchor.MiddleLeft, true, true);
            incomeText = UiText.Make("Income", topContent, "+0/s", 40, UiPalette.Muted, TextAnchor.MiddleCenter, false, true);
            waveText = UiText.Make("Wave", topContent, "", 44, UiPalette.Text, TextAnchor.MiddleRight, true, true);
            gearSlot = NewRect("GearSlot", topContent);
        }

        void BuildPanel()
        {
            panel = NewRect("WoodPanel", root);
            panelBg = panel.gameObject.AddComponent<Image>();
            panelBg.raycastTarget = true; // schluckt Beruehrungen, die Szene dahinter reagiert nicht
            UiSprites.Apply(panelBg, art != null ? art.woodPanel : null, 36, UiPalette.Wood);

            viewport = NewRect("Viewport", panel);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 1f);

            scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            for (int i = 0; i < BuildingIds.Count; i++)
            {
                rows.Add(BuildRow(i));
            }
            scroll.vertical = UiLayoutCalc.NeedsScroll(BuildingIds.Count);
        }

        RowView BuildRow(int index)
        {
            RowView r = new RowView();
            r.Root = NewRect("Row" + index, content);
            r.Bg = r.Root.gameObject.AddComponent<Image>();
            r.Bg.raycastTarget = true;
            UiSprites.Apply(r.Bg, art != null ? art.row : null, 28, UiPalette.WoodLight);
            r.Open = r.Root.gameObject.AddComponent<Button>();
            r.Open.transition = Selectable.Transition.None;
            r.Open.targetGraphic = r.Bg;
            int captured = index;
            r.Open.onClick.AddListener(delegate { OpenBuildingSheet((BuildingId)captured); });

            r.IconFrame = NewImage("IconSlot", r.Root);
            UiSprites.Apply(r.IconFrame, art != null ? art.iconFrame : null, 24, UiPalette.WoodDark);
            r.IconLetter = UiText.Make("Letter", r.IconFrame.transform, GameTexts.BusinessNames[index].Substring(0, 1), 64, UiPalette.Muted, TextAnchor.MiddleCenter, true, false);
            Stretch(r.IconLetter.rectTransform);
            r.IconArt = NewImage("Icon", r.IconFrame.transform);
            Stretch(r.IconArt.rectTransform);
            Sprite icon = art != null ? art.BuildingIcon(index) : null;
            r.IconArt.sprite = icon;
            r.IconArt.preserveAspect = true;
            r.IconArt.enabled = icon != null;
            r.IconLetter.enabled = icon == null;

            r.Name = UiText.Make("Name", r.Root, "", 46, UiPalette.Text, TextAnchor.LowerLeft, true, true);
            r.Level = UiText.Make("Level", r.Root, "", 32, UiPalette.Muted, TextAnchor.UpperLeft, false, true);
            r.Buy = new UiSkinButton("Buy", r.Root, art, UiButtonKind.Buy, UiButtonText.Stacked, 28, 44, 28);
            r.Buy.Button.onClick.AddListener(delegate { if (source != null) source.BuyBusiness(captured); });
            return r;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        void BuildTabBar()
        {
            tabBar = NewRect("TabBar", root);
            tabBarBg = tabBar.gameObject.AddComponent<Image>();
            tabBarBg.raycastTarget = true;
            // Die Tab Leisten Grafik hat vier Faecher fest eingemalt und verzerrt beim Strecken ueber die
            // ganze Breite samt unterem Rand. Bis es einzelne Tab Sprites gibt, ruhiger Holzton.
            UiSprites.Apply(tabBarBg, null, 1, UiPalette.WoodDark);

            for (int i = 0; i < UiTabsModel.Count; i++)
            {
                RectTransform rt = NewRect("Tab" + i, tabBar);
                Image bg = rt.gameObject.AddComponent<Image>();
                bg.raycastTarget = true;
                Button b = rt.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.targetGraphic = bg;
                int captured = i;
                b.onClick.AddListener(delegate { SelectTab(UiTabsModel.FromIndex(captured)); });

                Image mark = NewImage("Mark", rt);
                mark.color = UiSprites.ToColor(UiPalette.Gold);

                Sprite iconSprite = art != null ? art.TabIcon(i) : null;
                Image icon = NewImage("Icon", rt);
                icon.sprite = iconSprite;
                icon.preserveAspect = true;
                icon.enabled = iconSprite != null;

                Text label = UiText.Make("Label", rt, GameTexts.TabLabel(i), 36, UiPalette.Muted, TextAnchor.MiddleCenter, true, true);

                tabRoots.Add(rt);
                tabBgs.Add(bg);
                tabMarks.Add(mark);
                tabLabels.Add(label);
                tabIcons.Add(icon);
            }
        }

        void BuildPages()
        {
            BuildWallPage();
            BuildShopPage();

            pageEra = NewRect("PageAera", root);
            Image bg = pageEra.gameObject.AddComponent<Image>();
            bg.raycastTarget = true;
            UiSprites.Apply(bg, art != null ? art.page : null, 1, UiPalette.Wood);

            eraTitle = UiText.Make("Title", pageEra, GameTexts.EraPageTitle, 72, UiPalette.Gold, TextAnchor.MiddleLeft, true, true);

            eraSealCard = BuildCard("SealCard", pageEra);
            eraSealLabel = UiText.Make("Label", eraSealCard, GameTexts.EraSealLabel, 34, UiPalette.Muted, TextAnchor.UpperLeft, false, true);
            eraSealValue = UiText.Make("Value", eraSealCard, "0", 110, UiPalette.Gold, TextAnchor.MiddleLeft, true, true);
            eraGain = UiText.Make("Gain", eraSealCard, "", 34, UiPalette.Text, TextAnchor.LowerLeft, false, true);

            eraButton = new UiSkinButton("EraButton", pageEra, art, UiButtonKind.Gold, UiButtonText.Single, 56, 56, 32);
            eraButton.Button.onClick.AddListener(OnEraButtonClicked);

            eraHint = UiText.Make("Hint", pageEra, "", 34, UiPalette.Muted, TextAnchor.UpperLeft, false, true);

            eraKeepCard = BuildCard("KeepCard", pageEra);
            eraKeepTitle = UiText.Make("Title", eraKeepCard, GameTexts.EraKeepTitle, 40, UiPalette.Gold, TextAnchor.UpperLeft, true, true);
            eraKeepBody = UiText.Make("Body", eraKeepCard, GameTexts.EraKeepBody, 36, UiPalette.Text, TextAnchor.MiddleLeft, false, true);

            eraResetCard = BuildCard("ResetCard", pageEra);
            eraResetTitle = UiText.Make("Title", eraResetCard, GameTexts.EraResetTitle, 40, UiPalette.Gold, TextAnchor.UpperLeft, true, true);
            eraResetBody = UiText.Make("Body", eraResetCard, GameTexts.EraResetBody, 36, UiPalette.Text, TextAnchor.MiddleLeft, false, true);
        }

        RectTransform BuildPageRoot(string name)
        {
            RectTransform rt = NewRect(name, root);
            Image bg = rt.gameObject.AddComponent<Image>();
            bg.raycastTarget = true;
            UiSprites.Apply(bg, art != null ? art.page : null, 1, UiPalette.Wood);
            return rt;
        }

        BarView BuildBar(string name, Transform parent)
        {
            BarView b = new BarView();
            Image track = NewImage(name, parent);
            track.sprite = UiSprites.Placeholder(12);
            track.type = Image.Type.Sliced;
            track.color = UiSprites.ToColor(UiPalette.BarTrack);
            b.Track = track.rectTransform;
            b.Fill = NewImage("Fill", b.Track);
            b.Fill.sprite = UiSprites.Placeholder(12);
            b.Fill.type = Image.Type.Sliced;
            b.Fill.color = UiSprites.ToColor(UiPalette.Gold);
            return b;
        }

        static void PlaceBar(BarView b, UiRect r)
        {
            Place(b.Track, r);
            b.W = r.W;
            b.H = r.H;
        }

        static void SetBar(BarView b, float fill, Rgba color)
        {
            float f = fill < 0f ? 0f : (fill > 1f ? 1f : fill);
            Place(b.Fill.rectTransform, new UiRect(0f, 0f, b.W * f, b.H));
            b.Fill.enabled = f > 0f;
            b.Fill.color = UiSprites.ToColor(color); // Graphic.color setzt nur bei Aenderung neu
        }

        void BuildWallPage()
        {
            pageWall = BuildPageRoot("PageMauer");
            wallTitle = UiText.Make("Title", pageWall, GameTexts.WallPageTitle, 72, UiPalette.Gold, TextAnchor.MiddleLeft, true, true);

            wallHpCard = BuildCard("HpCard", pageWall);
            wallHpLabel = UiText.Make("Label", wallHpCard, GameTexts.WallHpLabel, 34, UiPalette.Muted, TextAnchor.UpperLeft, false, true);
            wallHpValue = UiText.Make("Value", wallHpCard, "", 56, UiPalette.Text, TextAnchor.MiddleLeft, true, true);
            wallHpBar = BuildBar("HpBar", wallHpCard);

            wallDangerCard = BuildCard("DangerCard", pageWall);
            wallDangerLabel = UiText.Make("Label", wallDangerCard, GameTexts.WallDangerLabel, 34, UiPalette.Muted, TextAnchor.UpperLeft, false, true);
            wallWave = UiText.Make("Wave", wallDangerCard, "", 34, UiPalette.Muted, TextAnchor.UpperRight, true, true);
            wallDangerValue = UiText.Make("Value", wallDangerCard, "", 56, UiPalette.Text, TextAnchor.MiddleLeft, true, true);
            wallDangerBar = BuildBar("DangerBar", wallDangerCard);
            wallLoad = UiText.Make("Load", wallDangerCard, "", 34, UiPalette.Text, TextAnchor.MiddleLeft, true, true);
            wallFalls = UiText.Make("Falls", wallDangerCard, "", 34, UiPalette.Text, TextAnchor.MiddleLeft, false, true);
            wallRetreat = UiText.Make("Retreat", wallDangerCard, "", 32, UiPalette.Muted, TextAnchor.MiddleLeft, false, true);

            for (int i = 0; i < WallPageModel.RowCount; i++)
            {
                WallRowView r = new WallRowView();
                r.Root = BuildCard("Defense" + i, pageWall);
                r.Name = UiText.Make("Name", r.Root, GameTexts.DefenseNames[i], 46, UiPalette.Text, TextAnchor.MiddleLeft, true, true);
                r.Level = UiText.Make("Level", r.Root, "", 32, UiPalette.Muted, TextAnchor.MiddleRight, false, true);
                r.Effect = UiText.Make("Effect", r.Root, "", 32, UiPalette.Text, TextAnchor.MiddleLeft, false, true);
                r.DangerAfter = UiText.Make("DangerAfter", r.Root, "", 30, UiPalette.Muted, TextAnchor.MiddleLeft, false, true);
                r.Buy = new UiSkinButton("Buy", r.Root, art, UiButtonKind.Buy, UiButtonText.Stacked, 28, 44, 28);
                int captured = i;
                r.Buy.Button.onClick.AddListener(delegate { if (source != null) source.BuyDefense(captured); });
                wallRows.Add(r);
            }
        }

        void BuildShopPage()
        {
            ShopPageModel m = ShopPageModel.Create();
            pageShop = BuildPageRoot("PageShop");
            shopTitle = UiText.Make("Title", pageShop, m.Title, 72, UiPalette.Gold, TextAnchor.MiddleLeft, true, true);
            shopNotice = UiText.Make("Notice", pageShop, m.NoticeText, 36, UiPalette.Muted, TextAnchor.MiddleLeft, false, true);
            int n = Math.Min(m.Entries.Length, UiLayoutCalc.ShopMaxEntries);
            for (int i = 0; i < n; i++)
            {
                ShopEntry e = m.Entries[i];
                ShopCardView c = new ShopCardView();
                c.Root = BuildCard("Entry" + i, pageShop);
                c.Title = UiText.Make("Title", c.Root, e.Title, 46, UiPalette.Text, TextAnchor.MiddleLeft, true, true);
                c.Body = UiText.Make("Body", c.Root, e.Body, 32, UiPalette.Muted, TextAnchor.MiddleLeft, false, true);
                c.Status = UiText.Make("Status", c.Root, e.StatusText, 32, UiPalette.Muted, TextAnchor.MiddleLeft, false, true);
                // Platzhalter: kein Listener, kein Kauf, keine Werbung.
                c.Button = new UiSkinButton("Button", c.Root, art, UiButtonKind.Neutral, UiButtonText.Single, 40, 40, 28);
                c.Button.SetContent(e.ButtonText, "");
                c.Button.SetEnabled(e.ButtonEnabled);
                shopCards.Add(c);
            }
            shopRules = UiText.Make("Rules", pageShop, m.RulesText, 32, UiPalette.Muted, TextAnchor.UpperLeft, false, true);
        }

        RectTransform BuildCard(string name, Transform parent)
        {
            RectTransform rt = NewRect(name, parent);
            Image bg = rt.gameObject.AddComponent<Image>();
            bg.raycastTarget = false;
            UiSprites.Apply(bg, art != null ? art.card : null, 28, UiPalette.WoodLight);
            return rt;
        }

        void BuildSheet()
        {
            scrimRt = NewRect("Scrim", root);
            scrim = scrimRt.gameObject.AddComponent<Image>();
            scrim.color = UiSprites.ToColor(new Rgba(0f, 0f, 0f, 1f).WithAlpha(0f));
            scrim.raycastTarget = true;
            Button scrimButton = scrimRt.gameObject.AddComponent<Button>();
            scrimButton.transition = Selectable.Transition.None;
            scrimButton.targetGraphic = scrim;
            scrimButton.onClick.AddListener(CloseSheet);

            sheetRt = NewRect("BuildingSheet", root);
            sheetBg = sheetRt.gameObject.AddComponent<Image>();
            sheetBg.raycastTarget = true;
            UiSprites.Apply(sheetBg, art != null ? art.sheet : null, 40, UiPalette.Wood);

            handleImg = NewImage("Handle", sheetRt);
            handleImg.sprite = UiSprites.Placeholder(5);
            handleImg.type = Image.Type.Sliced;
            handleImg.color = UiSprites.ToColor(UiPalette.WoodEdge);
            sheetHandle = handleImg.rectTransform;

            sheetTitle = UiText.Make("Title", sheetRt, "", 64, UiPalette.Gold, TextAnchor.MiddleLeft, true, true);

            RectTransform closeRt = NewRect("Close", sheetRt);
            Image closeBg = closeRt.gameObject.AddComponent<Image>();
            closeBg.raycastTarget = true;
            closeBg.sprite = UiSprites.Placeholder(30);
            closeBg.type = Image.Type.Sliced;
            closeBg.color = UiSprites.ToColor(UiPalette.WoodLight);
            Button closeBtn = closeRt.gameObject.AddComponent<Button>();
            closeBtn.transition = Selectable.Transition.None;
            closeBtn.targetGraphic = closeBg;
            closeBtn.onClick.AddListener(CloseSheet);
            UiPressable closePress = closeRt.gameObject.AddComponent<UiPressable>();
            closePress.Init(closeRt);
            sheetClose = closeRt;
            for (int i = 0; i < 2; i++)
            {
                Image bar = NewImage("Bar" + i, closeRt);
                bar.color = UiSprites.ToColor(UiPalette.Text);
                RectTransform br = bar.rectTransform;
                br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
                br.pivot = new Vector2(0.5f, 0.5f);
                br.anchoredPosition = Vector2.zero;
                br.sizeDelta = new Vector2(48f, 7f);
                br.localEulerAngles = new Vector3(0f, 0f, i == 0 ? 45f : -45f);
                closeBars[i] = bar;
            }

            cardNow = BuildSheetCard("CardNow", GameTexts.SheetCurrent, UiPalette.Text);
            cardNext = BuildSheetCard("CardNext", GameTexts.SheetNext, UiPalette.Gold);
            arrowText = UiText.Make("Arrow", sheetRt, ">", 72, UiPalette.Muted, TextAnchor.MiddleCenter, true, false);

            sheetUpgrade = new UiSkinButton("Upgrade", sheetRt, art, UiButtonKind.Buy, UiButtonText.Inline, 48, 52, 32);
            sheetUpgrade.Button.onClick.AddListener(delegate { if (source != null) source.BuyBusiness((int)sheetBuilding); });
            sheetManager = new UiSkinButton("Manager", sheetRt, art, UiButtonKind.Buy, UiButtonText.Inline, 48, 52, 32);
            sheetManager.Button.onClick.AddListener(delegate { if (source != null) source.BuyManager((int)sheetBuilding); });
        }

        CardView BuildSheetCard(string name, string heading, Rgba incomeColor)
        {
            CardView c = new CardView();
            c.Root = BuildCard(name, sheetRt);
            c.Heading = UiText.Make("Heading", c.Root, heading, 32, UiPalette.Muted, TextAnchor.UpperLeft, false, true);
            c.Level = UiText.Make("Level", c.Root, "", 52, UiPalette.Text, TextAnchor.MiddleLeft, true, true);
            c.IncomeLabel = UiText.Make("IncomeLabel", c.Root, GameTexts.SheetIncome, 30, UiPalette.Muted, TextAnchor.LowerLeft, false, true);
            c.Income = UiText.Make("Income", c.Root, "", 56, incomeColor, TextAnchor.LowerRight, true, true);
            return c;
        }

        void BuildConfirm()
        {
            confirmGo = new GameObject("Confirm", typeof(RectTransform));
            RectTransform rt = confirmGo.GetComponent<RectTransform>();
            rt.SetParent(root, false);
            Stretch(rt);
            Image dim = confirmGo.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);
            dim.raycastTarget = true;

            confirmCard = BuildCard("Card", rt);
            confirmTitle = UiText.Make("Title", confirmCard, "", 60, UiPalette.Gold, TextAnchor.UpperCenter, true, true);
            confirmBody = UiText.Make("Body", confirmCard, "", 38, UiPalette.Text, TextAnchor.UpperCenter, false, true);
            confirmCancel = new UiSkinButton("Cancel", confirmCard, art, UiButtonKind.Neutral, UiButtonText.Single, 44, 44, 28);
            confirmCancel.SetContent(GameTexts.ConfirmCancel, "");
            confirmCancel.Button.onClick.AddListener(delegate { confirmGo.SetActive(false); });
            confirmGoBtn = new UiSkinButton("Go", confirmCard, art, UiButtonKind.Gold, UiButtonText.Single, 44, 44, 28);
            confirmGoBtn.SetContent(GameTexts.ConfirmGo, "");
            confirmGoBtn.Button.onClick.AddListener(delegate
            {
                confirmGo.SetActive(false);
                if (source != null) source.DoPrestige();
            });
            confirmGo.SetActive(false);
        }

        // ------------------------------------------------------------------ Layout anwenden

        /// <summary>Layout neu berechnen und anwenden, wenn sich Bildschirm oder Safe Area geaendert haben (oder force).</summary>
        public void ApplyLayout(bool force)
        {
            if (!built) return;
            float sw = Screen.width, sh = Screen.height;
            Rect safe = Screen.safeArea;
            if (!force && sw == lastW && sh == lastH && safe == lastSafe) return;
            lastW = sw; lastH = sh; lastSafe = safe;

            float scale = CanvasMath.Scale(sw, sh);
            float cw, ch;
            CanvasMath.CanvasSize(sw, sh, out cw, out ch);
            SafeInsets ins = SafeAreaMath.Insets(sw, sh, safe.position.x, safe.position.y, safe.size.x, safe.size.y);
            layout = UiLayoutCalc.Compute(cw, ch, ins.Top / scale, ins.Bottom / scale);

            Place(topBar, layout.TopBar);
            Place(topContent, new UiRect(0f, layout.TopBarContent.Y - layout.TopBar.Y, layout.CanvasW, layout.TopBarContent.H));
            UiTopBarRects tb = UiLayoutCalc.TopBar(layout.CanvasW);
            Place(coin, tb.Coin);
            Place(goldText.rectTransform, tb.Gold);
            Place(incomeText.rectTransform, tb.Income);
            Place(waveText.rectTransform, tb.Wave);
            Place(gearSlot, tb.Gear);

            // Das Panel reicht 40 Einheiten unter die Tab Leiste, damit die runden unteren Ecken keine Luecke zeigen.
            Place(panel, new UiRect(layout.Panel.X, layout.Panel.Y, layout.Panel.W, layout.Panel.H + 40f));
            Place(viewport, new UiRect(layout.Viewport.X - layout.Panel.X, layout.Viewport.Y - layout.Panel.Y, layout.Viewport.W, layout.Viewport.H));
            float contentH = UiLayoutCalc.ContentHeight(rows.Count);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(layout.Viewport.W, contentH);
            UiRowRects rr = UiLayoutCalc.Row(layout.Viewport.W);
            for (int i = 0; i < rows.Count; i++)
            {
                RowView r = rows[i];
                Place(r.Root, new UiRect(0f, UiLayoutCalc.RowTop(i), layout.Viewport.W, UiMetrics.RowH));
                Place(r.IconFrame.rectTransform, rr.Icon);
                Place(r.Name.rectTransform, new UiRect(rr.Text.X, rr.Text.Y, rr.Text.W, rr.Text.H * 0.5f + 4f));
                Place(r.Level.rectTransform, new UiRect(rr.Text.X, rr.Text.Y + rr.Text.H * 0.5f + 8f, rr.Text.W, rr.Text.H * 0.5f - 8f));
                Place(r.Buy.Root, rr.Button);
            }

            Place(tabBar, layout.TabBar);
            for (int i = 0; i < tabRoots.Count; i++)
            {
                UiRect t = layout.Tabs[i];
                Place(tabRoots[i], new UiRect(t.X - layout.TabBar.X, 0f, t.W, t.H));
                Place(tabMarks[i].rectTransform, new UiRect(t.W * 0.25f, 0f, t.W * 0.5f, 8f));
                Place(tabIcons[i].rectTransform, new UiRect((t.W - 64f) * 0.5f, 22f, 64f, 64f));
                bool hasIcon = tabIcons[i].enabled;
                Place(tabLabels[i].rectTransform, hasIcon ? new UiRect(8f, t.H - 70f, t.W - 16f, 56f) : new UiRect(8f, 24f, t.W - 16f, t.H - 48f));
            }

            LayoutPages();
            LayoutSheet();
            LayoutConfirm();
            eraFlow.Layout(layout.CanvasW, layout.CanvasH);
            Place(scrimRt, new UiRect(0f, 0f, layout.CanvasW, layout.CanvasH));
            UpdateSheetTransform();
        }

        void LayoutPages()
        {
            Place(pageWall, layout.Page);
            Place(pageShop, layout.Page);
            Place(pageEra, layout.Page);
            LayoutWallPage();
            LayoutShopPage();
            UiEraRects e = UiLayoutCalc.EraPage(layout.Page.W);

            Place(eraTitle.rectTransform, e.Title);
            Place(eraSealCard, e.SealCard);
            Place(eraSealLabel.rectTransform, new UiRect(32f, 24f, e.SealCard.W - 64f, 44f));
            Place(eraSealValue.rectTransform, new UiRect(32f, 72f, e.SealCard.W - 64f, 110f));
            Place(eraGain.rectTransform, new UiRect(32f, e.SealCard.H - 70f, e.SealCard.W - 64f, 50f));
            Place(eraButton.Root, e.Button);
            Place(eraHint.rectTransform, e.Hint);
            Place(eraKeepCard, e.KeepCard);
            Place(eraKeepTitle.rectTransform, new UiRect(32f, 24f, e.KeepCard.W - 64f, 52f));
            Place(eraKeepBody.rectTransform, new UiRect(32f, 84f, e.KeepCard.W - 64f, e.KeepCard.H - 108f));
            Place(eraResetCard, e.ResetCard);
            Place(eraResetTitle.rectTransform, new UiRect(32f, 24f, e.ResetCard.W - 64f, 52f));
            Place(eraResetBody.rectTransform, new UiRect(32f, 84f, e.ResetCard.W - 64f, e.ResetCard.H - 108f));
        }

        void LayoutWallPage()
        {
            UiWallRects w = UiLayoutCalc.WallPage(layout.Page.W);
            Place(wallTitle.rectTransform, w.Title);

            Place(wallHpCard, w.HpCard);
            float hw = w.HpCard.W - 64f;
            Place(wallHpLabel.rectTransform, new UiRect(32f, 20f, hw, 44f));
            Place(wallHpValue.rectTransform, new UiRect(32f, 66f, hw, 64f));
            PlaceBar(wallHpBar, new UiRect(32f, w.HpCard.H - 50f, hw, 28f));

            Place(wallDangerCard, w.DangerCard);
            float dw = w.DangerCard.W - 64f;
            Place(wallDangerLabel.rectTransform, new UiRect(32f, 20f, dw * 0.65f, 44f));
            Place(wallWave.rectTransform, new UiRect(32f + dw * 0.65f, 20f, dw * 0.35f, 44f));
            Place(wallDangerValue.rectTransform, new UiRect(32f, 66f, dw, 64f));
            PlaceBar(wallDangerBar, new UiRect(32f, 140f, dw, 28f));
            Place(wallLoad.rectTransform, new UiRect(32f, 178f, dw, 44f));
            Place(wallFalls.rectTransform, new UiRect(32f, 226f, dw, 44f));
            Place(wallRetreat.rectTransform, new UiRect(32f, 272f, dw, 44f));

            for (int i = 0; i < wallRows.Count && i < w.Rows.Length; i++)
            {
                WallRowView r = wallRows[i];
                UiWallRowRects rr = UiLayoutCalc.WallRow(w.Rows[i].W);
                Place(r.Root, w.Rows[i]);
                Place(r.Name.rectTransform, rr.Name);
                Place(r.Level.rectTransform, rr.Level);
                Place(r.Effect.rectTransform, rr.Effect);
                Place(r.DangerAfter.rectTransform, rr.DangerAfter);
                Place(r.Buy.Root, rr.Button);
            }
        }

        void LayoutShopPage()
        {
            UiShopRects s = UiLayoutCalc.ShopPage(layout.Page.W, shopCards.Count);
            Place(shopTitle.rectTransform, s.Title);
            Place(shopNotice.rectTransform, s.Notice);
            for (int i = 0; i < shopCards.Count && i < s.Entries.Length; i++)
            {
                ShopCardView c = shopCards[i];
                UiShopEntryRects cr = UiLayoutCalc.ShopEntry(s.Entries[i].W);
                Place(c.Root, s.Entries[i]);
                Place(c.Title.rectTransform, cr.Title);
                Place(c.Body.rectTransform, cr.Body);
                Place(c.Status.rectTransform, cr.Status);
                Place(c.Button.Root, cr.Button);
            }
            Place(shopRules.rectTransform, s.Rules);
        }

        void LayoutSheet()
        {
            UiSheetRects s = UiLayoutCalc.Sheet(layout.Sheet.W);
            Place(sheetHandle, s.Handle);
            Place(sheetTitle.rectTransform, s.Title);
            Place(sheetClose, s.Close);
            LayoutSheetCard(cardNow, s.CurrentCard);
            LayoutSheetCard(cardNext, s.NextCard);
            Place(arrowText.rectTransform, s.Arrow);
            Place(sheetUpgrade.Root, s.Upgrade);
            Place(sheetManager.Root, s.Manager);
        }

        static void LayoutSheetCard(CardView c, UiRect r)
        {
            Place(c.Root, r);
            Place(c.Heading.rectTransform, new UiRect(28f, 24f, r.W - 56f, 44f));
            Place(c.Level.rectTransform, new UiRect(28f, 80f, r.W - 56f, 80f));
            Place(c.IncomeLabel.rectTransform, new UiRect(28f, r.H - 120f, r.W - 56f, 40f));
            Place(c.Income.rectTransform, new UiRect(28f, r.H - 84f, r.W - 56f, 64f));
        }

        void LayoutConfirm()
        {
            float w = Mathf.Min(1000f, layout.CanvasW - 96f);
            float h = 640f;
            Place(confirmCard, new UiRect((layout.CanvasW - w) * 0.5f, (layout.CanvasH - h) * 0.5f, w, h));
            Place(confirmTitle.rectTransform, new UiRect(40f, 40f, w - 80f, 90f));
            Place(confirmBody.rectTransform, new UiRect(40f, 150f, w - 80f, 250f));
            float bw = (w - 120f) * 0.5f;
            Place(confirmCancel.Root, new UiRect(40f, h - 40f - 130f, bw, 130f));
            Place(confirmGoBtn.Root, new UiRect(80f + bw, h - 40f - 130f, bw, 130f));
        }

        // ------------------------------------------------------------------ Tabs

        public void SelectTab(UiTab t)
        {
            if (!built) return;
            bool changed = tabs.Select(t);
            if (changed) CloseSheet();
            ApplyTabVisuals();
        }

        void ApplyTabVisuals()
        {
            UiTab a = tabs.Active;
            panel.gameObject.SetActive(a == UiTab.Dorf);
            pageWall.gameObject.SetActive(a == UiTab.Mauer);
            pageEra.gameObject.SetActive(a == UiTab.Aera);
            pageShop.gameObject.SetActive(a == UiTab.Shop);
            for (int i = 0; i < tabRoots.Count; i++)
            {
                bool on = tabs.IsActive(UiTabsModel.FromIndex(i));
                UiSprites.Apply(tabBgs[i], art != null ? (on ? art.tabActive : art.tabInactive) : null, 1, on ? UiPalette.WoodLight : UiPalette.WoodDark);
                tabMarks[i].enabled = on;
                tabLabels[i].color = UiSprites.ToColor(on ? UiPalette.Gold : UiPalette.Muted);
            }
        }

        // ------------------------------------------------------------------ Sheet

        /// <summary>Faehrt die Gebaeudekarte von unten ein. Wird spaeter von der Dorfszene aufgerufen.</summary>
        public void OpenBuildingSheet(BuildingId id)
        {
            if (!built || !BuildingIds.IsValid(id)) return;
            if (eraFlow != null && eraFlow.Busy) return;
            sheetBuilding = id;
            RefreshSheet();
            sheetRt.gameObject.SetActive(true);
            scrimRt.gameObject.SetActive(true);
            sheet.Open();
            UpdateSheetTransform();
        }

        public void CloseSheet()
        {
            if (!built) return;
            sheet.Close();
        }

        void UpdateSheetTransform()
        {
            if (layout == null) return;
            float down = sheet.OffsetDown(layout.Sheet.H);
            // 80 Einheiten Ueberhang nach unten: die unteren runden Ecken liegen ausserhalb des Bildschirms.
            UiRect sr = layout.Sheet.Offset(0f, down);
            sr.H += 80f;
            Place(sheetRt, sr);
            Color c = scrim.color;
            c.a = sheet.ScrimAlpha(UiMetrics.SheetMaxScrim);
            scrim.color = c;
            scrim.raycastTarget = sheet.WantsOpen;
        }

        void RefreshSheet()
        {
            if (source == null || source.State == null) return;
            BuildingSheetModel m = BuildingSheetModel.Create(source.State, sheetBuilding);
            SetText(sheetTitle, m.Title);
            SetText(cardNow.Level, m.CurrentLevelText);
            SetText(cardNow.Income, m.IncomeNowText);
            SetText(cardNext.Level, m.NextLevelText);
            SetText(cardNext.Income, m.IncomeAfterText);
            sheetUpgrade.SetContent(GameTexts.SheetUpgrade, m.UpgradePriceText);
            sheetUpgrade.SetEnabled(m.UpgradeAffordable);
            if (m.ManagerOwned)
            {
                sheetManager.SetContent(m.ManagerLabel, "");
            }
            else
            {
                sheetManager.SetContent(m.ManagerLabel, m.ManagerPriceText);
            }
            sheetManager.SetEnabled(m.ManagerAffordable);
        }

        // ------------------------------------------------------------------ Aera

        void OnEraButtonClicked()
        {
            if (eraFlow != null) eraFlow.Open();
        }

        // ------------------------------------------------------------------ Mauer

        void RefreshWall(WallPageModel w)
        {
            if (w == null) return;
            SetText(wallHpValue, w.HpText);
            SetBar(wallHpBar, w.HpFill, UiPalette.Text);
            SetText(wallWave, w.WaveText);
            SetText(wallDangerValue, w.DangerText);
            wallDangerValue.color = UiSprites.ToColor(UiPalette.DangerColor(w.DangerBand));
            SetBar(wallDangerBar, w.DangerFill, UiPalette.DangerColor(w.DangerBand));
            SetText(wallLoad, w.LoadText);
            wallLoad.color = UiSprites.ToColor(UiPalette.DangerColor(w.LoadBand));
            SetText(wallFalls, w.FallsText);
            SetText(wallRetreat, w.RetreatText);
            wallRetreat.color = UiSprites.ToColor(w.RetreatWarning ? UiPalette.DangerMedium : UiPalette.Muted);
            for (int i = 0; i < wallRows.Count && i < w.Rows.Length; i++)
            {
                WallRowView r = wallRows[i];
                WallDefenseRow d = w.Rows[i];
                SetText(r.Name, d.Name);
                SetText(r.Level, d.LevelText);
                SetText(r.Effect, d.EffectText);
                SetText(r.DangerAfter, d.DangerAfterText);
                r.Buy.SetContent(GameTexts.SheetUpgrade, d.PriceText);
                r.Buy.SetEnabled(d.Affordable);
            }
        }

        // ------------------------------------------------------------------ Aktualisieren

        static void SetText(Text t, string s)
        {
            if (t.text != s) t.text = s;
        }

        /// <summary>Jeden Frame: Animationen weiterschieben, Zahlen ticken lassen.</summary>
        public void Tick(float dt)
        {
            if (!built) return;
            ApplyLayout(false);
            eraFlow.Tick(dt);
            if (sheet.Visible || sheet.Animating)
            {
                sheet.Advance(dt);
                UpdateSheetTransform();
                if (!sheet.Visible)
                {
                    sheetRt.gameObject.SetActive(false);
                    scrimRt.gameObject.SetActive(false);
                }
            }
            if (source == null || source.State == null) return;
            SetTicker(goldText, goldSmooth, source.State.Gold, dt, ref lastGoldText);
            SetTicker(incomeText, incomeSmooth, source.State.IncomePerSecond(), dt, ref lastIncomeText, true);
        }

        static void SetTicker(Text t, SmoothValue sv, double target, float dt, ref string last, bool perSecond)
        {
            double v = sv.Step(target, dt);
            string s = perSecond ? GameTexts.IncomePerSecond(v) : NumberFormat.Format(v);
            if (!string.Equals(s, last)) { last = s; t.text = s; }
        }

        static void SetTicker(Text t, SmoothValue sv, double target, float dt, ref string last)
        {
            SetTicker(t, sv, target, dt, ref last, false);
        }

        /// <summary>Texte, Zustaende und Preise aus dem Spielzustand setzen (etwa 10 Mal pro Sekunde).</summary>
        public void Refresh()
        {
            if (!built || source == null || source.State == null) return;
            UiShellModel m = UiModelBuilder.Build(source.State, source.PartialSeconds);

            SetText(waveText, m.WaveText);
            for (int i = 0; i < rows.Count && i < m.Rows.Length; i++)
            {
                RowView r = rows[i];
                UiBuildingRow d = m.Rows[i];
                SetText(r.Name, d.Name);
                SetText(r.Level, d.LevelText);
                r.Buy.SetContent(GameTexts.BuyLabel, d.PriceText);
                r.Buy.SetEnabled(d.Affordable);
            }

            EraPageModel e = m.Era;
            SetText(eraSealValue, e.SealValueText);
            SetText(eraGain, e.GainText);
            SetText(eraHint, e.HintText);
            eraButton.SetContent(e.ButtonText, "");
            eraButton.SetEnabled(e.ButtonEnabled);

            RefreshWall(m.Wall);
            RefreshShop();

            if (sheet.Visible) RefreshSheet();
            eraFlow.Refresh();
        }
    }
}
