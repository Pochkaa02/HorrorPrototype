using UnityEngine;
using System;
using System.Collections;
using System.IO;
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
        Application.runInBackground = true;
        Application.logMessageReceived += Count;
        EpisodeSave.DirectoryOverride = Path.Combine(Path.GetTempPath(), "house-player-smoke-" + Guid.NewGuid());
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

    readonly string frameFolder = Environment.GetEnvironmentVariable("MOTHER_HOUSE_QA_FRAMES");

    void Frame(string name)
    {
        if (string.IsNullOrEmpty(frameFolder)) return;
        Directory.CreateDirectory(frameFolder);
        // Скрытое окно Windows может вернуть чёрный кадр из ScreenCapture.
        // Отрисовываем обе камеры в том же порядке, что и в обычной игре.
        var camera = UnityEngine.Object.FindFirstObjectByType<HouseCleaningMission>().GetComponent<Camera>();
        var output = RenderTexture.GetTemporary(1280, 720, 24);
        var current = RenderTexture.active;
        var original = camera.targetTexture;
        var image = new Texture2D(output.width, output.height, TextureFormat.RGB24, false);
        try
        {
            foreach (var other in Camera.allCameras)
                if (other != camera && other.targetTexture != null && other.enabled) other.Render();
            camera.targetTexture = output;
            camera.Render();
            RenderTexture.active = output;
            image.ReadPixels(new Rect(0, 0, output.width, output.height), 0, 0);
            image.Apply();
            byte[] png = image.EncodeToPNG();
            if (png.Length < 20000) throw new Exception("Empty render " + name);
            File.WriteAllBytes(Path.Combine(frameFolder, name + ".png"), png);
        }
        finally
        {
            camera.targetTexture = original;
            RenderTexture.active = current;
            RenderTexture.ReleaseTemporary(output);
            Destroy(image);
        }
    }

    IEnumerator Start()
    {
        // Ошибка при проверке любого этапа должна завершить этот отдельный процесс.
        var test = PlayEpisode();
        while (true)
        {
            try
            {
                if (!test.MoveNext()) yield break;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Application.Quit(1);
                yield break;
            }
            yield return test.Current;
        }
    }

    IEnumerator PlayEpisode()
    {
        yield return null;
        yield return null;
        var shot = UnityEngine.Object.FindFirstObjectByType<IntroShot>();
        if (shot == null) throw new Exception("Intro scene missing");
        shot.Skip();
        yield return null;
        yield return null;
        var drawer = UnityEngine.Object.FindFirstObjectByType<DeskDrawer>();
        drawer.Toggle();
        yield return new WaitForSeconds(.85f);
        if (!drawer.IsOpen || GameObject.Find("House keys") == null) throw new Exception("Keys missing");
        StoryInventory.CollectHouseKeys();
        HouseTravel.Enter(false);
        yield return null;
        yield return null;
        var mission = UnityEngine.Object.FindFirstObjectByType<HouseCleaningMission>();
        if (mission == null || !mission.UsesSceneLayout || mission.gameObject.scene.name != HouseTravel.House)
            throw new Exception("House scene did not load");
        mission.Initialize();
        Time.timeScale = 0;
        var walk = mission.GetComponentInParent<DeskFreeWalk>();
        void Use(HouseCleaningKind kind)
        {
            mission.Step(mission.Targets.Single(t => t.Kind == kind), true, false, .1f);
        }
        void Aim(HouseCleaningKind kind, Vector3 feet)
        {
            walk.RestorePose(feet, 0, 0);
            var target = mission.Targets.Single(t => t.Kind == kind);
            var delta = target.transform.position - mission.transform.position;
            var rotation = Quaternion.LookRotation(delta).eulerAngles;
            walk.RestorePose(feet, rotation.y, Mathf.DeltaAngle(0, rotation.x));
            Physics.SyncTransforms();
            if (mission.FindTarget() != target) throw new Exception("Target not visible " + kind);
        }
        Use(HouseCleaningKind.Door);
        Aim(HouseCleaningKind.Mirror, new Vector3(-.98f, .15f, 4.77f));
        Use(HouseCleaningKind.Mirror);
        mission.AdvanceInspection(1.6f);
        yield return null;
        Frame("01-reflection");
        mission.FinishInspection();
        Use(HouseCleaningKind.CellarDoor);
        Use(HouseCleaningKind.CellarMail);
        Use(HouseCleaningKind.CellarKey);
        Use(HouseCleaningKind.CellarDoor);
        var floor = new Vector3(0, -3.9f, -.6f);
        Aim(HouseCleaningKind.MusicBox, floor);
        Use(HouseCleaningKind.MusicBox);
        yield return null;
        Frame("02-chain");
        mission.FinishInspection();
        Aim(HouseCleaningKind.Diary, new Vector3(-3.66f, .15f, -4.51f));
        yield return null;
        Frame("03-bedroom");
        Use(HouseCleaningKind.Diary);
        if (!mission.DiaryRead) throw new Exception("Diary missing");
        mission.FinishInspection();
        mission.AdvanceStory(2);
        Aim(HouseCleaningKind.MusicBox, floor);
        Use(HouseCleaningKind.MusicBox);
        yield return null;
        Frame("05-lock");
        if (mission.TryBoxCode("139") || !mission.TryBoxCode("311"))
            throw new Exception("Lock failed");
        mission.WindBox(true, 1.7f);
        yield return null;
        Frame("06-open");
        mission.WindBox(true, 2);
        if (!mission.BoxWound) throw new Exception("Winding failed");
        walk.RestorePose(floor, 10, 1);
        mission.AdvanceStory(2.9f);
        mission.AdvanceStory(.2f);
        yield return null;
        Frame("07-visitor");
        mission.AdvanceStory(2);
        Use(HouseCleaningKind.Broom);
        Use(HouseCleaningKind.Mop);
        walk.RestorePose(new Vector3(-6, .15f, -5), 180, 0);
        mission.PersistenceEnabled = false;
        void CleanFloor()
        {
            foreach (var item in mission.Targets.Where(t => !t.Collected &&
                         (t.Kind == HouseCleaningKind.Rubbish || t.Kind == HouseCleaningKind.Debris || t.Kind == HouseCleaningKind.Dust)).ToArray())
                mission.Step(item, true, true, 3);
        }
        CleanFloor();
        for (int i = 0; i < 8; i++) mission.Director.Advance(14);
        CleanFloor();
        mission.PersistenceEnabled = true;
        if (!mission.CanReturnTools || mission.CleanedCount != 42) throw new Exception("Cleanup failed");
        Use(HouseCleaningKind.ToolRack);
        mission.Director.Advance(8);
        Aim(HouseCleaningKind.Mirror, new Vector3(-.98f, .15f, 4.77f));
        Use(HouseCleaningKind.Mirror);
        mission.AdvanceInspection(3.7f);
        yield return null;
        Frame("08-behind");
        mission.AdvanceInspection(.68f);
        yield return null;
        Frame("09-impact");
        mission.AdvanceInspection(1.1f);
        yield return null;
        if (!mission.Ended || !EpisodeSave.Load(out var saved) || !saved.ended || !saved.boxWound ||
            !saved.mirrorSeen || saved.cleaned.Length != 42 || saved.events != 31)
            throw new Exception("Story ending or checkpoint failed");
        Time.timeScale = 1;
        if (mission != null)
            mission.PersistenceEnabled = false;
        EpisodeSave.NewGame();
        Application.logMessageReceived -= Count;
        if (errors == 0)
            Debug.Log("EPISODE_PLAYER_SMOKE_PASSED: intro, mirror, diary, box, 42 targets, 5 events, final encounter, checkpoint");
        else
            Debug.LogError("EPISODE_PLAYER_SMOKE_FAILED: " + errors + " runtime errors");
        Application.Quit(errors == 0 ? 0 : 1);
    }
}
