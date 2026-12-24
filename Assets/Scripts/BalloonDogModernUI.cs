using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Runtime-built, mobile-safe front end for the Balloon Dog prototype.
/// It replaces the legacy prototype panels while continuing to use the
/// existing gameplay, countdown, scoring and restart systems.
/// </summary>
public sealed partial class BalloonDogModernUI : MonoBehaviour
{
    private const string RuntimeObjectName = "__BalloonDogModernUI";
    private const string SettingsLayoutMarkerName =
        "__PauseButtonSettingsLayoutV2";
    private const string MasterVolumeKey = "BalloonDog.MasterVolume";
    private const string SoundPreferenceKey = "BalloonDog.SoundEnabled";
    private static int WheelTokenCost => BalloonDogEconomy.CasePrice;

    private static readonly Color Ink = new Color(0.035f, 0.025f, 0.085f, 1f);
    private static readonly Color InkSoft = new Color(0.075f, 0.055f, 0.15f, 1f);
    private static readonly Color Purple = new Color(0.20f, 0.035f, 0.60f, 1f);
    private static readonly Color PurpleBright = new Color(0.36f, 0.08f, 0.88f, 1f);
    private static readonly Color Orange = new Color(1f, 0.47f, 0.035f, 1f);
    private static readonly Color Gold = new Color(1f, 0.68f, 0.12f, 1f);
    private static readonly Color Lime = new Color(0.35f, 0.95f, 0.025f, 1f);
    private static readonly Color Cyan = new Color(0.04f, 0.75f, 0.98f, 1f);
    private static readonly Color Muted = new Color(0.62f, 0.62f, 0.72f, 1f);
    private static readonly Color MenuSkyTop = new Color(0.20f, 0.49f, 0.64f, 0.98f);
    private static readonly Color MenuSkyBottom = new Color(0.075f, 0.20f, 0.29f, 0.98f);
    private static readonly Color MenuBlue = new Color(0.18f, 0.54f, 0.96f, 1f);
    private static readonly Color MenuBlueDark = new Color(0.055f, 0.27f, 0.43f, 0.98f);
    private static readonly Color MenuBlueCard = new Color(0.075f, 0.35f, 0.52f, 0.96f);
    private static readonly Color MenuGreen = new Color(0.35f, 0.84f, 0.23f, 1f);
    private static readonly Color MenuCream = new Color(0.91f, 0.86f, 0.63f, 0.98f);

    private enum SettingsReturnTarget
    {
        Main,
        Pause
    }

    private sealed class SkinCardView
    {
        public BalloonDogSkinDefinition Skin;
        public bool MarketMode;
        public TMP_Text Status;
        public TMP_Text ActionLabel;
        public Button ActionButton;
        public RectTransform Card;
        public int CollectionIndex;
    }

    private sealed class ToggleRowView
    {
        public TMP_Text StateLabel;
        public Image StateBackground;
    }

    private MainMenuController menuController;
    private GameManager gameManager;
    private ScoreController scoreController;

    private Canvas canvas;
    private Canvas pauseCanvas;
    private BalloonDogBalloonThemeRuntime menuTheme;
    private RectTransform safeRoot;
    private RectTransform pauseSafeRoot;
    private GameObject mainScreen;
    private GameObject marketScreen;
    private GameObject skinsScreen;
    private GameObject settingsScreen;
    private GameObject privacyScreen;
    private GameObject resultScreen;
    private GameObject pauseScreen;
    private GameObject gameplayOverlay;
    private GameObject marketSkinOffersPanel;
    private GameObject marketExtrasPanel;
    private GameObject coinPacksScreen;
    private GameObject gemPacksScreen;

    private TMP_Text coinText;
    private TMP_Text mainBestText;
    private TMP_Text equippedNameText;
    private Image resultTitleArtwork;
    private TMP_Text resultReasonText;
    private TMP_Text resultScoreText;
    private TMP_Text resultBestText;
    private TMP_Text resultRewardText;
    private TMP_Text gameplaySkinText;
    private TMP_Text gameplayScoreText;
    private TMP_Text gameplayRunCoinsText;
    private int displayedRunScore = -1;
    private int displayedRunCoins = -1;
    private float gameplayRunStatsWidth = -1f;
    private TMP_Text pauseScoreText;
    private TMP_Text pauseTokenText;
    private TMP_Text wheelNextText;
    private TMP_Text wheelButtonLabel;
    private TMP_Text toastText;
    private CanvasGroup toastGroup;
    private float toastTimer;

    private Slider musicSlider;
    private Slider effectsSlider;
    private const string LastMusicKey = "BalloonDog.LastMusicVolume";
    private ToggleRowView musicToggle;
    private ToggleRowView soundToggle;
    private ToggleRowView vibrationToggle;
    private SettingsReturnTarget settingsReturnTarget;
    private bool privacyReturnToSettings;
    private Button marketSkinsTabButton;
    private Button marketExtrasTabButton;

    private readonly List<SkinCardView> skinCards = new List<SkinCardView>();
    private const int CollectionPageSize = 6;
    private int collectionPage;
    private TMP_Text collectionPageLabel;
    private Button collectionPreviousButton;
    private Button collectionNextButton;
    private BalloonDogCollectionStudio collectionStudio;
    private readonly List<Image> menuPreviewParts = new List<Image>();
    private Button resultBonusButton;
    private TMP_Text resultBonusHint;
    private TMP_Text resultMenuLabel;
    private RectTransform resultMenuSlot;
    private bool resultBonusPending;
    private bool resultBonusClaimed;
    private int resultAdGeneration;
    private readonly System.Collections.Concurrent.ConcurrentQueue<System.Action> resultAdCallbacks =
        new System.Collections.Concurrent.ConcurrentQueue<System.Action>();
    private bool resultRewardGranted;
    private int lastRunReward;
    private bool gemAdPending;
    private int gemAdGeneration;
    private RectTransform wheelTransform;
    private Button wheelButton;
    private RectTransform caseSelectionFrame;
    private bool wheelSpinning;
    private bool pauseActionInProgress;
    private BalloonDogPauseScreenAnimator pauseAnimator;
    private Coroutine rebuildRoutine;
    private bool economySubscribed;
    private bool menuLaunchInProgress;
    private bool currencyStoreOpen;
    private bool? returnPackIsGems;
    private GameObject currencyReturnScreen;
    private bool currencyReturnGameplay;
    private bool currencyPausedRun;
    private bool currencyPreviousAudioPause;
    private float currencyReturnTimeScale;
    public bool IsReady { get; private set; }
    // Keep the Scene itself: current Unity versions forbid implicit
    // conversions between their typed SceneHandle and int.
    public Scene PreparedScene { get; private set; }

    private static Sprite roundedSprite;
    private static Sprite circleSprite;
    private static Sprite collectionArrowSprite;
    private static Sprite resultSoftLightSprite;
    private static Sprite patternSprite;
    private static readonly Dictionary<string, Sprite> ResourceSprites =
        new Dictionary<string, Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateRuntimeInterface()
    {
        GameObject previous = GameObject.Find(RuntimeObjectName);
        if (previous != null)
        {
            return;
        }

        GameObject runtimeObject = new GameObject(RuntimeObjectName);
        DontDestroyOnLoad(runtimeObject);
        runtimeObject.AddComponent<BalloonDogModernUI>();
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private IEnumerator Start()
    {
        if (!economySubscribed)
        {
            BalloonDogEconomy.Changed += RefreshPersistentViews;
            economySubscribed = true;
        }

        yield return RebuildForCurrentScene();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (rebuildRoutine != null)
        {
            StopCoroutine(rebuildRoutine);
        }

        rebuildRoutine = StartCoroutine(RebuildForCurrentScene());
    }

    private IEnumerator RebuildForCurrentScene()
    {
        pauseWhenRunning = false;
        IsReady = false;
        PreparedScene = default;
        // The lightweight boot scene has no game UI to construct.
        if (FindAnyObjectByType<PlayerRunner>() == null) yield break;
        if (gameManager != null)
        {
            gameManager.GameEnded -= HandleGameEnded;
        }

        if (canvas != null)
        {
            canvas.gameObject.SetActive(false);
            Destroy(canvas.gameObject);
        }
        if (pauseCanvas != null)
        {
            pauseCanvas.gameObject.SetActive(false);
            Destroy(pauseCanvas.gameObject);
        }

        yield return null;

        skinCards.Clear();
        menuPreviewParts.Clear();
        ResetRuntimeReferences();
        ResolveReferences();
        bool startInGameplay = DetectGameplayState();
        DisableLegacyPanels();
        DisableWorldLabels();
        EnsureEventSystem();
        BuildInterface();
        menuTheme = FindAnyObjectByType<BalloonDogBalloonThemeRuntime>();
        menuTheme?.BindInterface(canvas, pauseCanvas);

        if (gameManager != null)
        {
            gameManager.GameEnded -= HandleGameEnded;
            gameManager.GameEnded += HandleGameEnded;
        }

        ApplySavedAudioSettings();
        RefreshPersistentViews();

        // The legacy controller consumes the restart flag in Start(). Its public
        // state therefore tells this layer whether this load is a fresh menu or
        // an immediate replay.
        if (startInGameplay)
        {
            ShowGameplayOverlay();
        }
        else
        {
            ShowMainScreen();
        }

        rebuildRoutine = null;
        PreparedScene = SceneManager.GetActiveScene();
        IsReady = true;
    }

    private void ResetRuntimeReferences()
    {
        RestoreCurrencyRunState();
        currencyStoreOpen = false;
        currencyReturnScreen = null;
        menuLaunchInProgress = false;
        resultAdGeneration++;
        resultBonusPending = resultBonusClaimed = false;
        resultBonusButton = null;
        resultBonusHint = null;
        while (resultAdCallbacks.TryDequeue(out System.Action ignoredAdCallback)) { }
        canvas = null;
        pauseCanvas = null;
        marketTranslations.Clear();
        safeRoot = null;
        pauseSafeRoot = null;
        mainScreen = null;
        marketScreen = null;
        skinsScreen = null;
        collectionPage = 0;
        collectionPageLabel = null;
        collectionPreviousButton = null;
        collectionNextButton = null;
        collectionStudio = null;
        settingsScreen = null;
        privacyScreen = null;
        resultScreen = null;
        pauseScreen = null;
        gameplayOverlay = null;
        marketSkinOffersPanel = null;
        marketExtrasPanel = null;
        coinPacksScreen = null;
        gemPacksScreen = null;
        marketSkinsTabButton = null;
        marketExtrasTabButton = null;
        coinText = null;
        mainBestText = null;
        equippedNameText = null;
        resultTitleArtwork = null;
        resultReasonText = null;
        resultScoreText = null;
        resultBestText = null;
        resultRewardText = null;
        gameplaySkinText = null;
        gameplayScoreText = null;
        gameplayRunCoinsText = null;
        displayedRunScore = -1;
        displayedRunCoins = -1;
        gameplayRunStatsWidth = -1f;
        pauseScoreText = null;
        pauseTokenText = null;
        wheelNextText = null;
        wheelButtonLabel = null;
        wheelTransform = null;
        wheelButton = null;
        caseSelectionFrame = null;
        musicToggle = null;
        soundToggle = null;
        vibrationToggle = null;
        toastText = null;
        toastGroup = null;
        wheelSpinning = false;
        pauseActionInProgress = false;
        pauseAnimator = null;
        toastTimer = 0f;
        resultRewardGranted = false;
        lastRunReward = 0;
        gemAdPending = false;
        gemAdGeneration++;
    }

    private bool pauseWhenRunning;

    private void OnApplicationPause(bool paused)
    {
        if (paused) RequestBackgroundPause();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) RequestBackgroundPause();
    }

    private void RequestBackgroundPause()
    {
        if (!IsReady || gameManager == null || gameManager.IsGameOver) return;
        // A launch, countdown or resume animation can still own the clock.
        if (menuLaunchInProgress || gameplayOverlay.activeInHierarchy ||
            (pauseScreen.activeInHierarchy && pauseActionInProgress))
        {
            pauseWhenRunning = true;
            ApplyBackgroundPause();
        }
    }

    private void ApplyBackgroundPause()
    {
        if (!pauseWhenRunning || pauseActionInProgress || !gameplayOverlay.activeInHierarchy ||
            gameManager == null || !gameManager.IsRunning) return;
        pauseWhenRunning = false;
        PauseGame();
    }

    private void HandleBack()
    {
        if (!IsReady || BalloonDogSceneFlow.IsBusy || menuLaunchInProgress || pauseActionInProgress) return;
        if (legendaryDialog != null) CloseLegendaryDialog();
        else if (missionsPopup != null && missionsPopup.activeInHierarchy) CloseMissionsPopup();
        else if (currencyStoreOpen) ReturnFromCurrencyPacks();
        else if (privacyScreen.activeInHierarchy)
        {
            var dialog = privacyScreen.transform.Find("PrivacyContent/DeleteDialog");
            if (dialog != null) Destroy(dialog.gameObject);
            else ShowSettingsFromPrivacy();
        }
        else if (settingsScreen.activeInHierarchy)
        {
            if (languageContent != null && languageContent.activeInHierarchy) ShowLanguages(false);
            else CloseSettings();
        }
        else if (marketScreen.activeInHierarchy || skinsScreen.activeInHierarchy) ShowMainScreen();
        else if (pauseScreen.activeInHierarchy) ResumeGame();
        else if (resultScreen.activeInHierarchy) ReturnFromResult();
        else if (gameplayOverlay.activeInHierarchy) PauseGame();
        else if (mainScreen.activeInHierarchy) Application.Quit();
    }

    private void Update()
    {
        if (!IsReady || !BalloonDogOnline.Ready) return;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (pauseWhenRunning) ApplyBackgroundPause();
        else if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) HandleBack();
        while (resultAdCallbacks.TryDequeue(out System.Action adCallback)) adCallback();
        if (gameManager == null)
        {
            gameManager = GameManager.Instance ?? FindAnyObjectByType<GameManager>();
            if (gameManager != null)
            {
                gameManager.GameEnded -= HandleGameEnded;
                gameManager.GameEnded += HandleGameEnded;
            }
        }

        if (scoreController == null)
        {
            scoreController = FindAnyObjectByType<ScoreController>();
        }

        if (!currencyStoreOpen && gameManager != null && gameManager.IsResultFinalized &&
            resultScreen != null && !resultScreen.activeSelf)
        {
            HandleGameEnded();
        }

