using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;
using System.Linq;
using System.IO;
using System.Collections.Generic;

public sealed class EpisodeFlowTests
{
    private readonly HashSet<int> originalRootIds = new HashSet<int>();
    private string previousDirectory;
    private string testDirectory;
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        originalRootIds.Clear();
        previousDirectory = EpisodeSave.DirectoryOverride;
        testDirectory = Path.Combine(Path.GetTempPath(), "mother-house-flow-" + System.Guid.NewGuid());
        foreach (var item in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (item.parent == null)
                originalRootIds.Add(item.gameObject.GetInstanceID());
        EpisodeSave.DirectoryOverride = testDirectory;
        StoryInventory.ResetForNewGame();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (var mission in Object.FindObjectsByType<HouseCleaningMission>(FindObjectsSortMode.None))
            mission.PersistenceEnabled = false;
        foreach (var item in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (item.parent == null && !originalRootIds.Contains(item.gameObject.GetInstanceID()))
                Object.Destroy(item.gameObject);
        StoryInventory.ResetForNewGame();
        yield return null;
        if (Directory.Exists(testDirectory))
            Directory.Delete(testDirectory, true);
        EpisodeSave.DirectoryOverride = previousDirectory;
    }

    private static void Check(bool condition, string message)
    {
        Assert.That(condition, Is.True, message);
    }

    static void CheckCorridorBlackout()
    {
        var house = Object.FindFirstObjectByType<HouseArchitecture>();
        Assert.That(house.CorridorLamp.enabled, Is.False);
        Assert.That(GameObject.Find("Hall plaster bounce").GetComponent<Light>().enabled, Is.False);
        var living = house.GetComponentsInChildren<Light>().Single(lamp =>
            lamp.name == "Warm interior light" && lamp.transform.localPosition.x == -4.5f &&
            lamp.transform.localPosition.z == 3);
        Assert.That(living.enabled, Is.True);
    }

    static bool Dirt(HouseCleaningTarget t) => t.Kind == HouseCleaningKind.Rubbish || t.Kind == HouseCleaningKind.Debris || t.Kind == HouseCleaningKind.Dust;
    static List<Vector3> CheckReachable(HouseCleaningMission mission, CharacterController player)
    {
        Physics.SyncTransforms();
        const float step = .05f;
        const int size = 345;
        var visited = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        Vector2Int Grid(Vector3 p) => new Vector2Int(Mathf.RoundToInt((p.x + 8.6f) / step), Mathf.RoundToInt((p.z + 8.6f) / step));
        Vector3 World(Vector2Int g) => new Vector3(-8.6f + g.x * step, .15f, -8.6f + g.y * step);
        bool Free(Vector2Int g)
        {
            if (g.x < 0 || g.y < 0 || g.x >= size || g.y >= size)
                return false;
            var p = World(g);
            return !Physics.OverlapCapsule(p + Vector3.up * .32f, p + Vector3.up * 1.4f, player.radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c => c != player);
        }

        var start = Grid(HouseBlockout.EntrySpawn);
        queue.Enqueue(start);
        visited.Add(start);
        var directions = new[]{Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right};
        while (queue.Count > 0)
        {
            var g = queue.Dequeue();
            foreach (var d in directions)
            {
                var next = g + d;
                if (!visited.Contains(next) && Free(next))
                {
                    visited.Add(next);
                    queue.Enqueue(next);
                }
            }
        }

        CollectionAssert.Contains(visited, Grid(new Vector3(-4.6f, 0, -3.2f)), "Passage at the foot of the bed");
        CollectionAssert.Contains(visited, Grid(new Vector3(-3.6f, 0, -4.4f)), "Passage between bed and dresser");
        var failures = new List<string>();
        foreach (var t in mission.Targets.Where(t => Dirt(t) || t.Kind == HouseCleaningKind.Broom || t.Kind == HouseCleaningKind.Mop))
        {
            var g = Grid(t.transform.position);
            bool reachable = visited.Contains(g);
            // Standing within 80 cm is sufficient to clean or pick up a wall-side item.
            if (!reachable)
                reachable = visited.Any(v => (v - g).sqrMagnitude * step * step <= .8f * .8f);
            if (!reachable)
            {
                var p = t.transform.position;
                var obstacles = Physics.OverlapCapsule(p + Vector3.up * .32f, p + Vector3.up * 1.4f, player.radius);
                failures.Add(t.Id + " at " + p + ": " + string.Join(", ", obstacles.Select(c => c.transform.parent != null ? c.transform.parent.name : c.name)));
            }
        }

        Check(failures.Count == 0, "Unreachable targets: " + string.Join("; ", failures));
        Debug.Log("EPISODE_NAVIGATION_PASSED: capsule routes from entrance to all rooms and tools");
        return visited.Select(World).ToList();
    }

    [UnityTest]
    public IEnumerator Intro_SkipUnlocksDeskAndComputerStartsOnlyOnce()
    {
        Assert.That(Application.productName, Is.EqualTo("Mother House"));
        Assert.That(Application.CanStreamedLevelBeLoaded("Prologue"), Is.True);
        Assert.That(Application.CanStreamedLevelBeLoaded(HouseTravel.House), Is.True);
        SceneManager.LoadScene("Prologue");
        yield return null;
        yield return null;
        var shot = Object.FindFirstObjectByType<IntroShot>();
        Assert.That(shot, Is.Not.Null);
        Assert.That(Object.FindFirstObjectByType<IntroSubtitles>(), Is.Not.Null);
        Assert.That(Object.FindFirstObjectByType<PhoneNotifications>(), Is.Not.Null);
        shot.Skip();
        yield return null;
        Assert.That(shot.Progress, Is.EqualTo(1));
        Assert.That(Object.FindFirstObjectByType<DeskInteraction>(), Is.Not.Null);
        var computer = Object.FindFirstObjectByType<DeskComputer>();
        Assert.That(computer.PoweredOn, Is.False);
        computer.PowerOn();
        computer.PowerOn();
        Assert.That(computer.PoweredOn, Is.True);
        var drawer = Object.FindFirstObjectByType<DeskDrawer>();
        Assert.That(drawer.IsOpen, Is.False);
        drawer.Toggle();
        Assert.That(drawer.IsMoving, Is.True);
        float timeout = Time.realtimeSinceStartup + 3;
        while (drawer.IsMoving && Time.realtimeSinceStartup < timeout) yield return null;
        Assert.That(drawer.IsOpen, Is.True);
        drawer.Toggle();
        while (drawer.IsMoving && Time.realtimeSinceStartup < timeout) yield return null;
        Assert.That(drawer.IsOpen, Is.False);
    }

    [UnityTest]
    public IEnumerator ClockBehindGuestDoorAndLivingWall()
    {
        DeskFreeWalk.Begin(new GameObject("Listening camera").AddComponent<Camera>());
        var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        mission.PersistenceEnabled = false;
        mission.Initialize(false);
        StoryInventory.CollectHouseKeys();
        mission.Step(mission.Targets.Single(t => t.Id == "front-door"), true, false, .01f);
        var walk = mission.GetComponentInParent<DeskFreeWalk>();
        var clock = GameObject.Find("Escapement").GetComponent<AudioSource>();
        var filter = clock.GetComponent<AudioLowPassFilter>();
        var door = mission.Targets.Single(t => t.Kind == HouseCleaningKind.UtilityDoor &&
            Vector3.Distance(t.transform.position, new Vector3(-1,1,4.2f)) < .45f);
        float direct = clock.volume;
        walk.RestorePose(new Vector3(-.85f,.14f,4.85f),0,0);
        yield return new WaitForSeconds(.9f);
        Debug.Log($"Closed guest door {clock.volume} / {filter.cutoffFrequency}");
        Assert.Less(clock.volume, direct * .5f);
        Assert.Less(filter.cutoffFrequency, 1500);
        Vector3 beforeOpening = walk.transform.position;
        mission.Step(door, true, false, .01f);
        Assert.IsTrue(door.GetComponent<Collider>().isTrigger);
        yield return new WaitForSeconds(1f);
        Assert.Less(Vector3.Distance(beforeOpening, walk.transform.position), .05f);
        var leaf = door.RelatedGeometry.GetComponentsInChildren<Transform>()
            .Single(t => t.name == "Door hinge").GetComponent<BoxCollider>();
        var cabinet = GameObject.Find("Longcase clock").GetComponent<BoxCollider>();
        Assert.Greater(leaf.bounds.min.z - cabinet.bounds.max.z, .04f);
        float deadline = Time.realtimeSinceStartup + 5f;
        while (filter.cutoffFrequency < 21900 && Time.realtimeSinceStartup < deadline)
            yield return null;
        Debug.Log($"Open guest door {clock.volume} / {filter.cutoffFrequency}");
        Assert.AreEqual(direct, clock.volume, .002f);
        Assert.Greater(filter.cutoffFrequency, 21000);
        walk.RestorePose(new Vector3(-3.24f,.14f,3.1f),0,0);
        yield return new WaitForSeconds(.9f);
        Debug.Log($"Living wall {clock.volume} / {filter.cutoffFrequency}");
        Assert.Less(clock.volume, direct * .5f);
        Assert.Less(filter.cutoffFrequency, 1500);
    }

    [UnityTest]
    public IEnumerator HouseholdFinishesAndCleaningClearance()
    {
        DeskFreeWalk.Begin(new GameObject("Room check camera").AddComponent<Camera>());
        var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        mission.PersistenceEnabled = false;
        mission.Initialize(false);
        yield return null;
        Physics.SyncTransforms();
        Assert.IsNotNull(mission.GetComponent<HouseContactShadows>());
        var restored = GameObject.Find("Mother House Restoration");
        Assert.IsNotNull(restored);
        Assert.IsEmpty(restored.GetComponentsInChildren<Collider>());
        Assert.IsEmpty(restored.GetComponentsInChildren<Light>());
        // Проверяем расстояние до стены, включая возможный зазор под рамкой.
        var pictures = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        var west = pictures.Where(r => r.name.StartsWith("Creek print ")).ToArray();
        var east = pictures.Where(r => r.name.StartsWith("Pressed ferns ")).ToArray();
        Assert.AreEqual(3, west.Count(r => r.sharedMaterial.name.StartsWith("Home_Plate") && r.sharedMaterial.mainTexture != null));
        Assert.AreEqual(2, east.Count(r => r.sharedMaterial.name.StartsWith("Home_Plate") && r.sharedMaterial.mainTexture != null));
        Assert.That(west.Max(r => r.bounds.max.x) + 1.91f, Is.EqualTo(.015f).Within(.002f));
        Assert.That(-.09f - east.Min(r => r.bounds.min.x), Is.EqualTo(.015f).Within(.002f));
        var family = pictures.Where(r => r.name.StartsWith("Photos ")).ToArray();
        Assert.That(family.Max(r => r.bounds.max.z) - .29f, Is.EqualTo(.015f).Within(.002f));
        foreach (string print in new[] { "Small picture over West kitchen wall", "Old kitchen picture" })
        {
            var bounds = GameObject.Find(print).GetComponent<MeshRenderer>().bounds;
            Assert.That(bounds.min.x, Is.EqualTo(3.09f).Within(.002f));
            Assert.That(bounds.size.x, Is.EqualTo(.015f).Within(.002f));
        }
        var diningPrint = GameObject.Find("Faded picture by the dining windows").GetComponent<MeshRenderer>().bounds;
        Assert.That(diningPrint.max.z, Is.EqualTo(5.86f).Within(.002f));
        Assert.That(diningPrint.size.z, Is.EqualTo(.015f).Within(.002f));
        var joist = restored.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "Cellar timber beam");
        Assert.That(joist.bounds.min.y, Is.GreaterThan(-1.50f));
        Assert.That(joist.bounds.max.y, Is.LessThan(-1.18f));
        var rain = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
            .Where(source => source.name == "RainOnPane").ToArray();
        Assert.That(rain.Length, Is.EqualTo(4));
        Assert.That(rain.All(source => source.loop && source.clip != null && source.spatialBlend == 1), Is.True);
        var movement = GameObject.Find("Clock pendulum pivot").transform;
        Assert.That(movement.childCount, Is.GreaterThan(0));
        var ticking = GameObject.Find("Escapement").GetComponent<AudioSource>();
        Assert.That(ticking.clip.length, Is.EqualTo(1.6844f).Within(.002f));
        var hands = GameObject.Find("Minute hand pivot").transform;
        Assert.That(hands.childCount, Is.GreaterThan(0));
        var playing = rain.Where(source => source.isPlaying).ToArray();
        var pose = movement.rotation;
        var minute = hands.rotation;
        mission.SetPaused(true);
        yield return null;
        Assert.That(rain.Any(source => source.isPlaying), Is.False);
        Assert.That(ticking.isPlaying, Is.False);
        Assert.That(movement.rotation, Is.EqualTo(pose));
        Assert.That(hands.rotation, Is.EqualTo(minute));
        mission.SetPaused(false);
        yield return null;
        Assert.That(playing.All(source => source.isPlaying), Is.True);

        foreach (var name in new[] { "Bath", "Guest", "Pantry", "Gallery", "Hearth", "Keepsakes", "Restoration" })
        {
            var room = GameObject.Find("Mother House " + name);
            Assert.That(room, Is.Not.Null, name);
            var pieces = room.GetComponentsInChildren<MeshRenderer>();
            Assert.That(pieces, Is.Not.Empty, name);
            foreach (var piece in pieces)
            {
                Assert.That(piece.sharedMaterial, Is.Not.Null, piece.name);
                Assert.That(piece.sharedMaterial.shader.isSupported, Is.True, piece.name);
            }

            if (name == "Bath" || name == "Guest")
            {
                var linen = pieces.Single(r => r.name == "Linen shroud cotton");
                var mirror = pieces.Single(r => r.name.StartsWith("Veiled cabinet oven"));
                Assert.That(linen.bounds.min.y, Is.LessThan(mirror.bounds.min.y), name);
                Assert.That(linen.bounds.max.y, Is.GreaterThan(mirror.bounds.max.y), name);
            }

            foreach (var body in room.GetComponentsInChildren<BoxCollider>())
                foreach (var dirt in mission.Targets.Where(Dirt))
                {
                    var point = dirt.transform.position;
                    point.y = body.bounds.center.y;
                    Assert.That(Vector3.Distance(body.ClosestPoint(point), point), Is.GreaterThan(.09f),
                        dirt.Id + " blocked by " + body.name);
                }
        }
    }

