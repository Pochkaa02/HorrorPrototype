using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;

[RequireComponent(typeof(Camera))]
public sealed partial class HouseCleaningMission : MonoBehaviour
{
    private static readonly ProfilerMarker TargetSearchMarker = new ProfilerMarker("DeskIntro.TargetSearch");
    private static readonly ProfilerMarker MissionStepMarker = new ProfilerMarker("DeskIntro.MissionStep");
    private static readonly ProfilerMarker SaveMarker = new ProfilerMarker("DeskIntro.SaveCheckpoint");
    public bool DoorUnlocked
    {
        get;
        private set;
    }

    public bool HasBroom
    {
        get;
        private set;
    }

    public bool HasMop
    {
        get;
        private set;
    }

    public bool ToolsReturned
    {
        get;
        private set;
    }

    public bool Ended
    {
        get;
        private set;
    }

    public bool Paused
    {
        get;
        private set;
    }

    public bool ReadingNote => reading != null;
    public bool InputBlocked => Paused || ReadingNote || Ended;
    public int CleanedRubbish
    {
        get;
        private set;
    }

    public int CleanedDebris
    {
        get;
        private set;
    }

    public int CleanedDust
    {
        get;
        private set;
    }

    public int TotalRubbish
    {
        get;
        private set;
    }

    public int TotalDebris
    {
        get;
        private set;
    }

    public int TotalDust
    {
        get;
        private set;
    }

    public int CleanedCount => CleanedRubbish + CleanedDebris + CleanedDust;
    public bool CleaningComplete => HasBroom && HasMop && CleanedRubbish == TotalRubbish && CleanedDebris == TotalDebris && CleanedDust == TotalDust;
    public bool Complete => Ended;
    public IReadOnlyList<HouseCleaningTarget> Targets => targets;
    public float Progress => hovered != null ? cleaningProgress.Fraction(hovered.WorkSeconds) : 0;
    public bool IsWorking => cleaningProgress.ElapsedSeconds > 0 && hovered != null && !InputBlocked;
    public EpisodeAudio Audio
    {
        get;
        private set;
    }

    public EpisodeDirector Director
    {
        get;
        private set;
    }

    public EpisodeDoorRig FrontDoor
    {
        get;
        private set;
    }

    public EpisodeDoorRig UtilityDoor
    {
        get;
        private set;
    }

    public bool InUtilityRoom => transform.position.x > 0 && transform.position.x < 3 && transform.position.z > .9f && transform.position.z < 2.8f;
    readonly Dictionary<HouseCleaningTarget, EpisodeDoorRig> interiorDoors = new Dictionary<HouseCleaningTarget, EpisodeDoorRig>();
    [SerializeField] List<HouseCleaningTarget> targets = new List<HouseCleaningTarget>();
    readonly List<Material> materials = new List<Material>();
    readonly List<Mesh> meshes = new List<Mesh>();
    Camera view;
    CharacterController player;
    DeskFreeWalk walk;
    [SerializeField] GameObject root;
    [SerializeField] Renderer laundryEmitter;
    [SerializeField] AudioSource[] ambientLoops;
    [SerializeField, HideInInspector] bool sceneLayout;
    public bool UsesSceneLayout => sceneLayout;

    void BindScene()
    {
        laundryBulb = laundryEmitter.material;
        materials.Add(laundryBulb);
        foreach (var source in ambientLoops)
            Audio.BindRoomLoop(source);
        foreach (var t in targets)
        {
            if (t.Kind == HouseCleaningKind.Rubbish) TotalRubbish++;
            if (t.Kind == HouseCleaningKind.Dust) TotalDust++;
            if (t.Kind == HouseCleaningKind.Debris)
            {
                TotalDebris++;
                t.GetComponent<DebrisSweep>().Initialize(t.GetComponentsInChildren<Renderer>(true));
            }
            if (t.Kind != HouseCleaningKind.Door && t.Kind != HouseCleaningKind.UtilityDoor &&
                t.Kind != HouseCleaningKind.CellarDoor) continue;
            var hinge = t.RelatedGeometry.GetComponentsInChildren<Transform>().Single(h => h.name == "Door hinge");
            hinge.localRotation = t.SwingRotation;
            var rig = new EpisodeDoorRig(t.RelatedGeometry, t.GetComponent<Collider>(), player, t.Id == "utility-door");
            if (t.Kind == HouseCleaningKind.Door)
            {
                FrontDoor = rig;
                continue;
            }
            if (t.StartsAjar) rig.SetRestingAjar();
            if (t.Id == "utility-door") UtilityDoor = rig;
            if (t.Kind == HouseCleaningKind.CellarDoor) cellarDoor = rig;
            interiorDoors.Add(t, rig);
        }
    }
    EpisodeViewmodel viewmodel;
    readonly CleaningProgress cleaningProgress = new CleaningProgress();
    HouseCleaningTarget hovered, reading;
    float saveTimer, playSeconds;
    bool initialized, pickupLatched;
    public bool PersistenceEnabled
    {
        get;
        set;
    }

