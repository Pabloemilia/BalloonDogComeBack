using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal static class BalloonDogLegendaryRotorRibbons
{
    private static Mesh auroraMesh;
    private static Mesh arlecchinoMesh;
    private static Material auroraMaterial;
    private static Material arlecchinoMaterial;

    public static void Attach(Transform rotor, bool aurora)
    {
        BalloonDogLegendaryRotorParticles.Attach(rotor, aurora);
        ref Material material = ref (aurora ? ref auroraMaterial : ref arlecchinoMaterial);
        if (material == null)
        {
            Shader shader = Resources.Load<Shader>("BalloonDogLegendaryRotorRibbon");
            if (shader == null || !shader.isSupported)
            {
                return;
            }
            material = new Material(shader) { name = aurora ? "Aurora Northern Light" : "Arlecchino Scarlet Light" };
            material.SetFloat("_Aurora", aurora ? 1f : 0f);
        }

        Mesh mesh = aurora ? auroraMesh ??= BuildAurora() : arlecchinoMesh ??= BuildArlecchino();
        GameObject effect = new GameObject(material.name, typeof(MeshFilter), typeof(MeshRenderer));
        effect.layer = rotor.gameObject.layer;
        effect.transform.SetParent(rotor, false);
        effect.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = effect.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static Mesh BuildAurora()
    {
        RibbonMesh mesh = new RibbonMesh();
        AddAura(mesh, 1.48f, 4);
        for (int blade = 0; blade < 4; blade++)
        {
            Quaternion yaw = Quaternion.Euler(0f, 45f + 90f * blade, 0f);
            float length = blade % 2 == 0 ? 1f : .69f;
            for (int strand = 0; strand < 2; strand++)
            {
                bool curtain = strand == 0;
                mesh.AddStrip(17, (t, side) =>
                {
                    float envelope = Mathf.Sin(Mathf.PI * t);
                    float drift = Mathf.Sin(t * 7f + strand * 2f) * .032f;
                    float x = Mathf.Lerp(.111f, .374f, t) * Mathf.Sqrt(length) + drift;
                    float baseY = .49f + t * t * .17f;
                    float y = curtain ? baseY + envelope * (1f + side) * .155f : baseY + .06f;
                    if (!curtain) x += .056f + side * .050f * envelope;
                    return yaw * new Vector3(x, y, Mathf.Lerp(.43f, 1.51f, t) * length);
                }, blade * .17f + strand * .26f, curtain ? .9f : .7f);
            }
            AddAuroraVeils(mesh, yaw, length, blade);
        }
        return mesh.Build("Aurora Northern Light Ribbons");
    }

    private static void AddAuroraVeils(RibbonMesh mesh, Quaternion yaw, float length, int blade)
    {
        for (int veil = 0; veil < 2; veil++)
        {
            float outer = veil == 0 ? 1f : 0f;
            mesh.AddStrip(22, (t, side) =>
            {
                float breath = Mathf.Sin(t * Mathf.PI);
                float reach = (.79f + .54f * outer) * length + .19f * t;
                float curve = (.11f + .14f * outer) + .39f * t * t;
                float fold = (side * (.037f + .083f * breath));
                float drop = (.95f + .43f * outer) * t;
                return yaw * new Vector3(curve + fold, .56f - drop, reach - fold * .32f);
            }, blade * .24f + veil * .14f, 4f);
        }
    }

    private static Mesh BuildArlecchino()
    {
        RibbonMesh mesh = new RibbonMesh();
        AddAura(mesh, 1.73f, 3);
        for (int blade = 0; blade < 3; blade++)
        {
            float start = .27f + blade * 2f * Mathf.PI / 3f;
            AddScytheWake(mesh, start, blade * .31f);
            for (int stroke = 0; stroke < 3; stroke++)
            {
                int band = stroke;
                mesh.AddStrip(19, (t, side) =>
                {
                    float angle = start + .48f + t * (band == 0 ? 1.68f : 1.30f) + band * .09f;
                    float r = (band == 0 ? 1.70f : 1.59f - band * .18f) +
                        Mathf.Sin(t * Mathf.PI * 1.30f + band) * (band == 0 ? .025f : .115f);
                    r += side * (band == 0 ? .054f : .032f) * Mathf.Sin(t * Mathf.PI);
                    return new Vector3(Mathf.Sin(angle) * r, .595f + band * .025f, Mathf.Cos(angle) * r);
                }, blade * .23f + band * .13f, stroke == 0 ? 1f : .56f);
            }

            for (int spark = 0; spark < 3; spark++)
            {
                float angle = start + .76f + spark * .36f;
                Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                Vector3 center = radial * (1.34f + .16f * spark) + Vector3.up * (.66f + .04f * spark);
                mesh.AddStrip(5, (t, side) => center + tangent * ((t - .5f) * .126f) +
                    radial * (side * .034f * Mathf.Sin(t * Mathf.PI)),
                    blade * .26f + spark * .16f, 1.35f);
            }
        }
        return mesh.Build("Arlecchino Scarlet Arcs and Sparks");
    }

    private static void AddScytheWake(RibbonMesh mesh, float heading, float phase)
    {
        Quaternion blade = Quaternion.Euler(0f, heading * Mathf.Rad2Deg, 0f);
        for (int strand = 0; strand < 2; strand++)
        {
            float offset = strand * .10f;
            mesh.AddStrip(22, (t, side) =>
            {
                float envelope = Mathf.Sin(Mathf.PI * t);
                float hook = t * t;
                float reach = Mathf.Lerp(.70f, 1.77f - offset, t) - .13f * hook * hook;
                float sweep = .15f + .59f * hook + offset;
                float curl = envelope * (.075f + .06f * Mathf.Sin(t * 19f + offset * 8f));
                float height = .63f + .11f * t + curl * side + offset * .36f;
                return blade * new Vector3(sweep + side * envelope * .10f, height, reach);
            }, phase + offset, 3f);
        }
    }

    private static void AddAura(RibbonMesh mesh, float radius, int sections)
    {
        for (int index = 0; index < sections; index++)
        {
            float phase = index / (float)sections;
            float heading = phase * 2f * Mathf.PI;
            mesh.AddStrip(28, (t, side) =>
            {
                float taper = Mathf.Sin(Mathf.PI * t);
                float angle = heading + t * (2.18f * Mathf.PI / sections);
                float curl = Mathf.Sin(t * 6.2f + heading);
                float distance = radius + .15f * taper + .048f * curl;
                distance += side * (.075f + .15f * taper);
                float height = .59f + taper * (.045f + .065f * curl) + side * taper * .10f;
                return new Vector3(Mathf.Sin(angle) * distance, height, Mathf.Cos(angle) * distance);
            }, phase, 2f);
        }
    }

    private sealed class RibbonMesh
    {
        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<Vector2> settings = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        public void AddStrip(int segments, Func<float, float, Vector3> position, float phase, float strength)
        {
            int start = positions.Count;
            for (int row = 0; row <= segments; row++)
            {
                float t = row / (float)segments;
                positions.Add(position(t, -1f));
                positions.Add(position(t, 1f));
                uv.Add(new Vector2(t, 0f));
                uv.Add(new Vector2(t, 1f));
                settings.Add(new Vector2(phase, strength));
                settings.Add(new Vector2(phase, strength));
                if (row == 0) continue;

                int first = start + (row - 1) * 2;
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first + 2);
                triangles.Add(first + 1);
                triangles.Add(first + 3);
            }
        }

        public Mesh Build(string name)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, settings);
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
