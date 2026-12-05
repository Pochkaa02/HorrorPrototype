using System.Collections.Generic;
using UnityEngine;

public sealed class WinterWindow : MonoBehaviour
{
    private const float Ground = -8f;
    private readonly List<Material> materials = new List<Material>();
    private readonly List<Transform> flakes = new List<Transform>();
    private readonly List<Light> bulbs = new List<Light>();
    private GameObject garden;
    private GameObject originalWall;
    private Renderer windowRenderer;
    private bool windowWasEnabled;
    private Renderer originalFrame;
    private Renderer sideWall;
    private Material originalSideMaterial;
    private Material Material(string name, Color color, float smoothness = 0.12f)
    {
        var material = new Material(Shader.Find("Standard"))
        {name = name, color = color};
        material.SetFloat("_Glossiness", smoothness);
        materials.Add(material);
        return material;
    }

    private Material Glow(Color color)
    {
        var material = new Material(Shader.Find("Unlit/Color"))
        {color = color};
        materials.Add(material);
        return material;
    }

    private void Start()
    {
        var room = GameObject.Find("Study");
        var window = GameObject.Find("Window");
        originalWall = GameObject.Find("Back wall");
        var treePrefab = Resources.Load<GameObject>("ComputerModels/StreetPine");
        if (room == null || window == null || originalWall == null || treePrefab == null)
        {
            Debug.LogError("The winter street requires a room, window, back wall and StreetPine prefab.");
            return;
        }

        garden = new GameObject("Winter city street");
        garden.transform.SetParent(room.transform, false);
        var plaster = new Material(Resources.Load<Shader>("PremiumWallpaper"));
        plaster.name = "Ivory bee wallpaper";
        plaster.mainTexture = Resources.Load<Texture2D>("PremiumBeeWallpaper");
        materials.Add(plaster);
        var side = GameObject.Find("Side wall");
        if (side != null)
        {
            sideWall = side.GetComponent<Renderer>();
            originalSideMaterial = sideWall.sharedMaterial;
            sideWall.sharedMaterial = plaster;
        }

        originalWall.SetActive(false);
        windowRenderer = window.GetComponent<Renderer>();
        windowWasEnabled = windowRenderer.enabled;
        windowRenderer.enabled = false;
        originalFrame = GameObject.Find("Window frame").GetComponent<Renderer>();
        var frameMaterial = originalFrame.sharedMaterial;
        originalFrame.enabled = false;
        Box("Open window left frame", new Vector3(0.30f, 1.64f, 0.696f), new Vector3(0.06f, 1.12f, 0.09f), frameMaterial);
        Box("Open window right frame", new Vector3(1.52f, 1.64f, 0.696f), new Vector3(0.06f, 1.12f, 0.09f), frameMaterial);
        Box("Open window top frame", new Vector3(0.91f, 2.18f, 0.696f), new Vector3(1.28f, 0.06f, 0.09f), frameMaterial);
        Box("Open window bottom frame", new Vector3(0.91f, 1.10f, 0.696f), new Vector3(1.28f, 0.06f, 0.09f), frameMaterial);
        Box("Room right wall", new Vector3(2.0f, 1.55f, -0.95f), new Vector3(0.14f, 3.1f, 3.5f), plaster);
        // Keep the original window frame and open the wall around its aperture.
        Box("Wall left of window", new Vector3(-1.34f, 1.55f, 0.8f), new Vector3(3.32f, 3.1f, 0.16f), plaster);
        Box("Wall right of window", new Vector3(2.25f, 1.55f, 0.8f), new Vector3(1.5f, 3.1f, 0.16f), plaster);
        Box("Wall below window", new Vector3(0.91f, 0.56f, 0.8f), new Vector3(1.18f, 1.12f, 0.16f), plaster);
        Box("Wall above window", new Vector3(0.91f, 2.64f, 0.8f), new Vector3(1.18f, 0.92f, 0.16f), plaster);
        var snow = Material("Blue night snow", new Color(0.40f, 0.47f, 0.54f));
        var asphalt = Material("Wet winter asphalt", new Color(0.065f, 0.075f, 0.09f), 0.32f);
        var curb = Material("Pavement", new Color(0.23f, 0.25f, 0.28f));
        var iron = Material("Dark iron", new Color(0.055f, 0.065f, 0.075f), 0.35f);
        var stone = Material("Window stone", new Color(0.31f, 0.30f, 0.27f));
        var glass = Material("Dark city windows", new Color(0.023f, 0.036f, 0.05f), 0.55f);
        var warmLight = Glow(new Color(1f, 0.69f, 0.29f));
        var facades = new[]{Material("Dark brick", new Color(0.19f, 0.12f, 0.10f)), Material("Weathered stucco", new Color(0.30f, 0.28f, 0.24f)), Material("Red brick", new Color(0.25f, 0.14f, 0.11f))};
        foreach (int index in new[]{0, 2})
        {
            facades[index].mainTexture = Resources.Load<Texture2D>("StreetBrick");
            facades[index].mainTextureScale = new Vector2(3f, 6f);
            facades[index].color = new Color(0.59f, 0.53f, 0.48f);
        }

        var curtains = new Material(Resources.Load<Shader>("StreetApartmentWindow"));
        materials.Add(curtains);
        Box("Snow ground", new Vector3(0, Ground - 0.1f, 18), new Vector3(100, 0.2f, 70), snow);
        Box("Street", new Vector3(0, Ground + 0.015f, 9), new Vector3(90, 0.025f, 7), asphalt);
        Box("Far pavement", new Vector3(0, Ground + 0.12f, 14), new Vector3(90, 0.24f, 3), curb);
        Box("Far pavement snow", new Vector3(0, Ground + 0.25f, 14), new Vector3(90, 0.03f, 2.8f), snow);
        Box("Near pavement snow", new Vector3(0, Ground + 0.12f, 4.1f), new Vector3(90, 0.24f, 2.8f), snow);
        for (int building = 0; building < 7; building++)
        {
            float x = (building - 3) * 7.7f;
            float height = 15.5f + (building % 3) * 1.1f;
            Box("Apartment building", new Vector3(x, Ground + height / 2, 20), new Vector3(7.5f, height, 6), facades[building % 3]);
            Box("Roof cornice", new Vector3(x, Ground + height - 0.12f, 16.88f), new Vector3(7.8f, 0.36f, 0.48f), stone);
            Box("Snow roof", new Vector3(x, Ground + height + 0.10f, 20), new Vector3(7.8f, 0.18f, 6.3f), snow);
            Box("Facade plinth", new Vector3(x, Ground + 0.45f, 16.91f), new Vector3(7.5f, 0.9f, 0.22f), stone);
            Cylinder("Rainwater downpipe", new Vector3(x + 3.52f, Ground + height * 0.5f, 16.69f), 0.055f, height, iron);
            Box("Entrance surround", new Vector3(x, Ground + 1.25f, 16.70f), new Vector3(1.42f, 2.5f, 0.28f), stone);
            Box("Entrance door", new Vector3(x, Ground + 1.17f, 16.54f), new Vector3(1.1f, 2.28f, 0.06f), iron);
            Box("Entrance awning", new Vector3(x, Ground + 2.65f, 16.35f), new Vector3(1.9f, 0.11f, 1.1f), stone);
            Box("Awning snow", new Vector3(x, Ground + 2.73f, 16.35f), new Vector3(1.9f, 0.06f, 1.1f), snow);
            Box("Chimney", new Vector3(x + 1.8f, Ground + height + 0.55f, 20), new Vector3(0.7f, 1.1f, 0.7f), facades[building % 3]);
            for (int floor = 0; floor < 5; floor++)
            {
                float y = Ground + 1.5f + floor * 2.8f;
                Box("Facade floor band", new Vector3(x, y - 1.1f, 16.94f), new Vector3(7.5f, 0.11f, 0.15f), stone);
                for (int column = 0; column < 4; column++)
                {
                    float wx = x - 2.65f + column * 1.76f;
                    Box("Window surround", new Vector3(wx, y, 16.90f), new Vector3(1.13f, 1.78f, 0.15f), stone);
                    bool on = (building * 7 + floor * 5 + column * 3) % 7 < 3;
                    Box("Apartment window", new Vector3(wx, y, 16.80f), new Vector3(0.94f, 1.57f, 0.025f), on ? curtains : glass);
                    Box("Window transom", new Vector3(wx, y + 0.34f, 16.76f), new Vector3(0.96f, 0.05f, 0.05f), iron);
                    if (floor == 2 && column == 1 && building % 2 == 0)
                    {
                        Box("Balcony slab", new Vector3(wx, y - 0.94f, 16.18f), new Vector3(1.6f, 0.12f, 1.25f), stone);
                        Box("Balcony handrail", new Vector3(wx, y - 0.12f, 15.60f), new Vector3(1.6f, 0.055f, 0.055f), iron);
                        for (int rail = 0; rail < 7; rail++)
                            Box("Balcony rail", new Vector3(wx - 0.73f + rail * 0.245f, y - 0.52f, 15.60f), new Vector3(0.025f, 0.8f, 0.025f), iron);
                    }

                    Box("Window mullion", new Vector3(wx, y, 16.77f), new Vector3(0.045f, 1.58f, 0.03f), iron);
                    Box("Snowy window sill", new Vector3(wx, y - 0.88f, 16.72f), new Vector3(1.2f, 0.075f, 0.26f), snow);
                }
            }
        }

        for (int i = 0; i < 7; i++)
        {
            float x = -19 + i * 6.4f;
            Cylinder("Street lamp pole", new Vector3(x, Ground + 2.0f, 13), 0.055f, 4f, iron);
            Box("Street lantern", new Vector3(x, Ground + 4.15f, 13), new Vector3(0.32f, 0.42f, 0.32f), warmLight);
            var lamp = Point("Street lamp glow", new Vector3(x, Ground + 3.9f, 12.7f), new Color(1, 0.62f, 0.25f), 3f, 8f);
            lamp.shadows = LightShadows.None;
        }

        var tree = Instantiate(treePrefab, garden.transform);
        tree.name = "Real pine Christmas tree";
        var renderers = tree.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        const float treeHeight = 13f;
        tree.transform.localScale = Vector3.one * (treeHeight / bounds.size.y);
        bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        Vector3 treeBase = new Vector3(7.3f, Ground + 0.15f, 12.5f);
        tree.transform.position += treeBase - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        float treeRadius = 3.0f;
        var foliage = new Material(Resources.Load<Shader>("StreetFoliage"));
        foliage.mainTexture = Resources.Load<Texture2D>("StreetPineNeedles");
        materials.Add(foliage);
        var branchRandom = new System.Random(88);
        for (int tier = 0; tier < 28; tier++)
        {
            float height = 1.2f + tier * (treeHeight - 2f) / 28f;
            float spread = treeRadius * (1f - height / treeHeight);
            for (int branch = 0; branch < 16; branch++)
            {
                float angle = branch * 360f / 16f + tier * 19f;
                var direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                for (int twig = 0; twig < 3; twig++)
                {
                    var needles = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    needles.name = "Textured pine needle branch";
                    needles.transform.SetParent(garden.transform, false);
                    float fraction = 0.25f + twig * 0.31f;
                    needles.transform.position = treeBase + direction * (spread * fraction) + Vector3.up * (height + twig * 0.06f);
                    needles.transform.rotation = Quaternion.Euler(25f + (float)branchRandom.NextDouble() * 75f, angle + 30f, branch * 23f);
                    float size = 0.7f + spread * 0.16f;
                    needles.transform.localScale = new Vector3(size * 0.7f, size * 1.4f, 1);
                    needles.GetComponent<Renderer>().sharedMaterial = foliage;
                    Destroy(needles.GetComponent<Collider>());
                }
            }
        }

        for (int i = 0; i < 280; i++)
        {
            float height = 1f + i / 280f * (treeHeight - 1.5f);
            float radius = treeRadius * (1 - height / (treeHeight + 0.3f)) * 0.88f;
            float angle = i * 0.43f;
            Vector3 location = treeBase + new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Tree fairy light";
            bulb.transform.SetParent(garden.transform, false);
            bulb.transform.position = location;
            bulb.transform.localScale = Vector3.one * 0.055f;
            bulb.GetComponent<Renderer>().sharedMaterial = warmLight;
            Destroy(bulb.GetComponent<Collider>());
            if (i % 35 == 0)
                bulbs.Add(Point("Fairy light glow", location, new Color(1, 0.64f, 0.23f), 0.7f, 2.7f));
        }

        var attachment = tree.transform.Find("Tree top attachment");
        Vector3 tip = attachment != null ? attachment.position : treeBase + Vector3.up * treeHeight;
        Vector3 crownBase = treeBase + Vector3.up * (treeHeight - 1.8f);
        for (int level = 0; level < 12; level++)
        {
            float progress = level / 11f;
            for (int branch = 0; branch < 3; branch++)
            {
                var leader = GameObject.CreatePrimitive(PrimitiveType.Quad);
                leader.name = "Needled crown leader";
                leader.transform.SetParent(garden.transform, false);
                leader.transform.position = Vector3.Lerp(crownBase, tip, progress);
                leader.transform.rotation = Quaternion.Euler(0, branch * 60f, 0);
                float width = Mathf.Lerp(0.7f, 0.15f, progress);
                leader.transform.localScale = new Vector3(width, 0.75f, 1);
                leader.GetComponent<Renderer>().sharedMaterial = foliage;
                Destroy(leader.GetComponent<Collider>());
            }
        }

        var gold = Material("Faceted star gold", new Color(0.82f, 0.49f, 0.13f), 0.68f);
        gold.SetFloat("_Metallic", 0.65f);
        gold.EnableKeyword("_EMISSION");
        gold.SetColor("_EmissionColor", new Color(0.18f, 0.085f, 0.015f));
        Cylinder("Star mounting socket", tip - Vector3.up * 0.1f, 0.065f, 0.48f, gold);
        CreateStar(tip + Vector3.up * 0.28f, gold);
        Point("Star warm glow", tip + new Vector3(0, 0.3f, -0.45f), new Color(1f, 0.63f, 0.24f), 1.5f, 3.5f);
        for (int span = 0; span < 6; span++)
            for (int bead = 0; bead < 16; bead++)
            {
                float fraction = bead / 15f;
                float x = -19f + span * 6.4f + fraction * 6.4f;
                float y = Ground + 5.0f - Mathf.Sin(fraction * Mathf.PI) * 0.65f;
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = "Street festive garland";
                bulb.transform.SetParent(garden.transform, false);
                bulb.transform.position = new Vector3(x, y, 13);
                bulb.transform.localScale = Vector3.one * 0.055f;
                bulb.GetComponent<Renderer>().sharedMaterial = warmLight;
                Destroy(bulb.GetComponent<Collider>());
            }

        var moon = Point("Blue winter fill", new Vector3(-4, 6, 8), new Color(0.45f, 0.57f, 0.78f), 4f, 45f);
        moon.shadows = LightShadows.None;
        var flakeMaterial = Glow(new Color(0.53f, 0.61f, 0.70f));
        var random = new System.Random(41);
        for (int i = 0; i < 320; i++)
        {
            var flake = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flake.name = "Falling snow";
            flake.transform.SetParent(garden.transform, false);
            flake.transform.position = new Vector3((float)random.NextDouble() * 24f - 12, Ground + (float)random.NextDouble() * 16, 1.3f + (float)random.NextDouble() * 18f);
            flake.transform.localScale = Vector3.one * (0.012f + (float)random.NextDouble() * 0.025f);
            flake.GetComponent<Renderer>().sharedMaterial = flakeMaterial;
            Destroy(flake.GetComponent<Collider>());
            flakes.Add(flake.transform);
        }

        RoomFurnishings.Install(gameObject);
    }