    = true;
    string lastSaveFailure;
    void Start()
    {
        Initialize(!UsesSceneLayout || CedarTravel.PrepareArrival());
    }

    public void Initialize(bool restore = true)
    {
        if (initialized)
            return;
        view = GetComponent<Camera>();
        player = GetComponentInParent<CharacterController>();
        walk = GetComponentInParent<DeskFreeWalk>();
        if (root == null) root = new GameObject("House cleaning episode");
        var house = UnityEngine.Object.FindFirstObjectByType<HouseBlockout>();
        Physics.SyncTransforms();
        if (house == null)
            throw new InvalidOperationException("Build the house before installing the episode");
        Audio = gameObject.AddComponent<EpisodeAudio>();
        Audio.Initialize();
        viewmodel = gameObject.AddComponent<EpisodeViewmodel>();
        if (UsesSceneLayout)
            BindScene();
        else
            GenerateLayout(house);
        BeginEpisode(restore);
    }

    void GenerateLayout(HouseBlockout house)
    {
        var door = house.GetComponentsInChildren<Transform>().First(t => t.name == "Imported single door" && Mathf.Abs(t.position.z + 4.5f) < .1f);
        var entry = AddTarget("Входная дверь", HouseCleaningKind.Door, new Vector3(-.9f, 1.12f, -4.5f), new Vector3(1.05f, 2.15f, .18f), "front-door", false);
        entry.RelatedGeometry = door;
        FrontDoor = new EpisodeDoorRig(door, entry.GetComponent<Collider>(), player, false);
        var utility = house.GetComponentsInChildren<Transform>().First(t => t.name == "Imported single door" && Mathf.Abs(t.position.z - 2.8f) < .1f);
        var utilityTarget = AddTarget("Дверь подсобки", HouseCleaningKind.UtilityDoor, new Vector3(1.725f, 1.12f, 2.8f), new Vector3(.92f, 2.15f, .15f), "utility-door");
        utilityTarget.RelatedGeometry = utility;
        UtilityDoor = new EpisodeDoorRig(utility, utilityTarget.GetComponent<Collider>(), player, true);
        interiorDoors.Add(utilityTarget, UtilityDoor);
        BuildInteriorDoors(house, door, utility);
        BuildProps();
        BuildLaundry();
        BuildCleaning();
        BuildDiningFurniture();
        BuildKitchenAndDiningSet();
        BuildLivingRoom();
        BuildOffice();
        BuildBedroom();
        BuildCellar();
        BuildPantry();
        BuildBathrooms();
        BuildGallery(house.GetComponent<HouseArchitecture>());
        FinishKitchen();
        FinishSharedRooms();
    }

    void BeginEpisode(bool restore)
    {
        Director = gameObject.AddComponent<EpisodeDirector>();
        initialized = true;
        if (restore && PersistenceEnabled && EpisodeSave.Load(out var saved))
            Restore(saved);
        else
            Director.Initialize(this);
        SetClockPose();
        CheckLaundry(true);
        if (!restore || !PersistenceEnabled || !EpisodeSave.Load(out _))
            Caption("После маминой смерти дом опустел. Перед продажей нужно привести его в порядок.", 7);
        Physics.SyncTransforms();
    }

