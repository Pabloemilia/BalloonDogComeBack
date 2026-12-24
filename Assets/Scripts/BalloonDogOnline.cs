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
    const string DeleteOwner = "BalloonDog.Delete.Owner";
    const string DataRemoved = "BalloonDog.Delete.RemoteDone";
    bool deleting, removing, delayed;
    float retryDeletion;
    const float RequestLimit = 30f;
    int attempt, failures, stalledLogins;
    bool serverDelayed;
    Task pendingWrite, pendingLogin;
    GameObject serverPanel;
    Button retryButton;
    TMPro.TMP_Text serverMessage;
    bool offlineTest = false;
    float disconnectedSince = -1f;
    Image inputShield;
    Image offlineIcon;
    float nextCheck, nextSave, deadline, previousScale;
    string owner, revision, confirmed, uncertain;
    GameObject cover, privacyButton, privacyPanel;
    bool ReadingPrivacy => privacyPanel != null && privacyPanel.activeSelf;
    Text label;

    void Awake()
    {
        instance = this;
        Restored = false;
#if UNITY_EDITOR
        offlineTest = BalloonDogScores.EditorTest;
        if (offlineTest) { ready = true; return; }
#endif
        deleting = PlayerPrefs.HasKey(DeleteOwner);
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
        if (deleting)
        {
            if (!removing && !suspended && !ReadingPrivacy && Time.realtimeSinceStartup >= retryDeletion)
                _ = DeleteAsync(null);
            if (ReadingPrivacy && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                ClosePrivacy();
            return;
        }
        if (ReadingPrivacy)
        {
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                ClosePrivacy();
            return;
        }
        if (offlineTest || conflict || suspended) return;
        float now = Time.realtimeSinceStartup;
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Block();
            nextCheck = 0;
            return;
        }
        if (busy)
        {
            CheckDeadline(now);
            return;
        }
        if (now >= nextCheck || (ready && now >= nextSave && PlayerPrefs.GetInt(Pending) == 1))
            _ = Synchronize();
    }

    void LateUpdate()
    {
        if (!ready)
        {
            if (deleting)
            {
                label.font = BalloonDogTitanFont.Source ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.text = BalloonDogLanguage.Translate(delayed ? "Deletion pending. Retrying automatically." : "DELETING DATA…");
                label.enabled = true;
            }
            // A timeout or a cloud error must never be treated as loss of the network.
            bool offline = ConfirmDisconnect(!suspended && !conflict && !deleting && NoNetwork(),
                Time.realtimeSinceStartup);
            bool showPrivacy = offline && !ReadingPrivacy;
            SetOfflineVisual(showPrivacy);
            bool showServer = serverDelayed && !suspended && !conflict && !deleting &&
                !ReadingPrivacy && !offline && disconnectedSince < 0f;
            if (showPrivacy || showServer)
            {
                // Boot waits for the cloud before loading Game and its EventSystem.
                if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
                {
                    // Scene-local so Game can use its own input after loading.
                    new GameObject("ConnectionInput", typeof(EventSystem),
                        typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                }
                if (showServer && serverPanel == null)
                    serverPanel = BalloonDogModernUI.BuildServerRetry(cover.transform, RetryNow,
                        out retryButton, out serverMessage);
                if (showPrivacy && privacyButton == null)
                    privacyButton = BalloonDogModernUI.BuildConnectionPrivacyButton(cover.transform, OpenPrivacy);
            }
            if (privacyButton != null) privacyButton.SetActive(showPrivacy);
            if (serverPanel != null)
            {
                serverPanel.SetActive(showServer);
                if (showServer)
                {
                    retryButton.interactable = !busy;
                    serverMessage.text = stalledLogins >= 2
                        ? Local("Sign-in is stuck. Reopen the game if this continues.", "Giriş gecikti. Sorun sürerse oyunu kapatıp yeniden aç.", "Si el inicio de sesión sigue bloqueado, reinicia el juego.", "Falls die Anmeldung weiter hängt, starte das Spiel neu.", "Если вход не удаётся, перезапусти игру.")
                        : busy
                        ? Local("Waiting for the server…", "Sunucudan yanıt bekleniyor…", "Esperando al servidor…", "Warte auf den Server…", "Ожидание ответа сервера…")
                        : Local("Server unavailable. Retrying automatically.", "Sunucuya ulaşılamadı. Otomatik olarak tekrar denenecek.", "Servidor no disponible. Se reintentará.", "Server nicht erreichbar. Neuer Versuch folgt.", "Сервер недоступен. Повторим автоматически.");
                }
            }
            if (Time.timeScale > 0f) previousScale = Time.timeScale;
            Time.timeScale = 0f;
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null &&
                !events.currentSelectedGameObject.transform.IsChildOf(cover.transform))
                events.SetSelectedGameObject(null);
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (offlineTest || conflict || paused == suspended) return;
        suspended = paused;
        disconnectedSince = -1f;
        SetOfflineVisual(false);
        if (privacyButton != null) privacyButton.SetActive(false);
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
        cover.SetActive(true);
        if (privacyButton != null) privacyButton.SetActive(false);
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

    void RetryNow()
    {
        if (busy || ready || conflict || deleting || suspended || ReadingPrivacy) return;
        nextCheck = 0;
    }

    void CheckDeadline(float now)
    {
        if (now < deadline) return;
        serverDelayed = true;
        // A late SDK response must not overwrite a newer profile or release its lock.
        // Keep any pending write so the next read can check whether it committed.
        attempt++;
        // Invalidate this sync first: expiring login may resume its await inline.
        if (pendingLogin != null) stalledLogins++;
        BalloonDogScores.ExpireLogin(pendingLogin);
        pendingLogin = null;
        busy = false;
        Block();
        nextCheck = now + 4f;
    }

    void ResolvePendingWrite(bool pendingAtRead, string token)
    {
        // A changed revision is validated against the exact snapshot below.
        // If the read raced a write, wait for fresh evidence before sending another.
        if (pendingAtRead && token == revision) throw new TimeoutException();
        pendingWrite = null;
    }

    async Task Synchronize()
    {
        int current = ++attempt;
        busy = true;
        deadline = Time.realtimeSinceStartup + BalloonDogScores.LoginTimeoutSeconds;
        bool read = verify || !loaded || PlayerPrefs.GetInt(Pending) != 1;
        verify = false;
        try
        {
            pendingLogin = BalloonDogScores.Connect();
            await pendingLogin;
            if (this == null || current != attempt) return;
            pendingLogin = null;
            stalledLogins = 0;
            string id = AuthenticationService.Instance.PlayerId;
            var player = CloudSaveService.Instance.Data.Player;
            if (loaded && owner != id) { conflict = true; Block(); return; }
            if (read)
            {
                deadline = Time.realtimeSinceStartup + RequestLimit;
                bool pendingAtRead = pendingWrite != null && !pendingWrite.IsCompleted;
                var items = await player.LoadAsync(new HashSet<string> { Key });
                if (this == null || current != attempt) return;
                bool exists = items.TryGetValue(Key, out var item);
                string remote = exists ? item.Value.GetAs<string>() : null;
                string token = exists ? item.WriteLock : null;
                if (exists && string.IsNullOrEmpty(token)) throw new FormatException();
                ResolvePendingWrite(pendingAtRead, token);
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
                deadline = Time.realtimeSinceStartup + RequestLimit;
                var save = player.SaveAsync(new Dictionary<string, SaveItem>
                {
                    [Key] = new SaveItem(snapshot, revision)
                });
                pendingWrite = save;
                var locks = await save;
                if (this == null || current != attempt) return;
                pendingWrite = null;
                if (string.IsNullOrEmpty(locks[Key])) throw new FormatException();
                revision = locks[Key];
                confirmed = snapshot;
                uncertain = null;
                Remember();
            }
            else if (PlayerPrefs.GetInt(Pending) == 1) Remember();

            failures = 0;
            serverDelayed = false;
            if (serverPanel != null) serverPanel.SetActive(false);
            nextCheck = Time.realtimeSinceStartup + 8f;
            nextSave = Time.realtimeSinceStartup + 1f;
            if (deleting || ReadingPrivacy || verify || suspended || Application.internetReachability == NetworkReachability.NotReachable)
            {
                nextCheck = 0;
                return;
            }
            if (!ready)
            {
                disconnectedSince = -1f;
                SetOfflineVisual(false);
                ready = true;
                cover.SetActive(false);
                Time.timeScale = BalloonDogSceneFlow.IsBusy ? 0f : previousScale;
                BalloonDogScores.Retry();
            }
        }
        catch (Exception e)
        {
            if (this == null || current != attempt) return;
            Debug.LogWarning("Cloud sync: " + e.GetType().Name);
            if (e is FormatException) conflict = true;
            else if (pendingLogin != null && (e is TimeoutException ||
                e is AuthenticationException authError && authError.ErrorCode == AuthenticationErrorCodes.ClientInvalidUserState))
            {
                stalledLogins++;
                serverDelayed = true;
            }
            else if (++failures >= 2) serverDelayed = true;
            Block();
            nextCheck = Time.realtimeSinceStartup + 4f;
        }
        finally
        {
            if (current == attempt)
            {
                pendingLogin = null;
                busy = false;
            }
        }
    }

    static bool NoNetwork()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        // Desktop Unity reports LAN even when all interfaces are down.
        try { return !System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable(); }
        catch (Exception) { return false; }
#else
        return Application.internetReachability == NetworkReachability.NotReachable;
#endif
    }

    bool ConfirmDisconnect(bool noNetwork, float now)
    {
        if (!noNetwork) { disconnectedSince = -1f; return false; }
        if (disconnectedSince < 0f) disconnectedSince = now;
        // Ignore short gaps during Wi-Fi / mobile handover.
        return now - disconnectedSince >= 1.5f;
    }

    void SetOfflineVisual(bool visible)
    {
        if (visible && offlineIcon == null)
        {
            offlineIcon = new GameObject("OfflineWifi", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            offlineIcon.rectTransform.SetParent(inputShield.transform, false);
            offlineIcon.rectTransform.sizeDelta = new Vector2(448f, 448f);
            offlineIcon.raycastTarget = false;
            offlineIcon.sprite = Resources.Load<Sprite>("MenuRefresh/OfflineDog");
            offlineIcon.preserveAspect = true;
        }
        if (offlineIcon != null) offlineIcon.enabled = visible;
        if (inputShield != null) inputShield.color = visible ? new Color(0f, .025f, .08f, .68f) : Color.clear;
    }

    static string Local(string en, string tr, string es, string de, string ru) =>
        BalloonDogLanguage.Instance.Current switch { 1 => tr, 2 => es, 3 => de, 4 => ru, _ => en };

    internal static void BeginDeletion(Action unavailable)
    {
        var game = instance;
        if (game == null || !game.ready || !game.loaded || game.offlineTest || game.deleting ||
            string.IsNullOrEmpty(game.owner) || BalloonDogSceneFlow.IsBusy)
        {
            unavailable();
            return;
        }
        game.deleting = true;
        game.Block();
        _ = game.DeleteAsync(unavailable);
    }

    static Task<bool> RemoveRemote(bool prepare) =>
        Unity.Services.CloudCode.CloudCodeService.Instance.CallModuleEndpointAsync<bool>(
            "BalloonScores", "DeleteMyData", new Dictionary<string, object> { ["prepareOnly"] = prepare });

    async Task DeleteAsync(Action unavailable)
    {
        removing = true;
        try
        {
            // Finish existing saves before removing anything. Update stops scheduling new ones.
            while (busy || (pendingWrite != null && !pendingWrite.IsCompleted)) await Task.Yield();
            await BalloonDogScores.DrainWrites();
            string expected = PlayerPrefs.GetString(DeleteOwner, owner ?? "");
            await BalloonDogScores.Connect();
            var auth = AuthenticationService.Instance;
            if (string.IsNullOrEmpty(expected) || !auth.IsAuthorized || auth.PlayerId != expected)
                throw new InvalidOperationException();
            if (!PlayerPrefs.HasKey(DeleteOwner))
            {
                // A missing deployment must not strand a player in deletion mode.
                if (!await RemoveRemote(true)) throw new InvalidOperationException();
                PlayerPrefs.SetString(DeleteOwner, expected);
                PlayerPrefs.Save();
            }
            if (PlayerPrefs.GetString(DataRemoved) != expected)
            {
                if (auth.PlayerId != expected) throw new InvalidOperationException();
                if (!await RemoveRemote(false))
                {
                    // Only a definitive refusal on the first attempt is safe to roll back.
                    if (unavailable != null)
                    {
                        PlayerPrefs.DeleteKey(DeleteOwner);
                        PlayerPrefs.Save();
                    }
                    throw new InvalidOperationException();
                }
                PlayerPrefs.SetString(DataRemoved, expected);
                PlayerPrefs.Save();
            }
            if (auth.PlayerId != expected) throw new InvalidOperationException();
            await auth.DeleteAccountAsync();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            BalloonDogMissions.ResetRuntime();
            owner = revision = confirmed = uncertain = null;
            loaded = deleting = delayed = conflict = false;
            Restored = false;
            nextCheck = 0;
            verify = true;
            label.enabled = false;
            if (ReadingPrivacy) privacyPanel.SetActive(false);
            if (!BalloonDogSceneFlow.IsBusy) BalloonDogSceneFlow.ReloadGame(false);
        }
        catch (Exception error)
        {
            Debug.LogWarning("Account deletion: " + error.GetType().Name);
            if (!PlayerPrefs.HasKey(DeleteOwner))
            {
                deleting = false;
                label.enabled = false;
                nextCheck = 0;
                unavailable?.Invoke();
            }
            else
            {
                delayed = true;
                retryDeletion = Time.realtimeSinceStartup + 20f;
            }
        }
        finally { removing = false; }
    }

    void OpenPrivacy()
    {
        if (privacyPanel == null)
        {
            privacyPanel = new GameObject("OfflinePrivacy", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)privacyPanel.transform;
            rect.SetParent(cover.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            privacyPanel.GetComponent<Image>().color = new Color(.06f, .35f, .8f);
            BalloonDogModernUI.BuildPrivacyContent(rect, ClosePrivacy);
        }
        privacyPanel.SetActive(true);
    }

    void ClosePrivacy()
    {
        privacyPanel.SetActive(false);
        verify = true;
        nextCheck = 0;
    }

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
        var shield = new GameObject("InputShield", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shield.rectTransform.SetParent(cover.transform, false);
        shield.rectTransform.anchorMin = Vector2.zero;
        shield.rectTransform.anchorMax = Vector2.one;
        shield.rectTransform.sizeDelta = Vector2.zero;
        shield.color = Color.clear;
        inputShield = shield;
        label = new GameObject("AccountStatus", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(shield.transform, false);
        label.rectTransform.sizeDelta = new Vector2(920,340);
        label.fontSize = 54;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 26;
        label.resizeTextMaxSize = 54;
        label.raycastTarget = false;
        label.enabled = false;
        label.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2,-2);
    }
}
