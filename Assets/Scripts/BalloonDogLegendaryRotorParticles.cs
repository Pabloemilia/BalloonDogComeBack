using UnityEngine;
using UnityEngine.Rendering;

internal static class BalloonDogLegendaryRotorParticles
{
    private static Mesh arlecchinoMesh;
    private static Mesh auroraMesh;
    private static Material arlecchinoMaterial;
    private static Material auroraMaterial;

    public static void Attach(Transform rotor, bool aurora)
    {
        if (!aurora)
        {
            BalloonDogArlecchinoFallingEmbers.Attach(rotor);
        }
        ref Material material = ref (aurora ? ref auroraMaterial : ref arlecchinoMaterial);
        if (material == null)
        {
            Shader shader = Resources.Load<Shader>("BalloonDogLegendaryRotorParticles");
            if (shader == null || !shader.isSupported)
            {
                return;
            }
            material = new Material(shader) { name = aurora ? "Aurora Ice Motes" : "Arlecchino Flying Embers" };
            material.SetFloat("_Aurora", aurora ? 1f : 0f);
        }

        Mesh mesh = aurora ? auroraMesh ??= BuildMesh(true) : arlecchinoMesh ??= BuildMesh(false);
        GameObject particles = new GameObject(material.name, typeof(MeshFilter), typeof(MeshRenderer));
        particles.layer = rotor.gameObject.layer;
        particles.transform.SetParent(rotor, false);
        particles.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = particles.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private static Mesh BuildMesh(bool aurora)
    {
        int bladeCount = aurora ? 4 : 3;
        int perBlade = aurora ? 5 : 12;
        int coreCount = aurora ? 4 : 9;
        int trailCount = bladeCount * perBlade;
        int centerIndex = trailCount + coreCount;
        int count = centerIndex + 1 + (aurora ? 16 : 0);
        Vector3[] positions = new Vector3[count * 4];
        Vector2[] corners = new Vector2[positions.Length];
        Vector2[] settings = new Vector2[positions.Length];
        int[] triangles = new int[count * 6];
        Vector2[] square = { new Vector2(-1f, -1f), new Vector2(1f, -1f),
            new Vector2(1f, 1f), new Vector2(-1f, 1f) };

        for (int item = 0; item < count; item++)
        {
            float seed = Mathf.Repeat((item + .5f) * .618034f, 1f);
            float kind = 0f;
            Vector3 birth;
            if (item < trailCount)
            {
                int blade = item / perBlade;
                float heading = aurora ? 45f + blade * 90f : .27f * Mathf.Rad2Deg + blade * 120f;
                float distance = aurora && blade % 2 != 0 ? .69f : 1f;
                Vector3 tip = aurora ? new Vector3(.31f, .64f, 1.40f * distance) : new Vector3(.58f, .67f, 1.55f);
                birth = Quaternion.Euler(0f, heading, 0f) * tip;
            }
            else if (item < centerIndex)
            {
                kind = 1f;
                float heading = (item - trailCount) * 360f / coreCount;
                birth = Quaternion.Euler(0f, heading, 0f) * new Vector3(0f, .67f, .25f);
            }
            else if (item == centerIndex)
            {
                kind = 2f;
                birth = new Vector3(0f, aurora ? .705f : .75f, 0f);
            }
            else
            {
                kind = 3f;
                int blade = (item - centerIndex - 1) % bladeCount;
                float reach = blade % 2 == 0 ? 1f : .69f;
                Quaternion heading = Quaternion.Euler(0f, 45f + blade * 90f, 0f);
                birth = heading * new Vector3(.22f + seed * .19f, .52f, (.76f + seed * .62f) * reach);
            }

            int first = item * 4;
            for (int corner = 0; corner < 4; corner++)
            {
                positions[first + corner] = birth;
                corners[first + corner] = square[corner];
                settings[first + corner] = new Vector2(seed, kind);
            }
            int face = item * 6;
            triangles[face] = first;
            triangles[face + 1] = first + 1;
            triangles[face + 2] = first + 2;
            triangles[face + 3] = first;
            triangles[face + 4] = first + 2;
            triangles[face + 5] = first + 3;
        }

        Mesh mesh = new Mesh
        {
            name = aurora ? "Aurora Ice Mote Billboards" : "Arlecchino Ember Billboards",
            vertices = positions,
            uv = corners,
            uv2 = settings,
            triangles = triangles,
            bounds = aurora ? new Bounds(new Vector3(0f, .10f, 0f), new Vector3(5.2f, 3.3f, 5.2f)) :
                new Bounds(new Vector3(0f, .70f, 0f), new Vector3(5.2f, 2.0f, 5.2f))
        };
        mesh.UploadMeshData(true);
        return mesh;
    }
}
