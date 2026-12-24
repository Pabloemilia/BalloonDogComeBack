using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.IO;
using static UnityEngine.Mathf;
using static UnityEngine.Object;

// Local, visual-only throw. The tiny final glint is projected independently of the far clip plane.
internal sealed class RunIntroThrow
{
    const float BurstTime = 1.8f;
    readonly Camera cam;
    readonly Vector3 origin;
    float horizonLift;
    readonly Transform bone;
    readonly GameObject fx;
    readonly Mesh fxMesh;
    readonly Material gold, glow;
    readonly Quaternion release = Quaternion.Euler(-13, -54, 40);
    readonly Vector3 axis;
    readonly List<Vector3> points = new List<Vector3>(780);
    readonly List<Color> colors = new List<Color>(780);
    readonly List<int> inds = new List<int>(2400);
    const int SamplesPerSecond = 60;
    readonly Vector2[] positions = new Vector2[CeilToInt(StartCountdownController.Duration * SamplesPerSecond) + 1];
    int lastIndex = -1;
    float fxDepth, width;
    static Mesh model;

    // Blender export: two indexed pieces (body and raised paw). Share one draw call.
    static Mesh ReadBone()
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var stamp = new List<Color32>();
        var triangles = new List<int>();
        var file = Resources.Load<TextAsset>("RunIntro/GoldenBone");
        using var reader = new BinaryReader(new MemoryStream(file.bytes));
        Vector3 ReadVector() => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        for (int part = 0; part < 2; part++)
        {
            int count = reader.ReadInt32(), indices = reader.ReadInt32(), offset = vertices.Count;
            for (int k = 0; k < count; k++)
            {
                vertices.Add(ReadVector());
                normals.Add(ReadVector());
                stamp.Add(part == 0 ? Color.black : Color.white);
            }
            for (int k = 0; k < indices; k++)
                triangles.Add(offset + reader.ReadInt32());
        }
        var mesh = new Mesh { name = "Golden balloon bone" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetColors(stamp);
        mesh.SetTriangles(triangles, 0);
        mesh.UploadMeshData(true);
        return mesh;
    }

    static GameObject Make(string name, Mesh mesh, Material material)
    {
        var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        obj.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return obj;
    }

    internal RunIntroThrow(Camera camera, Vector3 start)
    {
        cam = camera;
        origin = start;
        if (model == null)
            model = ReadBone();
        gold = new Material(Resources.Load<Shader>("RunIntro/Gold"));
        glow = new Material(Resources.Load<Shader>("RunIntro/Glint"));
        bone = Make("Golden bone", model, gold).transform;
        bone.localScale = Vector3.one * .302f;
        axis = Vector3.ProjectOnPlane(new Vector3(.47f, .72f, -.66f), release * Vector3.right).normalized;
        fxMesh = new Mesh { name = "Throw glints" };
        fxMesh.MarkDynamic();
        fx = Make("Throw glints", fxMesh, glow);
    }

    // A high pendulum can obscure the flash from the chase camera. Measure once
    // per run, before the camera swings behind the dog. Keep the center lane.
    internal void ClearObstacle(Bounds bounds)
    {
        if (bounds.min.x > .45f || bounds.max.x < -.45f) return;
        float depth = bounds.min.z - origin.z;
        if (depth <= 0) return;
        // Approximate the chase camera at the end of the throw, with headroom
        // for the four points of the star. Low obstacles leave the arc alone.
        const float cameraHeight = 2.99f;
        float topSlope = (bounds.max.y - origin.y - cameraHeight) / Max(12f, depth - 2f);
        horizonLift = Max(horizonLift, Min(.12f, topSlope + .022f - .031f));
    }

    internal void Dispose()
    {
        if (bone != null)
        {
            bone.gameObject.SetActive(false);
            Destroy(bone.gameObject);
        }
        if (fx != null)
        {
            fx.SetActive(false);
            Destroy(fx);
        }
        Destroy(fxMesh);
        Destroy(gold);
        Destroy(glow);
    }