    [UnityTest]
    public IEnumerator VisitCellarAndExamineTheClosedBox()
    {
        EpisodeSave.DirectoryOverride = testDirectory;
        StoryInventory.CollectHouseKeys();
        HouseTravel.Enter(false);
        yield return null;
        yield return null;
        Assert.AreEqual(1, Object.FindObjectsByType<HouseCleaningMission>(FindObjectsSortMode.None).Length);
        Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
        Assert.IsTrue(Object.FindFirstObjectByType<HouseCleaningMission>().UsesSceneLayout);
        var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        mission.Initialize(false);
        StoryInventory.CollectHouseKeys();
        mission.Step(mission.Targets.Single(t => t.Id == "front-door"), true, false, .01f);
        var camera = mission.GetComponent<Camera>();
        var walk = camera.GetComponentInParent<DeskFreeWalk>();
        var passage = mission.Targets.Single(t => t.Kind == HouseCleaningKind.CellarDoor);
        var mail = mission.Targets.Single(t => t.Kind == HouseCleaningKind.CellarMail);
        var key = mission.Targets.Single(t => t.Kind == HouseCleaningKind.CellarKey);
        var dining = GameObject.Find("Dining furniture").transform;
        var table = dining.Find("Dining table");
        float tabletop = table.GetComponent<BoxCollider>().bounds.max.y;
        Assert.AreEqual(4, dining.Cast<Transform>().Count(item => item.name.StartsWith("Dining chair ")));
        Assert.That(table.Find("Ceramic bowl on dining table").GetComponentsInChildren<Renderer>()
            .Min(renderer => renderer.bounds.min.y), Is.EqualTo(tabletop).Within(.002f));
        var saucer = GameObject.Find("Key saucer").GetComponentInChildren<MeshRenderer>();
        var letters = GameObject.Find("Unopened letters").GetComponentsInChildren<MeshRenderer>();
        Assert.AreEqual(9, letters.Length);
        Assert.IsNotNull(saucer.sharedMaterial.mainTexture);
        Assert.IsNotNull(key.GetComponentInChildren<MeshRenderer>(true).sharedMaterial.mainTexture);
        Assert.That(saucer.bounds.min.y, Is.EqualTo(tabletop).Within(.002f));
        Assert.That(letters.Min(renderer => renderer.bounds.min.y), Is.EqualTo(saucer.bounds.max.y).Within(.002f));
        var buffet = dining.Find("Low dining sideboard");
        var familyPhoto = buffet.GetComponentsInChildren<MeshRenderer>()
            .Single(renderer => renderer.name == "Family print of Martha and Evan");
        Assert.IsNotNull(familyPhoto.sharedMaterial.mainTexture);
        Assert.That(familyPhoto.bounds.min.y, Is.GreaterThan(buffet.GetComponent<BoxCollider>().bounds.max.y));
        Assert.IsFalse(passage.GetComponent<Collider>().isTrigger);
        mission.Step(passage,true,false,.01f);
        Assert.IsFalse(passage.GetComponent<Collider>().isTrigger);
        Assert.IsFalse(key.gameObject.activeSelf);
        walk.RestorePose(new Vector3(4.07f,.15f,4.30f),0,0);
        camera.transform.LookAt(mail.transform);
        Physics.SyncTransforms();
        Assert.AreSame(mail,mission.FindTarget());
        mission.Step(mail,true,false,.01f);
        Assert.IsTrue(key.gameObject.activeSelf);
        Assert.That(letters.Min(renderer => renderer.bounds.min.y), Is.EqualTo(tabletop).Within(.002f));
        Assert.That(key.GetComponentInChildren<MeshRenderer>().bounds.max.y, Is.LessThan(saucer.bounds.max.y));
        camera.transform.LookAt(key.transform);
        Assert.AreSame(key,mission.FindTarget());
        mission.Step(key,true,false,.01f);
        mission.Step(passage,true,false,.01f);
        Assert.IsTrue(passage.GetComponent<Collider>().isTrigger);
        yield return new WaitForSeconds(1.1f);
        var controller = walk.GetComponent<CharacterController>();
        void WalkTo(float x,float z)
        {
            Vector3 goal = new Vector3(x,0,z);
            float verticalSpeed = -2;
            for(int i=0;i<400;i++)
            {
                Vector3 delta=goal-controller.transform.position;
                delta.y=0;
                verticalSpeed = controller.isGrounded ? -2 : verticalSpeed + Physics.gravity.y * .016f;
                controller.Move(Vector3.ClampMagnitude(delta,.025f) + Vector3.up * (verticalSpeed * .016f));
                if(delta.magnitude<.03f && controller.isGrounded) break;
            }
            Assert.That(Vector2.Distance(new Vector2(controller.transform.position.x,controller.transform.position.z),new Vector2(x,z)),Is.LessThan(.12f),"Could not walk to "+goal+" from "+controller.transform.position);
        }
        walk.RestorePose(new Vector3(4.00f, .15f, 3.63f), 0, 0);
        WalkTo(4.00f, 5.47f);
        WalkTo(4.00f, 3.63f);
        WalkTo(6.50f, 3.63f);
        WalkTo(6.50f, 5.47f);
        walk.RestorePose(new Vector3(1.15f,.15f,3.75f),0,0);
        WalkTo(1.15f,4.58f);
        WalkTo(2.64f,4.58f);
        WalkTo(2.64f,5.52f);
        WalkTo(.57f,5.52f);
        WalkTo(.57f,2.35f);
        Assert.That(controller.transform.position.y,Is.LessThan(-3.65f));
        WalkTo(.57f,5.52f);
        WalkTo(2.64f,5.52f);
        WalkTo(2.64f,4.58f);
        WalkTo(1.15f,4.58f);
        WalkTo(1.15f,3.75f);
        Assert.That(controller.transform.position.y,Is.GreaterThan(-.1f));
        var box = mission.Targets.Single(t => t.Id == "music-box");
        var model = box.transform.Find("Closed walnut music box");
        Assert.IsNotNull(model);
        var display = box.RelatedGeometry;
        var shell = display.parent.Find("Weathered cellar shell");
        var floorMaterial = shell.Find("Scuffed plank floor").GetComponent<Renderer>().sharedMaterial;
        Assert.IsNotNull(floorMaterial.mainTexture);
        Assert.AreSame(floorMaterial, shell.Find("Scuffed plank ceiling").GetComponent<Renderer>().sharedMaterial);
        var chandelier = display.parent.Find("Broken cellar chandelier");
        Assert.That(chandelier.localPosition.x, Is.EqualTo(0).Within(.001f));
        Assert.That(chandelier.localPosition.z, Is.EqualTo(0).Within(.001f));
        Assert.IsEmpty(display.parent.GetComponentsInChildren<Light>(true));
        Assert.IsFalse(chandelier.GetComponentsInChildren<MeshRenderer>()
            .Any(renderer => renderer.sharedMaterial.IsKeywordEnabled("_EMISSION")));
        var stairs = GameObject.Find("Basement staircase");
        Assert.AreEqual(3, stairs.GetComponentsInChildren<MeshRenderer>()
            .Count(renderer => renderer.sharedMaterial.name == "Torn cellar cobweb silk"));
        var seat = display.GetComponentsInChildren<Transform>().Single(t => t.name == "Box seat");
        var stool = display.GetComponent<BoxCollider>();
        Assert.IsFalse(stool.isTrigger);
        Assert.That(seat.position.y, Is.EqualTo(stool.bounds.max.y).Within(.002f));
        Assert.That(model.GetComponentsInChildren<MeshRenderer>().Min(r => r.bounds.min.y),
            Is.EqualTo(seat.position.y).Within(.008f), "The box should rest on the seat");
        var salt = display.GetComponentsInChildren<Transform>().Single(t => t.name == "Scattered salt circle");
        Assert.AreEqual(3, salt.GetComponentsInChildren<MeshRenderer>().Length);
        Assert.IsEmpty(salt.GetComponentsInChildren<Collider>());
        var piles = display.parent.Find("Scattered salt piles");
        Assert.AreEqual(5, piles.childCount);
        Assert.AreEqual(2, piles.Cast<Transform>().Count(pile => pile.name.StartsWith("Compact salt mound ")));
        Assert.IsEmpty(piles.GetComponentsInChildren<Collider>());
        foreach (Transform pile in piles)
            Assert.That(pile.GetComponentsInChildren<MeshRenderer>().Min(renderer => renderer.bounds.min.y),
                Is.EqualTo(display.position.y).Within(.005f));
        var tin = display.parent.Find("Overturned salt tin");
        Assert.IsTrue(tin.GetComponentsInChildren<Transform>().Any(t => t.name == "Detached pressed-steel lid"));
        Assert.IsEmpty(tin.GetComponentsInChildren<Collider>());
        var shelf = display.parent.Find("Low cellar supply shelf");
        Assert.IsFalse(shelf.GetComponent<BoxCollider>().isTrigger);
        Assert.IsTrue(shelf.GetComponentsInChildren<Transform>().Any(t => t.name == "Spent candle stuck to shelf"));
        var coveredMirror = display.parent.Find("Covered cellar mirror");
        var mirrorParts = coveredMirror.GetComponentsInChildren<MeshRenderer>();
        Assert.AreEqual(shelf.localPosition.z, coveredMirror.localPosition.z);
        Assert.That(mirrorParts.Min(part => part.bounds.min.y),
            Is.GreaterThan(shelf.GetComponentsInChildren<MeshRenderer>().Max(part => part.bounds.max.y)));
        Assert.IsTrue(mirrorParts.Any(part => part.name == "Mirror glass beneath linen"));
        Assert.IsNotNull(mirrorParts.Single(part => part.name == "Pinned linen curtain").sharedMaterial.mainTexture);
        Assert.IsNotNull(display.parent.Find("Stool drag scratches").GetComponent<Renderer>().sharedMaterial.mainTexture);
        var candles = display.parent.Find("Spent candles");
        Assert.AreEqual(15, candles.childCount);
        Assert.AreEqual(9, candles.Cast<Transform>().Count(candle =>
            Vector3.Distance(candle.position, display.position) > 1.5f));
        Assert.IsEmpty(candles.GetComponentsInChildren<Light>());
        foreach (Transform candle in candles)
            Assert.That(candle.GetComponentsInChildren<MeshRenderer>().Min(r => r.bounds.min.y),
                Is.EqualTo(display.position.y).Within(.005f));
        var parts = model.GetComponentsInChildren<Transform>();
        var lid = parts.Single(t => t.name == "Lid hinge pivot");
        Assert.That(lid.GetComponentsInChildren<MeshRenderer>().Max(r => r.bounds.max.y),
            Is.LessThan(box.transform.position.y + .06f), "The lid must remain closed in the game");
        Assert.IsTrue(parts.Any(t => t.name == "Music mechanism"));
        Assert.IsTrue(parts.Any(t => t.name == "Detachable silver chain"));
        Assert.AreEqual(3, parts.Count(t => t.name.StartsWith("Number wheel")));

        walk.RestorePose(new Vector3(0,-3.9f,-.6f),0,0);
        camera.transform.LookAt(box.transform);
        Assert.AreSame(box,mission.FindTarget());
        mission.Step(box,true,false,.01f);
        Assert.IsTrue(mission.ReadingNote);
        Assert.IsTrue(EpisodeSave.Load(out var checkpoint));
        Assert.IsTrue(checkpoint.boxExamined);
        Assert.IsTrue(checkpoint.cellarMailMoved && checkpoint.cellarKeyTaken && checkpoint.cellarUnlocked);
        yield return null;
    }

