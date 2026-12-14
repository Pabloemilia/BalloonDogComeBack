using UnityEngine;

/// <summary>
/// Separate music and effects playback, plus nearby obstacle sounds.
/// </summary>
public sealed class GameAudioController : MonoBehaviour
{
    private static GameAudioController instance;
    private AudioSource source;
    private AudioClip pickupClip;
    private AudioClip hitClip;
    private AudioClip transformClip;
    private AudioClip glideExitClip;
    private AudioSource music;
    private AudioClip impactClip;
    private AudioClip flameClip;
    private readonly AudioSource[] impactVoices = new AudioSource[4];
    private int nextImpactVoice;
    private static bool effectsEnabled = true;
    private static float musicPosition;
    private AudioClip deathClip;
    private AudioSource menuSource;
    private AudioClip menuClick;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        source = gameObject.GetComponent<AudioSource>();
        if (source == null)
        {
            source = gameObject.AddComponent<AudioSource>();
        }
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        menuSource = gameObject.AddComponent<AudioSource>();
        menuSource.playOnAwake = false;
        menuSource.spatialBlend = 0f;
        menuSource.ignoreListenerPause = true;
        menuClick = BuildMenuClick();

        pickupClip = LoadClip("AirPickup");
        impactClip = LoadClip("TrapImpact");
        flameClip = LoadClip("FlameLoop");
        glideExitClip = LoadClip("GlideExit");
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.clip = LoadClip("CloudTrack");
        SetMix(PlayerPrefs.GetInt("BalloonDog.SoundEnabled",1) != 0,
            PlayerPrefs.GetFloat("BalloonDog.MasterVolume",.85f));
        if (music.clip != null)
        {
            music.time = Mathf.Repeat(musicPosition,music.clip.length);
            music.Play();
        }
        hitClip = BuildTone("Hit", 120f, 0.16f, 0.24f, 0.55f);
        transformClip = BuildTone("Transform", 320f, 0.2f, 0.2f, 1.8f);
        deathClip = BuildPop();
    }

    public static void PlayPickup() => Play(instance != null ? instance.pickupClip : null, 0.65f);
    public static void PlayHit() => Play(instance != null ? instance.hitClip : null, 0.75f);
    public static void PlayTransform() => Play(instance != null ? instance.transformClip : null, 0.65f);
    public static void PlayGlideExit() => Play(instance != null ? instance.glideExitClip : null, .62f);
    public static void PlayDeath() => Play(instance != null ? instance.deathClip : null, .65f);

    public static void PlayMenuClick()
    {
        if (WorldEffectsEnabled) instance.menuSource.PlayOneShot(instance.menuClick, .42f);
    }

    private static AudioClip LoadClip(string name) => Resources.Load<AudioClip>("BalloonDogAudio/" + name);

    public static void SetMix(bool soundEnabled, float musicVolume)
    {
        effectsEnabled = soundEnabled;
        if (instance == null) return;
        instance.source.mute = !soundEnabled;
        foreach (AudioSource voice in instance.impactVoices)
            if (voice != null) voice.mute = !soundEnabled;
        if (instance.music != null) instance.music.volume = .20f * Mathf.Clamp01(musicVolume);
    }

    public static bool WorldEffectsEnabled => effectsEnabled && instance != null;

    public static void PlayTrapImpact(Vector3 position)
    {
        if (!WorldEffectsEnabled || instance.impactClip == null || !IsNearCamera(position,25f)) return;
        int slot = instance.nextImpactVoice;
        instance.nextImpactVoice = (slot + 1) % instance.impactVoices.Length;
        AudioSource voice = instance.impactVoices[slot];
        if (voice == null)
        {
            var emitter = new GameObject("TrapImpactAudio");
            emitter.transform.SetParent(instance.transform,false);
            voice = CreateWorldEmitter(emitter,25f);
            instance.impactVoices[slot] = voice;
        }
        voice.transform.position = position;
        voice.clip = instance.impactClip;
        voice.volume = .74f;
        voice.Play();
    }

    public static bool IsNearCamera(Vector3 position, float distance)
    {
        Camera listener = Camera.main;
        return listener != null && (listener.transform.position - position).sqrMagnitude <= distance * distance;
    }

    public static AudioSource CreateFlameEmitter(GameObject nozzle)
    {
        if (instance == null || instance.flameClip == null) return null;
        AudioSource emitter = CreateWorldEmitter(nozzle,23f);
        emitter.clip = instance.flameClip;
        emitter.loop = true;
        emitter.volume = 0f;
        return emitter;
    }

    private static AudioSource CreateWorldEmitter(GameObject owner, float distance)
    {
        AudioSource emitter = owner.AddComponent<AudioSource>();
        emitter.playOnAwake = false;
        emitter.spatialBlend = 1f;
        emitter.dopplerLevel = 0f;
        emitter.minDistance = 5f;
        emitter.maxDistance = distance;
        emitter.rolloffMode = AudioRolloffMode.Linear;
        return emitter;
    }

    private static AudioClip BuildPop()
    {
        const int rate = 22050;
        var samples = new float[(int)(rate * .13f)];
        var random = new System.Random(19);
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / samples.Length;
            float envelope = Mathf.Min(1f, t * 50f) * (1f - t) * (1f - t);
            samples[i] = ((float)random.NextDouble() * 2f - 1f) * envelope * .35f;
        }
        AudioClip clip = AudioClip.Create("BalloonPop", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip BuildMenuClick()
    {
        const int rate = 22050;
        var samples = new float[Mathf.RoundToInt(rate * .042f)];
        var noise = new System.Random(41);
        float filtered = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / rate;
            filtered = Mathf.Lerp(filtered, (float)noise.NextDouble() * 2f - 1f, .38f);
            float envelope = Mathf.Min(1f, time / .004f) * Mathf.Pow(1f - (float)i / samples.Length, 3f);
            float tick = Mathf.Sin(time * 950f * Mathf.PI * 2f) * .25f;
            samples[i] = (filtered * .55f + tick) * envelope;
        }
        AudioClip clip = AudioClip.Create("Menu Click", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public static void SetPaused(bool paused)
    {
        AudioListener.pause = paused;
    }

    private static void Play(AudioClip clip, float volume)
    {
        if (WorldEffectsEnabled && instance.source != null && clip != null)
        {
            instance.source.PlayOneShot(clip, volume);
        }
    }

    private static AudioClip BuildTone(
        string clipName,
        float frequency,
        float duration,
        float volume,
        float frequencyEndMultiplier)
    {
        const int sampleRate = 22050;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float normalized = i / (float)sampleCount;
            float currentFrequency = Mathf.Lerp(frequency, frequency * frequencyEndMultiplier, normalized);
            float envelope = Mathf.Sin(normalized * Mathf.PI) * (1f - normalized * 0.35f);
            samples[i] = Mathf.Sin(t * currentFrequency * Mathf.PI * 2f) * volume * envelope;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }

        AudioListener.pause = false;
        if (music != null && music.clip != null) musicPosition = music.time;
        if (hitClip != null) Destroy(hitClip);
        if (transformClip != null) Destroy(transformClip);
        if (deathClip != null) Destroy(deathClip);
        if (menuClick != null) Destroy(menuClick);
        instance = null;
    }
}
