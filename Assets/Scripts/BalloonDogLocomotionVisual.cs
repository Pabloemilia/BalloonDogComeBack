using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Animates the equipped visual while the runner retains physics control.</summary>
[DefaultExecutionOrder(32100)]
public sealed class BalloonDogLocomotionVisual : MonoBehaviour
{
    private BalloonDogSkinSwitcher skins;
    private PlayerRunner runner;
    private PlayerFormController form;
    private Rigidbody body;
    private Transform skin;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private MeshFilter feetFilter;
    private Mesh originalMesh;
    private Mesh movingMesh;
    private Vector3[] restVertices;
    private Vector3[] posedVertices;
    private Vector3[] pawWeights;
    private readonly List<PawPart> pawParts = new List<PawPart>();
    private readonly Vector3[] pawPivots = new Vector3[4];
    private readonly Quaternion[] pawRotations = new Quaternion[4];
    private static readonly string[] PawNames = { "FrontLeft", "FrontRight", "RearLeft", "RearRight" };

    private readonly List<MeshFilter> pawMeshes = new List<MeshFilter>();
    private readonly List<Vector3> solePoints = new List<Vector3>();
    private Transform soleSpace;
    private PhoenixWing leftWing;
    private PhoenixWing rightWing;
    private SkinnedMeshRenderer phoenixRenderer;
    private Bounds phoenixRestBounds;
    private ShadowCastingMode phoenixRestShadowMode;
    private float wingPhase;

    private readonly struct PhoenixWing
    {
        private readonly Transform bone;
        private readonly Quaternion restRotation;
        private readonly Vector3 restScale;
        private readonly Quaternion groundRotation;
        private readonly Quaternion flightRotation;
        private readonly Vector3 liftAxis;
        private readonly Vector3 sweepAxis;
        private readonly Vector3 featherAxis;
        private readonly Vector3 foldAxis;
        private readonly Vector3 foldedFeatherAxis;
        private readonly float handedness;
        private readonly Transform[] feathers;
        private readonly Quaternion[] featherRest;

        public PhoenixWing(Transform bone, Transform player, Transform skin)
        {
            this.bone = bone;
            restRotation = bone.localRotation;
            restScale = bone.localScale;

            Transform parent = bone.parent;
            float side = Mathf.Sign(Vector3.Dot(bone.position - skin.position, player.right));
            Vector3 baseDirection = restRotation * Vector3.up;
            Vector3 rearward = -player.forward + player.right * (side * .24f);
            Vector3 open = player.right * side - player.forward * .34f + player.up * .32f;
            groundRotation = Quaternion.FromToRotation(baseDirection, parent.InverseTransformDirection(rearward)) * restRotation;
            flightRotation = Quaternion.FromToRotation(baseDirection, parent.InverseTransformDirection(open)) * restRotation;
            liftAxis = parent.InverseTransformDirection(player.forward) * side;
            sweepAxis = parent.InverseTransformDirection(player.up) * side;
            featherAxis = Quaternion.Inverse(flightRotation) * liftAxis;
            handedness = side;
            foldAxis = parent.InverseTransformDirection(player.right);
            foldedFeatherAxis = Quaternion.Inverse(groundRotation) * foldAxis;
            feathers = new Transform[8];
            featherRest = new Quaternion[feathers.Length];
            for (int i = 0; i < feathers.Length; i++)
            {
                Transform feather = bone.Find($"{bone.name}.feather{i + 1:00}");
                feathers[i] = feather;
                if (feather != null) featherRest[i] = feather.localRotation;
            }
        }

        public void Pose(float flight, float phase, float stride = 0f, float motion = 0f, float pace = 0f)
        {
            if (bone == null) return;
            // Accelerate through the power stroke and take longer to recover.
            float stroke = phase - .26f * Mathf.Sin(phase);
            float rise = Mathf.Sin(stroke);
            float recovery = Mathf.Cos(stroke);
            Quaternion pose = Quaternion.Slerp(groundRotation, flightRotation, flight);
            float lift = (32f * rise - 5f) * flight;
            float sweep = (4f + 10f * recovery) * flight;
            // Keep the folded silhouette above the rear paws. Absorb each footfall
            // at the shoulder first, then let the longer primaries follow.
            float cycle = 2f * stride - 1.22f;
            float gait = (1f - flight) * motion;
            float shoulder = Mathf.Sin(cycle);
            float tilt = (1f - flight)*12.5f + gait*((3.1f + .8f*pace)*shoulder
                + handedness*1.6f*Mathf.Sin(stride-.5f));
            sweep += gait*.95f*Mathf.Sin(cycle-.36f) - (1f-flight)*7.5f;
            bone.localRotation = Quaternion.AngleAxis(tilt,foldAxis) * Quaternion.AngleAxis(sweep, sweepAxis) *
                Quaternion.AngleAxis(lift, liftAxis) * pose;

            float span = 1f + (.055f - .055f * recovery) * flight;
            bone.localScale = Vector3.Scale(restScale, new Vector3(1f, span, 1f));

            // Each primary trails the shoulder. Apply the difference only,
            // since the feather already inherits the shoulder rotation.
            for (int i = 0; i < feathers.Length; i++)
            {
                if (feathers[i] == null) continue;
                float outer = 1f - i / (float)(feathers.Length - 1);
                float lag = Mathf.Lerp(.22f, .64f, outer);
                float flex = 26f * (Mathf.Sin(stroke - lag) - rise);
                float trail = (Mathf.Sin(cycle - .4f - outer*.81f) - shoulder) * (1.45f + 1.5f*outer);
                feathers[i].localRotation = Quaternion.AngleAxis(gait * trail, foldedFeatherAxis)
                    * Quaternion.AngleAxis(flex * flight, featherAxis) * featherRest[i];
            }
        }

        public void Restore()
        {
            if (bone == null) return;
            bone.localRotation = restRotation;
            bone.localScale = restScale;
            for (int i = 0; i < feathers.Length; i++)
                if (feathers[i] != null) feathers[i].localRotation = featherRest[i];
        }
    }

