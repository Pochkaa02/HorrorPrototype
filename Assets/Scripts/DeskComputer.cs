using UnityEngine;

public sealed class DeskComputer : MonoBehaviour
{
    private Material screen;
    private float bootTime = -1f;
    public bool PoweredOn => bootTime >= 0f;
    public static void Install()
    {
        if (GameObject.Find("Desktop computer") != null)
            return;
        var old = GameObject.Find("iMac G3");
        if (old != null)
            old.SetActive(false);
        var root = new GameObject("Desktop computer").AddComponent<DeskComputer>();
        Place("computer-monitor", root.transform, new Vector3(0.49f, 0.801f, 0.27f), 180f);
        Place("keyboard", root.transform, new Vector3(0.49f, 0.801f, 0.14f), 180f);
        Place("computer-mouse", root.transform, new Vector3(0.79f, 0.801f, 0.02f), 0f);
        Place("desktop-pc", root.transform, new Vector3(0.78f, 0.001f, 0.30f), 180f);
        var clutter = new GameObject("Desk stationery").transform;
        clutter.SetParent(GameObject.Find("Desk Props").transform, false);
        Place("pen", clutter, new Vector3(0.09f, 0.801f, -0.29f), 22f);
        Place("pencil", clutter, new Vector3(-0.36f, 0.801f, -0.20f), -25f);
        Place("pencil", clutter, new Vector3(-0.39f, 0.801f, -0.25f), 8f);
        Place("crumpled-paper", clutter, new Vector3(-0.72f, 0.801f, -0.17f), 25f);
        Place("crumpled-paper", clutter, new Vector3(0.05f, 0.801f, 0.34f), -70f);
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            var materials = renderer.sharedMaterials;
            Mesh displayMesh = null;
            for (int slot = 0; slot < materials.Length; slot++)
            {
                string name = materials[slot].name;
                if (!name.Contains("glass_display") && !name.Contains("glass_tile") && !name.Contains("glass_line"))
                    continue;
                if (displayMesh == null)
                {
                    displayMesh = Instantiate(renderer.GetComponent<MeshFilter>().sharedMesh);
                    renderer.GetComponent<MeshFilter>().sharedMesh = displayMesh;
                }

                if (name.Contains("glass_display"))
                {
                    var vertices = displayMesh.vertices;
                    var uv = displayMesh.uv;
                    if (uv.Length != vertices.Length)
                        uv = new Vector2[vertices.Length];
                    int[] triangles = displayMesh.GetTriangles(slot);
                    if (triangles.Length == 0)
                        continue;
                    Bounds area = new Bounds(vertices[triangles[0]], Vector3.zero);
                    foreach (int index in triangles)
                        area.Encapsulate(vertices[index]);
                    foreach (int index in triangles)
                        uv[index] = new Vector2(1f - Mathf.InverseLerp(area.min.x, area.max.x, vertices[index].x), Mathf.InverseLerp(area.min.y, area.max.y, vertices[index].y));
                    displayMesh.uv = uv;
                }
                else
                    displayMesh.SetTriangles(System.Array.Empty<int>(), slot);
            }

            for (int i = 0; i < materials.Length; i++)
            {
                if (!materials[i].name.Contains("glass_display"))
                    continue;
                if (root.screen == null)
                {
                    root.screen = new Material(Resources.Load<Shader>("ComputerScreen"));
                    root.screen.mainTexture = Texture2D.blackTexture;
                }

                materials[i] = root.screen;
            }

            renderer.sharedMaterials = materials;
        }
    }

    private static void Place(string asset, Transform parent, Vector3 position, float yaw)
    {
        var prefab = Resources.Load<GameObject>("ComputerModels/" + asset);
        if (prefab == null)
        {
            Debug.LogError("Computer model missing: " + asset);
            return;
        }

        var instance = Instantiate(prefab, parent);
        instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (asset == "crumpled-paper")
        {
            var meshes = instance.GetComponentsInChildren<MeshRenderer>();
            Bounds original = meshes[0].bounds;
            foreach (var mesh in meshes)
                original.Encapsulate(mesh.bounds);
            instance.transform.localScale = Vector3.one * (0.105f / Mathf.Max(original.size.x, original.size.y, original.size.z));
        }

        var renderers = instance.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        instance.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    public void PowerOn()
    {
        if (bootTime < 0f)
            bootTime = Time.time;
    }

    private void Update()
    {
        if (bootTime < 0f || screen == null)
            return;
        float elapsed = Time.time - bootTime;
        screen.SetFloat("_Booting", elapsed < 5f ? 1f : 0f);
        screen.SetFloat("_BootTime", elapsed);
        screen.mainTexture = Resources.Load<Texture2D>(elapsed < 5f ? "Win11Boot" : "Win11Desktop");
        if (elapsed < 5f)
            screen.color = Color.white * (0.92f + 0.08f * Mathf.Sin(elapsed * 5f));
        else
            screen.color = Color.white;
    }
}
