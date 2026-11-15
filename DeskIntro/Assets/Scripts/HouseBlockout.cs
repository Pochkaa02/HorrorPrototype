using UnityEngine;

// Plan coordinates: west/east = -7/+7 m, south/north = -6/+6 m.
public sealed class HouseBlockout : MonoBehaviour
{
    public const float WorldScale = 1f;
    public static readonly Vector3 EntrySpawn = new Vector3(-0.9f * WorldScale, 0.05f, -7.1f * WorldScale);
    private Material wallMaterial;
    private HouseArchitecture architecture;
    public static void Build()
    {
        var house = new GameObject("House — finished exterior and interior");
        house.transform.localScale = new Vector3(WorldScale, 1f, WorldScale);
        house.AddComponent<HouseBlockout>().CreateWalls();
    }

    private void CreateWalls()
    {
        architecture = gameObject.AddComponent<HouseArchitecture>();
        architecture.Initialize();
        wallMaterial = architecture.Plaster;
        architecture.Facade("North facade", true, -7, 7, 6, 1, new float[]{-5.2f, -3.6f, -1.25f, .9f, 2.25f, 4.25f, 5.8f});
        architecture.Facade("West facade", false, -6, 6, -7, -1, new float[]{-4.2f, -.9f, 2.6f, 4.6f});
        architecture.Facade("East facade", false, -6, 6, 7, 1, new float[]{-4.2f, -2.3f, 1.3f, 4.3f});
        architecture.Facade("Bedroom facade", true, -7, -2, -6, -1, new float[]{-5.5f, -3.4f});
        architecture.Facade("Office facade", true, 3, 7, -6, -1, new float[]{4.3f, 5.9f});
        Vertical("Entrance left return", -2, -6, -4.5f, true);
        Vertical("Entrance right return", 3, -6, -4.5f, true);
        HorizontalDoor("Front entrance", -2, 3, -4.5f, -1.45f, -0.35f, true);
        Vertical("Living room / hall", -2, 0.2f, 6);
        HorizontalDoor("Living room entrance", -7, -2, 0.2f, -3.4f, -2.4f);
        Vertical("Laundry / hall", -4, -2.2f, 0.2f);
        HorizontalDoor("Laundry entrance", -7, -4, -2.2f, -5.3f, -4.35f);
        HorizontalDoor("Bedroom entrance", -4, -2, -2.2f, -3.3f, -2.35f);
        Vertical("Bedroom / entrance hall", -2, -4.5f, -2.2f);
        Vertical("Small bathroom / stairs", 0, 4.2f, 6);
        HorizontalDoor("Small bathroom entrance", -2, 0, 4.2f, -1.45f, -0.55f);
        Vertical("Stairs / dining", 3.2f, 4.2f, 6);
        HorizontalDoor("Stairwell entrance", 0, 3.2f, 4.2f, 0.6f, 1.7f);
        HorizontalDoor("Pantry entrance", 0, 3, 2.8f, 1.25f, 2.2f);
        Vertical("Pantry / hall", 0, 0.9f, 2.8f);
        Vertical("Pantry / kitchen", 3, 0.9f, 2.8f);
        Horizontal("Pantry / bathroom", 0, 3, 0.9f);
        VerticalDoor("Main bathroom entrance", 0, -0.9f, 0.9f, -0.65f, 0.25f);
        Vertical("Bathroom / kitchen", 3, -0.9f, 0.9f);
        Horizontal("Bathroom south wall", 0, 3, -0.9f);
        Vertical("Entrance hall return", 0, -2.9f, -0.9f);
        Vertical("Office / entrance hall", 3, -6, -0.9f);
        HorizontalDoor("Office entrance", 3, 7, -0.9f, 3.55f, 4.55f);
        architecture.Complete();
        gameObject.AddComponent<HallArtDirection>().Apply();
    }

    private void Horizontal(string name, float from, float to, float z, bool exterior = false)
    {
        Wall(name, new Vector3((from + to) / 2, 1.4f, z), new Vector3(to - from, 2.8f, exterior ? 0.28f : 0.18f));
    }

    private void Vertical(string name, float x, float from, float to, bool exterior = false)
    {
        Wall(name, new Vector3(x, 1.4f, (from + to) / 2), new Vector3(exterior ? 0.28f : 0.18f, 2.8f, to - from));
    }

    private void HorizontalDoor(string name, float from, float to, float z, float a, float b, bool exterior = false)
    {
        Horizontal(name + " left", from, a, z, exterior);
        Horizontal(name + " right", b, to, z, exterior);
        Wall(name + " lintel", new Vector3((a + b) / 2, 2.5f, z), new Vector3(b - a, 0.6f, exterior ? 0.28f : 0.18f));
    }

    private void VerticalDoor(string name, float x, float from, float to, float a, float b)
    {
        Vertical(name + " left", x, from, a);
        Vertical(name + " right", x, b, to);
        Wall(name + " lintel", new Vector3(x, 2.5f, (a + b) / 2), new Vector3(0.18f, 0.6f, b - a));
    }

    private void Wall(string name, Vector3 position, Vector3 size)
    {
        DownloadedHouseModels.Wall(name, transform, position, size);
    }
}
