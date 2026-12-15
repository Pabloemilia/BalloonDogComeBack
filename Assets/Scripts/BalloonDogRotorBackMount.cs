using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Fit after the skin size, grounding and locomotion transforms have settled.
[DefaultExecutionOrder(32200)]
internal sealed class BalloonDogRotorBackMount : MonoBehaviour
{
    private const float StemRadius = .063f;
    // Arlecchino's original connector length at full skin size.
    private const float StemLength = .493f;
    private const float RotorOverlap = .026f;
    private const float BackOverlap = .038f;
    private static Mesh connectorMesh;
    private BalloonSizeController sizeController;
    private Transform skin;
    private Transform anchorFrame;
    private Vector3 localBack;
    private Transform connector;
    private Vector3 mountBase;
    private Material mountMaterial;

    private void Awake() => sizeController = GetComponentInParent<BalloonSizeController>();

    public void Configure(Transform activeSkin, Vector3 basePoint, Material material)
    {
        if (skin != activeSkin)
        {
            skin = activeSkin;
            anchorFrame = null;
        }

        mountBase = basePoint;
        mountMaterial = material;
        if (connector == null && mountMaterial != null)
        {
            CreateConnector();
        }
    }

    public void ForgetConnector() => connector = null;

    private void LateUpdate()
    {
        Transform parent = transform.parent;
        float ratio = sizeController != null
            ? sizeController.VisibleSizeRatio
            : 1f;
        transform.localScale = Vector3.one * ratio;
        if (skin == null || parent == null || connector == null)
        {
            return;
        }
        if (anchorFrame == null)
        {
            BindBack(parent);
        }
        if (anchorFrame == null)
        {
            return;
        }

        Vector3 back = parent.InverseTransformPoint(anchorFrame.TransformPoint(localBack));
        // The attachment point is in player space, the stem and hub are in rotor space.
        Vector3 offset = Vector3.up * (StemLength - RotorOverlap - BackOverlap) - mountBase;
        transform.localPosition = back + offset * ratio;
        connector.localPosition = mountBase + Vector3.up * RotorOverlap;
        connector.localScale = new Vector3(StemRadius, StemLength, StemRadius);
    }

    private void BindBack(Transform parent)
    {
        Renderer[] skinRenderers = skin.GetComponentsInChildren<Renderer>(true);
        List<Renderer> body = new List<Renderer>();
        Bounds whole = default;
        Bounds torso = default;
        bool hasWhole = false;
        bool hasTorso = false;
        foreach (Renderer item in skinRenderers)
        {
            if (!IsVisible(item))
            {
                continue;
            }
            Bounds bounds = ToBounds(item, parent);
            AddBounds(ref whole, ref hasWhole, bounds);
            if (IsTorso(item.name))
            {
                body.Add(item);
                AddBounds(ref torso, ref hasTorso, bounds);
            }
        }
        if (!hasWhole)
        {
            return;
        }

        Transform spine = null;
        if (!hasTorso)
        {
            SkinnedMeshRenderer rig = skin.GetComponentInChildren<SkinnedMeshRenderer>();
            if (rig != null)
            {
                Vector3 hips = Vector3.zero;
                int count = 0;
                foreach (Transform bone in rig.bones)
                {
                    if (bone == null) continue;
                    if (bone.name.Equals("spine", StringComparison.OrdinalIgnoreCase)) spine = bone;
                    if (bone.name.EndsWith("_Upper", StringComparison.OrdinalIgnoreCase) &&
                        (bone.name.StartsWith("Front", StringComparison.OrdinalIgnoreCase) ||
                         bone.name.StartsWith("Back", StringComparison.OrdinalIgnoreCase) ||
                         bone.name.StartsWith("Rear", StringComparison.OrdinalIgnoreCase)))
                    {
                        hips += parent.InverseTransformPoint(bone.position);
                        count++;
                    }
                }
                Vector3 support = count > 0 ? hips / count :
                    spine != null ? parent.InverseTransformPoint(spine.position) : whole.center;
                torso = new Bounds(support, Vector3.zero);
                body.Add(rig);
            }
            else
            {
                torso = whole;
                body.AddRange(skinRenderers);
            }
        }

        Vector3 back = torso.center;
        float maxY = hasTorso ? torso.max.y + .012f :
            Mathf.Min(whole.min.y + whole.size.y * .78f, torso.center.y + whole.size.y * .32f);
        float minY = hasTorso ? torso.center.y - torso.extents.y * .10f :
            Mathf.Max(whole.min.y + whole.size.y * .39f, torso.center.y - whole.size.y * .06f);
        float surface = float.NegativeInfinity;
        foreach (Renderer part in body)
        {
            if (IsVisible(part))
            {
                surface = Mathf.Max(surface, SampleSurface(part, parent, back, minY, maxY));
            }
        }
        back.y = !float.IsNegativeInfinity(surface) ? surface :
            hasTorso ? torso.max.y : Mathf.Min(maxY, Mathf.Max(minY, torso.center.y + whole.size.y * .11f));
        anchorFrame = spine != null ? spine : skin;
        localBack = anchorFrame.InverseTransformPoint(parent.TransformPoint(back));
    }