    [UnityTest]
    public IEnumerator StoryTargets_AimUnlockCancelWindAndRestore()
    {
        StoryInventory.CollectHouseKeys();
        HouseTravel.Enter(false);
        yield return null;
        yield return null;
        var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        HouseCleaningTarget Target(HouseCleaningKind kind) => mission.Targets.Single(t => t.Kind == kind);
        void Use(HouseCleaningKind kind) => mission.Step(Target(kind), true, false, .01f);
        var walk = mission.GetComponentInParent<DeskFreeWalk>();
        void Aim(HouseCleaningKind kind, Vector3 feet)
        {
            var item = Target(kind);
            walk.RestorePose(feet, 0, 0);
            mission.transform.LookAt(item.transform);
            Physics.SyncTransforms();
            Assert.AreSame(item, mission.FindTarget(), "Aim at " + item.Id + " " + item.transform.position);
        }

        Use(HouseCleaningKind.Door);
        Assert.AreEqual(HouseCleaningKind.Mirror, mission.GuidanceTarget().Kind);
        Aim(HouseCleaningKind.Mirror, new Vector3(-.98f, .15f, 4.77f));
        var initial = mission.transform.localPosition;
        Use(HouseCleaningKind.Mirror);
        mission.AdvanceInspection(1.15f);
        Assert.IsTrue(mission.InputBlocked);
        mission.FinishInspection();
        Assert.AreEqual(initial, mission.transform.localPosition);
        Assert.IsTrue(mission.MirrorSeen);
        Use(HouseCleaningKind.CellarDoor);
        Assert.AreSame(Target(HouseCleaningKind.CellarMail), mission.GuidanceTarget());
        Use(HouseCleaningKind.CellarMail);
        Assert.AreSame(Target(HouseCleaningKind.CellarKey), mission.GuidanceTarget());
        Use(HouseCleaningKind.CellarKey);
        Use(HouseCleaningKind.CellarDoor);
        Aim(HouseCleaningKind.Diary, new Vector3(-3.66f, .15f, -4.51f));
        Use(HouseCleaningKind.Diary);
        Assert.IsTrue(mission.DiaryRead);
        mission.FinishInspection();
        Aim(HouseCleaningKind.MusicBox, new Vector3(0, -3.9f, -.6f));
        float pitch = Mathf.DeltaAngle(0, mission.transform.localEulerAngles.x);
        Use(HouseCleaningKind.MusicBox);
        Assert.IsFalse(mission.TryBoxCode(null));
        Assert.IsFalse(mission.TryBoxCode("31x"));
        Assert.IsFalse(mission.TryBoxCode("113"));
        mission.WindBox(true, 8);
        Assert.IsFalse(mission.BoxUnlocked || mission.BoxWound);
        Assert.IsTrue(mission.TryBoxCode("311"));
        Assert.IsTrue(EpisodeSave.Load(out var saved));
        Assert.AreEqual(pitch, saved.pitch, .01f);
        mission.WindBox(true, 1.75f);
        mission.WindBox(false, .8f);
        Assert.IsFalse(mission.BoxWound);
        mission.FinishInspection();
        mission.PersistenceEnabled = false;
        HouseTravel.Enter(true);
        yield return null;
        yield return null;
        mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        Assert.IsTrue(mission.DiaryRead && mission.BoxUnlocked && mission.MirrorSeen && !mission.BoxWound);
        Assert.AreSame(Target(HouseCleaningKind.MusicBox), mission.GuidanceTarget());
        Use(HouseCleaningKind.MusicBox);
        mission.WindBox(true, 2.2f);
        Assert.IsTrue(mission.BoxWound && !mission.ReadingNote);
        Assert.IsTrue(EpisodeSave.Load(out saved) && saved.boxWound);
        Assert.AreEqual(HouseCleaningKind.Broom, mission.GuidanceTarget().Kind);
        Use(HouseCleaningKind.MusicBox);
        Assert.IsFalse(mission.ReadingNote, "Cannot wind twice");
    }