        // Wallet and skin updates arrive through BalloonDogEconomy.Changed.
        RefreshGameplayStats();
        UpdateMissionsPopup();
        BalloonDogScores.Tick();
        UpdateToast();
    }

    private void ResolveReferences()
    {
        menuController = FindAnyObjectByType<MainMenuController>();
        gameManager = GameManager.Instance ?? FindAnyObjectByType<GameManager>();
        scoreController = FindAnyObjectByType<ScoreController>();
    }

    private void DisableLegacyPanels()
    {
        string[] panelNames =
        {
            "MainMenuPanel",
            "SettingsPanel",
            "GameOverPanel",
            "EndPanel",
            "PausePanel",
            "PauseButton",
            "ScoreText"
        };

        foreach (string panelName in panelNames)
        {
            GameObject legacyObject = FindNamedSceneObject(panelName);
            if (legacyObject != null)
            {
                legacyObject.SetActive(false);
            }
        }
    }

    private static void DisableWorldLabels()
    {
        SetActive(FindNamedSceneObject("FLOW_WorldLabel"), false);
        SetActive(FindNamedSceneObject("FINISH_WorldLabel"), false);
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule));
        eventSystem.transform.SetAsLastSibling();
    }

    private void BuildInterface()
    {
        GameObject canvasObject = new GameObject(
            "BalloonDogModernCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 2348f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        safeRoot = CreateRect("SafeArea", canvasObject.transform);
        Stretch(safeRoot);
        safeRoot.gameObject.AddComponent<BalloonDogSafeArea>();

        BuildMainScreen();
        BuildMissionsPopup();
        BuildMarketScreen();
        coinPacksScreen = BuildCurrencyPacksScreen(false);
        gemPacksScreen = BuildCurrencyPacksScreen(true);
        BuildSkinsScreen();
        BuildSettingsScreen();
        BuildPrivacyScreen();
        BuildResultScreen();
        RefreshResultTitleArtwork();
        BuildPauseScreen();
        BuildGameplayOverlay();
        BuildToast();
        BindCurrencyCounters();
        BindMenuClicks(safeRoot);

        HideAllScreens();
    }

    private static void BindMenuClicks(Transform root)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            button.onClick.RemoveListener(GameAudioController.PlayMenuClick);
            if (button.GetComponent<BalloonDogDirectPressButton>() != null &&
                button.GetComponentInParent<BalloonDogPackWallet>(true) != null) continue;
            button.onClick.AddListener(GameAudioController.PlayMenuClick);
        }
    }

    private void BuildMainScreen()
    {
        mainScreen = CreateScreen(
            "ModernMainScreen",
            new Color(0.39f, 0.07f, 0.98f, 1f),
            new Color(0.32f, 0.05f, 0.91f, 1f));

        coinText = CreatePillText(
            mainScreen.transform,
            "MainTokens",
            "0",
            new Vector2(-365f, 1030f),
            new Vector2(290f, 92f),
            new Color(0.25f, 0.03f, 0.67f, 0.95f),
            Gold);
        BalloonDogBalloonThemeRuntime.StyleWalletCounter((RectTransform)coinText.transform.parent, coinText, false);
        CreateGemCounter(mainScreen.transform, "MainGems");

        CreateButton(
            mainScreen.transform,
            "MainSettingsButton",
            string.Empty,
            new Vector2(430f, 1030f),
            new Vector2(105f, 105f),
            new Color(0.25f, 0.03f, 0.67f, 0.95f),
            Color.white,
            () => ShowSettingsScreen(SettingsReturnTarget.Main),
            48f);

        TMP_Text title = CreateText(
            mainScreen.transform,
            "MainTitle",
            "BALLOON DOG",
            new Vector2(0f, 790f),
            new Vector2(920f, 160f),
            82f,
            Color.white,
            FontStyles.Bold,
            TextAlignmentOptions.Center);
        AddTextShadow(title, new Color(0.12f, 0.01f, 0.30f, 0.9f), new Vector2(5f, -6f));

        mainBestText = CreatePillText(
            mainScreen.transform,
            "MainBest",
            "BEST  0",
            new Vector2(0f, 610f),
            new Vector2(340f, 76f),
            new Color(0.22f, 0.02f, 0.60f, 0.72f),
            new Color(0.89f, 0.83f, 1f, 1f));

        CreateResourceImage(
            mainScreen.transform,
            "FigmaMainButtons",
            "ModernUI/MainButtons",
            new Vector2(0f, -760f),
            new Vector2(760f, 207f));
        CreateTransparentButton(
            mainScreen.transform,
            "ModernPlayButton",
            new Vector2(-100f, -760f),
            new Vector2(545f, 190f),
            StartGame);
        CreateTransparentButton(
            mainScreen.transform,
            "QuickMarketButton",
            new Vector2(290f, -760f),
            new Vector2(180f, 190f),
            ShowMarketScreen);

        CreateResourceImage(
            mainScreen.transform,
            "FigmaMiscButtons",
            "ModernUI/MiscButtons",
            new Vector2(0f, -1010f),
            new Vector2(440f, 133f));
        CreateTransparentButton(
            mainScreen.transform,
            "MarketNavButton",
            new Vector2(-80f, -1010f),
            new Vector2(170f, 125f),
            ShowMarketScreen);
        CreateTransparentButton(
            mainScreen.transform,
            "SkinsNavButton",
            new Vector2(85f, -1010f),
            new Vector2(170f, 125f),
            ShowSkinsScreen);

        Button privacyButton = CreateButton(
            mainScreen.transform,
            "PrivacyLinkButton",
            "PRIVACY",
            new Vector2(0f, -1125f),
            new Vector2(280f, 58f),
            new Color(1f, 1f, 1f, 0.04f),
            new Color(0.84f, 0.78f, 1f, 1f),
            ShowPrivacyFromMain,
            22f);
        RemoveButtonShadow(privacyButton);
        mainScreen.AddComponent<BalloonDogMenuShowcase>();
    }

    private void CreateBalloonDogPreview(Transform parent)
    {
        RectTransform card = CreateCard(
            parent,
            "EquippedSkinPreview",
            new Vector2(0f, 45f),
            new Vector2(650f, 465f),
            new Color(0.055f, 0.035f, 0.14f, 0.92f),
            new Color(0.50f, 0.22f, 1f, 0.60f));

        CreateImage(
            card,
            "PreviewGlow",
            new Vector2(0f, 40f),
            new Vector2(330f, 330f),
            new Color(0.46f, 0.18f, 1f, 0.18f),
            true);

        Color bodyColor = BalloonDogEconomy.EquippedSkin.PrimaryColor;
        Image body = CreateImage(card, "DogBody", new Vector2(-20f, 45f), new Vector2(245f, 125f), bodyColor, false);
        Image head = CreateImage(card, "DogHead", new Vector2(135f, 85f), new Vector2(125f, 125f), bodyColor, true);
        Image frontLeg = CreateImage(card, "DogFrontLeg", new Vector2(60f, -45f), new Vector2(58f, 135f), bodyColor, false);
        Image backLeg = CreateImage(card, "DogBackLeg", new Vector2(-105f, -45f), new Vector2(58f, 135f), bodyColor, false);
        Image tail = CreateImage(card, "DogTail", new Vector2(-160f, 95f), new Vector2(42f, 140f), bodyColor, false);
        tail.rectTransform.localEulerAngles = new Vector3(0f, 0f, -42f);
        Image nose = CreateImage(card, "DogNose", new Vector2(210f, 90f), new Vector2(44f, 44f), bodyColor, true);

        menuPreviewParts.Add(body);
        menuPreviewParts.Add(head);
        menuPreviewParts.Add(frontLeg);
        menuPreviewParts.Add(backLeg);
        menuPreviewParts.Add(tail);
        menuPreviewParts.Add(nose);

        equippedNameText = CreateText(
            card,
            "EquippedSkinName",
            "EQUIPPED  •  CLASSIC",
            new Vector2(0f, -175f),
            new Vector2(560f, 55f),
            28f,
            Gold,
            FontStyles.Bold,
            TextAlignmentOptions.Center);
    }

    private void BuildMarketScreen()
    {
        marketScreen = CreateScreen(
            "ModernMarketScreen",
            new Color(0.13f, 0.44f, 0.96f, 1f),
            new Color(0.27f, 0.84f, 0.53f, 1f));

        Image capsuleBackground = CreateResourceImage(marketScreen.transform,
            "CapsuleMarketBackground", "MarketUI/CapsuleMachine/Background",
            Vector2.zero, new Vector2(1080f, 2348f));
        Stretch(capsuleBackground.rectTransform);
        capsuleBackground.preserveAspect = false;
        Transform marketPattern = marketScreen.transform.Find("FigmaPattern");
        if (marketPattern != null) marketPattern.gameObject.SetActive(false);

        CreateTopBar(marketScreen.transform, "Market",
            () => ShowSettingsScreen(SettingsReturnTarget.Main));
        // Leave the wallet and settings anchored to the safe area.
        RectTransform body = CreateRect("MarketBody", marketScreen.transform);
        Stretch(body);
        body.gameObject.AddComponent<BalloonDogMarketFit>();
        CreateMarketFontText(body, "MarketTitle", "MARKET",
            new Vector2(0f, 825f), new Vector2(750f, 170f), 112f);
        CreatePauseTitleAccents(body, 825f);

        marketSkinsTabButton = CreateMarketArtworkButton(
            body, "MarketSkinsTabButton", "SKINS",
            new Vector2(-265f, 645f), new Vector2(525f, 225f),
            () => ShowMarketTab(true), 60f);
        marketExtrasTabButton = CreateMarketArtworkButton(
            body, "MarketExtrasTabButton", "EXTRAS",
            new Vector2(265f, 645f), new Vector2(525f, 225f),
            () => ShowMarketTab(false), 60f);

        RectTransform shelves = CreateCard(
            body, "MarketShelvesCard",
            new Vector2(0f, -115f), new Vector2(910f, 1260f),
            MenuBlueDark, new Color(0.32f, 0.87f, 1f, 0.68f));

        RectTransform skinPanel = CreateRect("MarketSkinOffersPanel", shelves);
        SetRect(skinPanel, new Vector2(0f, -10f), new Vector2(850f, 1160f));
        marketSkinOffersPanel = skinPanel.gameObject;
        marketSkinOffersPanel.AddComponent<UiPanelAnimator>();
        BuildLockedSkinMarketGrid(skinPanel);

        RectTransform extrasPanel = CreateRect("MarketExtrasPanel", shelves);
        SetRect(extrasPanel, new Vector2(0f, -10f), new Vector2(850f, 1160f));
        marketExtrasPanel = extrasPanel.gameObject;
        marketExtrasPanel.AddComponent<UiPanelAnimator>();
        BuildMarketExtras(extrasPanel);

        Button home = CreateMarketArtworkButton(
            body, "MarketClose", "HOME",
            new Vector2(-270f, -885f), new Vector2(530f, 230f),
            ShowMainScreen, 61f);
        Image homeIcon = CreateResourceImage(home.transform, "HomeIcon",
            "Market/HomeIcon", new Vector2(-148f, 5f), new Vector2(78f, 78f));
        homeIcon.sprite = GetMarketHomeIconSprite();
        Text homeLabel = home.GetComponentInChildren<Text>(true);
        homeLabel.alignment = TextAnchor.MiddleLeft;
        homeLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        homeLabel.verticalOverflow = VerticalWrapMode.Overflow;
        homeLabel.rectTransform.anchoredPosition = new Vector2(82f, 5f);
        homeLabel.rectTransform.sizeDelta = new Vector2(340f, 150f);
        Button collection = CreateMarketArtworkButton(
            body, "MarketSkins", "COLLECTION",
            new Vector2(270f, -885f), new Vector2(530f, 230f),
            ShowSkinsScreen, 46f);
        Image collectionIcon = CreateResourceImage(
            collection.transform, "CollectionCardsIcon",
            "Market/CollectionBook", new Vector2(-158f, -2f),
            new Vector2(97f, 97f));
        collectionIcon.sprite = GetMarketEmbeddedIconSprite(
            "Market/CollectionCardsIconPngBase64", "MarketCollectionCardsIcon");
        Text collectionLabel = collection.GetComponentInChildren<Text>(true);
        collectionLabel.alignment = TextAnchor.MiddleLeft;
        collectionLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        collectionLabel.verticalOverflow = VerticalWrapMode.Overflow;
        collectionLabel.rectTransform.anchoredPosition = new Vector2(69f, 4f);
        collectionLabel.rectTransform.sizeDelta = new Vector2(340f, 150f);

        ShowMarketTab(true);
        ApplyMarketTitanFont();
    }

    private void ApplyMarketTitanFont()
    {
        if (marketScreen == null) return;
        foreach (TMP_Text label in marketScreen.GetComponentsInChildren<TMP_Text>(true))
            BalloonDogTitanFont.Apply(label);
    }

    private Button CreateMarketArtworkButton(
        Transform parent, string name, string label, Vector2 position,
        Vector2 size, UnityAction action, float fontSize)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, size);
        Image artwork = rect.gameObject.AddComponent<Image>();
        BalloonDogMenuArtwork.ApplyButtonBackground(artwork, false);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = artwork;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.78f, 0.84f, 0.92f, 1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        if (action != null) button.onClick.AddListener(action);
        rect.gameObject.AddComponent<MenuPressScale>();

        CreateMarketFontText(rect, "Label", label,
            Vector2.zero, size - new Vector2(40f, 20f), fontSize);
        return button;
    }

    private Text CreateMarketFontText(
        Transform parent, string name, string content, Vector2 position,
        Vector2 size, float fontSize)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, size);
        Text label = rect.gameObject.AddComponent<Text>();
        marketTranslations[label] = content;
        label.font = BalloonDogTitanFont.Source;
        label.resizeTextMaxSize = Mathf.RoundToInt(fontSize);
        SetMarketText(label, content);
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    // The supplied SVG is rasterized to a transparent PNG so it can be used
    // without adding Unity's optional SVG package.
    private static Sprite GetMarketHomeIconSprite()
    {
        return GetMarketEmbeddedIconSprite(
            "Market/HomeIconPngBase64", "MarketHomeIcon");
    }

    private static Sprite GetMarketEmbeddedIconSprite(
        string key, string textureName)
    {
        if (ResourceSprites.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        TextAsset encoded = Resources.Load<TextAsset>(key);
        if (encoded == null)
        {
            Debug.LogWarning("Market icon resource is missing: " + key);
            return null;
        }

        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(System.Convert.FromBase64String(encoded.text.Trim())))
            return null;

        texture.name = textureName;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Sprite sprite = Sprite.Create(texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f);
        ResourceSprites[key] = sprite;
        return sprite;
    }

    private void BuildLockedSkinMarketGrid(Transform parent)
    {
        parent.gameObject.AddComponent<BalloonDogCaseOpening>().Build();
    }

    private static Color GetRarityLabelColor(BalloonDogSkinRarity rarity) => rarity switch
    {
        BalloonDogSkinRarity.Uncommon => new Color32(137, 222, 169, 255),
        BalloonDogSkinRarity.Rare => new Color32(119, 208, 247, 255),
        BalloonDogSkinRarity.Epic => new Color32(205, 160, 250, 255),
        BalloonDogSkinRarity.Legendary => new Color32(255, 202, 109, 255),
        _ => new Color32(190, 204, 221, 255)
    };

    private static void CreateLockedSkinSlot(
        Transform parent,
        int index,
        string rarity,
        Color fill,
        Color outline,
        Vector2 position)
    {
        RectTransform card = CreateRect("MarketSkinSlot_" + (index + 1), parent);
        SetRect(card, position, new Vector2(250f, 190f));

        string backgroundPath;
        switch (index / 3)
        {
            case 0: backgroundPath = "Market/RarityCommon"; break;
            case 1: backgroundPath = "Market/RarityUncommon"; break;
            case 2: backgroundPath = "Market/RarityRare"; break;
            case 3: backgroundPath = "Market/RarityEpic"; break;
            default: backgroundPath = "Market/RarityLegendary"; break;
        }

        // The supplied PNG includes its own edge, gloss and shadow.
        Image background = card.gameObject.AddComponent<Image>();
        background.sprite = GetResourceSprite(backgroundPath);
        background.type = Image.Type.Simple;
        background.color = Color.white;
        background.raycastTarget = false;

        // Keep one light silhouette behind the question mark.
        CreateBalloonDogSilhouette(
            card, new Vector2(-4f, 24f),
            new Color(0.62f, 0.78f, 0.76f, 0.76f), 0.72f);

        Image mysteryMark = CreateResourceImage(
            card, "MysteryMark", "Market/MysteryQuestion",
            new Vector2(0f, 25f), new Vector2(94f, 112f));
        mysteryMark.color = new Color(1f, 1f, 1f, 0.82f);

        CreateText(
            card,
            "RarityLabel",
            rarity,
            new Vector2(0f, -67f),
            new Vector2(220f, 32f),
            18f,
            Color.white,
            FontStyles.Bold,
            TextAlignmentOptions.Center);
    }

    private static void CreateBalloonDogSilhouette(
        Transform parent,
        Vector2 center,
        Color color,
        float scale)
    {
        Image body = CreateImage(
            parent,
            "DogSilhouetteBody",
            center + new Vector2(-7f, 8f) * scale,
            new Vector2(116f, 58f) * scale,
            color,
            false);
        Image head = CreateImage(
            parent,
            "DogSilhouetteHead",
            center + new Vector2(58f, 25f) * scale,
            Vector2.one * 58f * scale,
            color,
            true);
        Image frontLeg = CreateImage(
            parent,
            "DogSilhouetteFrontLeg",
            center + new Vector2(30f, -30f) * scale,
            new Vector2(21f, 54f) * scale,
            color,
            false);
        Image backLeg = CreateImage(
            parent,
            "DogSilhouetteBackLeg",
            center + new Vector2(-42f, -30f) * scale,
            new Vector2(21f, 54f) * scale,
            color,
            false);
        Image tail = CreateImage(
            parent,
            "DogSilhouetteTail",
            center + new Vector2(-72f, 30f) * scale,
            new Vector2(17f, 62f) * scale,
            color,
            false);
        tail.rectTransform.localEulerAngles = new Vector3(0f, 0f, -42f);

        body.raycastTarget = false;
        head.raycastTarget = false;
        frontLeg.raycastTarget = false;
        backLeg.raycastTarget = false;
        tail.raycastTarget = false;
    }

    private void BuildMarketExtras(Transform parent)
    {
        CreateStoreOfferCard(
            parent,
            "CoinsOffer",
            "COINS",
            new Vector2(-270f, 280f),
            "Card_Coins",
            "Icon_Coins");
        CreateStoreOfferCard(
            parent,
            "GemsOffer",
            "GEMS",
            new Vector2(270f, 280f),
            "Card_Gems",
            "Icon_Gems");
        CreateStoreOfferCard(
            parent,
            "NoAdsOffer",
            "NO ADS",
            new Vector2(-270f, -280f),
            "Card_AdsOff",
            "Icon_AdsOff");
        CreateStoreOfferCard(
            parent,
            "WatchAdOffer",
            "WATCH AD",
            new Vector2(270f, -280f),
            "Card_WatchAd",
            "Icon_WatchAdGems");
    }

    private void CreateStoreOfferCard(
        Transform parent,
        string objectName,
        string title,
        Vector2 position,
        string cardResource,
        string iconResource)
    {
        // Every offer uses the same clickable and visible 530 x 530 square,
        // regardless of the source art's transparent padding.
        Vector2 offerCardSize = new Vector2(530f, 530f);
        RectTransform card = CreateRect(objectName, parent);
        SetRect(card, position, offerCardSize);

        Image cardImage = card.gameObject.AddComponent<Image>();
        cardImage.sprite = GetRoundedSprite();
        cardImage.type = Image.Type.Sliced;
        // Keep the shared 530 x 530 hit area but hide the flat square backing.
        // Only the identically sized rounded artwork remains visible.
        cardImage.color = Color.clear;
        cardImage.raycastTarget = true;

        // Animate artwork/content inside a stationary hit target.
        RectTransform pressContent = CreateRect("PressContent", card);
        SetRect(pressContent, Vector2.zero, offerCardSize);

        // Trim transparent source padding, then give every visible card the
        // same centered 494 x 494 area inside its 530 x 530 hit area.
        bool isWatchAd = cardResource == "Card_WatchAd";
        // Reuse the existing green card backing; the Starter Pack offer itself is gone.
        string artworkResource = isWatchAd ? "Card_StarterPack" : cardResource;
        Sprite cardSprite = GetCenteredStoreCardSprite("MarketUI/Extras/" + artworkResource);
        if (cardSprite != null)
        {
            RectTransform artworkRect = CreateRect("CardArtwork", pressContent);
            SetRect(artworkRect, Vector2.zero, offerCardSize - Vector2.one * 36f);
            Image artwork = artworkRect.gameObject.AddComponent<Image>();
            artwork.sprite = cardSprite;
            artwork.type = Image.Type.Simple;
            artwork.preserveAspect = false;
            artwork.color = Color.white;
            artwork.raycastTarget = false;
        }

        Button cardButton = card.gameObject.AddComponent<BalloonDogStoreCardButton>();
        cardButton.targetGraphic = cardImage;
        cardButton.transition = Selectable.Transition.None;
        cardButton.navigation = new Navigation { mode = Navigation.Mode.None };
        if (cardResource == "Card_Coins" || cardResource == "Card_Gems")
            cardButton.onClick.AddListener(() => ShowCurrencyPacks(cardResource == "Card_Gems"));
        else if (isWatchAd)
            cardButton.onClick.AddListener(WatchAdForGems);
        else
            cardButton.onClick.AddListener(
                () => ShowToast(BalloonDogLanguage.Translate(title) + " · " + BalloonDogLanguage.Translate("PURCHASE COMING SOON")));

        string price = cardResource == "Card_AdsOff" ? "$1.99" : null;
        bool hasPrice = price != null;

        Image icon = CreateResourceImage(
            pressContent,
            "OfferIcon",
            "MarketUI/Extras/" + iconResource,
            new Vector2(0f, isWatchAd ? 6f : hasPrice ? 105f : 57f),
            isWatchAd ? new Vector2(300f, 300f)
                : cardResource == "Card_Coins" || cardResource == "Card_Gems"
                    ? new Vector2(180f, 180f) : new Vector2(155f, 155f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Text titleText = CreateMarketFontText(
            pressContent, "OfferTitle", title,
            new Vector2(0f, isWatchAd ? 174f : hasPrice ? -30f : -97f),
            new Vector2(382f, 74f), isWatchAd ? 46f : 41f);
        titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
        titleText.verticalOverflow = VerticalWrapMode.Overflow;
        AddGraphicShadow(titleText, new Color(0.03f, 0.12f, 0.28f, 0.72f),
            new Vector2(0f, -3f));

        if (isWatchAd)
        {
            Text rewardText = CreateMarketFontText(
                pressContent, "RewardText", "+5 GEMS",
                new Vector2(0f, -165f), new Vector2(382f, 80f), 48f);
            rewardText.horizontalOverflow = HorizontalWrapMode.Overflow;
            rewardText.alignment = TextAnchor.MiddleCenter;
            AddGraphicShadow(rewardText,
                new Color(0.03f, 0.12f, 0.28f, 0.72f), new Vector2(0f, -3f));
        }

        if (hasPrice)
        {
            Text priceText = CreateMarketFontText(
                pressContent, "OfferPrice", price,
                new Vector2(0f, -158f),
                new Vector2(400f, 70f), 37f);
            priceText.horizontalOverflow = HorizontalWrapMode.Overflow;
            priceText.verticalOverflow = VerticalWrapMode.Overflow;
            AddGraphicShadow(priceText, new Color(0.03f, 0.12f, 0.28f, 0.82f),
                new Vector2(0f, -3f));
        }
        ((BalloonDogStoreCardButton)cardButton).Configure(pressContent);
    }

    private static TMP_Text CreatePackCounter(Transform parent, string name, bool gems, float x)
    {
        TMP_Text balance = CreatePillText(parent, name, "", Vector2.zero, new Vector2(290f, 96f), Color.white);
        RectTransform card = (RectTransform)balance.transform.parent;
        BalloonDogBalloonThemeRuntime.StyleWalletCounter(card, balance, gems);
        card.anchoredPosition = new Vector2(x, -8f);
        card.localScale = Vector3.one * .92f;
        return balance;
    }

    private GameObject BuildCurrencyPacksScreen(bool gems)
    {
        string currency = gems ? "GEMS" : "COINS";
        string art = "MarketUI/PackShop/" + (gems ? "Gems" : "Coins");
        GameObject screen = CreateScreen(gems ? "ModernGemPacksScreen" : "ModernCoinPacksScreen",
            new Color(.13f, .44f, .96f, 1f), new Color(.27f, .84f, .53f, 1f));
        Transform oldPattern = screen.transform.Find("FigmaPattern");
        if (oldPattern != null) oldPattern.gameObject.SetActive(false);
        RectTransform layout = CreateRect("CurrencyLayout", screen.transform);
        SetRect(layout, Vector2.zero, new Vector2(1080f, 1920f));
        layout.gameObject.AddComponent<BalloonDogSettingsFit>();
        Image artwork = CreateResourceImage(layout, "ApprovedShopArtwork", art,
            Vector2.zero, new Vector2(1080f, 1920f));
        artwork.preserveAspect = false;
        // The approved artwork contains no text. Quantities and prices remain real UI labels.
        CreateCurrencyLabel(layout, "CurrencyTitle", currency, new Vector2(471f, 145f),
            new Vector2(820f, 195f), 160f);

        TMP_Text coins = CreatePackCounter(screen.transform, gems ? "PackCoins" : "PackWallet", false, 18f);
        TMP_Text diamonds = CreatePackCounter(screen.transform, gems ? "PackWallet" : "PackGems", true, 302f);
        TMP_Text other = gems ? coins : diamonds;
        var counter = screen.AddComponent<BalloonDogPackWallet>();
        counter.Configure(gems ? diamonds : coins, gems, layout, other);
        BindCurrencyCounter(other, !gems);

        // Coin bundles retain their existing gem costs and conversion rate.
        int[] gemAmounts = gems ? new[] { 50, 110, 250, 550, 1200 } : new[] { 50, 150, 350, 750, 1600 };
        string[] prices = { "$0.49", "$0.99", "$1.99", "$3.99", "$7.99" };
        Vector2[] quantityCentres = { new Vector2(260f, 535f), new Vector2(681f, 535f),
            new Vector2(260f, 1024f), new Vector2(681f, 1024f), new Vector2(669f, 1314f) };
        Rect[] priceFaces = { new Rect(94f, 578f, 337f, 104f), new Rect(514f, 578f, 337f, 104f),
            new Rect(94f, 1066f, 337f, 104f), new Rect(514f, 1066f, 337f, 104f),
            new Rect(488f, 1366f, 367f, 114f) };
        for (int i = 0; i < gemAmounts.Length; i++)
        {
            int gemAmount = gemAmounts[i];
            Vector2 origin = CurrencyPoint(priceFaces[i].center);
            int quantity = gems ? gemAmount : BalloonDogEconomy.ScaleCoins(gemAmount * 10);
            CreateCurrencyLabel(layout, currency + "PackAmount" + (i + 1),
                quantity.ToString("N0", System.Globalization.CultureInfo.InvariantCulture),
                quantityCentres[i], new Vector2(i == 4 ? 495f : 440f, 125f), 98f);
            CreateCurrencyArtworkButton(layout, currency + "Pack" + (i + 1), priceFaces[i],
                gems ? prices[i] : gemAmount.ToString(), 70f, !gems, () =>
                {
                    if (gems)
                    {
                        ShowToast(BalloonDogLanguage.CurrencyAmount(quantity, currency) + " - " + BalloonDogLanguage.Translate("PURCHASE COMING SOON"));
                        return;
                    }

                    counter.SetOrigin(origin);
                    if (BalloonDogEconomy.TryBuyCoins(gemAmount, quantity)) return;
                    if (BalloonDogEconomy.Gems < gemAmount)
                        SwitchCurrencyPacks(true);
                    else
                        ShowToast(BalloonDogLanguage.Translate("COIN LIMIT REACHED"));
                });
        }
        CreateMarketArtworkButton(layout, "BackToExtras", "BACK",
            new Vector2(0f, -870f), new Vector2(530f, 150f), ReturnFromCurrencyPacks, 61f);
        return screen;
    }

    // The design reference uses top-left pixel coordinates on a 941 x 1672 canvas.
    private static Vector2 CurrencyPoint(Vector2 pixel) =>
        new Vector2((pixel.x / 941f - .5f) * 1080f, (.5f - pixel.y / 1672f) * 1920f);

    private static TMP_Text CreateCurrencyLabel(Transform parent, string name, string value,
        Vector2 pixelCentre, Vector2 size, float fontSize)
    {
        TMP_Text label = CreatePauseText(parent, name, value, CurrencyPoint(pixelCentre), size,
            fontSize, Color.white, TextAlignmentOptions.Center);
        label.enableAutoSizing = true;
        label.fontSizeMax = fontSize;
        label.fontSizeMin = fontSize * .45f;
        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        label.outlineColor = new Color(.015f, .045f, .20f, 1f);
        label.outlineWidth = .22f;
        return label;
    }

    private static void CreateCurrencyArtworkButton(Transform parent, string name,
        Rect sourceRect, string value, float fontSize, bool costsGems, UnityAction action)
    {
        RectTransform hit = CreateRect(name, parent);
        Vector2 size = new Vector2(sourceRect.width / 941f * 1080f, sourceRect.height / 1672f * 1920f);
        SetRect(hit, CurrencyPoint(sourceRect.center), size);
        RectTransform face = CreateRect("PressContent", hit);
        SetRect(face, Vector2.zero, size);
        // Keep the painted button and its highlight stationary. A feathered tint
        // provides feedback without drawing a second, offset copy of the artwork.
        Graphic overlay = face.gameObject.AddComponent<BalloonDogShopPriceFace>();
        overlay.color = new Color(.32f, .12f, 0f, .18f);
        overlay.raycastTarget = false;
        TMP_Text label = CreateCurrencyLabel(face, "PackPrice", value, new Vector2(470.5f, 836f),
            size - new Vector2(20f, 8f), fontSize);
        if (costsGems)
        {
            float halfWidth = label.GetPreferredValues(value).x * .5f;
            label.rectTransform.anchoredPosition = new Vector2(42f, 0f);
            CreateResourceImage(label.transform, "GemIcon", "MarketUI/Extras/Icon_Gems",
                new Vector2(-halfWidth - 46f, 0f), new Vector2(76f, 76f));
        }
        Button button = hit.gameObject.AddComponent<Button>();
        button.targetGraphic = overlay;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
        BalloonDogDirectPressButton press = hit.gameObject.AddComponent<BalloonDogDirectPressButton>();
        press.Configure(button, face, new Vector2(.15f, .49f), true);
        press.UseFaceOverlay(overlay, label.rectTransform);
    }

    private void BindCurrencyCounters()
    {
        BindCurrencyCounter(coinText, false);
        foreach (BalloonDogCoinLabel marker in safeRoot.GetComponentsInChildren<BalloonDogCoinLabel>(true))
            BindCurrencyCounter(marker.GetComponent<TMP_Text>(), false);
        foreach (BalloonDogGemLabel marker in safeRoot.GetComponentsInChildren<BalloonDogGemLabel>(true))
            BindCurrencyCounter(marker.GetComponent<TMP_Text>(), true);
        BindCurrencyCounter(gameplayRunCoinsText, false);
        BindCurrencyCounter(resultRewardText, false);
        BindCurrencyCounter(pauseTokenText, false);
    }

    private void BindCurrencyCounter(TMP_Text label, bool gems)
    {
        if (label == null) return;
        RectTransform card = label.transform.parent as RectTransform;
        if (card == null || card.Find("CurrencyHitTarget") != null) return;
        // A separate transparent hit surface survives recurring visual theme passes.
        RectTransform hit = CreateRect("CurrencyHitTarget", card);
        Stretch(hit);
        Image surface = hit.gameObject.AddComponent<Image>();
        surface.color = new Color(1f, 1f, 1f, .001f);
        surface.raycastTarget = true;
        Button button = hit.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => SwitchCurrencyPacks(gems));
    }

    private void SwitchCurrencyPacks(bool gems)
    {
        // Crossing back to the first shop clears the shortcut history.
        if (currencyStoreOpen)
            returnPackIsGems = returnPackIsGems == gems ? (bool?)null : !gems;
        ShowCurrencyPacks(gems);
    }

    private void ShowCurrencyPacks(bool gems)
    {
        GameObject destination = gems ? gemPacksScreen : coinPacksScreen;
        if (destination == null) return;
        if (!currencyStoreOpen)
        {
            returnPackIsGems = null;
            currencyReturnScreen = null;
            foreach (GameObject screen in new[] { mainScreen, marketScreen, skinsScreen, settingsScreen,
                privacyScreen, resultScreen, pauseScreen })
                if (screen != null && screen.activeSelf) { currencyReturnScreen = screen; break; }
            currencyReturnGameplay = gameplayOverlay != null && gameplayOverlay.activeSelf;
            currencyReturnTimeScale = Time.timeScale;
            currencyPausedRun = currencyReturnGameplay && Time.timeScale > 0f;
            if (currencyPausedRun)
            {
                currencyPreviousAudioPause = AudioListener.pause;
                menuController ??= FindAnyObjectByType<MainMenuController>();
                menuController?.SetGameplayPaused(true);
                GameAudioController.SetPaused(true);
                Time.timeScale = 0f;
            }
            currencyStoreOpen = true;
        }
        HideAllScreens();
        SetActive(gameplayOverlay, false);
        SetActive(destination, true);
    }

    private void ReturnFromCurrencyPacks()
    {
        if (returnPackIsGems.HasValue)
        {
            bool gems = returnPackIsGems.Value;
            returnPackIsGems = null;
            ShowCurrencyPacks(gems);
            return;
        }
        HideAllScreens();
        SetActive(gameplayOverlay, currencyReturnGameplay);
        if (currencyReturnScreen != null)
        {
            SetActive(currencyReturnScreen, true);
            if (currencyReturnScreen == pauseScreen) pauseAnimator?.PlayShow();
        }
        else if (!currencyReturnGameplay)
        {
            SetActive(marketScreen, true);
            ShowMarketTab(false);
        }
        currencyStoreOpen = false;
        currencyReturnScreen = null;
        RestoreCurrencyRunState();
        RefreshPersistentViews();
    }

    private void RestoreCurrencyRunState()
    {
        if (!currencyPausedRun) return;
        currencyPausedRun = false;
        menuController?.SetGameplayPaused(false);
        GameAudioController.SetPaused(currencyPreviousAudioPause);
        Time.timeScale = currencyReturnTimeScale;
    }

    private static Sprite GetCenteredStoreCardSprite(string path)
    {
        string key = path + "#CenteredVisibleBounds";
        if (ResourceSprites.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        Texture2D source = Resources.Load<Texture2D>(path);
        if (source == null) return null;

        // Imported textures need not have Read/Write enabled. A temporary GPU
        // copy lets us measure alpha without changing any importer settings.
        RenderTexture previous = RenderTexture.active;
        RenderTexture temporary = RenderTexture.GetTemporary(
            source.width, source.height, 0, RenderTextureFormat.ARGB32);
        Texture2D readable = null;
        try
        {
            Graphics.Blit(source, temporary);
            RenderTexture.active = temporary;
            readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            readable.Apply();

            Color32[] pixels = readable.GetPixels32();
            int minX = source.width, minY = source.height, maxX = -1, maxY = -1;
            for (int y = 0; y < source.height; y++)
            {
                for (int x = 0; x < source.width; x++)
                {
                    // Ignore faint drop-shadow fringes when measuring the face.
                    if (pixels[y * source.width + x].a < 128) continue;
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }
            if (maxX < minX || maxY < minY) return GetResourceSprite(path);

            Sprite sprite = Sprite.Create(source,
                new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = path.Replace('/', '_') + "_Centered";
            ResourceSprites[key] = sprite;
            return sprite;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);
            if (readable != null) Object.Destroy(readable);
        }
    }

    private static Color GetStoreOfferCardColor(string cardResource)
    {
        switch (cardResource)
        {
            case "Card_Coins":
                return new Color(0.93f, 0.56f, 0.05f, 1f);
            case "Card_Gems":
                return new Color(0.045f, 0.26f, 0.60f, 1f);
            case "Card_AdsOff":
                return new Color(0.48f, 0.20f, 0.76f, 1f);
            case "Card_WatchAd":
                return new Color(0.16f, 0.63f, 0.34f, 1f);
            default:
                return Color.white;
        }
    }

    private void ShowMarketTab(bool showSkins)
    {
        if (marketSkinOffersPanel == null || marketExtrasPanel == null)
            return;

        marketSkinOffersPanel.SetActive(showSkins);
        marketExtrasPanel.SetActive(!showSkins);

        // Keep the dark shelf behind the skins grid, but let Extras cards
        // float directly over the market background.
        Transform shelvesTransform = marketScreen != null
            ? marketScreen.transform.Find("MarketBody/MarketShelvesCard")
            : null;
        if (shelvesTransform != null)
        {
            Image shelvesImage = shelvesTransform.GetComponent<Image>();
            if (shelvesImage != null)
            {
                shelvesImage.enabled = false; // The case provides its own glossy artwork.
            }
        }

        SetMarketTabAppearance(marketSkinsTabButton, showSkins);
        SetMarketTabAppearance(marketExtrasTabButton, !showSkins);
    }

    private static void SetMarketTabAppearance(Button tab, bool selected)
    {
        if (tab == null) return;
        RectTransform rect = tab.transform as RectTransform;
        rect.sizeDelta = selected ? new Vector2(525f, 225f)
            : new Vector2(500f, 200f);
        Image image = tab.GetComponent<Image>();
        image.color = selected ? Color.white
            : new Color(0.37f, 0.48f, 0.67f, 1f);
        Text label = tab.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            // Recenter the label after changing the selected tab's size.
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0.5f, 0.5f);
            labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            // Titan One sits optically low inside Unity's legacy Text bounds.
            labelRect.anchoredPosition = new Vector2(0f, 6f);
            labelRect.sizeDelta = rect.sizeDelta - new Vector2(36f, 30f);
            label.color = selected
                ? Color.white : new Color(0.77f, 0.87f, 0.97f, 1f);
        }
    }

    private void BuildSkinsScreen()
    {
        skinsScreen = CreateScreen("ModernSkinsScreen", MenuSkyTop, MenuSkyBottom);
        RectTransform content = CreateRect("CollectionContent", skinsScreen.transform);
        SetRect(content, Vector2.zero, new Vector2(1080f, 1920f));
        content.gameObject.AddComponent<BalloonDogSettingsFit>();

        // This screen deliberately has no balance pill; other top bars are unchanged.
        CreateButton(content, "SkinsTopButton", string.Empty,
            new Vector2(465f, 885f), new Vector2(95f, 95f), MenuBlue,
            Color.white, () => ShowSettingsScreen(SettingsReturnTarget.Main), 40f);
        CreatePauseText(content, "CollectionTitle", "COLLECTION",
            new Vector2(0f, 780f), new Vector2(750f, 140f), 96f,
            Color.white, TextAlignmentOptions.Center);
        CreatePauseTitleAccents(content, 780f);
        CreatePauseText(content, "CollectionSubtitle", "YOUR COLLECTION",
            new Vector2(0f, 625f), new Vector2(900f, 60f), 34f,
            Color.white, TextAlignmentOptions.Center);
        collectionStudio = content.gameObject.AddComponent<BalloonDogCollectionStudio>();
        BuildSkinGrid(content, false);

        collectionPreviousButton = CreateCollectionPageButton(content,
            "PreviousPage", new Vector2(-165f, -710f), true,
            () => SetCollectionPage(collectionPage - 1));
        collectionNextButton = CreateCollectionPageButton(content,
            "NextPage", new Vector2(165f, -710f), false,
            () => SetCollectionPage(collectionPage + 1));
        collectionPageLabel = CreatePauseText(content, "CollectionPage", string.Empty,
            new Vector2(0f, -710f), new Vector2(140f, 65f), 36f,
            Color.white, TextAlignmentOptions.Center);
        Button marketNav = CreatePauseActionButton(content, "CollectionMarket", "MARKET", null,
            "SettingsUI/Blue", new Vector2(-245f, -865f), new Vector2(475f, 155f),
            Cyan, MenuBlue, ShowMarketScreen, 48f, 0f);
        TMP_Text marketLabel = marketNav.GetComponentInChildren<TMP_Text>(true);
        SetRect(marketLabel.rectTransform, new Vector2(38f, 5f), new Vector2(300f, 125f));
        CreateResourceImage(marketNav.transform, "MarketIcon", "CollectionUI/MarketStorefront",
            new Vector2(-145f, 5f), new Vector2(74f, 74f));
        Button homeNav = CreatePauseActionButton(content, "CollectionHome", "HOME", null,
            "SettingsUI/Blue", new Vector2(245f, -865f), new Vector2(475f, 155f),
            Cyan, MenuBlue, ShowMainScreen, 48f, 0f);
        Image homeIcon = CreateResourceImage(homeNav.transform, "HomeIcon", "Market/HomeIcon",
            new Vector2(-115f, 5f), new Vector2(56f, 56f));
        homeIcon.sprite = GetMarketHomeIconSprite();
        TMP_Text homeLabel = homeNav.GetComponentInChildren<TMP_Text>(true);
        // Center the icon and HOME together within the enlarged button.
        SetRect(homeLabel.rectTransform, new Vector2(32f, 5f), new Vector2(230f, 125f));
        homeLabel.fontSizeMin = 18f;
        marketLabel.fontSizeMin = 22f;
        SetCollectionPage(0);
    }

    private static Button CreateCollectionPageButton(Transform parent, string name,
        Vector2 position, bool previous, UnityAction action)
    {
        Image artwork = CreateResourceImage(parent, name, "CollectionUI/PageArrow",
            position, new Vector2(215f, 130f));
        // Use the actual authored arrow button. Replacing its sprite with the
        // blank shared blue button was removing the arrow from this artwork.
        if (collectionArrowSprite == null && artwork.sprite != null)
        {
            Texture2D texture = artwork.sprite.texture;
            collectionArrowSprite = Sprite.Create(texture, new Rect(108f, 128f, 1440f, 700f),
                new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            collectionArrowSprite.name = "CollectionArrowButton";
        }
        artwork.sprite = collectionArrowSprite;
        artwork.preserveAspect = false;
        artwork.rectTransform.localScale = new Vector3(previous ? -1f : 1f, 1f, 1f);
        artwork.raycastTarget = true;
        Button button = artwork.gameObject.AddComponent<Button>();
        button.targetGraphic = artwork;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.75f, 0.82f, 0.92f, 1f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
        button.colors = colors;
        button.onClick.AddListener(action);
        return button;
    }

    private void SetCollectionPage(int page)
    {
        int pageCount = Mathf.Max(1,
            Mathf.CeilToInt(BalloonDogEconomy.CollectionSkins.Length / (float)CollectionPageSize));
        collectionPage = Mathf.Clamp(page, 0, pageCount - 1);
        foreach (SkinCardView view in skinCards)
        {
            if (!view.MarketMode && view.Card != null)
                view.Card.gameObject.SetActive(view.CollectionIndex / CollectionPageSize == collectionPage);
        }
        if (collectionPageLabel != null)
            collectionPageLabel.text = (collectionPage + 1) + " / " + pageCount;
        if (collectionPreviousButton != null)
            collectionPreviousButton.interactable = collectionPage > 0;
        if (collectionNextButton != null)
            collectionNextButton.interactable = collectionPage < pageCount - 1;
        if (collectionStudio != null) collectionStudio.SetPage(collectionPage);
    }

    private void BuildSkinGrid(Transform parent, bool marketMode)
    {
        BalloonDogSkinDefinition[] skins = BalloonDogEconomy.CollectionSkins;
        for (int index = 0; index < skins.Length; index++)
        {
            BalloonDogSkinDefinition skin = skins[index];
            int slot = index % CollectionPageSize;
            Vector2 position = new Vector2(slot % 2 == 0 ? -225f : 225f,
                385f - (slot / 2) * 415f);
            Image background = CreateResourceImage(parent, "Collection_" + skin.Id,
                "CollectionUI/SkinCard", position, new Vector2(420f, 405f));
            background.preserveAspect = false;
            RectTransform card = background.rectTransform;
            RectTransform previewRect = CreateRect("SkinPreview", card);
            SetRect(previewRect, new Vector2(0f, 94f), new Vector2(284f, 169f));
            RawImage preview = previewRect.gameObject.AddComponent<RawImage>();
            preview.raycastTarget = false;
            preview.color = Color.clear;
            collectionStudio.Register(skin.Id, preview);
            CreatePauseText(card, "SkinRarity", skin.Rarity.ToString().ToUpperInvariant(),
                new Vector2(0f, -6f), new Vector2(380f, 32f), 27f,
                GetRarityLabelColor(skin.Rarity), TextAlignmentOptions.Center);
            TMP_Text skinName = CreatePauseText(card, "SkinName", skin.DisplayName,
                new Vector2(0f, -44f), new Vector2(380f, 40f), 31f,
                Color.white, TextAlignmentOptions.Center);
            skinName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            skinName.enableAutoSizing = true;
            skinName.fontSizeMin = 16f;
            skinName.fontSizeMax = 31f;
            skinName.rectTransform.sizeDelta = new Vector2(344f, 44f);
            TMP_Text status = CreatePauseText(card, "SkinStatus", string.Empty,
                new Vector2(0f, -88f), new Vector2(380f, 32f), 23f,
                MenuGreen, TextAlignmentOptions.Center);
            // The entire card is the hit target; EQUIP is now only a text label.
            background.raycastTarget = true;
            Button action = card.gameObject.AddComponent<Button>();
            action.targetGraphic = background;
            action.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = action.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.72f, 0.78f, 0.86f, 1f);
            colors.disabledColor = new Color(0.78f, 0.82f, 0.88f, 1f);
            colors.fadeDuration = 0.08f;
            action.colors = colors;
            TMP_Text actionLabel = CreatePauseText(card, "SkinActionLabel", "EQUIP",
                new Vector2(0f, -138f), new Vector2(350f, 60f), 31f,
                Color.white, TextAlignmentOptions.Center);
            skinCards.Add(new SkinCardView
            {
                Skin = skin, MarketMode = marketMode,
                Status = status, ActionLabel = actionLabel, ActionButton = action,
                Card = card, CollectionIndex = index
            });
            string capturedSkinId = skin.Id;
            action.onClick.AddListener(() => HandleSkinAction(capturedSkinId, marketMode));
            action.onClick.AddListener(GameAudioController.PlayMenuClick);
        }
    }

    private void BuildSettingsScreen()
    {
        settingsScreen = CreatePauseThemedSettingsScreen();
        RectTransform content = CreateRect("SettingsContent", settingsScreen.transform);
        SetRect(content, Vector2.zero, new Vector2(1080f, 1920f));
        content.gameObject.AddComponent<BalloonDogSettingsFit>();
        RectTransform marker = CreateRect(SettingsLayoutMarkerName, settingsScreen.transform);
        marker.gameObject.SetActive(false);

        TMP_Text title = CreatePauseText(content, "SettingsTitle", "SETTINGS",
            new Vector2(0f, 755f), new Vector2(750f, 150f), 112f,
            Color.white, TextAlignmentOptions.Center);
        AddTextShadow(title, new Color(0.01f, 0.16f, 0.46f, 0.4f), new Vector2(0f, -5f));
        CreatePauseTitleAccents(content, 755f);
        musicToggle = CreateToggleRow(content, "MUSIC", new Vector2(0f, 500f), ToggleMusic);
        soundToggle = CreateToggleRow(content, "SFX", new Vector2(0f, 300f), ToggleSound);
        vibrationToggle = CreateToggleRow(content, "VIBRATION", new Vector2(0f, 100f), ToggleVibration);

        BuildLanguagePicker(content);

        RectTransform save = CreateRect("SettingsSaveData", content);
        SetRect(save, new Vector2(0f, -300f), new Vector2(900f, 160f));
        Image panel = save.gameObject.AddComponent<Image>();
        panel.sprite = GetRoundedSprite();
        panel.type = Image.Type.Sliced;
        panel.color = new Color(0.1f, 0.63f, 0.83f, 0.65f);
        panel.raycastTarget = false;
        CreateResourceImage(save, "SaveIcon", "SettingsUI/cloud", new Vector2(-340f, 0f), new Vector2(85f, 85f));
        CreatePauseText(save, "SaveLabel", "SAVE DATA", new Vector2(-65f, 0f), new Vector2(400f, 100f), 44f, Color.white, TextAlignmentOptions.Left);
        FitLanguageText(CreatePauseText(save, "SaveValue", "DEVICE + CLOUD", new Vector2(275f, 0f), new Vector2(280f, 100f), 30f, Color.white, TextAlignmentOptions.Center));

        CreatePauseActionButton(content, "SettingsPrivacyButton", "PRIVACY NOTICE",
            "SettingsUI/shield-lock-outline", "SettingsUI/Blue",
            new Vector2(0f, -500f), new Vector2(900f, 160f), Cyan, MenuBlue,
            ShowPrivacyScreen, 44f, 85f);
        CreatePauseActionButton(content, "SettingsClose", "DONE",
            "SettingsUI/check-bold", "SettingsUI/Mint",
            new Vector2(0f, -710f), new Vector2(900f, 190f), MenuGreen, Cyan,
            CloseSettings, 55f, 90f);
    }

    private GameObject CreatePauseThemedSettingsScreen()
    {
        RectTransform root = CreateRect("ModernSettingsScreen", safeRoot);
        Stretch(root);

        Image background = root.gameObject.AddComponent<Image>();
        background.sprite =
            GetResourceSprite("ModernUI/SecondaryGradientBackground");
        background.type = Image.Type.Simple;
        background.preserveAspect = false;
        background.color = Color.white;
        background.raycastTarget = true;
        if (background.sprite == null)
        {
            UiVerticalGradient fallbackGradient =
                root.gameObject.AddComponent<UiVerticalGradient>();
            fallbackGradient.Configure(
                new Color(0.08f, 0.62f, 0.96f, 1f),
                new Color(0.15f, 0.88f, 0.78f, 1f));
        }

        Image softTint = CreateImage(
            root,
            "SettingsBackgroundOverlay",
            Vector2.zero,
            new Vector2(1080f, 2348f),
            new Color(0.02f, 0.38f, 0.68f, 0.07f),
            false);
        Stretch(softTint.rectTransform);

        RectTransform decorativeLayer =
            CreateRect("SettingsDecorativeLayer", root);
        Stretch(decorativeLayer);
        CreatePauseCloud(
            decorativeLayer, "SettingsCloud_01",
            new Vector2(-335f, 950f), new Vector2(285f, 185f), -5f, 0.14f,
            7f, 9f, 16.5f, 0.12f);
        CreatePauseCloud(
            decorativeLayer, "SettingsCloud_02",
            new Vector2(415f, 775f), new Vector2(225f, 150f), 7f, 0.11f,
            6f, 11f, 19.2f, 0.46f);
        CreatePauseCloud(
            decorativeLayer, "SettingsCloud_03",
            new Vector2(-455f, 375f), new Vector2(250f, 168f), 3f, 0.16f,
            9f, 7f, 21.4f, 0.73f);
        CreatePauseCloud(
            decorativeLayer, "SettingsCloud_04",
            new Vector2(470f, -115f), new Vector2(205f, 138f), -8f, 0.12f,
            5f, 9f, 18.1f, 0.31f);
        CreatePauseCloud(
            decorativeLayer, "SettingsCloud_05",
            new Vector2(-365f, -650f), new Vector2(245f, 165f), 6f, 0.15f,
            8f, 10f, 24.3f, 0.58f);
        CreatePauseCloud(
            decorativeLayer, "SettingsCloud_06",
            new Vector2(330f, -985f), new Vector2(180f, 122f), -3f, 0.10f,
            6f, 8f, 20.7f, 0.87f);

        CreatePauseDogDecoration(
            decorativeLayer, "SettingsBalloonDog_01",
            new Vector2(-445f, 735f), new Vector2(220f, 200f), -12f,
            0.11f, 9f, 12f, 20.5f, 0.18f, 1.2f);
        CreatePauseDogDecoration(
            decorativeLayer, "SettingsBalloonDog_02",
            new Vector2(450f, 520f), new Vector2(190f, 175f), 10f,
            0.09f, 7f, 10f, 17.8f, 0.61f, 1.7f);
        CreatePauseDogDecoration(
            decorativeLayer, "SettingsBalloonDog_03",
            new Vector2(-465f, 80f), new Vector2(235f, 215f), 6f,
            0.13f, 11f, 8f, 23.2f, 0.39f, 1.4f);
        CreatePauseDogDecoration(
            decorativeLayer, "SettingsBalloonDog_04",
            new Vector2(470f, -390f), new Vector2(205f, 188f), -8f,
            0.10f, 8f, 11f, 19.8f, 0.82f, 1.9f);
        CreatePauseDogDecoration(
            decorativeLayer, "SettingsBalloonDog_05",
            new Vector2(-330f, -880f), new Vector2(175f, 160f), 14f,
            0.08f, 7f, 9f, 25.1f, 0.52f, 0.9f);
        CreatePauseDogDecoration(
            decorativeLayer, "SettingsBalloonDog_06",
            new Vector2(355f, -815f), new Vector2(225f, 205f), -4f,
            0.12f, 10f, 12f, 21.6f, 0.94f, 1.5f);

        return root.gameObject;
    }

    private void BuildPrivacyScreen()
    {
        privacyScreen = CreateScreen("ModernPrivacyScreen",
            new Color(0.12f, 0.43f, 0.96f, 1f),
            new Color(0.22f, 0.88f, 0.67f, 1f));
        privacyScreen.transform.Find("FigmaPattern").gameObject.SetActive(false);

        BuildPrivacyContent(privacyScreen.transform, ShowSettingsFromPrivacy);
    }

    internal static GameObject BuildServerRetry(Transform parent, UnityAction retry,
        out Button button, out TMP_Text message)
    {
        RectTransform layout = CreateRect("ServerRetryLayout", parent);
        SetRect(layout, Vector2.zero, new Vector2(1080, 1920));
        layout.gameObject.AddComponent<BalloonDogSettingsFit>();
        CreateImage(layout, "ServerCard", new Vector2(0, -336), new Vector2(880, 360),
            new Color(.025f, .12f, .31f, .96f), false);
        message = CreatePauseText(layout, "ServerMessage", "", new Vector2(0, -258),
            new Vector2(804, 158), 39, Color.white, TextAlignmentOptions.Center);
        message.enableAutoSizing = true;
        message.fontSizeMin = 26;
        message.fontSizeMax = 39;
        button = CreatePauseActionButton(layout, "RetryServer", "RETRY", null, "SettingsUI/Blue",
            new Vector2(0, -412), new Vector2(600, 136), MenuBlue, Cyan, retry, 40, 0);
        return layout.gameObject;
    }

    internal static GameObject BuildConnectionPrivacyButton(Transform parent, UnityAction open)
    {
        // Match the loading illustration's 9:16 FitInParent layout on every screen.
        RectTransform layout = CreateRect("OfflinePrivacyLayout", parent);
        SetRect(layout, Vector2.zero, new Vector2(1080, 1920));
        layout.gameObject.AddComponent<BalloonDogSettingsFit>();
        // LoadingLabel starts at 20.2% from the bottom. Leave a 36-unit gap above it.
        CreatePauseActionButton(layout, "ConnectionPrivacyButton", "PRIVACY NOTICE",
            null, "SettingsUI/Blue", new Vector2(0, -464), new Vector2(760, 144),
            MenuBlue, Cyan, open, 42, 0);
        return layout.gameObject;
    }

    internal static void BuildPrivacyContent(Transform parent, UnityAction close)
    {
        // Own the entire layout so the legacy theme cannot replace its font,
        // background or outlines after the first frame.
        RectTransform content = CreateRect("PrivacyContent", parent);
        SetRect(content, Vector2.zero, new Vector2(1080f, 1920f));
        content.gameObject.AddComponent<BalloonDogSettingsFit>();
        CreatePauseDogDecoration(content, "PrivacyDogLeft", new Vector2(-430f, 790f),
            new Vector2(245f, 225f), -15f, 0.13f, 6f, 8f, 21f, 0.2f, 1f);
        CreatePauseDogDecoration(content, "PrivacyDogRight", new Vector2(450f, 610f),
            new Vector2(230f, 210f), 12f, 0.11f, 7f, 6f, 24f, 0.5f, 1f);
        CreatePauseDogDecoration(content, "PrivacyDogBottomLeft", new Vector2(-430f, -860f),
            new Vector2(235f, 215f), 10f, 0.10f, 6f, 8f, 23f, 0.7f, 1f);
        CreatePauseDogDecoration(content, "PrivacyDogBottomRight", new Vector2(450f, -840f),
            new Vector2(245f, 225f), -12f, 0.12f, 7f, 6f, 26f, 0.9f, 1f);

        TMP_Text title = CreatePauseText(content, "PrivacyTitle", "PRIVACY",
            new Vector2(0f, 820f), new Vector2(750f, 135f), 100f,
            Color.white, TextAlignmentOptions.Center);
        AddTextShadow(title, new Color(0.02f, 0.22f, 0.57f, 0.55f), new Vector2(0f, -6f));
        Button privacyClose = CreatePauseActionButton(content, "PrivacyTopButton", "X", null, "SettingsUI/Blue",
            new Vector2(445f, 825f), new Vector2(115f, 115f), MenuBlue, Cyan,
            close, 56f, 0f);
        TMP_Text closeLabel = privacyClose.GetComponentInChildren<TMP_Text>(true);
        closeLabel.rectTransform.sizeDelta = new Vector2(90, 90);
        closeLabel.margin = Vector4.zero;

        RectTransform card = CreateCard(content, "PrivacyCard",
            new Vector2(0f, -90f), new Vector2(920f, 1580f),
            Color.white, new Color(0.48f, 0.89f, 1f, 0.85f));
        card.GetComponent<Outline>().effectDistance = new Vector2(4f, -4f);
        // Outline inherits Shadow, so configure only the actual shadow here.
        foreach (Shadow shadow in card.GetComponents<Shadow>())
        {
            if (shadow is Outline) continue;
            shadow.effectColor = new Color(0.015f, 0.24f, 0.53f, 0.28f);
            shadow.effectDistance = new Vector2(0f, -7f);
        }
        card.gameObject.AddComponent<UiVerticalGradient>().Configure(
            new Color(0.15f, 0.58f, 0.98f, 1f),
            new Color(0.06f, 0.43f, 0.89f, 1f));

        Image shield = CreateResourceImage(card, "PrivacyShield", "PrivacyUI/DogShield",
            new Vector2(0f, 600f), new Vector2(230f, 230f));
        shield.preserveAspect = true;
        shield.raycastTarget = false;
        TMP_Text heading = CreatePauseText(card, "PrivacyHeading",
            "YOUR DATA", new Vector2(0f, 425f),
            new Vector2(820f, 145f), 52f, new Color(1f, 0.98f, 0.82f, 1f),
            TextAlignmentOptions.Center);
        AddTextShadow(heading, new Color(0.02f, 0.24f, 0.55f, 0.45f), new Vector2(0f, -4f));

        CreatePrivacyParagraph(card, "PrivacyLocalData",
            "Progress, scores, coins, gems and skins are saved here and in Unity Cloud Save under a guest ID. Settings stay here.",
            new Vector2(0f, 235f), new Vector2(800f, 220f));
        CreatePrivacyDivider(card, 110f);
        CreatePrivacyParagraph(card, "PrivacyServices",
            "Even without joining, your weekly and all-time best runs are saved in the cloud with duration, distance and finish time. These details also help validate submitted scores.",
            new Vector2(0f, -30f), new Vector2(800f, 250f));
        CreatePrivacyDivider(card, -170f);
        CreatePrivacyParagraph(card, "PrivacyDeletion",
            "Joining the leaderboard makes your nickname, score and skin public. Removing the app or its data can cut off access without deleting cloud data. Request deletion by email.",
            new Vector2(0f, -315f), new Vector2(800f, 260f));
        var mail = CreatePauseText(card, "PrivacyEmail", PrivacyEmail, new Vector2(0f, -474f),
            new Vector2(820f, 50f), 32f, Color.white, TextAlignmentOptions.Center);
        mail.raycastTarget = true;
        mail.gameObject.AddComponent<Button>().onClick.AddListener(RequestDataDeletion);
        FitLanguageText(CreatePauseText(card, "PrivacyNoticeDate",
            "Privacy notice • Updated December 23, 2026", new Vector2(0f, -530f),
            new Vector2(820f, 50f), 25f, Color.white, TextAlignmentOptions.Center));
        bool onlineScreen = parent.name == "ModernPrivacyScreen";
        CreatePauseActionButton(card, "PrivacyDeleteRequest", onlineScreen ? "DELETE MY DATA" : "REQUEST DELETION", null, "SettingsUI/Blue",
            new Vector2(-147f, -655f), new Vector2(515f, 150f), MenuBlue, Cyan,
            () => { if (onlineScreen) ConfirmDeletion(content); else RequestDataDeletion(); }, 40f, 0f);
        CreatePauseActionButton(card, "PrivacyBackButton", "GOT IT", null, "SettingsUI/Mint",
            new Vector2(270f, -655f), new Vector2(275f, 150f), MenuGreen, Cyan,
            close, 39f, 0f);
    }

    private static void ConfirmDeletion(RectTransform content)
    {
        if (content.Find("DeleteDialog") != null) return;
        var dialog = CreateImage(content, "DeleteDialog", Vector2.zero, new Vector2(1080,1920),
            new Color(.02f,.12f,.3f,.98f), false);
        dialog.raycastTarget = true;
        var message = CreatePauseText(dialog.transform, "Warning",
            "Delete your guest account, cloud save, active scores and local data? Archived scores may remain.",
            new Vector2(0,270), new Vector2(850,520), 49, Color.white, TextAlignmentOptions.Center);
        message.textWrappingMode = TextWrappingModes.Normal;
        bool final = false;
        Button confirm = null;
        void Proceed()
        {
            if (!final)
            {
                final = true;
                message.text = "This cannot be undone. You will start over with a new guest account.";
                confirm.GetComponentInChildren<TMP_Text>().text = "DELETE FOREVER";
                confirm.GetComponent<Image>().color = new Color(1f,.26f,.23f);
                confirm.transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(0,-550);
                return;
            }
            confirm.interactable = false;
            BalloonDogOnline.BeginDeletion(() => {
                if (message == null) return;
                message.text = "Deletion unavailable. Try online later or email us.";
                confirm.gameObject.SetActive(false);
            });
        }
        confirm = CreatePauseActionButton(dialog.transform, "ConfirmDeletion", "CONTINUE DELETION", null,
            "SettingsUI/Blue", new Vector2(0,-110), new Vector2(850,160), MenuBlue, Cyan, Proceed, 45, 0);
        CreatePauseActionButton(dialog.transform, "CancelDeletion", "CANCEL", null, "SettingsUI/Mint",
            new Vector2(0,-325), new Vector2(850,160), MenuGreen, Cyan, () => Destroy(dialog.gameObject), 46, 0);
    }

    private const string PrivacyEmail = "littleleapgames@gmail.com";

    private static void RequestDataDeletion()
    {
        string body = BalloonDogLanguage.Translate("Please delete my game data, including cloud saves and leaderboard entries.");
        string id = PlayerPrefs.GetString("BalloonDog.Cloud.Owner");
        if (!string.IsNullOrEmpty(id)) body += "\r\nUnity Player ID — " + id;
        Application.OpenURL("mailto:" + PrivacyEmail + "?subject=BalloonDogComeBack%20-%20Data%20deletion&body="
            + System.Uri.EscapeDataString(body));
    }

    private static void CreatePrivacyParagraph(Transform parent, string name,
        string copy, Vector2 position, Vector2 size)
    {
        TMP_Text text = CreatePauseText(parent, name, copy, position, size,
            36f, Color.white, TextAlignmentOptions.TopLeft);
        text.textWrappingMode = TMPro.TextWrappingModes.Normal;
        text.enableAutoSizing = true;
        text.fontSizeMin = 23f;
        text.fontSizeMax = 36f;
        text.lineSpacing = 8f;
        text.overflowMode = TextOverflowModes.Overflow;
    }

    private static void CreatePrivacyDivider(Transform parent, float y)
    {
        Image divider = CreateImage(parent, "PrivacyDivider", new Vector2(0f, y),
            new Vector2(800f, 3f), new Color(0.62f, 0.91f, 1f, 0.55f), false);
        divider.raycastTarget = false;
    }

    private void BuildResultScreen()
    {
        resultScreen = CreateScreen(
            "ModernResultScreen",
            new Color(0.12f, 0.43f, 0.96f, 1f),
            new Color(0.28f, 0.84f, 0.52f, 1f));

        Transform backgroundPattern = resultScreen.transform.Find("FigmaPattern");
        if (backgroundPattern != null)
        {
            backgroundPattern.gameObject.SetActive(false);
        }
        Image background = resultScreen.GetComponent<Image>();
        // The result screen uses its own blue -> aqua -> mint palette.
        // A small generated texture gives the middle color its own stop without
        // changing gradients used by the rest of the front end.
        resultScreen.GetComponent<UiVerticalGradient>().enabled = false;
        background.sprite = CreateResultBackgroundSprite();
        background.type = Image.Type.Simple;
        background.color = Color.white;
        CreateResultDecorations(resultScreen.transform);

        // Fit the complete reference layout inside the existing safe area.
        RectTransform content = CreateRect("ResultContent", resultScreen.transform);
        SetRect(content, Vector2.zero, new Vector2(1080f, 2348f));
        content.gameObject.AddComponent<BalloonDogResultLayoutFit>();
        resultTitleArtwork = CreateResourceImage(
            content, "GameOverTitleArtwork", "GameOver/Title",
            new Vector2(0f, 870f), new Vector2(840f, 420f));
        // Kept for the existing result-state wiring, but intentionally hidden
        // because the supplied reference contains no separate reason line.
        resultReasonText = CreatePauseText(
            resultScreen.transform,
            "ResultReason",
            string.Empty,
            Vector2.zero,
            Vector2.zero,
            1f,
            Color.clear,
            TextAlignmentOptions.Center);
        resultReasonText.gameObject.SetActive(false);

        resultScoreText = CreateResultStatCard(
            content,
            "ResultScoreCard",
            "•  SCORE  •",
            new Vector2(0f, 426f),
            "PauseMenu/Icons/Crown",
            false,
            new Color(0.77f, 0.97f, 1f, 1f),
            new Color(0.23f, 0.94f, 1f, 1f));
        resultRewardText = CreateResultStatCard(
            content,
            "ResultTokenCard",
            "•  COINS  •",
            new Vector2(0f, 34f),
            "MarketUI/Extras/Icon_Coins",
            true,
            new Color(0.32f, 0.84f, 1f, 1f),
            new Color(0.02f, 0.80f, 1f, 1f));
        resultBestText = CreateResultStatCard(
            content,
            "ResultBestCard",
            "•  BEST  •",
            new Vector2(0f, -352f),
            "PauseMenu/Icons/Crown",
            false,
            new Color(0.77f, 0.97f, 1f, 1f),
            new Color(0.23f, 0.94f, 1f, 1f));

        CreateResultBonusButton(
            content,
            new Vector2(0f, -682f));

        resultMenuSlot = CreateRect("ResultMenuSlot", content);
        SetRect(resultMenuSlot, new Vector2(0f, -1022f), new Vector2(1030f, 170f));
        Button home = CreatePauseActionButton(resultMenuSlot, "ModernResultMenuButton", "MAIN MENU",
            null, "SettingsUI/Blue", new Vector2(-255f, 0f), new Vector2(480f, 166f),
            Cyan, MenuBlue, ReturnFromResult, 48f, 0f);
        resultMenuLabel = home.GetComponentInChildren<TMP_Text>(true);
        CreatePauseActionButton(resultMenuSlot, "ResultPlayAgain", "PLAY AGAIN",
            null, "SettingsUI/Mint", new Vector2(248f, 0f), new Vector2(490f, 166f),
            MenuGreen, Cyan, ReplayFromResult, 48f, 0f);
    }

    private void ReplayFromResult()
    {
        if (resultBonusPending || gameManager == null || !gameManager.IsResultFinalized || !BeginPauseExit()) return;
        resultAdGeneration++;
        PreparePauseSceneTransition();
        gameManager.RestartGame();
    }

    private static Sprite CreateResultBackgroundSprite()
    {
        const int height = 256;
        Texture2D texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
        texture.name = "ResultBlueMintGradient";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color top = new Color(0.12f, 0.43f, 0.96f, 1f);
        Color middle = new Color(0.13f, 0.74f, 0.78f, 1f);
        Color bottom = new Color(0.28f, 0.84f, 0.52f, 1f);
        for (int y = 0; y < height; y++)
        {
            float t = y / (height - 1f);
            texture.SetPixel(0, y, t < 0.5f
                ? Color.Lerp(bottom, middle, t * 2f)
                : Color.Lerp(middle, top, (t - 0.5f) * 2f));
        }
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, height),
            new Vector2(0.5f, 0.5f), 100f);
    }

    private static TMP_Text CreateResultStatCard(
        Transform parent,
        string name,
        string label,
        Vector2 position,
        string iconResourcePath,
        bool useCoinArtwork,
        Color labelColor,
        Color ringColor)
    {
        RectTransform card = CreateRect(name, parent);
        SetRect(card, position, new Vector2(680f, 340f));
        Image cardArtwork = CreateResourceImage(card, "CardArtwork", "GameOver/StatCard",
            Vector2.zero, new Vector2(680f, 340f));
        cardArtwork.color = Color.white;

        // Use the supplied cyan badge artwork at its original aspect ratio.
        Image medallion = CreateResourceImage(
            card, "IconBadge", "GameOver/IconBadge",
            new Vector2(0f, 148f), new Vector2(148f, 148f));
        medallion.color = Color.white;

        if (useCoinArtwork)
        {
            // Soft warm light and a short diffuse shadow sit inside the blue badge.
            CreateResultSoftLight(medallion.transform, "CoinWarmLight",
                new Vector2(0f, 0f), new Vector2(116f, 116f),
                new Color(1f, 0.73f, 0.20f, 0.24f));
            CreateResultSoftLight(medallion.transform, "CoinSoftShadow",
                new Vector2(0f, -7f), new Vector2(76f, 70f),
                new Color(0.02f, 0.08f, 0.18f, 0.28f));
        }

        Image icon = CreateResourceImage(
            medallion.transform,
            "Icon",
            iconResourcePath,
            Vector2.zero,
            useCoinArtwork ? new Vector2(78f, 78f) : new Vector2(88f, 80f));
        icon.color = useCoinArtwork
            ? Color.white
            : new Color(1f, 0.73f, 0.08f, 1f);

        TMP_Text caption = CreatePauseText(
            card,
            "Caption",
            label,
            new Vector2(0f, 64f),
            new Vector2(520f, 56f),
            39f,
            labelColor,
            TextAlignmentOptions.Center);
        caption.characterSpacing = 1f;

        TMP_Text value = CreatePauseText(
            card,
            "Value",
            "0",
            new Vector2(0f, -40f),
            new Vector2(540f, 128f),
            98f,
            Color.white,
            TextAlignmentOptions.Center);
        value.enableAutoSizing = true;
        value.fontSizeMin = 58f;
        value.fontSizeMax = 98f;
        value.overflowMode = TextOverflowModes.Ellipsis;
        AddTextShadow(
            value,
            new Color(0.01f, 0.03f, 0.20f, 0.82f),
            new Vector2(0f, -6f));
        return value;
    }

    private static void CreateResultSoftLight(
        Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = GetResultSoftLightSprite();
        image.color = color;
        image.raycastTarget = false;
    }

    private static Sprite GetResultSoftLightSprite()
    {
        if (resultSoftLightSprite != null) return resultSoftLightSprite;
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "ResultSoftLight";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
            float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
            float radius = dx * dx + dy * dy;
            float alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 2f);
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        texture.Apply(false, true);
        resultSoftLightSprite = Sprite.Create(
            texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return resultSoftLightSprite;
    }

    private static void AttachResultPressFeedback(Button button)
    {
        MenuPressScale oldScale = button.GetComponent<MenuPressScale>();
        if (oldScale != null) { oldScale.enabled = false; Destroy(oldScale); }
        button.transition = Selectable.Transition.None;
        button.gameObject.AddComponent<BalloonDogDirectPressButton>().Configure(
            button, (RectTransform)button.transform, Vector2.zero, false);
    }

    private void ReturnFromResult()
    {
        resultAdGeneration++;
        resultBonusPending = false;
        pauseActionInProgress = false;
        gameManager ??= GameManager.Instance ?? FindAnyObjectByType<GameManager>();
        if (gameManager == null) { ShowToast("PLEASE TRY AGAIN"); return; }
        PreparePauseSceneTransition();
        // Result navigation must never wait for an inactive pause animator.
        gameManager.ReturnToMainMenu();
    }

    private void ClaimResultDoubleReward()
    {
        if (resultBonusPending || resultBonusClaimed || !resultRewardGranted ||
            resultScreen == null || !resultScreen.activeSelf) return;
        if (BalloonDogContinuePrompt.ShowRewardedAd == null)
        {
            if (resultBonusHint != null) resultBonusHint.text = "AD NOT AVAILABLE";
            return;
        }
        resultBonusPending = true;
        resultBonusButton.interactable = false;
        if (resultBonusHint != null) resultBonusHint.text = "LOADING AD...";
        int request = ++resultAdGeneration;
        try
        {
            BalloonDogContinuePrompt.ShowRewardedAd(success => resultAdCallbacks.Enqueue(() =>
            {
                if (request != resultAdGeneration || !resultBonusPending ||
                    resultScreen == null || !resultScreen.activeSelf) return;
                resultAdGeneration++;
                resultBonusPending = false;
                if (success)
                {
                    resultBonusClaimed = gameManager != null && gameManager.TryClaimDoubleRunReward();
                    RefreshResultRewardValues();
                    if (resultBonusHint != null) resultBonusHint.text = resultBonusClaimed ? "2X REWARD CLAIMED" : "REWARD ALREADY CLAIMED";
                }
                else
                {
                    resultBonusButton.interactable = true;
                    if (resultBonusHint != null) resultBonusHint.text = "AD NOT COMPLETED — TRY AGAIN";
                }
            }));
        }
        catch (System.Exception error)
        {
            resultAdGeneration++;
            resultBonusPending = false;
            resultBonusButton.interactable = true;
            if (resultBonusHint != null) resultBonusHint.text = "AD NOT AVAILABLE";
            Debug.LogWarning("Rewarded result ad failed: " + error.Message, this);
        }
    }

    private void CreateResultBonusButton(Transform parent, Vector2 position)
    {
        Button button = CreateButton(
            parent, "ResultDoubleRewardButton", string.Empty, position,
            new Vector2(940f, 382f), Color.white, Color.white, ClaimResultDoubleReward, 1f);
        RemoveButtonShadow(button);
        button.GetComponentInChildren<TMP_Text>(true).gameObject.SetActive(false);
        Image background = button.GetComponent<Image>();
        background.sprite = GetResourceSprite("GameOver/DoubleBonus");
        background.type = Image.Type.Simple;
        background.preserveAspect = true;
        button.transition = Selectable.Transition.None;
        resultBonusButton = button;
        // The bonus button stays free of decorative stars.
        // Keep the hint below the visible button and independent of its press scale.
        TMP_Text hint = CreatePauseText(parent, "BonusHint",
            "Watch an ad to double your reward",
            position + new Vector2(0f, -205f),
            new Vector2(780f, 48f), 30f,
            new Color(0.02f, 0.29f, 0.35f, 1f),
            TextAlignmentOptions.Center);
        BalloonDogTitanFont.Apply(hint);
        resultBonusHint = hint;
        AttachResultPressFeedback(button);
    }

    private static void CreateResultGlint(
        Transform parent, string name, Vector2 position, float size,
        float phase, bool bonusStar)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, Vector2.one * size);
        Image glint = rect.gameObject.AddComponent<Image>();
        glint.sprite = BalloonDogStarGlint.Sprite;
        glint.raycastTarget = false;
        glint.color = new Color(1f, 0.92f, 0.52f, 0.18f);
        rect.gameObject.AddComponent<BalloonDogStarGlint>().Configure(
            phase, bonusStar);
    }

    private static void CreateResultDecorations(Transform parent)
    {
        RectTransform layer = CreateRect("ResultDecorativeLayer", parent);
        Stretch(layer);
        layer.SetAsFirstSibling();

        CreatePauseDogDecoration(
            layer, "ResultDogTopLeft",
            new Vector2(-390f, 890f), new Vector2(190f, 175f), -12f,
            0.08f, 7f, 10f, 20f, 0.18f, 1.2f);
        CreatePauseDogDecoration(
            layer, "ResultDogTopRight",
            new Vector2(390f, 900f), new Vector2(205f, 188f), 10f,
            0.07f, 8f, 9f, 18f, 0.61f, 1.4f);
        CreatePauseDogDecoration(
            layer, "ResultDogMidLeft",
            new Vector2(-445f, 150f), new Vector2(185f, 170f), 8f,
            0.07f, 8f, 8f, 22f, 0.39f, 1.1f);
        CreatePauseDogDecoration(
            layer, "ResultDogMidRight",
            new Vector2(455f, -240f), new Vector2(205f, 185f), -9f,
            0.06f, 7f, 10f, 19f, 0.82f, 1.6f);

        // Four quieter silhouettes bring the backdrop to eight dogs total.
        CreatePauseDogDecoration(
            layer, "ResultDogUpperLeft",
            new Vector2(-430f, 510f), new Vector2(190f, 175f), 17f,
            0.07f, 6f, 8f, 16f, 0.27f, 1.0f);
        CreatePauseDogDecoration(
            layer, "ResultDogUpperRight",
            new Vector2(430f, 410f), new Vector2(190f, 175f), -13f,
            0.07f, 7f, 8f, 17f, 0.72f, 1.2f);
        CreatePauseDogDecoration(
            layer, "ResultDogLowerLeft",
            new Vector2(-430f, -445f), new Vector2(190f, 175f), -16f,
            0.07f, 7f, 9f, 17f, 0.48f, 1.1f);
        CreatePauseDogDecoration(
            layer, "ResultDogLowerRight",
            new Vector2(430f, -780f), new Vector2(190f, 175f), 14f,
            0.07f, 6f, 8f, 15f, 0.95f, 1.3f);

        CreatePauseCloud(
            layer, "ResultCloudBottomLeft",
            new Vector2(-385f, -1010f), new Vector2(490f, 320f), 3f, 0.18f,
            7f, 8f, 23f, 0.58f);
        CreatePauseCloud(
            layer, "ResultCloudBottomRight",
            new Vector2(390f, -980f), new Vector2(520f, 340f), -5f, 0.17f,
            8f, 9f, 21f, 0.87f);

        // Replace the old static white cross shapes with drifting glints.
        CreateResultGlint(layer, "ResultStarTopLeft",
            new Vector2(-455f, 655f), 42f, 0.4f, false);
        CreateResultGlint(layer, "ResultStarTopRight",
            new Vector2(450f, 690f), 48f, 1.6f, false);
        CreateResultGlint(layer, "ResultStarBottomLeft",
            new Vector2(-480f, -740f), 30f, 2.4f, false);
        CreateResultGlint(layer, "ResultStarBottomRight",
            new Vector2(470f, -680f), 32f, 3.1f, false);
        // Scattered small stars fill the side margins without covering scores.
        CreateResultGlint(layer, "ResultStarUpperLeft",
            new Vector2(-315f, 430f), 45f, 0.8f, false);
        CreateResultGlint(layer, "ResultStarUpperRight",
            new Vector2(465f, 535f), 43f, 2.8f, false);
        CreateResultGlint(layer, "ResultStarScoreLeft",
            new Vector2(-425f, 255f), 41f, 1.3f, false);
        CreateResultGlint(layer, "ResultStarScoreRight",
            new Vector2(425f, 170f), 46f, 3.8f, false);
        CreateResultGlint(layer, "ResultStarMiddleLeft",
            new Vector2(-390f, -115f), 39f, 4.4f, false);
        CreateResultGlint(layer, "ResultStarMiddleRight",
            new Vector2(420f, -420f), 44f, 5.1f, false);
        CreateResultGlint(layer, "ResultStarLowerLeft",
            new Vector2(-430f, -610f), 43f, 5.7f, false);
        CreateResultGlint(layer, "ResultStarLowerRight",
            new Vector2(440f, -530f), 40f, 6.4f, false);
    }

    private void BuildPauseScreen()
    {
        GameObject pauseCanvasObject = new GameObject(
            "PauseCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        pauseCanvasObject.transform.SetParent(transform, false);

        pauseCanvas = pauseCanvasObject.GetComponent<Canvas>();
        pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        pauseCanvas.sortingOrder = 650;

        CanvasScaler scaler = pauseCanvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = CreateRect("ModernPauseScreen", pauseCanvasObject.transform);
        Stretch(root);
        pauseScreen = root.gameObject;

        CanvasGroup canvasGroup = root.gameObject.AddComponent<CanvasGroup>();
        Image background = root.gameObject.AddComponent<Image>();
        background.sprite =
            GetResourceSprite("ModernUI/SecondaryGradientBackground");
        background.type = Image.Type.Simple;
        background.preserveAspect = false;
        background.color = Color.white;
        background.raycastTarget = true;
        if (background.sprite == null)
        {
            UiVerticalGradient fallbackGradient =
                root.gameObject.AddComponent<UiVerticalGradient>();
            fallbackGradient.Configure(
                new Color(0.08f, 0.62f, 0.96f, 1f),
                new Color(0.15f, 0.88f, 0.78f, 1f));
        }

        Image softTint = CreateImage(
            root,
            "BackgroundOverlay",
            Vector2.zero,
            new Vector2(1080f, 1920f),
            new Color(0.02f, 0.38f, 0.68f, 0.08f),
            false);
        Stretch(softTint.rectTransform);

        RectTransform decorativeLayer =
            CreateRect("DecorativeLayer", root);
        Stretch(decorativeLayer);
        CreatePauseCloud(
            decorativeLayer, "Cloud_01",
            new Vector2(-245f, 760f), new Vector2(315f, 205f), -5f, 0.14f,
            7f, 9f, 14.5f, 0.12f);
        CreatePauseCloud(
            decorativeLayer, "Cloud_02",
            new Vector2(405f, 650f), new Vector2(235f, 158f), 7f, 0.11f,
            6f, 11f, 17.2f, 0.46f);
        CreatePauseCloud(
            decorativeLayer, "Cloud_03",
            new Vector2(-445f, 285f), new Vector2(275f, 184f), 3f, 0.16f,
            9f, 7f, 19.4f, 0.73f);
        CreatePauseCloud(
            decorativeLayer, "Cloud_04",
            new Vector2(455f, -120f), new Vector2(215f, 145f), -8f, 0.12f,
            5f, 9f, 16.1f, 0.31f);
        CreatePauseCloud(
            decorativeLayer, "Cloud_05",
            new Vector2(-350f, -600f), new Vector2(260f, 175f), 6f, 0.15f,
            8f, 10f, 22.3f, 0.58f);
        CreatePauseCloud(
            decorativeLayer, "Cloud_06",
            new Vector2(315f, -795f), new Vector2(185f, 125f), -3f, 0.10f,
            6f, 8f, 18.7f, 0.87f);

        CreatePauseDogDecoration(
            decorativeLayer, "BalloonDog_01",
            new Vector2(-430f, 635f), new Vector2(230f, 210f), -12f,
            0.11f, 9f, 12f, 18.5f, 0.18f, 1.2f);
        CreatePauseDogDecoration(
            decorativeLayer, "BalloonDog_02",
            new Vector2(435f, 435f), new Vector2(200f, 185f), 10f,
            0.09f, 7f, 10f, 15.8f, 0.61f, 1.7f);
        CreatePauseDogDecoration(
            decorativeLayer, "BalloonDog_03",
            new Vector2(-435f, 25f), new Vector2(250f, 225f), 6f,
            0.13f, 11f, 8f, 21.2f, 0.39f, 1.4f);
        CreatePauseDogDecoration(
            decorativeLayer, "BalloonDog_04",
            new Vector2(455f, -350f), new Vector2(215f, 195f), -8f,
            0.10f, 8f, 11f, 17.8f, 0.82f, 1.9f);
        CreatePauseDogDecoration(
            decorativeLayer, "BalloonDog_05",
            new Vector2(-315f, -765f), new Vector2(185f, 170f), 14f,
            0.08f, 7f, 9f, 23.1f, 0.52f, 0.9f);
        CreatePauseDogDecoration(
            decorativeLayer, "BalloonDog_06",
            new Vector2(335f, -650f), new Vector2(235f, 215f), -4f,
            0.12f, 10f, 12f, 19.6f, 0.94f, 1.5f);

        pauseSafeRoot = CreateRect("PauseSafeArea", root);
        Stretch(pauseSafeRoot);
        pauseSafeRoot.gameObject.AddComponent<BalloonDogSafeArea>();

        RectTransform content = CreateRect("PauseContent", pauseSafeRoot);
        Stretch(content);

        TMP_Text title = CreatePauseText(
            content,
            "PauseTitle",
            "PAUSED",
            new Vector2(0f, 600f),
            new Vector2(750f, 185f),
            124f,
            Color.white,
            TextAlignmentOptions.Center);
        title.enableAutoSizing = true;
        title.fontSizeMin = 50f;
        title.fontSizeMax = 124f;
        title.overflowMode = TextOverflowModes.Overflow;
        AddTextShadow(
            title,
            new Color(0.01f, 0.16f, 0.46f, 0.58f),
            new Vector2(0f, -9f));
        CreatePauseTitleAccents(content, 600f);

        RectTransform stats = CreateCard(
            content,
            "StatsPanel",
            new Vector2(0f, 335f),
            new Vector2(800f, 235f),
            new Color(0.22f, 0.72f, 0.95f, 0.32f),
            new Color(0.75f, 0.94f, 1f, 0.42f));
        UiVerticalGradient statsGradient =
            stats.gameObject.AddComponent<UiVerticalGradient>();
        statsGradient.Configure(
            new Color(0.58f, 0.86f, 1f, 0.34f),
            new Color(0.05f, 0.67f, 0.85f, 0.38f));
        CreateImage(
            stats, "StatsDivider", Vector2.zero,
            new Vector2(3f, 145f),
            new Color(1f, 1f, 1f, 0.34f), false);

        CreatePauseText(
            stats, "ScoreLabel", "SCORE",
            new Vector2(-200f, 60f),
            new Vector2(260f, 52f),
            37f,
            new Color(0.02f, 0.32f, 0.80f, 1f),
            TextAlignmentOptions.Center);
        pauseScoreText = CreatePauseText(
            stats, "ScoreValue", "0",
            new Vector2(-154f, -43f),
            new Vector2(224f, 88f),
            62f, Color.white,
            TextAlignmentOptions.Center);
        pauseScoreText.enableAutoSizing = true;
        pauseScoreText.fontSizeMin = 36f;
        pauseScoreText.fontSizeMax = 62f;
        CreatePauseCrownIcon(
            stats, new Vector2(-320f, -40f));

        CreatePauseText(
            stats, "TokenLabel", "COINS",
            new Vector2(205f, 60f),
            new Vector2(280f, 52f),
            37f,
            new Color(0.02f, 0.32f, 0.80f, 1f),
            TextAlignmentOptions.Center);
        pauseTokenText = CreatePauseText(
            stats, "TokenValue", "0",
            new Vector2(244f, -43f),
            new Vector2(224f, 88f),
            62f, Color.white,
            TextAlignmentOptions.Center);
        pauseTokenText.enableAutoSizing = true;
        pauseTokenText.fontSizeMin = 36f;
        pauseTokenText.fontSizeMax = 62f;
        CreatePauseTokenIcon(
            stats, new Vector2(74f, -38f));

        Button resume = CreatePauseActionButton(
            content,
            "ModernResumeButton",
            "RESUME",
            "PauseMenu/Icons/Play",
            "PauseMenu/Buttons/PauseButtonMintClean",
            new Vector2(0f, 10f),
            new Vector2(740f, 170f),
            new Color(0.43f, 1f, 0.12f, 1f),
            new Color(0.02f, 0.77f, 0.32f, 1f),
            ResumeGame,
            56f,
            96f,
            36f);
        Button restart = CreatePauseActionButton(
            content,
            "PauseRestartButtonModern",
            "RESTART",
            "PauseMenu/Icons/Restart",
            "PauseMenu/Buttons/PauseButtonBlueClean",
            new Vector2(0f, -185f),
            new Vector2(700f, 132f),
            new Color(0.35f, 0.68f, 1f, 1f),
            new Color(0.04f, 0.36f, 0.91f, 1f),
            RestartGame,
            43f,
            88f);
        Button settings = CreatePauseActionButton(
            content,
            "PauseSettingsButton",
            "SETTINGS",
            "PauseMenu/Icons/Settings",
            "PauseMenu/Buttons/PauseButtonBlueClean",
            new Vector2(0f, -355f),
            new Vector2(700f, 132f),
            new Color(0.31f, 0.69f, 1f, 1f),
            new Color(0.03f, 0.37f, 0.88f, 1f),
            OpenPauseSettings,
            43f,
            88f);
        Button mainMenu = CreatePauseActionButton(
            content,
            "PauseMenuButtonModern",
            "MAIN MENU",
            "PauseMenu/Icons/Home",
            "PauseMenu/Buttons/PauseButtonBlueClean",
            new Vector2(0f, -525f),
            new Vector2(700f, 132f),
            new Color(0.28f, 0.66f, 0.98f, 1f),
            new Color(0.03f, 0.34f, 0.83f, 1f),
            ReturnToMainMenu,
            42f,
            78f);

        TMP_Text hint = CreatePauseText(
            content,
            "PauseHint",
            "—  GAME PAUSED  —",
            new Vector2(0f, -705f),
            new Vector2(620f, 52f),
            26f,
            new Color(0.02f, 0.48f, 0.55f, 0.82f),
            TextAlignmentOptions.Center);
        hint.characterSpacing = 2f;

        pauseAnimator =
            root.gameObject.AddComponent<BalloonDogPauseScreenAnimator>();
        pauseAnimator.Configure(
            canvasGroup,
            content,
            new[]
            {
                title.rectTransform,
                stats,
                resume.transform.parent as RectTransform,
                restart.transform.parent as RectTransform,
                settings.transform.parent as RectTransform,
                mainMenu.transform.parent as RectTransform
            });
    }

    private static void CreatePauseCloud(
        Transform parent,
        string name,
        Vector2 position,
        Vector2 size,
        float baseRotation,
        float opacity,
        float horizontalAmplitude,
        float verticalAmplitude,
        float duration,
        float phase)
    {
        Image cloud = CreateResourceImage(
            parent,
            name,
            "PauseMenu/Decor/CloudSilhouette",
            position,
            size);
        cloud.color = new Color(1f, 1f, 1f, opacity);
        cloud.preserveAspect = true;
        cloud.rectTransform.localEulerAngles =
            new Vector3(0f, 0f, baseRotation);

        BalloonDogPauseDecorativeFloat motion =
            cloud.gameObject.AddComponent<BalloonDogPauseDecorativeFloat>();
        motion.Configure(
            horizontalAmplitude,
            verticalAmplitude,
            duration,
            phase,
            0.25f);
    }

    private static void CreatePauseDogDecoration(
        Transform parent,
        string name,
        Vector2 position,
        Vector2 size,
        float baseRotation,
        float opacity,
        float horizontalAmplitude,
        float verticalAmplitude,
        float duration,
        float phase,
        float rotationAmplitude)
    {
        Image image = CreateResourceImage(
            parent,
            name,
            "PauseMenu/Decor/BalloonDogSilhouette",
            position,
            size);
        image.color = new Color(1f, 1f, 1f, opacity);
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.rectTransform.localEulerAngles =
            new Vector3(0f, 0f, baseRotation);

        BalloonDogPauseDecorativeFloat motion =
            image.gameObject.AddComponent<BalloonDogPauseDecorativeFloat>();
        motion.Configure(
            horizontalAmplitude,
            verticalAmplitude,
            duration,
            phase,
            rotationAmplitude);
    }

    private static Button CreatePauseActionButton(
        Transform parent,
        string name,
        string label,
        string iconResourcePath,
        string backgroundResourcePath,
        Vector2 position,
        Vector2 size,
        Color topColor,
        Color bottomColor,
        UnityAction action,
        float fontSize,
        float iconSize,
        float iconOffsetX = 0f)
    {
        RectTransform stage = CreateRect(name + "Stage", parent);
        SetRect(stage, position, size);

        Button button = CreateButton(
            stage,
            name,
            label,
            Vector2.zero,
            size,
            topColor,
            Color.white,
            action,
            fontSize);
        RectTransform buttonRect = button.transform as RectTransform;
        if (buttonRect != null)
        {
            buttonRect.anchoredPosition = new Vector2(0f, 5f);
            buttonRect.sizeDelta = new Vector2(size.x, size.y - 10f);
        }

        Image baseImage = button.GetComponent<Image>();
        if (!ApplyPauseButtonBackground(
                baseImage,
                backgroundResourcePath))
        {
            UiVerticalGradient fallbackGradient =
                baseImage.gameObject.AddComponent<UiVerticalGradient>();
            fallbackGradient.Configure(topColor, bottomColor);
        }

        // The supplied background sprites already contain their intended soft
        // shadow. Remove only the generic background shadow added by
        // CreateButton so it cannot double the artwork; press feedback and all
        // Button state tinting remain unchanged.
        foreach (Shadow shadow in button.GetComponents<Shadow>())
        {
            if (Application.isPlaying) Destroy(shadow);
            else DestroyImmediate(shadow);
        }

        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            bool hasIcon = !string.IsNullOrWhiteSpace(iconResourcePath);
            SetRect(
                text.rectTransform,
                hasIcon ? new Vector2(65f, 0f) : Vector2.zero,
                hasIcon
                    ? new Vector2(size.x - 230f, size.y - 26f)
                    : new Vector2(size.x - 100f, size.y - 26f));
            text.enableAutoSizing = true;
            text.fontSizeMin = fontSize * .45f;
            text.fontSizeMax = fontSize;
            text.overflowMode = TextOverflowModes.Overflow;
            text.margin = new Vector4(12f, 5f, 12f, 8f);
            BalloonDogTitanFont.Apply(text);
            AddTextShadow(
                text,
                new Color(0.01f, 0.16f, 0.42f, 0.38f),
                new Vector2(0f, -4f));
        }

        if (!string.IsNullOrWhiteSpace(iconResourcePath))
        {
            Image icon = CreateResourceImage(
                button.transform,
                "PauseButtonIcon",
                iconResourcePath,
                new Vector2(-size.x * 0.31f + iconOffsetX, 2f),
                new Vector2(iconSize, iconSize));
            icon.color = Color.white;
            AddGraphicShadow(
                icon,
                new Color(0.01f, 0.16f, 0.42f, 0.45f),
                new Vector2(0f, -4f));
        }
        return button;
    }

    private static bool ApplyPauseButtonBackground(
        Image background,
        string backgroundResourcePath)
    {
        if (background == null)
        {
            return false;
        }

        bool green = backgroundResourcePath.Contains("Mint") || backgroundResourcePath.Contains("Resume");
        return BalloonDogMenuArtwork.ApplyButtonBackground(background, green);
    }

    private static TMP_Text CreatePauseText(
        Transform parent,
        string name,
        string text,
        Vector2 position,
        Vector2 size,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment)
    {
        TMP_Text label = CreateText(
            parent,
            name,
            text,
            position,
            size,
            fontSize,
            color,
            FontStyles.Normal,
            alignment);
        BalloonDogTitanFont.Apply(label);
        return label;
    }

    private static void CreatePauseCrownIcon(
        Transform parent,
        Vector2 position)
    {
        Image crown = CreateResourceImage(
            parent,
            "ScoreIcon",
            "PauseMenu/Icons/Crown",
            position,
            new Vector2(88f, 78f));
        crown.color = Color.white;
        AddGraphicShadow(
            crown,
            new Color(0.62f, 0.30f, 0.01f, 0.52f),
            new Vector2(0f, -4f));
    }

    private static void CreatePauseTokenIcon(
        Transform parent,
        Vector2 position)
    {
        Image coin = CreateResourceImage(
            parent,
            "TokenIcon",
            "MarketUI/Extras/Icon_Coins",
            position,
            new Vector2(82f, 82f));

        if (coin.sprite != null)
        {
            return;
        }

        coin.sprite = GetCircleSprite();
        coin.color = new Color(1f, 0.72f, 0.04f, 1f);
        CreateImage(
            coin.transform,
            "TokenInner",
            Vector2.zero,
            new Vector2(56f, 56f),
            new Color(1f, 0.88f, 0.16f, 1f),
            true);
    }

    private static void CreatePauseTitleAccents(Transform parent, float titleY)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int index = 0; index < 3; index++)
            {
                Image accent = CreateImage(
                    parent,
                    "PauseTitleAccent",
                    new Vector2(
                        side * (415f + index * 13f),
                        titleY + (index - 1) * 31f),
                    new Vector2(44f, 12f),
                    new Color(1f, 1f, 1f, 0.92f),
                    false);
                accent.rectTransform.localEulerAngles =
                    new Vector3(
                        0f,
                        0f,
                        side * (index - 1) * 22f);
            }
        }
    }

    private void BuildGameplayOverlay()
    {
        gameplayOverlay = new GameObject("ModernGameplayOverlay", typeof(RectTransform));
        gameplayOverlay.transform.SetParent(safeRoot, false);
        Stretch(gameplayOverlay.GetComponent<RectTransform>());
        BuildAirMeter(gameplayOverlay.transform);
        BuildRunStats(gameplayOverlay.transform);

        Button pause = CreatePauseActionButton(
            gameplayOverlay.transform, "GameplayPauseButton", "II", null,
            "PauseMenu/Buttons/PauseButtonBlueClean", Vector2.zero,
            new Vector2(112f, 112f), Cyan, MenuBlue, PauseGame, 52f, 0f);
        RectTransform stage = pause.transform.parent as RectTransform;
        stage.anchorMin = Vector2.one;
        stage.anchorMax = Vector2.one;
        stage.pivot = Vector2.one;
        stage.anchoredPosition = new Vector2(-24f, -24f);
        RectTransform pauseRect = pause.transform as RectTransform;
        pauseRect.anchoredPosition = Vector2.zero;
        pauseRect.sizeDelta = new Vector2(112f, 112f);
        pause.GetComponentInChildren<TMP_Text>(true).gameObject.SetActive(false);
        // The general action-button label has wide side margins. Use a centered
        // pair of bars so a small pause button keeps a full-size, balanced icon.
        RectTransform pauseGlyph = CreateRect("PauseGlyph", pause.transform);
        SetRect(pauseGlyph, new Vector2(0f, 4f), new Vector2(42f, 44f));
        CreateImage(pauseGlyph, "LeftBar", new Vector2(-12f, 0f), new Vector2(13f, 44f), Color.white, false);
        CreateImage(pauseGlyph, "RightBar", new Vector2(12f, 0f), new Vector2(13f, 44f), Color.white, false);

    }

    private const float RunStatHeight = 68f;
    private const float RunStatMinimumWidth = 170f;
    private const float RunStatTextInset = 94f;
    private const float RunStatRightPadding = 28f;

    private void BuildRunStats(Transform parent)
    {
        RectTransform row = CreateRect("GameplayRunStats", parent);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = Vector2.one;
        row.pivot = new Vector2(0f, 1f);
        row.offsetMin = new Vector2(24f, -316f);
        row.offsetMax = new Vector2(-24f, -166f);
        // Stacking the counters keeps their growing right edges independent.
        CanvasGroup group = row.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        gameplayScoreText = CreateRunStatCard(row, "RunScore",
            "MenuRefresh/run_score_counter", 0f);
        gameplayRunCoinsText = CreateRunStatCard(row, "RunCoins",
            "MenuRefresh/run_coin_counter", -82f);
        RefreshGameplayStats();
    }

    private static TMP_Text CreateRunStatCard(Transform parent, string name,
        string resource, float top)
    {
        RectTransform card = CreateRect(name, parent);
        card.anchorMin = card.anchorMax = new Vector2(0f, 1f);
        card.pivot = new Vector2(0f, 1f);
        card.anchoredPosition = new Vector2(0f, top);
        card.sizeDelta = new Vector2(RunStatMinimumWidth, RunStatHeight);
        Image background = card.gameObject.AddComponent<Image>();
        background.sprite = Resources.Load<Sprite>(resource);
        background.type = Image.Type.Sliced;
        background.raycastTarget = false;
        if (background.sprite != null)
        {
            // Imported borders protect the complete left icon and right cap;
            // only the empty blue middle stretches as the number grows.
            background.pixelsPerUnitMultiplier = background.sprite.rect.height / RunStatHeight;
        }
        else
        {
            background.sprite = GetRoundedSprite();
            background.color = MenuBlue;
        }
        TMP_Text value = CreateText(card, "Value", "0", Vector2.zero,
            Vector2.zero, 38f, Color.white, FontStyles.Normal, TextAlignmentOptions.Left);
        Stretch(value.rectTransform);
        value.rectTransform.offsetMin = new Vector2(RunStatTextInset, 0f);
        value.rectTransform.offsetMax = new Vector2(-RunStatRightPadding, 2f);
        value.enableAutoSizing = false;
        value.overflowMode = TextOverflowModes.Truncate;
        return value;
    }

    private static void SetRunStatValue(TMP_Text label, int amount)
    {
        RectTransform card = (RectTransform)label.transform.parent;
        RectTransform container = (RectTransform)card.parent;
        float available = Mathf.Max(RunStatMinimumWidth, container.rect.width);
        string number = Mathf.Max(0, amount).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        float textWidth = label.GetPreferredValues(number, float.PositiveInfinity, RunStatHeight).x;
        // Full Int32 values fit at normal portrait widths. An unusually narrow
        // safe area uses a compact number instead of shrinking or spilling text.
        if (RunStatTextInset + textWidth + RunStatRightPadding + 8f > available)
        {
            double value = Mathf.Max(0, amount);
            number = value >= 1000000000d ? (value / 1000000000d).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "B"
                : value >= 1000000d ? (value / 1000000d).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "M"
                : value >= 1000d ? (value / 1000d).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "K" : number;
            textWidth = label.GetPreferredValues(number, float.PositiveInfinity, RunStatHeight).x;
        }
        label.text = number;
        float required = Mathf.Max(RunStatMinimumWidth,
            Mathf.Ceil(RunStatTextInset + textWidth + RunStatRightPadding + 8f));
        // Grow immediately before rendering the new text. Keeping the previous
        // width avoids jitter from different digit widths within the same run.
        float width = Mathf.Min(available, Mathf.Max(card.sizeDelta.x, required));
        if (!Mathf.Approximately(card.sizeDelta.x, width))
            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }

    private void RefreshGameplayStats()
    {
        if (gameplayOverlay == null || !gameplayOverlay.activeInHierarchy) return;
        bool ended = gameManager != null && gameManager.IsGameOver;
        int score = ended ? gameManager.LastScore : scoreController != null ? scoreController.CurrentScore : 0;
        double distance = ended ? gameManager.LastDistance : scoreController != null ? scoreController.DistanceTravelled : 0d;
        // Preview the same base reward that GameManager settles at run end.
        // Never show the wallet balance or grant coins from a UI refresh.
        int coins = BalloonDogEconomy.CalculateRunCoins(distance);
        float available = gameplayScoreText != null
            ? ((RectTransform)gameplayScoreText.transform.parent.parent).rect.width : 0f;
        bool resized = !Mathf.Approximately(available, gameplayRunStatsWidth);
        gameplayRunStatsWidth = available;
        if (gameplayScoreText != null && (score != displayedRunScore || resized))
        {
            SetRunStatValue(gameplayScoreText, score);
            displayedRunScore = score;
        }
        if (gameplayRunCoinsText != null && (coins != displayedRunCoins || resized))
        {
            SetRunStatValue(gameplayRunCoinsText, coins);
            displayedRunCoins = coins;
        }
    }

    private static void BuildAirMeter(Transform parent)
    {
        RectTransform card = CreateRect("GameplayAirHud", parent);
        card.anchorMin = new Vector2(0f, 1f);
        card.anchorMax = Vector2.one;
        card.pivot = new Vector2(0f, 1f);
        card.offsetMin = new Vector2(24f, -150f);
        card.offsetMax = new Vector2(-160f, -22f);
        card.localScale = Vector3.one;
        Image shell = card.gameObject.AddComponent<Image>();
        shell.sprite = GetRoundedSprite();
        shell.type = Image.Type.Sliced;
        shell.color = new Color(.025f, .075f, .16f, .94f);
        shell.raycastTarget = false;
        Outline rim = card.gameObject.AddComponent<Outline>();
        rim.effectColor = new Color(.33f, .88f, 1f, .55f);
        rim.effectDistance = new Vector2(2f, -2f);

        Image wind = CreateImage(card, "AirWindIcon", Vector2.zero, new Vector2(78f, 78f), Color.white, false);
        wind.sprite = BalloonDogMenuArtwork.Get("air_wind_icon");
        wind.type = Image.Type.Simple;
        wind.preserveAspect = true;
        wind.rectTransform.anchorMin = wind.rectTransform.anchorMax = new Vector2(0f, .5f);
        wind.rectTransform.anchoredPosition = new Vector2(54f, 0f);

        TMP_Text status = CreateText(card, "HudAirStatus", "AIR", Vector2.zero,
            new Vector2(260f, 46f), 30f, Color.white, FontStyles.Normal, TextAlignmentOptions.Left);
        status.rectTransform.anchorMin = status.rectTransform.anchorMax = new Vector2(0f, 1f);
        status.rectTransform.pivot = new Vector2(0f, 1f);
        status.rectTransform.anchoredPosition = new Vector2(106f, -14f);
        TMP_Text value = CreateText(card, "HudAirPercentage", "100%", Vector2.zero,
            new Vector2(160f, 48f), 38f, Color.white, FontStyles.Normal, TextAlignmentOptions.Right);
        value.rectTransform.anchorMin = value.rectTransform.anchorMax = Vector2.one;
        value.rectTransform.pivot = Vector2.one;
        value.rectTransform.anchoredPosition = new Vector2(-24f, -10f);

        Image track = CreateImage(card, "AirTrack", Vector2.zero, Vector2.zero,
            new Color(0f, .14f, .22f), false);
        track.rectTransform.anchorMin = Vector2.zero;
        track.rectTransform.anchorMax = new Vector2(1f, 0f);
        track.rectTransform.offsetMin = new Vector2(106f, 18f);
        track.rectTransform.offsetMax = new Vector2(-24f, 66f);
        Outline tubeRim = track.gameObject.AddComponent<Outline>();
        tubeRim.effectColor = new Color(.035f, .36f, .43f, .9f);
        tubeRim.effectDistance = new Vector2(2f, -2f);
        track.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        Image trail = CreateImage(track.transform, "AirDamageTrail", Vector2.zero, Vector2.zero,
            new Color(1f, .91f, .55f, .65f), false);
        Stretch(trail.rectTransform);
        Image fill = CreateImage(track.transform, "AirFill", Vector2.zero, Vector2.zero,
            Color.white, false);
        Stretch(fill.rectTransform);
        // Filled Images clip the full-width artwork instead of compressing it.
        // The seven chambers stay fixed while even a fraction of one empties.
        Sprite tube = BalloonDogMenuArtwork.Get("air_tube_fill");
        foreach (Image layer in new[] { trail, fill })
        {
            layer.sprite = tube;
            layer.type = Image.Type.Filled;
            layer.fillMethod = Image.FillMethod.Horizontal;
            layer.fillOrigin = (int)Image.OriginHorizontal.Left;
            layer.fillAmount = 1f;
        }
        card.gameObject.AddComponent<BalloonDogAirHud>().Configure(
            FindAnyObjectByType<AirController>(), fill, trail, shell, value, status);
    }

    private void BuildToast()
    {
        RectTransform toast = CreateCard(
            safeRoot,
            "Toast",
            new Vector2(0f, -1040f),
            new Vector2(650f, 92f),
            new Color(0.035f, 0.025f, 0.085f, 0.96f),
            new Color(1f, 0.50f, 0.08f, 0.75f));
        toast.SetAsLastSibling();
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        toastGroup.interactable = false;
        toastText = CreateText(
            toast,
            "ToastText",
            string.Empty,
            Vector2.zero,
            new Vector2(590f, 70f),
            26f,
            Color.white,
            FontStyles.Bold,
            TextAlignmentOptions.Center);
    }

    private void CreateHeader(Transform parent, string title, UnityAction backAction)
    {
        CreateButton(
            parent,
            title + "BackButton",
            "<",
            new Vector2(-430f, 755f),
            new Vector2(105f, 105f),
            InkSoft,
            Color.white,
            backAction,
            44f);

        TMP_Text heading = CreateText(
            parent,
            title + "Title",
            title,
            new Vector2(0f, 755f),
            new Vector2(600f, 115f),
            64f,
            Color.white,
            FontStyles.Bold,
            TextAlignmentOptions.Center);
        AddTextShadow(heading, new Color(0f, 0f, 0f, 0.55f), new Vector2(4f, -5f));

        CreatePillText(
            parent,
            title + "Coins",
            BalloonDogEconomy.Coins.ToString("N0"),
            new Vector2(350f, 755f),
            new Vector2(270f, 80f),
            Orange,
            Ink).gameObject.AddComponent<BalloonDogCoinLabel>();
    }

    private void CreateTopBar(Transform parent, string screenName, UnityAction rightAction)
    {
        TMP_Text counter = CreatePillText(
            parent,
            screenName + "Tokens",
            BalloonDogEconomy.Coins.ToString("N0"),
            new Vector2(-365f, 1030f),
            new Vector2(290f, 92f),
            MenuCream,
            new Color(0.31f, 0.18f, 0.02f, 1f));
        counter.gameObject.AddComponent<BalloonDogCoinLabel>();
        if (screenName == "Market")
        {
            BalloonDogBalloonThemeRuntime.StyleWalletCounter((RectTransform)counter.transform.parent, counter, false);
            CreateGemCounter(parent, "MarketGems");
        }

        CreateButton(
            parent,
            screenName + "TopButton",
            screenName == "Settings" || screenName == "Privacy" ? "X" : string.Empty,
            new Vector2(430f, 1030f),
            new Vector2(105f, 105f),
            MenuBlue,
            Color.white,
            rightAction,
            46f);
    }

    private void CreateGemCounter(Transform parent, string name)
    {
        TMP_Text label = CreatePillText(parent, name, BalloonDogEconomy.Gems.ToString("N0"),
            Vector2.zero, new Vector2(290f, 96f), Color.white);
        label.gameObject.AddComponent<BalloonDogGemLabel>();
        BalloonDogBalloonThemeRuntime.StyleWalletCounter((RectTransform)label.transform.parent, label, true);
    }

    private static void CreateRibbon(Transform parent, string title, Vector2 position)
    {
        RectTransform ribbon = CreateCard(
            parent,
            title + "Ribbon",
            position,
            new Vector2(720f, 180f),
            MenuBlue,
            new Color(1f, 1f, 1f, 0.20f));

        CreateImage(
            ribbon,
            "GreenAccent",
            new Vector2(0f, -70f),
            new Vector2(520f, 18f),
            MenuGreen,
            false);

        CreateText(
            ribbon,
            "Label",
            title,
            new Vector2(0f, 8f),
            new Vector2(640f, 112f),
            54f,
            Color.white,
            FontStyles.Bold,
            TextAlignmentOptions.Center);
    }

    private static Button CreateRoundNavButton(
        Transform parent,
        string name,
        string label,
        Vector2 position,
        UnityAction action)
    {
        Button button = CreateButton(
            parent,
            name,
            label,
            position,
            new Vector2(118f, 118f),
            MenuBlue,
            Color.white,
            action,
            44f);
        Image image = button.GetComponent<Image>();
        image.sprite = GetCircleSprite();
        image.type = Image.Type.Simple;
        BalloonDogMenuArtwork.ApplyButtonBackground(image, false);
        return button;
    }

    private static Image CreateResourceImage(
        Transform parent,
        string name,
        string resourcePath,
        Vector2 position,
        Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = GetResourceSprite(resourcePath);
        image.color = Color.white;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static Button CreateTransparentButton(
        Transform parent,
        string name,
        Vector2 position,
        Vector2 size,
        UnityAction action)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, size);
        Image hitArea = rect.gameObject.AddComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0.001f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = hitArea;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
        rect.gameObject.AddComponent<MenuPressScale>();
        return button;
    }

    private static Sprite volumePill;

    private Slider CreateVolumeSlider(Transform parent, bool music)
    {
        RectTransform root = CreateRect(music ? "MusicVolume" : "EffectsVolume", parent);
        SetRect(root, new Vector2(104f, 0f), new Vector2(282f, 128f));
        root.gameObject.AddComponent<Image>().color = Color.clear;
        Slider slider = root.gameObject.AddComponent<Slider>();
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.transition = Selectable.Transition.None;
        slider.wholeNumbers = true;
        slider.maxValue = 100f;
        const float travel = 226f;
        const float thickness = 22f;
        const float knob = 66f;
        if (volumePill == null) volumePill = CreateRoundedSprite(42, 20f, true);

        Image Pill(Transform container, string name, float height, Color tint)
        {
            Image image = CreateImage(container, name, Vector2.zero,
                new Vector2(travel + height, height), tint, false);
            image.sprite = volumePill;
            image.pixelsPerUnitMultiplier = 40f / height;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        Color32 navy = new Color32(7, 46, 90, 255);
        var rim = Pill(root, "NavyRim", thickness + 16f, navy);
        AddGraphicShadow(rim, new Color(0f, .09f, .26f, .32f), new Vector2(0, -3f));
        Pill(root, "WhiteBorder", thickness + 8f, Color.white);
        var track = Pill(root, "Track", thickness, Color.white);
        track.gameObject.AddComponent<UiVerticalGradient>().Configure(
            new Color32(0, 62, 119, 255), new Color32(0, 107, 182, 255));

        // Slider drives both anchors along this shared path. The two end caps
        // extend beyond the path so the fill stays round and ends under the knob.
        var path = CreateRect("Travel", root);
        SetRect(path, Vector2.zero, new Vector2(travel, thickness));
        Image fill = Pill(path, "Level", thickness, Color.white);
        fill.rectTransform.sizeDelta = new Vector2(thickness, 0f);
        fill.gameObject.AddComponent<UiVerticalGradient>().Configure(
            new Color32(255, 247, 35, 255), new Color32(255, 191, 0, 255));
        slider.fillRect = fill.rectTransform;
        // A solid disk behind the transparent sprite keeps the outline round at small sizes.
        Image handle = CreateImage(path, "KnobRim", Vector2.zero,
            new Vector2(knob, knob - thickness), navy, true);
        AddGraphicShadow(handle, new Color(0f, .08f, .28f, .35f), new Vector2(0, -3f));
        Image dog = CreateImage(handle.transform, "Knob", Vector2.zero, Vector2.one * knob, Color.white, true);
        dog.sprite = Resources.Load<Sprite>("SettingsUI/BalloonDogKnob") ?? GetCircleSprite();
        dog.preserveAspect = true;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = dog;
        // Keep slider releases from also clicking the parent mute button.
        var events = root.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var released = new UnityEngine.EventSystems.EventTrigger.Entry
        {
            eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp
        };
        released.callback.AddListener(_ => PlayerPrefs.Save());
        events.triggers.Add(released);
        slider.onValueChanged.AddListener(percent =>
        {
            float level = percent / 100f;
            if (music)
            {
                PlayerPrefs.SetFloat(MasterVolumeKey, level);
                if (level > 0f) PlayerPrefs.SetFloat(LastMusicKey, level);
            }
            else
            {
                if (level > 0f) PlayerPrefs.SetFloat(GameAudioController.EffectsVolumeKey, level);
                if (IsSoundEnabled() != (level > 0f)) ToggleSound();
            }
            ApplySavedAudioSettings();
            RefreshSettingsViews();
        });
        return slider;
    }

    private ToggleRowView CreateToggleRow(
        Transform parent, string label, Vector2 position, UnityAction action)
    {
        Button row = CreatePauseActionButton(parent, label + "Toggle", string.Empty,
            string.Empty, "SettingsUI/Blue", position, new Vector2(900f, 180f),
            Cyan, MenuBlue, action, 48f, 0f);
        row.GetComponentInChildren<TMP_Text>(true).gameObject.SetActive(false);
        string icon = label == "MUSIC" ? "music-note" : label == "SFX" ? "volume-high" : "vibrate";
        CreateResourceImage(row.transform, label + "Icon", "SettingsUI/" + icon,
            new Vector2(-340f, 0f), new Vector2(85f, 85f));
        TMP_Text caption = CreatePauseText(row.transform, label + "Label", label,
            new Vector2(-40f, 0f), new Vector2(450f, 115f), 48f,
            Color.white, TextAlignmentOptions.Left);
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 28f;
        caption.fontSizeMax = 48f;
        // ON/OFF is part of the main row; there is no nested state button.
        TMP_Text stateLabel = CreatePauseText(
            row.transform, label + "State", "OFF",
            new Vector2(310f, 0f), new Vector2(210f, 105f),
            38f, Color.white, TextAlignmentOptions.Center);
        if (label == "MUSIC" || label == "SFX")
        {
            SetRect(caption.rectTransform, new Vector2(-163f, 0f), new Vector2(214f, 100f));
            caption.fontSizeMin = 30f;
            caption.fontSizeMax = 52f;
            SetRect(stateLabel.rectTransform, new Vector2(325f, 0f), new Vector2(142f, 100f));
            stateLabel.enableAutoSizing = true;
            stateLabel.fontSizeMin = 21f;
            stateLabel.fontSizeMax = 37f;
            if (label == "MUSIC") musicSlider = CreateVolumeSlider(row.transform, true);
            else effectsSlider = CreateVolumeSlider(row.transform, false);
        }
        Image rowBackground = row.GetComponent<Image>();
        return new ToggleRowView
        {
            StateLabel = stateLabel,
            StateBackground = rowBackground
        };
    }

    private void StartGame()
    {
        if (!BalloonDogOnline.Ready || menuLaunchInProgress) return;
        if (mainScreen != null && mainScreen.activeInHierarchy &&
            mainScreen.TryGetComponent(out BalloonDogMenuShowcase showcase))
        {
            StartCoroutine(LaunchFromShowcase(showcase));
            return;
        }
        StartRunImmediately();
    }

    private IEnumerator LaunchFromShowcase(BalloonDogMenuShowcase showcase)
    {
        menuLaunchInProgress = true;
        GameObject leavingScreen = mainScreen;
        try
        {
            // LeaveMenu reveals the world camera while the menu is still fading.
            FindAnyObjectByType<BalloonDogEndlessRunner>()?.PlacePlayerOnStartFloor();
            FindAnyObjectByType<StartCountdownController>()?.Prepare();
            yield return showcase.LeaveMenu();
        }
        finally { menuLaunchInProgress = false; }
        while (!BalloonDogOnline.Ready) yield return null;
        if (leavingScreen != null && leavingScreen == mainScreen && leavingScreen.activeInHierarchy)
            StartRunImmediately();
    }

    private void StartRunImmediately()
    {
        resultRewardGranted = false;
        lastRunReward = 0;
        pauseActionInProgress = false;
        GameAudioController.SetPaused(false);
        HideAllScreens();
        gameplayOverlay.SetActive(true);
        menuController ??= FindAnyObjectByType<MainMenuController>();
        menuController?.SetGameplayPaused(false);
        menuController?.StartGame();
    }

    private void PauseGame()
    {
        if (pauseActionInProgress || Time.timeScale <= 0f ||
            (gameManager != null && gameManager.IsGameOver) ||
            (pauseScreen != null && pauseScreen.activeSelf))
        {
            return;
        }

        menuController ??= FindAnyObjectByType<MainMenuController>();
        scoreController ??= FindAnyObjectByType<ScoreController>();
        menuController?.SetGameplayPaused(true);
        GameAudioController.SetPaused(true);
        Time.timeScale = 0f;
        gameplayOverlay.SetActive(false);
        HideAllScreens();
        pauseScreen.SetActive(true);
        pauseScreen.transform.SetAsLastSibling();
        RefreshPauseStats();
        pauseAnimator?.PlayShow();
    }

    private void ResumeGame()
    {
        if (pauseActionInProgress)
        {
            return;
        }

        pauseActionInProgress = true;
        if (pauseAnimator != null)
        {
            pauseAnimator.PlayHide(CompleteResume);
            return;
        }

        CompleteResume();
    }

    private void CompleteResume()
    {
        HideAllScreens();
        gameplayOverlay.SetActive(true);
        menuController ??= FindAnyObjectByType<MainMenuController>();
        menuController?.SetGameplayPaused(false);
        GameAudioController.SetPaused(false);
        Time.timeScale = 1f;
        pauseActionInProgress = false;
        ApplyBackgroundPause();
    }

    private void RestartGame()
    {
        if (!BeginPauseExit())
        {
            return;
        }

        if (pauseAnimator != null)
        {
            pauseAnimator.PlayHide(CompleteRestart);
            return;
        }

        CompleteRestart();
    }

    private void CompleteRestart()
    {
        PreparePauseSceneTransition();
        gameManager ??= GameManager.Instance ?? FindAnyObjectByType<GameManager>();
        if (gameManager == null)
        {
            RestorePauseAfterFailedSceneAction();
            return;
        }

        gameManager.RestartGame();
    }

    private void ReturnToMainMenu()
    {
        if (!BeginPauseExit())
        {
            return;
        }

        if (pauseAnimator != null)
        {
            pauseAnimator.PlayHide(CompleteReturnToMainMenu);
            return;
        }

        CompleteReturnToMainMenu();
    }

    private void CompleteReturnToMainMenu()
    {
        PreparePauseSceneTransition();
        gameManager ??= GameManager.Instance ?? FindAnyObjectByType<GameManager>();
        if (gameManager == null)
        {
            RestorePauseAfterFailedSceneAction();
            return;
        }

        gameManager.ReturnToMainMenu();
    }

    private void OpenPauseSettings()
    {
        if (pauseActionInProgress)
        {
            return;
        }

        ShowSettingsScreen(SettingsReturnTarget.Pause);
    }

    private bool BeginPauseExit()
    {
        if (pauseActionInProgress)
        {
            return false;
        }

        pauseActionInProgress = true;
        return true;
    }

    private void PreparePauseSceneTransition()
    {
        menuController ??= FindAnyObjectByType<MainMenuController>();
        menuController?.SetGameplayPaused(false);
        GameAudioController.SetPaused(false);
        Time.timeScale = 1f;
    }

    private void RestorePauseAfterFailedSceneAction()
    {
        pauseActionInProgress = false;
        menuController?.SetGameplayPaused(true);
        GameAudioController.SetPaused(true);
        Time.timeScale = 0f;
        if (pauseScreen != null)
        {
            pauseScreen.SetActive(true);
            pauseAnimator?.PlayShow();
        }
    }

    private void ShowMainScreen()
    {
        pauseWhenRunning = false;
        pauseActionInProgress = false;
        GameAudioController.SetPaused(false);
        menuController ??= FindAnyObjectByType<MainMenuController>();
        menuController?.SetGameplayPaused(false);
        Time.timeScale = 0f;
        HideAllScreens();
        gameplayOverlay.SetActive(false);
        mainScreen.SetActive(true);
        menuTheme?.RefreshMainMenu();
        DisableLegacyPanels();
        RefreshPersistentViews();
    }

    private void ShowMarketScreen()
    {
        HideAllScreens();
        gameplayOverlay.SetActive(false);
        marketScreen.SetActive(true);
        ShowMarketTab(true);
        RefreshPersistentViews();
        ApplyMarketTitanFont();
    }

    private void ShowSkinsScreen()
    {
        HideAllScreens();
        gameplayOverlay.SetActive(false);
        skinsScreen.SetActive(true);
        RefreshPersistentViews();
    }

    private void ShowSettingsScreen(SettingsReturnTarget returnTarget)
    {
        settingsReturnTarget = returnTarget;
        Time.timeScale = 0f;
        EnsureCurrentSettingsScreen();
        ShowLanguages(false);
        HideAllScreens();
        gameplayOverlay.SetActive(false);
        settingsScreen.SetActive(true);
        RefreshSettingsViews();
    }

    private void EnsureCurrentSettingsScreen()
    {
        if (settingsScreen != null &&
            settingsScreen.transform.Find(SettingsLayoutMarkerName) != null)
        {
            return;
        }

        if (settingsScreen != null)
        {
            settingsScreen.SetActive(false);
            Destroy(settingsScreen);
        }

        settingsScreen = null;
        musicToggle = null;
        soundToggle = null;
        vibrationToggle = null;
        BuildSettingsScreen();
        BindMenuClicks(settingsScreen.transform);
    }

    private void CloseSettings()
    {
        PlayerPrefs.Save();
        if (settingsReturnTarget == SettingsReturnTarget.Pause)
        {
            HideAllScreens();
            pauseScreen.SetActive(true);
            RefreshPauseStats();
            pauseAnimator?.PlayShow();
            return;
        }

        ShowMainScreen();
    }

    private void ShowPrivacyScreen()
    {
        privacyReturnToSettings = true;
        if (pauseScreen != null && pauseScreen.activeSelf)
        {
            settingsReturnTarget = SettingsReturnTarget.Pause;
        }

        HideAllScreens();
        gameplayOverlay.SetActive(false);
        privacyScreen.SetActive(true);
    }

    private void ShowPrivacyFromMain()
    {
        privacyReturnToSettings = false;
        HideAllScreens();
        gameplayOverlay.SetActive(false);
        privacyScreen.SetActive(true);
    }

    private void ShowSettingsFromPrivacy()
    {
        if (privacyReturnToSettings)
        {
            ShowSettingsScreen(settingsReturnTarget);
        }
        else
        {
            ShowMainScreen();
        }
    }

    private void ShowGameplayOverlay()
    {
        HideAllScreens();
        gameplayOverlay.SetActive(true);
    }

    private void HideAllScreens()
    {
        CloseLegendaryDialog();
        HideMissionsImmediately();
        SetActive(mainScreen, false);
        SetActive(marketScreen, false);
        SetActive(coinPacksScreen, false);
        SetActive(gemPacksScreen, false);
        SetActive(skinsScreen, false);
        SetActive(settingsScreen, false);
        SetActive(privacyScreen, false);
        SetActive(resultScreen, false);
        SetActive(pauseScreen, false);
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null)
        {
            target.SetActive(active);
        }
    }

    private void HandleGameEnded()
    {
        if (gameManager == null || !gameManager.IsResultFinalized || resultScreen == null)
        {
            return;
        }

        if (!resultRewardGranted)
        {
            // The manager settles and saves the run once, independently of UI rebuilds.
            lastRunReward = gameManager.LastCoinsReward;
            resultBonusClaimed = gameManager.IsDoubleRewardClaimed;
            resultRewardGranted = true;
            bool hasReward = lastRunReward > 0;
            if (resultBonusButton != null) resultBonusButton.interactable = hasReward && !resultBonusClaimed;
            if (resultBonusClaimed && resultBonusHint != null) resultBonusHint.text = "2X REWARD CLAIMED";
            if (!hasReward && resultBonusHint != null) resultBonusHint.text = "RUN TO EARN REWARDS";
        }

        if (resultTitleArtwork != null) resultTitleArtwork.gameObject.SetActive(true);
        if (resultReasonText != null)
        {
            resultReasonText.text = string.IsNullOrWhiteSpace(gameManager.LastEndReason)
                ? "KEEP GOING"
                : BalloonDogLanguage.Translate(gameManager.LastEndReason.ToUpperInvariant());
        }
        resultScoreText.text = gameManager.LastScore.ToString("N0");
        resultBestText.text = GameManager.BestScore.ToString("N0");
        RefreshResultRewardValues();
        bool showBonus = lastRunReward > 0;
        resultBonusButton.gameObject.SetActive(showBonus);
        resultBonusHint.gameObject.SetActive(showBonus);
        resultMenuLabel.text = "MAIN MENU";
        resultMenuSlot.anchoredPosition = new Vector2(0f, showBonus ? -1022f : -730f);

        HideAllScreens();
        gameplayOverlay.SetActive(false);
        resultScreen.SetActive(true);
        resultScreen.transform.SetAsLastSibling();
        Time.timeScale = 0f;
        RefreshPersistentViews();
    }

    private void RefreshResultRewardValues()
    {
        long multiplier = resultBonusClaimed ? 2L : 1L;
        if (resultRewardText != null) resultRewardText.text = "+" + (lastRunReward * multiplier).ToString("N0");
    }

    private void WatchAdForGems()
    {
        if (gemAdPending) return;
        if (BalloonDogContinuePrompt.ShowRewardedAd == null) { ShowToast("AD NOT AVAILABLE"); return; }
        gemAdPending = true;
        int request = ++gemAdGeneration;
        try
        {
            BalloonDogContinuePrompt.ShowRewardedAd(success => resultAdCallbacks.Enqueue(() =>
            {
                if (request != gemAdGeneration || !gemAdPending) return;
                gemAdPending = false;
                gemAdGeneration++;
                if (success) { BalloonDogEconomy.AddGems(5); ShowToast("+5 GEMS"); }
                else ShowToast("AD NOT COMPLETED");
            }));
        }
        catch (System.Exception error)
        {
            gemAdPending = false;
            gemAdGeneration++;
            ShowToast("AD NOT AVAILABLE");
            Debug.LogWarning("Gem reward ad failed: " + error.Message, this);
        }
    }

    private GameObject legendaryDialog;

    private void CloseLegendaryDialog()
    {
        if (legendaryDialog == null) return;
        legendaryDialog.SetActive(false);
        Destroy(legendaryDialog);
        legendaryDialog = null;
    }

    private void ShowLegendaryOffer(BalloonDogSkinDefinition skin)
    {
        if (legendaryDialog != null || wheelSpinning || !skinsScreen.activeInHierarchy) return;
        var overlay = CreateRect("LegendaryOffer", skinsScreen.transform);
        Stretch(overlay);
        legendaryDialog = overlay.gameObject;
        overlay.gameObject.AddComponent<Image>().color = new Color(.01f, .05f, .17f, .81f);
        var content = CreateRect("OfferContent", overlay);
        SetRect(content, Vector2.zero, new Vector2(1080,1920));
        content.gameObject.AddComponent<BalloonDogSettingsFit>();
        Color gold = new Color(1f,.82f,.24f);
        var card = CreateCard(content, "Offer", Vector2.zero, new Vector2(916,950),
            new Color(.055f,.18f,.4f), gold);
        int balance = BalloonDogEconomy.Gems;
        int price = BalloonDogEconomy.LegendaryGemPrice;
        bool enough = balance >= price;
        void Line(string name, string text, float y, float size, Color color)
        {
            var label = CreatePauseText(card, name, text, new Vector2(0,y), new Vector2(820,size*1.55f),
                size, color, TextAlignmentOptions.Center);
            FitLanguageText(label);
        }
        Line("Rarity", "LEGENDARY", 370, 40, gold);
        Line("SkinName", skin.DisplayName, 258, 76, Color.white);
        CreateResourceImage(card, "GemIcon", "MarketUI/Extras/Icon_Gems",
            new Vector2(-126,114), new Vector2(108,108));
        CreatePauseText(card, "Cost", price.ToString(), new Vector2(62,114),
            new Vector2(240,118), 86, Color.white, TextAlignmentOptions.Center);
        Line("Balance", BalloonDogLanguage.Translate("BALANCE") + "  " +
            BalloonDogLanguage.CurrencyAmount(balance, "GEMS"), 4, 36, Color.white);
        if (!enough) Line("Shortfall", "NOT ENOUGH GEMS", -66, 32, gold);
        CreatePauseActionButton(card, "BuyLegendary", enough ? "BUY & EQUIP" : "GEM SHOP",
            null, "SettingsUI/Mint", new Vector2(0,-193), new Vector2(790,152), MenuGreen, Cyan,
            () =>
            {
                if (legendaryDialog != overlay.gameObject || !BalloonDogOnline.Ready || wheelSpinning) return;
                CloseLegendaryDialog();
                if (BalloonDogEconomy.IsOwned(skin.Id)) return;
                if (!enough || BalloonDogEconomy.Gems < price) { ShowCurrencyPacks(true); return; }
                if (!BalloonDogEconomy.TryBuyLegendary(skin.Id)) return;
                BalloonDogSkinSystem.ApplySelectedSkin();
                RefreshPersistentViews();
                ShowToast("UNLOCKED + EQUIPPED");
            }, 46, 0);
        CreatePauseActionButton(card, "CancelPurchase", "CANCEL", null, "SettingsUI/Blue",
            new Vector2(0,-353), new Vector2(790,130), MenuBlue, Cyan, CloseLegendaryDialog, 42, 0);
    }

    private void HandleSkinAction(string skinId, bool marketMode)
    {
        bool owned = BalloonDogEconomy.IsOwned(skinId);
        bool success;

        if (owned)
        {
            success = BalloonDogEconomy.Equip(skinId);
        }
        else if (BalloonDogEconomy.FindSkin(skinId).Rarity == BalloonDogSkinRarity.Legendary)
        {
            ShowLegendaryOffer(BalloonDogEconomy.FindSkin(skinId));
            return;
        }
        else if (marketMode)
        {
            ShowMarketScreen();
            ShowToast("USE THE MARKET REWARD WHEEL");
            return;
        }
        else
        {
            ShowMarketScreen();
            ShowToast("UNLOCK IT IN THE MARKET");
            return;
        }

        if (success)
        {
            BalloonDogSkinSystem.ApplySelectedSkin();
            RefreshPersistentViews();
        }
    }

    private void StartWheelUnlock()
    {
        if (wheelSpinning)
        {
            return;
        }

        if (BalloonDogEconomy.AllSkinsOwned)
        {
            ShowToast("ALL SKINS ARE OWNED");
            return;
        }

        if (BalloonDogEconomy.Coins < WheelTokenCost)
        {
            ShowToast("NOT ENOUGH COINS");
            return;
        }

        StartCoroutine(AnimateWheelUnlock());
    }

    private IEnumerator AnimateWheelUnlock()
    {
        int quotedCost = WheelTokenCost;
        int opening = BalloonDogEconomy.CasesOpened;
        var reward = BalloonDogEconomy.PeekNextLockedSkin();
        wheelSpinning = true;
        if (wheelButton != null)
        {
            wheelButton.interactable = false;
        }
        if (wheelButtonLabel != null)
        {
            wheelButtonLabel.text = "OPENING...";
        }

        const float cardStep = 275f;
        const int steps = 15;
        for (int step = 0; step < steps && wheelTransform != null; step++)
        {
            Vector2 from = Vector2.zero;
            Vector2 to = new Vector2(-cardStep, 0f);
            float duration = Mathf.Lerp(0.07f, 0.25f, step / (float)(steps - 1));
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalized = Mathf.Clamp01(elapsed / duration);
                float eased = normalized * normalized * (3f - 2f * normalized);
                wheelTransform.anchoredPosition = Vector2.LerpUnclamped(from, to, eased);
                yield return null;
            }
            wheelTransform.anchoredPosition = Vector2.zero;
        }

        if (caseSelectionFrame != null)
        {
            for (int pulse = 0; pulse < 2; pulse++)
            {
                float elapsed = 0f;
                while (elapsed < 0.18f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float scale = 1f + Mathf.Sin(elapsed / 0.18f * Mathf.PI) * 0.10f;
                    caseSelectionFrame.localScale = Vector3.one * scale;
                    yield return null;
                }
            }
            caseSelectionFrame.localScale = Vector3.one;
        }

        if (BalloonDogEconomy.TryClaimCase(quotedCost, opening, reward, out BalloonDogSkinDefinition unlocked))
        {
            BalloonDogSkinSystem.ApplySelectedSkin();
            ShowToast(BalloonDogLanguage.Translate(unlocked.DisplayName) + " · " + BalloonDogLanguage.Translate("UNLOCKED + EQUIPPED"));
        }
        else
        {
            ShowToast("CASE COULD NOT BE OPENED");
        }

        wheelSpinning = false;
        RefreshPersistentViews();
    }

    private void ToggleSound()
    {
        menuController ??= FindAnyObjectByType<MainMenuController>();
        menuController?.ToggleSound();
        ApplySavedAudioSettings();
        RefreshSettingsViews();
    }

    private void ToggleMusic()
    {
        float current = PlayerPrefs.GetFloat(MasterVolumeKey, .85f);
        if (current > 0f) PlayerPrefs.SetFloat(LastMusicKey, current);
        float volume = IsMusicEnabled() ? 0f : PlayerPrefs.GetFloat(LastMusicKey, .85f);
        PlayerPrefs.SetFloat(MasterVolumeKey, volume);
        PlayerPrefs.Save();
        ApplySavedAudioSettings();
        RefreshSettingsViews();
    }

    private void ToggleVibration()
    {
        menuController ??= FindAnyObjectByType<MainMenuController>();
        menuController?.ToggleVibration();
        RefreshSettingsViews();
    }

    private void ApplySavedAudioSettings()
    {
        float volume = PlayerPrefs.GetFloat(MasterVolumeKey, 0.85f);
        GameAudioController.SetMix(IsSoundEnabled(), volume);
    }

    private void RefreshPauseStats()
    {
        scoreController ??= FindAnyObjectByType<ScoreController>();
        if (pauseScoreText != null)
        {
            int score = scoreController != null
                ? scoreController.CurrentScore
                : 0;
            pauseScoreText.text = score.ToString("N0");
        }

        if (pauseTokenText != null)
        {
            pauseTokenText.text =
                BalloonDogEconomy.CalculateRunCoins(scoreController != null ? scoreController.DistanceTravelled : 0d).ToString("N0");
        }
    }

    private void RefreshPersistentViews()
    {
        int coins = BalloonDogEconomy.Coins;
        int gems = BalloonDogEconomy.Gems;
        BalloonDogSkinDefinition equipped = BalloonDogEconomy.EquippedSkin;

        if (coinText != null)
        {
            coinText.text = coins.ToString("N0");
        }
        if (mainBestText != null)
        {
            mainBestText.text = BalloonDogLanguage.Translate("BEST") + "  " + GameManager.BestScore.ToString("N0");
        }
        if (equippedNameText != null)
        {
            equippedNameText.text = "EQUIPPED  •  " + equipped.DisplayName;
        }
        if (gameplaySkinText != null)
        {
            gameplaySkinText.text = equipped.DisplayName;
        }

        foreach (Image part in menuPreviewParts)
        {
            if (part != null)
            {
                part.color = equipped.PrimaryColor;
            }
        }

        foreach (SkinCardView view in skinCards)
        {
            RefreshSkinCard(view, coins, equipped.Id);
        }

        foreach (BalloonDogCoinLabel label in
                 safeRoot != null
                     ? safeRoot.GetComponentsInChildren<BalloonDogCoinLabel>(true)
                     : new BalloonDogCoinLabel[0])
        {
            TMP_Text text = label.GetComponent<TMP_Text>();
            if (text != null)
            {
                text.text = coins.ToString("N0");
            }
        }

        if (safeRoot != null)
            foreach (BalloonDogGemLabel label in safeRoot.GetComponentsInChildren<BalloonDogGemLabel>(true))
            {
                TMP_Text text = label.GetComponent<TMP_Text>();
                if (text != null) text.text = gems.ToString("N0");
            }

        RefreshWheelView();
        RefreshSettingsViews();
        RefreshPauseStats();
    }

    private void RefreshWheelView()
    {
        if (wheelNextText == null || wheelButton == null)
        {
            return;
        }

        Image buttonImage = wheelButton.GetComponent<Image>();
        if (BalloonDogEconomy.AllSkinsOwned)
        {
            wheelNextText.text = "COLLECTION COMPLETE";
            wheelNextText.color = Lime;
            wheelButton.interactable = false;
            if (buttonImage != null)
            {
                buttonImage.color = new Color(0.72f, 0.82f, 0.76f, 0.78f);
            }
            return;
        }

        bool canOpen = BalloonDogEconomy.Coins >= WheelTokenCost;
        if (!wheelSpinning)
        {
            wheelNextText.text = canOpen
                ? BalloonDogLanguage.Translate("ONE OPENING") + "  •  " + BalloonDogLanguage.CurrencyAmount(WheelTokenCost, "COINS")
                : BalloonDogLanguage.Format("NEED {0} COINS", WheelTokenCost);
        }
        wheelNextText.color = canOpen
            ? new Color(0.76f, 0.94f, 1f, 1f)
            : new Color(1f, 0.64f, 0.50f, 1f);
        wheelButton.interactable = !wheelSpinning && canOpen;
        if (buttonImage != null)
        {
            buttonImage.color = canOpen
                ? Color.white
                : new Color(0.55f, 0.60f, 0.68f, 0.76f);
        }
    }

    private static void RefreshSkinCard(SkinCardView view, int coins, string equippedId)
    {
        if (view == null || view.ActionButton == null)
        {
            return;
        }

        bool owned = BalloonDogEconomy.IsOwned(view.Skin.Id);
        bool equipped = string.Equals(view.Skin.Id, equippedId);
        Image buttonImage = view.ActionButton.GetComponent<Image>();

        if (equipped)
        {
            view.Status.text = "CURRENT LOOK";
            view.Status.color = MenuGreen;
            view.ActionLabel.text = "EQUIPPED";
            buttonImage.color = MenuGreen;
            view.ActionButton.interactable = false;
        }
        else if (owned)
        {
            view.Status.text = "OWNED";
            view.Status.color = MenuGreen;
            view.ActionLabel.text = "EQUIP";
            buttonImage.color = MenuBlue;
            view.ActionButton.interactable = true;
        }
        else if (view.Skin.Rarity == BalloonDogSkinRarity.Legendary)
        {
            view.Status.text = "LOCKED";
            view.Status.color = MenuCream;
            view.ActionLabel.text = BalloonDogLanguage.CurrencyAmount(BalloonDogEconomy.LegendaryGemPrice, "GEMS");
            view.ActionButton.interactable = true;
        }
        else if (view.MarketMode)
        {
            view.Status.text = coins >= view.Skin.Price ? "AVAILABLE" : "KEEP RUNNING";
            view.Status.color = coins >= view.Skin.Price ? MenuCream : Muted;
            view.ActionLabel.text = BalloonDogLanguage.CurrencyAmount(view.Skin.Price, "COINS");
            buttonImage.color = coins >= view.Skin.Price ? MenuGreen : MenuBlueDark;
            view.ActionButton.interactable = true;
        }
        else
        {
            view.Status.text = "LOCKED";
            view.Status.color = new Color(0.72f, 0.84f, 0.92f, 1f);
            view.ActionLabel.text = "MARKET";
            buttonImage.color = MenuBlueDark;
            view.ActionButton.interactable = true;
        }
        if (!view.MarketMode)
        {
            buttonImage.color = Color.white;
            if (view.Card != null) view.Card.localScale = Vector3.one * (equipped ? .96f : 1f);
        }
    }

    private void RefreshSettingsViews()
    {
        musicSlider?.SetValueWithoutNotify(100f * PlayerPrefs.GetFloat(MasterVolumeKey, .85f));
        effectsSlider?.SetValueWithoutNotify(IsSoundEnabled() ? 100f * PlayerPrefs.GetFloat(GameAudioController.EffectsVolumeKey, 1f) : 0f);
        if (musicToggle != null)
        {
            SetToggleVisual(musicToggle, IsMusicEnabled());
        }

        if (soundToggle != null)
        {
            bool enabled = IsSoundEnabled();
            SetToggleVisual(soundToggle, enabled);
        }

        if (vibrationToggle != null)
        {
            SetToggleVisual(vibrationToggle, MainMenuController.VibrationEnabled);
        }
    }

    private static void SetToggleVisual(ToggleRowView view, bool enabled)
    {
        if (view.StateLabel != null)
        {
            view.StateLabel.text = enabled ? "ON" : "OFF";
            view.StateLabel.color = Color.white;
            BalloonDogTitanFont.Apply(view.StateLabel);
        }
        if (view.StateBackground != null)
        {
            ApplyPauseButtonBackground(
                view.StateBackground,
                enabled
                    ? "SettingsUI/Mint"
                    : "SettingsUI/Blue");
        }
    }

    private static bool IsSoundEnabled()
    {
        return PlayerPrefs.GetInt(SoundPreferenceKey, 1) == 1;
    }

    private static bool IsMusicEnabled()
    {
        return PlayerPrefs.GetFloat(MasterVolumeKey, 0.85f) > 0.001f;
    }

    private static bool DetectGameplayState()
    {
        if (MainMenuController.StartImmediatelyOnNextSceneLoad) return true;
        GameObject legacyMain = FindNamedSceneObject("MainMenuPanel");
        if (legacyMain != null && legacyMain.activeSelf)
        {
            return false;
        }

        GameObject gameplayHud = FindNamedSceneObject("V5GameplayHud");
        if (gameplayHud != null && gameplayHud.activeSelf)
        {
            return true;
        }

        return Time.timeScale > 0.01f;
    }

    private void ShowToast(string message)
    {
        if (toastText == null || toastGroup == null)
        {
            return;
        }

        toastText.text = message;
        toastTimer = 2.2f;
        toastGroup.alpha = 1f;
        toastGroup.transform.SetAsLastSibling();
    }

    private void UpdateToast()
    {
        if (toastGroup == null)
        {
            return;
        }

        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 1f, Time.unscaledDeltaTime * 8f);
            return;
        }

        toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 0f, Time.unscaledDeltaTime * 4f);
    }

    private GameObject CreateScreen(string name, Color top, Color bottom)
    {
        RectTransform root = CreateRect(name, safeRoot);
        Stretch(root);

        Image background = root.gameObject.AddComponent<Image>();
        background.color = Color.white;
        background.raycastTarget = true;
        UiVerticalGradient gradient = root.gameObject.AddComponent<UiVerticalGradient>();
        gradient.Configure(top, bottom);

        RectTransform pattern = CreateRect("FigmaPattern", root);
        Stretch(pattern);
        Image patternImage = pattern.gameObject.AddComponent<Image>();
        patternImage.sprite = GetPatternSprite();
        patternImage.type = Image.Type.Tiled;
        patternImage.pixelsPerUnitMultiplier = 0.72f;
        patternImage.color = new Color(1f, 1f, 1f, 0.065f);
        patternImage.raycastTarget = false;
        return root.gameObject;
    }

    private static RectTransform CreateCard(
        Transform parent,
        string name,
        Vector2 position,
        Vector2 size,
        Color fill,
        Color outlineColor)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = GetRoundedSprite();
        image.type = Image.Type.Sliced;
        image.color = fill;
        image.raycastTarget = true;

        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(3f, -3f);

        AddGraphicShadow(image, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -9f));
        return rect;
    }

    private static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 position,
        Vector2 size,
        Color backgroundColor,
        Color labelColor,
        UnityAction action,
        float fontSize)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, size);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = GetRoundedSprite();
        image.type = Image.Type.Sliced;
        image.color = backgroundColor;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
        colors.pressedColor = new Color(0.78f, 0.78f, 0.82f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.48f, 0.48f, 0.55f, 0.72f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        if (action != null)
        {
            button.onClick.AddListener(action);
        }
        button.onClick.AddListener(GameAudioController.PlayMenuClick);

        rect.gameObject.AddComponent<MenuPressScale>();
        AddGraphicShadow(image, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -8f));

        TMP_Text text = CreateText(
            rect,
            "Label",
            label,
            Vector2.zero,
            size - new Vector2(26f, 18f),
            fontSize,
            labelColor,
            FontStyles.Bold,
            TextAlignmentOptions.Center);
        text.raycastTarget = false;
        BalloonDogMenuArtwork.ApplyButtonColor(image, backgroundColor);
        return button;
    }

    private static TMP_Text CreatePillText(
        Transform parent,
        string name,
        string text,
        Vector2 position,
        Vector2 size,
        Color background,
        Color? foreground = null)
    {
        RectTransform card = CreateCard(
            parent,
            name,
            position,
            size,
            background,
            new Color(1f, 1f, 1f, 0.08f));
        TMP_Text label = CreateText(
            card,
            "Label",
            text,
            Vector2.zero,
            size - new Vector2(24f, 14f),
            28f,
            foreground ?? Color.white,
            FontStyles.Bold,
            TextAlignmentOptions.Center);
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        label.fontSizeMax = 30f;
        return label;
    }

    private static TMP_Text CreateText(
        Transform parent,
        string name,
        string text,
        Vector2 position,
        Vector2 size,
        float fontSize,
        Color color,
        FontStyles style,
        TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, size);
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        BalloonDogTitanFont.Apply(label);
        label.alignment = alignment;
        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        if (BalloonDogLanguage.HasTranslation(text) || name is "SkinStatus" or "ToastText" or "PermanentHint" or "Caption")
            FitLanguageText(label);
        label.raycastTarget = false;
        return label;
    }

    private static Image CreateImage(
        Transform parent,
        string name,
        Vector2 position,
        Vector2 size,
        Color color,
        bool circle)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = circle ? GetCircleSprite() : GetRoundedSprite();
        image.type = circle ? Image.Type.Simple : Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void CreateDecorBubble(
        Transform parent,
        Vector2 position,
        float size,
        float alpha)
    {
        Image bubble = CreateImage(
            parent,
            "DecorBubble",
            position,
            Vector2.one * size,
            new Color(1f, 1f, 1f, alpha),
            true);
        bubble.transform.SetAsFirstSibling();
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject.GetComponent<RectTransform>();
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private static void AddGraphicShadow(Graphic graphic, Color color, Vector2 distance)
    {
        Shadow shadow = graphic.gameObject.AddComponent<Shadow>();
        shadow.effectColor = color;
        shadow.effectDistance = distance;
        shadow.useGraphicAlpha = true;
    }

    private static void AddTextShadow(TMP_Text text, Color color, Vector2 distance)
    {
        AddGraphicShadow(text, color, distance);
    }

    private static void RemoveButtonShadow(Button button)
    {
        if (button == null)
        {
            return;
        }

        foreach (Shadow shadow in button.GetComponents<Shadow>())
        {
            if (Application.isPlaying) Destroy(shadow);
            else DestroyImmediate(shadow);
        }
    }

    private static Sprite GetRoundedSprite()
    {
        if (roundedSprite == null)
        {
            roundedSprite = CreateRoundedSprite(64, 18f, true);
        }
        return roundedSprite;
    }

    private static Sprite GetCircleSprite()
    {
        if (circleSprite == null)
        {
            circleSprite = CreateRoundedSprite(64, 31f, false);
        }
        return circleSprite;
    }

    private static Sprite GetResourceSprite(string path)
    {
        if (ResourceSprites.TryGetValue(path, out Sprite cached) && cached != null)
        {
            return cached;
        }

        Texture2D texture = Resources.Load<Texture2D>(path);
        if (texture == null)
        {
            return null;
        }

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f);
        sprite.name = path.Replace('/', '_');
        ResourceSprites[path] = sprite;
        return sprite;
    }

    private static Sprite GetResourceSlicedSprite(string path)
    {
        string cacheKey = path + "#PauseButton9Slice";
        if (ResourceSprites.TryGetValue(cacheKey, out Sprite cached) && cached != null)
        {
            return cached;
        }

        // These sprites carry their measured borders and pixel density in the
        // importer. Recreating them from Texture2D would discard those settings
        // and reapply crop coordinates belonging to the previous artwork.
        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
        {
            return null;
        }

        ResourceSprites[cacheKey] = sprite;
        return sprite;
    }

    private static Sprite GetPatternSprite()
    {
        if (patternSprite != null)
        {
            return patternSprite;
        }

        const int size = 96;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "BalloonDogFigmaPattern";
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;
        Color32 clear = new Color32(255, 255, 255, 0);
        Color32 mark = new Color32(52, 8, 139, 150);
        Color32[] pixels = new Color32[size * size];

        for (int index = 0; index < pixels.Length; index++)
        {
            pixels[index] = clear;
        }

        PaintCircle(pixels, size, 48, 50, 12, mark);
        PaintCircle(pixels, size, 33, 34, 7, mark);
        PaintCircle(pixels, size, 48, 29, 7, mark);
        PaintCircle(pixels, size, 63, 34, 7, mark);
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        patternSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f);
        patternSprite.name = texture.name;
        return patternSprite;
    }

    private static void PaintCircle(
        Color32[] pixels,
        int textureSize,
        int centerX,
        int centerY,
        int radius,
        Color32 color)
    {
        int radiusSquared = radius * radius;
        for (int y = Mathf.Max(0, centerY - radius); y < Mathf.Min(textureSize, centerY + radius + 1); y++)
        {
            for (int x = Mathf.Max(0, centerX - radius); x < Mathf.Min(textureSize, centerX + radius + 1); x++)
            {
                int deltaX = x - centerX;
                int deltaY = y - centerY;
                if (deltaX * deltaX + deltaY * deltaY <= radiusSquared)
                {
                    pixels[y * textureSize + x] = color;
                }
            }
        }
    }

    private static Sprite CreateRoundedSprite(int size, float radius, bool sliced)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = sliced ? "ModernUiRounded" : "ModernUiCircle";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;

        Color32[] pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        float inner = half - radius;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x - half) - inner, 0f);
                float dy = Mathf.Max(Mathf.Abs(y - half) - inner, 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                byte alpha = (byte)Mathf.RoundToInt(
                    Mathf.Clamp01(radius + 0.5f - distance) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        Vector4 border = sliced
            ? new Vector4(20f, 20f, 20f, 20f)
            : Vector4.zero;
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            border);
        sprite.name = texture.name;
        return sprite;
    }

    private static GameObject FindNamedSceneObject(string objectName)
    {
        foreach (Transform candidate in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (candidate != null && candidate.name == objectName &&
                candidate.gameObject.scene.IsValid())
            {
                return candidate.gameObject;
            }
        }

        return null;
    }

    private void OnDestroy()
    {
        RestoreCurrencyRunState();
        if (pauseScreen != null && pauseScreen.activeSelf)
        {
            menuController?.SetGameplayPaused(false);
            GameAudioController.SetPaused(false);
            Time.timeScale = 1f;
        }

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (economySubscribed)
        {
            BalloonDogEconomy.Changed -= RefreshPersistentViews;
            economySubscribed = false;
        }
        if (gameManager != null)
        {
            gameManager.GameEnded -= HandleGameEnded;
        }
    }
}

