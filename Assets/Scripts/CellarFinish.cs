using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class HouseCleaningMission
{
    const float CellarWallFace = 2.91f;
    const float CellarCeilingHeight = 2.79f;

    void InstallCellarShell(Transform room)
    {
        var shell = new GameObject("Weathered cellar shell").transform;
        shell.SetParent(room, false);
        var masonry = CellarSurface("Weathered cellar masonry",
            "HouseFinish/MotherHouseCellarWeatheredMasonry", "HouseFinish/MotherHouseCellarMasonryNormal", Color.white, .11f);
        var floor = CellarSurface("Cellar scuffed boards",
            "HouseFinish/MotherHouseCellarScuffedFloor", "HouseFinish/MotherHouseCellarScuffedFloorNormal", Color.white, .16f);

        var shader = Resources.Load<Shader>("Restoration/Masonry");
        var patina = Resources.Load<Texture2D>("Laundry/Patina");
        foreach (var surface in new[] { masonry, floor })
        {
            surface.shader = shader;
            surface.SetTexture("_Patina", patina);
        }
        floor.SetFloat("_Boards", 1);
        float span = CellarWallFace * 2;
        var up = Vector3.up * CellarCeilingHeight;
        CellarFace(shell, "Scuffed plank floor", new Vector3(-3, 0, 3), Vector3.right * 6,
            Vector3.back * 6, new Rect(0, 0, 1, 1), floor);
        CellarFace(shell, "Scuffed plank ceiling", new Vector3(-3, CellarCeilingHeight, -3),
            Vector3.right * 6, Vector3.forward * 6, new Rect(0, 0, 1, 1), floor);
        CellarFace(shell, "West peeling plaster", new Vector3(-CellarWallFace, 0, CellarWallFace),
            Vector3.back * span, up, CellarWallSection(0), masonry);
        CellarFace(shell, "South emerging brick", new Vector3(-CellarWallFace, 0, -CellarWallFace),
            Vector3.right * span, up, CellarWallSection(1), masonry);
        CellarFace(shell, "East damp masonry", new Vector3(CellarWallFace, 0, -CellarWallFace),
            Vector3.forward * span, up, CellarWallSection(2), masonry);

        const float leftJamb = .04f;
        const float rightJamb = 1.20f;
        CellarFace(shell, "North stair wall right", new Vector3(CellarWallFace, 0, CellarWallFace),
            Vector3.left * (CellarWallFace - rightJamb), up,
            CellarWallSection(3, 0, (CellarWallFace - rightJamb) / span), masonry);
        CellarFace(shell, "North stair wall left", new Vector3(leftJamb, 0, CellarWallFace),
            Vector3.left * (leftJamb + CellarWallFace), up,
            CellarWallSection(3, (CellarWallFace - leftJamb) / span, 1), masonry);
        CellarFace(shell, "Left stair reveal", new Vector3(leftJamb, 0, CellarWallFace + .18f),
            Vector3.back * .18f, up, CellarWallSection(3, .48f, .516f), masonry);
        CellarFace(shell, "Right stair reveal", new Vector3(rightJamb, 0, CellarWallFace),
            Vector3.forward * .18f, up, CellarWallSection(3, .27f, .306f), masonry);

        CellarBoundary(shell, "Cellar floor collision", new Vector3(0, -.05f, 0), new Vector3(6, .1f, 6));
        CellarBoundary(shell, "Cellar ceiling collision", new Vector3(0, 2.84f, 0), new Vector3(6, .1f, 6));
        CellarBoundary(shell, "West wall collision", new Vector3(-3, 1.4f, 0), new Vector3(.18f, 2.8f, 6));
        CellarBoundary(shell, "East wall collision", new Vector3(3, 1.4f, 0), new Vector3(.18f, 2.8f, 6));
        CellarBoundary(shell, "South wall collision", new Vector3(0, 1.4f, -3), new Vector3(6, 2.8f, .18f));
        CellarBoundary(shell, "Left stair wall collision", new Vector3(-1.48f, 1.4f, 3), new Vector3(3.04f, 2.8f, .18f));
        CellarBoundary(shell, "Right stair wall collision", new Vector3(2.10f, 1.4f, 3), new Vector3(1.80f, 2.8f, .18f));
    }

    Material CellarSurface(string name, string colorTexture, string normalTexture, Color tint, float smoothness)
    {
        var material = Surface(name, tint);
        material.mainTexture = Resources.Load<Texture2D>(colorTexture);
        material.SetTexture("_BumpMap", Resources.Load<Texture2D>(normalTexture));
        material.EnableKeyword("_NORMALMAP");
        material.SetFloat("_BumpScale", .74f);
        material.SetFloat("_Glossiness", smoothness);
        return material;
    }

    static Rect CellarWallSection(int panel, float start = 0, float stop = 1)
    {
        const float inset = .002f;
        const float width = .5f - 2 * inset;
        return new Rect((panel % 2) * .5f + inset + width * start,
            (panel / 2) * .5f + inset, width * (stop - start), width);
    }

    MeshRenderer CellarFace(Transform parent, string name, Vector3 corner, Vector3 across, Vector3 up,
        Rect uv, Material material)
    {
        var face = new GameObject(name);
        face.transform.SetParent(parent, false);
        var mesh = new Mesh
        {
            name = name,
            vertices = new[] { corner, corner + across, corner + up, corner + across + up },
            uv = new[] { uv.min, new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMin, uv.yMax), uv.max },
            triangles = new[] { 0, 1, 2, 1, 3, 2 }
        };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        meshes.Add(mesh);
        face.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = face.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        // Односторонние сетки смотрят внутрь, но должны перекрывать и внешний свет.
        renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
        return renderer;
    }

    static void CellarBoundary(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var boundary = new GameObject(name);
        boundary.transform.SetParent(parent, false);
        boundary.transform.localPosition = center;
        boundary.AddComponent<BoxCollider>().size = size;
    }

    Material CellarTransparentSurface(string name, Color tint, float smoothness)
    {
        var glass = Surface(name, tint);
        glass.SetFloat("_Glossiness", smoothness);
        glass.SetFloat("_Mode", 3);
        glass.SetOverrideTag("RenderType", "Transparent");
        glass.SetInt("_SrcBlend", (int)BlendMode.One);
        glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        glass.SetInt("_ZWrite", 0);
        glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        glass.renderQueue = (int)RenderQueue.Transparent;
        return glass;
    }

    void InstallBrokenChandelier(Transform room)
    {
        var prefab = Resources.Load<GameObject>("HouseFinish/MotherHouseCellarBrokenChandelier");
        var model = Instantiate(prefab, room, false).transform;
        model.name = "Broken cellar chandelier";
        model.localPosition = Vector3.up * CellarCeilingHeight;

        var brass = Surface("Cellar chandelier patinated brass", new Color(.40f, .28f, .14f));
        brass.SetFloat("_Metallic", .65f);
        brass.SetFloat("_Glossiness", .32f);
        var glass = CellarTransparentSurface("Cellar chandelier frosted glass", new Color(.76f, .67f, .51f, .68f), .28f);
        var brokenGlass = CellarTransparentSurface("Cellar chandelier smoke-darkened shards",
            new Color(.46f, .45f, .40f, .65f), .17f);
        var bulb = CellarTransparentSurface("Cellar chandelier cold bulb",
            new Color(.46f, .44f, .38f, .68f), .25f);

        foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
        {
            switch (part.sharedMaterial.name)
            {
                case "Chandelier oxidized brass":
                    part.sharedMaterial = brass;
                    break;
                case "Chandelier dusty broken glass":
                    part.sharedMaterial = glass;
                    part.shadowCastingMode = ShadowCastingMode.Off;
                    break;
                case "Chandelier smoked broken glass":
                    part.sharedMaterial = brokenGlass;
                    part.shadowCastingMode = ShadowCastingMode.Off;
                    break;
                case "Chandelier unlit bulb glass":
                    part.sharedMaterial = bulb;
                    part.shadowCastingMode = ShadowCastingMode.Off;
                    break;
            }
        }
    }
}
