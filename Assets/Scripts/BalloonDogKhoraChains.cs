using UnityEngine;
using UnityEngine.Rendering;

internal sealed class BalloonDogKhoraChains : MonoBehaviour
{
    private const int ChainCount = 3;
    private const int LinkCount = 6;
    private static Mesh chainMesh;

    private readonly Transform[] chains = new Transform[ChainCount];
    private readonly Vector3[] tipDirections = new Vector3[ChainCount];
    private float previousYaw;
    private float spin;

    public static void Attach(Transform rotor, Material gold)
    {
        if (chainMesh == null)
        {
            chainMesh = BuildChainMesh();
        }

        BalloonDogKhoraChains animation = rotor.gameObject.AddComponent<BalloonDogKhoraChains>();
        for (int blade = 0; blade < ChainCount; blade++)
        {
            Quaternion bladeAngle = Quaternion.Euler(0f, 72f + 120f * blade, 0f);
            Vector3 anchor = bladeAngle * new Vector3(.443f, .536f, 1.744f);
            animation.tipDirections[blade] = Vector3.ProjectOnPlane(anchor, Vector3.up).normalized;

            GameObject chain = new GameObject("Khora Gilded Tip Chain", typeof(MeshFilter), typeof(MeshRenderer));
            chain.layer = rotor.gameObject.layer;
            chain.transform.SetParent(rotor, false);
            chain.transform.localPosition = anchor;
            chain.transform.localRotation = Quaternion.LookRotation(animation.tipDirections[blade], Vector3.up);
            animation.chains[blade] = chain.transform;

            chain.GetComponent<MeshFilter>().sharedMesh = chainMesh;
            MeshRenderer renderer = chain.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = gold;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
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
        }
    }

    private static Mesh BuildChainMesh()
    {
        const int ovalSteps = 12;
        const int tubeSteps = 6;
        const float halfWidth = .032f;
        const float halfHeight = .049f;
        const float wireRadius = .009f;
        const float linkSpacing = .079f;
        Vector3[] positions = new Vector3[LinkCount * ovalSteps * tubeSteps];
        Vector3[] normals = new Vector3[positions.Length];
        int[] indices = new int[positions.Length * 6];

        for (int link = 0; link < LinkCount; link++)
        {
            // Adjacent oval links are threaded through each other at right angles.
            Vector3 side = link % 2 == 0 ? Vector3.right : Vector3.back;
            Vector3 forward = Vector3.Cross(side, Vector3.up);
            Vector3 center = Vector3.down * (.046f + linkSpacing * link);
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
            triangles = indices
        };
        mesh.UploadMeshData(true);
        return mesh;
    }
}