    void BuildInteriorDoors(HouseBlockout house, Transform front, Transform utility)
    {
        var doors = house.GetComponentsInChildren<Transform>().Where(t => t.name == "Imported single door" && t != front && t != utility).OrderBy(t => t.localPosition.x).ThenBy(t => t.localPosition.z).ToArray();
        for (int i = 0; i < doors.Length; i++)
        {
            var door = doors[i];
            var hinge = door.GetComponentsInChildren<Transform>().Single(t => t.name == "Door hinge");
            var openRotation = hinge.localRotation;
            hinge.localRotation = Quaternion.identity;
            var renderers = door.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            hinge.localRotation = openRotation;
            var target = AddTarget("Межкомнатная дверь", HouseCleaningKind.UtilityDoor, bounds.center, bounds.size, "interior-door-" + i, false);
            target.RelatedGeometry = door;
            bool cellar = Mathf.Abs(door.position.x - 1.15f) < .05f && Mathf.Abs(door.position.z - 4.2f) < .05f;
            if (cellar) target.Kind = HouseCleaningKind.CellarDoor;
            var rig = new EpisodeDoorRig(door, target.GetComponent<Collider>(), player, false);
            bool livingRoom = door.position.x < -2 && Mathf.Abs(door.position.z - .2f) < .05f;
            bool bedroom = door.position.x > -4 && door.position.x < -2 && Mathf.Abs(door.position.z + 2.2f) < .05f;
            if (livingRoom || bedroom)
                rig.SetRestingAjar();
            interiorDoors.Add(target, rig);
            if (cellar) cellarDoor = rig;
        }
    }

    void Restore(EpisodeCheckpoint saved)
    {
        var valid = new HashSet<string>(targets.Where(IsDirt).Select(t => t.Id));
        if ((saved.events & 16) != 0)
            for (int i = 0; i < 3; i++)
                valid.Add("trace-" + i);
        if (saved.cleaned.Any(id => !valid.Contains(id)) || saved.cleaned.Distinct().Count() != saved.cleaned.Length)
        {
            Debug.LogWarning("Checkpoint layout differs from current episode; starting from the entrance.");
            Director.Initialize(this);
            return;
        }

        if (saved.toolsReturned && (saved.cleaned.Length != valid.Count || saved.events != 31 || !saved.broom || !saved.mop))
        {
            Director.Initialize(this);
            Debug.LogWarning("Incomplete ending checkpoint ignored.");
            return;
        }

        Director.Initialize(this, saved.events, saved.toolsReturned, saved.endingSeconds);
        boxExamined = saved.boxExamined;
        cellarUnlocked = saved.cellarUnlocked || boxExamined || saved.playerPosition.y < -.5f;
        cellarKeyTaken = saved.cellarKeyTaken || cellarUnlocked;
        cellarDoorTried = saved.cellarDoorTried;
        SetCellarMail(saved.cellarMailMoved || cellarKeyTaken);
        if (cellarKeyTaken) cellarKey.Collect();
        DoorUnlocked = saved.unlocked;
        HasBroom = saved.broom;
        HasMop = saved.mop;
        ToolsReturned = saved.toolsReturned;
        Ended = saved.ended;
        playSeconds = saved.playSeconds;
        FrontDoor.Set(saved.unlocked && saved.frontDoorOpen, true);
        UtilityDoor.Set(saved.utilityOpen, true);
        if (saved.closedInteriorDoors != null)
            foreach (var pair in interiorDoors)
            {
                if (pair.Value == UtilityDoor)
                    continue;
                if (pair.Key.Kind == HouseCleaningKind.UtilityDoor && saved.ajarInteriorDoors != null &&
                    saved.ajarInteriorDoors.Contains(pair.Key.Id))
                    pair.Value.SetRestingAjar();
                else
                    pair.Value.Set(!saved.closedInteriorDoors.Contains(pair.Key.Id), true);
            }
        if (!cellarUnlocked) cellarDoor.Set(false, true);
        foreach (var t in targets)
        {
            if (IsDirt(t) && saved.cleaned.Contains(t.Id))
            {
                Count(t.Kind);
                t.Collect();
            }

            if ((t.Kind == HouseCleaningKind.Broom && HasBroom) || (t.Kind == HouseCleaningKind.Mop && HasMop))
            {
                viewmodel.Install(t);
                t.Collect();
            }
        }

        if (ToolsReturned)
            foreach (var t in targets.Where(t => t.Kind == HouseCleaningKind.Broom || t.Kind == HouseCleaningKind.Mop))
                t.gameObject.SetActive(true);
        RestorePlayer(saved.playerPosition, saved.yaw, saved.pitch);
        if (Ended)
        {
            walk?.SetCursorLocked(false);
            Audio.Pause(true);
        }

        Caption("Продолжение с последнего сохранения", 3);
    }

