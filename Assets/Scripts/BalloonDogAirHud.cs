using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Passive, responsive air meter with a short damage trail and low-air warning.</summary>
public sealed class BalloonDogAirHud : MonoBehaviour
{
    private AirController source;
    private Image fill;
    private Image trail;
    private Image shell;
    private TMP_Text percentage;
    private TMP_Text status;
    private float target = 1f;
    private float displayed = 1f;
    private float trailing = 1f;
    private float trailDelay;
    private float nextWarning;

    public void Configure(AirController controller, Image airFill, Image damageTrail,
        Image background, TMP_Text valueLabel, TMP_Text statusLabel)
    {
        Unsubscribe();
        source = controller;
        fill = airFill;
        trail = damageTrail;
        shell = background;
        percentage = valueLabel;
        status = statusLabel;
        if (isActiveAndEnabled) Subscribe();
        Refresh();
    }

    private void OnEnable() { Subscribe(); Refresh(); }
    private void OnDisable() => Unsubscribe();
    private void Subscribe()
    {
        if (source == null) return;
        source.AirChanged -= HandleAirChanged;
        source.AirChanged += HandleAirChanged;
    }
    private void Unsubscribe()
    {
        if (source != null) source.AirChanged -= HandleAirChanged;
    }
    private void Refresh()
    {
        if (source == null) return;
        target = displayed = trailing = Mathf.Clamp01(source.NormalizedAir);
        trailDelay = 0f;
        Draw();
    }
    private void HandleAirChanged(float current, float maximum)
    {
        float next = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
        if (next < target - .001f)
        {
            trailing = Mathf.Max(trailing, displayed);
            trailDelay = .3f;
        }
        else if (next > target) trailing = Mathf.Max(trailing, next);
        if (next > 0f && next <= .25f && target > .25f && Time.unscaledTime >= nextWarning)
        {
            GameAudioController.PlayLowAir();
            nextWarning = Time.unscaledTime + 5f;
        }
        target = next;
        if (target <= .25f)
        {
            displayed = trailing = target;
            trailDelay = 0f;
        }
        Draw();
    }
    private void Update()
    {
        displayed = Mathf.Lerp(displayed, target, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        if (Mathf.Abs(displayed - target) < .001f) displayed = target;
        trailDelay = Mathf.Max(0f, trailDelay - Time.unscaledDeltaTime);
        if (trailDelay <= 0f) trailing = Mathf.MoveTowards(trailing, target, Time.unscaledDeltaTime * .55f);
        Draw();
    }
    private void Draw()
    {
        bool low = target <= .25f;
        if (fill != null)
        {
            fill.fillAmount = displayed;
            fill.enabled = displayed > .001f;
            // The approved tube sprite already carries its mint shading and
            // specular highlights. Keep its colors intact during normal play.
            fill.color = low ? new Color(1f, .62f, .48f) : Color.white;
        }
        if (trail != null)
        {
            trail.fillAmount = Mathf.Max(trailing, displayed);
            trail.enabled = trailing > .001f;
        }
        int percent = target <= 0f ? 0 : Mathf.Max(1, Mathf.RoundToInt(target * 100f));
        if (percentage != null) percentage.text = percent + "%";
        if (status != null)
        {
            status.text = low ? "LOW AIR" : "AIR";
            status.color = low ? new Color(1f, .56f, .42f) : new Color(.67f, .91f, 1f);
        }
        if (shell != null)
        {
            float pulse = low ? .08f + .06f * (1f + Mathf.Sin(Time.unscaledTime * 7f)) : 0f;
            shell.color = new Color(.025f + pulse, .075f, .16f, .94f);
        }
    }
}
