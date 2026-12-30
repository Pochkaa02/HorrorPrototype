using System.Collections.Generic;
using UnityEngine;

public sealed partial class HouseCleaningMission
{
    void BuildLaundry()
    {
        var room = Instantiate(Resources.Load<GameObject>("Laundry/Room"), root.transform, false);
        room.name = "Mother House laundry";
        room.transform.localRotation = Quaternion.Euler(0, 180, 0);
        // Верх плитки в прачечной на 50 мм выше основания модели.
        room.transform.localPosition = Vector3.up * .05f;
        var data = Resources.Load<TextAsset>("Laundry/Finishes");
        var finishes = new Dictionary<string, Material>();
        var surface = Resources.Load<Shader>("Laundry/Weathered");
        var patina = Resources.Load<Texture2D>("Laundry/Patina");
        foreach (var info in JsonUtility.FromJson<KitchenFinishes>(data.text).finishes)
        {
            var material = MakeKitchenFinish(info);
            finishes.Add(info.name, material);
            switch (info.name)
            {
                case "Wash_basin":
                case "Wash_cream":
                case "Wash_enamel":
                case "Wash_porcelain":
                    SetFinish(material, 1);
                    break;
                case "Wash_sage":
                    SetFinish(material, 3);
                    material.color = new Color(.41f, .48f, .41f);
                    break;
                case "Wash_walnut":
                case "Wash_rim":
                    SetFinish(material, 2);
                    material.mainTexture = Resources.Load<Texture2D>("Laundry/Ash");
                    material.color *= 1.2f;
                    break;
                case "Wash_clay":
                case "Wash_flax":
                case "Wash_olive":
                case "Wash_ochre":
                case "Wash_cotton":
                case "Wash_stripe":
                    SetFinish(material, 4);
                    material.mainTexture = Resources.Load<Texture2D>("HallMaterials/RugWeave");
                    material.color *= 1.4f;
                    break;
                case "Wash_octagon":
                    SetFinish(material, 5);
                    material.mainTexture = Resources.Load<Texture2D>("Laundry/Octagon");
                    break;
                case "Wash_dial":
                    material.mainTexture = Resources.Load<Texture2D>("Laundry/Dial");
                    break;
                case "Wash_Bluing":
                case "Wash_Bleach":
                case "Wash_Starch":
                    material.mainTexture = Resources.Load<Texture2D>("Laundry/" + info.name.Substring(5));
                    break;
                case "Wash_rating":
                    material.mainTexture = Resources.Load<Texture2D>("Laundry/Rating");
                    break;
                case "Wash_soap":
                    material.mainTexture = Resources.Load<Texture2D>("Laundry/Soap");
                    break;
            }
        }
        foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterial = finishes[renderer.sharedMaterial.name];

        Block("Westvale washer", -6.49f, -1.57f, .66f, .68f, .90f);
        Block("Laundry sink", -6.50f, -.582f, .60f, .71f, .85f);
        Block("Laundry counter", -5.27f, -.265f, 1.70f, .58f, .86f);

        var light = new GameObject("Laundry work light").AddComponent<Light>();
        light.transform.SetParent(room.transform, false);
        light.transform.position = new Vector3(-5.32f, 2.24f, -.74f);
        light.color = new Color(1, .73f, .46f);
        light.range = 3.22f;
        light.intensity = 2.30f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = .76f;
        light.shadowNormalBias = .12f;
        light.shadowBias = .025f;
        light.renderMode = LightRenderMode.ForcePixel;
        var window = new GameObject("Laundry window light").AddComponent<Light>();
        window.transform.SetParent(room.transform, false);
        window.transform.position = new Vector3(-6.35f, 1.82f, -1.08f);
        window.color = new Color(.63f, .74f, .91f);
        window.range = 2.54f;
        window.intensity = 1.26f;
        window.renderMode = LightRenderMode.ForcePixel;

        var bounce = new GameObject("Laundry reflected lamplight").AddComponent<Light>();
        bounce.transform.SetParent(room.transform, false);
        bounce.transform.position = new Vector3(-5.29f, 1.31f, -1.28f);
        bounce.color = new Color(1, .69f, .43f);
        bounce.range = 2.15f;
        bounce.intensity = 1.53f;

        laundryCross = RoomPivot(room.transform, "Votive cross", new Vector3(-5.57f, 1.69f, -2.082f));
        laundryHanger = RoomPivot(room.transform, "Loose hanger", new Vector3(-5.07f, 1.53f, -.178f));
        laundryLight = light;
        laundryBounce = bounce;
        laundryBulb = finishes["Wash_lamp"];
        bulbEmission = laundryBulb.GetColor("_EmissionColor");
        Audio.RoomLoop(room.transform, "Laundry/RainOnPane", new Vector3(-6.91f, 1.65f, -.9f), .34f, 3.65f);
        Audio.RoomLoop(room.transform, "Laundry/TapDrip", new Vector3(-6.55f, .88f, -.58f), .31f, 3.15f);
        foreach (var door in interiorDoors.Keys)
        {
            if (Vector2.Distance(new Vector2(door.transform.position.x, door.transform.position.z),
                    new Vector2(-4.825f, -2.2f)) > .17f) continue;
            var hinge = System.Array.Find(door.RelatedGeometry.GetComponentsInChildren<Transform>(), t => t.name == "Door hinge");
            foreach (var panel in door.RelatedGeometry.GetComponentsInChildren<MeshRenderer>())
            {
                if (!panel.enabled || !panel.sharedMaterial.name.Contains("walnut", System.StringComparison.OrdinalIgnoreCase)) continue;
                var worn = new Material(panel.sharedMaterial);
                materials.Add(worn);
                worn.SetVector("_LaundryHinge", new Vector4(hinge.transform.position.x, hinge.transform.position.z, 1, 0));
                panel.sharedMaterial = worn;
            }
        }

        void SetFinish(Material material, float finish)
        {
            material.shader = surface;
            material.SetTexture("_Patina", patina);
            material.SetFloat("_Finish", finish);
        }

        void Block(string label, float x, float z, float width, float depth, float height)
        {
            var body = new GameObject(label).AddComponent<BoxCollider>();
            body.transform.SetParent(room.transform, false);
            body.transform.position = new Vector3(x, .129f + height / 2, z);
            body.size = new Vector3(width, height, depth);
        }
    }

