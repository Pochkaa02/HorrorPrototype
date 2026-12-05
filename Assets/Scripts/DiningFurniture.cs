using System.Collections.Generic;
using UnityEngine;

public sealed partial class HouseCleaningMission
{
    void BuildDiningFurniture()
    {
        var group = new GameObject("Dining furniture").transform;
        group.SetParent(root.transform, false);
        var buffetOak = Surface("Oiled buffet oak", Color.white);
        buffetOak.mainTexture = Resources.Load<Texture2D>("DiningFurniture/MotherHouseDiningBuffetOak");
        buffetOak.SetFloat("_Glossiness", .23f);
        var frameWood = Surface("Dark walnut photo frame", new Color(.65f, .57f, .48f));
        frameWood.mainTexture = buffetOak.mainTexture;
        frameWood.SetFloat("_Glossiness", .27f);
        var portrait = Surface("Martha and Evan on the porch", Color.white);
        portrait.mainTexture = Resources.Load<Texture2D>("DiningFurniture/MotherHouseMarthaAndEvan");
        var brass = Surface("Tarnished buffet brass", new Color(.58f, .44f, .28f));
        brass.SetFloat("_Metallic", .46f);
        brass.SetFloat("_Glossiness", .35f);

        var finishes = new Dictionary<string, Material>
        {
            ["Kitchen_Table_01.AgedVarnishedOak"] = DiningTexturedMaterial("Aged dining table oak", "MotherHouseDiningTable"),
            ["Kitchen_Table_01.WornEdges"] = Surface("Worn edges of the tabletop", new Color(.21f, .11f, .045f).gamma),
            ["Kitchen_Table_01.SurfaceWear"] = Surface("Exposed fibres in the tabletop", new Color(.24f, .135f, .055f).gamma),
            ["KitchenChair.01.AgedWalnut"] = DiningTexturedMaterial("Walnut chair finish 01", "MotherHouseDiningChair01"),
            ["KitchenChair.02.AgedWalnut"] = DiningTexturedMaterial("Walnut chair finish 02", "MotherHouseDiningChair02"),
            ["Kitchen_Bowl_01.Ceramic"] = DiningTexturedMaterial("Ceramic dinner bowl", "MotherHouseDinnerBowl"),
            ["Kitchen_Bowl_01.Stripe"] = Surface("Blue bowl rim", new Color(.018f, .045f, .075f).gamma),
            ["Buffet oak"] = buffetOak,
            ["Buffet rubbed moulding"] = Surface("Worn buffet moulding", new Color(.25f, .131f, .060f).gamma),
            ["Buffet shadowed joints"] = Surface("Dark cabinet joinery", new Color(.102f, .055f, .025f).gamma),
            ["Buffet tarnished pulls"] = brass,
            ["Buffet frame walnut"] = frameWood,
            ["Buffet frame brass fillet"] = brass,
            ["Buffet photo paper mat"] = Surface("Yellowed photo mount", new Color(.82f, .75f, .64f)),
            ["Buffet Martha and Evan photograph"] = portrait,
            ["Buffet photo backing"] = Surface("Cardboard photo backing", new Color(.125f, .113f, .082f).gamma)
        };
        finishes["Kitchen_Bowl_01.Stripe"].SetFloat("_Glossiness", .66f);

        var table = Place("Dining table", "MotherHouseDiningTable", group, OnFloor(5.035f, 4.87f), 0);
        var tableBounds = BoundsOf(table.GetComponentsInChildren<MeshRenderer>());
        AddFurnitureCollider(table, tableBounds.size);
        float tabletop = tableBounds.max.y;
        Place("Ceramic bowl on dining table", "MotherHouseDinnerBowl", table,
            new Vector3(5.24f, tabletop, 5.03f), -17f);
        BuildCellarKey(new Vector3(4.57f, tabletop, 4.64f));

        var buffet = Place("Low dining sideboard", "MotherHouseDiningBuffet", group, OnFloor(3.48f, 4.67f), 90);
        AddFurnitureCollider(buffet, new Vector3(.835f, .748f, .344f));
        // Заправленный стул оставляет проход вдоль буфета со стороны холла.
        Chair("Dining chair by hall wall", "MotherHouseDiningChair01", 4.57f, 4.88f, 90f);
        Chair("Dining chair by window", "MotherHouseDiningChair02", 4.96f, 5.56f, 167f);
        Chair("Dining chair by east wall", "MotherHouseDiningChair01", 5.88f, 4.88f, 268f);
        Chair("Dining chair by kitchen", "MotherHouseDiningChair02", 5.10f, 4.44f, 6f);

        Vector3 OnFloor(float x, float z)
        {
            var position = new Vector3(x, 0, z);
            position.y = FloorY(position);
            return position;
        }

        void Chair(string name, string resource, float x, float z, float yaw)
        {
            var chair = Place(name, resource, group, OnFloor(x, z), yaw);
            // Ножки, сиденье и спинка занимают всю глубину стула.
            AddFurnitureCollider(chair, new Vector3(.40f, .85f, .43f));
        }

        Transform Place(string name, string resource, Transform parent, Vector3 position, float yaw)
        {
            var item = new GameObject(name).transform;
            item.SetParent(parent, false);
            item.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            var model = Instantiate(Resources.Load<GameObject>("DiningFurniture/" + resource), item, false);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] != null && finishes.TryGetValue(slots[i].name, out var finish))
                        slots[i] = finish;
                renderer.sharedMaterials = slots;
            }
            return item;
        }
    }

    Material DiningTexturedMaterial(string name, string texture)
    {
        var material = Surface(name, Color.white);
        string folder = "DiningFurniture/" + texture;
        material.mainTexture = Resources.Load<Texture2D>(folder + "Color");
        material.SetTexture("_BumpMap", Resources.Load<Texture2D>(folder + "Normal"));
        material.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(folder + "Smoothness"));
        material.SetFloat("_BumpScale", .75f);
        material.SetFloat("_GlossMapScale", 1);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICGLOSSMAP");
        return material;
    }

    static void AddFurnitureCollider(Transform item, Vector3 size)
    {
        var collider = item.gameObject.AddComponent<BoxCollider>();
        collider.center = Vector3.up * (size.y * .5f);
        collider.size = size;
    }
}
