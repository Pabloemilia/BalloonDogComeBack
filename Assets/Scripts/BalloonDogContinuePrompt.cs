using System;
using System.Collections.Concurrent;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Frozen-run continue offer. A real rewarded-ad provider must report success.</summary>
public sealed class BalloonDogContinuePrompt : MonoBehaviour
{
    public const float OfferSeconds = 4f;
    // Assign from the ad integration. Report true only after the SDK earns the reward.
    // Report false on cancellation, no fill or error. Never grant on ad close alone.
    public static Action<Action<bool>> ShowRewardedAd;
    public static bool HasRewardedAdProvider => ShowRewardedAd != null;

    private readonly ConcurrentQueue<Action> callbacks = new ConcurrentQueue<Action>();
    private GameManager manager;
    private GameObject overlay;
    private Image timerFill;
    private TMP_Text hint;
    private Button watch;
    private bool activeOffer;
    private bool waitingForAd;
    private float remaining;
    private float adWait;
    private int generation;
    private static Sprite rounded;
    private Sprite originalPanelSprite;
    private Sprite timerSprite;
    private Material panelPressMaterial;

    public float RemainingSeconds => remaining;
    public bool WaitingForAd => waitingForAd;

    public void Show(GameManager owner)
    {
        Close();
        manager = owner;
        activeOffer = true;
        remaining = OfferSeconds;
        Build();
        UpdateTimer();
    }

    private void Update() { if (BalloonDogOnline.Ready) Advance(Time.unscaledDeltaTime); }

    // Kept separate so the frozen-time countdown can be tested deterministically.
    public void Advance(float unscaledSeconds)
    {
        if (!activeOffer) return;
        // Time passes before processing input/callbacks, so an expired offer cannot be resurrected.
        if (!waitingForAd)
        {
            remaining = Mathf.Max(0f, remaining - Mathf.Max(0f, unscaledSeconds));
            UpdateTimer();
            if (remaining <= 0f) { manager.ExpireContinueOffer(); return; }
        }
        else
        {
            adWait += Mathf.Max(0f, unscaledSeconds);
            if (adWait >= 120f)
            {
                waitingForAd = false;
                generation++;
                watch.interactable = true;
                hint.text = "AD UNAVAILABLE — TRY AGAIN";
            }
        }
        while (callbacks.TryDequeue(out Action callback)) callback();
    }

    public void WatchAd()
    {
        if (!activeOffer || waitingForAd || remaining <= 0f) return;
        if (ShowRewardedAd == null)
        {
            hint.text = "AD NOT AVAILABLE";
            return; // Continue the existing timer; never fake a rewarded view.
        }
        waitingForAd = true;
        adWait = 0f;
        watch.interactable = false;
        hint.text = "LOADING AD...";
        int requestGeneration = ++generation;
        try
        {
            ShowRewardedAd(success => callbacks.Enqueue(() =>
            {
                if (!activeOffer || !waitingForAd || requestGeneration != generation) return;
                waitingForAd = false;
                generation++; // Ignore duplicate SDK callbacks.
                if (success) manager.CompleteRewardedContinue();
                else
                {
                    watch.interactable = true;
                    hint.text = "AD NOT COMPLETED";
                }
            }));
        }
        catch (Exception error)
        {
            waitingForAd = false;
            generation++;
            watch.interactable = true;
            hint.text = "AD NOT AVAILABLE";
            Debug.LogWarning("Rewarded continue failed: " + error.Message, this);
        }
    }

    public void Close()
    {
        activeOffer = false;
        waitingForAd = false;
        generation++;
        while (callbacks.TryDequeue(out Action ignored)) { }
        if (overlay != null)
        {
            overlay.SetActive(false);
            Destroy(overlay);
        }
        overlay = null;
        if (originalPanelSprite != null) Destroy(originalPanelSprite);
        originalPanelSprite = null;
        if (panelPressMaterial != null) Destroy(panelPressMaterial);
        panelPressMaterial = null;
        if (timerSprite != null)
        {
            Destroy(timerSprite.texture);
            Destroy(timerSprite);
        }
        timerSprite = null;
    }

    private void UpdateTimer()
    {
        if (timerFill != null) timerFill.rectTransform.anchorMax = new Vector2(remaining / OfferSeconds, 1f);
    }