    private void CreateStar(Vector3 position, Material material)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int side = 0; side < 2; side++)
        {
            float sign = side == 0 ? -1f : 1f;
            Vector3 center = new Vector3(0, 0, sign * 0.22f);
            for (int i = 0; i < 10; i++)
            {
                float angle = (90 + i * 36) * Mathf.Deg2Rad;
                float nextAngle = (90 + (i + 1) * 36) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? 0.55f : 0.24f;
                float nextRadius = i % 2 == 0 ? 0.24f : 0.55f;
                Vector3 edge = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, sign * 0.035f);
                Vector3 next = new Vector3(Mathf.Cos(nextAngle) * nextRadius, Mathf.Sin(nextAngle) * nextRadius, sign * 0.035f);
                Vector3 ridge = new Vector3(edge.x * 0.72f, edge.y * 0.72f, sign * 0.17f);
                Vector3 nextRidge = new Vector3(next.x * 0.72f, next.y * 0.72f, sign * 0.17f);
                Face(vertices, triangles, center, ridge, nextRidge, side == 0);
                Face(vertices, triangles, ridge, edge, next, side == 0);
                Face(vertices, triangles, ridge, next, nextRidge, side == 0);
                if (side == 0)
                {
                    Vector3 backEdge = new Vector3(edge.x, edge.y, 0.035f);
                    Vector3 backNext = new Vector3(next.x, next.y, 0.035f);
                    Face(vertices, triangles, edge, backEdge, next, false);
                    Face(vertices, triangles, next, backEdge, backNext, false);
                }
            }
        }

        var mesh = new Mesh{name = "Bevelled dimensional Christmas star"};
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        var star = new GameObject("Christmas tree star");
        star.transform.SetParent(garden.transform, false);
        star.transform.position = position;
        star.transform.rotation = Quaternion.Euler(0, 15f, 0);
        star.AddComponent<MeshFilter>().sharedMesh = mesh;
        star.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void Face(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, bool reverse)
    {
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        triangles.Add(start);
        triangles.Add(start + (reverse ? 2 : 1));
        triangles.Add(start + (reverse ? 1 : 2));
    }

    private void Box(string name, Vector3 position, Vector3 scale, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(garden.transform, false);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
    }

    private void Cylinder(string name, Vector3 position, float radius, float height, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.SetParent(garden.transform, false);
        obj.transform.position = position;
        obj.transform.localScale = new Vector3(radius * 2, height / 2, radius * 2);
        obj.GetComponent<Renderer>().sharedMaterial = material;
    }

    private Light Point(string name, Vector3 position, Color color, float intensity, float range)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(garden.transform, false);
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        return light;
    }

    private void Update()
    {
        for (int i = 0; i < flakes.Count; i++)
        {
            var p = flakes[i].position;
            p.y -= Time.deltaTime * (0.45f + (i % 7) * 0.08f);
            p.x += Mathf.Sin(Time.time * 0.5f + i) * Time.deltaTime * 0.08f;
            if (p.y < Ground)
                p.y = Ground + 16;
            flakes[i].position = p;
            flakes[i].rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        }

        for (int i = 0; i < bulbs.Count; i++)
            bulbs[i].intensity = 0.65f + 0.15f * Mathf.Sin(Time.time * 1.5f + i);
    }

    private void OnDestroy()
    {
        if (sideWall != null)
            sideWall.sharedMaterial = originalSideMaterial;
        if (windowRenderer != null)
            windowRenderer.enabled = windowWasEnabled;
        if (originalWall != null)
            originalWall.SetActive(true);
        if (originalFrame != null)
            originalFrame.enabled = true;
        if (garden != null)
            Destroy(garden);
        foreach (var material in materials)
            Destroy(material);
    }
}
