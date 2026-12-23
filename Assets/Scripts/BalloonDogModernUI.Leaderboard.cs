using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Leaderboards.Models;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BalloonDogModernUI
{
    private const float RankHeight = 184f;
    private RectTransform leaderboardEntry, boardRoot, rankContent;
    private ScrollRect rankScroll;
    private TMP_Text boardMessage, boardCaption;
    private TMP_InputField aliasInput;
    private Button boardAction, refreshBoard;
    private Image emptyCup;
    private BalloonDogCollectionStudio avatarStudio;
    private BalloonDogScores.Board ranking;
    private bool leaderboardOpen, weeklyBoard, editingName;
    private int boardRequest, firstRank;
    private long displayedWeek;
    private float nextBoardRefresh;
    private readonly RankRow[] rankRows = new RankRow[6];

    private sealed class RankRow
    {
        internal RectTransform root;
        internal Image medal;
        internal TMP_Text rank, name, score;
    }

    private static string Lb(string en, string tr, string es, string de, string ru) =>
        BalloonDogLanguage.Instance.Current switch { 1 => tr, 2 => es, 3 => de, 4 => ru, _ => en };

    private static TMP_Text RankText(Transform parent, string id, float x, float y, float w, float h, float size)
    {
        var text = CreateText(parent,id,"",new Vector2(x,y),new Vector2(w,h),size,
            MissionInk,FontStyles.Normal,TextAlignmentOptions.Center);
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = size * .55f;
        text.richText = false;
        return text;
    }

    private void BuildLeaderboard()
    {
        boardRoot = CreateRect("Leaderboard",missionsWindow);
        Stretch(boardRoot);
        avatarStudio = boardRoot.gameObject.AddComponent<BalloonDogCollectionStudio>();
        avatarStudio.PublicProfiles = true;
        var view = CreateRect("LeaderboardViewport",boardRoot);
        SetRect(view,new Vector2(0,-61),new Vector2(850,4*RankHeight));
        view.gameObject.AddComponent<Image>().color = new Color(0,0,0,.001f);
        view.gameObject.AddComponent<RectMask2D>();
        rankContent = CreateRect("Scores",view);
        rankContent.anchorMin = new Vector2(0,1);
        rankContent.anchorMax = Vector2.one;
        rankContent.pivot = new Vector2(.5f,1);
        rankContent.anchoredPosition = Vector2.zero;
        rankScroll = view.gameObject.AddComponent<ScrollRect>();
        rankScroll.content = rankContent;
        rankScroll.viewport = view;
        rankScroll.horizontal = false;
        rankScroll.scrollSensitivity = 65;
        rankScroll.movementType = ScrollRect.MovementType.Clamped;
        rankScroll.onValueChanged.AddListener(_ => RefreshRows());
        for (int i=0;i<6;i++) rankRows[i] = MakeRow(i==5);
        emptyCup = CreateResourceImage(boardRoot,"EmptyCup","MenuRefresh/leaderboard",new Vector2(0,133),new Vector2(236,236));
        boardMessage = RankText(boardRoot,"BoardNotice",0,-80,780,160,42);
        boardMessage.textWrappingMode = TextWrappingModes.Normal;
        refreshBoard = CreateButton(boardRoot,"Refresh","",new Vector2(0,-245),new Vector2(400,108),
            Cyan,Color.white,()=>LoadBoard(),40);
        BalloonDogMenuArtwork.ApplyButtonBackground(refreshBoard.image,false);
        boardCaption = RankText(boardRoot,"PublicName", -140,-585,535,82,32);
        boardCaption.textPreprocessor = null;
        boardAction = CreateButton(boardRoot,"Profile","",new Vector2(280,-590),new Vector2(275,92),
            MenuGreen,Color.white,ChangeAlias,33);
        BalloonDogMenuArtwork.ApplyButtonBackground(boardAction.image,true);
        var field = MissionSurface(boardRoot,"Alias",new Vector2(-142,-590),new Vector2(530,88),39,
            Color.white,new Color(.8f,.94f,1f));
        field.raycastTarget = true;
        aliasInput = field.gameObject.AddComponent<TMP_InputField>();
        var inputText = RankText(field.transform,"Input",0,0,485,75,38);
        inputText.enableAutoSizing = false;
        inputText.textPreprocessor = null;
        aliasInput.textViewport = field.rectTransform;
        aliasInput.textComponent = inputText;
        aliasInput.placeholder = RankText(field.transform,"Hint",0,0,480,70,30);
        aliasInput.targetGraphic = field;
        aliasInput.characterLimit = 14;
        aliasInput.onValidateInput = (_,__,c) => char.IsLetterOrDigit(c) || c=='_' ? c : '\0';
        boardRoot.gameObject.SetActive(false);
        BalloonDogScores.Retry();
    }

    private RankRow MakeRow(bool pinned)
    {
        var r = new RankRow { root = CreateRect(pinned ? "YourRank" : "Rank",pinned ? boardRoot : rankContent) };
        SetRect(r.root,new Vector2(0,-480),new Vector2(840,pinned ? 92 : 170));
        if (!pinned) r.root.anchorMin = r.root.anchorMax = new Vector2(.5f,1);
        MissionSurface(r.root,"Card",Vector2.zero,r.root.sizeDelta,40,
            pinned ? new Color(.51f,1f,.87f) : Color.white,
            pinned ? new Color(.21f,.90f,.82f) : new Color(.82f,.94f,1f));
        r.medal = CreateImage(r.root,"Medal",new Vector2(-350,0),Vector2.one*(pinned?85:108),Color.white,true);
        r.rank = RankText(r.root,"Position",-350,0,117,78,40);
        var pet = CreateRect("Dog",r.root);
        SetRect(pet,new Vector2(-205,0),new Vector2(185,108));
        var preview = pet.gameObject.AddComponent<RawImage>();
        preview.raycastTarget = false;
        preview.color = Color.clear;
        avatarStudio.Register(null,preview);
        r.name = RankText(r.root,"Nickname",26,0,282,83,39);
        r.name.fontSizeMin = 15f;
        r.name.alignment = TextAlignmentOptions.Left;
        r.name.textPreprocessor = null;
        r.score = RankText(r.root,"Points",284,0,232,82,43);
        r.score.alignment = TextAlignmentOptions.Right;
        return r;
    }

    private void ShowLeaderboard() => OpenSidePopup(true);
    private void ConfigurePopup(bool board)
    {
        boardRoot.gameObject.SetActive(board);
        missionsScroll.gameObject.SetActive(!board);
        missionsFooter.gameObject.SetActive(false);
        var bonus = missionsWindow.Find("DailyBonus");
        if (bonus != null) bonus.gameObject.SetActive(false);
        var title = missionsWindow.Find("Heading").GetComponent<TMP_Text>();
        title.text = board ? Lb("LEADERBOARD","SIRALAMA","CLASIFICACIÓN","RANGLISTE", "РЕЙТИНГ") : "MISSIONS";
        title.fontSizeMax = board ? 69 : 84;
        title.fontSize = title.fontSizeMax;
        title.enableAutoSizing = true;
        title.fontSizeMin = 40;
        dailyTab.GetComponentInChildren<TMP_Text>().text = board ? Lb("ALL TIME", "TÜM ZAMANLAR", "HISTÓRICO", "GESAMT", "ЗА ВСЁ ВРЕМЯ") : "DAILY";
        normalTab.GetComponentInChildren<TMP_Text>().text = board ? Lb("WEEKLY","HAFTALIK","SEMANAL","WOCHE", "ЗА НЕДЕЛЮ") : "MISSIONS";
        if (board) SetAliasEditor(BalloonDogScores.Name.Length == 0);
    }

    private void SelectPopupTab(bool second)
    {
        if (!leaderboardOpen) { SetMissionsTab(second); return; }
        weeklyBoard = second;
        StyleMissionTab(dailyTab,!second);
        StyleMissionTab(normalTab,second);
        displayedWeek = BalloonDogScores.Monday(DateTimeOffset.UtcNow);
        UpdateBoardTimer();
        LoadBoard();
    }

    private void UpdateBoardTimer()
    {
        if (Time.unscaledTime >= nextBoardRefresh && BalloonDogOnline.Ready)
            LoadBoard(true);
        long week = BalloonDogScores.Monday(DateTimeOffset.UtcNow);
        if (weeklyBoard && displayedWeek != week) { SelectPopupTab(true); return; }
        var time = DateTimeOffset.FromUnixTimeSeconds(week + 604800) - DateTimeOffset.UtcNow;
        missionsTimer.text = weeklyBoard ? BalloonDogLanguage.Format("Resets in {0}",
            $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}") :
            Lb("ALL TIME  •  TOP 100","TÜM ZAMANLAR  •  İLK 100","HISTÓRICO  •  TOP 100","GESAMT  •  TOP 100", "ЗА ВСЁ ВРЕМЯ  •  ТОП-100");
    }

    private void SetAliasEditor(bool edit)
    {
        editingName = edit;
        aliasInput.gameObject.SetActive(edit);
        boardCaption.gameObject.SetActive(!edit);
        aliasInput.text = BalloonDogScores.Name;
        ((TMP_Text)aliasInput.placeholder).text = Lb("Public nickname","Herkese açık takma ad","Alias público","Öffentlicher Spitzname", "Публичный ник");
        boardCaption.text = BalloonDogScores.Name;
        boardAction.interactable = true;
        boardAction.GetComponentInChildren<TMP_Text>().text = edit ?
            Lb("JOIN","KATIL","UNIRSE","LOS", "ВОЙТИ") : Lb("EDIT NAME","AD DEĞİŞTİR","EDITAR","ÄNDERN", "СМЕНИТЬ НИК");
    }

    private async void ChangeAlias()
    {
        if (!editingName) { SetAliasEditor(true); return; }
        string name = aliasInput.text.Trim();
        if (!Regex.IsMatch(name,@"^[\p{L}\p{Nd}_]{3,14}$"))
        {
            aliasInput.text = "";
            ((TMP_Text)aliasInput.placeholder).text = Lb("3–14 letters, digits or _","3–14 harf, rakam veya _","3–14 letras, dígitos o _","3–14 Buchstaben, Ziffern oder _", "3–14 букв, цифр или _");
            return;
        }
        var button = boardAction;
        button.interactable = false;
        try
        {
            await BalloonDogScores.Join(name);
            if (this == null || button == null || button != boardAction || !leaderboardOpen || !missionsPopup.activeSelf) return;
            SetAliasEditor(false);
            LoadBoard();
        }
        catch (Exception)
        {
            if (button != null) button.GetComponentInChildren<TMP_Text>().text = BalloonDogLanguage.Translate("RETRY");
        }
        finally { if (button != null) button.interactable = true; }
    }

    private async void LoadBoard(bool background = false)
    {
        int request = ++boardRequest;
        nextBoardRefresh = float.PositiveInfinity;
        if (!background)
        {
            ResetBoardView();
        }
        try
        {
            var read = BalloonDogScores.Read(weeklyBoard);
            if (await Task.WhenAny(read,Task.Delay(12000)) != read) throw new TimeoutException();
            var data = await read;
            if (this == null || request != boardRequest) return;
            firstRank = -1;
            ranking = data;
            emptyCup.gameObject.SetActive(data.rows.Count == 0);
            rankContent.sizeDelta = new Vector2(0,Math.Max(4,data.rows.Count)*RankHeight);
            RefreshRows();
            boardMessage.text = data.rows.Count > 0 ? "" :
                Lb("No scores yet. Be the first!","Henüz puan yok. İlk sen ol!","Aún no hay puntuaciones. ¡Sé el primero!","Noch keine Punkte. Sei der Erste!", "Пока нет результатов. Стань первым!");
        }
        catch (Exception e)
        {
            if (this == null || request != boardRequest) return;
            if (background) ResetBoardView();
            Debug.LogWarning("Leaderboard unavailable: " + (e is Unity.Services.Leaderboards.Exceptions.LeaderboardsException error ? error.Reason.ToString() : e.GetType().Name));
            boardMessage.text = Lb("Rankings unavailable","Sıralamaya ulaşılamıyor","Clasificación no disponible","Rangliste nicht verfügbar", "Рейтинг недоступен");
        }
        if (this == null || request != boardRequest) return;
        nextBoardRefresh = Time.unscaledTime + (ranking == null ? 15f : 5f);
        refreshBoard.gameObject.SetActive(ranking == null || ranking.rows.Count == 0);
        refreshBoard.GetComponentInChildren<TMP_Text>().text = BalloonDogLanguage.Translate("RETRY");
        BindRank(5,ranking?.mine);
    }

    private void ResetBoardView()
    {
        ranking = null;
        emptyCup.gameObject.SetActive(true);
        firstRank = -1;
        rankScroll.StopMovement();
        rankContent.anchoredPosition = Vector2.zero;
        rankContent.sizeDelta = new Vector2(0,4*RankHeight);
        foreach (var row in rankRows) row.root.gameObject.SetActive(false);
        refreshBoard.gameObject.SetActive(false);
        boardMessage.text = Lb("Loading…","Yükleniyor…","Cargando…","Wird geladen…", "Загрузка…");
    }

    private void RefreshRows()
    {
        if (ranking == null) return;
        int start = Mathf.Max(0,Mathf.FloorToInt(rankContent.anchoredPosition.y/RankHeight));
        if (firstRank == start) return;
        firstRank = start;
        for (int i=0;i<5;i++)
        {
            int index = start+i;
            rankRows[i].root.anchoredPosition = new Vector2(0,-(index+.5f)*RankHeight);
            BindRank(i,index<ranking.rows.Count ? ranking.rows[index] : null);
        }
    }

    private void BindRank(int slot, LeaderboardEntry entry)
    {
        var row = rankRows[slot];
        bool pinned = slot==5;
        row.root.gameObject.SetActive(entry != null || pinned);
        if (entry == null && !pinned) { avatarStudio.SetProfile(slot,null); return; }
        var local = pinned ? BalloonDogScores.Best(weeklyBoard) : null;
        int position = (entry?.Rank ?? -1)+1;
        row.rank.text = position>0 ? position.ToString() : "–";
        row.medal.color = position switch { 1 => new Color(1,.81f,.18f), 2 => new Color(.76f,.83f,.93f),
            3 => new Color(1,.63f,.36f), _ => new Color(.69f,.91f,1) };
        bool mine = pinned || entry.PlayerId == ranking.playerId;
        row.name.text = entry == null ? Lb("Local best","Cihaz rekoru","Récord local","Geräterekord", "Рекорд на устройстве") :
            mine ? Lb("YOU","SEN","TÚ","DU", "ТЫ") : (entry.PlayerName ?? Lb("Player", "Oyuncu", "Jugador", "Spieler", "Игрок")).Split('#')[0];
        row.name.color = mine ? new Color(.02f,.35f,.36f) : MissionInk;
        var score = entry?.Score ?? local?.score ?? (weeklyBoard ? 0 : GameManager.BestScore);
        if (entry == null && !weeklyBoard) score = Math.Max(score, GameManager.BestScore);
        row.score.text = score.ToString("N0");
        string skin = local?.skin ?? BalloonDogEconomy.EquippedSkinId;
        if (entry != null)
        {
            skin = "classic";
            if (!string.IsNullOrEmpty(entry.Metadata))
            {
                try { skin = JsonUtility.FromJson<BalloonDogScores.Run>(entry.Metadata)?.skin ?? "classic"; }
                catch (ArgumentException) { }
            }
        }
        avatarStudio.SetProfile(slot,BalloonDogEconomy.FindSkin(skin).Id);
    }
}
