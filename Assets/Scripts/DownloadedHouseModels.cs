using UnityEngine;
using System.Linq;

// Downloaded CC0 meshes are fitted in the existing house's plan coordinates.
public static class DownloadedHouseModels
{
    public static GameObject Place(string model, string name, Transform parent, Vector3 center, Vector3 size, float yaw = 0)
    {
        var prefab = Resources.Load<GameObject>("HouseModels/" + model);
        if (prefab == null)
            throw new System.InvalidOperationException("Missing house model: " + model + ". Run Mother House/Assets/Import downloaded models.");
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = center;
        root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        // FBX roots carry their Z-up to Y-up rotation. Preserve it and fit a wrapper.
        var mesh = new GameObject("Normalized model geometry");
        mesh.transform.SetParent(root.transform, false);
        Object.Instantiate(prefab, mesh.transform);
        var bounds = new Bounds();
        bool first = true;
        foreach (var filter in mesh.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null)
                continue;
            var b = filter.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                corner = root.transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                if (first)
                {
                    bounds = new Bounds(corner, Vector3.zero);
                    first = false;
                }
                else
                    bounds.Encapsulate(corner);
            }
        }

        var scale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
        mesh.transform.localScale = scale;
        mesh.transform.localPosition = -Vector3.Scale(bounds.center, scale);
        return root;
    }

    public static GameObject Wall(string name, Transform parent, Vector3 center, Vector3 size)
    {
        bool horizontal = size.x >= size.z;
        float length = horizontal ? size.x : size.z;
        int count = Mathf.Max(1, Mathf.CeilToInt(length / 2f));
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        for (int i = 0; i < count; i++)
        {
            float offset = -length * .5f + (i + .5f) * length / count;
            var p = center + (horizontal ? Vector3.right : Vector3.forward) * offset;
            Place("modular-wall-straight", "Imported wall panel", root.transform, p, new Vector3(length / count, size.y, horizontal ? size.z : size.x), horizontal ? 0 : 90);
        }

        var collider = root.AddComponent<BoxCollider>();
        collider.center = center;
        collider.size = size;
        return root;
    }

    public static void Floor(Transform parent, string name, float a, float b, float c, float d, float height = .025f)
    {
        int nx = Mathf.CeilToInt((b - a) / 2), nz = Mathf.CeilToInt((d - c) / 2);
        for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
            {
                var size = new Vector3((b - a) / nx, .10f, (d - c) / nz);
                var tile = Place("modular-floor-tile", name, parent, new Vector3(a + (x + .5f) * size.x, height, c + (z + .5f) * size.z), size);
                tile.AddComponent<BoxCollider>().size = size;
            }
    }

    public static Transform Door(Transform parent, Vector3 center, float width, float yaw)
    {
        bool entry = Mathf.Abs(center.z + 4.5f) < .1f;
        var root = Place(entry ? "SingleEntryDoor" : "SingleInteriorDoor", "Imported single door", parent, center, new Vector3(width, 2.2f, entry ? .24f : .18f), yaw);
        var hinge = root.GetComponentsInChildren<Transform>().Single(t => t.name == "Door hinge");
        // Bake the fitted TRS into the hinge before rotating: a scaled ancestor would stretch a swinging leaf.
        hinge.SetParent(root.transform, true);
        // В тесном гостевом санузле створка иначе зажимает игрока между раковиной и унитазом.
        bool guestBath = Mathf.Abs(center.x + 1f) < .05f && Mathf.Abs(center.z - 4.2f) < .05f;
        bool inwardSouth = guestBath || Mathf.Abs(center.z - 2.8f) < .1f || Mathf.Abs(center.z + .9f) < .1f || (Mathf.Abs(center.z + 2.2f) < .1f && center.x > -4);
        hinge.localRotation = Quaternion.Euler(0, inwardSouth ? 100 : -100, 0);
        return hinge;
    }
}
