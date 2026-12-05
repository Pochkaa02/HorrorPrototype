using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class HouseCleaningMission
{
    [field: SerializeField] internal Transform MarthaChair { get; private set; }

    void BuildLivingRoom()
    {
        var room = Instantiate(Resources.Load<GameObject>("LivingRoom/Room"), root.transform, false);
        room.name = "Mother House living room";
        room.transform.localRotation = Quaternion.Euler(0, 180, 0);
        MarthaChair = new GameObject("Living room chair").transform;
        MarthaChair.SetParent(root.transform, false);
        MarthaChair.SetPositionAndRotation(new Vector3(-5.87f, .076f, 1.615f), Quaternion.Euler(0, -72, 0));
        var seat = Instantiate(Resources.Load<GameObject>("LivingRoom/Chair"), MarthaChair, false);
        seat.transform.localRotation = Quaternion.Euler(0, 180, 0);

        var finishes = LivingRoomMaterials();
        ApplyLivingRoomMaterials(room, finishes);
        ApplyLivingRoomMaterials(seat, finishes);

        // Коллизия кресла движется вместе с ним при событии и загрузке.
        var chairBody = MarthaChair.gameObject.AddComponent<BoxCollider>();
        chairBody.center = new Vector3(0, .55f, 0);
        chairBody.size = new Vector3(.87f, 1.1f, .8f);
        BlockFurniture("Sofa", -4.52f, 5.18f, 2.38f, .9f, 1.04f);
        BlockFurniture("Coffee table", -4.55f, 3.54f, 1.16f, .64f, .44f);
        BlockFurniture("Side table", -2.86f, 5.11f, .51f, .53f, .59f);
        BlockFurniture("TV cabinet", -2.46f, 3.1f, .65f, 1.31f, 1.35f);
        BlockFurniture("Bookcase", -6.6f, 2.78f, .42f, 1.43f, 2.17f);
        BlockFurniture("Floor lamp", -6.46f, .941f, .35f, .35f, 1.62f);

        void BlockFurniture(string label, float x, float z, float width, float depth, float height)
        {
            var body = new GameObject(label).AddComponent<BoxCollider>();
            body.transform.SetParent(room.transform, false);
            body.transform.position = new Vector3(x, .076f + height / 2, z);
            body.size = new Vector3(width, height, depth);
        }

        var lamp = new GameObject("Martha's reading lamp").AddComponent<Light>();
        lamp.transform.SetParent(room.transform, false);
        lamp.transform.position = new Vector3(-6.42f, 1.49f, .96f);
        lamp.color = new Color(1f, .63f, .31f);
        lamp.range = 3.6f;
        lamp.intensity = 1.84f;
        lamp.shadows = LightShadows.Soft;
        lamp.shadowBias = .025f;
        var dusk = new GameObject("Blue hour behind sofa").AddComponent<Light>();
        dusk.transform.SetParent(room.transform, false);
        dusk.transform.position = new Vector3(-4.97f, 1.83f, 5.45f);
        dusk.color = new Color(.34f, .55f, 1f);
        dusk.intensity = 1.35f;
        dusk.range = 3.75f;
        var bounce = new GameObject("Reading lamp reflected light").AddComponent<Light>();
        bounce.transform.SetParent(room.transform, false);
        bounce.transform.position = new Vector3(-5.18f, 1.68f, 2.1f);
        bounce.color = new Color(1f, .72f, .49f);
        bounce.range = 3.1f;
        bounce.intensity = .77f;
    }

    Dictionary<string, Material> LivingRoomMaterials()
    {
        var result = new Dictionary<string, Material>();
        var album = Resources.Load<Texture2D>("LivingRoom/Album");
        var grain = Resources.Load<Texture2D>("HouseFinish/DoorWalnutGrain");
        var normal = Resources.Load<Texture2D>("KitchenSet/Normal142");
        var data = Resources.Load<TextAsset>("LivingRoom/Finishes");
        foreach (var info in JsonUtility.FromJson<KitchenFinishes>(data.text).finishes)
        {
            var finish = MakeKitchenFinish(info);
            result.Add(info.name, finish);
            switch (info.name)
            {
                case "Parlorrug":
                case "Parlordamask":
                case "Parlorboy":
                case "Parlormother":
                    finish.mainTexture = album;
                    break;
                case "Parlorphoto":
                    finish.mainTexture = Resources.Load<Texture2D>("DiningFurniture/MotherHouseMarthaAndEvan");
                    break;
                case "Parlorwalnut":
                case "Parlorrim":
                case "Parlorwood":
                    finish.mainTexture = grain;
                    finish.color *= 1.5f;
                    break;
                case "Parlorvelvet":
                    finish.mainTexture = Resources.Load<Texture2D>("LivingRoom/Brocade");
                    finish.color *= 1.32f;
                    break;
                case "Parlorspines":
                    finish.mainTexture = Resources.Load<Texture2D>("LivingRoom/Bindings");
                    break;
                case "Parlorplaid":
                    finish.mainTexture = Resources.Load<Texture2D>("LivingRoom/Tartan");
                    break;
                case "Parlorvelour":
                case "Parlorlinen":
                    finish.mainTexture = Resources.Load<Texture2D>("HallMaterials/RugWeave");
                    finish.color *= 1.4f;
                    finish.mainTextureScale = Vector2.one * 3;
                    break;
            }
            if (info.name == "Parlorplaid" || info.name == "Parlorvelvet" || info.name == "Parlorvelour" ||
                info.name == "Parlordamask" || info.name == "Parlorrug")
            {
                finish.SetTexture("_BumpMap", normal);
                finish.SetFloat("_BumpScale", .46f);
                finish.EnableKeyword("_NORMALMAP");
            }
        }
        return result;
    }

    static void ApplyLivingRoomMaterials(GameObject model, Dictionary<string, Material> finishes)
    {
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.sharedMaterial = finishes[renderer.sharedMaterial.name];
            if (renderer.name.StartsWith("Lamp ", System.StringComparison.Ordinal))
                renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