/// <summary>Anchors its RectTransform to the device's current safe area.</summary>
public sealed class BalloonDogSafeArea : MonoBehaviour
{
    private RectTransform rectTransform;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;

    private void Awake()
    {
        rectTransform = transform as RectTransform;
        Apply();
    }

    private void Update()
    {
        Rect safeArea = Screen.safeArea;
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        if (safeArea != lastSafeArea || screenSize != lastScreenSize)
        {
            Apply();
        }
    }

    private void Apply()
    {
        if (rectTransform == null || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        Rect safeArea = Screen.safeArea;
        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;
        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        lastSafeArea = safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
    }
}

/// <summary>Marker used to refresh coin labels created in screen headers.</summary>
public sealed class BalloonDogCoinLabel : MonoBehaviour
{
}

/// <summary>Marker for persistent gem balances in screen headers.</summary>
public sealed class BalloonDogGemLabel : MonoBehaviour
{
}

// Only the visible shop listens for credits. The wallet itself commits immediately.
public sealed class BalloonDogPackWallet : MonoBehaviour
{
    private const float Flight = .36f, Interval = .075f;
    private readonly RectTransform[] drops = new RectTransform[10];
    private TMP_Text label;
    private TMP_Text otherLabel;
    private RectTransform layout, icon;
    private bool gems, playing;
    private int displayed, start, target;
    private float elapsed;
    private Vector2 origin, launch;