    private static bool IsTorso(string name) =>
        name.Equals("torso_balloon", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Body_Main", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Body_TopColorPanel", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Body_BottomColorPanel", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("Body_Main_", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("BodyBand_", StringComparison.OrdinalIgnoreCase);

    private static bool IsVisible(Renderer item) =>
        item != null && item.enabled && item.gameObject.activeInHierarchy &&
        (item is MeshRenderer || item is SkinnedMeshRenderer);

    private static void AddBounds(ref Bounds combined, ref bool hasBounds, Bounds next)
    {
        if (hasBounds) combined.Encapsulate(next);
        else
        {
            combined = next;
            hasBounds = true;
        }
    }

    private static Bounds ToBounds(Renderer item, Transform parent)
    {
        Bounds bounds = item.localBounds;
        Matrix4x4 matrix = parent.worldToLocalMatrix * item.localToWorldMatrix;
        Vector3 e = bounds.extents;
        Vector3 x = matrix.MultiplyVector(new Vector3(e.x, 0f, 0f));
        Vector3 y = matrix.MultiplyVector(new Vector3(0f, e.y, 0f));
        Vector3 z = matrix.MultiplyVector(new Vector3(0f, 0f, e.z));
        Vector3 extents = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
            Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
            Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
        return new Bounds(matrix.MultiplyPoint3x4(bounds.center), extents * 2f);
    }

    private static float SampleSurface(Renderer renderer, Transform parent, Vector3 position, float minY, float maxY)
    {
        Mesh baked = null;
        Mesh mesh;
        if (renderer is SkinnedMeshRenderer rig)
        {
            baked = new Mesh();
            rig.BakeMesh(baked, true);
            mesh = baked;
        }
        else
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            mesh = filter != null ? filter.sharedMesh : null;
        }
        if (mesh == null || !mesh.isReadable)
        {
            if (baked != null) Destroy(baked);
            return float.NegativeInfinity;
        }

        Matrix4x4 matrix = parent.worldToLocalMatrix * renderer.localToWorldMatrix;
        Vector3[] vertices = mesh.vertices;
        for (int index = 0; index < vertices.Length; index++)
        {
            vertices[index] = matrix.MultiplyPoint3x4(vertices[index]);
        }
        int[] triangles = mesh.triangles;
        float best = float.NegativeInfinity;
        for (int triangle = 0; triangle < triangles.Length; triangle += 3)
        {
            Vector3 a = vertices[triangles[triangle]];
            Vector3 b = vertices[triangles[triangle + 1]];
            Vector3 c = vertices[triangles[triangle + 2]];
            if (TrySurfaceY(position, a, b, c, out float y) && y >= minY && y <= maxY)
            {
                best = Mathf.Max(best, y);
            }
        }
        if (baked != null) Destroy(baked);
        return best;
    }

    private static bool TrySurfaceY(Vector3 point, Vector3 a, Vector3 b, Vector3 c, out float y)
    {
        y = 0f;
        Vector3 u = b - a, v = c - a, offset = point - a;
        float determinant = u.x * v.z - u.z * v.x;
        if (Mathf.Abs(determinant) < 1e-8f) return false;

        float s = (offset.x * v.z - offset.z * v.x) / determinant;
        float t = (u.x * offset.z - u.z * offset.x) / determinant;
        if (s < -.0001f || t < -.0001f || s + t > 1.0001f) return false;

        y = a.y + u.y * s + v.y * t;
        return true;
    }

    private void CreateConnector()
    {
        if (connectorMesh == null) connectorMesh = BuildConnectorMesh();
        GameObject tube = new GameObject("Rotor Back Connection", typeof(MeshFilter), typeof(MeshRenderer));
        tube.layer = gameObject.layer;
        connector = tube.transform;
        connector.SetParent(transform, false);
        tube.GetComponent<MeshFilter>().sharedMesh = connectorMesh;
        MeshRenderer renderer = tube.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mountMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = false;
    }

    private static Mesh BuildConnectorMesh()
    {
        const int sides = 16;
        float[] heights = { 0f, -.08f, -.83f, -.96f, -1f };
        float[] radii = { .88f, 1f, 1f, 1.28f, .93f };
        Vector3[] points = new Vector3[heights.Length * sides + 2];
        int[] faces = new int[(heights.Length - 1) * sides * 6 + sides * 6];
        int cursor = 0;
        for (int ring = 0; ring < heights.Length; ring++)
        {
            for (int side = 0; side < sides; side++)
            {
                float a = side * (2f * Mathf.PI / sides);
                int index = ring * sides + side;
                points[index] = new Vector3(Mathf.Cos(a) * radii[ring], heights[ring], Mathf.Sin(a) * radii[ring]);
                if (ring == heights.Length - 1) continue;
                int next = ring * sides + (side + 1) % sides;
                faces[cursor++] = index;
                faces[cursor++] = next;
                faces[cursor++] = index + sides;
                faces[cursor++] = next;
                faces[cursor++] = next + sides;
                faces[cursor++] = index + sides;
            }
        }
        int top = points.Length - 2, bottom = points.Length - 1;
        points[bottom] = Vector3.down;
        for (int side = 0; side < sides; side++)
        {
            int next = (side + 1) % sides, last = (heights.Length - 1) * sides;
            faces[cursor++] = top;
            faces[cursor++] = next;
            faces[cursor++] = side;
            faces[cursor++] = bottom;
            faces[cursor++] = last + side;
            faces[cursor++] = last + next;
        }
        Mesh mesh = new Mesh { name = "Rotor Back Mount Tube", vertices = points, triangles = faces };
        mesh.RecalculateNormals();
        mesh.UploadMeshData(true);
        return mesh;
    }
}
