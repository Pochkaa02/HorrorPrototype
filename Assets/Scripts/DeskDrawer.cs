using System.Collections;
using UnityEngine;

public sealed class DeskDrawer : MonoBehaviour
{
    public bool IsOpen
    {
        get;
        private set;
    }

    public bool IsMoving
    {
        get;
        private set;
    }

    private Vector3 closedPosition;
    private Vector3 openPosition;
    public static void Install()
    {
        var drawerObject = GameObject.Find("office-desk_drawer");
        var keys = GameObject.Find("House keys");
        if (drawerObject == null || keys == null || drawerObject.GetComponent<DeskDrawer>() != null)
            return;
        var drawer = drawerObject.AddComponent<DeskDrawer>();
        drawer.closedPosition = drawer.transform.position;
        drawer.openPosition = drawer.closedPosition + Vector3.back * 0.235f;
        var renderers = drawer.GetComponentsInChildren<MeshRenderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        float floor = bounds.min.y + 0.031f;
        keys.transform.SetParent(drawer.transform, true);
        keys.transform.position = new Vector3(bounds.center.x + 0.045f, floor, bounds.min.z + 0.19f);
        keys.transform.rotation = Quaternion.Euler(0, -12f, 0);
        var contents = new GameObject("Drawer contents").transform;
        contents.SetParent(drawer.transform, false);
        Place("pen", contents, new Vector3(bounds.min.x + 0.105f, floor, bounds.center.z + 0.08f), -18f);
        Place("pencil", contents, new Vector3(bounds.center.x + 0.04f, floor, bounds.center.z + 0.11f), 12f);
        Place("crumpled-paper", contents, new Vector3(bounds.min.x + 0.075f, floor, bounds.max.z - 0.09f), 25f, 0.05f);
        Place("crumpled-paper", contents, new Vector3(bounds.max.x - 0.07f, floor, bounds.max.z - 0.1f), -30f, 0.04f);
        // The tabletop blocks selection of contents while the drawer is closed.
        var desk = GameObject.Find("Office Desk (Grab3D)");
        foreach (var mesh in desk.GetComponentsInChildren<MeshFilter>())
        {
            if (mesh.transform.IsChildOf(drawer.transform) || mesh.GetComponent<Collider>() != null)
                continue;
            mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
        }
    }

    private static void Place(string asset, Transform parent, Vector3 position, float yaw, float size = 0)
    {
        var prefab = Resources.Load<GameObject>("ComputerModels/" + asset);
        if (prefab == null)
            return;
        var item = Instantiate(prefab, parent);
        item.name = "Drawer " + asset;
        item.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var renderers = item.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        if (size > 0)
        {
            item.transform.localScale *= size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
        }

        item.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    public void Toggle()
    {
        if (!IsMoving)
            StartCoroutine(Slide());
    }

    private IEnumerator Slide()
    {
        IsMoving = true;
        bool opening = !IsOpen;
        IsOpen = false;
        Vector3 start = transform.position;
        Vector3 end = opening ? openPosition : closedPosition;
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.65f)
        {
            transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }

        transform.position = end;
        IsOpen = opening;
        IsMoving = false;
    }
}
