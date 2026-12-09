using System.Collections.Generic;
using UnityEngine;

public sealed partial class HouseCleaningMission
{
    void BuildBedroom()
    {
        var room = Instantiate(Resources.Load<GameObject>("MarthaBedroom"), root.transform, false);
        room.name = "Martha bedroom";
        room.transform.SetPositionAndRotation(new Vector3(-4.5f, .076f, -4.55f), Quaternion.identity);
        var finishes = new Dictionary<string, Material>();
        foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                string name = slots[i].name;
                if (!finishes.TryGetValue(name, out var material))
                {
                    material = BedroomFinish(name, slots[i].color);
                    finishes.Add(name, material);
                }
                slots[i] = material;
            }
            renderer.sharedMaterials = slots;
            // Коллизии только у крупной мебели и чемодана.
            if (renderer.name.StartsWith("Bedroom Nightstand", System.StringComparison.Ordinal)
                || renderer.name == "Bedroom 01 Bed frame" || renderer.name == "Bedroom 08 Wardrobe"
                || renderer.name == "Bedroom 09 Dresser" || renderer.name == "Bedroom 14 Suitcase")
                renderer.gameObject.AddComponent<BoxCollider>();
        }

        var lamp = room.transform.Find("Bedroom 04 Lamp").GetComponent<Renderer>();
        BedroomLight("Martha bedside lamp", lamp.bounds.center + Vector3.up * .43f,
            new Color(1f, .63f, .34f), 1.65f, 3.1f);
        BedroomLight("Bedroom twilight", new Vector3(-3.55f, 1.82f, -5.3f),
            new Color(.53f, .70f, 1f), 1.26f, 3.9f);
        BedroomLight("Bedroom window bounce", new Vector3(-6.34f, 1.68f, -4.22f),
            new Color(.57f, .68f, .87f), .86f, 3.5f);

        void BedroomLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(room.transform, false);
            light.transform.position = position;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
        }
    }

    Material BedroomFinish(string name, Color tint)
    {
        var material = Surface(name, tint);
        switch (name)
        {
            case "Aged walnut":
            case "Waxed edges":
                material.mainTexture = Resources.Load<Texture2D>("HouseFinish/DoorWalnutGrain");
                material.color *= 1.5f;
                break;
            case "Album":
                material.mainTexture = Resources.Load<Texture2D>("DiningFurniture/MotherHouseMarthaAndEvan");
                material.color = Color.white;
                break;
            case "Claret quilt":
                material.mainTexture = Resources.Load<Texture2D>("LivingRoom/Brocade");
                material.color = new Color(.73f, .38f, .29f);
                break;
            case "Washed linen":
            case "Faded cotton":
                material.mainTexture = Resources.Load<Texture2D>("HallMaterials/RugWeave");
                material.mainTextureScale = Vector2.one * 3;
                break;
            case "Oxidized brass":
                material.SetFloat("_Metallic", .64f);
                material.SetFloat("_Glossiness", .43f);
                break;
        }
        return material;
    }
}
