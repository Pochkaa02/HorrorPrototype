using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class HouseCleaningMission
{
    bool boxExamined;
    [SerializeField] BoxCollider cellarStool;
    Vector3 seatedViewPosition;
    Quaternion seatedViewRotation;
    void FinishInspection()
    {
        if (reading.Kind == HouseCleaningKind.MusicBox)
        {
            view.transform.localPosition = seatedViewPosition;
            view.transform.localRotation = seatedViewRotation;
        }

        reading = null;
        walk?.SetCursorLocked(true);
    }

    void BuildCellar()
    {
        var room = new GameObject("Cellar").transform;
        room.SetParent(root.transform, false);
        room.localPosition = Vector3.down * 4;
        InstallCellarShell(room);
        InstallBrokenChandelier(room);
        BuildCellarStairs();
        var display = InstallCellarDisplay(room, out Vector3 seat);
        InstallCellarCandles(room);
        InstallCellarSaltPiles(room);
        InstallCellarRitualProps(room);
        var target = AddTarget("Шкатулка", HouseCleaningKind.MusicBox, seat + Vector3.up * .12f, new Vector3(.5f, .32f, .36f), "music-box");
        target.RelatedGeometry = display;
        target.Description = "Серебряная цепь обёрнута вокруг крышки. На латунном замке три барабана. Сбоку — маленький заводной ключ. Может, мама хранила здесь документы или украшения?";
        InstallMusicBox(target.transform);
    }

    Transform InstallCellarDisplay(Transform room, out Vector3 seat)
    {
        var display = new GameObject("Cellar stool and salt circle").transform;
        display.SetParent(room, false);
        display.localPosition = new Vector3(0, 0, .65f);
        var prefab = Resources.Load<GameObject>("HouseFinish/MotherHouseCellarDisplay");
        var model = Instantiate(prefab, display, false).transform;
        seat = model.Find("Box seat").position;
        // Масштаб импортированной модели относится к её сетке, коллайдер задаётся в метрах сцены.
        float seatHeight = seat.y - display.position.y;
        cellarStool = display.gameObject.AddComponent<BoxCollider>();
        cellarStool.center = Vector3.up * (seatHeight * .5f);
        cellarStool.size = new Vector3(.46f, seatHeight, .35f);

        var wood = Surface("Cellar stool wood", Color.white);
        wood.mainTexture = Resources.Load<Texture2D>("HouseFinish/MotherHouseCellarStoolWood");
        wood.SetFloat("_Glossiness", .16f);
        var fineSalt = CellarFloorDecal("Cellar salt powder", "HouseFinish/MotherHouseCellarSaltPowder", Color.white);
        var grains = Surface("Cellar salt coarse", new Color(.91f, .88f, .81f));
        grains.SetFloat("_Glossiness", .21f);
        var mutedGrains = Surface("Cellar salt muted", new Color(.70f, .72f, .68f));

        foreach (var meshRenderer in display.GetComponentsInChildren<MeshRenderer>())
        {
            string finish = meshRenderer.sharedMaterial.name;
            if (finish == "Cellar stool wood")
            {
                meshRenderer.sharedMaterial = wood;
                continue;
            }
            if (finish == "Cellar salt powder") meshRenderer.sharedMaterial = fineSalt;
            else if (finish == "Cellar salt coarse") meshRenderer.sharedMaterial = grains;
            else if (finish == "Cellar salt muted") meshRenderer.sharedMaterial = mutedGrains;
            else continue;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        return display;
    }

    void InstallCellarCandles(Transform room)
    {
        var positions = new Vector2[]
        {
            new Vector2(.95f, -.03f), new Vector2(-.18f, -.50f), new Vector2(-1.13f, .40f),
            new Vector2(-.90f, 1.42f), new Vector2(.06f, 1.80f), new Vector2(1.10f, 1.08f),
            new Vector2(-2.54f, -1.88f), new Vector2(-2.37f, .77f), new Vector2(-2.23f, 2.43f),
            new Vector2(-1.93f, 2.64f), new Vector2(2.35f, 2.39f), new Vector2(2.62f, .78f),
            new Vector2(1.47f, -1.46f), new Vector2(1.77f, -2.04f), new Vector2(-.92f, -2.44f)
        };
        var group = new GameObject("Spent candles").transform;
        group.SetParent(room, false);
        var prefab = Resources.Load<GameObject>("HouseFinish/MotherHouseSpentCandle");
        var wax = Surface("Cellar candle wax", Color.white);
        wax.mainTexture = Resources.Load<Texture2D>("HouseFinish/MotherHouseCandleWax");
        wax.SetFloat("_Glossiness", .24f);
        // Слабая подсветка материала заменяет рассеяние света внутри воска.
        wax.SetTexture("_EmissionMap", wax.mainTexture);
        wax.SetColor("_EmissionColor", new Color(.18f, .16f, .13f));
        wax.EnableKeyword("_EMISSION");
        wax.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        wax.enableInstancing = true;
        var charredWick = Surface("Cellar candle char", new Color(.11f, .09f, .072f));
        charredWick.enableInstancing = true;

        for (int index = 0; index < positions.Length; index++)
        {
            var candle = Instantiate(prefab, group, false).transform;
            candle.name = "Spent candle " + (index + 1);
            candle.localPosition = new Vector3(positions[index].x, 0, positions[index].y);
            candle.localRotation = Quaternion.Euler(0, index * 137.5f, 0) * candle.localRotation;
            candle.localScale *= .84f + (index * 7 % 8) * .045f;

            foreach (var meshRenderer in candle.GetComponentsInChildren<MeshRenderer>())
            {
                if (meshRenderer.sharedMaterial.name == "Warm smoked ivory wax")
                    meshRenderer.sharedMaterial = wax;
                else
                {
                    meshRenderer.sharedMaterial = charredWick;
                    meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }
    }

    void InstallCellarSaltPiles(Transform room)
    {
        var group = new GameObject("Scattered salt piles").transform;
        group.SetParent(room, false);
        var mound = Resources.Load<GameObject>("HouseFinish/MotherHouseCellarSaltMound");
        var spill = Resources.Load<GameObject>("HouseFinish/MotherHouseCellarSaltSpill");
        var core = Surface("Cellar piled salt", new Color(.91f, .86f, .76f));
        core.mainTexture = Resources.Load<Texture2D>("HouseFinish/MotherHouseCellarSaltGrain");
        core.SetFloat("_Glossiness", .16f);
        core.enableInstancing = true;
        var dust = CellarFloorDecal("Cellar salt spill dust", "HouseFinish/MotherHouseCellarSaltSpillDust",
            new Color(.90f, .87f, .81f, .70f));
        dust.SetFloat("_Glossiness", .10f);
        var crystals = Surface("Cellar salt light crystals", new Color(.92f, .90f, .85f));
        crystals.SetFloat("_Glossiness", .31f);
        crystals.enableInstancing = true;
        var muted = Surface("Cellar salt muted crystals", new Color(.73f, .73f, .68f));
        muted.SetFloat("_Glossiness", .18f);
        muted.enableInstancing = true;

        PlacePile(mound, "Compact salt mound near circle", 1.12f, -.35f, 17f, .62f);
        PlacePile(spill, "Wide salt spill near circle", 1.035f, -.298f, 34f, .48f);
        PlacePile(mound, "Compact salt mound by wall", -2.12f, 1.16f, 41f, .30f);
        PlacePile(spill, "Wide salt spill by wall", -2.16f, 1.10f, 73f, .40f);
        PlacePile(spill, "Wide salt spill by stairs", 1.53f, 2.51f, 78f, .31f);

        var traces = CellarFloorDecal("Cellar brushed salt", "HouseFinish/MotherHouseCellarSaltTraces",
            new Color(.96f, .93f, .86f));
        // Границы совпадают с расположением россыпи на текстуре пола.
        var saltTrace = CellarFace(room, "Brushed salt traces", new Vector3(-2.60f, .0014f, 2.88f),
            Vector3.right * 4.40f, Vector3.back * 3.63f, new Rect(0, 0, 1, 1), traces);
        saltTrace.shadowCastingMode = ShadowCastingMode.Off;

        void PlacePile(GameObject prefab, string name, float x, float z, float yaw, float scale)
        {
            var pile = Instantiate(prefab, group, false).transform;
            pile.name = name;
            pile.localPosition = new Vector3(x, 0, z);
            pile.localRotation = Quaternion.Euler(0, yaw, 0) * pile.localRotation;
            pile.localScale *= scale;

            foreach (var renderer in pile.GetComponentsInChildren<MeshRenderer>())
            {
                var imported = renderer.sharedMaterial;
                renderer.sharedMaterial = imported.name switch
                {
                    "Salt pile granular core" => core,
                    "Salt pile feathered dust" => dust,
                    "Salt pile bright crystal" => crystals,
                    "Salt pile muted crystal" => muted,
                    _ => imported
                };
                if (renderer.sharedMaterial == dust)
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }

    Material CellarFloorDecal(string name, string texture, Color tint)
    {
        var dust = Surface(name, tint);
        dust.mainTexture = Resources.Load<Texture2D>(texture);
        dust.SetFloat("_Mode", 2);
        dust.SetOverrideTag("RenderType", "Transparent");
        dust.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        dust.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        dust.SetInt("_ZWrite", 0);
        dust.EnableKeyword("_ALPHABLEND_ON");
        dust.renderQueue = (int)RenderQueue.Transparent;
        return dust;
    }

    Vector3 ClearSavedCellarFurniture(Vector3 position)
    {
        // Старое сохранение могло поставить игрока на место новой мебели.
        float clearance = player.radius + player.skinWidth;
        if (Overlaps(cellarStool, out Bounds stoolBounds))
            position.z = stoolBounds.min.z - .08f;
        if (Overlaps(cellarShelf, out Bounds shelfBounds))
            position.x = shelfBounds.max.x + .08f;
        return position;

        bool Overlaps(BoxCollider furniture, out Bounds bounds)
        {
            bounds = furniture.bounds;
            bounds.Expand(new Vector3(clearance * 2, 0, clearance * 2));
            return position.y <= bounds.max.y && position.x >= bounds.min.x && position.x <= bounds.max.x &&
                position.z >= bounds.min.z && position.z <= bounds.max.z;
        }
    }

    void InstallMusicBox(Transform target)
    {
        var prefab = Resources.Load<GameObject>("HouseFinish/MotherHouseMusicBox");
        var box = Instantiate(prefab, target, false);
        box.name = "Closed walnut music box";
        box.transform.localPosition = Vector3.down * .12f;

        var walnut = Surface("Music box walnut", new Color(.60f, .41f, .25f), "Mother House/Hall PBR");
        walnut.mainTexture = Resources.Load<Texture2D>("HouseFinish/DoorWalnutGrain");
        walnut.SetFloat("_Scale", .34f);
        walnut.SetFloat("_Smoothness", .34f);
        var brass = Surface("Music box aged brass", new Color(.69f, .47f, .21f));
        brass.SetFloat("_Metallic", .68f);
        brass.SetFloat("_Glossiness", .46f);
        var silver = Surface("Music box tarnished silver", new Color(.79f, .82f, .81f));
        silver.SetFloat("_Metallic", .53f);
        silver.SetFloat("_Glossiness", .46f);
        var mirror = Surface("Music box old mirror", new Color(.49f, .51f, .52f));
        mirror.SetFloat("_Metallic", .91f);
        mirror.SetFloat("_Glossiness", .79f);

        foreach (var renderer in box.GetComponentsInChildren<MeshRenderer>())
        {
            string finish = renderer.sharedMaterial.name;
            if (finish.StartsWith("Music walnut")) renderer.sharedMaterial = walnut;
            else if (finish.StartsWith("Music aged brass")) renderer.sharedMaterial = brass;
            else if (finish.StartsWith("Music tarnished silver") || renderer.name.Contains("Detachable silver chain")) renderer.sharedMaterial = silver;
            else if (finish.StartsWith("Tarnished lid mirror")) renderer.sharedMaterial = mirror;
        }
    }
}
