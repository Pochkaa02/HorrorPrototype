using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Architectural detail is built in plan space (the parent scales only X and Z).
public sealed class HouseArchitecture : MonoBehaviour
{
    [field: SerializeField] public Light CorridorLamp { get; private set; }

    public Material Plaster
    {
        get;
        private set;
    }

    private HouseDoorArt doorArt;
    private Material siding, trim, roof, brick, oak, tile, stone, metal, glass, door, rug;
    private readonly List<Material> materials = new List<Material>();
    private readonly List<Mesh> meshes = new List<Mesh>();
    public void Initialize()
    {
        Plaster = Surface("Warm interior plaster", new Color(.68f, .65f, .57f), 1);
        siding = Surface("Ivory clapboard", new Color(.66f, .68f, .62f), 0);
        roof = Surface("Charcoal roof shingles", new Color(.13f, .16f, .18f), 2);
        brick = Surface("Brick foundation", new Color(.65f, .61f, .56f), 3);
        brick.mainTexture = Resources.Load<Texture2D>("StreetBrick");
        stone = Surface("Cut stone paving", new Color(.37f, .38f, .36f), 4);
        tile = Surface("Porcelain floor tiles", new Color(.51f, .52f, .48f), 5);
        trim = Standard("Painted timber trim", new Color(.82f, .81f, .73f), .22f);
        metal = Standard("Dark bronze hardware", new Color(.10f, .105f, .10f), .45f);
        metal.SetFloat("_Metallic", .65f);
        door = Standard("Walnut entrance doors", new Color(.16f, .09f, .047f), .25f);
        rug = Standard("Burgundy hall runner", new Color(.21f, .055f, .046f), .02f);
        oak = new Material(Resources.Load<Shader>("RoomOakFloor"));
        oak.name = "House oak floorboards";
        oak.SetTexture("_MainTex", Resources.Load<Texture2D>("RoomOakFloor"));
        oak.SetTexture("_BumpMap", Resources.Load<Texture2D>("RoomOakFloorNormal"));
        materials.Add(oak);
        glass = Standard("Window glass", new Color(.24f, .34f, .39f, .22f), .9f);
        glass.SetFloat("_Mode", 3);
        glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        glass.SetInt("_ZWrite", 0);
        glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        glass.renderQueue = 3000;
    }

    private Material Surface(string name, Color color, float mode)
    {
        var mat = new Material(Resources.Load<Shader>("HouseSurface"));
        mat.name = name;
        mat.color = color;
        mat.SetFloat("_Mode", mode);
        materials.Add(mat);
        return mat;
    }

    private Material Standard(string name, Color color, float smoothness)
    {
        var mat = new Material(Shader.Find("Standard"));
        mat.name = name;
        mat.color = color;
        mat.SetFloat("_Glossiness", smoothness);
        materials.Add(mat);
        return mat;
    }

