using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Shared lighting and material setup for the playable house and editor captures.
public sealed class HallArtDirection : MonoBehaviour
{
    private readonly List<Material> owned = new List<Material>();
    public static void Lighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.265f, .307f, .375f);
        RenderSettings.ambientEquatorColor = new Color(.178f, .199f, .236f);
        RenderSettings.ambientGroundColor = new Color(.112f, .091f, .079f);
        RenderSettings.reflectionIntensity = .3f;
        QualitySettings.shadowDistance = 45;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.pixelLightCount = 12;
        QualitySettings.antiAliasing = 4;
    }

    Material Surface(string name, Color color, Texture texture, Texture normal, float scale, float smoothness)
    {
        var m = new Material(Resources.Load<Shader>("HallSurface"));
        m.name = name;
        m.color = color;
        if (texture != null)
            m.SetTexture("_MainTex", texture);
        if (normal != null)
            m.SetTexture("_BumpMap", normal);
        m.SetFloat("_Scale", scale);
        m.SetFloat("_Smoothness", smoothness);
        owned.Add(m);
        return m;
    }

    public void Apply()
    {
        Lighting();
        var plaster = Resources.Load<Texture2D>("HallMaterials/PlasterColor");
        var plasterNormal = Resources.Load<Texture2D>("HallMaterials/PlasterNormal");
        var wood = Resources.Load<Texture2D>("RoomOakFloor");
        var woodNormal = Resources.Load<Texture2D>("RoomOakFloorNormal");
        var wall = Surface("Muted warm grey painted plaster", new Color(.75f, .72f, .64f), plaster, plasterNormal, 2, .07f);
        wall.SetFloat("_KitchenFinish", 1);
        wall.SetTexture("_EntryPrint", Resources.Load<Texture2D>("HallMaterials/Honeysuckle"));
        wall.SetTexture("_RoughTex", Resources.Load<Texture2D>("HallMaterials/PlasterRough"));
        var ceiling = Surface("Matte painted ceiling", new Color(.77f, .73f, .63f), plaster, plasterNormal, 2, .04f);
        var floor = Surface("Worn natural oak boards", new Color(.68f, .63f, .55f), wood, woodNormal, 2.4f, .55f);
        floor.SetFloat("_PorchFinish", 3);
        floor.SetTexture("_RoughTex", Resources.Load<Texture2D>("Laundry/Patina"));
        ceiling.SetFloat("_PorchFinish", 4);
        ceiling.SetTexture("_RoughTex", Resources.Load<Texture2D>("Laundry/Patina"));
        var fabric = Surface("Woven burgundy hall runner", new Color(.32f, .13f, .105f), Resources.Load<Texture2D>("HallMaterials/RugWeave"), null, .6f, .03f);
        var trim = Surface("Old ivory painted joinery", new Color(.61f, .59f, .52f), plaster, plasterNormal, 1, .22f);
        foreach (var r in GetComponentsInChildren<MeshRenderer>())
        {
            var parent = r.transform;
            bool isFloor = false, isCeiling = false, isWall = false;
            while (parent != transform && parent != null)
            {
                string n = parent.name;
                isFloor |= n.Contains("imported floor");
                isCeiling |= n.EndsWith("ceiling");
                isWall |= n == "Imported wall panel" || n == "Imported window wall";
                parent = parent.parent;
            }

            var mats = r.sharedMaterials;
            for (int k = 0; k < mats.Length; k++)
            {
                string n = mats[k] != null ? mats[k].name : "";
                if (r.name == "Entrance runner")
                    mats[k] = fabric;
                else if (isFloor)
                    mats[k] = floor;
                else if (isCeiling)
                    mats[k] = ceiling;
                else if (isWall && n.Contains("body"))
                    mats[k] = wall;
                else if (isWall && n.Contains("glazing"))
                    mats[k] = trim;
            }

            r.sharedMaterials = mats;
        }

        InstallHouseModel(wood, woodNormal, plaster, plasterNormal, wall, ceiling, floor);
        InstallEntryProps(wood, woodNormal);
        AddHallLight();
    }

    void InstallHouseModel(Texture wood, Texture woodNormal, Texture plaster, Texture plasterNormal,
        Material wall, Material ceiling, Material floor)
    {
        var model = Resources.Load<GameObject>("HouseFinish/MotherHouseArchitecture");
        var house = Instantiate(model, transform, false);
        house.name = "Mother House architecture";
        // Blender's street-facing export is opposite the Unity plan axes.
        house.transform.localRotation = Quaternion.Euler(0, 180, 0);

        var oak = Surface("Dark oiled oak trim", new Color(.52f, .42f, .31f), wood, woodNormal, .95f, .24f);
        var paint = Surface("Weathered ivory casing", new Color(.78f, .75f, .66f), wood, woodNormal, 1.1f, .08f);
        var stone = Surface("Worn masonry", new Color(.57f, .52f, .44f), plaster, plasterNormal, .38f, .06f);
        var weatheredWood = Resources.Load<Texture2D>("HouseFinish/MotherHouseCellarShelfWood");
        var deck = Surface("Rain-worn porch boards and stone steps", new Color(.64f,.57f,.49f),
            weatheredWood, woodNormal, 1.8f, .34f);
        deck.SetFloat("_PorchFinish", 1);
        deck.SetTexture("_RoughTex", plaster);
        var tile = Surface("Worn glazed tile", new Color(.64f, .62f, .56f), plaster, plasterNormal, .65f, .28f);
        tile.SetFloat("_KitchenFinish", 2);
        var zinc = Surface("Oxidized zinc", new Color(.40f, .43f, .41f), plaster, plasterNormal, .55f, .24f);
        var shingles = Surface("Asphalt shingles", new Color(.49f, .50f, .46f),
            Resources.Load<Texture2D>("HouseFinish/ShingleCourses"), plasterNormal, 1.15f, .04f);

        var lookup = new Dictionary<string, Material>();
        Material FinishMaterial(Material imported)
        {
            var name = imported.name;
            if (lookup.TryGetValue(name, out var known))
                return known;

            Material result;
            if (name.StartsWith("Weathered sage"))
            {
                float tone = .91f + (name.Contains("course") && name.Length > 22 && char.IsDigit(name[22]) ? (name[22] - '0') * .027f : .04f);
                result = Surface(name, new Color(.56f, .66f, .51f) * tone, plaster, plasterNormal, 1.28f, .08f);
                result.SetFloat("_PorchFinish", 2);
                result.SetTexture("_EntryPrint", weatheredWood);
            }
            else if (name.StartsWith("Weathered warm plaster")) result = wall;
            else if (name.StartsWith("Old oak plank")) result = floor;
            else if (name.StartsWith("Worn ceramic")) result = tile;
            else if (name.StartsWith("Dark grey asphalt")) result = shingles;
            else if (name.Contains("glass")) result = imported;
            else if (name.StartsWith("Old zinc")) result = zinc;
            else if (name.Contains("stone") || name.Contains("masonry") || name.Contains("mortar")) result = stone;
            else if (name.Contains("ivory") || name.Contains("cream")) result = paint;
            else result = oak;

            lookup.Add(name, result);
            return result;
        }

        foreach (var renderer in house.GetComponentsInChildren<MeshRenderer>())
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                if (renderer.name == "Porch steps")
                    slots[i] = deck;
                else
                    slots[i] = slots[i] == null ? ceiling : FinishMaterial(slots[i]);
            }
            renderer.sharedMaterials = slots;
        }
    }

    void InstallEntryProps(Texture wood, Texture woodNormal)
    {
        var entry = new GameObject("Entry props").transform;
        entry.SetParent(transform, false);
        entry.localRotation = Quaternion.Euler(0, 180, 0);
        Instantiate(Resources.Load<GameObject>("HouseFinish/Entry/Hall"), entry, false);
        Instantiate(Resources.Load<GameObject>("HouseFinish/Entry/Porch"), entry, false);

        var grain = Resources.Load<Texture2D>("HouseFinish/DoorWalnutGrain");
        var weave = Resources.Load<Texture2D>("HallMaterials/RugWeave");
        var walnut = Surface("Worn entry walnut", new Color(.58f, .43f, .31f), wood, woodNormal, .58f, .17f);
        var finishes = new Dictionary<string, Material>
        {
            ["CedarEntrywalnut"] = Surface("Entry casing", new Color(.57f,.45f,.34f), grain, null, 1.15f, .22f),
            ["CedarEntrymoulding"] = Surface("Beaded trim", new Color(.69f,.53f,.38f), grain, null, 1.15f, .24f),
            ["CedarEntryopal"] = EntryGlass("Opal pendant", new Color(1f,.67f,.34f)),
            ["CedarEntrylamp"] = EntryGlass("Lit lantern", new Color(1.65f,.92f,.39f)),
            ["CedarEntrycotton"] = Surface("Mirror cover", new Color(.91f,.46f,.29f), weave, null, .23f, .07f),
            ["CedarEntrytwill"] = Surface("Faded indigo twill", new Color(.43f,.56f,.65f), weave, null, .15f, .07f),
            ["CedarEntrybinding"] = Surface("Denim seams", new Color(.64f,.69f,.71f), weave, null, .12f, .07f),
            ["CedarEntrywool"] = Surface("Claret wool", new Color(.74f,.32f,.22f), weave, null, .13f, .04f),
            ["CedarEntrystripe"] = Surface("Oatmeal yarn", new Color(.93f,.76f,.53f), weave, null, .13f, .04f),
            ["CedarEntrycoir"] = Surface("Coir mat", new Color(.62f,.42f,.24f), weave, null, .33f, .05f),
            ["Dark walnut"] = walnut,
            ["Exposed grain"] = walnut
        };
        foreach (var renderer in entry.GetComponentsInChildren<MeshRenderer>())
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                string key = slots[i].name;
                if (finishes.TryGetValue(key, out var finish))
                    slots[i] = finish;
                if (key == "CedarEntrykraft" || key == "CedarEntryclay")
                    AddEntryCollider(renderer);
            }
            renderer.sharedMaterials = slots;
            string name = renderer.name;
            if (name.Contains("opal pendant") || name.Contains("burning lantern"))
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (name == "Entry shoe bench" || name == "Entry open box" ||
                name == "Entry canvas duffel" || name == "Entry woven runner")
                AddEntryCollider(renderer);
        }
    }

    static void AddEntryCollider(MeshRenderer renderer)
    {
        var bounds = renderer.localBounds;
        var blocker = renderer.gameObject.AddComponent<BoxCollider>();
        blocker.center = bounds.center;
        blocker.size = bounds.size;
    }

    Material EntryGlass(string name, Color emission)
    {
        var glass = new Material(Shader.Find("Standard")) { name = name };
        glass.color = new Color(.88f, .68f, .42f);
        glass.EnableKeyword("_EMISSION");
        glass.SetColor("_EmissionColor", emission);
        owned.Add(glass);
        return glass;
    }

    void AddHallLight()
    {
        // Warm pool in the entrance, cooler dim light farther down the hall.
        var bounce = new GameObject("Hall reflected lamplight").AddComponent<Light>();
        bounce.transform.SetParent(transform, false);
        bounce.transform.localPosition = new Vector3(1.32f, 1.86f, -3.46f);
        bounce.color = new Color(1, .73f, .46f);
        bounce.intensity = 1.13f;
        bounce.range = 3.67f;
    }

    void OnDestroy()
    {
        foreach (var m in owned)
            if (m != null)
                Destroy(m);
    }
}
