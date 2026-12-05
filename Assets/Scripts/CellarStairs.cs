using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class HouseCleaningMission
{
    EpisodeDoorRig cellarDoor;
    [SerializeField] HouseCleaningTarget cellarMail, cellarKey;
    [SerializeField] Transform letters;
    [SerializeField] Vector3 lettersOnSaucer, lettersOnTable;
    [SerializeField] Transform cellarStairwell;
    bool cellarMailMoved, cellarKeyTaken, cellarUnlocked, cellarDoorTried;
    void BuildCellarStairs()
    {
        var prefab = Resources.Load<GameObject>("HouseFinish/MotherHouseCellarStairwell");
        cellarStairwell = Instantiate(prefab, root.transform, false).transform;
        cellarStairwell.name = "Basement staircase";
        var treads = StairTimber("Stair worn tread timber", new Color(.76f, .68f, .54f), .20f);
        var stringers = StairTimber("Stair dark structural timber", new Color(.55f, .48f, .38f), .14f);
        var handrail = StairTimber("Stair polished handrail timber", new Color(.75f, .64f, .47f), .25f);
        var plaster = CellarSurface("Stairwell damp render", "HallMaterials/PlasterColor",
            "HallMaterials/PlasterNormal", new Color(.69f, .65f, .59f), .10f);
        plaster.shader = Resources.Load<Shader>("HallSurface");
        plaster.SetFloat("_KitchenFinish", 7);
        plaster.SetFloat("_Scale", 1.64f);
        plaster.SetFloat("_NormalStrength", .45f);
        plaster.SetTexture("_RoughTex", Resources.Load<Texture2D>("HallMaterials/PlasterRough"));
        var cobweb = CellarTransparentSurface("Torn cellar cobweb silk", new Color(.72f, .69f, .62f, .61f), .13f);

        foreach (var part in cellarStairwell.GetComponentsInChildren<MeshFilter>(true))
        {
            var meshRenderer = part.GetComponent<MeshRenderer>();
            if (part.name.StartsWith("Stair collision ", System.StringComparison.Ordinal))
            {
                // Направляющие из Blender задают коллизии в тех же координатах, что и доски.
                part.gameObject.SetActive(true);
                meshRenderer.enabled = false;
                var collider = part.gameObject.AddComponent<BoxCollider>();
                collider.center = part.sharedMesh.bounds.center;
                collider.size = part.sharedMesh.bounds.size;
                continue;
            }

            switch (meshRenderer.sharedMaterial.name)
            {
                case "Stair worn tread timber":
                    meshRenderer.sharedMaterial = treads;
                    break;
                case "Stair dark structural timber":
                    meshRenderer.sharedMaterial = stringers;
                    break;
                case "Stair polished handrail timber":
                    meshRenderer.sharedMaterial = handrail;
                    break;
                case "Stairwell damp render":
                    meshRenderer.sharedMaterial = plaster;
                    break;
                case "Torn cellar cobweb silk":
                    meshRenderer.sharedMaterial = cobweb;
                    meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
                    break;
            }
        }
    }

    Material StairTimber(string name, Color tint, float smoothness)
    {
        var material = CellarSurface(name, "RoomOakFloor", "RoomOakFloorNormal", tint, smoothness);
        material.SetFloat("_BumpScale", .33f);
        return material;
    }

    Vector3 AlignSavedCellarStairs(Vector3 position)
    {
        if (position.x < .04f || position.x > 3.05f || position.z < 2.64f || position.z > 5.95f)
            return position;

        // Выбираем ближайшую по высоте ступень: нижний марш проходит под верхней площадкой.
        float height = position.y;
        float closest = .44f;
        foreach (var hit in Physics.RaycastAll(position + Vector3.up * .46f, Vector3.down, .92f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.normal.y < .95f || !hit.collider.transform.IsChildOf(cellarStairwell))
                continue;
            float distance = Mathf.Abs(hit.point.y - position.y);
            if (distance < closest)
            {
                closest = distance;
                height = hit.point.y + .015f;
            }
        }
        position.y = height;
        return position;
    }

    void BuildCellarKey(Vector3 tabletopPosition)
    {
        var saucer = PlaceModel("MotherHouseCellarKeySaucer", "Key saucer", "Cobalt porcelain saucer", root.transform);
        saucer.position = tabletopPosition + Vector3.up * .0007f;
        Bounds saucerBounds = BoundsOf(saucer.GetComponentsInChildren<MeshRenderer>());

        // Ключ лежит в углублении блюдца, а нижний конверт опирается на ободок.
        cellarKey = AddTarget("Ключ от подвала", HouseCleaningKind.CellarKey, tabletopPosition + Vector3.up * .014f,
            new Vector3(.16f, .06f, .11f), "cellar-key");
        var key = PlaceModel("MotherHouseBasementKey", "Brass basement key", "Aged brass of the basement key", cellarKey.transform);
        key.localPosition = Vector3.down * .0046f;
        key.localRotation = Quaternion.Euler(0, -28, 0) * key.localRotation;

        lettersOnSaucer = new Vector3(tabletopPosition.x, saucerBounds.max.y + .0004f, tabletopPosition.z);
        lettersOnTable = tabletopPosition + new Vector3(.168f, .0008f, .133f);
        cellarMail = AddTarget("Письма", HouseCleaningKind.CellarMail, lettersOnSaucer + Vector3.up * .004f,
            new Vector3(.24f, .048f, .17f), "cellar-mail");
        letters = PlaceModel("MotherHouseCellarLetters", "Unopened letters", "Worn envelope paper", root.transform);
        SetCellarMail(false);

        Transform PlaceModel(string resource, string name, string finish, Transform parent)
        {
            var model = Instantiate(Resources.Load<GameObject>("DiningFurniture/" + resource), parent, false);
            model.name = name;
            var material = DiningTexturedMaterial(finish, resource);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial = material;
            return model.transform;
        }
    }

    void SetCellarMail(bool moved)
    {
        cellarMailMoved = moved;
        letters.position = moved ? lettersOnTable : lettersOnSaucer;
        cellarMail.gameObject.SetActive(!moved);
        cellarKey.gameObject.SetActive(moved && !cellarKeyTaken);
    }

    void UseCellarItem(HouseCleaningTarget target)
    {
        if (target.Kind == HouseCleaningKind.CellarDoor)
        {
            if (!cellarKeyTaken)
            {
                cellarDoorTried = true;
                Caption("Заперто. Мама клала ключ в блюдце. Поищу его среди писем в столовой.", 6);
            }
            else
            {
                Audio.Cue(cellarUnlocked ? "wood" : "key", target.transform.position, .45f);
                cellarUnlocked = true;
                cellarDoor.Set(!cellarDoor.Open);
            }
        }
        else if (target.Kind == HouseCleaningKind.CellarMail)
        {
            SetCellarMail(true);
            Audio.Cue("key", target.transform.position, .18f);
        }
        else if (cellarMailMoved && !cellarKeyTaken)
        {
            cellarKeyTaken = true;
            cellarKey.Collect();
            Caption("Ключ от подвала", 2);
        }

        SaveNow();
    }
}
