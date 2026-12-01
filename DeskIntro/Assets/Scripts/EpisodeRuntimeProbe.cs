using UnityEngine;
using System;
using System.Collections;
using System.Linq;

// Explicit command-line QA only. It never runs during a normal game launch.
public sealed class EpisodeRuntimeProbe : MonoBehaviour
{
    static int errors;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        if (!Environment.GetCommandLineArgs().Contains("--episode-smoke"))
            return;
        errors = 0;
        Application.logMessageReceived += Count;
        EpisodeSave.DirectoryOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "house-player-smoke-checkpoint");
        EpisodeSave.NewGame();
        var go = new GameObject("Command-line runtime probe");
        DontDestroyOnLoad(go);
        go.AddComponent<EpisodeRuntimeProbe>();
    }

    static void Count(string message, string stack, LogType kind)
    {
        if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert)
            errors++;
    }

    IEnumerator Start()
    {
        yield return null;
        yield return null;
        try
        {
            var shot = UnityEngine.Object.FindFirstObjectByType<DeskIntroShot>();
            if (shot == null)
                throw new Exception("Intro scene missing");
            shot.Skip();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Application.Quit(1);
            yield break;
        }

        yield return null;
        yield return null;
        StoryInventory.CollectHouseKeys();
        CedarTravel.Enter(false);
        yield return null;
        yield return null;
        HouseCleaningMission mission = null;
        try
        {
            mission = UnityEngine.Object.FindFirstObjectByType<HouseCleaningMission>();
            if (mission == null || !mission.UsesSceneLayout || mission.gameObject.scene.name != CedarTravel.House)
                throw new Exception("House scene did not load");
            mission.Initialize();
            mission.Step(mission.Targets.First(t => t.Kind == HouseCleaningKind.Door), true, false, .1f);
            foreach (var t in mission.Targets.Where(t => t.Kind == HouseCleaningKind.Broom || t.Kind == HouseCleaningKind.Mop))
                mission.Step(t, true, false, .1f);
            foreach (var kind in new[]{HouseCleaningKind.Rubbish, HouseCleaningKind.Debris, HouseCleaningKind.Dust})
                mission.Step(mission.Targets.First(t => t.Kind == kind), true, true, 3);
            if (mission.CleanedCount != 3 || !mission.HasBroom || !mission.HasMop)
                throw new Exception("Built player actions failed");
            if (!mission.SaveNow(false) || !EpisodeSave.Load(out var saved) || saved.cleaned.Length != 3)
                throw new Exception("Built player save failed");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Application.Quit(1);
            yield break;
        }

        yield return null;
        yield return null;
        if (mission != null)
            mission.PersistenceEnabled = false;
        EpisodeSave.NewGame();
        Application.logMessageReceived -= Count;
        if (errors == 0)
            Debug.Log("EPISODE_PLAYER_SMOKE_PASSED: actual Linux executable, intro colliders, gameplay actions and checkpoint");
        else
            Debug.LogError("EPISODE_PLAYER_SMOKE_FAILED: " + errors + " runtime errors");
        Application.Quit(errors == 0 ? 0 : 1);
    }
}
