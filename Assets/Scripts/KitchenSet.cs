using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class HouseCleaningMission
{
    const string KitchenSetFolder = "KitchenSet/";

    static readonly HashSet<string> SolidKitchenFurniture = new HashSet<string>
    {
        "Vintage electric stove",
        "Vintage refrigerator",
        "Kitchen base cabinet south",
        "Kitchen sink cabinet",
        "Kitchen base cabinet north",
        "Kitchen wall cabinet south",
        "Kitchen wall cabinet north",
        "Open cardboard moving box"
    };

    [Serializable]
    sealed class KitchenFinishes
    {
        public KitchenFinish[] finishes;
    }

    [Serializable]
    sealed class KitchenFinish
    {
        public string name, label, alphaMode, baseMap, normalMap, surfaceMap, emissionMap;
        public float[] color, emission;
        public float cutoff, metallic, normalScale, smoothness;
    }

    void BuildKitchenAndDiningSet()
    {
        var model = Resources.Load<GameObject>(KitchenSetFolder + "MotherHouseKitchenAndDiningSet");
        var group = Instantiate(model, root.transform, false).transform;
        group.name = "Kitchen and dining additions";

        ApplyKitchenMaterials(group, "MotherHouseKitchenAndDiningMaterials");
        BuildKitchenDetails(group);

        var lamp = new GameObject("Warm light below the dining pendant").AddComponent<Light>();
        lamp.transform.SetParent(group, false);
        lamp.transform.position = new Vector3(5.035f, 2.10f, 4.87f);
        lamp.color = new Color(1f, .66f, .36f);
        lamp.type = LightType.Point;
        lamp.intensity = 2.55f;
        lamp.range = 3.65f;
        lamp.shadows = LightShadows.Soft;
        lamp.shadowBias = .035f;
        lamp.shadowNormalBias = .10f;

        var slats = Resources.Load<Texture2D>(KitchenSetFolder + "SlatLight");
        WindowLight(group, "Sink window", new Vector3(6.70f, 2.18f, 1.48f),
            new Vector3(5.56f, .14f, 1.12f), 3.6f, slats);
        WindowLight(group, "Dining window", new Vector3(5.76f, 2.03f, 5.68f),
            new Vector3(5.11f, .76f, 4.44f), 2.2f, slats);
    }

    static void WindowLight(Transform parent, string name, Vector3 origin, Vector3 target,
        float intensity, Texture2D slats)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.position = origin;
        light.transform.LookAt(target);
        light.type = LightType.Spot;
        light.spotAngle = 61;
        light.range = 4.2f;
        light.color = new Color(.32f, .62f, 1f);
        light.intensity = intensity;
        light.cookie = slats;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = .82f;
        light.shadowBias = .025f;
        light.shadowNormalBias = .08f;
    }

    void ApplyKitchenMaterials(Transform group, string resource)
    {
        var manifest = Resources.Load<TextAsset>(KitchenSetFolder + resource);
        var finishes = new Dictionary<string, Material>();
        foreach (var info in JsonUtility.FromJson<KitchenFinishes>(manifest.text).finishes)
        {
            var material = MakeKitchenFinish(info);
            if (info.label == "Cabinetry.DistressedOlive" || info.label == "Cabinetry.DistressedOlive.Edge")
            {
                material.shader = Resources.Load<Shader>("Hearth/CabinetPaint");
                material.SetTexture("_Patina", Resources.Load<Texture2D>("Laundry/Patina"));
                material.SetTexture("_Timber", Resources.Load<Texture2D>("Laundry/Ash"));
                material.SetFloat("_Edge", info.label.EndsWith(".Edge", StringComparison.Ordinal) ? 1 : 0);
            }
            finishes.Add(info.name, material);
        }

        foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>())
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] != null && finishes.TryGetValue(slots[i].name, out var finish))
                    slots[i] = finish;
            renderer.sharedMaterials = slots;

            if (SolidKitchenFurniture.Contains(renderer.name))
            {
                var meshBounds = renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
                var collider = renderer.gameObject.AddComponent<BoxCollider>();
                collider.center = meshBounds.center;
                collider.size = meshBounds.size;
            }
        }
    }

    Material MakeKitchenFinish(KitchenFinish info)
    {
        var tint = new Color(info.color[0], info.color[1], info.color[2], info.color[3]).gamma;
        var material = info.alphaMode == "BLEND"
            ? CellarTransparentSurface(info.label, tint, info.smoothness)
            : Surface(info.label, tint);
        material.SetFloat("_Metallic", info.metallic);
        material.SetFloat("_Glossiness", info.smoothness);
        if (info.alphaMode == "MASK")
        {
            material.SetFloat("_Mode", 1);
            material.SetFloat("_Cutoff", info.cutoff);
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
        }

        if (!string.IsNullOrEmpty(info.baseMap))
            material.mainTexture = Resources.Load<Texture2D>(KitchenSetFolder + info.baseMap);
        if (!string.IsNullOrEmpty(info.normalMap))
        {
            material.SetTexture("_BumpMap", Resources.Load<Texture2D>(KitchenSetFolder + info.normalMap));
            material.SetFloat("_BumpScale", info.normalScale);
            material.EnableKeyword("_NORMALMAP");
        }
        if (!string.IsNullOrEmpty(info.surfaceMap))
        {
            material.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(KitchenSetFolder + info.surfaceMap));
            material.SetFloat("_GlossMapScale", 1);
            material.EnableKeyword("_METALLICGLOSSMAP");
        }

        var emission = new Color(info.emission[0], info.emission[1], info.emission[2]);
        if (emission.maxColorComponent > 0)
        {
            if (!string.IsNullOrEmpty(info.emissionMap))
                material.SetTexture("_EmissionMap", Resources.Load<Texture2D>(KitchenSetFolder + info.emissionMap));
            material.SetColor("_EmissionColor", emission);
            material.EnableKeyword("_EMISSION");
        }

        return material;
    }
}
