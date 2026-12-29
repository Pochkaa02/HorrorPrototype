using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class PlatformCleanup : MonoBehaviour
{
    [SerializeField, Min(0.1f)]
    private float holdSeconds = 1.5f;
    [SerializeField, Min(1f)]
    private float interactionDistance = 4f;
    private readonly List<CleanupTrash> items = new List<CleanupTrash>();
    private readonly List<GameObject> outlines = new List<GameObject>();
    private Mesh poopMesh;
    private Material poopMaterial;
    private Material outlineMaterial;
    private Material progressMaterial;
    private Camera view;
    private CharacterController playerCollider;
    private CleanupTrash hovered;
    private float elapsed;
    private int remaining;
    private GameObject rubbish;
    private GUIStyle label;
    private void Start()
    {
        view = GetComponent<Camera>();
        playerCollider = GetComponentInParent<CharacterController>();
        outlineMaterial = new Material(Resources.Load<Shader>("InteractionOutline"));
        progressMaterial = new Material(Resources.Load<Shader>("CleanupProgress"));
        rubbish = new GameObject("Platform rubbish");
        poopMesh = CreatePoopMesh();
        poopMaterial = new Material(Shader.Find("Standard"));
        poopMaterial.color = new Color(0.20f, 0.085f, 0.028f);
        poopMaterial.SetFloat("_Glossiness", 0.18f);
        Vector3[] positions = {new Vector3(-0.9f, 0.015f, -5.5f), new Vector3(-0.8f, 0.015f, -3.7f), new Vector3(1.7f, 0.015f, -3.5f), new Vector3(-1.1f, 0.015f, -1.4f), new Vector3(-3.1f, 0.015f, -0.8f), new Vector3(-1.1f, 0.015f, 1.6f), new Vector3(1.5f, 0.015f, 3.5f), new Vector3(4.8f, 0.015f, 3.7f)};
        for (int i = 0; i < positions.Length; i++)
        {
            var item = new GameObject("Poop pile " + (i + 1));
            item.transform.SetParent(rubbish.transform, false);
            item.transform.position = new Vector3(positions[i].x * HouseBlockout.WorldScale, positions[i].y, positions[i].z * HouseBlockout.WorldScale);
            item.transform.rotation = Quaternion.Euler(0, i * 47f, 0);
            item.transform.localScale = Vector3.one * (0.95f + i % 3 * 0.12f);
            item.AddComponent<MeshFilter>().sharedMesh = poopMesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = poopMaterial;
            var collider = item.AddComponent<BoxCollider>();
            collider.center = poopMesh.bounds.center;
            collider.size = poopMesh.bounds.size;
            items.Add(item.AddComponent<CleanupTrash>());
            remaining++;
        }
    }

    private static Mesh CreatePoopMesh()
    {
        const int rings = 100, sides = 14;
        var vertices = new Vector3[(rings + 1) * sides];
        var triangles = new int[rings * sides * 6];
        for (int ring = 0; ring <= rings; ring++)
        {
            float t = ring / (float)rings;
            float angle = t * Mathf.PI * 5.2f;
            float radius = 0.19f * (1f - t);
            var center = new Vector3(Mathf.Cos(angle) * radius, 0.085f + t * 0.33f, Mathf.Sin(angle) * radius);
            var tangent = new Vector3(-0.19f * Mathf.Cos(angle) - radius * Mathf.Sin(angle) * Mathf.PI * 5.2f, 0.33f, -0.19f * Mathf.Sin(angle) + radius * Mathf.Cos(angle) * Mathf.PI * 5.2f).normalized;
            var right = Vector3.Cross(tangent, Vector3.up).normalized;
            var up = Vector3.Cross(right, tangent).normalized;
            float thickness = 0.09f * Mathf.Pow(1f - t, 0.65f) + 0.002f;
            // Close both ends; the upper end forms a pointed tip.
            if (ring == 0 || ring == rings)
                thickness = 0.001f;
            for (int side = 0; side < sides; side++)
            {
                float around = side * Mathf.PI * 2f / sides;
                var vertex = center + thickness * (right * Mathf.Cos(around) + up * Mathf.Sin(around));
                vertex.y = Mathf.Max(0.005f, vertex.y);
                vertices[ring * sides + side] = vertex;
                if (ring == rings)
                    continue;
                int a = ring * sides + side, b = ring * sides + (side + 1) % sides;
                int offset = (ring * sides + side) * 6;
                triangles[offset] = a;
                triangles[offset + 1] = a + sides;
                triangles[offset + 2] = b;
                triangles[offset + 3] = b;
                triangles[offset + 4] = a + sides;
                triangles[offset + 5] = b + sides;
            }
        }

        var mesh = new Mesh{name = "Coiled poop", vertices = vertices, triangles = triangles};
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void Update()
    {
        var target = Cursor.lockState == CursorLockMode.Locked ? FindTarget() : null;
        AdvanceCleanup(target, Input.GetKey(KeyCode.E), Time.deltaTime);
    }

    private CleanupTrash FindTarget()
    {
        var ray = new Ray(view.transform.position, view.transform.forward);
        CleanupTrash closest = null;
        float nearest = interactionDistance;
        foreach (var item in items)
        {
            if (item == null || item.Collected)
                continue;
            var collider = item.GetComponent<BoxCollider>();
            // Small floor objects need some aiming tolerance at standing camera height.
            var aimBounds = collider.bounds;
            aimBounds.Expand(0.24f);
            if (!aimBounds.IntersectRay(ray, out float distance) || distance > nearest)
                continue;
            // Check the actual object, so aiming assistance never reaches through walls.
            Vector3 destination = collider.bounds.center;
            if (Vector3.Distance(view.transform.position, destination) > interactionDistance)
                continue;
            Vector3 toItem = destination - view.transform.position;
            bool blocked = false;
            foreach (var obstacle in Physics.RaycastAll(view.transform.position, toItem.normalized, toItem.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (obstacle.collider == playerCollider || obstacle.collider.GetComponentInParent<CleanupTrash>() == item)
                    continue;
                blocked = true;
                break;
            }

            if (blocked)
                continue;
            closest = item;
            nearest = distance;
        }

        return closest;
    }

    private void AdvanceCleanup(CleanupTrash target, bool holding, float deltaTime)
    {
        if (target != hovered)
        {
            ClearOutline();
            hovered = target;
            elapsed = 0;
            if (hovered != null && !hovered.Collected)
                foreach (var mesh in hovered.GetComponentsInChildren<MeshFilter>())
                {
                    var outline = new GameObject("Rubbish outline");
                    outline.transform.SetParent(mesh.transform, false);
                    outline.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                    var renderer = outline.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = outlineMaterial;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    outlines.Add(outline);
                }
        }

        if (hovered == null || hovered.Collected)
        {
            elapsed = 0;
            return;
        }

        elapsed = holding ? elapsed + deltaTime : 0;
        if (elapsed >= holdSeconds)
        {
            ClearOutline();
            hovered.Collect();
            hovered = null;
            elapsed = 0;
            remaining--;
        }
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        label ??= new GUIStyle(GUI.skin.label)
        {font = Resources.Load<Font>("ObjectiveFont"), fontSize = Mathf.Max(16, Screen.height / 45), normal = {textColor = new Color(0.96f, 0.94f, 0.87f)}};
        GUI.Label(new Rect(Screen.width * 0.05f, Screen.height * 0.08f, Screen.width * 0.85f, 40), remaining > 0 ? "Уберите мусор — осталось " + remaining : "Мусор убран", label);
        GUI.Label(new Rect(Screen.width / 2f - 3, Screen.height / 2f - 10, 20, 25), "·");
        if (hovered == null)
            return;
        float size = Mathf.Max(52, Screen.height * 0.075f);
        progressMaterial.SetFloat("_Progress", Mathf.Clamp01(elapsed / holdSeconds));
        Graphics.DrawTexture(new Rect((Screen.width - size) / 2, (Screen.height - size) / 2, size, size), Texture2D.whiteTexture, progressMaterial);
        var previous = label.alignment;
        label.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(Screen.width / 2f - 230, Screen.height / 2f + size * 0.6f, 460, 40), "Удерживайте E — убрать", label);
        label.alignment = previous;
    }

    private void ClearOutline()
    {
        foreach (var outline in outlines)
            Destroy(outline);
        outlines.Clear();
    }

    private void OnDestroy()
    {
        ClearOutline();
        if (outlineMaterial != null)
            Destroy(outlineMaterial);
        if (progressMaterial != null)
            Destroy(progressMaterial);
        if (rubbish != null)
            Destroy(rubbish);
        if (poopMesh != null)
            Destroy(poopMesh);
        if (poopMaterial != null)
            Destroy(poopMaterial);
    }
}