    void RestorePlayer(Vector3 p, float yaw, float pitch)
    {
        var safe = DoorUnlocked ? new Vector3(-.9f, .16f, -3.8f) : HouseBlockout.EntrySpawn;
        if (DoorUnlocked && cellarUnlocked && p.y >= -4.2f && p.y < .15f && ((Mathf.Abs(p.x) < 3 && Mathf.Abs(p.z) < 3) || (p.x > 0 && p.x < 3.2f && p.z >= 2.5f && p.z < 6)))
        {
            Physics.SyncTransforms();
            walk?.RestorePose(ClearSavedCellarFurniture(AlignSavedCellarStairs(p)), yaw, pitch);
            return;
        }
        if (Mathf.Abs(p.x) > 8.3f || Mathf.Abs(p.z) > 8.3f || p.y < -.1f || p.y > 1)
            p = safe;
        p.y = Mathf.Max(.15f, p.y);
        Physics.SyncTransforms();
        var hits = Physics.OverlapCapsule(p + Vector3.up * .45f, p + Vector3.up * 1.5f, .28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (hits.Any(c => c != player))
            p = safe;
        if (walk != null)
            walk.RestorePose(p, yaw, pitch);
    }

    static bool IsDirt(HouseCleaningTarget t) => t.Kind == HouseCleaningKind.Rubbish || t.Kind == HouseCleaningKind.Debris || t.Kind == HouseCleaningKind.Dust;
    void Count(HouseCleaningKind kind)
    {
        if (kind == HouseCleaningKind.Rubbish)
            CleanedRubbish++;
        else if (kind == HouseCleaningKind.Debris)
            CleanedDebris++;
        else if (kind == HouseCleaningKind.Dust)
            CleanedDust++;
    }

    public HouseCleaningTarget FindTarget()
    {
        using var sample = TargetSearchMarker.Auto();
        var ray = new Ray(view.transform.position, view.transform.forward);
        HouseCleaningTarget best = null;
        float nearest = 2.6f;
        foreach (var t in targets)
        {
            if (t == null || t.Collected || !t.gameObject.activeInHierarchy)
                continue;
            if (t.Kind == HouseCleaningKind.ToolRack && (!CleaningComplete || Director.EventMask != 31 || ToolsReturned))
                continue;
            var c = t.GetComponent<BoxCollider>();
            var b = c.bounds;
            b.Expand(t == hovered ? .20f : .12f);
            if (!b.IntersectRay(ray, out float d) || d > nearest || Vector3.Distance(view.transform.position, c.bounds.center) > 2.8f)
                continue;
            Vector3 delta = c.bounds.center - view.transform.position;
            bool blocked = false;
            foreach (var hit in Physics.RaycastAll(view.transform.position, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == player || hit.collider.GetComponentInParent<HouseCleaningTarget>() == t || (t.RelatedGeometry != null && hit.collider.transform.IsChildOf(t.RelatedGeometry)))
                    continue;
                blocked = true;
                break;
            }

            if (blocked)
                continue;
            best = t;
            nearest = d;
        }

        return best;
    }

    void ResetWork()
    {
        if (hovered != null)
        {
            hovered.SetWork(0);
            hovered.PickupPose(view, 0);
        }

        cleaningProgress.Reset();
        pickupLatched = false;
    }

    public void Step(HouseCleaningTarget target, bool pressed, bool holding, float dt)
    {
        using var sample = MissionStepMarker.Auto();
        if (!initialized || InputBlocked || Director.EndingStarted)
            return;
        if (pickupLatched && hovered != null && !hovered.Collected && hovered.Kind == HouseCleaningKind.Rubbish)
            target = hovered;
        if (target != hovered)
        {
            ResetWork();
            hovered = target;
        }

        if (target == null || target.Collected || !targets.Contains(target))
        {
            ResetWork();
            return;
        }

        if (target.Kind == HouseCleaningKind.Door)
        {
            if (pressed && (DoorUnlocked || (StoryInventory.Instance != null && StoryInventory.Instance.HasHouseKeys)))
            {
                bool first = !DoorUnlocked;
                DoorUnlocked = true;
                FrontDoor.Set(!FrontDoor.Open);
                Audio.Cue(first ? "key" : "wood", target.transform.position, .45f);
                SaveNow();
            }

            return;
        }

        if (!DoorUnlocked)
            return;
        if (target.Kind == HouseCleaningKind.UtilityDoor)
        {
            if (pressed)
            {
                var rig = interiorDoors[target];
                rig.Set(!rig.Open);
                Audio.Cue("wood", target.transform.position, .28f, .8f);
                SaveNow();
            }

            return;
        }

        if (target.Kind == HouseCleaningKind.CellarDoor || target.Kind == HouseCleaningKind.CellarMail || target.Kind == HouseCleaningKind.CellarKey)
        {
            if (pressed) UseCellarItem(target);
            return;
        }

        if (target.Kind == HouseCleaningKind.MusicBox && pressed)
        {
            boxExamined = true;
            SaveNow();
            seatedViewPosition = view.transform.localPosition;
            seatedViewRotation = view.transform.localRotation;
            Vector3 focus = target.transform.position - Vector3.up * .035f;
            view.transform.position = focus + new Vector3(-.20f, .19f, .45f);
            view.transform.LookAt(focus);
        }
        if (target.Kind == HouseCleaningKind.Note || target.Kind == HouseCleaningKind.MusicBox)
        {
            if (pressed)
            {
                reading = target;
                walk?.SetCursorLocked(false);
                Audio.Cue("paper", transform.position, .25f);
            }

            return;
        }

        if (target.Kind == HouseCleaningKind.ToolRack)
        {
            if (pressed && CleaningComplete && Director.EventMask == 31 && !ToolsReturned)
            {
                ToolsReturned = true;
                foreach (var t in targets.Where(t => t.Kind == HouseCleaningKind.Broom || t.Kind == HouseCleaningKind.Mop))
                    t.gameObject.SetActive(true);
                ResetWork();
                Director.StartEnding();
                SaveNow();
            }

            return;
        }

        if (target.Kind == HouseCleaningKind.Broom || target.Kind == HouseCleaningKind.Mop)
        {
            if (pressed && !ToolsReturned)
            {
                if (target.Kind == HouseCleaningKind.Broom)
                    HasBroom = true;
                else
                    HasMop = true;
                viewmodel.Install(target);
                target.Collect();
                Audio.Cue("wood", transform.position, .18f, 1.2f);
                SaveNow();
            }

            return;
        }

        if (!HasBroom || !HasMop || ToolsReturned)
        {
            ResetWork();
            return;
        }

        if (target.Kind == HouseCleaningKind.Rubbish && pressed)
            pickupLatched = true;
        bool working = target.Kind == HouseCleaningKind.Rubbish ? pickupLatched : holding;
        if (!working)
        {
            ResetWork();
            return;
        }

        cleaningProgress.Advance(dt, target.WorkSeconds);
        Vector3 sweepDirection = Vector3.Cross(Vector3.up,
            Vector3.ProjectOnPlane(view.transform.position - target.transform.position, Vector3.up));
        target.SetWork(Progress, sweepDirection);
        if (target.Kind == HouseCleaningKind.Rubbish)
            target.PickupPose(view, Progress);
        if (cleaningProgress.ElapsedSeconds >= target.WorkSeconds)
        {
            Count(target.Kind);
            Audio.Cue(target.Kind == HouseCleaningKind.Rubbish ? "paper" : target.Kind == HouseCleaningKind.Dust ? "mop" : "sweep", target.transform.position, .14f);
            target.Collect();
            if (IsLaundryDirt(target)) CheckLaundry(false);
            cleaningProgress.Reset();
            pickupLatched = false;
            SaveNow();
        }
    }

    void Update()
    {
        if (!initialized)
            return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (ReadingNote)
            {
                FinishInspection();
            }
            else if (!Ended)
            {
                SetPaused(!Paused);
            }

            return;
        }

        if (ReadingNote)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                FinishInspection();
            }

