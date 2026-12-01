using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;

/// <summary>Собирает ограниченный по времени отчёт CPU и памяти. Работает только по явному запуску.</summary>
public sealed class EpisodeProfiler : MonoBehaviour
{
    [Serializable]
    public sealed class FrameSample
    {
        public float frameMilliseconds;
        public double mainThreadMilliseconds;
        public long allocatedMemoryBytes;
    }

    [Serializable]
    public sealed class CaptureReport
    {
        public string unityVersion;
        public string platform;
        public bool mainThreadCounterAvailable;
        public bool memoryCounterAvailable;
        public FrameSample[] frames;
    }

    public bool IsCapturing { get; private set; }
    private readonly List<FrameSample> samples = new List<FrameSample>();
    private ProfilerRecorder mainThread;
    private ProfilerRecorder memory;
    private string outputPath;
    private int frameLimit;

    /// <summary>Начинает запись. В тестах достаточно нескольких кадров, для игры лучше 300–600.</summary>
    public void BeginCapture(string filePath, int frames = 300)
    {
        if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("Нужен путь отчёта.", nameof(filePath));
        if (frames < 1 || frames > 36000) throw new ArgumentOutOfRangeException(nameof(frames));
        StopCounters();
        outputPath = filePath;
        frameLimit = frames;
        samples.Clear();
        mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
        memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 1);
        IsCapturing = true;
    }

    private void LateUpdate()
    {
        if (!IsCapturing) return;
        samples.Add(new FrameSample
        {
            frameMilliseconds = Time.unscaledDeltaTime * 1000,
            mainThreadMilliseconds = mainThread.Valid ? mainThread.LastValue / 1000000.0 : 0,
            allocatedMemoryBytes = memory.Valid ? memory.LastValue : 0
        });
        if (samples.Count >= frameLimit) FinishCapture();
    }

    private void FinishCapture()
    {
        var report = new CaptureReport
        {
            unityVersion = Application.unityVersion,
            platform = Application.platform.ToString(),
            mainThreadCounterAvailable = mainThread.Valid,
            memoryCounterAvailable = memory.Valid,
            frames = samples.ToArray()
        };
        IsCapturing = false;
        StopCounters();
        string directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        Directory.CreateDirectory(directory);
        File.WriteAllText(outputPath, JsonUtility.ToJson(report, true));
    }

    private void StopCounters()
    {
        mainThread.Dispose();
        memory.Dispose();
    }

    private void OnDestroy()
    {
        IsCapturing = false;
        StopCounters();
    }
}
