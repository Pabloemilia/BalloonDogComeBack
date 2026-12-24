using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A single camera-facing ribbon batch for the nine tails and two ears.
internal sealed class NinetailFire
{
    const int Segments = 10;
    static readonly int Flow = Shader.PropertyToID("_Flow");
    readonly List<Renderer> originals = new List<Renderer>(11);
    readonly Mesh mesh;
    readonly Material material;
    readonly GameObject holder;
    readonly Transform skinRoot;
    readonly List<Vector3> anchorVertices;
    Vector2 wind;
    float clock;

    public NinetailFire(Transform skin)
    {
        var shader = Resources.Load<Shader>("NinetailFire");
        if (!shader || !shader.isSupported) return;
        foreach (var r in skin.GetComponentsInChildren<MeshRenderer>())
            if (r.name.EndsWith("_SpiritFlame", System.StringComparison.Ordinal))
                originals.Add(r);
        if (originals.Count == 0) return;

        var points = new List<Vector3>();
        var data = new List<Vector4>();
        var indices = new List<int>();
        float scale = Mathf.Abs(skin.lossyScale.y);
        if (scale < .00001f) return;
        float maxHeight = 0;
        for (int i = 0; i < originals.Count; i++)
        {
            var bounds = originals[i].bounds;
            var foot = skin.InverseTransformPoint(bounds.center - Vector3.up * bounds.extents.y);
            float height = bounds.size.y / scale;
            maxHeight = Mathf.Max(height, maxHeight);
            // The last disconnected quad is an ember, animated by the same shader.
            for (int j = 0; j <= Segments + 2; j++)
            {
                int v = points.Count;
                float y = j <= Segments ? (float)j / Segments : j - Segments + 1;
                for (int side = -1; side <= 1; side += 2)
                {
                    points.Add(foot);
                    data.Add(new Vector4(side, y, height, i * 2.39996f));
                }
                if (j == 0 || j == Segments + 1) continue;
                indices.Add(v-2); indices.Add(v); indices.Add(v-1);
                indices.Add(v-1); indices.Add(v); indices.Add(v+1);
            }
        }
        mesh = new Mesh { name = "Ninetail fire ribbons" };
        mesh.SetVertices(points);
        mesh.SetUVs(0, data);
        mesh.SetTriangles(indices, 0);
        var box = mesh.bounds;
        box.Expand(maxHeight * 5);
        mesh.bounds = box;
        mesh.MarkDynamic();
        skinRoot = skin;
        anchorVertices = points;
        material = new Material(shader);
        holder = new GameObject("Ninetail fire", typeof(MeshFilter), typeof(MeshRenderer));
        holder.layer = skin.gameObject.layer;
        holder.transform.SetParent(skin, false);
        holder.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = holder.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        foreach (var r in originals) r.forceRenderingOff = true;
    }

    // During launch the ears and all nine tails can turn independently of the torso.
    public void FollowAnchors()
    {
        if (!mesh || !skinRoot) return;
        int count = (Segments + 3) * 2;
        for (int i = 0; i < originals.Count; i++)
        {
            Bounds b = originals[i].bounds;
            Vector3 foot = skinRoot.InverseTransformPoint(b.center - Vector3.up * b.extents.y);
            for (int j = 0; j < count; j++) anchorVertices[i * count + j] = foot;
        }
        mesh.SetVertices(anchorVertices, 0, anchorVertices.Count, MeshUpdateFlags.DontRecalculateBounds);
    }

    public void Tick(float side, float forward, float dt)
    {
        if (!material) return;
        clock += dt;
        var target = new Vector2(-Mathf.Clamp(side / 8f, -1, 1) * .68f,
            -Mathf.Clamp01(forward / 14f) * .9f);
        wind = Vector2.Lerp(wind, target, 1 - Mathf.Exp(-9 * dt));
        material.SetVector(Flow, new Vector4(wind.x, wind.y, clock, 0));
    }

    public void Release()
    {
        if (holder)
        {
            foreach (var r in originals) if (r) r.forceRenderingOff = false;
            holder.SetActive(false);
            Object.Destroy(holder);
        }
        if (mesh) Object.Destroy(mesh);
        if (material) Object.Destroy(material);
    }
}
