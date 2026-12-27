using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emberwatch
{
    /// <summary>
    /// Builds the whole HUD, main menu, pause and result overlays in code. All buttons
    /// delegate to GameManager, so UI, world clicks and tests share one rule path.
    /// </summary>
    public sealed class GameUI : MonoBehaviour
    {
        private GameManager _manager;
        private Canvas _canvas;
        private RectTransform _hudRoot;

        private Text _goldText;
        private Text _livesText;
        private Text _waveText;
        private Image[] _wavePips;
        private Text _statusText;
        private Text _controlsHint;
        private Text _toastText;
        private CanvasGroup _toastGroup;
        private float _toastUntil;
        private GameObject _bannerRoot;
        private CanvasGroup _bannerGroup;
        private Text _bannerTitle;
        private Text _bannerSubtitle;
        private float _bannerStart;
        private GameObject _bossRoot;
        private Text _bossName;
        private Image _bossFill;

        private Button _rangerButton;
        private Button _mageButton;
        private Button _upgradeButton;
        private Button _startWaveButton;
        private Button _speedButton;
        private Button _pauseButton;
        private Button _muteButton;
        private CanvasGroup _rangerGroup;
        private CanvasGroup _mageGroup;
        private CanvasGroup _upgradeGroup;
        private CanvasGroup _startGroup;
        private Text _rangerCost;
        private Text _mageCost;
        private Text _upgradeTitle;
        private Text _upgradeSubtitle;
        private Text _startTitle;
        private Text _startSubtitle;
        private Text _speedLabel;
        private Text _pauseLabel;
        private Text _muteLabel;
        private Text _infoTitle;
        private Text _infoBody;

        private GameObject _menuOverlay;
        private GameObject _pauseOverlay;
        private GameObject _resultOverlay;
        private Text _resultTitle;
        private Text _resultSubtitle;
        private Text _resultBody;
        private Image _resultCard;

        private Camera _camera;
        private Vector3 _cameraBasePosition;
        private Quaternion _cameraBaseRotation;
        private float _shakeDuration;
        private float _shakeRemaining;
        private float _shakeAmount;
        private bool _shaking;

        public void Build(GameManager manager)
        {
            _manager = manager;
            UIFactory.Initialize();
            EnsureEventSystem();

            GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            BuildHud();
            BuildMenuOverlay();
            BuildPauseOverlay();
            BuildResultOverlay();

            _camera = manager.GameCamera;
            if (_camera != null)
            {
                _cameraBasePosition = _camera.transform.position;
                _cameraBaseRotation = _camera.transform.rotation;
            }

            manager.Changed += RefreshDynamic;
            manager.ToastRequested += ShowToast;
            RefreshDynamic();
        }

        private void OnDestroy()
        {
            if (_manager != null)
            {
                _manager.Changed -= RefreshDynamic;
                _manager.ToastRequested -= ShowToast;
            }
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = FindObjectOfType<EventSystem>();
            if (existing != null)
            {
                return;
            }

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(GameObject.Find("GameUI") != null ? GameObject.Find("GameUI").transform : null, false);
        }

        private void BuildHud()
        {
            RectTransform hud = UIFactory.CreateStretch("HUD", _canvas.transform);
            _hudRoot = hud;

            // ---------- top bar ----------
            Image topBar = UIFactory.CreatePanel(hud, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -88f), Vector2.zero, new Color(0.048f, 0.05f, 0.064f, 0.93f), false);
            UIFactory.CreatePanel(topBar.transform, "TopAccent", new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 2f), new Color(0.76f, 0.58f, 0.31f, 0.9f), false);

            UIFactory.CreateTextAnchored(topBar.transform, "Title", "灰烬边关", 29, TextAnchor.MiddleLeft,
                VisualPalette.BrightGold, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 9f),
                new Vector2(190f, 42f), FontStyle.Bold);
            UIFactory.CreateTextAnchored(topBar.transform, "SubTitle", "EMBERWATCH · TD", 11, TextAnchor.MiddleLeft,
                VisualPalette.Dim, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(25f, -27f),
                new Vector2(220f, 20f), FontStyle.Normal);

            _goldText = UIFactory.CreateTextAnchored(topBar.transform, "Gold", "金币 120", 23, TextAnchor.MiddleLeft,
                VisualPalette.Gold, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(286f, 0f),
                new Vector2(200f, 46f), FontStyle.Bold);
            _livesText = UIFactory.CreateTextAnchored(topBar.transform, "Lives", "传送门 20 / 20", 23, TextAnchor.MiddleLeft,
                VisualPalette.Paper, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(508f, 0f),
                new Vector2(230f, 46f), FontStyle.Bold);
            _waveText = UIFactory.CreateTextAnchored(topBar.transform, "Wave", "波次 1 / 5", 23, TextAnchor.MiddleLeft,
                VisualPalette.Paper, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(758f, 0f),
                new Vector2(160f, 46f), FontStyle.Bold);

            _wavePips = new Image[Balance.MaxWaves];
            for (int i = 0; i < _wavePips.Length; i++)
            {
                Image pip = UIFactory.CreatePanelAnchored(topBar.transform, "WavePip_" + i, new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f), new Vector2(916f + i * 27f, 2f), new Vector2(18f, 18f),
                    new Color(0.3f, 0.3f, 0.32f, 0.9f));
                pip.raycastTarget = false;
                _wavePips[i] = pip;
            }

            _speedButton = UIFactory.CreateButtonAnchored(topBar.transform, "SpeedButton", new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-270f, 0f), new Vector2(124f, 46f),
                new Color(0.16f, 0.145f, 0.155f, 0.98f), VisualPalette.Paper, OnSpeedClicked);
            _speedLabel = UIFactory.ButtonLabel(_speedButton, "Label", "速度 ×1", 18, TextAnchor.MiddleCenter,
                VisualPalette.Paper, Vector4.zero, FontStyle.Bold);

            _pauseButton = UIFactory.CreateButtonAnchored(topBar.transform, "PauseButton", new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-138f, 0f), new Vector2(118f, 46f),
                new Color(0.16f, 0.145f, 0.155f, 0.98f), VisualPalette.Paper, OnPauseClicked);
            _pauseLabel = UIFactory.ButtonLabel(_pauseButton, "Label", "暂停", 18, TextAnchor.MiddleCenter,
                VisualPalette.Paper, Vector4.zero, FontStyle.Bold);

            _muteButton = UIFactory.CreateButtonAnchored(topBar.transform, "MuteButton", new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(110f, 46f),
                new Color(0.16f, 0.145f, 0.155f, 0.98f), VisualPalette.Paper, OnMuteClicked);
            _muteLabel = UIFactory.ButtonLabel(_muteButton, "Label", "音效 开", 18, TextAnchor.MiddleCenter,
                VisualPalette.Paper, Vector4.zero, FontStyle.Bold);

            // ---------- status pill and boss bar ----------
            Image pill = UIFactory.CreatePanelAnchored(hud, "StatusPill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -94f), new Vector2(700f, 36f), new Color(0.04f, 0.045f, 0.06f, 0.82f));
            pill.raycastTarget = false;
            _statusText = UIFactory.CreateText(pill.transform, "StatusText", "", 19, TextAnchor.MiddleCenter,
                new Color(0.93f, 0.88f, 0.76f, 1f), Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));

            _bossRoot = UIFactory.CreatePanelAnchored(hud, "BossBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -138f), new Vector2(560f, 42f), new Color(0.04f, 0.04f, 0.055f, 0.9f)).gameObject;
            _bossRoot.GetComponent<Image>().raycastTarget = false;
            RectTransform fillRect = UIFactory.CreateRect("Fill", _bossRoot.transform);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(8f, 7f);
            fillRect.offsetMax = new Vector2(-8f, -7f);
            _bossFill = fillRect.gameObject.AddComponent<Image>();
            _bossFill.sprite = UIFactory.SquareSprite;
            _bossFill.type = Image.Type.Filled;
            _bossFill.fillMethod = Image.FillMethod.Horizontal;
            _bossFill.fillAmount = 1f;
            _bossFill.color = new Color(0.78f, 0.22f, 0.18f, 0.9f);
            _bossFill.raycastTarget = false;
            _bossName = UIFactory.CreateText(_bossRoot.transform, "BossName", "独眼督军", 20, TextAnchor.MiddleLeft,
                VisualPalette.Paper, Vector2.zero, Vector2.one, new Vector2(18f, 0f), new Vector2(-18f, 0f), FontStyle.Bold);
            _bossRoot.SetActive(false);

            // ---------- bottom bar ----------
            Image bottomBar = UIFactory.CreatePanel(hud, "BottomBar", new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 158f), new Color(0.048f, 0.05f, 0.064f, 0.94f), false);
            UIFactory.CreatePanel(bottomBar.transform, "BottomAccent", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -2f), Vector2.zero, new Color(0.76f, 0.58f, 0.31f, 0.9f), false);

            Image infoPanel = UIFactory.CreatePanelAnchored(bottomBar.transform, "InfoPanel", new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(24f, 20f), new Vector2(424f, 118f), new Color(0.125f, 0.115f, 0.13f, 0.98f));
            _infoTitle = UIFactory.CreateText(infoPanel.transform, "InfoTitle", "布防准备", 23, TextAnchor.MiddleLeft,
                VisualPalette.BrightGold, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -41f), new Vector2(-16f, -7f), FontStyle.Bold);
            _infoBody = UIFactory.CreateText(infoPanel.transform, "InfoBody", "", 16, TextAnchor.UpperLeft,
                new Color(0.86f, 0.83f, 0.76f, 1f), Vector2.zero, Vector2.one, new Vector2(16f, 9f), new Vector2(-16f, -45f));

            _rangerButton = BuildCard(bottomBar.transform, "RangerCard", "1  游侠塔", out _rangerCost,
                out _rangerGroup, out _, new Vector2(462f, 20f), new Vector2(360f, 118f), OnRangerClicked);
            UIFactory.CreateTextAnchored(_rangerButton.transform, "Blurb", "快速单体 · 射程 6.5m · 优先最前敌人", 14,
                TextAnchor.LowerLeft, new Color(0.72f, 0.71f, 0.68f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 15f), new Vector2(330f, 40f));
            _mageButton = BuildCard(bottomBar.transform, "MageCard", "2  奥术塔", out _mageCost,
                out _mageGroup, out _, new Vector2(838f, 20f), new Vector2(360f, 118f), OnMageClicked);
            UIFactory.CreateTextAnchored(_mageButton.transform, "Blurb", "奥术爆炸 · 射程 6.0m · 范围伤害", 14,
                TextAnchor.LowerLeft, new Color(0.72f, 0.71f, 0.68f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 15f), new Vector2(330f, 40f));

            _upgradeButton = UIFactory.CreateButtonAnchored(bottomBar.transform, "UpgradeButton", new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-372f, 20f), new Vector2(330f, 118f),
                new Color(0.185f, 0.16f, 0.15f, 0.98f), VisualPalette.Paper, OnUpgradeClicked);
            _upgradeGroup = _upgradeButton.gameObject.AddComponent<CanvasGroup>();
            _upgradeTitle = UIFactory.CreateTextAnchored(_upgradeButton.transform, "Title", "升级防御塔", 23,
                TextAnchor.MiddleLeft, VisualPalette.BrightGold, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -35f), new Vector2(298f, 36f), FontStyle.Bold);
            _upgradeSubtitle = UIFactory.CreateTextAnchored(_upgradeButton.transform, "Sub", "先选择已建成的塔", 15,
                TextAnchor.LowerLeft, new Color(0.8f, 0.78f, 0.72f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 24f), new Vector2(298f, 44f));

            _startWaveButton = UIFactory.CreateButtonAnchored(bottomBar.transform, "StartWaveButton", new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-16f, 20f), new Vector2(340f, 118f),
                new Color(0.34f, 0.24f, 0.11f, 0.99f), VisualPalette.Paper, OnStartWaveClicked);
            _startGroup = _startWaveButton.gameObject.AddComponent<CanvasGroup>();
            _startTitle = UIFactory.CreateTextAnchored(_startWaveButton.transform, "Title", "开始第 1 波", 25,
                TextAnchor.MiddleLeft, VisualPalette.BrightGold, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -34f), new Vector2(308f, 38f), FontStyle.Bold);
            _startSubtitle = UIFactory.CreateTextAnchored(_startWaveButton.transform, "Sub", "Space · 准备中", 15,
                TextAnchor.LowerLeft, new Color(0.86f, 0.82f, 0.72f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 23f), new Vector2(308f, 46f));

            _controlsHint = UIFactory.CreateTextAnchored(hud, "ControlsHint",
                "鼠标选择塔台   ·   1 / 2 建塔   ·   U 升级   ·   Space 开波   ·   Tab 变速   ·   Esc 暂停",
                15, TextAnchor.MiddleCenter, new Color(0.82f, 0.79f, 0.72f, 0.75f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 166f), new Vector2(1200f, 28f));

            _toastText = UIFactory.CreateTextAnchored(hud, "Toast", "", 22, TextAnchor.MiddleCenter,
                VisualPalette.Gold, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 198f),
                new Vector2(900f, 34f), FontStyle.Bold);
            _toastGroup = _toastText.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            _toastGroup.interactable = false;

            // ---------- wave banner ----------
            Image banner = UIFactory.CreatePanelAnchored(hud, "WaveBanner", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 74f), new Vector2(900f, 152f),
                new Color(0.035f, 0.038f, 0.055f, 0.82f));
            banner.raycastTarget = false;
            _bannerRoot = banner.gameObject;
            _bannerGroup = _bannerRoot.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;
            _bannerTitle = UIFactory.CreateTextAnchored(_bannerRoot.transform, "Title", "", 46, TextAnchor.MiddleCenter,
                VisualPalette.BrightGold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f),
                new Vector2(840f, 64f), FontStyle.Bold);
            _bannerSubtitle = UIFactory.CreateTextAnchored(_bannerRoot.transform, "Sub", "", 22, TextAnchor.MiddleCenter,
                VisualPalette.Paper, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f),
                new Vector2(820f, 40f));
            _bannerRoot.SetActive(false);
        }

        private Button BuildCard(Transform parent, string name, string title, out Text costText, out CanvasGroup group,
            out Text titleText, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            Button button = UIFactory.CreateButtonAnchored(parent, name, Vector2.zero, Vector2.zero, position, size,
                new Color(0.16f, 0.145f, 0.155f, 0.98f), VisualPalette.Paper, onClick);
            group = button.gameObject.AddComponent<CanvasGroup>();
            titleText = UIFactory.CreateTextAnchored(button.transform, "Title", title, 24, TextAnchor.MiddleLeft,
                VisualPalette.Paper, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -15f),
                new Vector2(250f, 42f), FontStyle.Bold);
            costText = UIFactory.CreateTextAnchored(button.transform, "Cost", "40 金币", 20, TextAnchor.MiddleRight,
                VisualPalette.Gold, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -17f),
                new Vector2(180f, 38f), FontStyle.Bold);
            return button;
        }

        private void BuildMenuOverlay()
        {
            Image bg = UIFactory.CreatePanel(_canvas.transform, "MenuOverlay", Vector2.zero, Vector2.one, Vector2.zero,
                Vector2.zero, new Color(0.018f, 0.022f, 0.034f, 0.80f), false);
            _menuOverlay = bg.gameObject;

            Image card = UIFactory.CreatePanelAnchored(bg.transform, "MenuCard", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(920f, 620f),
                new Color(0.065f, 0.06f, 0.075f, 0.97f));
            UIFactory.CreatePanelAnchored(card.transform, "MenuAccent", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 230f), new Vector2(110f, 4f), new Color(0.9f, 0.7f, 0.36f, 1f)).raycastTarget = false;
            UIFactory.CreateTextAnchored(card.transform, "MenuTitle", "灰烬边关", 94, TextAnchor.MiddleCenter,
                new Color(0.96f, 0.9f, 0.78f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 142f), new Vector2(800f, 126f), FontStyle.Bold);
            UIFactory.CreateTextAnchored(card.transform, "MenuEnglish", "E M B E R W A T C H   ·   3 D   T O W E R   D E F E N S E", 16,
                TextAnchor.MiddleCenter, new Color(0.82f, 0.66f, 0.4f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 62f), new Vector2(820f, 28f), FontStyle.Bold);
            UIFactory.CreateTextAnchored(card.transform, "MenuTagline",
                "一座边关，五波来敌。\n让星火法师与森语游侠守住最后的传送门。", 25, TextAnchor.MiddleCenter,
                new Color(0.88f, 0.85f, 0.78f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -8f), new Vector2(800f, 82f));

            Button start = UIFactory.CreateButtonAnchored(card.transform, "MenuStart", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(420f, 82f),
                new Color(0.5f, 0.34f, 0.15f, 1f), VisualPalette.Paper, OnMenuStartClicked);
            UIFactory.ButtonLabel(start, "Label", "开始守卫", 30, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.68f, 1f),
                Vector4.zero, FontStyle.Bold);
            Button quit = UIFactory.CreateButtonAnchored(card.transform, "MenuQuit", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -188f), new Vector2(240f, 48f),
                new Color(0.16f, 0.15f, 0.16f, 1f), VisualPalette.Paper, OnQuitClicked);
            UIFactory.ButtonLabel(quit, "Label", "退出游戏", 18, TextAnchor.MiddleCenter, VisualPalette.Dim,
                Vector4.zero);

            UIFactory.CreateTextAnchored(card.transform, "MenuFeatures",
                "5 波部落进攻   ·   2 种防御塔   ·   6 座塔台   ·   原创奇幻世界", 17, TextAnchor.MiddleCenter,
                new Color(0.7f, 0.68f, 0.63f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -248f), new Vector2(820f, 30f));
            UIFactory.CreateTextAnchored(card.transform, "MenuCredit", "角色模型由 Meshy 生成   ·   Unity URP", 14,
                TextAnchor.MiddleCenter, new Color(0.5f, 0.49f, 0.47f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(820f, 24f));
        }

        private void BuildPauseOverlay()
        {
            Image bg = UIFactory.CreatePanel(_canvas.transform, "PauseOverlay", Vector2.zero, Vector2.one, Vector2.zero,
                Vector2.zero, new Color(0.015f, 0.018f, 0.028f, 0.72f), false);
            _pauseOverlay = bg.gameObject;

            Image card = UIFactory.CreatePanelAnchored(bg.transform, "PauseCard", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 480f),
                new Color(0.07f, 0.065f, 0.08f, 0.99f));
            UIFactory.CreateTextAnchored(card.transform, "Title", "已暂停", 50, TextAnchor.MiddleCenter,
                VisualPalette.BrightGold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f),
                new Vector2(480f, 76f), FontStyle.Bold);
            UIFactory.CreateTextAnchored(card.transform, "Sub", "边关暂时安静下来", 21, TextAnchor.MiddleCenter,
                VisualPalette.Dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 92f),
                new Vector2(480f, 34f));

            Button resume = UIFactory.CreateButtonAnchored(card.transform, "Resume", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(360f, 60f),
                new Color(0.5f, 0.34f, 0.15f, 1f), VisualPalette.Paper, OnResumeClicked);
            UIFactory.ButtonLabel(resume, "Label", "继续守卫", 23, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.68f, 1f),
                Vector4.zero, FontStyle.Bold);
            Button restart = UIFactory.CreateButtonAnchored(card.transform, "Restart", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -56f), new Vector2(360f, 56f),
                new Color(0.17f, 0.155f, 0.165f, 1f), VisualPalette.Paper, OnRestartClicked);
            UIFactory.ButtonLabel(restart, "Label", "重新开始", 21, TextAnchor.MiddleCenter, VisualPalette.Paper,
                Vector4.zero, FontStyle.Bold);
            Button menu = UIFactory.CreateButtonAnchored(card.transform, "Menu", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -126f), new Vector2(360f, 56f),
                new Color(0.17f, 0.155f, 0.165f, 1f), VisualPalette.Paper, OnMenuClicked);
            UIFactory.ButtonLabel(menu, "Label", "返回主菜单", 21, TextAnchor.MiddleCenter, VisualPalette.Paper,
                Vector4.zero, FontStyle.Bold);
        }

        private void BuildResultOverlay()
        {
            Image bg = UIFactory.CreatePanel(_canvas.transform, "ResultOverlay", Vector2.zero, Vector2.one, Vector2.zero,
                Vector2.zero, new Color(0.015f, 0.018f, 0.028f, 0.78f), false);
            _resultOverlay = bg.gameObject;

            Image card = UIFactory.CreatePanelAnchored(bg.transform, "ResultCard", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 580f),
                new Color(0.07f, 0.065f, 0.08f, 0.99f));
            _resultCard = card;
            _resultTitle = UIFactory.CreateTextAnchored(card.transform, "Title", "", 66, TextAnchor.MiddleCenter,
                VisualPalette.BrightGold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 176f),
                new Vector2(660f, 90f), FontStyle.Bold);
            _resultSubtitle = UIFactory.CreateTextAnchored(card.transform, "Sub", "", 23, TextAnchor.MiddleCenter,
                new Color(0.88f, 0.85f, 0.78f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 106f), new Vector2(640f, 40f));
            _resultBody = UIFactory.CreateTextAnchored(card.transform, "Body", "", 25, TextAnchor.MiddleCenter,
                VisualPalette.Paper, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f),
                new Vector2(640f, 150f));

            Button restart = UIFactory.CreateButtonAnchored(card.transform, "Again", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-172f, -164f), new Vector2(316f, 64f),
                new Color(0.5f, 0.34f, 0.15f, 1f), VisualPalette.Paper, OnRestartClicked);
            UIFactory.ButtonLabel(restart, "Label", "再战一场", 23, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.68f, 1f),
                Vector4.zero, FontStyle.Bold);
            Button menu = UIFactory.CreateButtonAnchored(card.transform, "Menu", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(172f, -164f), new Vector2(316f, 64f),
                new Color(0.17f, 0.155f, 0.165f, 1f), VisualPalette.Paper, OnMenuClicked);
            UIFactory.ButtonLabel(menu, "Label", "返回主菜单", 23, TextAnchor.MiddleCenter, VisualPalette.Paper,
                Vector4.zero, FontStyle.Bold);
        }

        private void Update()
        {
            if (_manager == null)
            {
                return;
            }

            RefreshDynamic();
            UpdateBanner();
            UpdateToast();
        }

        private void LateUpdate()
        {
            if (_camera == null)
            {
                return;
            }

            if (_shakeRemaining > 0f)
            {
                _shaking = true;
                _shakeRemaining = Mathf.Max(0f, _shakeRemaining - Time.unscaledDeltaTime);
                float strength = _shakeAmount * Mathf.Clamp01(_shakeRemaining / Mathf.Max(0.001f, _shakeDuration));
                float t = Time.unscaledTime * 42f;
                float nx = (Mathf.PerlinNoise(t, 0.13f) - 0.5f) * 2f;
                float ny = (Mathf.PerlinNoise(0.42f, t) - 0.5f) * 2f;
                float nr = (Mathf.PerlinNoise(t, t) - 0.5f) * 2f;
                _camera.transform.position = _cameraBasePosition + new Vector3(nx, ny, 0f) * strength;
                _camera.transform.rotation = _cameraBaseRotation * Quaternion.Euler(ny * strength * 14f, nx * strength * 10f, nr * strength * 12f);
            }
            else if (_shaking)
            {
                _camera.transform.position = _cameraBasePosition;
                _camera.transform.rotation = _cameraBaseRotation;
                _shaking = false;
            }
        }

        public void ShakeCamera(float strength, float duration = 0.32f)
        {
            _shakeAmount = Mathf.Max(_shakeAmount, strength);
            _shakeDuration = Mathf.Max(0.05f, duration);
            _shakeRemaining = _shakeDuration;
        }

        public void ShowBanner(string title, string subtitle)
        {
            if (_bannerRoot == null)
            {
                return;
            }

            _bannerTitle.text = title;
            _bannerSubtitle.text = subtitle;
            _bannerStart = Time.unscaledTime;
            _bannerGroup.alpha = 0f;
            _bannerRoot.SetActive(true);
        }

        public void ShowToast(string message)
        {
            if (_toastText == null)
            {
                return;
            }

            _toastText.text = message;
            _toastUntil = Time.unscaledTime + 2.3f;
            _toastGroup.alpha = 1f;
        }

        /// <summary>
        /// Renders the world and the currently shown UI into a PNG without relying on a
        /// visible Game View or WaitForEndOfFrame. Used by PlayMode evidence capture; the
        /// normal game keeps its screen-space-overlay canvas afterwards.
        /// </summary>
        public bool CaptureToPng(string absolutePath, int width = 1600, int height = 900)
        {
            if (_camera == null || _canvas == null)
            {
                return false;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath) ?? ".");
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            target.antiAliasing = 1;
            RenderMode previousMode = _canvas.renderMode;
            Camera previousWorldCamera = _canvas.worldCamera;
            float previousPlaneDistance = _canvas.planeDistance;
            RenderTexture previousCameraTarget = _camera.targetTexture;

            try
            {
                _camera.targetTexture = target;
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = _camera;
                _canvas.planeDistance = 5f;
                Canvas.ForceUpdateCanvases();
                _camera.Render();

                RenderTexture.active = target;
                Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false, false);
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply(false, false);
                File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
                Destroy(texture);
                return true;
            }
            finally
            {
                _camera.targetTexture = previousCameraTarget;
                _canvas.renderMode = previousMode;
                _canvas.worldCamera = previousWorldCamera;
                _canvas.planeDistance = previousPlaneDistance;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                Canvas.ForceUpdateCanvases();
            }
        }

        private void UpdateBanner()
        {
            if (_bannerRoot == null || !_bannerRoot.activeSelf)
            {
                return;
            }

            float elapsed = Time.unscaledTime - _bannerStart;
            float alpha = elapsed < 0.22f
                ? elapsed / 0.22f
                : (elapsed < 1.75f ? 1f : Mathf.Clamp01(1f - (elapsed - 1.75f) / 0.5f));
            _bannerGroup.alpha = alpha;
            if (elapsed > 2.25f)
            {
                _bannerRoot.SetActive(false);
            }
        }

        private void UpdateToast()
        {
            if (_toastGroup == null)
            {
                return;
            }

            float remaining = _toastUntil - Time.unscaledTime;
            _toastGroup.alpha = remaining <= 0f ? 0f : Mathf.Clamp01(remaining / 0.3f);
        }

        private void RefreshDynamic()
        {
            if (_manager == null || _goldText == null)
            {
                return;
            }

            GamePhase phase = _manager.Phase;
            bool inBattle = _manager.IsBattlePhase;
            bool paused = _manager.IsPaused;

            bool showMenu = phase == GamePhase.MainMenu;
            bool showResult = phase == GamePhase.Victory || phase == GamePhase.Defeat;
            bool showPause = paused && inBattle;
            if (_menuOverlay.activeSelf != showMenu) _menuOverlay.SetActive(showMenu);
            if (_resultOverlay.activeSelf != showResult) _resultOverlay.SetActive(showResult);
            if (_pauseOverlay.activeSelf != showPause) _pauseOverlay.SetActive(showPause);
            if (_hudRoot.gameObject.activeSelf == showMenu) _hudRoot.gameObject.SetActive(!showMenu);

            if (showMenu)
            {
                return;
            }

            _goldText.text = "金币  " + _manager.Gold;
            _livesText.text = "传送门  " + _manager.Lives + " / " + Balance.StartingLives;
            _livesText.color = _manager.Lives <= 5 ? VisualPalette.Red : VisualPalette.Paper;
            int displayWave = Mathf.Clamp(_manager.WaveIndex + 1, 1, Balance.MaxWaves);
            _waveText.text = "波次  " + displayWave + " / " + Balance.MaxWaves;
            for (int i = 0; i < _wavePips.Length; i++)
            {
                Color pipColor = new Color(0.28f, 0.28f, 0.30f, 0.9f);
                if (phase == GamePhase.Victory)
                {
                    pipColor = VisualPalette.Gold;
                }
                else if (i < _manager.WaveIndex)
                {
                    pipColor = VisualPalette.Gold;
                }
                else if (i == _manager.WaveIndex && phase == GamePhase.Combat)
                {
                    pipColor = VisualPalette.BrightGold;
                }

                _wavePips[i].color = pipColor;
            }

            _speedLabel.text = "速度 ×" + _manager.Speed;
            _pauseLabel.text = paused ? "继续" : "暂停";
            _muteLabel.text = _manager.Audio != null && _manager.Audio.IsMuted ? "音效 关" : "音效 开";

            if (phase == GamePhase.Preparation)
            {
                _statusText.text = "准备阶段   ·   第 " + (displayWave) + " 波将在 " + Mathf.CeilToInt(_manager.PrepTime) + " 秒后到来";
            }
            else if (phase == GamePhase.Combat)
            {
                _statusText.text = "第 " + displayWave + " 波进行中   ·   场上 " + _manager.AliveEnemyCount + "   ·   待出场 " + _manager.PendingSpawnCount;
            }
            else
            {
                _statusText.text = phase == GamePhase.Victory ? "边关守住了" : "传送门陷落";
            }

            bool bossAlive = _manager.Boss != null && _manager.Boss.IsAlive;
            if (_bossRoot.activeSelf != bossAlive) _bossRoot.SetActive(bossAlive);
            if (bossAlive)
            {
                _bossFill.fillAmount = _manager.Boss.MaxHealth <= 0f ? 0f : _manager.Boss.Health / _manager.Boss.MaxHealth;
            }

            bool padSelected = _manager.SelectedPad != null && _manager.SelectedTower == null;
            bool canBuildPad = inBattle && !paused && padSelected;
            int rangerCost = Balance.TowerCost(TowerKind.Ranger);
            int mageCost = Balance.TowerCost(TowerKind.Mage);
            bool canRanger = canBuildPad && _manager.Gold >= rangerCost;
            bool canMage = canBuildPad && _manager.Gold >= mageCost;
            _rangerButton.interactable = canRanger;
            _mageButton.interactable = canMage;
            _rangerGroup.alpha = canRanger ? 1f : (canBuildPad ? 0.72f : 0.46f);
            _mageGroup.alpha = canMage ? 1f : (canBuildPad ? 0.72f : 0.46f);
            _rangerCost.text = rangerCost + " 金币";
            _mageCost.text = mageCost + " 金币";
            _rangerCost.color = canBuildPad ? (_manager.Gold >= rangerCost ? VisualPalette.Gold : VisualPalette.Red) : VisualPalette.Dim;
            _mageCost.color = canBuildPad ? (_manager.Gold >= mageCost ? VisualPalette.Gold : VisualPalette.Red) : VisualPalette.Dim;

            TowerController tower = _manager.SelectedTower;
            bool hasUpgrade = tower != null && tower.Level < Balance.MaxTowerLevel;
            int upgradeCost = hasUpgrade ? Balance.UpgradeCost(tower.Kind, tower.Level) : 0;
            bool canUpgrade = inBattle && !paused && hasUpgrade && _manager.Gold >= upgradeCost;
            _upgradeButton.interactable = canUpgrade;
            _upgradeGroup.alpha = canUpgrade ? 1f : (hasUpgrade ? 0.70f : 0.50f);
            if (tower == null)
            {
                _upgradeTitle.text = "升级防御塔";
                _upgradeSubtitle.text = "先选择一座已建成的防御塔";
            }
            else if (!hasUpgrade)
            {
                _upgradeTitle.text = "已满级";
                _upgradeSubtitle.text = TowerRoman(tower.Level) + " 级强化 · 火力全开";
            }
            else
            {
                _upgradeTitle.text = "升级  ·  " + upgradeCost + " 金币";
                _upgradeSubtitle.text = "U 键  ·  " + Balance.TowerName(tower.Kind) + " " + TowerRoman(tower.Level)
                                        + " → " + TowerRoman(tower.Level + 1);
            }

            bool canStart = phase == GamePhase.Preparation && !paused;
            _startWaveButton.interactable = canStart;
            _startGroup.alpha = canStart ? 1f : (phase == GamePhase.Combat ? 0.72f : 0.55f);
            if (phase == GamePhase.Preparation)
            {
                _startTitle.text = "开始第 " + displayWave + " 波";
                _startSubtitle.text = "Space  ·  " + Mathf.CeilToInt(_manager.PrepTime) + " 秒后自动开始";
            }
            else if (phase == GamePhase.Combat)
            {
                _startTitle.text = "第 " + displayWave + " 波进行中";
                _startSubtitle.text = "守住传送门  ·  等待本波结束";
            }
            else
            {
                _startTitle.text = "战斗结束";
                _startSubtitle.text = "可重新开始或返回主菜单";
            }

            if (showPause || showResult)
            {
                RefreshResultText(phase);
                return;
            }

            if (tower != null)
            {
                TowerStats stats = tower.Stats;
                _infoTitle.text = Balance.TowerName(tower.Kind) + "  ·  " + TowerRoman(tower.Level) + " 级";
                if (tower.Kind == TowerKind.Mage)
                {
                    _infoBody.text = "伤害 " + stats.Damage.ToString("0.#") + "   间隔 " + stats.Interval.ToString("0.0#") + "s   射程 "
                                     + stats.Range.ToString("0.#") + "m\n爆炸半径 " + stats.SplashRadius.ToString("0.#") + "m   ·   累计投入 "
                                     + tower.TotalInvested + " 金币";
                }
                else
                {
                    _infoBody.text = "伤害 " + stats.Damage.ToString("0.#") + "   间隔 " + stats.Interval.ToString("0.0#") + "s   射程 "
                                     + stats.Range.ToString("0.#") + "m\n单体攻击   ·   累计投入 " + tower.TotalInvested + " 金币";
                }
            }
            else if (padSelected)
            {
                _infoTitle.text = "空塔台 #" + (_manager.SelectedPad.Index + 1);
                _infoBody.text = "选择下方防御塔进行建造。\n游侠塔出手快；奥术塔擅长清理成群的敌人。";
            }
            else
            {
                _infoTitle.text = "布防准备";
                _infoBody.text = phase == GamePhase.Preparation
                    ? "点击道路旁的空塔台，再选择游侠塔或奥术塔。\n也可以点击已有防御塔来升级它。"
                    : "点击塔台可以查看或升级已有防御塔。\n未选择塔台时，点击空塔台即可开始建造。";
            }
        }

        private void RefreshResultText(GamePhase phase)
        {
            if (phase == GamePhase.Victory)
            {
                _resultTitle.text = "边关守住了";
                _resultTitle.color = VisualPalette.BrightGold;
                _resultSubtitle.text = "五波部落尽数退去，传送门仍在闪耀。";
                _resultBody.text = "击退波次    " + _manager.WaveIndex + " / " + Balance.MaxWaves
                                   + "\n击杀敌人    " + _manager.Kills
                                   + "\n剩余传送门生命    " + _manager.Lives + " / " + Balance.StartingLives;
            }
            else if (phase == GamePhase.Defeat)
            {
                _resultTitle.text = "传送门陷落";
                _resultTitle.color = new Color(1f, 0.5f, 0.38f, 1f);
                _resultSubtitle.text = "边关暂时失守，整备之后再来一次。";
                _resultBody.text = "击退波次    " + _manager.WaveIndex + " / " + Balance.MaxWaves
                                   + "\n击杀敌人    " + _manager.Kills
                                   + "\n剩余传送门生命    " + _manager.Lives + " / " + Balance.StartingLives;
            }
        }

        private static string TowerRoman(int level)
        {
            return level <= 1 ? "I" : (level == 2 ? "II" : "III");
        }

        private void OnMenuStartClicked()
        {
            _manager.Audio.Play(AudioCue.Click, 0.5f);
            _manager.StartGame();
        }

        private void OnQuitClicked()
        {
            _manager.Audio.Play(AudioCue.Click, 0.4f);
            Application.Quit();
        }

        private void OnMenuClicked()
        {
            _manager.Audio.Play(AudioCue.Click, 0.35f);
            _manager.ReturnToMenu();
        }

        private void OnRestartClicked()
        {
            _manager.Audio.Play(AudioCue.Click, 0.45f);
            _manager.Restart();
        }

        private void OnResumeClicked()
        {
            _manager.TogglePause();
        }

        private void OnPauseClicked()
        {
            _manager.TogglePause();
        }

        private void OnSpeedClicked()
        {
            _manager.ToggleSpeed();
        }

        private void OnMuteClicked()
        {
            _manager.ToggleMute();
        }

        private void OnUpgradeClicked()
        {
            if (_manager.SelectedTower != null)
            {
                _manager.TryUpgrade(_manager.SelectedTower);
            }
            else
            {
                _manager.Toast("先选择一座已建成的防御塔");
            }
        }

        private void OnStartWaveClicked()
        {
            if (_manager.Phase == GamePhase.Preparation)
            {
                _manager.StartNextWave();
            }
        }

        private void OnRangerClicked()
        {
            _manager.TryBuildFromSelectedPad(TowerKind.Ranger);
        }

        private void OnMageClicked()
        {
            _manager.TryBuildFromSelectedPad(TowerKind.Mage);
        }
    }
}