    private struct PawPart
    {
        public Transform transform;
        public int paw;
        public Vector3 localPosition;
        public Quaternion localRotation;
        public Vector3 skinPosition;
        public Quaternion skinRotation;
    }

    // Front left, front right, rear left, rear right. Keep the walking
    // footfalls staggered; the running gait groups the front and rear pairs.
    private static readonly float[] WalkPhase = { 0f, .5f, .58f, .08f };

    private float runBlend;
    private float pace;
    private float glide;
    private float bank;
    private float floatPhase;
    private NinetailFire fire;

    private void Awake()
    {
        skins = GetComponent<BalloonDogSkinSwitcher>();
        runner = GetComponent<PlayerRunner>();
        form = GetComponent<PlayerFormController>();
        body = GetComponent<Rigidbody>();
        skins.SkinChanged += OnSkinChanged;
        BindSkin(skins.ActiveSkinInstance);
    }

    private void OnSkinChanged(int index, GameObject visual) => BindSkin(visual);

    public Mesh GetRestMesh(MeshFilter filter) => filter == feetFilter ? originalMesh : filter.sharedMesh;

    public void AlignStartingPose()
    {
        if (skin == null) return;
        skin.SetLocalPositionAndRotation(restPosition, restRotation);
        glide = 0f;
        float bottom = movingMesh != null ? AnimateClassicPaws() : FootHeight();
        skins.AlignVisibleFeet(bottom, 0f);
    }