    [UnityTest]
    public IEnumerator PreviousVersionEnding_StillAllowsNewStoryWithoutRepeatingTheCleanup()
    {
        var ids = new List<string>();
        foreach (var prefix in new[] {"paper-", "dust-", "debris-"})
            for (int i = 0; i < 13; i++) ids.Add(prefix + i);
        ids.AddRange(new[] {"trace-0", "trace-1", "trace-2"});
        var previous = new EpisodeCheckpoint
        {
            unlocked = true, broom = true, mop = true, toolsReturned = true, ended = true,
            events = 31, cleaned = ids.ToArray(), playerPosition = new Vector3(-.9f, .15f, -3.8f),
            endingSeconds = 10.1f
        };
        Assert.IsTrue(EpisodeSave.Write(previous));
        StoryInventory.CollectHouseKeys();
        HouseTravel.Enter(true);
        yield return null;
        yield return null;
        var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        Assert.IsTrue(mission.ToolsReturned && mission.CleaningComplete && !mission.Ended);
        Assert.AreEqual(42, mission.CleanedCount);
        Assert.IsTrue(mission.Director.IntruderInside);
        void Use(HouseCleaningKind kind) => mission.Step(mission.Targets.Single(t => t.Kind == kind), true, false, .01f);
        Use(HouseCleaningKind.Mirror);
        Assert.IsFalse(mission.InFinalMirror);
        mission.AdvanceInspection(1);
        mission.FinishInspection();
        Use(HouseCleaningKind.CellarMail);
        Use(HouseCleaningKind.CellarKey);
        Use(HouseCleaningKind.CellarDoor);
        Use(HouseCleaningKind.Diary);
        mission.FinishInspection();
        Use(HouseCleaningKind.MusicBox);
        Assert.IsTrue(mission.TryBoxCode("311"));
        mission.WindBox(true, 4);
        Use(HouseCleaningKind.Mirror);
        Assert.IsTrue(mission.InFinalMirror);
        mission.AdvanceInspection(5.3f);
        Assert.IsTrue(mission.Ended);
    }