    static float E(float a, float b, float t) => SmoothStep(0, 1, InverseLerp(a, b, t));
    float Rush(float t) => Pow(Max(0, (t - .65f) / .75f), 5) / (1 + 14 * Pow(Max(0, t - 1.065f), 2));
    internal Vector3 Fly(float t)
    {
        t = Min(t, BurstTime);
        float boost = 123f * Rush(t) + 750f * Pow(InverseLerp(1.025f, BurstTime, t), 8);
        float depth = -1.05f + 4.8f * t + 1.9f * t * t + boost;
        float rise = .74f + 3.65f * t - 2.42f * t * t + 2.05f * Pow(Max(0, t - .68f), 2)
           + .42f * E(.5f, .945f, t) + .30f * E(.6f, .9f, t) + 2.98f * E(.927f, 1.48f, t) + .041f * boost
           + .055f * (boost + 5 * E(.69f, 1.16f, t)) - .045f * boost * E(1.16f, 1.45f, t);
        // Flatten the arc over the center lane as the accelerating bone recedes.
        float slope = .126f - .151f * (t - 1.17f);
        rise = Lerp(rise, 2.31f + depth * slope, E(1.08f, 1.38f, t));
        rise += depth * horizonLift * (.38f * E(.84f, 1.14f, t) + .62f * E(1.15f, BurstTime, t));
        // Clear the hammer through the pullback, without changing the distant flash.
        rise += .43f * E(.46f, .84f, t) + .24f * E(.84f, .978f, t) - .47f * E(.98f, 1.17f, t) - .2f * E(1.16f, 1.32f, t);
        return new Vector3(0, origin.y + rise, origin.z + depth);
    }

    void Point(Vector2 pt, Color col)
    {
        points.Add(cam.ViewportToWorldPoint(new Vector3(pt.x / width, pt.y / 1280, fxDepth)));
        colors.Add(col);
    }
    void Tri(int a, int b, int c)
    {
        inds.Add(a);
        inds.Add(b);
        inds.Add(c);
    }
    Vector2 Dir(float a) => new Vector2(Cos(a), Sin(a));
    Color amber = new Color(1, .48f, .015f), light = new Color(1, .90f, .23f), white = new Color(1, 1, .91f);
    Color Alpha(Color col, float a)
    {
        col.a = a;
        return col;
    }
    void Halo(Vector2 center, float radius, Color color)
    {
        int start = points.Count;
        Point(center, color);
        for (int k = 0; k <= 32; k++)
        {
            Point(center + radius * Dir(k * PI / 16), Alpha(color, 0));
            if (k > 0)
                Tri(start, start + k, start + k + 1);
        }
    }
    void Gleam(Vector2 center, float radius, float angle, float a)
    {
        if (radius < .4f)
            return;
        Halo(center, radius * .60f, Alpha(amber, .16f * a));
        for (int layer = 0; layer < 2; layer++)
        {
            int start = points.Count;
            Point(center, Alpha(white, a));
            for (int k = 0; k <= 16; k++)
            {
                float len = k % 4 == 0 ? (k % 8 == 0 ? .77f : 1f) : k % 2 == 0 ? .165f : .246f;
                len *= layer == 0 ? 1f : k % 4 == 0 ? .85f : .68f;
                Point(center + Dir(k * PI / 8 + angle) * radius * len, Alpha(layer == 0 ? amber : white, a));
                if (k > 0)
                    Tri(start, start + k, start + k + 1);
            }
        }
    }
    Vector2 Sample(float index)
    {
        index = Clamp(index, 0, lastIndex);
        return Vector2.Lerp(positions[FloorToInt(index)], positions[CeilToInt(index)], index % 1);
    }

