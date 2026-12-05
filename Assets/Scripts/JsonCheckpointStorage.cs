using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>Сохраняет JSON с контрольной суммой и резервной копией в отдельном каталоге.</summary>
public sealed class JsonCheckpointStorage : ICheckpointStorage
{
    private const int MaximumFileBytes = 128 * 1024;
    public string FilePath
    {
        get;
    }

    [Serializable]
    private sealed class Envelope
    {
        public string payload;
        public string sha256;
    }

    public JsonCheckpointStorage(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("Нужен каталог сохранений.", nameof(directory));
        FilePath = Path.Combine(directory, "house-episode-v2.json");
    }

    /// <summary>Пробует основное сохранение, затем последнюю исправную резервную копию.</summary>
    public bool Load(out EpisodeCheckpoint checkpoint)
    {
        return TryRead(FilePath, out checkpoint) || TryRead(FilePath + ".bak", out checkpoint);
    }

    /// <summary>Переносит исправное старое сохранение один раз, оставляя оригинал игроку.</summary>
    public bool ImportOnce(string previousDirectory)
    {
        string marker = FilePath + ".migrated";
        if (File.Exists(marker))
            return false;
        bool imported = false;
        if (!File.Exists(FilePath) && !File.Exists(FilePath + ".bak"))
        {
            var previous = new JsonCheckpointStorage(previousDirectory);
            if (!previous.Load(out var checkpoint) || !Write(checkpoint))
                return false;
            imported = true;
        }
        try
        {
            // Метка переживает «Новую игру», иначе удалённая точка вернётся при перезапуске.
            File.WriteAllText(marker, "2");
        }
        catch (Exception error) when (IsFileError(error))
        {
            Debug.LogWarning("Не удалось отметить перенос сохранения: " + error.Message);
        }
        return imported;
    }

    public bool Write(EpisodeCheckpoint checkpoint)
    {
        if (!IsValid(checkpoint))
            return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string payload = JsonUtility.ToJson(checkpoint);
            var envelope = new Envelope{payload = payload, sha256 = CalculateChecksum(payload)};
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(envelope));
            if (bytes.Length > MaximumFileBytes)
                return false;
            string temporaryPath = FilePath + ".tmp";
            using (var file = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }

            // Незавершённая запись не должна испортить последнее рабочее сохранение.
            if (!File.Exists(FilePath))
                File.Move(temporaryPath, FilePath);
            else
            {
                string backupPath = TryRead(FilePath, out _) ? FilePath + ".bak" : null;
                File.Replace(temporaryPath, FilePath, backupPath);
            }

            return true;
        }
        catch (Exception error)when (IsFileError(error))
        {
            Debug.LogWarning("Не удалось записать сохранение: " + error.Message);
            return false;
        }
    }

    public void Delete()
    {
        foreach (string suffix in new[]{"", ".bak", ".tmp"})
        {
            string path = FilePath + suffix;
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private bool TryRead(string path, out EpisodeCheckpoint checkpoint)
    {
        checkpoint = null;
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length > MaximumFileBytes)
                return false;
            var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
            if (envelope == null || string.IsNullOrEmpty(envelope.payload))
                return false;
            if (CalculateChecksum(envelope.payload) != envelope.sha256)
                return false;
            var candidate = JsonUtility.FromJson<EpisodeCheckpoint>(envelope.payload);
            if (!IsValid(candidate))
                return false;
            checkpoint = candidate;
            return true;
        }
        catch (Exception error)when (IsFileError(error) || error is ArgumentException)
        {
            return false;
        }
    }

    private bool IsValid(EpisodeCheckpoint data)
    {
        if (data == null || data.version != 2 || data.cleaned == null || data.cleaned.Length > 128)
            return false;
        if (!IsFinite(data.playerPosition.x) || !IsFinite(data.playerPosition.y) || !IsFinite(data.playerPosition.z))
            return false;
        if (!IsFinite(data.yaw) || !IsFinite(data.pitch) || !IsFinite(data.playSeconds) || !IsFinite(data.endingSeconds))
            return false;
        if (data.endingSeconds < 0 || data.endingSeconds > 30 || data.playSeconds < 0)
            return false;
        bool hasProgress = data.broom || data.mop || data.toolsReturned || data.cleaned.Length > 0;
        if (hasProgress && !data.unlocked)
            return false;
        if (data.events < 0 || data.events > 31 || (data.ended && !data.toolsReturned))
            return false;
        return true;
    }

    private bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private bool IsFileError(Exception error)
    {
        return error is IOException || error is UnauthorizedAccessException;
    }

    private string CalculateChecksum(string value)
    {
        using (var sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
            return BitConverter.ToString(bytes).Replace("-", "");
        }
    }
}
