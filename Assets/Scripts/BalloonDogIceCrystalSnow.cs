using UnityEngine;
using UnityEngine.Rendering;

internal static class BalloonDogIceCrystalSnow
{
    private static readonly Vector2[] Corners =
    {
        new Vector2(-1f, -1f), new Vector2(1f, -1f),
        new Vector2(1f, 1f), new Vector2(-1f, 1f)
    };

    private static Mesh snowMesh;
    private static Material snowMaterial;

    public static void Create(Transform parent)
    {
        if (snowMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("BalloonDogIceCrystalSnow");
            if (shader == null || !shader.isSupported)
                return;

            snowMaterial = new Material(shader) { name = "Ice Crystal Snow" };
        }

        snowMesh ??= BuildBillboards(false);
        GameObject snow = new GameObject("Ice Crystal Falling Snow", typeof(MeshFilter), typeof(MeshRenderer));
        snow.layer = parent.gameObject.layer;
        snow.transform.SetParent(parent, false);
        snow.GetComponent<MeshFilter>().sharedMesh = snowMesh;

        MeshRenderer renderer = snow.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = snowMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    public static Mesh BuildHaloMesh() => BuildBillboards(true);

    private static Mesh BuildBillboards(bool halo)
    {
        const int armCount = 6;
        int count = halo ? armCount + 1 : armCount;
        Vector3[] origins = new Vector3[count * 4];
        Vector2[] uv = new Vector2[origins.Length];
        Vector2[] settings = new Vector2[origins.Length];
        int[] indices = new int[count * 6];

        for (int index = 0; index < count; index++)
        {
            float angle = index * Mathf.PI / 3f;
            Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            Vector3 origin;
            Vector2 sizeAndPhase;
            if (halo)
            {
                bool center = index == 0;
                origin = center ? new Vector3(0f, .69f, 0f) : radial * 1.459f + Vector3.up * .47f;
                // Index zero is the core. Offset the other angles to cover all six tips.
                sizeAndPhase = new Vector2(center ? .30f : .123f, index);
            }
            else
            {
                origin = radial * (.40f + .12f * (index % 3)) + Vector3.up * .44f;
                sizeAndPhase = new Vector2(.053f + .010f * (index % 3), (index * 5 % armCount) / (float)armCount);
            }

            int firstVertex = index * 4;
            for (int corner = 0; corner < Corners.Length; corner++)
            {
                origins[firstVertex + corner] = origin;
                uv[firstVertex + corner] = Corners[corner];
                settings[firstVertex + corner] = sizeAndPhase;
            }

            int firstIndex = index * 6;
            indices[firstIndex] = firstVertex;
            indices[firstIndex + 1] = firstVertex + 1;
            indices[firstIndex + 2] = firstVertex + 2;
            indices[firstIndex + 3] = firstVertex;
            indices[firstIndex + 4] = firstVertex + 2;
            indices[firstIndex + 5] = firstVertex + 3;
        }

        Mesh mesh = new Mesh
        {
            name = halo ? "Ice Crystal Halos" : "Ice Crystal Snowflakes",
            vertices = origins,
            uv = uv,
            uv2 = settings,
            triangles = indices,
            // The shaders expand and move each quad beyond its original vertices.
            bounds = new Bounds(Vector3.zero, new Vector3(3.6f, 3.6f, 3.6f))
        };
        mesh.UploadMeshData(true);
        return mesh;
    }
}
