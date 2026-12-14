using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

internal static class BalloonDogCategoryRotor
{
    public enum Variant { Legacy, Common, Uncommon, Rare, Epic, Aurora, IceCrystal, Khora, Ninetail, Arlecchino }

    private static readonly Color[] ArlecchinoColors =
    {
        new Color(.071f, .059f, .081f),
        new Color(.88f, .83f, .81f),
        new Color(.45f, .021f, .049f),
        new Color(.97f, .045f, .080f)
    };

    private static readonly Color[] NinetailColors =
    {
        new Color(.81f, .51f, .38f),
        new Color(.99f, .83f, .85f),
        new Color(.94f, .26f, .51f),
        new Color(.23f, .88f, .90f),
        new Color(.99f, .27f, .16f),
        new Color(1f, .86f, .51f),
        new Color(.47f, .19f, .116f)
    };

    private static readonly Color[] KhoraColors =
    {
        new Color(.86f, .61f, .292f),
        new Color(.32f, .104f, .49f),
        new Color(.176f, .056f, .282f),
        new Color(.66f, .36f, .82f),
        new Color(.72f, .16f, .98f)
    };

    private static readonly Color[] IceCrystalColors =
    {
        new Color(.58f, .77f, .94f),
        new Color(.85f, .94f, 1f),
        new Color(.43f, .54f, .69f),
        new Color(.16f, .72f, .98f)
    };

    private static readonly Color[] CommonColors =
    {
        new Color(.96f, .84f, .64f),
        new Color(.96f, .61f, .105f),
        new Color(.78f, .44f, .115f),
        new Color(.72f, .50f, .32f)
    };
    private static readonly Color[] UncommonColors =
    {
        new Color(.32f, .76f, .53f),
        new Color(.055f, .225f, .18f),
        new Color(.085f, .12f, .27f),
        new Color(.89f, .64f, .26f)
    };
    private static readonly Color[] RareColors =
    {
        new Color(.54f, .22f, .78f),
        new Color(.96f, .87f, .76f),
        new Color(.12f, .075f, .22f),
        new Color(.73f, .47f, .94f)
    };
    private static readonly Color[] EpicColors =
    {
        new Color(.24f, .084f, .35f),
        new Color(.12f, .75f, .79f),
        new Color(.225f, .128f, .51f),
        new Color(.66f, .31f, .82f),
        new Color(.105f, .065f, .174f)
    };
    private static readonly Color[] AuroraColors =
    {
        new Color(.82f, .91f, 1f),
        new Color(.55f, .73f, .91f),
        new Color(.57f, .68f, .80f),
        new Color(.32f, .88f, .98f)
    };

    private sealed class Part
    {
        public Mesh Mesh;
        public Material[] Materials;
    }

    private sealed class Model
    {
        public Part Rotor;
        public Part Mount;
        public Part CounterRotor;
        public Part Lantern;
        public Material MetallicMaterial;
    }

    private static Model common;
    private static Model uncommon;
    private static Model rare;
    private static Model epic;
    private static Model aurora;
    private static Model iceCrystal;
    private static Model khora;
    private static Model ninetail;
    private static Model arlecchino;
    private static Mesh auroraHaloMesh;
    private static Mesh iceCrystalHaloMesh;
    private static Material auroraHaloMaterial;
    private static Mesh khoraHaloMesh;
    private static Material khoraHaloMaterial;

