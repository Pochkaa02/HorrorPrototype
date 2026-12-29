using UnityEngine;

// Use the baked prefab in builds, with a layout preview in the editor.
public static class HouseInteriorLayout
{
    public const string Resource = "HouseInterior/FurnishedRooms";
    public static void Install(Transform house)
    {
        if (house.Find("Furnished rooms") != null)
            return;
        var prefab = Resources.Load<GameObject>(Resource);
        if (prefab == null)
        {
#if UNITY_EDITOR
            if (Application.isPlaying) HouseInteriorPlacement.InstallInPlayMode(house);
#else
            Debug.LogError("Отсутствует префаб интерьера: " + Resource, house);
#endif
            return;
        }

        var instance = Object.Instantiate(prefab, house, false);
        instance.name = "Furnished rooms";
    }
}
