using System.Collections.Generic;
using UnityEngine;

public sealed partial class HouseCleaningMission
{
    void FinishSharedRooms()
    {
        LoadHouseholdRoom("Restoration");
        var room = LoadHouseholdRoom("Keepsakes");
        var dusk = new Color(.49f, .71f, 1f);
        RoomLight(room, "Living room blue hour", new Vector3(-6.34f,1.82f,4.41f), dusk, 1.63f, 3.64f, true);
        RoomLight(room, "Office window return", new Vector3(6.45f,1.82f,-2.57f), dusk, 1.29f, 3.16f, true);
        RoomLight(room, "Laundry sill bounce", new Vector3(-6.39f,1.82f,-.96f), dusk, .79f, 2.42f, true);
        RoomLight(room, "Kitchen rainy sky", new Vector3(6.49f,1.96f,1.31f), dusk, 1.47f, 3.45f, true);
        RoomLight(room, "Dining window return", new Vector3(4.28f,1.65f,5.51f), dusk, 1.46f, 3.49f, true);
        FurnitureBody(room, "Umbrella crock", -1.72f, -4.12f, .25f, .25f, .44f);
        RoomLight(room, "Porch glass bounce", new Vector3(-1.14f, 1.29f, -4.14f), new Color(.54f, .72f, 1), 1.53f, 2.85f);
        RoomLight(room, "Light on the coffee table", new Vector3(-4.17f, 1.44f, 3.54f), new Color(1, .78f, .59f), 1.18f, 3.16f);
        RoomLight(room, "Curtain bounce", new Vector3(-3.36f, 1.77f, 2.45f), new Color(.65f, .73f, .86f), .62f, 2.73f);
        Audio.RoomLoop(room, "Laundry/RainOnPane", new Vector3(-6.86f, 1.52f, 2.61f), .17f, 3.65f);

        // Свет проходит через проём лестницы. Свечи и разбитая люстра остаются погашенными.
        var spill = new GameObject("Stair spill through cellar opening").AddComponent<Light>();
        spill.transform.SetParent(room, false);
        spill.transform.position = new Vector3(.52f, -1.58f, 2.82f);
        spill.transform.LookAt(new Vector3(0, -3.47f, .65f));
        spill.type = LightType.Spot;
        spill.spotAngle = 108;
        spill.range = 7.25f;
        spill.color = new Color(1, .79f, .57f);
        spill.intensity = 2.87f;
        spill.shadowStrength = .68f;
        // Рассеянный свет лестницы, без огня в люстре и свечах.
        RoomLight(room, "Stair return on masonry", new Vector3(.45f,-2.18f,2.14f),
            new Color(.65f,.74f,.95f), 1.23f, 5.46f, true);
        spill.shadows = LightShadows.Soft;
        spill.shadowBias = .018f;
        spill.shadowNormalBias = .13f;
    }

    void FinishKitchen()
    {
        var room = LoadHouseholdRoom("Hearth");
        RoomLight(room, "Counter work light", new Vector3(5.61f, 1.412f, -.515f), new Color(1, .78f, .53f), 1.52f, 1.49f, true);
        RoomLight(room, "Sink enamel bounce", new Vector3(6.06f, 1.55f, 1.29f), new Color(.63f, .77f, .98f), .93f, 1.85f);
        RoomLight(room, "Dining window bounce", new Vector3(6.42f, 1.69f, 4.01f), new Color(.58f, .72f, .94f), 1.06f, 2.63f);
        Audio.RoomLoop(room, "Laundry/RainOnPane", new Vector3(6.82f, 1.71f, 1.30f), .16f, 3.35f);
    }

    [SerializeField] Light corridorLamp, corridorBounce;
    [SerializeField] Transform pendulum, hourHand, minuteHand;
    [SerializeField] AudioSource escapement;

    void SetClockPose()
    {
        // Один оборот аудиопетли соответствует полному колебанию маятника длиной 705 мм.
        float phase = escapement != null && escapement.isPlaying
            ? escapement.time / escapement.clip.length
            : playSeconds / 1.6844f;
        pendulum.rotation = Quaternion.AngleAxis(3.5f * Mathf.Cos(phase * 2 * Mathf.PI), Vector3.right);
        minuteHand.rotation = Quaternion.AngleAxis(playSeconds / 10, Vector3.right);
        hourHand.rotation = Quaternion.AngleAxis(playSeconds / 120, Vector3.right);
    }

    internal void DarkenCorridor()
    {
        corridorLamp.enabled = false;
        corridorBounce.enabled = false;
    }

    void BuildGallery(HouseArchitecture house)
    {
        var room = LoadHouseholdRoom("Gallery");
        FurnitureBody(room, "Longcase clock", -1.701f, 2.968f, .39f, .62f, 2.18f);
        FurnitureBody(room, "Entry console", 2.64f, -3.332f, .476f, 1.413f, .76f);
        RoomLight(room, "Console reflected light", new Vector3(2.59f, 1.66f, -2.63f), new Color(1, .76f, .52f), 2.02f, 3.44f, true);
        var dial = new Vector3(-1.56f, 1.82f, 2.968f);
        pendulum = RoomPivot(room, "Clock pendulum", new Vector3(-1.754f, 1.44f, 2.968f));
        hourHand = RoomPivot(room, "Hour hand", dial);
        minuteHand = RoomPivot(room, "Minute hand", dial);
        escapement = Audio.RoomLoop(room, "Gallery/Escapement", dial, .20f, 3.25f);
        corridorLamp = house.CorridorLamp;
        corridorBounce = RoomLight(room, "Hall plaster bounce", new Vector3(-1.08f, 1.97f, 2.15f), new Color(1, .77f, .53f), 1.29f, 3.29f);
        RoomLight(room, "Stair turn lamp", new Vector3(.46f, -.46f, 5.45f), new Color(1, .63f, .32f), 2.2f, 3.1f, true);
        RoomLight(room, "Rain on stair windows", new Vector3(1.97f, 1.21f, 5.58f), new Color(.54f, .70f, 1), 1.5f, 3.2f);
    }

