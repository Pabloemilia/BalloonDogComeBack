using UnityEngine;
using UnityEngine.Rendering;

internal sealed class BalloonDogKhoraChains : MonoBehaviour
{
    private const int ChainCount = 3;
    private const int LinkCount = 6;
    private const int GlowsPerChain = 2;
    private const float LinkSpacing = .079f;
    private static Mesh chainMesh;
    private static Material glowingGold;
    private static Material glowMaterial;

    private readonly Transform[] chains = new Transform[ChainCount];
    private readonly Transform[][] links = new Transform[ChainCount][];
    private readonly Vector3[] tipDirections = new Vector3[ChainCount];
    private readonly Vector3[] glowCenters = new Vector3[ChainCount * GlowsPerChain * 4];
    private Mesh glowMesh;
    private float previousYaw;
    private float spin;
    private float twist;

    public static void Attach(Transform rotor, Material gold)
    {
        if (chainMesh == null)
        {
            chainMesh = BuildChainMesh();
        }
        if (glowingGold == null)
        {
            glowingGold = new Material(gold) { name = "Khora Violet Gilded Chains" };
            if (glowingGold.HasProperty("_EmissionColor"))
            {
                glowingGold.EnableKeyword("_EMISSION");
                glowingGold.SetColor("_EmissionColor", new Color(.13f, .018f, .24f, 1f));
            }
        }

        BalloonDogKhoraChains animation = rotor.gameObject.AddComponent<BalloonDogKhoraChains>();
        for (int blade = 0; blade < ChainCount; blade++)
        {
            Quaternion bladeAngle = Quaternion.Euler(0f, 72f + 120f * blade, 0f);
            Vector3 anchor = bladeAngle * new Vector3(.443f, .536f, 1.744f);
            animation.tipDirections[blade] = Vector3.ProjectOnPlane(anchor, Vector3.up).normalized;

            GameObject chain = new GameObject("Khora Gilded Tip Chain", typeof(SkinnedMeshRenderer));
            chain.layer = rotor.gameObject.layer;
            chain.transform.SetParent(rotor, false);
            chain.transform.localPosition = anchor;
            chain.transform.localRotation = Quaternion.LookRotation(animation.tipDirections[blade], Vector3.up);
            animation.chains[blade] = chain.transform;

            Transform[] bones = new Transform[LinkCount];
            for (int link = 0; link < LinkCount; link++)
            {
                Transform bone = new GameObject("Chain Link " + (link + 1)).transform;
                bone.SetParent(chain.transform, false);
                bone.localPosition = LinkCenter(link);
                bones[link] = bone;
            }
            animation.links[blade] = bones;

            SkinnedMeshRenderer renderer = chain.GetComponent<SkinnedMeshRenderer>();
            renderer.bones = bones;
            renderer.rootBone = chain.transform;
            renderer.sharedMesh = chainMesh;
            renderer.localBounds = new Bounds(new Vector3(0f, -.22f, 0f), new Vector3(.52f, .68f, .52f));
            renderer.sharedMaterial = glowingGold;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        animation.CreateGlowMesh();
    }

    private void OnEnable()
    {
        previousYaw = transform.localEulerAngles.y;
        spin = 0f;
    }

    private void LateUpdate()
    {
        float yaw = transform.localEulerAngles.y;
        float deltaTime = Time.deltaTime;
        float speed = Mathf.DeltaAngle(previousYaw, yaw) / Mathf.Max(deltaTime, .0001f);
        previousYaw = yaw;
        spin = Mathf.Lerp(spin, Mathf.Clamp(speed / 620f, -1f, 1f), 1f - Mathf.Exp(-8f * deltaTime));
        twist = Mathf.Repeat(twist + spin * 290f * deltaTime, 360f);

        float strength = Mathf.Abs(spin);
        Vector3 down = transform.InverseTransformDirection(Vector3.down);
        for (int blade = 0; blade < ChainCount; blade++)
        {
            Vector3 radial = tipDirections[blade];
            Vector3 tangent = Vector3.Cross(Vector3.up, radial);
            float sway = Mathf.Sin(Time.time * 7f + blade * 2.0944f) * (.025f + .045f * strength);
            Vector3 hang = down + radial * (.47f * strength + sway) - tangent * (.14f * spin);
            Quaternion rest = Quaternion.LookRotation(radial, Vector3.up);
            chains[blade].localRotation = Quaternion.FromToRotation(Vector3.down, hang) * rest;

            Transform[] bones = links[blade];
            Vector3 position = LinkCenter(0);
            for (int link = 0; link < LinkCount; link++)
            {
                float phase = Time.time * 6f + blade * 2.0944f - link * .63f;
                float bend = (5f + 7f * strength) * link / (LinkCount - 1f);
                Quaternion curve = Quaternion.Euler(Mathf.Sin(phase) * bend, 0f, Mathf.Cos(phase) * bend);
                if (link > 0)
                {
                    position += curve * Vector3.down * LinkSpacing;
                }
                bones[link].SetLocalPositionAndRotation(position, curve * Quaternion.AngleAxis(
                    twist + link * 9f * strength + Mathf.Sin(phase) * 15f * strength, Vector3.down));
            }

            if (glowMesh != null)
            {
                PlaceGlow(blade * GlowsPerChain, chains[blade], bones[2].localPosition);
                PlaceGlow(blade * GlowsPerChain + 1, chains[blade], bones[LinkCount - 1].localPosition);
            }
        }
        if (glowMesh != null)
        {
            glowMesh.SetVertices(glowCenters, 0, glowCenters.Length, MeshUpdateFlags.DontRecalculateBounds);
        }
    }

    private void CreateGlowMesh()
    {
        if (glowMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("BalloonDogKhoraHalo");
            if (shader == null || !shader.isSupported)
            {
                return;
            }
            glowMaterial = new Material(shader) { name = "Khora Chain Violet Halos" };
            glowMaterial.SetFloat("_Opacity", .39f);
        }

        Vector2[] corners = new Vector2[glowCenters.Length];
        Vector2[] settings = new Vector2[glowCenters.Length];
        int[] indices = new int[ChainCount * GlowsPerChain * 6];
        Vector2[] square = { new Vector2(-1f, -1f), new Vector2(1f, -1f),
            new Vector2(1f, 1f), new Vector2(-1f, 1f) };
        for (int mark = 0; mark < ChainCount * GlowsPerChain; mark++)
        {
            int first = mark * 4;
            int face = mark * 6;
            for (int corner = 0; corner < 4; corner++)
            {
                corners[first + corner] = square[corner];
                settings[first + corner] = new Vector2(mark % GlowsPerChain == 0 ? .108f : .145f, 4f + mark);
            }
            indices[face] = first;
            indices[face + 1] = first + 1;
            indices[face + 2] = first + 2;
            indices[face + 3] = first;
            indices[face + 4] = first + 2;
            indices[face + 5] = first + 3;

            int blade = mark / GlowsPerChain;
            PlaceGlow(mark, chains[blade], links[blade][mark % GlowsPerChain == 0 ? 2 : LinkCount - 1].localPosition);
        }

        glowMesh = new Mesh { name = "Khora Chain Glow Billboards" };
        glowMesh.MarkDynamic();
        glowMesh.vertices = glowCenters;
        glowMesh.uv = corners;
        glowMesh.uv2 = settings;
        glowMesh.triangles = indices;
        glowMesh.bounds = new Bounds(new Vector3(0f, .36f, 0f), new Vector3(5f, 1.8f, 5f));

        GameObject glow = new GameObject("Khora Chain Violet Glow", typeof(MeshFilter), typeof(MeshRenderer));
        glow.layer = gameObject.layer;
        glow.transform.SetParent(transform, false);
        glow.GetComponent<MeshFilter>().sharedMesh = glowMesh;
        MeshRenderer renderer = glow.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = glowMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void PlaceGlow(int mark, Transform chain, Vector3 chainPosition)
    {
        Vector3 center = chain.localPosition + chain.localRotation * chainPosition;
        for (int corner = 0; corner < 4; corner++)
        {
            glowCenters[mark * 4 + corner] = center;
        }
    }

    private void OnDestroy()
    {
        if (glowMesh != null)
        {
            Destroy(glowMesh);
        }
    }

    private static Vector3 LinkCenter(int link) => Vector3.down * (.046f + LinkSpacing * link);

    private static Mesh BuildChainMesh()
    {
        const int ovalSteps = 12;
        const int tubeSteps = 6;
        const float halfWidth = .032f;
        const float halfHeight = .049f;
        const float wireRadius = .009f;
        Vector3[] positions = new Vector3[LinkCount * ovalSteps * tubeSteps];
        Vector3[] normals = new Vector3[positions.Length];
        int[] indices = new int[positions.Length * 6];
        Matrix4x4[] bindPoses = new Matrix4x4[LinkCount];
        BoneWeight[] weights = new BoneWeight[positions.Length];

        for (int link = 0; link < LinkCount; link++)
        {
            // Adjacent oval links are threaded through each other at right angles.
            Vector3 side = link % 2 == 0 ? Vector3.right : Vector3.back;
            Vector3 forward = Vector3.Cross(side, Vector3.up);
            Vector3 center = LinkCenter(link);
            bindPoses[link] = Matrix4x4.Translate(-center);
            int first = link * ovalSteps * tubeSteps;
            for (int oval = 0; oval < ovalSteps; oval++)
            {
                float angle = 2f * Mathf.PI * oval / ovalSteps;
                float x = Mathf.Cos(angle);
                float y = Mathf.Sin(angle);
                Vector3 path = center + side * (x * halfWidth) + Vector3.up * (y * halfHeight);
                Vector3 outward = (side * (x / halfWidth) + Vector3.up * (y / halfHeight)).normalized;

                for (int tube = 0; tube < tubeSteps; tube++)
                {
                    float section = 2f * Mathf.PI * tube / tubeSteps;
                    Vector3 normal = outward * Mathf.Cos(section) + forward * Mathf.Sin(section);
                    int vertex = first + oval * tubeSteps + tube;
                    positions[vertex] = path + normal * wireRadius;
                    normals[vertex] = normal;
                    weights[vertex] = new BoneWeight { boneIndex0 = link, weight0 = 1f };

                    int along = first + ((oval + 1) % ovalSteps) * tubeSteps;
                    int nextTube = (tube + 1) % tubeSteps;
                    int face = vertex * 6;
                    indices[face] = vertex;
                    indices[face + 1] = along + tube;
                    indices[face + 2] = first + oval * tubeSteps + nextTube;
                    indices[face + 3] = indices[face + 2];
                    indices[face + 4] = along + tube;
                    indices[face + 5] = along + nextTube;
                }
            }
        }

        Mesh mesh = new Mesh
        {
            name = "Khora Gilded Chain Links",
            vertices = positions,
            normals = normals,
            triangles = indices,
            bindposes = bindPoses,
            boneWeights = weights
        };
        mesh.UploadMeshData(true);
        return mesh;
    }
}