    public static Variant ResolveVariant(string skinId)
    {
        // Use the approved skin groups independently of the in-game economy catalog.
        return skinId switch
        {
            "classic" or "skin_caramel" or "skin_rainbow" or "skin_watermelon" or
            "skin_Baker_Rigged" or "skin_FrostTrim_Rigged" or "skin_OceanPearl_Rigged" or
            "skin_Sailor_Rigged" => Variant.Common,
            "skin_ConstructionWorker_Rigged" or "skin_Gardener_Rigged" or "skin_EmberStripe_Rigged" or
            "skin_Firefighter_Rigged" or "skin_SakuraBloomDog_Rigged" or "skin_MidnightStars_Rigged" or
            "skin_PostalCarrier_Rigged" or "skin_RainyDay_Rigged" => Variant.Uncommon,
            "skin_clown" or "skin_dino" or "skin_honey" or "skin_pirate" or
            "skin_emeraldsmall_Rigged" or "skin_smallstorm_Rigged" or "skin_worker" or
            "skin_PearlDog_Rigged" => Variant.Rare,
            "skin_cyber" or "skin_devil" or "skin_traxex" or "skin_ObsidianPhoenix_Rigged" or
            "skin_EmeraldDog_Rigged" or "skin_StormDog_Rigged" or "skin_CelestialDog_Rigged" or
            "skin_candy" => Variant.Epic,
            "skin_aurora" => Variant.Aurora,
            "skin_archleenio" => Variant.Arlecchino,
            "skin_icecrystall" => Variant.IceCrystal,
            "skin_khora" => Variant.Khora,
            "skin_N\u0130NETA\u0130L" => Variant.Ninetail,
            _ => Variant.Legacy
        };
    }

    public static Transform Create(Transform parent, Variant variant, out Transform counterRotor, out Transform mount)
    {
        counterRotor = null;
        mount = null;
        Model model = variant switch
        {
            Variant.Common => common ??= LoadParts("BalloonDogCommonRotor", "Common", CommonColors),
            Variant.Uncommon => uncommon ??= LoadParts("BalloonDogUncommonRotor", "Uncommon", UncommonColors),
            Variant.Rare => rare ??= LoadParts("BalloonDogRareRotor", "Rare", RareColors),
            Variant.Epic => epic ??= LoadParts("BalloonDogEpicRotor", "Epic", EpicColors, .32f),
            Variant.Aurora => aurora ??= LoadParts("BalloonDogAuroraRotor", "Aurora", AuroraColors,
                .56f, shimmerSlot: 3),
            Variant.Arlecchino => arlecchino ??= LoadParts("BalloonDogArlecchinoRotor", "Arlecchino",
                ArlecchinoColors, .53f, shimmerSlot: 3, shimmerResource: "BalloonDogArlecchinoShimmer", metallicSlot: 0),
            Variant.IceCrystal => iceCrystal ??= LoadParts("BalloonDogIceCrystalRotor", "Ice Crystal",
                IceCrystalColors, .44f, shimmerSlot: 3, shimmerResource: "BalloonDogIceCrystalShimmer"),
            Variant.Khora => khora ??= LoadParts("BalloonDogKhoraRotor", "Khora",
                KhoraColors, .53f, shimmerSlot: 4, shimmerResource: "BalloonDogKhoraShimmer", metallicSlot: 0),
            Variant.Ninetail => ninetail ??= LoadParts("BalloonDogNinetailRotor", "Ninetail",
                NinetailColors, .61f, metallicSlot: 0, hasLantern: true, materialOverride: CreateNinetailMaterial),
            _ => null
        };
        if (model == null)
        {
            return null;
        }

        mount = CreatePart(variant + " Rotor Mount", model.Mount, parent);
        if (model.CounterRotor != null)
        {
            counterRotor = CreatePart(variant + " Counter Rotor", model.CounterRotor, parent);
        }
        Transform rotor = CreatePart(variant + " Spinning Rotor", model.Rotor, parent);
        if (variant == Variant.Aurora || variant == Variant.Khora || variant == Variant.IceCrystal)
        {
            CreateHalo(rotor, variant);
        }
        if (variant == Variant.Aurora || variant == Variant.Arlecchino)
        {
            BalloonDogLegendaryRotorRibbons.Attach(rotor, variant == Variant.Aurora);
        }
        if (variant == Variant.IceCrystal)
        {
            BalloonDogIceCrystalSnow.Create(parent);
        }
        if (variant == Variant.Khora)
        {
            BalloonDogKhoraChains.Attach(rotor, model.MetallicMaterial);
        }
        if (variant == Variant.Ninetail && model.Lantern != null)
        {
            Transform[] lanterns = new Transform[3];
            for (int index = 0; index < lanterns.Length; index++)
            {
                lanterns[index] = CreatePart("Ninetail Sakura Lantern", model.Lantern, rotor);
            }
            BalloonDogNinetailLanterns.Attach(rotor, lanterns);
        }
        return rotor;
    }

