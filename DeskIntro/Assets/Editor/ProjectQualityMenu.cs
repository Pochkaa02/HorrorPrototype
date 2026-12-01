using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Точки входа для проверки и профилирования без редактирования игровой сцены.</summary>
public static class ProjectQualityMenu
{
    [MenuItem("Tools/DeskIntro/Profile 300 gameplay frames")]
    public static void ProfileCurrentScene()
    {
        if (!EditorApplication.isPlaying || Camera.main == null)
        {
            Debug.LogWarning("Сначала запусти Play Mode и открой нужную часть игры.");
            return;
        }
        var profiler = Camera.main.GetComponent<EpisodeProfiler>();
        if (profiler == null) profiler = Camera.main.gameObject.AddComponent<EpisodeProfiler>();
        string path = Path.GetFullPath("QA/Reports/profile.json");
        profiler.BeginCapture(path);
        Debug.Log("Профилирование 300 кадров. Отчёт: " + path);
    }
}
