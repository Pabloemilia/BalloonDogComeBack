using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(ParticleSystem))]
internal sealed class BalloonDogArlecchinoFallingEmbers : MonoBehaviour
{
    private const float EmissionInterval = .044f;
    private static Material emberMaterial;
    private ParticleSystem embers;
    private Vector3 lastPosition;
    private Vector3 followVelocity;
    private float timeUntilNext;
    private int sequence;

    public static void Attach(Transform rotor)
    {
        if (emberMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("BalloonDogArlecchinoFallingEmber");
            if (shader == null || !shader.isSupported)
            {
                return;
            }
            emberMaterial = new Material(shader) { name = "Arlecchino Fallen Embers" };
        }

        GameObject child = new GameObject("Arlecchino Falling Embers");
        child.SetActive(false);
        child.layer = rotor.gameObject.layer;
        child.transform.SetParent(rotor, false);
        BalloonDogArlecchinoFallingEmbers emitter = child.AddComponent<BalloonDogArlecchinoFallingEmbers>();
        emitter.Configure();
        child.SetActive(true);
    }

    private void Configure()
    {
        embers = GetComponent<ParticleSystem>();
        ParticleSystem.MainModule main = embers.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = 36;
        main.gravityModifier = 2.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);

        ParticleSystem.EmissionModule emission = embers.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = embers.shape;
        shape.enabled = false;

        ParticleSystem.CollisionModule collision = embers.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.quality = ParticleSystemCollisionQuality.High;
        collision.collidesWith = Physics.DefaultRaycastLayers;
        collision.lifetimeLoss = 1f;
        collision.bounce = 0f;
        collision.radiusScale = .23f;

        ParticleSystem.ColorOverLifetimeModule tint = embers.colorOverLifetime;
        tint.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .72f),
                new GradientAlphaKey(0f, 1f) });
        tint.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystemRenderer renderer = GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = emberMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
        });
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        followVelocity = Vector3.zero;
        timeUntilNext = 0f;
        embers.Play();
    }

    private void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;

        Vector3 frameVelocity = Vector3.ProjectOnPlane((transform.position - lastPosition) / delta, Vector3.up);
        lastPosition = transform.position;
        followVelocity = Vector3.Lerp(followVelocity, Vector3.ClampMagnitude(frameVelocity, 18f),
            1f - Mathf.Exp(-9f * delta));
        timeUntilNext -= delta;
        if (timeUntilNext > 0f) return;

        timeUntilNext = Mathf.Max(0f, timeUntilNext + EmissionInterval);
        EmitSpark();
    }

    private void EmitSpark()
    {
        int blade = sequence % 3;
        float seed = Mathf.Repeat(sequence * .618034f, 1f);
        sequence = (sequence + 1) % 3072;
        Quaternion angle = Quaternion.Euler(0f, .86f * Mathf.Rad2Deg + blade * 120f, 0f);
        Vector3 tip = angle * new Vector3(.11f, -.10f, Mathf.Lerp(.91f, 1.09f, seed));
        Vector3 outward = transform.TransformDirection(angle * Vector3.forward);
        Vector3 tangent = Vector3.Cross(Vector3.up, outward);
        ParticleSystem.EmitParams spark = new ParticleSystem.EmitParams
        {
            position = transform.TransformPoint(tip),
            velocity = followVelocity * .74f + outward * (.25f + seed * .65f) -
                tangent * (.22f + seed * .37f) + Vector3.down * (.57f + seed * 1.04f),
            startSize = Mathf.Lerp(.13f, .23f, seed),
            startLifetime = Mathf.Lerp(1.15f, 1.38f, seed),
            startColor = new Color(1f, Mathf.Lerp(.07f, .44f, seed), .12f, 1f)
        };
        embers.Emit(spark, 1);
    }
}