    private static Material CreateNinetailMaterial(int slot)
    {
        if (slot < 2 || slot > 5)
        {
            return null;
        }

        Shader shader = Resources.Load<Shader>("BalloonDogNinetailGlow");
        if (shader == null || !shader.isSupported)
        {
            return null;
        }

        Material material = new Material(shader) { name = "Ninetail Glow " + slot };
        material.SetColor("_Tint", NinetailColors[slot]);
        material.SetFloat("_Mode", slot - 2);
        return material;
    }

    private static void CreateHalo(Transform parent, Variant variant)
    {
        bool isKhora = variant == Variant.Khora;
        ref Material material = ref (isKhora ? ref khoraHaloMaterial : ref auroraHaloMaterial);
        if (material == null)
        {
            Shader shader = Resources.Load<Shader>(isKhora ? "BalloonDogKhoraHalo" : "BalloonDogAuroraHalo");
            if (shader == null || !shader.isSupported)
            {
                return;
            }

            material = new Material(shader) { name = isKhora ? "Khora Halo" : "Aurora Halo" };
        }

        Mesh mesh = variant switch
        {
            Variant.Khora => khoraHaloMesh ??= BuildHaloBillboards(true),
            Variant.IceCrystal => iceCrystalHaloMesh ??= BalloonDogIceCrystalSnow.BuildHaloMesh(),
            _ => auroraHaloMesh ??= BuildHaloBillboards(false)
        };

        GameObject halo = new GameObject("Crystal and Tip Halos", typeof(MeshFilter), typeof(MeshRenderer));
        halo.layer = parent.gameObject.layer;
        halo.transform.SetParent(parent, false);
        halo.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = halo.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private static Mesh BuildHaloBillboards(bool isKhora)
    {
        int count = isKhora ? 7 : 5;
        Vector3[] centers = new Vector3[count * 4];
        Vector2[] corners = new Vector2[centers.Length];
        Vector2[] settings = new Vector2[centers.Length];
        int[] indices = new int[count * 6];
        Vector2[] square = { new Vector2(-1f, -1f), new Vector2(1f, -1f),
            new Vector2(1f, 1f), new Vector2(-1f, 1f) };

        for (int mark = 0; mark < count; mark++)
        {
            Vector3 center = new Vector3(0f, .645f, 0f);
            float radius = .24f;
            if (isKhora && mark > 0)
            {
                bool tip = mark >= 4;
                int blade = (mark - 1) % 3;
                Quaternion angle = Quaternion.Euler(0f, 72f + 120f * blade, 0f);
                center = angle * (tip ? new Vector3(.457f, .574f, 1.758f) : new Vector3(-.005f, .595f, .478f));
                radius = tip ? .132f : .15f;
            }
            else if (isKhora)
            {
                center = new Vector3(0f, .849f, 0f);
                radius = .30f;
            }
            else if (mark > 0)
            {
                int blade = mark - 1;
                bool longBlade = blade % 2 == 0;
                Quaternion angle = Quaternion.Euler(0f, 45f + 90f * blade, 0f);
                center = angle * new Vector3(longBlade ? .30f : .25f, .575f, longBlade ? 1.40f : .966f);
                radius = .135f;
            }

            int first = mark * 4;
            for (int corner = 0; corner < 4; corner++)
            {
                centers[first + corner] = center;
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

        Mesh mesh = new Mesh
        {
            name = isKhora ? "Khora Halo Billboards" : "Aurora Halo Billboards",
            vertices = centers,
            uv = corners,
            uv2 = settings,
            triangles = indices,
            bounds = new Bounds(new Vector3(0f, .65f, 0f),
                isKhora ? new Vector3(4.2f, 1.1f, 4.2f) : new Vector3(3.6f, .8f, 3.6f))
        };
        mesh.UploadMeshData(true);
        return mesh;
    }

    private static Model LoadParts(string resourceName, string label, Color[] colors,
        float smoothness = .68f, int shimmerSlot = -1, string shimmerResource = "BalloonDogAuroraShimmer",
        int metallicSlot = -1, bool hasLantern = false, System.Func<int, Material> materialOverride = null)
    {
        TextAsset model = Resources.Load<TextAsset>(resourceName);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (model == null || shader == null)
        {
            return null;
        }

        Shader shimmerShader = shimmerSlot >= 0 ? Resources.Load<Shader>(shimmerResource) : null;
        Material[] materials = new Material[colors.Length];
        for (int index = 0; index < materials.Length; index++)
        {
            Material custom = materialOverride?.Invoke(index);
            if (custom != null)
            {
                materials[index] = custom;
                continue;
            }

            if (index == shimmerSlot && shimmerShader != null && shimmerShader.isSupported)
            {
                materials[index] = new Material(shimmerShader) { name = label + " Rotor Shimmer" };
                continue;
            }

            Material material = new Material(shader)
            {
                name = label + " Rotor Material " + index,
                color = colors[index]
            };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (index == metallicSlot && material.HasProperty("_Metallic")) material.SetFloat("_Metallic", .42f);
            materials[index] = material;
        }

        using (BinaryReader source = new BinaryReader(new MemoryStream(model.bytes)))
        {
            Model result = new Model
            {
                Rotor = ReadPart(source, label + " Rotor", materials),
                Mount = ReadPart(source, label + " Mount", materials),
                MetallicMaterial = metallicSlot >= 0 ? materials[metallicSlot] : null
            };
            if (source.BaseStream.Position < source.BaseStream.Length)
            {
                Part extra = ReadPart(source, label + (hasLantern ? " Lantern" : " Counter Rotor"), materials);
                if (hasLantern)
                {
                    result.Lantern = extra;
                }
                else
                {
                    result.CounterRotor = extra;
                }
            }
            return result;
        }
    }

    private static Part ReadPart(BinaryReader source, string meshName, Material[] materials)
    {
        int vertexCount = source.ReadUInt16();
        int subMeshCount = source.ReadUInt16();
        Vector3[] positions = new Vector3[vertexCount];
        Vector3[] normals = new Vector3[vertexCount];
        for (int index = 0; index < vertexCount; index++)
        {
            positions[index] = ReadVector(source);
            normals[index] = ReadVector(source);
        }
        Mesh mesh = new Mesh
        {
            name = meshName,
            vertices = positions,
            normals = normals,
            subMeshCount = subMeshCount
        };

        Material[] partMaterials = new Material[subMeshCount];
        for (int subMesh = 0; subMesh < subMeshCount; subMesh++)
        {
            partMaterials[subMesh] = materials[source.ReadUInt16()];
            int indexCount = source.ReadUInt16();
            int[] indices = new int[indexCount];
            for (int index = 0; index < indexCount; index++)
            {
                indices[index] = source.ReadUInt16();
            }
            mesh.SetTriangles(indices, subMesh, false);
        }
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
        return new Part { Mesh = mesh, Materials = partMaterials };
    }

    private static Vector3 ReadVector(BinaryReader source)
    {
        return new Vector3(source.ReadSingle(), source.ReadSingle(), source.ReadSingle());
    }

    private static Transform CreatePart(string name, Part part, Transform parent)
    {
        GameObject instance = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        instance.layer = parent.gameObject.layer;
        instance.transform.SetParent(parent, false);
        instance.GetComponent<MeshFilter>().sharedMesh = part.Mesh;
        MeshRenderer renderer = instance.GetComponent<MeshRenderer>();
        renderer.sharedMaterials = part.Materials;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return instance.transform;
    }
}
