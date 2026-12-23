using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Lives on the persistent scene cover. A network interface by itself never grants access.
[DefaultExecutionOrder(-9500)]
internal sealed class BalloonDogOnline : MonoBehaviour
{
    const string Key = "balloon_progress_v1";
    const string Owner = "BalloonDog.Cloud.Owner";
    const string Revision = "BalloonDog.Cloud.Revision";
    const string Pending = "BalloonDog.Cloud.Pending";
    static BalloonDogOnline instance;
    internal static bool Ready => instance != null && instance.ready;
    internal static bool Restored { get; private set; }
    bool ready, loaded, busy, conflict, suspended, verify;
    bool offlineTest = false;
    bool connectionFailed;
    float showConnectionAt;
    float nextCheck, nextSave, deadline, previousScale;
    string owner, revision, confirmed, uncertain;
    GameObject cover;
    Image shade;
    Text label;

    void Awake()
    {
        instance = this;
        Restored = false;
#if UNITY_EDITOR
        offlineTest = BalloonDogScores.EditorTest;
        if (offlineTest) { ready = true; return; }
#endif
        BuildCover();
        Block();
    }

    // The journal marker and the changed preferences are flushed together.
    internal static void Save()
    {
        if (instance != null && instance.loaded)
            PlayerPrefs.SetInt(Pending, 1);
        PlayerPrefs.Save();
    }

    internal static void VerifyRun()
    {
        if (instance == null || instance.offlineTest || instance.conflict) return;
        instance.Block();
        instance.nextCheck = 0;
    }