    private int Balance => gems ? BalloonDogEconomy.Gems : BalloonDogEconomy.Coins;

    public void Configure(TMP_Text text, bool isGems, RectTransform shopLayout, TMP_Text otherBalance)
    {
        otherLabel = otherBalance;
        label = text;
        gems = isGems;
        layout = shopLayout;
        icon = (RectTransform)label.transform.parent.Find("ThemePillIcon");
        Sprite sprite = icon.GetComponent<Image>().sprite;
        for (int i = 0; i < drops.Length; i++)
        {
            var image = new GameObject("WalletDrop", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(transform, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            drops[i] = image.rectTransform;
            drops[i].sizeDelta = Vector2.one * 68f;
            image.gameObject.SetActive(false);
        }
        ResetBalance();
    }

    public void SetOrigin(Vector2 point) => origin = point;

    private void OnEnable()
    {
        if (label != null) ResetBalance();
        BalloonDogEconomy.Changed += OnBalanceChanged;
    }

    private void OnDisable()
    {
        BalloonDogEconomy.Changed -= OnBalanceChanged;
        if (label != null) ResetBalance();
    }

    private void RefreshOtherBalance()
    {
        otherLabel.text = (gems ? BalloonDogEconomy.Coins : BalloonDogEconomy.Gems).ToString("N0");
    }

    private void ResetBalance()
    {
        RefreshOtherBalance();
        playing = false;
        target = displayed = Balance;
        label.text = displayed.ToString("N0");
        icon.localScale = Vector3.one;
        foreach (var drop in drops) drop.gameObject.SetActive(false);
    }

    private void OnBalanceChanged()
    {
        if (label == null) return;
        RefreshOtherBalance();
        int next = Balance;
        if (next == target) return;
        if (next < target) { ResetBalance(); return; }
        start = displayed;
        target = next;
        launch = origin;
        elapsed = 0f;
        playing = true;
    }

    private void Update()
    {
        if (!playing) return;
        elapsed += Time.unscaledDeltaTime;
        Vector2 from = transform.InverseTransformPoint(layout.TransformPoint(launch));
        Vector2 to = transform.InverseTransformPoint(icon.position);
        for (int i = 0; i < drops.Length; i++)
        {
            float t = (elapsed - i * Interval) / Flight;
            RectTransform drop = drops[i];
            bool visible = t >= 0f && t < 1f;
            if (drop.gameObject.activeSelf != visible) drop.gameObject.SetActive(visible);
            if (!visible) continue;
            float arc = 4f * t * (1f - t);
            drop.anchoredPosition = Vector2.Lerp(from, to, t * t) +
                new Vector2(65f + 38f * (i % 3), 80f) * arc;
            drop.localScale = Vector3.one * (.72f + .44f * arc);
        }

        float time = elapsed - Flight;
        if (time < 0f) return;
        int tail = Mathf.Min(8, target - start);
        int bulk = target - start - tail;
        float progress = Mathf.Clamp01(time / .68f);
        int next = start + (int)(bulk * (double)progress);
        if (progress >= 1f)
            next = target - tail + Mathf.Min(tail, (int)((time - .68f) / .032f));
        if (next != displayed)
        {
            displayed = next;
            label.text = displayed.ToString("N0");
        }
        icon.localScale = Vector3.one * (1f + .18f * (1f - Mathf.Repeat(time / Interval, 1f)));
        if (time >= .94f) ResetBalance();
    }
}

/// <summary>Fits the market controls below the wallet in the safe area.</summary>
[RequireComponent(typeof(RectTransform))]
public sealed class BalloonDogMarketFit : MonoBehaviour
{
    private void OnEnable() => Fit();

    private void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled) Fit();
    }

