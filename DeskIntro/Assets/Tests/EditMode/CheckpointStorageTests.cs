using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using UnityEngine;

public sealed class CheckpointStorageTests
{
    private string directory;
    private JsonCheckpointStorage storage;
    [SetUp]
    public void SetUp()
    {
        directory = Path.Combine(Path.GetTempPath(), "deskintro-tests-" + Guid.NewGuid());
        storage = new JsonCheckpointStorage(directory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, true);
    }

    [Test]
    public void MissingSave_ReturnsFalse()
    {
        Assert.That(storage.Load(out _), Is.False);
    }

    [Test]
    public void RoundTrip_RetainsProgressAndPose()
    {
        var checkpoint = new EpisodeCheckpoint{unlocked = true, broom = true, mop = true, events = 3, cleaned = new[]{"dust-1", "paper-2"}, closedInteriorDoors = new[]{"interior-door-1"}, playerPosition = new Vector3(1, .15f, -3), yaw = 40, pitch = -20, playSeconds = 122};
        ICheckpointStorage contract = storage;
        Assert.That(contract.Write(checkpoint), Is.True);
        Assert.That(contract.Load(out var loaded), Is.True);
        Assert.That(loaded.cleaned, Is.EqualTo(checkpoint.cleaned));
        Assert.That(loaded.closedInteriorDoors, Is.EqualTo(checkpoint.closedInteriorDoors));
        Assert.That(loaded.playerPosition, Is.EqualTo(checkpoint.playerPosition));
        Assert.That(loaded.yaw, Is.EqualTo(40));
        Assert.That(loaded.pitch, Is.EqualTo(-20));
        Assert.That(loaded.events, Is.EqualTo(3));
    }

    [Test]
    public void DamagedMainSave_UsesLastValidBackup()
    {
        storage.Write(new EpisodeCheckpoint{playSeconds = 10});
        storage.Write(new EpisodeCheckpoint{playSeconds = 20});
        File.WriteAllText(storage.FilePath, "{broken");
        Assert.That(storage.Load(out var loaded), Is.True);
        Assert.That(loaded.playSeconds, Is.EqualTo(10));
        storage.Write(new EpisodeCheckpoint{playSeconds = 30});
        File.WriteAllText(storage.FilePath, "{broken-again");
        Assert.That(storage.Load(out loaded), Is.True);
        Assert.That(loaded.playSeconds, Is.EqualTo(10));
    }

    [Test]
    public void Checksum_DetectsEditedPayload()
    {
        storage.Write(new EpisodeCheckpoint{playSeconds = 123});
        File.WriteAllText(storage.FilePath, File.ReadAllText(storage.FilePath).Replace("123", "456"));
        Assert.That(storage.Load(out _), Is.False);
    }

    [TestCase("malformed")]
    [TestCase("oversized")]
    [TestCase("wrong-version")]
    [TestCase("tools-without-key")]
    [TestCase("invalid-events")]
    [TestCase("negative-time")]
    [TestCase("invalid-ending")]
        [TestCase("too-many-items")]
    [TestCase("ending-too-long")]
    public void Load_RejectsInvalidFiles(string fault)
    {
        Directory.CreateDirectory(directory);
        var checkpoint = new EpisodeCheckpoint();
        switch (fault)
        {
            case "wrong-version":
                checkpoint.version = 999;
                break;
            case "tools-without-key":
                checkpoint.broom = true;
                break;
            case "invalid-events":
                checkpoint.events = 32;
                break;
            case "negative-time":
                checkpoint.playSeconds = -1;
                break;
            case "invalid-ending":
                checkpoint.ended = true;
                break;
            case "too-many-items":
                checkpoint.cleaned = new string[129];
                break;
            case "ending-too-long":
                checkpoint.endingSeconds = 31;
                break;
        }

        string payload = JsonUtility.ToJson(checkpoint);
        string checksum;
        using (var sha = SHA256.Create())
            checksum = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "");
        string envelope = JsonUtility.ToJson(new CheckedPayload{payload = payload, sha256 = checksum});
        if (fault == "malformed")
            envelope = "{invalid";
        if (fault == "oversized")
            envelope = new string ('x', 128 * 1024 + 1);
        File.WriteAllText(storage.FilePath, envelope);
        Assert.That(storage.Load(out _), Is.False, fault);
    }

    [Test]
    public void InvalidWrite_DoesNotReplaceExistingSave()
    {
        storage.Write(new EpisodeCheckpoint{playSeconds = 12});
        Assert.That(storage.Write(new EpisodeCheckpoint{version = 999}), Is.False);
        Assert.That(storage.Write(null), Is.False);
        Assert.That(storage.Write(new EpisodeCheckpoint { cleaned = null }), Is.False);
        Assert.That(storage.Load(out var loaded), Is.True);
        Assert.That(loaded.playSeconds, Is.EqualTo(12));
    }

    [Test]
    public void NewGame_RemovesMainBackupAndTemporaryFile()
    {
        storage.Write(new EpisodeCheckpoint());
        storage.Write(new EpisodeCheckpoint());
        File.WriteAllText(storage.FilePath + ".tmp", "unfinished");
        storage.Delete();
        Assert.That(Directory.GetFiles(directory), Is.Empty);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void Constructor_RequiresDirectory(string path)
    {
        Assert.Throws<ArgumentException>(() => new JsonCheckpointStorage(path));
    }

    [Serializable]
    private sealed class CheckedPayload
    {
        public string payload;
        public string sha256;
    }
}
