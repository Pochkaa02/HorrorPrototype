using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Снимает интерьеры через игровую камеру в отдельном процессе Unity.</summary>
[InitializeOnLoad]
public static class RoomsVisualCheck
{
    const string Pending = "CedarCreek.RoomsVisualCheck";
    const string Output = "../episode-previews";

    static RoomsVisualCheck()
    {
        if (Application.isBatchMode)
            EditorApplication.playModeStateChanged += OnPlayMode;
    }

    public static void Run()
    {
        if (!Application.isBatchMode)
            throw new System.InvalidOperationException("Use -batchmode -executeMethod RoomsVisualCheck.Run");
        EditorSceneManager.OpenScene("Assets/Scenes/CedarCreek.unity");
        SessionState.SetBool(Pending, true);
        EditorApplication.isPlaying = true;
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false))
            return;
        SessionState.SetBool(Pending, false);
        EditorApplication.delayCall += Capture;
    }

    static void Capture()
    {
        int exitCode = 1;
        var previousSave = EpisodeSave.DirectoryOverride;
        var previousTarget = RenderTexture.active;
        var target = RenderTexture.GetTemporary(1600, 1000, 24);
        var frame = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            Directory.CreateDirectory(Output);
            EpisodeSave.DirectoryOverride = Path.Combine(Path.GetTempPath(), "room-check-" + System.Guid.NewGuid());

            var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
            if (!mission.UsesSceneLayout) throw new System.Exception("Missing scene layout");
            mission.PersistenceEnabled = false;
            mission.Initialize(false);
            mission.enabled = false;
            var camera = mission.GetComponent<Camera>();
            camera.GetComponentInParent<DeskFreeWalk>().enabled = false;
            StoryInventory.CollectHouseKeys();
            mission.Step(mission.Targets.First(t => t.Kind == HouseCleaningKind.Door), true, false, .01f);
            mission.FrontDoor.Set(true, true);
            mission.UtilityDoor.Set(true, true);

            void View(string label, Vector3 position, Vector3 focus, float fov = 65)
            {
                camera.fieldOfView = fov;
                camera.transform.position = position;
                camera.transform.LookAt(focus);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                File.WriteAllBytes(Path.Combine(Output, "Rooms-" + label + ".png"), frame.EncodeToPNG());
                camera.targetTexture = null;
            }

            View("Door", new Vector3(1.725f, 1.62f, 3.34f), new Vector3(1.725f, 1.1f, 1.15f), 70);
            View("Collect", new Vector3(1.725f, 1.62f, 2.4f), new Vector3(1.725f, .85f, 1.25f), 70);
            var mop = mission.Targets.Single(t => t.Kind == HouseCleaningKind.Mop);
            var oldSpot = new Vector3(.9f, 1.68f, 2.4f);
            View("BehindDoor", oldSpot, mop.transform.position, 70);
            mission.UtilityDoor.Set(false, true);
            View("Linen", new Vector3(-.73f,-2.42f,-.12f), new Vector3(-2.84f,-2.92f,-.57f), 68);
            View("Herbarium", new Vector3(-1.64f,1.63f,.058f), new Vector3(-.2f,1.47f,1.43f), 69);
            View("Mechanism", new Vector3(-.32f,-3.199f,1.07f), new Vector3(0,-3.47f,.65f), 45);
            View("Pipes", new Vector3(1.67f,-2.53f,-.63f), new Vector3(-1.96f,-2.53f,-2.75f), 76);
            View("Arrival", new Vector3(-.96f, 1.62f, -4.03f), new Vector3(1.82f,1.33f,-3.38f), 78);
            View("Foyer", new Vector3(1.77f,1.63f,-3.59f), new Vector3(-1.3f,1.19f,-3.54f), 77);
            View("Oak", new Vector3(-1.4f,1.57f,2.77f), new Vector3(.26f,1.53f,4.22f), 73);
            View("Joists", new Vector3(-1.8f,-2.36f,-1.86f), new Vector3(.68f,-2.11f,2.64f), 75);
            View("Shelf", new Vector3(.34f,-2.34f,.13f), new Vector3(2.74f,-2.71f,.34f), 76);
            View("Machine", new Vector3(-4.4f,1.62f,-1.81f), new Vector3(-6.6f,1.25f,-.62f), 75);
            View("Tools", new Vector3(2.26f, 1.66f, 2.58f), new Vector3(.99f, 1.21f, 1.13f), 76);
            View("Rack", new Vector3(.54f, 1.59f, 1.84f), new Vector3(2.65f, 1.16f, 1.83f), 68);
            View("Bath", new Vector3(.24f, 1.65f, -.24f), new Vector3(2f, 1.17f, 0), 76);
            View("WC", new Vector3(-1f, 1.63f, 4.38f), new Vector3(-.9f, 1.14f, 5.75f), 78);
            View("Vanity", new Vector3(1.38f, 1.54f, -.69f), new Vector3(.75f, 1.36f, .61f), 76);
            View("GuestBasin", new Vector3(-1.78f, 1.53f, 5.56f), new Vector3(-.33f, 1.25f, 4.94f), 76);
            View("Tub", new Vector3(1.18f, 1.57f, -.58f), new Vector3(2.66f, 1.04f, .15f), 78);
            View("Gallery", new Vector3(1.07f, 1.64f, 4.49f), new Vector3(2.6f, 1.18f, 5.14f), 78);
            View("Descent", new Vector3(2.78f, 1.56f, 5.39f), new Vector3(.54f, -.41f, 5.41f), 74);
            View("Lower", new Vector3(.58f, -.61f, 5.48f), new Vector3(.55f, -2.23f, 3.21f), 73);
            View("North", new Vector3(-.91f, 1.61f, .55f), new Vector3(-.84f, 1.37f, 4.17f), 70);
            View("Cross", new Vector3(-1.49f, 1.61f, 3.42f), new Vector3(2f, 1.27f, 3.57f), 70);
            View("South", new Vector3(-1.13f, 1.61f, 2.43f), new Vector3(-1f, 1.31f, -3.71f), 68);
            View("SinkDoors", new Vector3(5.06f, 1.28f, .72f), new Vector3(6.26f, .68f, 1.28f), 61);
            View("Drawers", new Vector3(5.23f, 1.18f, .85f), new Vector3(5.57f, .76f, -.24f), 58);
            View("Kitchen", new Vector3(3.49f, 1.68f, 2.05f), new Vector3(5.91f, 1.14f, .15f), 73);
            View("Dining", new Vector3(3.61f, 1.61f, 3.37f), new Vector3(5.6f, 1.19f, 4.61f), 76);
            View("Entry", new Vector3(-1f, 1.65f, -1.45f), new Vector3(.16f, 1.21f, -4f), 80);
            View("Living", new Vector3(-3.01f, 1.65f, 1.08f), new Vector3(-4.94f, 1.22f, 3.86f), 74);
            View("Office", new Vector3(3.82f, 1.65f, -1.78f), new Vector3(5.35f, 1.28f, -4.5f), 75);
            View("Cellar", new Vector3(.51f, -2.3f, 2.29f), new Vector3(0, -3.11f, -.56f), 74);
            View("China", new Vector3(5.13f, 1.68f, 3.68f), new Vector3(6.86f, 1.54f, 3.34f), 59);
            View("Worktop", new Vector3(5.18f, 1.54f, 1.17f), new Vector3(5.76f, 1.28f, -.51f), 60);
            View("Approach", new Vector3(-1.18f, 1.68f, -.84f), new Vector3(-.97f, 1.21f, 2.34f), 65);
            View("Landing", new Vector3(1.41f, .23f, 5.45f), new Vector3(.29f, -.68f, 5.21f), 79);
            View("Box", new Vector3(.2f, -2.38f, 1.37f), new Vector3(0, -3.38f, 0), 68);
            View("Television", new Vector3(-5.38f, 1.55f, 3.21f), new Vector3(-2.46f, 1.15f, 2.44f), 70);
            View("Chair", new Vector3(-3.23f, 1.55f, 3.41f), new Vector3(-5.44f, 1.07f, 1.78f), 74);
            View("Sewing", new Vector3(-4.09f, 1.18f, 4.09f), new Vector3(-4.4f, .525f, 3.58f), 60);
            mission.FrontDoor.Set(false, true);
            View("Umbrella", new Vector3(-.79f, 1.55f, -3.53f), new Vector3(-1.68f, .78f, -4.07f), 65);
            View("Desk", new Vector3(5.29f, 1.56f, -4.12f), new Vector3(5.1f, .95f, -5.37f), 66);
            View("Ritual", new Vector3(-.52f, -2.54f, 1.94f), new Vector3(0, -3.55f, .65f), 72);
            View("Album", new Vector3(-5.3f,1.68f,1.71f), new Vector3(-5.84f,1.78f,.29f), 60);
            View("Pears", new Vector3(4.36f,1.65f,1.13f), new Vector3(3.10f,1.47f,1.14f), 72);
            View("Reservoir", new Vector3(5.32f,1.58f,4.62f), new Vector3(4.99f,1.6f,5.86f), 53);
            View("Rail", new Vector3(-.64f,1.43f,-2.91f), new Vector3(-1.79f,1.30f,-2.95f), 55);
            View("Paper", new Vector3(-1.56f,1.58f,.43f), new Vector3(-1.91f,1.56f,1.36f), 65);
            View("Boots", new Vector3(-.32f, 1.54f, -2.31f), new Vector3(-1.68f, 1.06f, -3.28f), 78);
            View("Tins", new Vector3(1.74f, 1.66f, 1.81f), new Vector3(2.61f, 1.44f, 1.85f), 53);
            View("Journal", new Vector3(-4.62f, 1.12f, 3.92f), new Vector3(-4.51f, .56f, 3.55f), 51);
            View("GuestWall", new Vector3(-.7f, 1.57f, 4.64f), new Vector3(-1.62f, 1.01f, 5.45f), 70);
            View("Paint", new Vector3(.85f, 1.54f, 2.33f), new Vector3(1.9f, 1.04f, 1.13f), 72);
            View("Console", new Vector3(.88f, 1.53f, -3.69f), new Vector3(2.55f, 1.11f, -3.29f), 70);
            View("Longcase", new Vector3(-.32f, 1.56f, 2.08f), new Vector3(-1.67f, 1.26f, 2.97f), 79);
            View("Dial", new Vector3(-.58f, 1.72f, 3.24f), new Vector3(-1.59f, 1.78f, 2.97f), 54);
            View("Washstand", new Vector3(.87f, 1.52f, -.06f), new Vector3(.8f, .85f, .56f), 56);
            View("Porcelain", new Vector3(-.96f, 1.46f, 4.99f), new Vector3(-.28f, .81f, 4.99f), 50);
            View("Brackets", new Vector3(1.5f, 1.46f, 1.92f), new Vector3(1.465f, 1.27f, 1.02f), 48);
            View("Bottom", new Vector3(1.5f, 1.22f, 2.01f), new Vector3(1.465f, .26f, 1.30f), 48);
            mission.Director.Initialize(mission, savedEvents: 8);
            View("AfterChair", new Vector3(-1.18f, 1.68f, -.84f), new Vector3(-.97f, 1.21f, 2.34f), 65);
            mission.Director.StartEnding();
            mission.FrontDoor.Set(false, true);
            void DoorView(string name) => View(name, new Vector3(-1f, 1.65f, -1.45f), new Vector3(.16f, 1.21f, -4f), 80);
            DoorView("Quiet");
            mission.Director.Advance(4.85f);
            DoorView("Presence");
            exitCode = 0;
        }
        catch (System.Exception error)
        {
            Debug.LogException(error);
        }
        finally
        {
            EpisodeSave.DirectoryOverride = previousSave;
            RenderTexture.active = previousTarget;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(frame);
            EditorApplication.Exit(exitCode);
        }
    }
}