    private void BindSkin(GameObject visual)
    {
        RestoreSkin();
        if (visual == null) return;
        skin = visual.transform;
        restPosition = skin.localPosition;
        restRotation = skin.localRotation;
        if (skins.CurrentSkinIndex != 0)
        {
            BindSeparatePaws();
            CacheFeet(visual);
            if (skins.CurrentSkinId == "skin_N\u0130NETA\u0130L") fire = new NinetailFire(skin);
            if (skins.CurrentSkinId == "skin_ObsidianPhoenix_Rigged") BindPhoenixWings(visual);
            return;
        }

        // The original dog is a single unrigged mesh. Weight the lower geometry
        // by height and diagonal so opposite paws move together in a trot.
        feetFilter = visual.GetComponentInChildren<MeshFilter>();
        if (feetFilter == null || feetFilter.sharedMesh == null || !feetFilter.sharedMesh.isReadable) return;
        originalMesh = feetFilter.sharedMesh;
        movingMesh = Instantiate(originalMesh);
        movingMesh.name = "Balloon Dog animated paws";
        movingMesh.MarkDynamic();
        restVertices = originalMesh.vertices;
        posedVertices = new Vector3[restVertices.Length];
        pawWeights = new Vector3[restVertices.Length];
        Matrix4x4 toPlayer = transform.worldToLocalMatrix * feetFilter.transform.localToWorldMatrix;
        Bounds bounds = new Bounds(toPlayer.MultiplyPoint3x4(restVertices[0]),Vector3.zero);
        foreach (Vector3 vertex in restVertices) bounds.Encapsulate(toPlayer.MultiplyPoint3x4(vertex));

        for (int i = 0; i < restVertices.Length; i++)
        {
            Vector3 point = toPlayer.MultiplyPoint3x4(restVertices[i]);
            float height = Mathf.InverseLerp(bounds.min.y,bounds.max.y,point.y);
            float lowerLeg = 1f - Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.04f,.35f,height));
            float side = Mathf.Clamp((point.x-bounds.center.x)/Mathf.Max(.001f,bounds.extents.x*.35f),-1f,1f);
            float end = Mathf.Clamp((point.z-bounds.center.z)/Mathf.Max(.001f,bounds.extents.z*.38f),-1f,1f);
            pawWeights[i] = new Vector3(side,end,lowerLeg);
        }

        Bounds motionBounds = originalMesh.bounds;
        motionBounds.Expand(motionBounds.size.magnitude*.35f);
        movingMesh.bounds = motionBounds;
        feetFilter.sharedMesh = movingMesh;
    }

    // Culling bounds include empty space for wings and rotated corners.
    // The rigged skins keep their feet rigid relative to the mesh during the gait.
    private void CacheFeet(GameObject visual)
    {
        var rig = visual.GetComponentInChildren<SkinnedMeshRenderer>();
        if (rig != null)
        {
            soleSpace = rig.transform;
            var baked = new Mesh();
            // Bake in renderer space. The world matrix below applies the FBX scale once.
            rig.BakeMesh(baked, true);
            baked.GetVertices(solePoints);
            Destroy(baked);
            var row = soleSpace.localToWorldMatrix.GetRow(1);
            float low = float.PositiveInfinity, high = float.NegativeInfinity;
            foreach (var point in solePoints)
            {
                float y = Height(row, point);
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
            float cutoff = Mathf.Lerp(low, high, .18f);
            solePoints.RemoveAll(point => Height(row, point) > cutoff);
            return;
        }
        foreach (var part in visual.GetComponentsInChildren<MeshFilter>())
        {
            string n = part.name;
            if (part.sharedMesh != null && (n.StartsWith("Paw_", StringComparison.Ordinal) ||
                n.StartsWith("Boot_", StringComparison.Ordinal) || n.Contains("_toe_") || n.Contains("_paw_")))
                pawMeshes.Add(part);
        }
    }

    private static float Height(Vector4 row, Vector3 v) =>
        row.x * v.x + row.y * v.y + row.z * v.z + row.w;

    internal void RestoreRunMesh(Vector3[] normals)
    {
        if (movingMesh == null) return;
        movingMesh.SetVertices(posedVertices);
        movingMesh.SetNormals(normals);
    }
    internal void UpdateIntroFire() => fire?.FollowAnchors();

    internal float FootHeight()
    {
        float bottom = float.PositiveInfinity;
        if (soleSpace != null)
        {
            var row = soleSpace.localToWorldMatrix.GetRow(1);
            foreach (var point in solePoints) bottom = Mathf.Min(bottom, Height(row, point));
        }
        // Project each rounded pad or toe as an ellipsoid, including nonuniform scale.
        foreach (var part in pawMeshes)
        {
            Bounds b = part.sharedMesh.bounds;
            var row = part.transform.localToWorldMatrix.GetRow(1);
            var radius = Vector3.Scale(b.extents, new Vector3(row.x, row.y, row.z));
            bottom = Mathf.Min(bottom, Height(row, b.center) - radius.magnitude);
        }
        return bottom;
    }

    private void BindPhoenixWings(GameObject visual)
    {
        SkinnedMeshRenderer renderer = visual.GetComponentInChildren<SkinnedMeshRenderer>();
        if (renderer == null) return;

        Transform left = null;
        Transform right = null;
        foreach (Transform bone in renderer.bones)
        {
            if (bone == null) continue;
            if (bone.name == "wing.Left") left = bone;
            if (bone.name == "wing.Right") right = bone;
        }
        if (left == null || right == null) return;

        leftWing = new PhoenixWing(left, transform, skin);
        rightWing = new PhoenixWing(right, transform, skin);
        phoenixRenderer = renderer;
        phoenixRestBounds = renderer.localBounds;
        phoenixRestShadowMode = renderer.shadowCastingMode;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        Bounds flightBounds = phoenixRestBounds;
        flightBounds.Expand(phoenixRestBounds.size.magnitude * .30f);
        renderer.localBounds = flightBounds;
        wingPhase = 0f;
        leftWing.Pose(0f, 0f);
        rightWing.Pose(0f, 0f);
    }

    private void BindSeparatePaws()
    {
        Renderer[] renderers = skin.GetComponentsInChildren<Renderer>();
        for (int paw = 0; paw < PawNames.Length; paw++)
        {
            Bounds bounds = default;
            bool hasLeg = false;
            foreach (Renderer renderer in renderers)
            {
                string name = renderer.name;
                if (!name.StartsWith("Leg_",StringComparison.Ordinal) ||
                    !name.Contains(PawNames[paw]) || !name.Contains("Balloon")) continue;
                if (hasLeg) bounds.Encapsulate(renderer.bounds);
                else bounds = renderer.bounds;
                hasLeg = true;
            }
            if (!hasLeg) continue;
            pawPivots[paw] = skin.InverseTransformPoint(new Vector3(bounds.center.x,
                Mathf.Lerp(bounds.center.y,bounds.max.y,.82f),bounds.center.z));
            foreach (Renderer renderer in renderers)
            {
                string name = renderer.name;
                bool belongsToPaw = name.StartsWith("Leg",StringComparison.Ordinal) ||
                    name.StartsWith("Paw",StringComparison.Ordinal) || name.StartsWith("Boot",StringComparison.Ordinal) ||
                    name.StartsWith("AnkleCuff_",StringComparison.Ordinal);
                if (!belongsToPaw || !name.Contains(PawNames[paw])) continue;
                Transform part = renderer.transform;
                pawParts.Add(new PawPart
                {
                    transform = part,
                    paw = paw,
                    localPosition = part.localPosition,
                    localRotation = part.localRotation,
                    skinPosition = skin.InverseTransformPoint(part.position),
                    skinRotation = Quaternion.Inverse(skin.rotation)*part.rotation
                });
            }
        }
    }

    private void AnimateSeparatePaws(float flying, Quaternion bodyPose)
    {
        Vector3 right = bodyPose * Vector3.right;
        for (int paw = 0; paw < PawNames.Length; paw++)
        {
            float drift = Mathf.Sin(floatPhase + WalkPhase[paw] * Mathf.PI * 2f) * 3.5f * flying;
            pawRotations[paw] = Quaternion.AngleAxis(drift, right);
        }
        foreach (PawPart part in pawParts)
        {
            if (part.transform == null) continue;
            Vector3 pivot = skin.TransformPoint(pawPivots[part.paw]);
            Quaternion rotation = pawRotations[part.paw];
            Vector3 rest = skin.TransformPoint(part.skinPosition);
            part.transform.SetPositionAndRotation(pivot + rotation*(rest-pivot),rotation*skin.rotation*part.skinRotation);
        }
    }

    private RunIntroPose gait;
    internal RunIntroPose StartStride()
    {
        gait?.Restore();
        gait = new RunIntroPose(skins);
        runBlend = pace = glide = bank = 0;
        return gait;
    }

    internal void PoseFoldedWings(float stride, float motion, float speed)
    {
        if (!phoenixRenderer) return;
        float flight = Mathf.SmoothStep(0f,1f,glide);
        leftWing.Pose(flight, wingPhase, stride, motion, speed);
        rightWing.Pose(flight, wingPhase, stride, motion, speed);
    }
    internal float GroundMotion => pace * (1 - glide);
    internal float SpeedBlend => runBlend;

    internal float IntroWeight { get; set; }

    private void LateUpdate()
    {
        if (skin == null || runner == null || body == null || Time.deltaTime <= 0f ||
            GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        gait?.Restore();
        Vector3 velocity = body.linearVelocity;
        float forward = runner.enabled && runner.MovementEnabled ? Mathf.Max(0f,velocity.z) : 0f;
        fire?.Tick(velocity.x, forward, Time.deltaTime);
        float blend = 1f - Mathf.Exp(-10f*Time.deltaTime);
        float airborne = form != null && form.IsHelicopterActive ? 1f : 0f;
        glide = Mathf.Lerp(glide,airborne,blend);
        pace = Mathf.Lerp(pace,Mathf.Clamp01(forward/4f),blend);
        bank = Mathf.Lerp(bank,-Mathf.Clamp(velocity.x/8f,-1f,1f)*8f,blend);
        // Respond to the runner's actual speed, including slowdowns.
        float tempo = Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.5f,15.8f,forward));
        runBlend = Mathf.Lerp(runBlend,tempo,1-Mathf.Exp(-6.5f*Time.deltaTime));
        floatPhase = Mathf.Repeat(floatPhase + Time.deltaTime * 3.2f, Mathf.PI * 2f);
        float hover = (.025f + Mathf.Sin(floatPhase) * .025f) * glide;
        skin.localPosition = restPosition;
        Vector3 pose = new Vector3((-4f + Mathf.Cos(floatPhase) * 2.2f) * glide,
            0f, bank + Mathf.Sin(floatPhase) * 2.6f * glide);
        if (skins.CurrentSkinIndex == 0) pose.z -= bank; // The classic dog's parent already banks.
        if (phoenixRenderer != null)
        {
            float flight = Mathf.SmoothStep(0f, 1f, glide);
            float frequency = Mathf.Lerp(1.35f, 1.65f, runBlend);
            wingPhase = flight > .001f
                ? Mathf.Repeat(wingPhase + Time.deltaTime * frequency * Mathf.PI * 2f, Mathf.PI * 2f)
                : 0f;
            leftWing.Pose(flight, wingPhase);
            rightWing.Pose(flight, wingPhase);
            hover += .035f * (1f - Mathf.Sin(wingPhase - .55f)) * flight;
            pose.x += 2.8f * Mathf.Cos(wingPhase - .4f) * flight;
        }
        Quaternion rotation = Quaternion.Euler(pose);
        skin.localRotation = Quaternion.Inverse(skin.parent.rotation)*transform.rotation*rotation*
            Quaternion.Inverse(transform.rotation)*skin.parent.rotation*restRotation;
        if (IntroWeight > 0) return;
        if (gait == null && forward > 0f) gait = new RunIntroPose(skins);
        if (glide < .999f && gait != null)
        {
            gait.Apply(StartCountdownController.Duration, Time.deltaTime, transform.position + transform.forward*40f, hover);
            if (form != null && form.IsHelicopterActive) form.UpdateRotorAttachment();
            return;
        }
        if (pawParts.Count > 0) AnimateSeparatePaws(glide, transform.rotation * rotation);
        float bottom = movingMesh != null ? AnimateClassicPaws() : FootHeight();
        skins.AlignVisibleFeet(bottom, hover);
        if (form != null && form.IsHelicopterActive) form.UpdateRotorAttachment();
    }

    private float AnimateClassicPaws()
    {
        Vector3 drift = feetFilter.transform.InverseTransformVector(transform.forward) * (.025f * glide);
        Vector4 worldHeight = feetFilter.transform.localToWorldMatrix.GetRow(1);
        float bottom = float.PositiveInfinity;
        for (int i = 0; i < posedVertices.Length; i++)
        {
            Vector3 paw = pawWeights[i];
            float driftPhase = floatPhase + paw.x * 1.5f + paw.y * .9f;
            Vector3 vertex = restVertices[i] + paw.z * drift * Mathf.Sin(driftPhase);
            posedVertices[i] = vertex;
            float height = worldHeight.x * vertex.x + worldHeight.y * vertex.y + worldHeight.z * vertex.z + worldHeight.w;
            bottom = Mathf.Min(bottom, height);
        }
        movingMesh.SetVertices(posedVertices,0,posedVertices.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        return bottom;
    }

    private void RestoreSkin()
    {
        gait?.Restore();
        gait = null;
        fire?.Release();
        fire = null;
        if (phoenixRenderer != null)
        {
            leftWing.Restore();
            rightWing.Restore();
            phoenixRenderer.localBounds = phoenixRestBounds;
            phoenixRenderer.shadowCastingMode = phoenixRestShadowMode;
        }
        phoenixRenderer = null;
        leftWing = default;
        rightWing = default;

        if (skin != null)
        {
            skin.localPosition = restPosition;
            skin.localRotation = restRotation;
        }
        foreach (PawPart part in pawParts)
        {
            if (part.transform == null) continue;
            part.transform.SetLocalPositionAndRotation(part.localPosition,part.localRotation);
        }
        pawParts.Clear();
        solePoints.Clear();
        soleSpace = null;
        pawMeshes.Clear();
        if (feetFilter != null && movingMesh != null) feetFilter.sharedMesh = originalMesh;
        if (movingMesh != null) Destroy(movingMesh);
        feetFilter = null;
        movingMesh = null;
    }

    private void OnDestroy()
    {
        if (skins != null) skins.SkinChanged -= OnSkinChanged;
        RestoreSkin();
    }
}