    internal void Draw(float t)
    {
        width = 1280 * cam.aspect;
        bone.position = Fly(t);
        var vp = cam.WorldToViewportPoint(bone.position);
        bone.rotation = Quaternion.AngleAxis(311 * t + 120 * Rush(t), axis) * release * Quaternion.AngleAxis(51 * t, Vector3.right);
        bone.gameObject.SetActive(t < BurstTime && vp.z < cam.farClipPlane);
        var at = new Vector2(vp.x * width, vp.y * 1280);
        // Resample the trail by time instead of relying on the device frame rate.
        float i = t * SamplesPerSecond;
        int index = CeilToInt(i);
        var from = lastIndex < 0 ? at : positions[lastIndex];
        for (int j = lastIndex + 1; j < index; j++)
            positions[j] = Vector2.Lerp(from, at, (j - lastIndex) / (float)(index - lastIndex));
        lastIndex = index;
        positions[index] = at;
        var star = at;
        const float Flash = BurstTime * SamplesPerSecond;
        fxDepth = t < 1.19f ? vp.z + .29f : 10f;
        points.Clear();
        colors.Clear();
        inds.Clear();
        float fade = 1 - E(.24f, .43f, t) + .48f * E(.96f, 1.12f, t) * (1 - E(1.17f, 1.335f, t));
        float tail = Min(i, 7) * Lerp(1, .29f, E(.37f, .9f, t));
        if (i > 1 && fade > 0)
        {
            for (int layer = 0; layer < 3; layer++)
            {
                for (int j = 0; j <= 36; j++)
                {
                    float u = j / 36f, ix = Lerp(i - tail, i, u);
                    var here = Sample(ix);
                    var vec = here - Sample(ix - .3f);
                    var normal = new Vector2(-vec.y, vec.x).normalized;
                    float size = Lerp(.89f, .17f, E(.10f, .72f, t)) - .085f * E(1.04f, 1.34f, t);
                    float wide = (layer == 0 ? 18 : layer == 1 ? 8 : 3.1f) * Pow(u, .78f) * size;
                    var col = Alpha(layer == 0 ? amber : layer == 1 ? light : white, fade * u * (layer == 0 ? .28f : layer == 1 ? .85f : 1));
                    int id = points.Count;
                    Point(here + wide * normal, col);
                    Point(here - wide * normal, col);
                    if (j > 0)
                    {
                        Tri(id - 2, id - 1, id);
                        Tri(id, id - 1, id + 1);
                    }
                }
            }
        }
        if (t > 1.16f && i < Flash)
        {
            float glint = E(1.16f, 1.51f, t);
            float pin = Lerp(3.35f, 1.96f, E(1.4f, BurstTime, t));
            Halo(at, pin * 1.85f, Alpha(amber, .26f * glint));
            Halo(at, pin, Alpha(white, .98f * glint));
            Halo(at, pin * .52f, Alpha(white, glint));
        }
        for (int k = 2; k <= Min(i, Flash - 6); k += 3)
        {
            float age = (i - k) / 15f;
            if (age > 1)
                continue;
            var pt = positions[k] + new Vector2(Sin(23 * k) * 21, -23 * age + Cos(37 * k) * 14) * (1 - .6f * E(.6f, 1.28f, t));
            float rad = Sin(age * PI) * Lerp(8.4f, 2.45f, E(.3f, .85f, t)) * (1 - E(.32f, .47f, t) + E(1.04f, 1.18f, t) * (1 - E(1.20f, 1.36f, t)));
            Gleam(pt, rad, .15f, .95f);
        }
        if (i >= Flash)
        {
            float dt = t - BurstTime;
            float size = (.125f + .875f * E(0, .067f, dt)) * (1 - E(.078f, .279f, dt));
            float alpha = 1 - E(.158f, .273f, dt);
            Halo(star, 21 * size, Alpha(new Color(1, .76f, .09f), alpha * .105f));
            Gleam(star, 15.6f * size, .21f - 1.8f * dt, alpha);
            Halo(star, 3.2f * size, Alpha(white, alpha));
            for (int k = 0; k < 3; k++)
            {
                var pt = star + Dir(PI * 2 / 3 * k + .68f) * (6 + 13 * E(0, .25f, dt));
                Gleam(pt, (k == 1 ? 3.1f : 4.6f) * E(.04f, .116f, dt) * (1 - E(.118f, .24f, dt)), .18f, alpha);
            }
        }
        fxMesh.Clear();
        fxMesh.SetVertices(points);
        fxMesh.SetColors(colors);
        fxMesh.SetTriangles(inds, 0);
    }
}
