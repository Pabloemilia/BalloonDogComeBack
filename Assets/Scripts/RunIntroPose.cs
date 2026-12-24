using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// One set of animation curves, with bindings for the starter mesh, modular skins and FBX bones.
// All poses are relative to the current visual. The collider, air scale and movement stay live.
internal sealed class RunIntroPose
{
    const int Body = 4, Tail = 5, Neck = 6, Head = 7;
    readonly BalloonDogSkinSwitcher skins;
    readonly Transform skin;
    readonly Vector3[] pivots = new Vector3[10];
    readonly Quaternion[] rotation = new Quaternion[10];
    readonly Matrix4x4[] pose = new Matrix4x4[10];
    readonly List<Joint> joints = new List<Joint>();
    readonly List<Sole> soles = new List<Sole>();
    readonly SkinnedMeshRenderer rig;
    readonly Mesh mesh;
    readonly int[] sections;
    readonly Vector3[] rest, normals, vertices, outputNormals;
    readonly Matrix4x4[] local = new Matrix4x4[10];
    readonly MeshFilter filter;
    readonly BalloonDogLocomotionVisual visual;
    readonly float scale;
    readonly Vector3 anchor;
    readonly float[] liftPaw = new float[4];
    Vector3 savedPosition;
    Quaternion savedRotation;
    bool applied;
    float strideClock, tailClock;
    bool phased;
    float swingAngle = -6, swingVelocity, liftAngle = 15, liftVelocity, pitch = -6, pitchVelocity;
    static readonly string[] Paw = { "FrontLeft", "FrontRight", "RearLeft", "RearRight" };

    sealed class Joint
    {
        public Transform node;
        public int group;
        public Vector3 pos;
        public Quaternion rot;
    }
    sealed class Sole
    {
        public Transform foot;
        public readonly List<Vector3> points = new List<Vector3>();
    }
    static float E(float a, float b, float t) => SmoothStep(0, 1, InverseLerp(a, b, t));
    static Matrix4x4 Around(Vector3 p, Vector3 dest, Quaternion q) => Matrix4x4.TRS(dest - q * p, q, Vector3.one);

    internal RunIntroPose(BalloonDogSkinSwitcher source)
    {
        skins = source;
        skin = source.ActiveSkinInstance.transform;
        visual = source.GetComponent<BalloonDogLocomotionVisual>();
        scale = Abs(skin.lossyScale.y);
        anchor = skin.InverseTransformPoint(skins.transform.position);
        rig = skin.GetComponentInChildren<SkinnedMeshRenderer>();
        if (source.CurrentSkinIndex == 0)
        {
            filter = skin.GetComponentInChildren<MeshFilter>();
            mesh = filter.sharedMesh;
            var original = source.GetPreviewMesh(filter);
            rest = original.vertices;
            normals = original.normals;
            vertices = new Vector3[rest.Length];
            outputNormals = new Vector3[rest.Length];
            var coords = new Vector3[rest.Length];
            var bounds = new Bounds(filter.transform.TransformPoint(rest[0]), Vector3.zero);
            for (int i = 0; i < rest.Length; i++)
            {
                coords[i] = filter.transform.TransformPoint(rest[i]);
                bounds.Encapsulate(coords[i]);
            }
            anchor = skin.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            float unit = bounds.size.y / .985f;
            for (int i = 0; i < rest.Length; i++)
                coords[i] = (coords[i] - skin.TransformPoint(anchor)) / unit;
            sections = Classify(original, coords);
            for (int i = 0; i < 4; i++)
                pivots[i] = new Vector3((i % 2 == 0 ? -1 : 1) * (i < 2 ? .073f : .061f), .396f, i < 2 ? .104f : -.303f);
            pivots[Body] = new Vector3(0, .396f, -.303f);
            pivots[Tail] = new Vector3(0, .431f, -.322f);
            pivots[Neck] = new Vector3(0, .423f, .124f);
            pivots[Head] = new Vector3(0, .683f, .308f);
            pivots[8] = new Vector3(.061f, .716f, .30f);
            pivots[9] = new Vector3(-.061f, .716f, .30f);
            for (int i = 0; i < pivots.Length; i++)
                pivots[i] *= unit;
        }
        else if (rig != null)
            BindBones();
        else
            BindParts();
    }

