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