    void Update()
    {
        if (offlineTest || conflict || suspended) return;
        float now = Time.realtimeSinceStartup;
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Block();
            connectionFailed = true;
            nextCheck = 0;
            return;
        }
        if (busy)
        {
            if (now >= deadline) { Block(); connectionFailed = true; }
            return;
        }
        if (now >= nextCheck || (ready && now >= nextSave && PlayerPrefs.GetInt(Pending) == 1))
            _ = Synchronize();
    }

    void LateUpdate()
    {
        if (!ready)
        {
            // Give brief run checks time to finish without flashing a dialog.
            if (!conflict && (connectionFailed || Time.realtimeSinceStartup >= showConnectionAt))
            {
                shade.color = new Color(.025f, .11f, .26f, .84f);
                if (!label.enabled) label.font = BalloonDogTitanFont.Source ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.text = BalloonDogLanguage.Translate(connectionFailed ? "NO CONNECTION" : "RECONNECTING");
                label.enabled = true;
            }
            if (Time.timeScale > 0f) previousScale = Time.timeScale;
            Time.timeScale = 0f;
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null)
                events.SetSelectedGameObject(null);
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (offlineTest || conflict || paused == suspended) return;
        suspended = paused;
        if (paused) PlayerPrefs.Save();
        Block();
        nextCheck = 0;
    }

    void Block()
    {
        if (ready) previousScale = Time.timeScale;
        ready = false;
        verify = true;
        Time.timeScale = 0;
        if (cover.activeSelf && !conflict) return;
        showConnectionAt = Time.realtimeSinceStartup + 1.5f;
        cover.SetActive(true);
        shade.color = conflict ? new Color(.025f, .11f, .26f, .84f) : Color.clear;
        label.enabled = conflict;
        if (!conflict) return;

        label.font = BalloonDogTitanFont.Source ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = Local("Save changed. Restart the game.", "Kayıt değişti. Oyunu yeniden aç.", "La partida guardada ha cambiado. Reinicia el juego.", "Der Spielstand hat sich geändert. Starte das Spiel neu.", "Сохранение изменилось. Перезапусти игру.");
    }

    void Remember()
    {
        PlayerPrefs.SetString(Owner, owner);
        PlayerPrefs.SetString(Revision, revision);
        PlayerPrefs.SetInt(Pending, BalloonDogProfile.Capture() == confirmed ? 0 : 1);
        PlayerPrefs.Save();
    }

    async Task Synchronize()
    {
        busy = true;
        deadline = Time.realtimeSinceStartup + 7f;
        bool read = verify || !loaded || PlayerPrefs.GetInt(Pending) != 1;
        verify = false;
        try
        {
            await BalloonDogScores.Connect();
            if (this == null) return;
            string id = AuthenticationService.Instance.PlayerId;
            var player = CloudSaveService.Instance.Data.Player;
            if (loaded && owner != id) { conflict = true; Block(); return; }
            if (read)
            {
                var items = await player.LoadAsync(new HashSet<string> { Key });
                if (this == null) return;
                bool exists = items.TryGetValue(Key, out var item);
                string remote = exists ? item.Value.GetAs<string>() : null;
                string token = exists ? item.WriteLock : null;
                if (exists && string.IsNullOrEmpty(token)) throw new FormatException();
                if (!loaded)
                {
                    owner = id;
                    string localOwner = PlayerPrefs.GetString(Owner, PlayerPrefs.GetString("BalloonDog.Rank.Owner"));
                    if (!exists && !string.IsNullOrEmpty(localOwner) && localOwner != id)
                    {
                        conflict = true;
                        Block();
                        return;
                    }
                    bool resume = exists && PlayerPrefs.GetString(Owner) == id &&
                        PlayerPrefs.GetString(Revision) == token && PlayerPrefs.GetInt(Pending) == 1;
                    if (exists && !resume)
                    {
                        if (PlayerPrefs.GetInt(Pending) == 1)
                            PlayerPrefs.SetString("BalloonDog.Cloud.Recovery", BalloonDogProfile.Capture());
                        var profile = BalloonDogProfile.Decode(remote);
                        Restored = BalloonDogProfile.Capture() != remote;
                        profile.Restore();
                        PlayerPrefs.SetString("BalloonDog.Rank.Owner", id);
                    }
                    _ = BalloonDogEconomy.Coins;
                    _ = GameManager.BestScore;
                    revision = token;
                    confirmed = remote;
                    loaded = true;
                    if (exists) Remember();
                }
                else if (token != revision)
                {
                    // A lost response can mean the last write already succeeded.
                    if (!exists || remote != uncertain) { conflict = true; Block(); return; }
                    confirmed = remote;
                    revision = token;
                    uncertain = null;
                    Remember();
                }
            }

            string snapshot = BalloonDogProfile.Capture();
            if (snapshot != confirmed)
            {
                uncertain = snapshot;
                var locks = await player.SaveAsync(new Dictionary<string, SaveItem>
                {
                    [Key] = new SaveItem(snapshot, revision)
                });
                if (this == null) return;
                if (string.IsNullOrEmpty(locks[Key])) throw new FormatException();
                revision = locks[Key];
                confirmed = snapshot;
                uncertain = null;
                Remember();
            }
            else if (PlayerPrefs.GetInt(Pending) == 1) Remember();

            nextCheck = Time.realtimeSinceStartup + 8f;
            nextSave = Time.realtimeSinceStartup + 1f;
            if (verify || suspended || Application.internetReachability == NetworkReachability.NotReachable)
            {
                nextCheck = 0;
                return;
            }
            if (!ready)
            {
                connectionFailed = false;
                ready = true;
                cover.SetActive(false);
                Time.timeScale = BalloonDogSceneFlow.IsBusy ? 0f : previousScale;
                BalloonDogScores.Retry();
            }
        }
        catch (Exception e)
        {
            if (this == null) return;
            Debug.LogWarning("Cloud sync: " + e.GetType().Name);
            if (e is FormatException) conflict = true;
            Block();
            connectionFailed = true;
            nextCheck = Time.realtimeSinceStartup + 4f;
        }
        finally { busy = false; }
    }

    static string Local(string en, string tr, string es, string de, string ru) =>
        BalloonDogLanguage.Instance.Current switch { 1 => tr, 2 => es, 3 => de, 4 => ru, _ => en };

    void BuildCover()
    {
        cover = new GameObject("CloudConnection", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cover.SetActive(false);
        cover.transform.SetParent(transform, false);
        var canvas = cover.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        var scaler = cover.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080,1920);
        shade = new GameObject("InputShield", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shade.rectTransform.SetParent(cover.transform, false);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.sizeDelta = Vector2.zero;
        shade.color = Color.clear;
        label = new GameObject("ConnectionStatus", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(shade.transform, false);
        label.rectTransform.sizeDelta = new Vector2(920,340);
        label.fontSize = 54;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 26;
        label.resizeTextMaxSize = 54;
        label.raycastTarget = false;
    }
}
