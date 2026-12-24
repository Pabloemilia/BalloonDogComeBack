using System;
using UnityEngine;
using static UnityEngine.Mathf;

/// <summary>Owns only the opening shot. Normal play begins on the first stride.</summary>
[DefaultExecutionOrder(32200)]
public sealed class StartCountdownController : MonoBehaviour
{
    internal const float PushOff = .705f;
    internal const float CameraHandoff = 1.18f;
    internal const float Duration = 2.2f;
    private bool running;
    private bool prepared;
    private bool cameraOverridden;
    private float elapsed;
    private float step;
    private Action release;
    private Camera view;
    private Vector3 cameraPosition;
    private Quaternion cameraRotation;
    private float cameraFov;
    private Transform player;
    private CapsuleCollider capsule;
    private BalloonDogLocomotionVisual visual;
    private BalloonDogSkinSwitcher skins;
    private PlayerFormController form;
    private Animator[] traps;
    private RunIntroThrow flight;
    private RunIntroPose pose;
    private CanvasGroup hud;
    private int startFrame;

    public bool Running => running;
    // The V5 scene installer still creates a legacy text label.
    public void Configure(TMPro.TMP_Text label)
    {
        if (label)
            label.gameObject.SetActive(false);
    }
    private static float Ease(float a, float b, float t) => SmoothStep(0, 1, InverseLerp(a, b, t));
    private Vector3 Focus => new Vector3(player.position.x, capsule.bounds.min.y, player.position.z);

    // Called before the menu/replay cover fades, so the gameplay camera never flashes first.
    internal void Prepare()
    {
        if (prepared || running)
            return;
        view = Camera.main;
        var runner = FindAnyObjectByType<PlayerRunner>();
        if (!view || !runner)
            return;
        player = runner.transform;
        capsule = runner.GetComponent<CapsuleCollider>();
        visual = runner.GetComponent<BalloonDogLocomotionVisual>();
        skins = runner.GetComponent<BalloonDogSkinSwitcher>();
        form = runner.GetComponent<PlayerFormController>();
        prepared = capsule && visual && skins && skins.ActiveSkinInstance;
        if (!prepared)
            return;
        FrameCamera();
    }

    public void Begin(Action onComplete)
    {
        if (running)
            return;
        Time.timeScale = 0;
        release = onComplete;
        try
        {
            Prepare();
            if (!prepared)
            {
                Finish();
                return;
            }
            elapsed = step = 0;
            startFrame = Time.frameCount;
            running = true;
            pose = visual.StartStride();
            flight = new RunIntroThrow(view, Focus);
            skins.SkinChanged += Changed;
            var hudObject = GameObject.Find("ModernGameplayOverlay");
            if (hudObject)
            {
                hud = hudObject.GetComponent<CanvasGroup>();
                if (!hud)
                    hud = hudObject.AddComponent<CanvasGroup>();
                hud.alpha = 0;
                hud.blocksRaycasts = false;
            }
            // The scene clock is held only for anticipation. Keep the existing traps moving.
            var list = new System.Collections.Generic.List<Animator>();
            foreach (var trap in FindObjectsByType<BalloonDogAnimatedTrap>())
            {
                if (trap.transform.position.z - player.position.z < 100f)
                    foreach (var part in trap.GetComponentsInChildren<MeshRenderer>())
                        if (part.enabled) flight.ClearObstacle(part.bounds);
                foreach (var a in trap.GetComponentsInChildren<Animator>())
                    if (a.isActiveAndEnabled && a.runtimeAnimatorController)
                        list.Add(a);
            }
            traps = list.ToArray();
            visual.IntroWeight = 1;
        }
        catch (Exception e) { Debug.LogException(e); Finish(); }
    }

    private void Changed(int index, GameObject instance) => Finish();

    private void Update()
    {
        if (!prepared)
            return;
        RestoreCamera();
        if (!running)
            return;
        pose?.Restore();
        if (!player || !view || !visual || !skins ||
            (GameManager.Instance && GameManager.Instance.IsGameOver))
        {
            Cancel();
            return;
        }
        step = 0;
        if (!BalloonDogOnline.Ready || Time.frameCount == startFrame)
            return;
        bool waiting = elapsed < PushOff;
        step = waiting ? Min(Time.unscaledDeltaTime, .05f) : Time.deltaTime;
        if (waiting)
        {
            foreach (var a in traps)
                if (a && a.isActiveAndEnabled)
                    a.Update(Min(step, PushOff - elapsed));
        }
        elapsed += step;
        if (waiting && elapsed >= PushOff)
            ReleaseControls();
        if (hud)
        {
            hud.alpha = Ease(PushOff, .99f, elapsed);
            hud.blocksRaycasts = elapsed >= PushOff;
        }
        if (form && form.IsHelicopterActive)
        {
            Finish();
            return;
        }
        visual.IntroWeight = 1 - Ease(1.83f, Duration, elapsed);
        if (elapsed >= Duration)
            Finish();
    }

    private void LateUpdate()
    {
        if (!prepared || !player || !view)
            return;
        try
        {
            FrameCamera();
            if (!running)
                return;
            pose.Apply(elapsed, step, flight.Fly(Max(0, elapsed - .052f)));
            flight.Draw(elapsed);
        }
        catch (Exception e) { Debug.LogException(e); Finish(); }
    }

    private void FrameCamera()
    {
        if (elapsed >= CameraHandoff || cameraOverridden)
            return;
        var c = view.transform;
        cameraPosition = c.position;
        cameraRotation = c.rotation;
        cameraFov = view.fieldOfView;
        cameraOverridden = true;
        float t = elapsed;
        float turn = Ease(.42f, CameraHandoff, t);
        float az = Lerp(51, 0, Ease(.03f, .993f, t));
        var orbit = Quaternion.Euler(0, -az, 0);
        var focus = Focus;
        var arm = Vector3.Lerp(new Vector3(0, 1.075f, -2.59f), cameraPosition - focus, turn);
        float pitch = 11f + 7 * Ease(.04f, 1.398f, t) - 3.6f * Sin(PI * InverseLerp(.06f, 1.42f, t));
        c.SetPositionAndRotation(focus + orbit * arm,
            orbit * Quaternion.Slerp(Quaternion.Euler(pitch, 0, 0), cameraRotation, turn));
        // Reserve space for the throw on particularly tall phones.
        float startLens = 2 * Atan(Tan(27 * Deg2Rad) * Max(1, .51f / Max(.1f, view.aspect))) * Rad2Deg;
        view.fieldOfView = Lerp(startLens, cameraFov, turn);
    }

    private void RestoreCamera()
    {
        if (cameraOverridden && view)
        {
            view.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            view.fieldOfView = cameraFov;
        }
        cameraOverridden = false;
    }

    private void ReleaseControls()
    {
        var callback = release;
        release = null;
        callback?.Invoke();
    }

    private void Finish()
    {
        if (skins)
            skins.SkinChanged -= Changed;
        RestoreCamera();
        if (hud)
        {
            hud.alpha = 1;
            hud.blocksRaycasts = true;
        }
        pose?.Restore();
        pose = null;
        if (visual)
        {
            visual.IntroWeight = 0;
            visual.UpdateIntroFire();
        }
        flight?.Dispose();
        flight = null;
        traps = null;
        running = prepared = false;
        elapsed = 0;
        ReleaseControls();
    }

    internal void Cancel()
    {
        release = null;
        if (prepared || running)
            Finish();
    }

    private void OnDisable() => Cancel();
}
