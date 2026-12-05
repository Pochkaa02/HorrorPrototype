using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Переход из вступления и безопасный запуск дома прямо из редактора.</summary>
public static class HouseTravel
{
    public const string House = "MotherHouse";
    static bool entering;
    static bool resume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetTransition()
    {
        entering = false;
        resume = false;
    }

    public static void Enter(bool fromCheckpoint)
    {
        if (entering) return;
        entering = true;
        resume = fromCheckpoint;
        SceneManager.LoadScene(House, LoadSceneMode.Single);
    }

    public static bool PrepareArrival()
    {
        bool restore = entering && resume;
#if UNITY_EDITOR
        // При запуске F5 из окна дома не затрагиваем пользовательское сохранение.
        if (!entering && string.IsNullOrEmpty(EpisodeSave.DirectoryOverride))
            EpisodeSave.DirectoryOverride = System.IO.Path.Combine(Application.temporaryCachePath, "MotherHousePreview");
#endif
        if (!entering) StoryInventory.CollectHouseKeys();
        ResetTransition();
        return restore;
    }
}