    // OBJ seams duplicate vertices. Weld only for connectivity, never for rendering.
    static int[] Classify(Mesh mesh, Vector3[] rest)
    {
        var parent = new int[rest.Length];
        for (int i = 0; i < parent.Length; i++)
            parent[i] = i;
        int Find(int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }
            return i;
        }
        var tris = mesh.triangles;
        for (int i = 0; i < tris.Length; i += 3)
        {
            parent[Find(tris[i])] = Find(tris[i + 1]);
            parent[Find(tris[i + 2])] = Find(tris[i + 1]);
        }
        var welded = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < rest.Length; i++)
        {
            var key = Vector3Int.RoundToInt(rest[i] * 100000);
            if (welded.TryGetValue(key, out int other))
                parent[Find(i)] = Find(other);
            welded[key] = i;
        }
        var boxes = new Dictionary<int, Bounds>();
        for (int i = 0; i < rest.Length; i++)
        {
            int id = Find(i);
            if (!boxes.TryGetValue(id, out var b))
                b = new Bounds(rest[i], Vector3.zero);
            b.Encapsulate(rest[i]);
            boxes[id] = b;
        }
        var ids = new int[rest.Length];
        for (int i = 0; i < rest.Length; i++)
        {
            var b = boxes[Find(i)];
            var m = b.center;
            ids[i] = b.min.y < .1f ? (m.z > 0 ? 0 : 2) + (m.x > 0 ? 1 : 0) :
                b.max.y > .91f ? (m.x > 0 ? 8 : 9) : m.z < -.4f ? Tail : m.z > .38f ? Head : m.z > .11f ? Neck : Body;
        }
        return ids;
    }

    void BindBones()
    {
        var feet = new Transform[4];
        foreach (var bone in rig.bones)
        {
            if (!bone)
                continue;
            string n = bone.name;
            int id = n == "spine" ? Body : n == "neck" ? Neck : n == "head" ? Head :
                n == "tail" || n == "tail.main.1" ? Tail : -1;
            if (n.EndsWith("_Upper", StringComparison.Ordinal) || n.EndsWith("_Foot", StringComparison.Ordinal))
            {
                id = (n.StartsWith("Front", StringComparison.Ordinal) ? 0 : 2) + (bone.position.x > skin.TransformPoint(anchor).x ? 1 : 0);
                if (n.EndsWith("_Foot", StringComparison.Ordinal))
                {
                    feet[id] = bone;
                    continue;
                }
            }
            if (id < 0)
                continue;
            pivots[id] = bone.position - skin.TransformPoint(anchor);
            joints.Add(new Joint { node = bone, group = id });
        }
        joints.Sort((a, b) => Order(a.group).CompareTo(Order(b.group)));
        int Order(int group) => group == Body ? 0 : group == Neck ? 1 : 2;
        // Cache the low geometry in each foot's local space. No per-frame skin baking.
        var baked = new Mesh();
        rig.BakeMesh(baked, true);
        var v = baked.vertices;
        UnityEngine.Object.Destroy(baked);
        float bottom = float.MaxValue;
        for (int k = 0; k < v.Length; k++)
        {
            v[k] = rig.transform.TransformPoint(v[k]);
            bottom = Min(bottom, v[k].y);
        }
        foreach (var f in feet)
        if (f)
            soles.Add(new Sole { foot = f });
        foreach (var point in v)
        {
            if (point.y > bottom + .18f)
                continue;
            Sole which = null;
            float best = float.MaxValue;
            foreach (var sole in soles)
            {
                float dist = (point - sole.foot.position).sqrMagnitude;
                if (dist < best)
                {
                    which = sole;
                    best = dist;
                }
            }
            if (which != null)
                which.points.Add(which.foot.InverseTransformPoint(point));
        }
    }

    void BindParts()
    {
        var parts = skin.GetComponentsInChildren<MeshRenderer>();
        var center = skin.TransformPoint(anchor);
        var legs = new Dictionary<string, int>();
        foreach (var r in parts)
        {
            string n = r.name;
            var b = r.bounds;
            if (n.StartsWith("Leg_") && n.Contains("Balloon") || n.Contains("_upper_leg_"))
            {
                int paw = (n.StartsWith("front_") || n.Contains("Front") ? 0 : 2) + (b.center.x > center.x ? 1 : 0);
                pivots[paw] = b.center + Vector3.up * b.extents.y * .82f - center;
                for (int j = 0; j < 4; j++)
                if (n.Contains(Paw[j]))
                    legs[Paw[j]] = paw;
            }
            if (n == "head" || n.StartsWith("Head_") && (n.Contains("Cranium") || n.Contains("Balloon")))
                pivots[Head] = b.center - center;
        }
        pivots[Body] = (pivots[2] + pivots[3]) * .5f;
        pivots[Neck] = (pivots[0] + pivots[1]) * .5f;
        pivots[Tail] = pivots[Body] + new Vector3(0, .05f, -.03f);
        foreach (var r in parts)
        {
            var n = r.name;
            if (n == "Ninetail fire")
                continue;
            var c = r.bounds.center - center;
            int group = Body;
            if (n.StartsWith("Tail") || n.StartsWith("SpiritTail") || n.StartsWith("BeeTail") ||
               n.StartsWith("DinoTail") || n.StartsWith("tail_"))
                group = Tail;
            else if (n.StartsWith("Neck") || n == "neck")
                group = Neck;
            else if (n.Contains("Greave") || n.StartsWith("front_") || n.StartsWith("rear_"))
                group = (c.z > pivots[Body].z + .19f ? 0 : 2) + (c.x > 0 ? 1 : 0);
            else if (n.StartsWith("Leg") || n.StartsWith("Paw") || n.StartsWith("Boot") ||
                    n.StartsWith("Cuff") || n.StartsWith("AnkleCuff"))
            {
                foreach (var pair in legs)
                if (n.Contains(pair.Key))
                {
                    group = pair.Value;
                    break;
                }
            }
            else if (c.y > pivots[Head].y - .13f && c.z > pivots[Neck].z - .095f ||
                    n.StartsWith("Ear") || n.StartsWith("Head") || n.StartsWith("Bandana") ||
                    n.StartsWith("Face") || n.StartsWith("Feather") || n.StartsWith("PartyHat") ||
                    n.StartsWith("Horn") || n.StartsWith("Eye") || n.StartsWith("helmet"))
                group = Head;
            joints.Add(new Joint { node = r.transform, group = group });
        }
    }

    void Follow(ref float angle, ref float velocity, float target, float seconds)
    {
        int steps = Max(1, CeilToInt(seconds * 300));
        float dt = seconds / steps;
        for (int j = 0; j < steps; j++)
        {
            velocity += (1050f * (target - angle) - 41f * velocity) * dt;
            angle += velocity * dt;
        }
    }

    // Restore the gameplay pose before the normal locomotion pass. This also works on paused frames.
    internal void Restore()
    {
        if (!applied || !skin)
            return;
        applied = false;
        skin.SetLocalPositionAndRotation(savedPosition, savedRotation);
        foreach (var joint in joints)
        if (joint.node)
            joint.node.SetLocalPositionAndRotation(joint.pos, joint.rot);
        if (mesh != null)
            visual.RestoreRunMesh(normals);
    }

    internal void Apply(float t, float step, Vector3 target, float flightHover = 0f)
    {
        if (!skin || !skins || skin.gameObject != skins.ActiveSkinInstance)
            return;
        float weight = visual.IntroWeight;
        float ground = visual.GroundMotion * (1f - weight);
        float speed = visual.SpeedBlend;
        savedPosition = skin.localPosition;
        savedRotation = skin.localRotation;
        foreach (var joint in joints)
        {
            joint.pos = joint.node.localPosition;
            joint.rot = joint.node.localRotation;
        }
        applied = true;
        float ratio = Abs(skin.lossyScale.y) / scale;
        var center = skin.TransformPoint(anchor);
        float bow = E(.28f, .59f, t) - E(.685f, .865f, t);
        float push = E(.694f, .832f, t) - E(.846f, .984f, t);
        float run = Max(0, t - StartCountdownController.PushOff);
        float jump = Sin(PI * InverseLerp(.825f, .942f, t));
        float trot = E(.835f, .983f, t);
        float stride = (t - .949f) * 27.8f;
        if (t < 1.60f)
        {
            strideClock = stride;
            tailClock = 13*t+1.32f+.37f*Sin(6*t)-2.85f*Max(0,t-.74f);
            phased = true;
        }
        else
        {
            if (!phased) { strideClock = stride; phased = true; }
            float settling = E(1.60f, 2.2f, t);
            float tempo = Lerp(2.12f,3.48f,speed) * Lerp(.55f,1,visual.GroundMotion);
            strideClock = Repeat(strideClock + step*Lerp(27.8f,tempo*2*PI,settling),2*PI);
            tailClock = Repeat(tailClock + step*Lerp(10.15f,2*PI*Lerp(1.60f,2.64f,speed),settling),2*PI);
            stride = strideClock;
        }
        visual.PoseFoldedWings(stride, ground + weight * trot, speed);
        float torso = Sin(2*stride-.74f);
        float bodyPitch = (15 * bow - 8 * push) * weight + (1.3f + speed*.65f)*torso*ground;
        rotation[Body] = Quaternion.Euler(bodyPitch, 0, 1.5f*ground*Sin(stride-.36f));
        for (int j = 0; j < 4; j++)
        {
            bool front = j < 2;
            float sign = j % 2 == 0 ? -1 : 1;
            bool lead = front ? sign > 0 : sign < 0;
            float phase = stride + (lead ? 0 : PI) - (front ? 0 : .24f * ground);
            float shift = lead ? 0 : .046f;
            float drive = E(.692f + shift, .79f + shift, t) - E(.79f + shift, .912f + shift, t);
            float a = front ? (-47 * bow + sign * 1.4f * bow - 22 * push) : (-10 * bow + 39 * drive);
            float blend = front ? E(.751f, .914f, t) : E(.786f + shift, .912f + shift, t);
            a = Lerp(a, 34 * Sin(phase), blend);
            float swing = Max(0, -Cos(phase));
            liftPaw[j] = (.031f * blend * weight + (.040f+.019f*speed)*ground) * swing * swing * ratio;
            float amplitude = mesh != null ? 1f : .70f;
            // Limit the inward arc so the front and rear paws don't meet at speed.
            float inward = Max(0, (front ? 1 : -1)*Sin(phase));
            float gaitSwing = (Lerp(19f, 32f, speed) - 7.5f*speed*inward*inward) * Sin(phase) * ground;
            rotation[j] = Quaternion.Euler(a * weight * amplitude + gaitSwing, 0, sign * weight * (front ? 5 * bow : 2 * push));
        }
        float alert = E(.07f, .34f, t);
        float settle = E(.71f, 1.04f, t);
        float beat = 13 * t + 1.8f * alert - .48f + .37f * Sin(6 * t) - 2.85f * Max(0, t - .74f);
        if (t >= 1.60f) beat = tailClock;
        float wideWag = (12 + 25 * alert) * Sin(beat);
        float runningWag = (19 + 3.8f * Cos(7 * run)) * Sin(beat) - 4.6f * Sin(stride - .65f);
        float wag = Lerp(wideWag, runningWag, settle);
        float lift = 13 + 19 * alert + 5 * bow - 19 * push - 9 * settle + 2.7f * Cos(2 * beat - .7f) - 3.5f * trot * Sin(2 * stride);
        Follow(ref swingAngle, ref swingVelocity, wag, step);
        Follow(ref liftAngle, ref liftVelocity, lift, step);
        float wagScale = mesh != null ? 1f : .7f;
        float wagRun = 9.8f*Sin(tailClock-.51f) + .85f*Sin(stride-.96f);
        float liftRun = 12.5f + 1.85f*Sin(2*stride-1.44f) + .8f*Sin(2*tailClock);
        // Yaw keeps the tail wag visible even on models with a low tail base.
        rotation[Tail] = Quaternion.Euler(0,.52f*wagRun*ground,0) *
            Quaternion.AngleAxis((swingAngle*weight + wagRun*ground*.86f)*wagScale, Vector3.forward) *
            Quaternion.Euler((liftAngle*weight + liftRun*ground)*wagScale,0,0);
        var aim = target - center - pivots[Head] * ratio;
        float angle = Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Rad2Deg;
        float look = Lerp(-6, Clamp(angle - 18, 0, 26), E(.043f, .268f, t)) * (1 - .89f * E(.51f, 1.08f, t));
        if (step > 0)
            pitch = SmoothDamp(pitch, look, ref pitchVelocity, .092f, 240, step);
        float nod = (2.25f+speed*.55f)*Sin(2*stride-1.45f)*ground;
        rotation[Neck] = Quaternion.Euler(-pitch * weight * .32f + bodyPitch * .36f + .55f*nod, .68f*ground*Sin(stride), 0);
        rotation[Head] = Quaternion.Euler(-pitch * weight + nod, 1.60f*ground*Sin(stride-.56f), .82f*ground*Sin(stride-.24f));
        rotation[8] = rotation[9] = rotation[Head] * Quaternion.Euler(weight * (-6 * push + 3 * Sin(24 * t)) + ground*1.5f*Sin(2*stride-2.4f), 0, 0);
        var driveOffset = new Vector3(.011f * trot * Sin(stride - .65f), 0, -.054f * bow + .044f * push) * ratio * weight;
        driveOffset += new Vector3(.009f*Sin(stride-.4f),0,0)*ratio*ground;
        float bottom;
        if (rig != null)
        {
            // The armature owns the hierarchy. Undo the parent's rotation once for each limb.
            foreach (var joint in joints)
            {
                int id = joint.group;
                var node = joint.node;
                var parent = id == Head ? rotation[Neck] : id == Body ? Quaternion.identity : rotation[Body];
                node.rotation = rotation[id] * Quaternion.Inverse(parent) * node.rotation;
                if (id == Body)
                    node.position += driveOffset;
                if (id < 4) node.position += Vector3.up*liftPaw[id]*(1-weight)*.72f;
            }
            bottom = float.PositiveInfinity;
            foreach (var sole in soles)
            {
                var row = sole.foot.localToWorldMatrix.GetRow(1);
                foreach (var v in sole.points)
                    bottom = Min(bottom, row.x * v.x + row.y * v.y + row.z * v.z + row.w);
            }
        }
        else
        {
            Vector3 hip = center + pivots[Body] * ratio;
            pose[Body] = Around(hip, hip + driveOffset, rotation[Body]);
            for (int j = 0; j < 10; j++)
            {
                if (j == Body)
                    continue;
                int parent = j == Head ? Neck : j >= 8 ? Head : Body;
                var point = center + pivots[j] * ratio;
                var dest = pose[parent].MultiplyPoint3x4(point);
                if (j < 4)
                    dest.y += liftPaw[j];
                pose[j] = Around(point, dest, rotation[j]);
            }
            if (mesh != null)
                bottom = PoseClassic();
            else
            {
                foreach (var joint in joints)
                {
                    var node = joint.node;
                    int id = joint.group;
                    node.SetPositionAndRotation(pose[id].MultiplyPoint3x4(node.position), rotation[id] * node.rotation);
                }
                bottom = visual.FootHeight();
            }
        }
        float hover = (.036f * jump * jump + .021f * trot * Pow(Sin(stride), 2)) * ratio * weight;
        hover += .013f*speed*ground*ratio*Pow(Sin(stride),2);
        skins.AlignVisibleFeet(bottom, hover + flightHover);
        visual.UpdateIntroFire();
    }

    float PoseClassic()
    {
        var basis = filter.transform.localToWorldMatrix;
        var inverse = filter.transform.worldToLocalMatrix;
        for (int j = 0; j < 10; j++)
            local[j] = inverse * pose[j] * basis;
        var row = basis.GetRow(1);
        float bottom = float.PositiveInfinity;
        for (int k = 0; k < rest.Length; k++)
        {
            var mat = local[sections[k]];
            var v = mat.MultiplyPoint3x4(rest[k]);
            vertices[k] = v;
            outputNormals[k] = mat.MultiplyVector(normals[k]).normalized;
            bottom = Min(bottom, row.x * v.x + row.y * v.y + row.z * v.z + row.w);
        }
        mesh.SetVertices(vertices);
        mesh.SetNormals(outputNormals);
        return bottom;
    }
}
