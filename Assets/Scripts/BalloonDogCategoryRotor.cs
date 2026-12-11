using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

internal static class BalloonDogCategoryRotor
{
    public enum Variant { Legacy, Common, Uncommon, Rare }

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

    private sealed class Part
    {
        public Mesh Mesh;
        public Material[] Materials;
    }

    private sealed class Model
    {
        public Part Rotor;
        public Part Mount;
    }

    private static Model common;
    private static Model uncommon;
    private static Model rare;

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
            _ => Variant.Legacy
        };
    }

    public static Transform Create(Transform parent, Variant variant)
    {
        Model model = variant switch
        {
            Variant.Common => common ??= LoadParts("BalloonDogCommonRotor", "Common", CommonColors),
            Variant.Uncommon => uncommon ??= LoadParts("BalloonDogUncommonRotor", "Uncommon", UncommonColors),
            Variant.Rare => rare ??= LoadParts("BalloonDogRareRotor", "Rare", RareColors),
            _ => null
        };
        if (model == null)
        {
            return null;
        }

        CreatePart(variant + " Rotor Mount", model.Mount, parent);
        return CreatePart(variant + " Spinning Rotor", model.Rotor, parent);
    }

    private static Model LoadParts(string resourceName, string label, Color[] colors)
    {
        TextAsset model = Resources.Load<TextAsset>(resourceName);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (model == null || shader == null)
        {
            return null;
        }

        Material[] materials = new Material[colors.Length];
        for (int index = 0; index < materials.Length; index++)
        {
            Material material = new Material(shader)
            {
                name = label + " Rotor Material " + index,
                color = colors[index]
            };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .68f);
            materials[index] = material;
        }

        using (BinaryReader source = new BinaryReader(new MemoryStream(model.bytes)))
        {
            return new Model
            {
                Rotor = ReadPart(source, label + " Rotor", materials),
                Mount = ReadPart(source, label + " Mount", materials)
            };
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