    [UnityTest]
    public IEnumerator KitchenCorner_ContinuesCounterWithoutTouchingStove()
    {
        var intro = new GameObject("Intro camera").AddComponent<Camera>();
        DeskFreeWalk.Begin(intro);
        var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        Assert.That(mission, Is.Not.Null);
        mission.PersistenceEnabled = false;
        mission.Initialize(false);
        yield return null;

        CheckKitchenCorner();
    }

    [UnityTest]
    public IEnumerator MotherHouse_BedroomAndKitchenAreAccessible()
    {
        StoryInventory.CollectHouseKeys();
        HouseTravel.Enter(false);
        yield return null;
        yield return null;
        var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        Assert.IsTrue(mission.UsesSceneLayout);
        mission.PersistenceEnabled = false;
        var bedroom = GameObject.Find("Rooms/MotherBedroom/Martha bedroom");
        Assert.IsNotNull(bedroom);
        Assert.AreEqual(21, bedroom.GetComponentsInChildren<MeshRenderer>().Length);
        Assert.AreEqual(6, bedroom.GetComponentsInChildren<BoxCollider>().Length);
        Assert.AreEqual(3, bedroom.GetComponentsInChildren<Light>().Length);
        Assert.AreEqual(1, Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Count(t => t.name == "Martha bedroom"));
        CheckKitchenCorner();
        mission.Step(mission.Targets.Single(t => t.Id == "front-door"), true, false, .01f);
        Assert.IsTrue(mission.DoorUnlocked);
        Assert.IsTrue(mission.UtilityDoor.Open);
        foreach (var door in mission.Targets.Where(t => t.Kind == HouseCleaningKind.UtilityDoor && t.Id != "utility-door"))
            mission.Step(door, true, false, .01f);
        yield return new WaitForSeconds(1f);
        var player = mission.GetComponentInParent<CharacterController>();
        CheckReachable(mission, player);
        var walk = player.GetComponent<DeskFreeWalk>();
        walk.RestorePose(new Vector3(-3.85f, .15f, -4.5f), 0, 0);
        for (int i = 0; i < 22; i++)
            player.Move(Vector3.forward * .05f);
        for (int i = 0; i < 20; i++)
            player.Move(Vector3.left * .05f);
        Assert.That(player.transform.position.z, Is.EqualTo(-3.4f).Within(.08f));
        Assert.That(player.transform.position.x, Is.EqualTo(-4.85f).Within(.08f));
    }

    static void CheckKitchenCorner()
    {
        var kitchen = GameObject.Find("Kitchen and dining additions").transform;
        var original = Resources.Load<GameObject>("KitchenSet/MotherHouseKitchenAndDiningSet");
        var stoveModel = original.transform.Find("Vintage electric stove");
        var stoveObject = kitchen.Find("Vintage electric stove");
        Assert.That(stoveObject.localPosition.z - stoveModel.localPosition.z, Is.EqualTo(.12f).Within(.002f));
        var stove = stoveObject.GetComponent<MeshRenderer>().bounds;

        var details = GameObject.Find("Kitchen everyday props").transform;
        var counter = details.Find("South wall North kitchen counter").GetComponent<MeshRenderer>().bounds;
        var corner = details.Find("Corner countertop");
        Assert.That(corner, Is.Not.Null);
        var extension = corner.GetComponentInChildren<MeshRenderer>().bounds;

        Assert.That(extension.min.x, Is.EqualTo(counter.max.x).Within(.002f));
        Assert.That(extension.max.y, Is.EqualTo(counter.max.y).Within(.002f));
        Assert.That(extension.max.z, Is.LessThan(stove.min.z));
        Assert.That(GameObject.Find("Corner base cabinet").GetComponentInChildren<BoxCollider>(), Is.Not.Null);
        var originalJoinery = Resources.Load<GameObject>("KitchenSet/Joinery");
        var installedJoinery = kitchen.Find(originalJoinery.name + "(Clone)");
        Assert.That(installedJoinery, Is.Not.Null);
        int upperVertices = 0;
        int lowerVertices = 0;
        int westVertices = 0;
        int southVertices = 0;
        foreach (var originalTrim in originalJoinery.GetComponentsInChildren<MeshFilter>())
        {
            if (!originalTrim.name.StartsWith("CedarPlus Joinery ", System.StringComparison.Ordinal))
                continue;

            var installedTrim = installedJoinery.Find(originalTrim.name).GetComponent<MeshFilter>();
            var originalVertices = originalTrim.sharedMesh.vertices;
            var installedVertices = installedTrim.sharedMesh.vertices;
            Assert.That(installedVertices.Length, Is.EqualTo(originalVertices.Length));
            for (int i = 0; i < originalVertices.Length; i++)
            {
                var before = originalTrim.transform.TransformPoint(originalVertices[i]);
                var after = installedTrim.transform.TransformPoint(installedVertices[i]);
                if (before.y > 1.5f)
                {
                    Assert.That(Vector3.Distance(after, before), Is.LessThan(.002f));
                    upperVertices++;
                }
                else if (before.y < 1.1f && before.x < 4f)
                {
                    Assert.That(Vector3.Distance(after, before), Is.LessThan(.002f), "West cabinet trim");
                    westVertices++;
                }
                else if (before.y < 1.1f && before.x < 6.1f && before.z < .1f)
                {
                    Assert.That(Vector3.Distance(after, before), Is.LessThan(.002f), "South cabinet trim");
                    southVertices++;
                }
                else if (before.y < 1.1f && before.x > 6.25f && before.z > .4f)
                {
                    Assert.That(Vector3.Distance(after, before + Vector3.forward * .12f), Is.LessThan(.002f), "Sink run trim");
                    lowerVertices++;
                }
            }
        }
        Assert.That(upperVertices, Is.Positive);
        Assert.That(lowerVertices, Is.Positive);
        Assert.That(westVertices, Is.Positive);
        Assert.That(southVertices, Is.Positive);
    }

