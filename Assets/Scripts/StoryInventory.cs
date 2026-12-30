using UnityEngine;

public sealed class StoryInventory : MonoBehaviour
{
    public static StoryInventory Instance
    {
        get;
        private set;
    }

    public bool HasHouseKeys
    {
        get;
        private set;
    }

    public static void CollectHouseKeys()
    {
        if (Instance == null)
        {
            var inventory = new GameObject("Story Inventory").AddComponent<StoryInventory>();
            Instance = inventory;
            DontDestroyOnLoad(inventory.gameObject);
        }

        Instance.HasHouseKeys = true;
    }

    public static void ResetForNewGame()
    {
        if (Instance == null)
            return;
        var obj = Instance.gameObject;
        Instance = null;
        Destroy(obj);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
