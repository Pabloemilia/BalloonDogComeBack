using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BalloonDogModernUI
{
    private const string StarterExpiryKey = "BalloonDog.StarterPack.ExpiresUtc";
    private const long StarterDuration = 7 * 24 * 60 * 60;
    private RectTransform starterEntry, starterRoot;
    private TMP_Text starterClock, starterDetailsClock, starterSkinName, starterPrompt, starterStatus;
    private BalloonDogCollectionStudio starterStudio;
    private BalloonDogSkinDefinition[] starterSkins;
    private Button starterPrevious, starterNext;
    private int starterIndex;
    private bool starterOpen;
    private long starterExpiry;

    private void BuildStarterPack()
    {
        starterOpen = false;
        starterEntry = BuildSideButton("MainStarterPackButton", true, ShowStarterPack, gift: true);
        starterEntry.anchoredPosition = leaderboardEntry.anchoredPosition + Vector2.down * 178;

        starterRoot = CreateRect("StarterPack", missionsWindow);
        Stretch(starterRoot);
        starterRoot.gameObject.SetActive(false);
        starterDetailsClock = RankText(starterRoot, "TimeLeft", 0, 436, 814, 76, 45);
        MissionSurface(starterRoot, "Legendary", new Vector2(0, 150), new Vector2(826, 414), 48,
            new Color(1f,.97f,.78f), new Color(1f,.78f,.29f));
        starterPrompt = RankText(starterRoot, "ChooseSkin", 0, 323, 780, 62, 46);
        var preview = CreateRect("SelectedSkin", starterRoot);
        SetRect(preview, new Vector2(0, 150), new Vector2(410, 235) * 1.2f);
        var picture = preview.gameObject.AddComponent<RawImage>();
        picture.raycastTarget = false;
        picture.color = Color.clear;
        starterStudio = starterRoot.gameObject.AddComponent<BalloonDogCollectionStudio>();
        starterStudio.PublicProfiles = true;
        starterStudio.Register(null, picture);
        starterPrevious = BuildStarterArrow(true);
        starterNext = BuildStarterArrow(false);
        starterSkinName = RankText(starterRoot, "SkinName", 0, -23, 770, 62, 45);

        BuildStarterReward(-280, "AdsOff", "NO ADS");
        BuildStarterReward(0, "Coins", "5 000");
        BuildStarterReward(280, "Gems", "50");
        var price = CreateButton(starterRoot, "StarterPrice", "$1.99", new Vector2(0, -445),
            new Vector2(518, 137), Cyan, Color.white, null, 68);
        price.interactable = false;
        starterStatus = RankText(starterRoot, "Availability", 0, -574, 800, 78, 36);
        starterEntry.gameObject.SetActive(false);
    }

    private RectTransform starterGift, starterSparkLeft, starterSparkRight;
    private static Sprite starterSparkSprite;
    private float starterMotionTime;

    private void BuildStarterBadge(RectTransform badge)
    {
        var gold = new Color(1f,.74f,.055f);
        var cream = new Color(1f,.99f,.73f);
        var amber = new Color(1f,.42f,.025f);
        MissionSurface(badge, "GoldRim", new Vector2(0, 2), Vector2.one * 142, 71, cream, amber);
        MissionSurface(badge, "Bevel", new Vector2(0, 2), Vector2.one * 133, 66.5f, gold, cream);
        MissionSurface(badge, "Jewel", new Vector2(0, 2), Vector2.one * 122, 61,
            new Color(.32f,.07f,.72f), new Color(1f,.17f,.51f));

        var gift = CreateResourceImage(badge, "Gift", "MenuRefresh/StarterPack",
            new Vector2(0, 9), Vector2.one * 127);
        starterGift = gift.rectTransform;
        AddGraphicShadow(gift, new Color(.17f,.01f,.38f,.48f), new Vector2(0, -5));
        starterSparkLeft = BuildStarterSpark(badge, -60, 42, 36);
        starterSparkRight = BuildStarterSpark(badge, 61, 22, 29);

        // Keep the clock steady while the gift moves. Its full width is tappable.
        Vector2 clockPos = new Vector2(0, -91);
        var border = MissionSurface(badge, "ClockRim", clockPos, new Vector2(184, 51), 25.5f, cream, gold);
        border.raycastTarget = true;
        MissionSurface(badge, "ClockBackground", clockPos, new Vector2(177, 44), 22,
            new Color(.29f,.10f,.53f), new Color(.12f,.04f,.32f));
        starterClock = RankText(badge, "Countdown", 0, -91, 168, 42, 27);
        starterClock.color = Color.white;
        starterClock.textPreprocessor = null;
        starterMotionTime = 0;
    }

    private static RectTransform BuildStarterSpark(RectTransform badge, float x, float y, float size)
    {
        if (starterSparkSprite == null)
        {
            const int side = 64;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, true)
            {
                name = "StarterGlint", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[side * side];
            for (int j = 0; j < side; j++)
            for (int i = 0; i < side; i++)
            {
                float u = Mathf.Abs((i + .5f) / side * 2 - 1);
                float v = Mathf.Abs((j + .5f) / side * 2 - 1);
                float d = u + v + 4 * u * v;
                var tint = Color.Lerp(Color.white, new Color(1f,.79f,.13f), (d - .55f) * 3);
                tint.a = Mathf.Clamp01((1 - d) * 8);
                pixels[j * side + i] = tint;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            starterSparkSprite = Sprite.Create(texture, new Rect(0, 0, side, side), Vector2.one * .5f);
            starterSparkSprite.hideFlags = HideFlags.HideAndDontSave;
        }
        var spark = CreateImage(badge, "Glint", new Vector2(x, y), new Vector2(size, size * 1.2f), Color.white, false);
        spark.type = Image.Type.Simple;
        spark.sprite = starterSparkSprite;
        return spark.rectTransform;
    }

    private void AnimateStarterBadge()
    {
        if (!Application.isPlaying || !starterEntry || !starterEntry.gameObject.activeInHierarchy ||
            missionsPopup.activeSelf) return;
        // One short hop and two staggered glints, then a long quiet interval.
        float last = starterMotionTime;
        starterMotionTime = (last + Time.unscaledDeltaTime) % 4.8f;
        if (last > 1.65f && starterMotionTime > 1.65f) return;
        float t = Mathf.Clamp01((starterMotionTime - .24f) / .78f);
        float lift = 4 * t * (1 - t);
        starterGift.anchoredPosition = new Vector2(0, 9 + 9 * lift);
        starterGift.localRotation = Quaternion.Euler(0, 0, -5 + 10 * lift * Mathf.Sin(t * 4 * Mathf.PI));
        starterGift.localScale = Vector3.one * (1 + .065f * lift);
        Twinkle(starterSparkLeft, starterMotionTime - .1f);
        Twinkle(starterSparkRight, starterMotionTime - .76f);
    }

    private static void Twinkle(RectTransform spark, float elapsed)
    {
        float phase = Mathf.Clamp01(elapsed / .83f);
        float flash = Mathf.Sin(phase * Mathf.PI);
        spark.localScale = Vector3.one * (.65f + .66f * flash);
        spark.localRotation = Quaternion.Euler(0, 0, 35 * flash);
    }

    private static Sprite starterArrowSprite;

    private Button BuildStarterArrow(bool previous)
    {
        int direction = previous ? -1 : 1;
        var button = CreateTransparentButton(starterRoot, previous ? "Previous" : "Next",
            new Vector2(direction * 319, 150), new Vector2(157, 104), () => CycleStarterSkin(direction));
        var rect = CreateRect("Arrow", button.transform);
        SetRect(rect, Vector2.zero, new Vector2(157, 104) * .75f);
        rect.localScale = new Vector3(direction, 1, 1);
        var art = rect.gameObject.AddComponent<Image>();
        art.raycastTarget = false;
        art.sprite = GetStarterArrowSprite();
        button.targetGraphic = art;
        var colors = button.colors;
        colors.highlightedColor = colors.selectedColor = Color.white;
        colors.pressedColor = new Color(.87f, .76f, 1f);
        colors.fadeDuration = .065f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    // Bake one mirrored pair from a single antialiased capsule. Mipmaps keep
    // both the silhouette and the chevron smooth as the popup scales.
    private static Sprite GetStarterArrowSprite()
    {
        if (starterArrowSprite != null) return starterArrowSprite;
        const int width = 384, height = 256;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            name = "StarterArrow", wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave
        };
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            pixels[y * width + x] = StarterArrowPixel((x + .5f) / 4 - 48, (y + .5f) / 4 - 32);
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        starterArrowSprite = Sprite.Create(texture, new Rect(0, 0, width, height),
            new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
        starterArrowSprite.hideFlags = HideFlags.HideAndDontSave;
        return starterArrowSprite;
    }

    private static Color StarterArrowPixel(float x, float y)
    {
        float Edge(float d) => Mathf.Clamp01(.5f - d * 3f);
        float dx = Mathf.Max(0, Mathf.Abs(x) - 16);
        float outer = Mathf.Sqrt(dx * dx + y * y) - 31;
        if (outer > 1) return new Color(.23f,.06f,.56f,0);
        float h = y - 2.5f;
        float face = Mathf.Sqrt(dx * dx + h * h) - 27;
        float light = Mathf.Clamp01((h + 24) / 50);

        // Dark plum base, with a violet reflection along the lower lip.
        Color plum = new Color(.22f,.055f,.55f);
        Color color = Color.Lerp(plum, new Color(.48f,.18f,.92f),
            Mathf.Clamp01(-outer / 2) * Mathf.Clamp01((outer + 7) / 4));
        Color top = Color.Lerp(new Color(.32f,.09f,.87f), new Color(.78f,.39f,1f), light);
        float rim = Mathf.Clamp01((face + 7) / 7);
        top = Color.Lerp(top, new Color(.26f,.05f,.76f), rim * (1 - light));
        top = Color.Lerp(top, new Color(.99f,.81f,1f), rim * rim * light);

        // Curved, soft reflection across the dome and a small catchlight.
        float sheen = Mathf.Clamp01((h - 4 + x*x * .005f) / 5);
        top = Color.Lerp(top, Color.white, sheen * .22f * Mathf.Clamp01(-face / 5));
        float glint = Mathf.Clamp01(1 - Mathf.Abs(face + 5) / 2.3f)
                    * Mathf.Clamp01(1 - Mathf.Abs(x + 26) / 15) * Mathf.Clamp01(h / 10);
        top = Color.Lerp(top, Color.white, glint * 1.5f);
        color = Color.Lerp(color, top, Edge(face));

        // A raised white chevron with a short cast shadow.
        float Chevron(float py)
        {
            float u = x - 7, v = Mathf.Abs(py);
            float t = Mathf.Clamp01((-11 * u + 12 * v) / 265);
            float ax = u + 11 * t, ay = v - 12 * t;
            return Mathf.Sqrt(ax * ax + ay * ay) - 4.4f;
        }
        color = Color.Lerp(color, plum, .64f * Mathf.Clamp01((3 - Chevron(h + 2)) / 5));
        color = Color.Lerp(color, new Color(.84f,.79f,1f), Edge(Chevron(h + 1.3f)));
        color = Color.Lerp(color, Color.white, Edge(Chevron(h)));
        color.a = Edge(outer);
        return color;
    }

    private void BuildStarterReward(float x, string icon, string value)
    {
        var tile = MissionSurface(starterRoot, icon, new Vector2(x, -217), new Vector2(264, 257), 36,
            Color.white, new Color(.79f,.94f,1f));
        CreateResourceImage(tile.transform, "Reward", "MarketUI/Extras/Icon_" + icon,
            new Vector2(0, 30), Vector2.one * 168);
        RankText(tile.transform, "Amount", 0, -79, 240, 72, 47).text = value;
    }

    private void UpdateStarterClock()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (starterExpiry == 0)
        {
            if (!Application.isPlaying || !mainScreen.activeInHierarchy) return;
            if (!long.TryParse(PlayerPrefs.GetString(StarterExpiryKey), NumberStyles.None,
                CultureInfo.InvariantCulture, out starterExpiry) || starterExpiry <= 0)
            {
                starterExpiry = now + StarterDuration;
                PlayerPrefs.SetString(StarterExpiryKey, starterExpiry.ToString(CultureInfo.InvariantCulture));
                BalloonDogOnline.Save();
            }
        }
        if (now >= starterExpiry)
        {
            starterEntry.gameObject.SetActive(false);
            if (starterOpen && missionsPopup.activeSelf) HideMissionsImmediately();
            return;
        }
        if (!starterEntry.gameObject.activeSelf) starterEntry.gameObject.SetActive(true);
        var time = TimeSpan.FromSeconds(Math.Min(StarterDuration, starterExpiry - now));
        string clock = $"{time.Days}{Lb("d","g","d","T", "д.")} {time.Hours:00}:{time.Minutes:00}:{time.Seconds:00}";
        starterClock.text = clock;
        starterDetailsClock.text = Lb("Time left", "Kalan süre", "Tiempo restante", "Verbleibende Zeit", "Осталось") + "  " + clock;
    }

    private void ShowStarterPack()
    {
        UpdateStarterClock();
        if (starterEntry.gameObject.activeSelf) OpenSidePopup(false, true);
    }

    private void ConfigureStarterPack(bool show)
    {
        dailyTab.gameObject.SetActive(!show);
        normalTab.gameObject.SetActive(!show);
        missionsTimer.gameObject.SetActive(!show);
        starterRoot.gameObject.SetActive(show);
        if (!show) return;

        missionsScroll.gameObject.SetActive(false);
        missionsWindow.Find("Heading").GetComponent<TMP_Text>().text =
            Lb("STARTER PACK", "BAŞLANGIÇ PAKETİ", "PACK INICIAL", "STARTERPAKET", "СТАРТОВЫЙ НАБОР");
        starterStatus.text = Lb("Coming soon", "Yakında satışta", "Próximamente", "Demnächst erhältlich", "Скоро в продаже");
        starterPrompt.text = Lb("Choose 1 legendary skin", "1 efsanevi kostüm seç",
            "Elige 1 aspecto legendario", "Wähle 1 legendären Skin", "Выбери 1 легендарный скин");
        starterSkins = Array.FindAll(BalloonDogEconomy.CollectionSkins,
            skin => skin.Rarity == BalloonDogSkinRarity.Legendary);
        starterIndex = Mathf.Max(0, Array.FindIndex(starterSkins, skin => !BalloonDogEconomy.IsOwned(skin.Id)));
        starterPrevious.gameObject.SetActive(starterSkins.Length > 1);
        starterNext.gameObject.SetActive(starterSkins.Length > 1);
        CycleStarterSkin(0);
    }

    private void CycleStarterSkin(int direction)
    {
        if (starterSkins.Length == 0) return;
        starterIndex = (starterIndex + direction + starterSkins.Length) % starterSkins.Length;
        var skin = starterSkins[starterIndex];
        starterStudio.SetProfile(0, skin.Id);
        starterSkinName.text = BalloonDogLanguage.Translate(skin.DisplayName) + (BalloonDogEconomy.IsOwned(skin.Id)
            ? Lb(" (Owned)", " (Sende var)", " (En propiedad)", " (Im Besitz)", " (Есть)") : "");
    }
}