    [UnityTest]
    public IEnumerator EntireEpisode_KeysCleaningEventsSaveReloadAndEnding()
    {
        // Static state is reset by Unity's Play Mode domain reload.
        EpisodeSave.DirectoryOverride = testDirectory;
        EpisodeSave.NewGame();
        var intro = new GameObject("Intro camera").AddComponent<Camera>();
        DeskFreeWalk.Begin(intro);
        var mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        mission.PersistenceEnabled = false;
        mission.Initialize(false);
        Check(mission != null, "Bootstrap does not install episode");
        Assert.IsNull(GameObject.Find("Furnished rooms"));
        var cross = GameObject.Find("Votive cross pivot").transform;
        Assert.That(cross.eulerAngles.z, Is.EqualTo(0).Within(.1f));
        Assert.Greater(cross.childCount, 0);
        Assert.Greater(GameObject.Find("Loose hanger pivot").transform.childCount, 0);
        foreach (var sound in new[] { "RainOnPane", "TapDrip" })
        {
            var source = GameObject.Find(sound).GetComponent<AudioSource>();
            Assert.IsNotNull(source.clip);
            Assert.IsTrue(source.loop);
            Assert.AreEqual(1f, source.spatialBlend);
        }
        var bedroom = GameObject.Find("Martha bedroom");
        Assert.IsNotNull(bedroom);
        Assert.AreEqual(21, bedroom.GetComponentsInChildren<MeshRenderer>().Length);
        var furniture = bedroom.GetComponentsInChildren<BoxCollider>();
        Assert.AreEqual(6, furniture.Length);
        foreach (var item in furniture)
        {
            Assert.That(item.bounds.min.z, Is.GreaterThan(-5.87f), item.name);
            Assert.That(item.bounds.max.z, Is.LessThan(-2.28f), item.name);
            Assert.That(item.bounds.min.x, Is.GreaterThan(-6.87f), item.name);
            Assert.That(item.bounds.max.x, Is.LessThan(-2.09f), item.name);
        }
        var bowl = bedroom.transform.Find("Bedroom 07 Diary bowl").GetComponent<Renderer>();
        Assert.That(bowl.bounds.center.z, Is.LessThan(-5f));
        Assert.That(bowl.bounds.center.x, Is.GreaterThan(-4f));
        var entryProps = GameObject.Find("Entry props");
        Assert.IsNotNull(entryProps);
        var entryMeshes = entryProps.GetComponentsInChildren<MeshRenderer>();
        Assert.AreEqual(65, entryMeshes.Count(r => !r.name.StartsWith("Hall | wool muffler")));
        Assert.AreEqual(2, entryMeshes.Count(r => r.name.StartsWith("Hall | wool muffler")));
        Assert.AreEqual(3, entryMeshes.Count(r => r.name.StartsWith("Hall | indigo chore jacket")));
        Assert.IsFalse(entryMeshes.Any(r => r.name.Contains("tobacco canvas overcoat")));
        Assert.AreEqual(1, entryMeshes.Count(r => r.sharedMaterial.name == "Lit lantern"));
        Assert.AreEqual(1, entryMeshes.Count(r => r.sharedMaterial.name == "Mirror cover"));
        Assert.AreEqual(1, entryMeshes.Count(r => r.sharedMaterial.name == "Opal pendant"));
        var cartons = entryMeshes.Single(r => r.sharedMaterial.name == "CedarEntrykraft");
        Assert.IsNotNull(cartons.GetComponent<BoxCollider>());
        var bench = entryMeshes.Single(r => r.name == "Entry shoe bench");
        Assert.That(bench.bounds.center.x, Is.EqualTo(-1.732f).Within(.06f));
        Assert.That(bench.bounds.center.z, Is.EqualTo(-2.975f).Within(.06f));
        Assert.IsNotNull(bench.GetComponent<BoxCollider>());
        var armchair = GameObject.Find("Living room chair").transform;
        Assert.IsNotNull(armchair.GetComponent<BoxCollider>());
        var movedPosition = armchair.position + new Vector3(.65f, 0, -.3f);
        Assert.IsNull(GameObject.Find("Vintage hall console"));
        Assert.IsNull(GameObject.Find("Low stand"));
        var finish = GameObject.Find("Mother House architecture");
        Assert.IsNotNull(finish);
        var sill = finish.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "Stone entrance sill");
        Assert.That(Vector3.Distance(sill.bounds.center, new Vector3(-.9f, .078f, -4.48f)), Is.LessThan(.10f));
        Assert.IsEmpty(finish.GetComponentsInChildren<Collider>());
        var shell = finish.transform.Find("Ground floor shell");
        Assert.IsNotNull(shell);
        var shellProbe = shell.gameObject.AddComponent<MeshCollider>();
        shellProbe.sharedMesh = shell.GetComponent<MeshFilter>().sharedMesh;
        Physics.SyncTransforms();
        foreach (int sign in new[] { -1, 1 })
        {
            Vector3 outward = Vector3.forward * sign;
            Assert.IsTrue(shellProbe.Raycast(new Ray(new Vector3(1.5f, 1.4f, 0), outward), out _, 1));
            Assert.IsTrue(shellProbe.Raycast(new Ray(new Vector3(1.5f, 1.4f, 1.25f * sign), -outward), out _, .4f));
        }
        foreach (float z in new[] { -4.19f, -3.65f, -2.44f })
            Assert.IsTrue(shellProbe.Raycast(new Ray(new Vector3(-1.57f, 1.42f, z), Vector3.left), out _, .5f),
                "Missing visible wall beside the entrance at z=" + z);
        Assert.IsTrue(shellProbe.Raycast(new Ray(new Vector3(-1.67f, 1.42f, -4.76f), Vector3.forward), out _, .3f));
        Assert.IsTrue(shellProbe.Raycast(new Ray(new Vector3(-1.67f, 1.42f, -4.18f), Vector3.back), out _, .3f));
        shellProbe.enabled = false;
        Object.Destroy(shellProbe);
        var windows = GameObject.Find("PVC house windows").transform;
        Assert.AreEqual(19, windows.childCount);
        var panes = windows.GetComponentsInChildren<MeshRenderer>()
            .Where(r => r.sharedMaterial.shader.name == "Mother House/Clear Window Glass").ToArray();
        Assert.AreEqual(38, panes.Length);
        Assert.IsTrue(panes.All(r => r.sharedMaterial.renderQueue >= 3000));
        var northWindow = windows.GetChild(0);
        var lever = northWindow.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "Curved window lever");
        Assert.Less(lever.bounds.center.z, northWindow.position.z, "Window handle must face the room");
        Assert.IsNotNull(finish.transform.Find("Porch steps"));
        Assert.IsNotNull(finish.transform.Find("Interior woodwork"));

        var doorAssemblies = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Imported single door").ToArray();
        Check(doorAssemblies.Length == 9 && doorAssemblies.All(t => t.GetComponentsInChildren<Transform>().Count(h => h.name == "Door hinge") == 1), "Expected nine single-leaf doors");
        var visibleLeaves = doorAssemblies.Select(doorTransform => doorTransform.GetComponentsInChildren<Transform>()
            .Single(t => t.name == "Blender entry leaf" || t.name == "Blender room leaf")).ToArray();
        Assert.IsTrue(visibleLeaves.All(leaf => leaf.parent.name == "Door hinge"));
        Assert.AreEqual(1, visibleLeaves.Count(leaf => leaf.name == "Blender entry leaf"));
        Assert.AreEqual(1, visibleLeaves.Count(leaf => leaf.GetComponentsInChildren<Renderer>()
            .Any(r => r.name.StartsWith("Basement cylinder"))));
        Check(!mission.Targets.Any(t => t.Kind == HouseCleaningKind.Note || t.Id == "family-note"), "Assignment note was not removed");
        Check(mission.Objective.Contains("мамин"), "Entry objective lost mother-house context");
        var door = mission.Targets.First(t => t.Kind == HouseCleaningKind.Door);
        var broom = mission.Targets.First(t => t.Kind == HouseCleaningKind.Broom);
        var mop = mission.Targets.First(t => t.Kind == HouseCleaningKind.Mop);
        var paper = mission.Targets.First(t => t.Kind == HouseCleaningKind.Rubbish);
        var dust = mission.Targets.First(t => t.Kind == HouseCleaningKind.Dust);
        var debris = mission.Targets.First(t => t.Kind == HouseCleaningKind.Debris);
        Assert.IsNotNull(paper.transform.Find("DiscardedLetter(Clone)"));
        Assert.IsNotNull(debris.transform.Find("DryFloorDebris(Clone)"));
        Assert.AreEqual("Stain-1", dust.GetComponent<Renderer>().sharedMaterial.mainTexture.name);
        var camera = mission.GetComponent<Camera>();
        var player = camera.GetComponentInParent<CharacterController>();
        var walk = player.GetComponent<DeskFreeWalk>();
        camera.transform.LookAt(door.transform.position);
        Physics.SyncTransforms();
        Check(mission.FindTarget() == door, "Cannot aim at door from spawn");
        Check(!door.GetComponent<Collider>().isTrigger, "Closed door does not block player");
        mission.Step(door, true, false, .01f);
        Check(!mission.DoorUnlocked, "Unlocked without key");
        mission.Step(broom, true, false, .01f);
        Check(!mission.HasBroom, "Tools before entry");
        StoryInventory.CollectHouseKeys();
        mission.Step(door, true, false, .01f);
        Check(mission.DoorUnlocked && mission.FrontDoor.Open && door.GetComponent<Collider>().isTrigger, "Key does not open entrance");
        mission.FrontDoor.Tick(1);
        Physics.SyncTransforms();
        mission.Step(paper, true, true, 2);
        Check(mission.CleanedRubbish == 0, "Cleanup before tools");
        // Сразу за порогом оба инструмента должны выбираться независимо от порядка подбора.
        walk.RestorePose(new Vector3(1.725f, .09f, 2.4f), 180, 0);
        foreach (var tool in new[] { mop, broom })
        {
            camera.transform.LookAt(tool.transform.position);
            Physics.SyncTransforms();
            Check(mission.FindTarget() == tool, "Cannot select " + tool.Id + " with both tools on the rack");
        }
        mission.Step(broom, true, false, .01f);
        mission.Step(dust, false, true, 3);
        Check(mission.CleanedDust == 0, "Cleanup without mop");
        walk.RestorePose(new Vector3(.9f, .15f, 2.4f), 0, 0);
        camera.transform.LookAt(mop.transform.position);
        Physics.SyncTransforms();
        Check(mission.FindTarget() == mop, "Cannot target mop");
        mission.Step(mop, true, false, .01f);
        Assert.IsNotNull(broom.transform.Find("SorghumBroom(Clone)"));
        Assert.IsNotNull(mop.transform.Find("CottonMop(Clone)"));
        var heldTool = camera.transform.Find("Held Mop");
        Assert.IsNotNull(heldTool);
        var yarn = heldTool.Find("Mop yarn flex");
        Assert.IsNotNull(yarn, "Imported cotton must flex independently from the handle");
        camera.GetComponent<EpisodeViewmodel>().Animate(HouseCleaningKind.Dust, true, false, .1f, dust.transform.position);
        Assert.IsTrue(heldTool.gameObject.activeSelf);
        Assert.Less(yarn.localScale.y, 1);
        Assert.That(yarn.GetComponentInChildren<Renderer>().bounds.min.y,
            Is.EqualTo(dust.transform.position.y).Within(.005f));
        Check(mission.HasBroom && mission.HasMop, "Tool pickup failed");
        var roomDoors = mission.Targets.Where(t => t.Kind == HouseCleaningKind.UtilityDoor &&
            t.Id != "utility-door").ToArray();
        float DoorAngle(HouseCleaningTarget t) => Quaternion.Angle(Quaternion.identity,
            t.RelatedGeometry.GetComponentsInChildren<Transform>().Single(item => item.name == "Door hinge").localRotation);
        Assert.AreEqual(2, roomDoors.Count(t => DoorAngle(t) > 15 && DoorAngle(t) < 40));
        Assert.AreEqual(4, roomDoors.Count(t => DoorAngle(t) < 1));
        foreach (var roomDoor in roomDoors)
            mission.Step(roomDoor, true, false, .01f);
        yield return new WaitForSeconds(.9f);
        Assert.IsTrue(roomDoors.All(t => DoorAngle(t) > 90));
        mission.Step(roomDoors[0], true, false, .01f);
        yield return new WaitForSeconds(.9f);
        Assert.That(DoorAngle(roomDoors[0]), Is.LessThan(1));
        mission.Step(roomDoors[0], true, false, .01f);
        yield return new WaitForSeconds(.9f);
        var reachablePositions = CheckReachable(mission, player);
        var aimingFailures = new List<string>();
        foreach (var target in mission.Targets.Where(Dirt))
        {
            bool canAim = false;
            var center = target.GetComponent<BoxCollider>().bounds.center;
            var candidates = reachablePositions.Where(p => Vector3.Distance(p, center) < 2.1f)
                .OrderBy(p => Mathf.Abs(Vector3.Distance(p, center) - .9f));
            foreach (var position in candidates)
            {
                walk.RestorePose(position, 0, 0);
                camera.transform.LookAt(center);
                Physics.SyncTransforms();
                if (mission.FindTarget() == target) { canAim = true; break; }
            }
            if (!canAim) aimingFailures.Add(target.Id + " at " + center);
        }
        Check(aimingFailures.Count == 0, "Cannot aim from any reachable position: " + string.Join("; ", aimingFailures));

        walk.RestorePose(new Vector3(-.8f, .15f, -2.3f), 0, 0);
        camera.transform.LookAt(paper.transform.position);
        Physics.SyncTransforms();
        var obstruction = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstruction.transform.position = (camera.transform.position + paper.transform.position) * .5f;
        obstruction.transform.localScale = Vector3.one * .5f;
        Physics.SyncTransforms();
        Check(mission.FindTarget() != paper, "Can interact through wall");
        Object.Destroy(obstruction);
        yield return null;
        mission.Step(paper, true, false, .2f);
        Check(!paper.Collected, "Paper pickup finished early");
        mission.Step(paper, false, false, .3f);
        Check(paper.Collected, "Single-press paper pickup failed");
        mission.Step(dust, false, true, .8f);
        Check(mission.Progress > .3f && !dust.Collected, "No partial cleaning progress");
        var block = new MaterialPropertyBlock();
        dust.GetComponent<Renderer>().GetPropertyBlock(block);
        Check(block.GetFloat("_CleanAmount") > .3f, "Stain does not visibly wipe");
        mission.Step(dust, false, false, .01f);
        Check(mission.Progress == 0, "Release did not reset");
        mission.Step(dust, false, true, .8f);
        var fragments = debris.GetComponentsInChildren<Renderer>();
        var beforeSweep = fragments.Select(piece => piece.transform.position).ToArray();
        var debrisScale = debris.transform.localScale;
        mission.Step(debris, false, true, .8f);
        Assert.Greater(fragments.Length, 4);
        Assert.AreEqual(debrisScale, debris.transform.localScale);
        Assert.IsTrue(fragments.Where((piece, i) => Vector3.Distance(piece.transform.position, beforeSweep[i]) > .025f).Any());
        Check(mission.Progress < .5f, "Changing targets retained progress");
        mission.Step(debris, false, true, .9f);
        Check(debris.Collected, "Sweeping failed");
        mission.SetPaused(true);
        mission.Step(dust, false, true, 4);
        Check(!dust.Collected, "Cleanup while paused");
        mission.SetPaused(false);
        foreach (var t in mission.Targets.Where(Dirt).ToArray())
            mission.Step(t, t.Kind == HouseCleaningKind.Rubbish, true, 3);
        Check(mission.CleaningComplete && !mission.Complete, "Cleaning skipped the ending sequence");
        walk.RestorePose(new Vector3(-6, .15f, -5), 180, 0);
        Physics.SyncTransforms();
        for (int i = 0; i < 8; i++)
            mission.Director.Advance(14);
        Assert.Less(Vector3.Distance(armchair.position, movedPosition), .001f);
        CheckCorridorBlackout();
        Check(mission.Director.EventMask == 31, "Event sequence incomplete: " + mission.Director.EventMask);
        Check(mission.TotalDust == 16 && !mission.CleaningComplete, "Wet footprints not added");
        int total = mission.TotalDust;
        mission.AddWetFootprints();
        Check(mission.TotalDust == total, "Duplicate footprints");
        foreach (var t in mission.Targets.Where(t => t.Id.StartsWith("trace-")))
        {
            walk.RestorePose(new Vector3(t.transform.position.x, .15f, t.transform.position.z), 0, 0);
            camera.transform.LookAt(t.transform.position);
            Physics.SyncTransforms();
            Check(mission.FindTarget() == t, "Cannot target wet footprint " + t.Id);
            mission.Step(t, false, true, 3);
        }

        Check(mission.CleaningComplete, "Cannot finish new footprints");
        mission.PersistenceEnabled = true;
        walk.RestorePose(new Vector3(-.9f, .15f, -3.8f), 25, -18);
        mission.SaveNow(false);
        Check(EpisodeSave.Load(out var saved) && saved.cleaned.Length == 42 && saved.events == 31, "Checkpoint missing progress");
        mission.SaveNow(false);
        File.WriteAllText(EpisodeSave.PathName, "{damaged");
        Check(EpisodeSave.Load(out var backup) && backup.cleaned.Length == 42, "Backup recovery failed");
        mission.SaveNow(false);
        Check(File.Exists(EpisodeSave.PathName + ".bak"), "Valid backup lost after corruption");
        mission.PersistenceEnabled = false;
        // Destroy a full session and restore through the real gameplay bootstrap.
        foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.parent == null && t.name != "Story Inventory" && !originalRootIds.Contains(t.gameObject.GetInstanceID())).Select(t => t.gameObject).ToArray())
            Object.Destroy(go);
        yield return null;
        yield return null;
        intro = new GameObject("Reload camera").AddComponent<Camera>();
        DeskFreeWalk.Begin(intro);
        mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        mission.Initialize();
        Assert.Less(Vector3.Distance(GameObject.Find("Living room chair").transform.position, movedPosition), .001f);
        Assert.That(GameObject.Find("Votive cross pivot").transform.eulerAngles.z, Is.EqualTo(23).Within(.1f));
        Assert.That(GameObject.Find("Laundry work light").GetComponent<Light>().intensity, Is.GreaterThan(0));
        CheckCorridorBlackout();
        Check(mission.CleanedCount == 42 && mission.HasBroom && mission.HasMop && mission.Director.EventMask == 31, "Reload reset episode progress");
        Check(mission.TotalDust == 16 && mission.Targets.Where(t => t.Id.StartsWith("trace-")).All(t => t.Collected), "Reload resurrected footprints");
        Check(Vector3.Distance(mission.GetComponentInParent<DeskFreeWalk>().transform.position, new Vector3(-.9f, .15f, -3.8f)) < .1f, "Player position not restored");
        mission.PersistenceEnabled = false;
        var rack = mission.Targets.First(t => t.Kind == HouseCleaningKind.ToolRack);
        mission.Step(rack, true, false, .01f);
        Check(!mission.ToolsReturned, "Do not skip Martha's story when cleaning is finished first");
        void Use(HouseCleaningKind kind) => mission.Step(mission.Targets.Single(t => t.Kind == kind), true, false, .01f);
        Use(HouseCleaningKind.Mirror);
        mission.AdvanceInspection(1.1f);
        mission.FinishInspection();
        Use(HouseCleaningKind.CellarMail);
        Use(HouseCleaningKind.CellarKey);
        Use(HouseCleaningKind.CellarDoor);
        Use(HouseCleaningKind.MusicBox);
        Assert.IsFalse(mission.TryBoxCode("311"), "The player has not found the clue");
        mission.FinishInspection();
        Assert.AreEqual(HouseCleaningKind.Diary, mission.GuidanceTarget().Kind);
        Use(HouseCleaningKind.Diary);
        mission.FinishInspection();
        Use(HouseCleaningKind.MusicBox);
        Assert.IsTrue(mission.TryBoxCode("311"));
        mission.WindBox(true, 4);
        Assert.IsTrue(mission.BoxWound);
        Assert.AreSame(rack, mission.GuidanceTarget());
        mission.Step(rack, true, false, .01f);
        Check(mission.ToolsReturned && mission.Director.EndingStarted && !mission.Ended, "Returning tools does not start finale");
        Assert.AreEqual(0f, mission.Director.VisionTension);
        mission.Director.Advance(4);
        Assert.Greater(mission.Director.VisionTension, .75f);
        mission.SetPaused(true);
        float frozen = mission.Director.VisionTime;
        mission.Director.Advance(1);
        Assert.AreEqual(frozen, mission.Director.VisionTime);
        mission.SetPaused(false);
        Check(!mission.Ended, "Finale ended early");
        mission.Director.Advance(7);
        Assert.AreEqual(0f, mission.Director.VisionTension);
        Assert.IsTrue(mission.Director.IntruderInside && !mission.Ended);
        Assert.AreEqual(HouseCleaningKind.Mirror, mission.GuidanceTarget().Kind);
        Use(HouseCleaningKind.Mirror);
        Assert.IsTrue(mission.InFinalMirror);
        mission.AdvanceInspection(3.4f);
        mission.FinishInspection();
        Assert.IsTrue(mission.InFinalMirror, "E must not skip the last encounter");
        mission.SetPaused(true);
        mission.AdvanceInspection(12);
        Assert.IsFalse(mission.Ended);
        mission.SetPaused(false);
        mission.AdvanceInspection(1.5f);
        Assert.Greater(mission.Director.Blackout, .2f);
        mission.AdvanceInspection(.5f);
        Check(mission.Ended && mission.Complete, "Finale never ends");
        Check(mission.Audio.PlayedCues > 0, "Foley not connected");
        mission.PersistenceEnabled = true;
        mission.SaveNow(false);
        Check(EpisodeSave.Load(out var ended) && ended.ended && ended.toolsReturned, "Ending not persisted");
        mission.PersistenceEnabled = false;
        SceneManager.LoadScene("Prologue");
        yield return null;
        yield return null;
        EpisodeEntryMenu.ShowIfCheckpoint();
        var menu = Object.FindFirstObjectByType<EpisodeEntryMenu>();
        Check(menu != null, "No Continue menu in actual Prologue scene");
        menu.ContinueSaved();
        yield return null;
        yield return null;
        mission = Object.FindFirstObjectByType<HouseCleaningMission>();
        Check(mission != null && mission.Ended && mission.ToolsReturned, "Continue did not restore completed episode from real intro scene");
        Check(mission.Targets.Where(t => t.Kind == HouseCleaningKind.Broom || t.Kind == HouseCleaningKind.Mop).All(t => t.gameObject.activeSelf), "Returned tools missing after reload");
        Check(Resources.Load<Shader>("EpisodeDirt") != null && Resources.Load<AudioClip>("EpisodeAudio/footstep_concrete_000") != null, "Missing new media");
        Debug.Log("HOUSE_EPISODE_CHECK_PASSED: real Play Mode bootstrap, key/collision, all 39 targets, three actions, wipe shader, occlusion, pause, ordered events, 3 wet trails, checksum/backup, full reload, tool return and ending");
        mission.PersistenceEnabled = false;
        EpisodeSave.NewGame();
    }
}