    private void Fit()
    {
        var body = (RectTransform)transform;
        if (body.parent is not RectTransform parent) return;
        Rect area = parent.rect;
        if (area.width <= 0f || area.height <= 0f) return;

        // Authored content spans Y = -1000 to +910. Keep it clear of the
        // wallet row and leave room for the bottom buttons on wide screens.
        const float header = 132f, bottom = 24f;
        float scale = Mathf.Clamp(Mathf.Min(area.width / 1100f,
            (area.height - header - bottom) / 1910f), .01f, 1f);
        body.localScale = new Vector3(scale, scale, 1f);
        float lower = bottom + 1000f * scale - area.height * .5f;
        float upper = area.height * .5f - header - 910f * scale;
        body.anchoredPosition = new Vector2(0f, Mathf.Clamp(0f, lower, upper));
    }
}

/// <summary>Fits the settings design inside the safe area on every aspect ratio.</summary>
public sealed class BalloonDogSettingsFit : MonoBehaviour
{
    private void OnEnable() => LateUpdate();

    private void LateUpdate()
    {
        RectTransform parent = transform.parent as RectTransform;
        if (parent == null) return;
        float scale = Mathf.Max(0.01f, Mathf.Min(parent.rect.width / 1080f, parent.rect.height / 1920f));
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}