    public GameObject Block(string name, Vector3 p, Vector3 size, Material material, bool collision = true, Transform parent = null)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent != null ? parent : transform, false);
        obj.transform.localPosition = p;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision)
        {
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
        }

        return obj;
    }

    public void TrimWall(Vector3 p, Vector3 size)
    {
        bool horizontal = size.x > size.z;
        float thickness = horizontal ? size.z : size.x;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 offset = horizontal ? new Vector3(0, 0, side * (thickness * .5f + .012f)) : new Vector3(side * (thickness * .5f + .012f), 0, 0);
            Vector3 length = horizontal ? new Vector3(size.x, .12f, .028f) : new Vector3(.028f, .12f, size.z);
            Block("Painted skirting", new Vector3(p.x, .12f, p.z) + offset, length, trim, false);
            length.y = .085f;
            Block("Ceiling cornice", new Vector3(p.x, 2.70f, p.z) + offset, length, trim, false);
        }
    }

    private readonly List<Vector3> windowCenters = new List<Vector3>();
    private readonly List<float> windowYaws = new List<float>();

    public void Facade(string name, bool horizontal, float from, float to, float fixedAxis, int outward, float[] windows)
    {
        float cursor = from;
        foreach (float center in windows)
        {
            const float half = .60f;
            FacadePart(name, horizontal, cursor, center - half, fixedAxis, outward, 0, 2.8f);
            var position = horizontal ? new Vector3(center, 1.4f, fixedAxis) : new Vector3(fixedAxis, 1.4f, center);
            var module = DownloadedHouseModels.Place("modular-wall-window", "Imported window wall", transform, position, new Vector3(half * 2, 2.8f, .28f), horizontal ? 0 : 90);
            module.AddComponent<BoxCollider>().size = new Vector3(half * 2, 2.8f, .28f);
            windowCenters.Add(new Vector3(position.x, 1.63f, position.z));
            windowYaws.Add(horizontal ? (outward < 0 ? 180f : 0f) : (outward < 0 ? 270f : 90f));
            cursor = center + half;
        }

        FacadePart(name, horizontal, cursor, to, fixedAxis, outward, 0, 2.8f);
    }

    private void FacadePart(string name, bool horizontal, float from, float to, float axis, int outward, float bottom, float top)
    {
        if (to <= from)
            return;
        var p = horizontal ? new Vector3((from + to) * .5f, (bottom + top) * .5f, axis) : new Vector3(axis, (bottom + top) * .5f, (from + to) * .5f);
        var size = horizontal ? new Vector3(to - from, top - bottom, .28f) : new Vector3(.28f, top - bottom, to - from);
        DownloadedHouseModels.Wall(name, transform, p, size);
    }

    public void Complete()
    {
        // The Blender shell supplies the visible walls. The fitted modules still
        // supply the collision shapes used by navigation and interactions.
        foreach (var renderer in GetComponentsInChildren<Renderer>())
            renderer.enabled = false;

        int firstFloor = transform.childCount;
        FloorsAndCeilings();
        for (int i = firstFloor; i < transform.childCount; i++)
        {
            var part = transform.GetChild(i);
            foreach (var renderer in part.GetComponentsInChildren<Renderer>())
                renderer.enabled = false;
        }

        InstallWindows();
        InstallWindowBlinds();
        doorArt = gameObject.AddComponent<HouseDoorArt>();
        Entrance();
        InteriorDetails();
        Grounds();
        InstallYard();
    }

    private void InstallWindows()
    {
        var prefab = Resources.Load<GameObject>("HouseFinish/MotherHousePvcWindow");
        var pvc = new Material(Resources.Load<Shader>("HouseFinish/WindowPvc")) { name = "Aged ivory PVC" };
        var glazing = new Material(Resources.Load<Shader>("HouseFinish/WindowGlass")) { name = "Clear house glazing" };
        materials.Add(pvc);
        materials.Add(glazing);
        glazing.SetTexture("_Rain", Resources.Load<Texture2D>("Laundry/Rain"));
        var evening = new Material(glazing) { name = "Blue hour glazing" };
        evening.SetColor("_Tint", new Color(.22f, .32f, .43f, .105f));
        materials.Add(evening);
        var seal = Standard("Dark rubber window seal", new Color(.085f, .081f, .066f), .12f);

        var windows = new GameObject("PVC house windows").transform;
        windows.SetParent(transform, false);
        for (int i = 0; i < windowCenters.Count; i++)
        {
            var frame = Instantiate(prefab, windows, false);
            frame.name = "PVC window " + (i + 1);
            frame.transform.localPosition = windowCenters[i];
            frame.transform.localRotation = Quaternion.Euler(0, windowYaws[i], 0);
            foreach (var renderer in frame.GetComponentsInChildren<MeshRenderer>())
            {
                var imported = renderer.sharedMaterial;
                if (imported != null && imported.name.Contains("Clear glazing"))
                {
                    var center = windowCenters[i];
                    renderer.sharedMaterial = (center.x > 3.2f || center.x < -2f) && center.z > 0 ? evening : glazing;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                else if (imported != null && imported.name.Contains("EPDM"))
                    renderer.sharedMaterial = seal;
                else
                    renderer.sharedMaterial = pvc;
            }
        }
    }

    private void InstallWindowBlinds()
    {
        var dining = new GameObject("Dining window blinds").transform;
        dining.SetParent(transform, false);
        var paint = Standard("Ivory paint on wooden blind slats", Color.white, .22f);
        paint.mainTexture = Resources.Load<Texture2D>("HouseFinish/MotherHouseDiningBlindPaint");
        var finishes = new Dictionary<string, Material>
        {
            ["Blind ivory painted slats"] = paint,
            ["Blind aged head rail"] = Standard("Aged ivory blind rails", new Color(.79f, .73f, .63f), .22f),
            ["Blind worn exposed edges"] = Standard("Exposed blind timber", new Color(.68f, .59f, .47f), .18f),
            ["Blind woven linen tapes"] = Standard("Linen blind tapes and cords", new Color(.60f, .54f, .44f), .10f),
            ["Blind tarnished brackets"] = Standard("Tarnished blind hardware", new Color(.40f, .35f, .29f), .40f),
            ["Blind dull wooden pull"] = Standard("Wooden blind cord ends", new Color(.66f, .54f, .40f), .19f)
        };
        var raised = Resources.Load<GameObject>("HouseFinish/MotherHouseDiningBlindRaised");
        var lowered = Resources.Load<GameObject>("HouseFinish/MotherHouseDiningBlindLowered");
        var kitchen = Resources.Load<GameObject>("HouseFinish/MotherHouseKitchenBlind");
        for (int i = 0; i < windowCenters.Count; i++)
        {
            var center = windowCenters[i];
            if (center.x > 3.2f && center.z < -5.9f)
                PlaceBlind(center.x < 5 ? raised : lowered, transform, "Office blind", i);
            if (center.x > 6.9f && Mathf.Abs(center.z - 1.3f) < .01f)
                PlaceBlind(kitchen, transform, "Kitchen blind above the sink", i);
            if (center.x > 3.2f && center.z > 5.9f)
            {
                bool nearHall = center.x < 5;
                PlaceBlind(nearHall ? raised : lowered, dining,
                    nearHall ? "Dining blind by hall" : "Dining blind by corner", i);
            }
        }

        void PlaceBlind(GameObject prefab, Transform parent, string name, int window)
        {
            var blind = Instantiate(prefab, parent, false);
            blind.name = name;
            // Кронштейны прижимают корпус к стене, оставляя зазор от оконной ручки.
            var facing = Quaternion.Euler(0, windowYaws[window], 0);
            blind.transform.localPosition = windowCenters[window] + facing * new Vector3(0, .685f, -.218f);
            blind.transform.localRotation = facing * Quaternion.Euler(0, 180, 0) * blind.transform.localRotation;

            foreach (var renderer in blind.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] != null && finishes.TryGetValue(slots[i].name, out var finish))
                        slots[i] = finish;
                renderer.sharedMaterials = slots;
            }
        }
    }

    private void FloorsAndCeilings()
    {
        Floor("West wing", -7, -2, -6, 6);
        Floor("Center wing", -2, 3, -4.5f, 4.2f);
        Floor("North bathroom", -2, 0, 4.2f, 6);
        DownloadedHouseModels.Place("modular-floor-tile", "Stairwell ceiling", transform, new Vector3(1.5f, 2.84f, 5.1f), new Vector3(3, .09f, 1.8f));
        Floor("East wing", 3, 7, -6, 6);
        TileFloor("Laundry tile", -6.85f, -4.1f, -2.1f, .1f);
        TileFloor("Bathroom tile", .1f, 2.9f, -.8f, .8f);
        TileFloor("Guest bathroom tile", -1.9f, -.1f, 4.3f, 5.85f);
        TileFloor("Kitchen tile", 3.1f, 6.85f, -.8f, 2.5f);

    }

    private void Floor(string name, float a, float b, float c, float d)
    {
        DownloadedHouseModels.Floor(transform, name + " imported floor", a, b, c, d);
        DownloadedHouseModels.Place("modular-floor-tile", name + " ceiling", transform, new Vector3((a + b) * .5f, 2.84f, (c + d) * .5f), new Vector3(b - a, .09f, d - c));
    }

    private void TileFloor(string name, float a, float b, float c, float d)
    {
        DownloadedHouseModels.Floor(transform, name, a, b, c, d, .079f);
    }

    private void ExteriorTrim()
    {
        foreach (float x in new[]{-7.15f, 7.15f})
        {
            Block("Brick plinth", new Vector3(x, .14f, 0), new Vector3(.10f, .28f, 12.2f), brick, false);
            Block("Plinth stone cap", new Vector3(x, .30f, 0), new Vector3(.13f, .045f, 12.3f), stone, false);
            Block("Eaves fascia", new Vector3(x, 2.84f, 0), new Vector3(.10f, .22f, 12.8f), trim, false);
            Block("Rain gutter", new Vector3(x * 1.04f, 2.86f, 0), new Vector3(.08f, .09f, 12.85f), metal, false);
            foreach (float z in new[]{-5.95f, 5.95f})
            {
                Block("Facade corner board", new Vector3(x, 1.5f, z), new Vector3(.10f, 2.45f, .15f), trim, false);
                Pipe("Rain downpipe", new Vector3(x * 1.035f, 1.4f, z), .025f, 2.8f, metal);
            }
        }

        foreach (float z in new[]{-6.15f, 6.15f})
        {
            if (z > 0)
                Block("North brick plinth", new Vector3(0, .14f, z), new Vector3(14.3f, .28f, .08f), brick, false);
            else
            {
                Block("Bedroom brick plinth", new Vector3(-4.5f, .14f, z), new Vector3(5.3f, .28f, .08f), brick, false);
                Block("Office brick plinth", new Vector3(5, .14f, z), new Vector3(4.3f, .28f, .08f), brick, false);
            }
        }
    }

    private void RoofStructure()
    {
        DownloadedHouseModels.Place("modular-roof-segment", "Imported east roof slope", transform, new Vector3(3.75f, 4.65f, 0), new Vector3(13f, 3.6f, 7.5f), 90);
        DownloadedHouseModels.Place("modular-roof-segment", "Imported west roof slope", transform, new Vector3(-3.75f, 4.65f, 0), new Vector3(13f, 3.6f, 7.5f), 270);
        foreach (int side in new[]{-1, 1})
            Panel("Gable closure", new[]{new Vector3(-7.15f, 2.8f, side * 6.15f), new Vector3(7.15f, 2.8f, side * 6.15f), new Vector3(0, 6.45f, side * 6.15f)}, new Vector3(0, 0, side), siding);
        DownloadedHouseModels.Place("chimney", "Imported brick chimney", transform, new Vector3(4.5f, 5.2f, 2.8f), new Vector3(.9f, 2.2f, .9f));
    }

    private void FrontGable(float center, float halfWidth)
    {
        float left = center - halfWidth, right = center + halfWidth;
        const float front = -6.55f, back = -3.7f, bottom = 2.98f, top = 4.95f;
        Panel("Front wing gable", new[]{new Vector3(left, bottom, front), new Vector3(right, bottom, front), new Vector3(center, top, front)}, Vector3.back, siding);
        Panel("Front wing roof left", new[]{new Vector3(left - .12f, bottom, front - .12f), new Vector3(center, top, front - .12f), new Vector3(center, top, back), new Vector3(left - .12f, bottom, back)}, Vector3.up, roof);
        Panel("Front wing roof right", new[]{new Vector3(center, top, front - .12f), new Vector3(right + .12f, bottom, front - .12f), new Vector3(right + .12f, bottom, back), new Vector3(center, top, back)}, Vector3.up, roof);
        Beam("Front gable fascia", new Vector3(left - .12f, bottom, front - .15f), new Vector3(center, top, front - .15f), .07f, .13f, trim);
        Beam("Front gable fascia", new Vector3(center, top, front - .15f), new Vector3(right + .12f, bottom, front - .15f), .07f, .13f, trim);
        Block("Front gable sill beam", new Vector3(center, bottom, front - .03f), new Vector3(halfWidth * 2, .12f, .09f), trim, false);
        Block("Front gable vent casing", new Vector3(center, 3.88f, front - .04f), new Vector3(.53f, .59f, .04f), trim, false);
        Block("Front gable vent", new Vector3(center, 3.88f, front - .07f), new Vector3(.43f, .49f, .02f), metal, false);
        for (int i = 0; i < 6; i++)
            Block("Front gable louvre", new Vector3(center, 3.67f + i * .08f, front - .09f), new Vector3(.43f, .025f, .04f), trim, false);
    }

    private void Entrance()
    {
        // The three visible treads in the FBX share these tops and footprints.
        PorchLandingCollider(-7.31f, -7.04f, .018f);
        PorchLandingCollider(-7.04f, -6.77f, .046f);
        PorchLandingCollider(-6.77f, -4.40f, .074f);
        PorchPostCollider(-1.72f);
        PorchPostCollider(2.72f);

        var hinge = DownloadedHouseModels.Door(transform, new Vector3(-.9f, 1.16f, -4.5f), 1.1f, 0);
        doorArt.FitLeaf(hinge, true, false);
        LightPorch();
    }

    private void PorchLandingCollider(float front, float back, float top)
    {
        var part = new GameObject("Porch tread collision");
        part.transform.SetParent(transform, false);
        part.transform.localPosition = new Vector3(.485f, (top - .10f) / 2, (front + back) / 2);
        part.AddComponent<BoxCollider>().size = new Vector3(5.17f, top + .10f, back - front);
    }

    private void PorchPostCollider(float x)
    {
        var part = new GameObject("Porch pier collision");
        part.transform.SetParent(transform, false);
        part.transform.localPosition = new Vector3(x, 1.27f, -6.61f);
        part.AddComponent<BoxCollider>().size = new Vector3(.36f, 2.4f, .36f);
    }

    private void InteriorDetails()
    {
        // Oak architraves define openings, rather than leaving raw wall cuts.
        DoorFrame(new Vector3(-2.9f, 0, .2f), 1f, 0);
        DoorFrame(new Vector3(-4.825f, 0, -2.2f), .95f, 0);
        DoorFrame(new Vector3(-2.825f, 0, -2.2f), .95f, 0);
        DoorFrame(new Vector3(-1, 0, 4.2f), .9f, 0);
        DoorFrame(new Vector3(1.15f, 0, 4.2f), 1.1f, 0);
        DoorFrame(new Vector3(1.725f, 0, 2.8f), .95f, 0);
        DoorFrame(new Vector3(0, 0, -.2f), .9f, 90);
        DoorFrame(new Vector3(4.05f, 0, -.9f), 1f, 0);
        var corridor = new Vector3(-1, 2.65f, 1.5f);
        Vector3[] fixtures = {new Vector3(-.88f, 2.65f, -3.61f), corridor, new Vector3(1.5f, 2.65f, 3.5f), new Vector3(-4.5f, 2.65f, 3), new Vector3(-4.5f, 2.65f, -4), new Vector3(5, 2.65f, -3.5f), new Vector3(5, 2.65f, .7f), new Vector3(1.5f, 2.65f, 0)};
        // У каждого плафона свой радиус, чтобы не выбеливать стены в узких комнатах.
        float[] output = { 2.13f, 1.78f, 1.71f, 1.28f, 1.4f, 1.3f, 1.85f, 1.06f };
        float[] reach = { 4.62f, 4.68f, 4.33f, 4.94f, 4.5f, 4.88f, 4.45f, 3.68f };
        for (int i = 0; i < fixtures.Length; i++)
        {
            if (i > 0)
                DownloadedHouseModels.Place("HallCeilingLamp", "Photographed ceiling fixture", transform, fixtures[i] + Vector3.up * .035f, new Vector3(.34f, .20f, .34f));
            var lamp = new GameObject("Warm interior light").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            if (fixtures[i] == corridor)
                CorridorLamp = lamp;
            lamp.transform.localPosition = fixtures[i] - Vector3.up * (i == 0 ? .39f : .22f);
            lamp.color = new Color(1, .78f, .54f);
            lamp.intensity = output[i];
            lamp.range = reach[i];
            if (fixtures[i].x == 5 && fixtures[i].z == .7f)
            {
                lamp.color = new Color(1f, .68f, .39f);

                lamp.shadowStrength = .94f;
            }
            lamp.shadows = LightShadows.Soft;
            lamp.shadowNormalBias = .12f;
            lamp.shadowBias = .035f;
        }
    }

    private void DoorFrame(Vector3 p, float width, float yaw)
    {
        var hinge = DownloadedHouseModels.Door(transform, p + Vector3.up * 1.16f, width, yaw);
        bool basement = Mathf.Abs(p.x - 1.15f) < .05f && Mathf.Abs(p.z - 4.2f) < .05f;
        doorArt.FitLeaf(hinge, false, basement);
    }

    private void InstallYard()
    {
        var yard = Instantiate(Resources.Load<GameObject>("Yard/MotherHouseYard"), transform, false);
        yard.name = "Mother House neighbourhood";
        yard.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var dusk = new Material(Resources.Load<Shader>("Yard/BlueHour"));
        dusk.SetTexture("_Weather", Resources.Load<Texture2D>("Laundry/Patina"));
        materials.Add(dusk);
        foreach (var renderer in yard.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.sharedMaterial = dusk;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }

    private void Grounds()
    {
        Block("Front stone walk", new Vector3(-.9f, .015f, -7.55f), new Vector3(1.35f, .035f, 2.45f), stone);
        foreach (float x in new[]{-4.5f, 5})
        {
            Block("Foundation planting bed", new Vector3(x, .015f, -6.65f), new Vector3(3.7f, .045f, .65f), brick, false);
            for (int i = 0; i < 5; i++)
                Shrub(new Vector3(x - 1.45f + i * .72f, .27f, -6.65f), .32f);
        }

        var pine = Resources.Load<GameObject>("ComputerModels/StreetPine");
        if (pine != null)
            foreach (var pos in new[]{new Vector3(-8.15f, 0, 5.5f), new Vector3(8.1f, 0, 5.3f), new Vector3(-8.15f, 0, -2), new Vector3(8.1f, 0, -1.5f)})
            {
                var tree = Instantiate(pine, transform);
                tree.name = "Garden pine";
                var renderers = tree.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0)
                    continue;
                var b = renderers[0].bounds;
                foreach (var r in renderers)
                    b.Encapsulate(r.bounds);
                tree.transform.localScale *= 6.5f / Mathf.Max(.1f, b.size.y);
                b = renderers[0].bounds;
                foreach (var r in renderers)
                    b.Encapsulate(r.bounds);
                tree.transform.position += transform.TransformPoint(pos) - new Vector3(b.center.x, b.min.y, b.center.z);
            }

        Fence(-8.7f, 8.7f, 8.7f);
        Fence(-8.7f, -1.7f, -8.7f);
        Fence(-.1f, 8.7f, -8.7f);
    }

    private void Shrub(Vector3 p, float radius)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "Clipped evergreen shrub";
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = p;
        obj.transform.localScale = new Vector3(radius * 1.8f, radius * 1.3f, radius * 1.4f);
        var material = Standard("Evergreen foliage", new Color(.12f, .19f, .12f), .05f);
        obj.GetComponent<Renderer>().sharedMaterial = material;
        obj.GetComponent<Collider>().enabled = false;
        Destroy(obj.GetComponent<Collider>());
    }

    private void Fence(float from, float to, float z)
    {
        Block("Garden fence rail", new Vector3((from + to) * .5f, .3f, z), new Vector3(to - from, .07f, .055f), door, false);
        Block("Garden fence rail", new Vector3((from + to) * .5f, .72f, z), new Vector3(to - from, .07f, .055f), door, false);
        for (float x = from; x < to; x += .22f)
            Block("Garden fence picket", new Vector3(x, .48f, z), new Vector3(.085f, .95f, .055f), door);
    }

    private void LightPorch()
    {
        // Слева лампа перегорела. Правый фонарь освещает ключ и порог.
        var light = new GameObject("Porch lantern light").AddComponent<Light>();
        light.transform.SetParent(transform, false);
        light.transform.localPosition = new Vector3(.015f, 1.80f, -5.09f);
        light.color = new Color(1, .70f, .36f);
        light.intensity = 2.85f;
        light.range = 3.5f;
        light.shadows = LightShadows.Soft;
    }

    private void Pipe(string name, Vector3 p, float radius, float height, Material material)
    {
        var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pipe.name = name;
        pipe.transform.SetParent(transform, false);
        pipe.transform.localPosition = p;
        pipe.transform.localScale = new Vector3(radius * 2, height * .5f, radius * 2);
        pipe.GetComponent<Renderer>().sharedMaterial = material;
        if (name.StartsWith("Ceiling") || name.StartsWith("Opal"))
            pipe.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        pipe.GetComponent<Collider>().enabled = false;
        Destroy(pipe.GetComponent<Collider>());
    }

    private void Beam(string name, Vector3 from, Vector3 to, float width, float depth, Material material)
    {
        var obj = Block(name, (from + to) * .5f, new Vector3(width, (to - from).magnitude, depth), material, false);
        obj.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (to - from).normalized);
    }

    private void Panel(string name, Vector3[] vertices, Vector3 normal, Material material)
    {
        bool flip = Vector3.Dot(Vector3.Cross(vertices[1] - vertices[0], vertices[2] - vertices[0]), normal) < 0;
        var triangles = vertices.Length == 3 ? new[]{0, 1, 2} : new[]{0, 1, 2, 0, 2, 3};
        if (flip)
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int v = triangles[i + 1];
                triangles[i + 1] = triangles[i + 2];
                triangles[i + 2] = v;
            }

        // Separate rear vertices retain correct normals while providing solid soffits.
        int count = vertices.Length;
        var both = new Vector3[count * 2];
        System.Array.Copy(vertices, 0, both, 0, count);
        System.Array.Copy(vertices, 0, both, count, count);
        var rear = new int[triangles.Length];
        for (int i = 0; i < triangles.Length; i += 3)
        {
            rear[i] = triangles[i] + count;
            rear[i + 1] = triangles[i + 2] + count;
            rear[i + 2] = triangles[i + 1] + count;
        }

        var mesh = new Mesh{name = name, vertices = both, subMeshCount = 2};
        mesh.SetTriangles(triangles, 0);
        mesh.SetTriangles(rear, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        meshes.Add(mesh);
        var obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterials = new[]{material, material == roof ? trim : material};
    }

    private void OnDestroy()
    {
        foreach (var mat in materials)
            if (mat != null)
                Destroy(mat);
        foreach (var mesh in meshes)
            if (mesh != null)
                Destroy(mesh);
    }
}
