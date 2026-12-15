using UnityEngine;

// One scene-local emitter shared by both course types.
public sealed class AirRush : MonoBehaviour
{
    static AirRush instance;
    readonly ParticleSystem.Particle[] dots = new ParticleSystem.Particle[64];
    ParticleSystem emitter;
    Transform target;
    Material foam;

    public static void Play(Vector3 origin, Transform dog)
    {
        if (!instance)
        {
            instance = new GameObject("Air Rush").AddComponent<AirRush>();
            instance.Build();
        }
        instance.target = dog;
        for (int i = 0; i < 9; i++)
        {
            float angle = i * Mathf.PI * 2 / 9;
            instance.emitter.Emit(new ParticleSystem.EmitParams {
                position = origin,
                velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 2.6f,
                startLifetime = .34f + .025f * (i % 3),
                startSize = .065f + .014f * (i % 3)
            }, 1);
        }
    }

    void Build()
    {
        emitter = gameObject.AddComponent<ParticleSystem>();
        emitter.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = emitter.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = dots.Length;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var emission = emitter.emission;
        emission.enabled = false;
        var shape = emitter.shape;
        shape.enabled = false;
        var size = emitter.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0,1,1,0));
        var r = GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        foam = new Material(Resources.Load<Shader>("ScarletAir"));
        foam.SetFloat("_Pearl", 1);
        r.sharedMaterial = foam;
        emitter.Play();
    }

    void LateUpdate()
    {
        if (!target || emitter.particleCount == 0) return;
        int count = emitter.GetParticles(dots);
        for (int i = 0; i < count; i++)
        {
            ref var dot = ref dots[i];
            if (dot.startLifetime - dot.remainingLifetime < .09f) continue;
            dot.velocity = Vector3.zero;
            dot.position = Vector3.Lerp(dot.position, target.position + Vector3.up * .3f,
                1.6f * Time.deltaTime / Mathf.Max(.001f, dot.remainingLifetime));
        }
        emitter.SetParticles(dots, count);
    }

    void OnDestroy() { if (foam) Destroy(foam); }
}
