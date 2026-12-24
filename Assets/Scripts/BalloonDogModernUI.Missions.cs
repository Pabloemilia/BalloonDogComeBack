using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BalloonDogModernUI
{
    private const float MissionWindowWidth = 940f;
    private const float MissionWindowHeight = 1340f;
    private const float MissionRowHeight = 236f;
    private const float MissionViewportHeight = 3f * MissionRowHeight;
    private GameObject missionsPopup;
    private RectTransform missionsWindow;
    private RectTransform missionsEntry;
    private GameObject missionRewardDot;
    private CanvasGroup missionsPanelGroup;
    private Image missionsScrim;
    private Image missionsBubble;
    private Coroutine missionsTransition;
    private float missionsReveal;
    private RectTransform missionsList;
    private TMP_Text missionsTimer;
    private TMP_Text missionsFooter;
    private Button dailyTab, normalTab;
    private static string WeeklyTabLabel => Lb("WEEKLY","HAFTALIK","SEMANAL","WOCHE", "ЗА НЕДЕЛЮ");
    private CanvasGroup missionsMenuGroup;
    private ScrollRect missionsScroll;
    private bool normalMissions;
    private bool resetMissionScroll;
    private string missionsDisplayedDay;
    private float missionsNextUpdate;
    private readonly List<GameObject> missionRows = new List<GameObject>();
    private static readonly Color MissionInk = new Color(.025f,.19f,.45f);
    private static Sprite missionRoundedSprite;

    private void BuildMissionsPopup()
    {
        BalloonDogMissions.EnsureDay();
        missionRows.Clear();
        missionsMenuGroup = mainScreen.GetComponent<CanvasGroup>();
        if (missionsMenuGroup == null) missionsMenuGroup = mainScreen.AddComponent<CanvasGroup>();
        BuildMissionsEntry();
        BuildSocialButton("Discord", 1, 72f, DiscordInviteUrl);
        BuildSocialButton("Instagram", 2, 70f, InstagramProfileUrl);
        leaderboardOpen = false;

        RectTransform overlay = CreateRect("MissionsPopup",safeRoot);
        Stretch(overlay);
        missionsPopup = overlay.gameObject;
        missionsScrim = overlay.gameObject.AddComponent<Image>();
        missionsBubble = MissionSurface(overlay,"RevealBubble",Vector2.zero,new Vector2(128f,128f),64f,
            new Color(.16f,.94f,1f),new Color(0f,.43f,.97f));
        Button outside = overlay.gameObject.AddComponent<Button>();
        outside.transition = Selectable.Transition.None;
        outside.navigation = new Navigation { mode = Navigation.Mode.None };
        outside.onClick.AddListener(CloseMissionsPopup);

        missionsWindow = CreateRect("MissionsWindow",overlay);
        SetRect(missionsWindow,Vector2.zero,new Vector2(MissionWindowWidth,MissionWindowHeight));
        missionsPanelGroup = missionsWindow.gameObject.AddComponent<CanvasGroup>();
        Image rim = missionsWindow.gameObject.AddComponent<Image>();
        RoundMissionImage(rim,66f);
        rim.color = new Color(.02f,.37f,.72f);
        AddGraphicShadow(rim,new Color(0f,.10f,.26f,.30f),new Vector2(0f,-12f));
        // Stop empty panel taps from bubbling up to the outside-close button.
        Button panelHit = missionsWindow.gameObject.AddComponent<Button>();
        panelHit.targetGraphic = rim;
        panelHit.transition = Selectable.Transition.None;
        panelHit.navigation = new Navigation { mode = Navigation.Mode.None };
        MissionSurface(missionsWindow,"CyanRim",Vector2.zero,new Vector2(932f,1332f),64f,
            new Color(.12f,1f,1f),new Color(0f,.61f,.98f));
        MissionSurface(missionsWindow,"WhiteRim",Vector2.zero,new Vector2(916f,1316f),56f,
            new Color(.91f,1f,1f),new Color(.44f,.91f,1f));
        MissionSurface(missionsWindow,"HeaderBase",Vector2.zero,new Vector2(906f,1306f),52f,
            new Color(0f,.81f,1f),new Color(0f,.52f,.98f));
        MissionSurface(missionsWindow,"Header",new Vector2(0f,574f),new Vector2(906f,154f),52f,
            new Color(.02f,.90f,1f),new Color(0f,.55f,1f));
        Image body = MissionSurface(missionsWindow,"Inner",new Vector2(0f,-65.5f),new Vector2(906f,1171f),42f,
            new Color(.92f,1f,1f),new Color(.86f,.97f,1f));
        body.raycastTarget = true;
        Image shine = MissionSurface(missionsWindow,"CornerShine",new Vector2(-393f,622f),new Vector2(47f,12f),6f,
            Color.white,new Color(1f,1f,1f,.8f));
        shine.rectTransform.localEulerAngles = new Vector3(0f,0f,32f);
        TMP_Text heading = CreateText(missionsWindow,"Heading","MISSIONS",new Vector2(-12f,581f),new Vector2(680f,116f),84f,
            Color.white,FontStyles.Normal,TextAlignmentOptions.Center);
        AddTextShadow(heading,new Color(0f,.36f,.68f,.35f),new Vector2(0f,-3f));
        BuildMissionClose();
        dailyTab = CreateButton(missionsWindow,"DailyTab","DAILY",new Vector2(-211f,445f),new Vector2(402f,114f),Cyan,Color.white,()=>SelectPopupTab(false),48f);
        normalTab = CreateButton(missionsWindow,"NormalTab",WeeklyTabLabel,new Vector2(211f,445f),new Vector2(402f,114f),Cyan,Color.white,()=>SelectPopupTab(true),48f);
        missionsTimer = CreateText(missionsWindow,"ResetTimer","",new Vector2(0f,337f),new Vector2(840f,56f),37f,
            new Color(.28f,.45f,.65f),FontStyles.Normal,TextAlignmentOptions.Center);

        RectTransform viewport = CreateRect("MissionViewport",missionsWindow);
        SetRect(viewport,new Vector2(0f,-72f),new Vector2(850f,MissionViewportHeight));
        Image hit = viewport.gameObject.AddComponent<Image>();
        hit.color = new Color(1f,1f,1f,.001f);
        viewport.gameObject.AddComponent<RectMask2D>();
        missionsList = CreateRect("MissionList",viewport);
        missionsList.anchorMin = new Vector2(0f,1f);
        missionsList.anchorMax = Vector2.one;
        missionsList.pivot = new Vector2(.5f,1f);
        missionsList.sizeDelta = new Vector2(0f,MissionViewportHeight);
        // Changing anchors alone preserves the old local position. Always pin the content's top explicitly.
        missionsList.anchoredPosition = Vector2.zero;
        missionsScroll = viewport.gameObject.AddComponent<ScrollRect>();
        missionsScroll.viewport = viewport;
        missionsScroll.content = missionsList;
        missionsScroll.horizontal = false;
        missionsScroll.vertical = false;
        missionsScroll.movementType = ScrollRect.MovementType.Clamped;
        missionsScroll.scrollSensitivity = 45f;
        missionsFooter = CreateText(missionsWindow,"PermanentHint",string.Empty,
            new Vector2(0f,-550f),new Vector2(860f,130f),36f,MissionInk,FontStyles.Normal,TextAlignmentOptions.Center);
        BuildLeaderboard();
        BuildStarterPack();
        missionsPopup.SetActive(false);
    }

    private void BuildMissionClose()
    {
        Button close = CreateButton(missionsWindow,"MissionsClose","X",new Vector2(389f,582f),new Vector2(104f,104f),Cyan,Color.white,CloseMissionsPopup,53f);
        Image image = close.GetComponent<Image>();
        RoundMissionImage(image,52f);
        image.color = new Color(0f,.39f,.80f);
        MissionSurface(close.transform,"CloseRim",Vector2.zero,new Vector2(96f,96f),48f,new Color(.68f,1f,1f),new Color(0f,.63f,.98f)).transform.SetAsFirstSibling();
        MissionSurface(close.transform,"CloseFace",Vector2.zero,new Vector2(86f,86f),43f,new Color(.02f,.92f,1f),new Color(0f,.52f,1f)).transform.SetSiblingIndex(1);
        close.GetComponentInChildren<TMP_Text>().transform.SetAsLastSibling();
    }

    private void BuildMissionsEntry()
    {
        missionsEntry = BuildSideButton("MainMissionsButton",false,ShowMissionsPopup);
        leaderboardEntry = BuildSideButton("MainLeaderboardButton",true,ShowLeaderboard);
        CreateResourceImage(leaderboardEntry,"Trophy","MenuRefresh/leaderboard",new Vector2(0f,5f),new Vector2(91f,91f));
        // A small checklist drawn with the same rounded shapes as the menu.
        MissionSurface(missionsEntry,"Clipboard",new Vector2(0f,-2f),new Vector2(47f,57f),10f,
            Color.white,new Color(.80f,.97f,1f));
        MissionSurface(missionsEntry,"Clip",new Vector2(0f,24f),new Vector2(26f,11f),5f,
            new Color(.93f,1f,1f),new Color(.36f,.78f,1f));
        for (int row = 0; row < 3; row++)
        {
            float y = 10f - row * 13f;
            MissionSurface(missionsEntry,"TaskDot",new Vector2(-12f,y),new Vector2(6f,6f),3f,
                new Color(.03f,.64f,.96f),new Color(.03f,.50f,.85f));
            MissionSurface(missionsEntry,"TaskLine",new Vector2(6f,y),new Vector2(19f,5f),2.5f,
                new Color(.12f,.70f,.99f),new Color(.03f,.51f,.92f));
        }
        var dotBorder = CreateImage(missionsEntry, "MissionRewardAvailable",
            new Vector2(44f, -44f), new Vector2(37f, 37f), Color.white, true);
        AddGraphicShadow(dotBorder, new Color(0f, .21f, .31f, .55f), new Vector2(0f, -3f));
        CreateImage(dotBorder.transform, "GreenDot", Vector2.zero, new Vector2(27f, 27f),
            new Color(.16f, .89f, .36f), true);
        missionRewardDot = dotBorder.gameObject;
        RefreshMissionRewardDot();
    }

    // Leave destinations empty until the game's own links are available.
    private const string DiscordInviteUrl = "";
    private const string InstagramProfileUrl = "https://www.instagram.com/littleleapgames/";

    private void BuildSocialButton(string platform, int row, float iconSize, string url)
    {
        var entry = BuildSideButton("Main" + platform + "Button", false, null);
        entry.anchoredPosition = missionsEntry.anchoredPosition + Vector2.down * (178f * row);
        bool discord = platform == "Discord";
        Color face = discord ? new Color32(88, 101, 242, 255) : Color.white;
        entry.Find("Face").GetComponent<UiVerticalGradient>().Configure(face, face);
        entry.Find("Rim").GetComponent<UiVerticalGradient>().Configure(
            discord ? new Color32(198, 203, 255, 255) : new Color32(255, 192, 87, 255),
            discord ? new Color32(65, 72, 205, 255) : new Color32(213, 34, 140, 255));
        entry.GetComponent<Image>().color = discord ? new Color32(42, 49, 147, 255) : new Color32(134, 37, 157, 255);
        CreateResourceImage(entry, platform + "Logo", discord ? "MenuRefresh/DiscordWhite" : "MenuRefresh/InstagramGradient",
            new Vector2(0f, 2f), Vector2.one * iconSize);
        var label = CreatePauseText(entry, "PlatformName", platform, new Vector2(0f, -83f),
            new Vector2(158f, 34f), 24f, Color.white, TextAlignmentOptions.Center);
        AddTextShadow(label, new Color(.02f,.18f,.47f,.85f), new Vector2(0f,-3f));

        var button = entry.GetComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        bool linked = Uri.TryCreate(url, UriKind.Absolute, out var target) && target.Scheme == Uri.UriSchemeHttps;
        button.interactable = linked;
        entry.GetComponent<MenuPressScale>().enabled = linked;
        if (linked) button.onClick.AddListener(() => Application.OpenURL(target.AbsoluteUri));
    }

    private RectTransform BuildSideButton(string buttonName, bool left, UnityEngine.Events.UnityAction open, bool gift = false)
    {
        var entryRect = CreateRect(buttonName,mainScreen.transform);
        SetRect(entryRect,Vector2.zero,new Vector2(128f,128f));
        entryRect.anchorMin = entryRect.anchorMax = new Vector2(left ? 0f : 1f,1f);
        entryRect.anchoredPosition = new Vector2(left ? 96f : -96f,-790f);
        Image baseImage = entryRect.gameObject.AddComponent<Image>();
        baseImage.sprite = GetCircleSprite();
        baseImage.color = new Color(.02f,.34f,.72f);
        AddGraphicShadow(baseImage,new Color(0f,.15f,.40f,.35f),new Vector2(0f,-7f));
        Button entry = entryRect.gameObject.AddComponent<Button>();
        entry.targetGraphic = baseImage;
        entry.transition = Selectable.Transition.None;
        if (open != null) entry.onClick.AddListener(open);
        entry.gameObject.AddComponent<MenuPressScale>();
        if (gift)
        {
            baseImage.color = new Color(.34f,.085f,.51f);
            entryRect.sizeDelta = Vector2.one * 148;
            BuildStarterBadge(entryRect);
            return entryRect;
        }
        MissionSurface(entryRect,"Rim",new Vector2(0f,2f),new Vector2(120f,120f),60f,
            new Color(.70f,1f,1f),new Color(.05f,.68f,.99f));
        MissionSurface(entryRect,"Face",new Vector2(0f,2f),new Vector2(108f,108f),54f,
            new Color(.12f,.86f,1f),new Color(.02f,.40f,.95f));
        return entryRect;
    }

    private void ShowMissionsPopup()
    {
        BalloonDogMissions.EnsureDay();
        OpenSidePopup(false);
    }

    private void OpenSidePopup(bool leaderboard, bool starter = false)
    {
        starterOpen = starter;
        leaderboardOpen = leaderboard;
        missionsPopup.transform.SetAsLastSibling();
        missionsPopup.SetActive(true);
        missionsMenuGroup.interactable = false;
        ConfigurePopup(leaderboard);
        ConfigureStarterPack(starter);
        int rewardRow = -1;
        if (!starter && !leaderboard) TryFindClaimableReward(out rewardRow);
        if (!starter) SelectPopupTab(rewardRow >= 0);
        if (rewardRow >= 0)
        {
            float maxOffset = Mathf.Max(0f, missionsList.sizeDelta.y - MissionViewportHeight);
            missionsList.anchoredPosition = Vector2.up * Mathf.Min(rewardRow * MissionRowHeight, maxOffset);
        }
        if (Application.isPlaying) BeginMissionsTransition(true);
        else
        {
            missionsReveal = 1f;
            FitMissionsWindow();
        }
    }

    private void CloseMissionsPopup()
    {
        if (missionsPopup == null || !missionsPopup.activeSelf) return;
        if (Application.isPlaying) BeginMissionsTransition(false);
        else HideMissionsImmediately();
    }

    private void HideMissionsImmediately()
    {
        if (missionsTransition != null) StopCoroutine(missionsTransition);
        missionsTransition = null;
        boardRequest++;
        missionsReveal = 0f;
        SetActive(missionsPopup,false);
        if (starterOpen)
        {
            starterOpen = false;
            ConfigureStarterPack(false);
        }
        if (missionsMenuGroup != null) missionsMenuGroup.interactable = true;
    }

    private void BeginMissionsTransition(bool open)
    {
        if (missionsTransition != null) StopCoroutine(missionsTransition);
        if (!open && missionsReveal <= 0f)
        {
            HideMissionsImmediately();
            return;
        }
        missionsPanelGroup.interactable = false;
        FitMissionsWindow();
        missionsTransition = StartCoroutine(AnimateMissions(open));
    }

    private IEnumerator AnimateMissions(bool open)
    {
        float target = open ? 1f : 0f;
        float duration = open ? .36f : .28f;
        while (missionsReveal != target)
        {
            yield return null;
            missionsReveal = Mathf.MoveTowards(missionsReveal,target,Time.unscaledDeltaTime/duration);
            FitMissionsWindow();
        }
        missionsTransition = null;
        if (open) missionsPanelGroup.interactable = true;
        else HideMissionsImmediately();
    }

    private void FitMissionsWindow()
    {
        float width = safeRoot.rect.width, height = safeRoot.rect.height;
        float scale = Mathf.Max(.1f,Mathf.Min(1f,Mathf.Min(width/1000f,height/1580f)));
        var overlay = (RectTransform)missionsPopup.transform;
        var originButton = starterOpen ? starterEntry : leaderboardOpen ? leaderboardEntry : missionsEntry;
        Vector3 buttonCenter = originButton.TransformPoint(originButton.rect.center);
        Vector2 origin = (Vector2)overlay.InverseTransformPoint(buttonCenter) - overlay.rect.center;
        float travel = Mathf.SmoothStep(0f,1f,missionsReveal);
        missionsWindow.anchoredPosition = Vector2.LerpUnclamped(origin,Vector2.zero,travel);
        missionsWindow.localScale = Vector3.one * Mathf.Lerp(.12f,scale,travel);
        missionsPanelGroup.alpha = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.12f,.57f,missionsReveal));
        missionsScrim.color = new Color(.015f,.08f,.22f,.60f*travel);
        missionsBubble.rectTransform.anchoredPosition = missionsWindow.anchoredPosition;
        missionsBubble.rectTransform.localScale = Vector3.one * (1f + travel * 2.4f);
        missionsBubble.canvasRenderer.SetAlpha(1f - Mathf.InverseLerp(.18f,.52f,missionsReveal));
    }
    private void SetMissionsTab(bool permanent)
    {
        normalMissions = permanent;
        missionsFooter.text = BalloonDogLanguage.Format("Stage 5 reward: {0} gems\nSwipe up for more missions",
            BalloonDogMissionProgress.MilestoneGemReward);
        resetMissionScroll = true;
        StyleMissionTab(dailyTab,!permanent);
        StyleMissionTab(normalTab,permanent);
        RebuildMissionRows();
    }
    private static void StyleMissionTab(Button button, bool selected)
    {
        Image image = button.GetComponent<Image>();
        Transform idle = button.transform.Find("IdleFace");
        if (idle == null)
        {
            Image face = MissionSurface(button.transform,"IdleFace",Vector2.zero,new Vector2(394f,106f),53f,
                new Color(.92f,1f,1f),new Color(.70f,.91f,.99f));
            idle = face.transform;
            idle.SetAsFirstSibling();
        }
        idle.gameObject.SetActive(!selected);
        if (selected) BalloonDogMenuArtwork.ApplyButtonBackground(image,false);
        else
        {
            RoundMissionImage(image,57f);
            image.color = new Color(.40f,.80f,.94f);
        }
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        label.color = selected ? Color.white : MissionInk;
        label.transform.SetAsLastSibling();
    }
    private void RefreshMissionsTimer()
    {
        if (normalMissions) { missionsTimer.text = "Permanent progress"; return; }
        DateTime day = DateTime.ParseExact(BalloonDogMissions.Progress.Day,"yyyy-MM-dd",CultureInfo.InvariantCulture);
        TimeSpan remaining = day.AddDays(1)-DateTime.UtcNow;
        missionsTimer.text = BalloonDogLanguage.Format("Resets in {0}",
            string.Format("{0:00}:{1:00}:{2:00}", Math.Max(0,(int)remaining.TotalHours), Math.Max(0,remaining.Minutes), Math.Max(0,remaining.Seconds)));
    }
    private static bool TryFindClaimableReward(out int permanentRow)
    {
        permanentRow = -1;
        var state = BalloonDogMissions.Progress;
        int scale = BalloonDogMissions.Scale;
        if (state.CanClaimBonus) return true;
        for (int slot = 0; slot < state.DailyClaimed.Length; slot++)
            if (state.CanClaimDaily(slot, scale)) return true;

        int owned = BalloonDogMissions.OwnedSkins;
        for (int id = 0; id < state.Stages.Length; id++)
        {
            if (!state.CanClaimNormal(id, owned, scale))
                continue;
            permanentRow = id;
            return true;
        }
        return false;
    }

    private void RefreshMissionRewardDot()
    {
        bool ready = TryFindClaimableReward(out _);
        if (missionRewardDot.activeSelf != ready)
            missionRewardDot.SetActive(ready);
    }

    private void UpdateMissionsPopup()
    {
        AnimateStarterBadge();
        if (missionsPopup == null || (!missionsPopup.activeSelf && !missionsEntry.gameObject.activeInHierarchy)
            || Time.unscaledTime < missionsNextUpdate) return;
        missionsNextUpdate = Time.unscaledTime+.5f;
        UpdateStarterClock();
        RefreshMissionRewardDot();
        if (!missionsPopup.activeSelf) return;
        if (starterOpen) { FitMissionsWindow(); return; }
        if (leaderboardOpen) { FitMissionsWindow(); UpdateBoardTimer(); return; }
        if (missionsDisplayedDay != BalloonDogMissions.Progress.Day)
        {
            resetMissionScroll = true;
            RebuildMissionRows();
        }
        FitMissionsWindow();
        RefreshMissionsTimer();
    }
    private static void DestroyMissionView(GameObject view)
    {
        if (Application.isPlaying) Destroy(view);
        else DestroyImmediate(view);
    }
    private void RebuildMissionRows()
    {
        float previousOffset = resetMissionScroll ? 0f : missionsList.anchoredPosition.y;
        missionsScroll.StopMovement();
        foreach (GameObject row in missionRows) { row.SetActive(false); DestroyMissionView(row); }
        missionRows.Clear();
        var state = BalloonDogMissions.Progress;
        missionsDisplayedDay = state.Day;
        int count = normalMissions ? 12 : 3;
        float height = normalMissions ? count*MissionRowHeight : MissionViewportHeight;
        missionsList.sizeDelta = new Vector2(0f,height);
        missionsScroll.vertical = normalMissions;
        for (int i=0;i<count;i++) BuildMissionRow(i,state);
        Transform previousBonus = missionsWindow.Find("DailyBonus");
        if (previousBonus != null)
        {
            // Destroy is deferred. A second tab refresh this frame must find the new bonus.
            previousBonus.gameObject.SetActive(false);
            previousBonus.SetParent(null, false);
            DestroyMissionView(previousBonus.gameObject);
        }
        missionsFooter.gameObject.SetActive(normalMissions);
        if (!normalMissions) BuildDailyBonus(state);
        // Claims preserve a permanent list's scroll position; switching tabs starts at the first row.
        missionsList.anchoredPosition = new Vector2(0f,Mathf.Clamp(previousOffset,0f,Mathf.Max(0f,height-MissionViewportHeight)));
        resetMissionScroll = false;
        RefreshMissionRewardDot();
        RefreshMissionsTimer();
        missionsNextUpdate = 0f;
    }
    private void BuildMissionRow(int id, BalloonDogMissionProgress state)
    {
        RectTransform row = CreateRect("Mission_"+id,missionsList);
        row.anchorMin = row.anchorMax = new Vector2(.5f,1f);
        row.pivot = new Vector2(.5f,1f);
        row.sizeDelta = new Vector2(850f,MissionRowHeight);
        row.anchoredPosition = new Vector2(0f,-id*MissionRowHeight);
        missionRows.Add(row.gameObject);
        bool permanent = normalMissions;
        int scale = BalloonDogMissions.Scale;
        int owned = BalloonDogMissions.OwnedSkins;
        bool done = permanent ? state.Finished(id) : state.DailyClaimed[id];
        bool ready = permanent ? state.CanClaimNormal(id,owned,scale) : state.CanClaimDaily(id,scale);
        string title = permanent ? state.NormalTitle(id,scale) : state.DailyTitle(id,scale);
        if (permanent) CreateText(row,"Stage",done ? "COMPLETED" : BalloonDogLanguage.Format("STAGE {0}", state.Stages[id] + 1),
            new Vector2(-127f,-20f),new Vector2(562f,36f),30f,new Color(.09f,.35f,.58f),FontStyles.Normal,TextAlignmentOptions.Left);
        TMP_Text label = CreateText(row,"Task",title,new Vector2(-127f,permanent ? -86f : -66f),
            new Vector2(562f,permanent ? 96f : 108f),44f,MissionInk,FontStyles.Normal,TextAlignmentOptions.Left);
        label.textWrappingMode = TMPro.TextWrappingModes.Normal;
        label.enableAutoSizing = true;
        label.fontSizeMin = 29f;
        label.fontSizeMax = 47f;
        double target = permanent ? state.NormalTarget(id,scale) : state.DailyTarget(id,scale);
        double value = permanent ? state.NormalValue(id,owned) : state.DailyValue(id);
        if (permanent && id == 4) { target /= 60d; value /= 60d; }
        MissionBar(row,new Vector2(-127f,-174f),new Vector2(562f,62f),Math.Min(1d,value/target),done ? "DONE" :
            Math.Floor(Math.Min(value,target)).ToString("N0")+" / "+target.ToString("N0"));
        int gems = permanent ? state.NormalGemReward(id) : 0;
        int coins = permanent ? state.NormalCoinReward(id,scale) : state.DailyReward(id,scale);
        if (!done) MissionReward(row,new Vector2(307f,-57f),gems > 0 ? gems : coins,gems > 0);
        if (ready)
            CreateButton(row,"Claim","CLAIM",new Vector2(307f,-155f),new Vector2(232f,96f),MenuGreen,Color.white,()=>
            {
                if (permanent) BalloonDogMissions.ClaimNormal(id); else BalloonDogMissions.ClaimDaily(id);
                RebuildMissionRows();
            },38f);
        else CreateText(row,"Status",done ? "CLAIMED" : "IN PROGRESS",new Vector2(307f,-157f),new Vector2(232f,76f),
            30f,new Color(.09f,.33f,.55f),FontStyles.Normal,TextAlignmentOptions.Center);
        CreateImage(row,"Divider",new Vector2(0f,-231f),new Vector2(840f,2f),new Color(.25f,.75f,.9f,.5f),false);
        // Rows pivot at their top. Children must use the same origin, rather than the row's centre.
        // Mixing those origins previously added half a row of blank space and clipped the final bar.
        foreach (Transform child in row)
        {
            RectTransform rect = child as RectTransform;
            if (rect == null) continue;
            Vector2 position = rect.anchoredPosition;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f,1f);
            rect.anchoredPosition = position;
        }
    }
    private void BuildDailyBonus(BalloonDogMissionProgress state)
    {
        RectTransform bonus = CreateRect("DailyBonus",missionsWindow);
        SetRect(bonus,new Vector2(0f,-550f),new Vector2(850f,176f));
        MissionSurface(bonus,"BonusWell",Vector2.zero,new Vector2(850f,176f),26f,
            new Color(.80f,.94f,1f),new Color(.84f,.97f,1f));
        CreateText(bonus,"Title","Complete all 3",new Vector2(-127f,40f),new Vector2(562f,66f),42f,
            MissionInk,FontStyles.Normal,TextAlignmentOptions.Left);
        int completed = state.CompletedDailies(BalloonDogMissions.Scale);
        MissionBar(bonus,new Vector2(-127f,-30f),new Vector2(562f,62f),completed/3d,completed+" / 3");
        MissionReward(bonus,new Vector2(307f,41f),60*BalloonDogMissions.Scale,false);
        Button claim = CreateButton(bonus,"ClaimBonus",state.BonusClaimed ? "CLAIMED" : state.CanClaimBonus ? "CLAIM" : "LOCKED",
            new Vector2(307f,-40f),new Vector2(232f,94f),MenuGreen,Color.white,()=>{ BalloonDogMissions.ClaimBonus(); RebuildMissionRows(); },36f);
        claim.interactable = state.CanClaimBonus;
        if (!claim.interactable)
        {
            Image face = claim.GetComponent<Image>();
            RoundMissionImage(face,47f);
            face.color = new Color(.47f,.64f,.76f);
            MissionSurface(claim.transform,"DisabledFace",Vector2.zero,new Vector2(222f,84f),42f,
                new Color(.83f,.92f,.97f),new Color(.56f,.71f,.82f)).transform.SetAsFirstSibling();
            ColorBlock colors = claim.colors;
            colors.disabledColor = Color.white;
            claim.colors = colors;
            claim.GetComponentInChildren<TMP_Text>().color = new Color(.96f,.99f,1f);
        }
    }
    private static void MissionReward(Transform parent, Vector2 position, int amount, bool gems)
    {
        Image icon = CreateResourceImage(parent,"RewardIcon",gems ? "MarketUI/Extras/Icon_Gems" : "MarketUI/Extras/Icon_Coins",
            position+new Vector2(-91f,0f),new Vector2(56f,56f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        TMP_Text value = CreateText(parent,"RewardValue",amount.ToString("N0"),
            position+new Vector2(27f,0f),new Vector2(178f,70f),46f,MissionInk,FontStyles.Normal,TextAlignmentOptions.Left);
        value.enableAutoSizing = true;
        value.fontSizeMin = 36f;
        value.fontSizeMax = 50f;
    }
    private static void MissionBar(Transform parent, Vector2 position, Vector2 size, double fraction, string value)
    {
        fraction = Math.Max(0d,Math.Min(1d,fraction));
        Image track = MissionSurface(parent,"ProgressTrack",position,size,size.y*.5f,
            new Color(.13f,.68f,.88f),new Color(.06f,.53f,.75f));
        MissionSurface(track.transform,"TrackWell",Vector2.zero,size-new Vector2(6f,6f),(size.y-6f)*.5f,
            new Color(.75f,.92f,.99f),new Color(.57f,.81f,.93f));
        float fillWidth = Mathf.Max(0f,(size.x-8f)*(float)fraction);
        Image fill = MissionSurface(track.transform,"ProgressFill",new Vector2(-(size.x-8f-fillWidth)*.5f,0f),
            new Vector2(fillWidth,size.y-8f),Mathf.Max(1f,Mathf.Min(fillWidth*.5f,(size.y-8f)*.5f)),
            new Color(.15f,1f,.67f),new Color(0f,.72f,.39f));
        fill.gameObject.SetActive(fillWidth >= 2f);
        CreateText(track.transform,"ProgressValue",value,Vector2.zero,size-new Vector2(14f,2f),36f,
            MissionInk,FontStyles.Normal,TextAlignmentOptions.Center);
    }
    private static Image MissionSurface(Transform parent, string name, Vector2 position, Vector2 size, float radius, Color top, Color bottom)
    {
        Image image = CreateImage(parent,name,position,size,Color.white,false);
        RoundMissionImage(image,radius);
        image.gameObject.AddComponent<UiVerticalGradient>().Configure(top,bottom);
        return image;
    }
    private static void RoundMissionImage(Image image, float radius)
    {
        image.sprite = GetMissionRoundedSprite();
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
        image.pixelsPerUnitMultiplier = 60f/Mathf.Max(1f,radius);
    }
    private static Sprite GetMissionRoundedSprite()
    {
        if (missionRoundedSprite != null) return missionRoundedSprite;
        const int size = 128;
        const float radius = 60f;
        Texture2D texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
        texture.name = "MissionRoundedSurface";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;
        Color32[] pixels = new Color32[size*size];
        float half = (size-1)*.5f;
        for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x-half)-(half-radius),0f);
                float dy = Mathf.Max(Mathf.Abs(y-half)-(half-radius),0f);
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius+.5f-Mathf.Sqrt(dx*dx+dy*dy))*255f);
                pixels[y*size+x] = new Color32(255,255,255,alpha);
            }
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        missionRoundedSprite = Sprite.Create(texture,new Rect(0f,0f,size,size),new Vector2(.5f,.5f),100f,0,
            SpriteMeshType.FullRect,new Vector4(radius,radius,radius,radius));
        missionRoundedSprite.name = "MissionRoundedSurface";
        return missionRoundedSprite;
    }
}
