using System;
using System.IO;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class ProfilerAndInventoryTests
{
    [UnityTest]
    public IEnumerator Inventory_CollectsKeysOnceAndResetsForNewGame()
    {
        StoryInventory.ResetForNewGame(); yield return null;
        StoryInventory.CollectHouseKeys(); var original = StoryInventory.Instance;
        StoryInventory.CollectHouseKeys();
        Assert.That(StoryInventory.Instance, Is.SameAs(original));
        Assert.That(StoryInventory.Instance.HasHouseKeys, Is.True);
        StoryInventory.ResetForNewGame(); yield return null;
        Assert.That(StoryInventory.Instance, Is.Null);
    }

    [UnityTest]
    public IEnumerator Profiler_WritesRequestedNumberOfFrames()
    {
        string path = Path.Combine(Path.GetTempPath(), "mother-house-profile-" + Guid.NewGuid() + ".json");
        var owner = new GameObject("Test profiler");
        try
        {
            var profiler = owner.AddComponent<EpisodeProfiler>();
            Assert.Throws<ArgumentOutOfRangeException>(() => profiler.BeginCapture(path, 0));
            profiler.BeginCapture(path, 5);
            for (int frame = 0; frame < 10 && profiler.IsCapturing; frame++) yield return null;
            Assert.That(profiler.IsCapturing, Is.False);
            Assert.That(File.Exists(path), Is.True);
            var report = JsonUtility.FromJson<EpisodeProfiler.CaptureReport>(File.ReadAllText(path));
            Assert.That(report.frames.Length, Is.EqualTo(5));
            Assert.That(report.unityVersion, Is.Not.Empty);
            foreach (var sample in report.frames)
                Assert.That(sample.frameMilliseconds, Is.GreaterThanOrEqualTo(0));
        }
        finally
        {
            Object.Destroy(owner);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