    void BuildBathrooms()
    {
        var bath = LoadHouseholdRoom("Bath");
        FurnitureBody(bath, "Enamel tub", 2.545f, 0, .71f, 1.55f, .49f, .129f);
        FurnitureBody(bath, "Oak vanity", .798f, .55f, .90f, .47f, .77f, .129f);
        FurnitureBody(bath, "Bathroom toilet", 1.68f, .45f, .40f, .64f, .47f, .129f);
        RoomLight(bath, "Bell shade", new Vector3(.8f, 1.994f, .465f), new Color(1, .75f, .48f), 1.77f, 3.45f, true);
        RoomLight(bath, "Tile bounce", new Vector3(1.9f, 1.48f, -.18f), new Color(1, .82f, .67f), 1.45f, 2.5f);

        var guest = LoadHouseholdRoom("Guest");
        FurnitureBody(guest, "Wall basin", -.332f, 4.99f, .47f, .60f, .74f, .18f);
        FurnitureBody(guest, "Guest toilet", -1.17f, 5.51f, .40f, .64f, .47f, .129f);
        RoomLight(guest, "Guest wall light", new Vector3(-.42f, 1.994f, 4.99f), new Color(1, .74f, .46f), 1.78f, 3f, true);
        RoomLight(guest, "North window", new Vector3(-1.21f, 1.56f, 5.68f), new Color(.52f, .71f, 1), 1.52f, 2.63f, true);
    }

    void BuildPantry()
    {
        var room = LoadHouseholdRoom("Pantry");
        RoomLight(room, "Shelf bounce", new Vector3(1.68f, 1.41f, 2.03f), new Color(1, .78f, .52f), 1.94f, 2.84f, true);
        RoomLight(room, "Reflection from the utility wall", new Vector3(1.42f, 1.12f, 1.94f), new Color(1, .82f, .61f), 1.12f, 1.84f);
        FurnitureBody(room, "Galvanized shelves", 2.67f, 1.845f, .40f, 1.55f, 2.14f);
        FurnitureBody(room, "Milk crates", .366f, 1.845f, .438f, .387f, .56f);
    }

    static Light RoomLight(Transform room, string label, Vector3 position, Color color, float intensity, float range, bool shadows = false)
    {
        var light = new GameObject(label).AddComponent<Light>();
        light.transform.SetParent(room, false);
        light.transform.position = position;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.renderMode = LightRenderMode.ForcePixel;
        if (shadows)
        {
            light.shadows = LightShadows.Soft;
            light.shadowNormalBias = .12f;
            light.shadowBias = .025f;
        }
        return light;
    }

    Transform LoadHouseholdRoom(string folder)
    {
        var room = Instantiate(Resources.Load<GameObject>(folder + "/Room"), root.transform, false);
        room.name = "Mother House " + folder;
        room.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var data = Resources.Load<TextAsset>(folder + "/Finishes");
        var finishes = new Dictionary<string, Material>();
        foreach (var info in JsonUtility.FromJson<KitchenFinishes>(data.text).finishes)
        {
            var material = MakeKitchenFinish(info);
            finishes.Add(info.name, material);
            switch (info.name)
            {
                case "Home_beam":
                    HouseholdFinish(material, 2, "HouseFinish/MotherHouseCellarShelfWood");
                    material.color = new Color(.71f, .64f, .55f);
                    break;
                case "Home_rim":
                case "Home_walnut":
                case "Home_oak":
                    HouseholdFinish(material, 2, "Laundry/Ash");
                    material.color *= 1.2f;
                    break;
                case "Home_sage":
                case "Home_paper":
                case "Home_olive":
                    HouseholdFinish(material, 3);
                    break;
                case "Home_HomeStitch":
                case "Home_Plate0":
                case "Home_Plate1":
                case "Home_Plate2":
                case "Home_Grocer":
                    material.mainTexture = Resources.Load<Texture2D>(folder + "/" + info.name.Substring(5));
                    break;
                case "Home_carpet":
                    HouseholdFinish(material, 4, "Gallery/Runner");
                    break;
                case "Home_octagon":
                    HouseholdFinish(material, 5, "Laundry/Octagon");
                    break;
                case "Home_terry":
                    HouseholdFinish(material, 4, "HallMaterials/RugWeave");
                    break;
                case "Home_cotton":
                    HouseholdFinish(material, 4);
                    material.color = new Color(.69f, .68f, .63f);
                    break;
                case "Home_tile":
                case "Home_enamel":
                case "Home_milk":
                    HouseholdFinish(material, 1);
                    break;
            }
        }
        foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.sharedMaterial = finishes[renderer.sharedMaterial.name];
            if (renderer.name.StartsWith("Foyer sconce"))
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return room.transform;
    }

    static void HouseholdFinish(Material material, float finish, string texture = null)
    {
        material.shader = Resources.Load<Shader>("Laundry/Weathered");
        material.SetTexture("_Patina", Resources.Load<Texture2D>("Laundry/Patina"));
        material.SetFloat("_Finish", finish);
        if (texture != null)
            material.mainTexture = Resources.Load<Texture2D>(texture);
    }

    static void FurnitureBody(Transform room, string label, float x, float z, float width, float depth, float height, float bottom = .079f)
    {
        var body = new GameObject(label).AddComponent<BoxCollider>();
        body.transform.SetParent(room, false);
        body.transform.position = new Vector3(x, bottom + height / 2, z);
        body.size = new Vector3(width, height, depth);
    }
}
