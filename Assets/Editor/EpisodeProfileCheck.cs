using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Пишет профиль настоящей игровой сцены при запуске из командной строки.</summary>
[InitializeOnLoad]
public static class EpisodeProfileCheck
{
    private static EpisodeProfiler capture;
    private static double deadline;
    private static bool waitingForGame;

    static EpisodeProfileCheck()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("MotherHouse.Profile", false)) return;
            SessionState.SetBool("MotherHouse.Profile", false);
            waitingForGame = true;
            deadline = EditorApplication.timeSinceStartup + 120;
            EditorApplication.update += Tick;
        };
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MotherHouse.unity");
        SessionState.SetBool("MotherHouse.Profile", true);
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new System.TimeoutException("Profile capture timed out.");
            if (waitingForGame)
            {
                waitingForGame = false;
                EpisodeSave.DirectoryOverride = Path.GetFullPath("QA/Reports/profile-checkpoint");
                var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
                mission.PersistenceEnabled = false;
                mission.Initialize(false);
                mission.GetComponentInParent<DeskFreeWalk>().RestorePose(new Vector3(-.9f, .15f, -3.8f), 0, 0);
                capture = mission.gameObject.AddComponent<EpisodeProfiler>();
                capture.BeginCapture(Path.GetFullPath("QA/Reports/profile.json"));
                return;
            }
            if (capture != null && capture.IsCapturing) return;
            EditorApplication.update -= Tick;
            Debug.Log("EPISODE_PROFILE_PASSED: QA/Reports/profile.json");
            EditorApplication.Exit(0);
        }
        catch (System.Exception error)
        {
            Debug.LogException(error);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(1);
        }
    }
}