            return;
        }

        if (Paused || Ended)
            return;
        AnimateLaundry(Time.deltaTime);
        playSeconds += Time.deltaTime;
        SetClockPose();
        Step(Cursor.lockState == CursorLockMode.Locked ? FindTarget() : null, Input.GetKeyDown(KeyCode.E), Input.GetKey(KeyCode.E), Time.deltaTime);
        FrontDoor.Tick(Time.deltaTime);
        foreach (var rig in interiorDoors.Values)
            rig.Tick(Time.deltaTime);
        Director.Advance(Time.deltaTime);
        Audio.Work(hovered?.Kind, IsWorking);
        viewmodel.Animate(HasBroom && HasMop ? hovered?.Kind : null, IsWorking, ToolsReturned, Time.deltaTime, hovered != null ? (Vector3? )hovered.transform.position : null, Progress);
        if ((saveTimer += Time.deltaTime) >= 3)
        {
            saveTimer = 0;
            if (DoorUnlocked)
                SaveNow(false);
        }
    }

    public void SetPaused(bool value)
    {
        Paused = value;
        ResetWork();
        walk?.SetCursorLocked(!value);
        Audio.Pause(value);
        if (value)
            SaveNow(false);
    }

    public bool SaveNow(bool notify = true)
    {
        using var sample = SaveMarker.Auto();
        if (!initialized || !PersistenceEnabled)
            return false;
        string missing = null;
        if (view == null)
            missing = "камера";
        else if (player == null)
            missing = "контроллер игрока";
        else if (root == null)
            missing = "корень эпизода";
        else if (FrontDoor == null)
            missing = "входная дверь";
        else if (UtilityDoor == null)
            missing = "дверь подсобки";
        else if (Director == null)
            missing = "режиссёр эпизода";
        else if (targets.Any(t => t == null))
            missing = "одна из целей уборки";
        if (missing != null)
        {
            if (lastSaveFailure != missing)
                Debug.LogWarning("Сохранение отменено: отсутствует " + missing + ". Предыдущее сохранение не изменено.", this);
            lastSaveFailure = missing;
            saveNotice = "НЕ УДАЛОСЬ СОХРАНИТЬ";
            saveNoticeUntil = Time.unscaledTime + 3;
            return false;
        }

        lastSaveFailure = null;
        var p = player.transform;
        var data = new EpisodeCheckpoint{cellarMailMoved = cellarMailMoved, cellarKeyTaken = cellarKeyTaken, cellarUnlocked = cellarUnlocked, cellarDoorTried = cellarDoorTried, boxExamined = boxExamined, unlocked = DoorUnlocked, frontDoorOpen = FrontDoor.Open, utilityOpen = UtilityDoor.Open, broom = HasBroom, mop = HasMop, toolsReturned = ToolsReturned, ended = Ended, ajarInteriorDoors = interiorDoors.Where(pair => pair.Value.IsRestingAjar).Select(pair => pair.Key.Id).ToArray(), closedInteriorDoors = interiorDoors.Where(pair => pair.Value != UtilityDoor && !pair.Value.Open).Select(pair => pair.Key.Id).ToArray(), events = Director.EventMask, cleaned = targets.Where(t => IsDirt(t) && t.Collected).Select(t => t.Id).ToArray(), playerPosition = p.position, yaw = p.eulerAngles.y, pitch = Mathf.DeltaAngle(0, view.transform.localEulerAngles.x), playSeconds = playSeconds, endingSeconds = Director.EndingSeconds};
        bool ok = EpisodeSave.Write(data);
        if (notify || !ok)
        {
            saveNotice = ok ? "СОХРАНЕНО" : "НЕ УДАЛОСЬ СОХРАНИТЬ";
            saveNoticeUntil = Time.unscaledTime + 3;
        }

        return ok;
    }

    public void FinishEpisode()
    {
        if (Ended)
            return;
        Ended = true;
        ResetWork();
        walk?.SetCursorLocked(false);
        Audio.Pause(true);
        SaveNow();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && !Application.isBatchMode && initialized && !Ended && !Paused)
            SetPaused(true);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
            SaveNow(false);
    }

    void OnApplicationQuit()
    {
        SaveNow(false);
    }

    void OnDisable()
    {
        if (initialized && Audio != null)
            Audio.Pause(true);
    }

    void OnDestroy()
    {
        if (root != null)
            Destroy(root);
        foreach (var m in materials)
            if (m != null)
                Destroy(m);
        foreach (var mesh in meshes)
            if (mesh != null)
                Destroy(mesh);
    }
}