    private void Build()
    {
        overlay = new GameObject("ContinueOfferCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        overlay.transform.SetParent(transform, false);
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        Image dim = Box("DimmedFrozenGame", overlay.transform, Vector2.zero, Vector2.zero, new Color(0.015f, 0.025f, 0.06f, 0.68f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        RectTransform safe = Rect("ContinueSafeArea", overlay.transform, Vector2.zero, Vector2.zero);
        Stretch(safe);
        safe.gameObject.AddComponent<BalloonDogSafeArea>();
        RectTransform layout = Rect("ContinueLayout", safe, Vector2.zero, new Vector2(1080f, 1920f));
        layout.gameObject.AddComponent<BalloonDogSettingsFit>();
        BalloonDogLanguage language = BalloonDogLanguage.Instance;
        Sprite artwork = language.LoadArtwork("Continue");
        bool useOriginal = artwork == null;
        if (useOriginal)
        {
            artwork = CreateOriginalPanelSprite();
            if (artwork == null)
            {
                Debug.LogError("Missing ContinueUI/ContinuePanel artwork", this);
                manager.ExpireContinueOffer();
                return;
            }
        }

        // Bounds are measured from the top-left of the visible card.
        (Rect timer, Rect button) = useOriginal
            ? (new Rect(59, 39, 1318, 42), new Rect(200, 500, 1034, 200))
            : language.CurrentCode switch
            {
                "tr" => (new Rect(40, 38, 515, 28), new Rect(57, 308, 476, 125)),
                "es" => (new Rect(44, 38, 544, 35), new Rect(59, 303, 500, 136)),
                _ => (new Rect(38, 39, 515, 30), new Rect(41, 320, 506, 125))
            };
        Vector2 sourceSize = useOriginal ? new Vector2(1433, 865) : artwork.rect.size;
        Vector2 panelSize = useOriginal ? new Vector2(900, 600) : sourceSize * (900f / sourceSize.x);
        Vector2 scale = panelSize / sourceSize;
        Image panel = Box("ContinueCard", layout, Vector2.zero, panelSize, Color.white);
        panel.sprite = artwork;

        Vector2 timerSize = Vector2.Scale(useOriginal ? timer.size : timer.size - Vector2.one * 2f, scale);
        Image track = Box("CountdownTrack", panel.transform, ArtworkPosition(timer, sourceSize, scale),
            timerSize, useOriginal ? new Color(0f, .25f, .55f, 1f) : Color.white);
        track.sprite = RoundedSprite();
        track.type = Image.Type.Sliced;
        if (!useOriginal) track.pixelsPerUnitMultiplier = 32f / timerSize.y;
        track.gameObject.AddComponent<Mask>().showMaskGraphic = useOriginal;
        Texture2D gradient = new Texture2D(256, 1, TextureFormat.RGBA32, false);
        gradient.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < 256; x++)
            gradient.SetPixel(x, 0, Color.Lerp(new Color(0f, .91f, 1f), new Color(.87f, 1f, .30f), x / 255f));
        gradient.Apply(false, true);
        timerSprite = Sprite.Create(gradient, new UnityEngine.Rect(0, 0, 256, 1), new Vector2(.5f, .5f), 100f);
        timerFill = Box("CountdownFill", track.transform, Vector2.zero, Vector2.zero, Color.white);
        timerFill.sprite = timerSprite;
        Stretch(timerFill.rectTransform);
        timerFill.raycastTarget = false;

        // Tint only the painted ad button while preserving the panel around it.
        float radius = useOriginal ? 58f : button.height * .22f;
        Shader pressShader = Resources.Load<Shader>("ContinueUI/ContinuePress");
        if (pressShader != null && pressShader.isSupported)
        {
            panelPressMaterial = new Material(pressShader);
            Vector2 textureSize = useOriginal ? new Vector2(1536, 1024) : sourceSize;
            Vector2 shaderCenter = useOriginal ? button.center + new Vector2(52, 80) : button.center;
            panelPressMaterial.SetVector("_ArtworkSize", new Vector4(textureSize.x, textureSize.y, 0f, 0f));
            panelPressMaterial.SetVector("_ButtonFace", new Vector4(shaderCenter.x, shaderCenter.y, button.width, button.height));
            panelPressMaterial.SetFloat("_CornerRadius", radius);
            panel.material = panelPressMaterial;
        }
        RectTransform buttonRect = Rect("WatchAdButton", panel.transform,
            ArtworkPosition(button, sourceSize, scale), Vector2.Scale(button.size, scale));
        watch = buttonRect.gameObject.AddComponent<Button>();
        watch.targetGraphic = panel;
        watch.navigation = new Navigation { mode = Navigation.Mode.None };
        watch.onClick.AddListener(WatchAd);
        BalloonDogDirectPressButton input = buttonRect.gameObject.AddComponent<BalloonDogDirectPressButton>();
        input.Configure(watch, buttonRect, new Vector2(radius / button.width, radius / button.height), true);
        input.UsePanelPressMaterial(panelPressMaterial);

        // Transient ad status sits below the card.
        hint = Text(panel.transform, "ContinueHint", "", new Vector2(0f, useOriginal ? -340f : -panelSize.y * .5f - 36f),
            new Vector2(930f, 64f), 28f, Color.white);
        hint.outlineColor = new Color(.01f, .12f, .26f, 1f);
        hint.outlineWidth = .18f;
    }

    private Sprite CreateOriginalPanelSprite()
    {
        Texture2D texture = Resources.Load<Texture2D>("ContinueUI/ContinuePanel");
        if (texture == null) return null;
        float width = texture.width / 1536f;
        float height = texture.height / 1024f;
        originalPanelSprite = Sprite.Create(texture, new Rect(52 * width, 79 * height, 1433 * width, 865 * height),
            new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
        originalPanelSprite.name = "ContinuePanel";
        return originalPanelSprite;
    }

    private static Vector2 ArtworkPosition(Rect region, Vector2 sourceSize, Vector2 scale) =>
        Vector2.Scale(region.center - sourceSize * .5f, new Vector2(scale.x, -scale.y));

    private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        return rect;
    }
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    private static Image Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        Image image = Rect(name, parent, pos, size).gameObject.AddComponent<Image>();
        image.color = color; image.raycastTarget = false;
        return image;
    }
    private static TMP_Text Text(Transform parent, string name, string value, Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        TextMeshProUGUI text = Rect(name, parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
        BalloonDogTitanFont.Apply(text);
        text.text = value; text.fontSize = fontSize; text.color = color;
        text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        text.enableAutoSizing = true; text.fontSizeMin = fontSize * 0.45f; text.fontSizeMax = fontSize;
        return text;
    }
    private static Sprite RoundedSprite()
    {
        if (rounded != null) return rounded;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Max(16f - x - .5f, x + .5f - 48f, 0f);
            float dy = Mathf.Max(16f - y - .5f, y + .5f - 48f, 0f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(16f - Mathf.Sqrt(dx * dx + dy * dy))));
        }
        tex.Apply(false, true);
        rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16,16,16,16));
        return rounded;
    }
    private void OnDestroy() { Close(); }
}
