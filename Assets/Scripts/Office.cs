using UnityEngine;

public sealed partial class HouseCleaningMission
{
    void BuildOffice()
    {
        var room = Instantiate(Resources.Load<GameObject>("Office/Room"), root.transform, false);
        room.name = "Mother House office";
        room.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var data = Resources.Load<TextAsset>("Office/Finishes");
        var finishes = new System.Collections.Generic.Dictionary<string, Material>();
        foreach (var info in JsonUtility.FromJson<KitchenFinishes>(data.text).finishes)
        {
            var material = MakeKitchenFinish(info);
            finishes.Add(info.name, material);
            switch (info.name)
            {
                case "Studywalnut":
                case "Studyrim":
                    material.mainTexture = Resources.Load<Texture2D>("HouseFinish/DoorWalnutGrain");
                    material.color *= 1.55f;
                    break;
                case "Studyphoto":
                    material.mainTexture = Resources.Load<Texture2D>("DiningFurniture/MotherHouseMarthaAndEvan");
                    break;
                case "Studyplaid":
                    material.mainTexture = Resources.Load<Texture2D>("LivingRoom/Tartan");
                    break;
                case "Studyboy":
                    material.mainTexture = Resources.Load<Texture2D>("LivingRoom/Album");
                    break;
                case "Studyinventory":
                    material.mainTexture = Resources.Load<Texture2D>("Office/Inventory");
                    break;
                case "Studyhide":
                    material.mainTexture = Resources.Load<Texture2D>("Office/Hide");
                    material.mainTextureScale = Vector2.one * 3;
                    break;
                case "Studykilim":
                    material.mainTexture = Resources.Load<Texture2D>("Office/Kilim");
                    break;
            }
        }
        foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterial = finishes[renderer.sharedMaterial.name];

        Block("Writing desk", 5.12f, -5.34f, 1.88f, .82f, .79f);
        Block("Leather chair", 5.07f, -4.43f, .68f, .72f, 1.05f);
        Block("Library", 6.61f, -3.55f, .48f, 1.95f, 2.25f);
        Block("Basket", 3.4f, -3.76f, .34f, .34f, .37f);
        Block("Files", 3.66f, -5.35f, .99f, .64f, 1.2f);
        Block("Archive boxes", 6.26f, -1.98f, 1.02f, .45f, .65f);
        Block("Open box", 6.54f, -4.85f, .46f, .36f, .35f);
        var lamp = new GameObject("Office desk light").AddComponent<Light>();
        lamp.transform.SetParent(room.transform, false);
        lamp.transform.position = new Vector3(4.48f, 1.155f, -5.33f);
        lamp.range = 2.2f;
        lamp.color = new Color(1, .71f, .43f);
        lamp.intensity = 1.25f;
        RoomLight(room.transform, "Rain over the desk", new Vector3(5.81f, 1.58f, -5.45f), new Color(.53f, .69f, .90f), .84f, 2.52f);
        Audio.RoomLoop(room.transform, "Laundry/RainOnPane", new Vector3(5.90f, 1.68f, -5.83f), .14f, 3.2f);

        void Block(string label, float x, float z, float width, float depth, float height)
        {
            var body = new GameObject(label).AddComponent<BoxCollider>();
            body.transform.SetParent(room.transform, false);
            body.transform.position = new Vector3(x, .076f + height / 2, z);
            body.size = new Vector3(width, height, depth);
        }
    }
}
