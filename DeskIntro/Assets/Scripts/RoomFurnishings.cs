using UnityEngine;

public sealed class RoomFurnishings : MonoBehaviour
{
    private Material floorMaterial;
    private Material originalFloor;
    private Renderer floor;
    private GameObject root;
    public static void Install(GameObject camera)
    {
        if (camera.GetComponent<RoomFurnishings>() == null)
            camera.AddComponent<RoomFurnishings>();
    }

    private void Start()
    {
        var room = GameObject.Find("Study");
        root = new GameObject("Room furnishings");
        root.transform.SetParent(room.transform, false);
        foreach (string name in new[]{"Window sill", "Window crossbar", "Window mullion", "Open window left frame", "Open window right frame", "Open window top frame", "Open window bottom frame"})
        {
            var old = GameObject.Find(name);
            if (old != null)
                old.SetActive(false);
        }

        var window = Place("window", new Vector3(0.91f, 1.64f, 0.72f), 180f, new Vector3(1.43f, 1.30f, 0.26f));
        window.name = "Detailed casement window";
        var chair = Place("office-chair", new Vector3(0.24f, 0, -0.93f), 0f, Vector3.zero);
        chair.name = "Player office chair";
        floor = GameObject.Find("Floor").GetComponent<Renderer>();
        originalFloor = floor.sharedMaterial;
        floorMaterial = new Material(Resources.Load<Shader>("RoomOakFloor"));
        floorMaterial.mainTexture = Resources.Load<Texture2D>("RoomOakFloor");
        floorMaterial.SetTexture("_BumpMap", Resources.Load<Texture2D>("RoomOakFloorNormal"));
        floor.sharedMaterial = floorMaterial;
    }

    private GameObject Place(string name, Vector3 position, float yaw, Vector3 size)
    {
        var prefab = Resources.Load<GameObject>("ComputerModels/" + name);
        if (prefab == null)
            throw new System.InvalidOperationException("Missing downloaded room model: " + name);
        var instance = Instantiate(prefab, root.transform);
        instance.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var renderers = instance.GetComponentsInChildren<MeshRenderer>();
        var bounds = BoundsOf(renderers);
        if (size != Vector3.zero)
        {
            instance.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            bounds = BoundsOf(renderers);
            instance.transform.position += position - bounds.center;
        }
        else
            instance.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return instance;
    }

    private static Bounds BoundsOf(MeshRenderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private void OnDestroy()
    {
        if (floor != null)
            floor.sharedMaterial = originalFloor;
        if (floorMaterial != null)
            Destroy(floorMaterial);
        if (root != null)
            Destroy(root);
    }
}
