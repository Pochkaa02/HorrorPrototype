using System.IO;
using UnityEngine;

/// <summary>Точка доступа из Unity-сцены. Файловую работу выполняет объект JsonCheckpointStorage.</summary>
public static class EpisodeSave
{
    public static string DirectoryOverride
    {
        get;
        set;
    }

    private static JsonCheckpointStorage Storage
    {
        get
        {
            return new JsonCheckpointStorage(DirectoryOverride ?? Application.persistentDataPath);
        }
    }

    public static string PathName
    {
        get
        {
            return Storage.FilePath;
        }
    }

    public static void ImportPreviousProgress()
    {
        if (DirectoryOverride != null || Application.isEditor)
            return;
        if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.LinuxPlayer)
            return;
        // До смены названия Unity записывала прохождение в каталог с именами по умолчанию.
        DirectoryInfo dataRoot = Directory.GetParent(Application.persistentDataPath)?.Parent;
        if (dataRoot != null)
            Storage.ImportOnce(Path.Combine(dataRoot.FullName, "DefaultCompany", "DeskIntro"));
    }

    public static bool Load(out EpisodeCheckpoint checkpoint)
    {
        return Storage.Load(out checkpoint);
    }

    public static bool Write(EpisodeCheckpoint checkpoint)
    {
        return Storage.Write(checkpoint);
    }

    public static void NewGame()
    {
        Storage.Delete();
    }
}
