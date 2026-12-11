using UnityEngine;
using UnityEngine.Rendering;

internal sealed class BalloonDogNinetailLanterns : MonoBehaviour
{
    private const int OrbCount = 3;
    private static readonly Vector3 LanternBodyCenter = new Vector3(0f, -.321f, 0f);
    private static Material haloMaterial;
    private Transform[] lanterns;
    private Quaternion[] restAngles;
    private Mesh haloMesh;
    private Vector3[] haloCenters;
    private float previousYaw;
    private float spin;

    public static void Attach(Transform rotor, Transform[] lanternInstances)
    {
        BalloonDogNinetailLanterns animation = rotor.gameObject.AddComponent<BalloonDogNinetailLanterns>();
        animation.lanterns = lanternInstances;
        animation.restAngles = new Quaternion[lanternInstances.Length];
        for (int index = 0; index < lanternInstances.Length; index++)
        {
            Quaternion angle = Quaternion.Euler(0f, 43f + 120f * index, 0f);
            animation.restAngles[index] = angle;
            lanternInstances[index].SetLocalPositionAndRotation(angle * new Vector3(.367f, .602f, 1.677f), angle);
        }
        animation.CreateHalos();
    }

    private void OnEnable()
    {
        previousYaw = transform.localEulerAngles.y;
        spin = 0f;
    }

    private void LateUpdate()
    {
        float yaw = transform.localEulerAngles.y;
        float delta = Time.deltaTime;
        float speed = Mathf.DeltaAngle(previousYaw, yaw) / Mathf.Max(delta, .0001f);
        previousYaw = yaw;
        spin = Mathf.Lerp(spin, Mathf.Clamp(speed / 620f, -1f, 1f), 1f - Mathf.Exp(-7f * delta));

        float strength = Mathf.Abs(spin);
        Vector3 down = transform.InverseTransformDirection(Vector3.down);
        for (int index = 0; index < lanterns.Length; index++)
        {
            Quaternion rest = restAngles[index];
            float phase = Time.time * 5.4f + index * 2.0944f;
            Vector3 sway = new Vector3(-.19f * spin + Mathf.Cos(phase) * .045f, 0f,
                .32f * strength + Mathf.Sin(phase) * .06f);
            Quaternion tilt = Quaternion.FromToRotation(Vector3.down, down + rest * sway);
            Transform lantern = lanterns[index];
            lantern.localRotation = tilt * rest * Quaternion.Euler(0f, Mathf.Sin(phase) * 13f * strength, 0f);
            if (haloMesh != null)
            {
                SetHaloCenter(OrbCount + index, lantern.localPosition + lantern.localRotation * LanternBodyCenter);
            }
        }

        if (haloMesh != null)
        {
            haloMesh.SetVertices(haloCenters, 0, haloCenters.Length, MeshUpdateFlags.DontRecalculateBounds);
        }
    }

    private void CreateHalos()
    {
        if (haloMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("BalloonDogNinetailHalo");
            if (shader == null || !shader.isSupported)
            {
                return;
            }
            haloMaterial = new Material(shader) { name = "Ninetail Teal and Sakura Halos" };
        }

        int count = OrbCount + lanterns.Length;
        haloCenters = new Vector3[count * 4];
        Vector2[] corners = new Vector2[count * 4];
        Vector2[] settings = new Vector2[count * 4];
        int[] indices = new int[count * 6];
        Vector2[] square = { new Vector2(-1f, -1f), new Vector2(1f, -1f),
            new Vector2(1f, 1f), new Vector2(-1f, 1f) };
        SetHaloCenter(0, new Vector3(0f, .767f, 0f));
        SetHaloCenter(1, new Vector3(-.396f, .558f, .125f));
        SetHaloCenter(2, new Vector3(.396f, .558f, .125f));

        for (int mark = 0; mark < count; mark++)
        {
            bool isLantern = mark >= OrbCount;
            if (isLantern)
            {
                SetHaloCenter(mark, lanterns[mark - OrbCount].localPosition + LanternBodyCenter);
            }
            float radius = mark == 0 ? .286f : isLantern ? .208f : .105f;
            int first = mark * 4;
            for (int corner = 0; corner < 4; corner++)
            {
                corners[first + corner] = square[corner];
                settings[first + corner] = new Vector2(radius, mark);
            }
            int face = mark * 6;
            indices[face] = first;
            indices[face + 1] = first + 1;
            indices[face + 2] = first + 2;
            indices[face + 3] = first;
            indices[face + 4] = first + 2;
            indices[face + 5] = first + 3;
        }

        haloMesh = new Mesh { name = "Ninetail Turquoise and Lantern Billboards" };
        haloMesh.MarkDynamic();
        haloMesh.vertices = haloCenters;
        haloMesh.uv = corners;
        haloMesh.uv2 = settings;
        haloMesh.triangles = indices;
        haloMesh.bounds = new Bounds(new Vector3(0f, .51f, 0f), new Vector3(4.7f, 1.55f, 4.7f));

        GameObject glow = new GameObject("Ninetail Turquoise and Lantern Glow", typeof(MeshFilter), typeof(MeshRenderer));
        glow.layer = gameObject.layer;
        glow.transform.SetParent(transform, false);
        glow.GetComponent<MeshFilter>().sharedMesh = haloMesh;
        MeshRenderer renderer = glow.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = haloMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void SetHaloCenter(int mark, Vector3 center)
    {
        for (int corner = 0; corner < 4; corner++)
        {
            haloCenters[mark * 4 + corner] = center;
        }
    }

    private void OnDestroy()
    {
        if (haloMesh != null)
        {
            Destroy(haloMesh);
        }
    }
}