    [SerializeField] Transform laundryCross, laundryHanger;
    [SerializeField] Light laundryLight, laundryBounce;
    Material laundryBulb;
    [SerializeField] Color bulbEmission;
    float laundryClock, laundryImpulse = 10;
    bool laundryDisturbed;

    static Transform RoomPivot(Transform room, string prefix, Vector3 pivot)
    {
        var joint = new GameObject(prefix + " pivot").transform;
        joint.SetParent(room, false);
        joint.position = pivot;
        joint.rotation = Quaternion.identity;
        foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
            if (renderer.name.StartsWith(prefix, System.StringComparison.Ordinal))
                renderer.transform.SetParent(joint, true);
        return joint;
    }

    static bool IsLaundryDirt(HouseCleaningTarget target)
    {
        return target.Id == "paper-3" || target.Id == "dust-3" || target.Id == "debris-3";
    }

    // Три сохранённые отметки об уборке определяют положение креста и после загрузки.
    void CheckLaundry(bool restoring)
    {
        if (laundryDisturbed || laundryCross == null) return;
        int cleaned = 0;
        foreach (var item in targets)
            if (IsLaundryDirt(item) && item.Collected) cleaned++;
        if (cleaned != 3) return;
        laundryDisturbed = true;
        if (restoring)
        {
            laundryCross.rotation = Quaternion.Euler(0, 0, 23);
            return;
        }
        laundryImpulse = 0;
        Audio.Cue("pipe", laundryHanger.position, .23f, .63f);
    }

    void AnimateLaundry(float dt)
    {
        laundryClock += dt;
        laundryImpulse += dt;
        float idle = 1.35f * Mathf.Sin(laundryClock * 2.4f);
        float kick = 31 * Mathf.Exp(-laundryImpulse * 1.22f) * Mathf.Sin(laundryImpulse * 9);
        laundryHanger.rotation = Quaternion.Euler(idle + kick, 0, 0);
        if (laundryImpulse > 1.8f + dt) return;
        float swing = Mathf.Min(1.8f, laundryImpulse);
        float tilt = 23 * (1 - Mathf.Exp(-swing * 3.8f) * Mathf.Cos(swing * 10));
        laundryCross.rotation = Quaternion.Euler(0, 0, swing >= 1.8f ? 23 : tilt);
        float fade = Mathf.SmoothStep(0, 1, (swing - .34f) / .45f);
        laundryLight.intensity = 2.30f * fade;
        laundryBounce.intensity = 1.53f * fade;
        laundryBulb.SetColor("_EmissionColor", bulbEmission * fade);
    }
}
