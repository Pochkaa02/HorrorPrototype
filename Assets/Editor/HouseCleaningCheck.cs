using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections;
using System.Linq;
using System.IO;
using System.Collections.Generic;

[InitializeOnLoad]
public static class HouseCleaningCheck
{
    static IEnumerator running;static int frame=-1;
    static HouseCleaningCheck()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("CleaningCheck",false))
            {SessionState.SetBool("CleaningCheck",false);running=Test();EditorApplication.update+=Tick;}
        };
    }
    static void Tick()
    {
        if(Time.frameCount==frame)return;frame=Time.frameCount;
        try{if(!running.MoveNext()){EditorApplication.update-=Tick;EditorApplication.Exit(0);}}
        catch(System.Exception e){Debug.LogException(e);EditorApplication.update-=Tick;EditorApplication.Exit(1);}
    }
    static void Check(bool value,string message){if(!value)throw new System.Exception(message);}
    public static void Run()
    {
        EpisodeSave.DirectoryOverride="/tmp/house-episode-qa";EpisodeSave.NewGame();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        SessionState.SetBool("CleaningCheck",true);EditorApplication.isPlaying=true;
    }
    static bool Dirt(HouseCleaningTarget t)=>t.Kind==HouseCleaningKind.Rubbish||t.Kind==HouseCleaningKind.Debris||t.Kind==HouseCleaningKind.Dust;
    static List<Vector3> CheckReachable(HouseCleaningMission mission,CharacterController player)
    {
        Physics.SyncTransforms();const float step=.2f;const int size=87;
        var visited=new HashSet<Vector2Int>();var queue=new Queue<Vector2Int>();
        Vector2Int Grid(Vector3 p)=>new Vector2Int(Mathf.RoundToInt((p.x+8.6f)/step),Mathf.RoundToInt((p.z+8.6f)/step));
        Vector3 World(Vector2Int g)=>new Vector3(-8.6f+g.x*step,.15f,-8.6f+g.y*step);
        bool Free(Vector2Int g)
        {
            if(g.x<0||g.y<0||g.x>=size||g.y>=size)return false;var p=World(g);
            return !Physics.OverlapCapsule(p+Vector3.up*.32f,p+Vector3.up*1.4f,.28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>c!=player);
        }
        var start=Grid(HouseBlockout.EntrySpawn);queue.Enqueue(start);visited.Add(start);
        var directions=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
        while(queue.Count>0){var g=queue.Dequeue();foreach(var d in directions){var next=g+d;if(!visited.Contains(next)&&Free(next)){visited.Add(next);queue.Enqueue(next);}}}
        foreach(var t in mission.Targets.Where(t=>Dirt(t)||t.Kind==HouseCleaningKind.Broom||t.Kind==HouseCleaningKind.Mop))
        {
            var g=Grid(t.transform.position);bool reachable=visited.Contains(g);
            // Standing within one metre is sufficient to clean or pick up a wall-side item.
            if(!reachable)reachable=visited.Any(v=>(v-g).sqrMagnitude<=16);
            Check(reachable,"No walkable route from entry to "+t.Id+" at "+t.transform.position);
        }
        Debug.Log("EPISODE_NAVIGATION_PASSED: capsule routes from entrance to all rooms and tools");
        return visited.Select(World).ToList();
    }
    static IEnumerator Test()
    {
        // Static state is reset by Unity's Play Mode domain reload.
        EpisodeSave.DirectoryOverride="/tmp/house-episode-qa";EpisodeSave.NewGame();
        SceneManager.LoadScene(HouseTravel.House);
        yield return null;
        yield return null;
        StoryInventory.ResetForNewGame();
        var mission=Object.FindFirstObjectByType<HouseCleaningMission>();mission.PersistenceEnabled=false;mission.Initialize(false);
        Check(mission!=null && mission.UsesSceneLayout,"Expected editable house");
        Check(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length==1,"Duplicate player cameras");
        var doorAssemblies=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="Imported single door").ToArray();
        Check(doorAssemblies.Length==9 && doorAssemblies.All(t=>t.GetComponentsInChildren<Transform>().Count(h=>h.name=="Door hinge")==1),"Expected nine single-leaf doors");
        Check(!mission.Targets.Any(t=>t.Kind==HouseCleaningKind.Note||t.Id=="family-note"),"Assignment note was not removed");
        Check(mission.Objective.Contains("мамин"),"Entry objective lost mother-house context");
        var door=mission.Targets.First(t=>t.Kind==HouseCleaningKind.Door);
        var broom=mission.Targets.First(t=>t.Kind==HouseCleaningKind.Broom);var mop=mission.Targets.First(t=>t.Kind==HouseCleaningKind.Mop);
        var paper=mission.Targets.First(t=>t.Kind==HouseCleaningKind.Rubbish);var dust=mission.Targets.First(t=>t.Kind==HouseCleaningKind.Dust);var debris=mission.Targets.First(t=>t.Kind==HouseCleaningKind.Debris);
        var camera=mission.GetComponent<Camera>();var player=camera.GetComponentInParent<CharacterController>();var walk=player.GetComponent<DeskFreeWalk>();
        camera.transform.LookAt(door.transform.position);Physics.SyncTransforms();Check(mission.FindTarget()==door,"Cannot aim at door from spawn");
        Check(!door.GetComponent<Collider>().isTrigger,"Closed door does not block player");
        mission.Step(door,true,false,.01f);Check(!mission.DoorUnlocked,"Unlocked without key");mission.Step(broom,true,false,.01f);Check(!mission.HasBroom,"Tools before entry");
        StoryInventory.CollectHouseKeys();mission.Step(door,true,false,.01f);Check(mission.DoorUnlocked&&mission.FrontDoor.Open&&door.GetComponent<Collider>().isTrigger,"Key does not open entrance");
        mission.FrontDoor.Tick(1);Physics.SyncTransforms();
        mission.Step(paper,true,true,2);Check(mission.CleanedRubbish==0,"Cleanup before tools");mission.Step(broom,true,false,.01f);mission.Step(dust,false,true,3);Check(mission.CleanedDust==0,"Cleanup without mop");
        walk.RestorePose(new Vector3(.9f,.15f,2.4f),0,0);camera.transform.LookAt(mop.transform.position);Physics.SyncTransforms();Check(mission.FindTarget()==mop,"Cannot target mop");
        mission.Step(mop,true,false,.01f);Check(mission.HasBroom&&mission.HasMop,"Tool pickup failed");
        var roomDoors = mission.Targets.Where(t => t.Kind == HouseCleaningKind.UtilityDoor &&
            t.Id != "utility-door").ToArray();
        var hinges = roomDoors.Select(t => t.RelatedGeometry.GetComponentsInChildren<Transform>()
            .Single(item => item.name == "Door hinge")).ToArray();
        foreach (var roomDoor in roomDoors)
            mission.Step(roomDoor, true, false, .01f);

        // Tick сам вызывает MoveNext. Ожидаем поворот створок по кадрам, как при игре.
        bool Open() => hinges.All(h => Quaternion.Angle(Quaternion.identity, h.localRotation) > 90);
        float deadline = Time.realtimeSinceStartup + 8;
        while (!Open() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Check(roomDoors.Length == 6 && Open(), "Interior doors did not open before pathfinding");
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

        walk.RestorePose(new Vector3(-.8f,.15f,-2.3f),0,0);camera.transform.LookAt(paper.transform.position);Physics.SyncTransforms();
        var obstruction=GameObject.CreatePrimitive(PrimitiveType.Cube);obstruction.transform.position=(camera.transform.position+paper.transform.position)*.5f;obstruction.transform.localScale=Vector3.one*.5f;Physics.SyncTransforms();
        Check(mission.FindTarget()!=paper,"Can interact through wall");Object.Destroy(obstruction);yield return null;
        mission.Step(paper,true,false,.2f);Check(!paper.Collected,"Paper pickup finished early");mission.Step(paper,false,false,.3f);Check(paper.Collected,"Single-press paper pickup failed");
        mission.Step(dust,false,true,.8f);Check(mission.Progress>.3f&&!dust.Collected,"No partial cleaning progress");
        var block=new MaterialPropertyBlock();dust.GetComponent<Renderer>().GetPropertyBlock(block);Check(block.GetFloat("_CleanAmount")>.3f,"Stain does not visibly wipe");
        mission.Step(dust,false,false,.01f);Check(mission.Progress==0,"Release did not reset");mission.Step(dust,false,true,.8f);
        mission.Step(debris,false,true,.8f);Check(mission.Progress<.5f,"Changing targets retained progress");mission.Step(debris,false,true,.9f);Check(debris.Collected,"Sweeping failed");
        mission.SetPaused(true);mission.Step(dust,false,true,4);Check(!dust.Collected,"Cleanup while paused");mission.SetPaused(false);
        foreach(var t in mission.Targets.Where(Dirt).ToArray())mission.Step(t,t.Kind==HouseCleaningKind.Rubbish,true,3);
        Check(mission.CleaningComplete&&!mission.Complete,"Cleaning skipped the ending sequence");
        walk.RestorePose(new Vector3(-6,.15f,-5),180,0);Physics.SyncTransforms();
        for(int i=0;i<8;i++)mission.Director.Advance(14);
        Check(mission.Director.EventMask==31,"Event sequence incomplete: "+mission.Director.EventMask);
        Check(mission.TotalDust==16&&!mission.CleaningComplete,"Wet footprints not added");
        int total=mission.TotalDust;mission.AddWetFootprints();Check(mission.TotalDust==total,"Duplicate footprints");
        foreach(var t in mission.Targets.Where(t=>t.Id.StartsWith("trace-")))
        {
            walk.RestorePose(new Vector3(t.transform.position.x,.15f,t.transform.position.z),0,0);camera.transform.LookAt(t.transform.position);Physics.SyncTransforms();
            Check(mission.FindTarget()==t,"Cannot target wet footprint "+t.Id);mission.Step(t,false,true,3);
        }
        Check(mission.CleaningComplete,"Cannot finish new footprints");
        mission.PersistenceEnabled=true;walk.RestorePose(new Vector3(-.9f,.15f,-3.8f),25,-18);mission.SaveNow(false);
        Check(EpisodeSave.Load(out var saved)&&saved.cleaned.Length==42&&saved.events==31,"Checkpoint missing progress");
        mission.SaveNow(false);File.WriteAllText(EpisodeSave.PathName,"{damaged");Check(EpisodeSave.Load(out var backup)&&backup.cleaned.Length==42,"Backup recovery failed");
        mission.SaveNow(false);Check(File.Exists(EpisodeSave.PathName+".bak"),"Valid backup lost after corruption");
        mission.PersistenceEnabled=false;
        // Destroy a full session and restore through the real gameplay bootstrap.
        foreach(var go in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.parent==null&&t.name!="Story Inventory").Select(t=>t.gameObject).ToArray())Object.Destroy(go);
        yield return null;yield return null;
        HouseTravel.Enter(true);
        yield return null;
        yield return null;
        mission=Object.FindFirstObjectByType<HouseCleaningMission>();mission.Initialize();
        Check(mission.CleanedCount==42&&mission.HasBroom&&mission.HasMop&&mission.Director.EventMask==31,"Reload reset episode progress");
        Check(mission.TotalDust==16&&mission.Targets.Where(t=>t.Id.StartsWith("trace-")).All(t=>t.Collected),"Reload resurrected footprints");
        Check(Vector3.Distance(mission.GetComponentInParent<DeskFreeWalk>().transform.position,new Vector3(-.9f,.15f,-3.8f))<.1f,"Player position not restored");
        mission.PersistenceEnabled=false;
        void Use(HouseCleaningKind kind) => mission.Step(mission.Targets.Single(t => t.Kind == kind), true, false, .01f);
        Use(HouseCleaningKind.Mirror);
        mission.AdvanceInspection(1);
        mission.FinishInspection();
        Use(HouseCleaningKind.CellarMail);
        Use(HouseCleaningKind.CellarKey);
        Use(HouseCleaningKind.CellarDoor);
        Use(HouseCleaningKind.Diary);
        mission.FinishInspection();
        Use(HouseCleaningKind.MusicBox);
        Check(mission.TryBoxCode("311"), "Code failed");
        mission.WindBox(true, 4);
        var rack=mission.Targets.First(t=>t.Kind==HouseCleaningKind.ToolRack);mission.Step(rack,true,false,.01f);
        Check(mission.ToolsReturned&&mission.Director.EndingStarted&&!mission.Ended,"Returning tools does not start finale");
        mission.Director.Advance(4);Check(!mission.Ended,"Finale ended early");mission.Director.Advance(7);
        Check(mission.Director.IntruderInside && !mission.Ended, "Door must lead to the mirror");
        Use(HouseCleaningKind.Mirror);
        mission.AdvanceInspection(6);
        Check(mission.Ended&&mission.Complete,"Finale never ends");
        Check(mission.Audio.PlayedCues>0,"Foley not connected");mission.PersistenceEnabled=true;mission.SaveNow(false);
        Check(EpisodeSave.Load(out var ended)&&ended.ended&&ended.toolsReturned,"Ending not persisted");
        mission.PersistenceEnabled=false;
        SceneManager.LoadScene("Prologue");yield return null;yield return null;
        EpisodeEntryMenu.ShowIfCheckpoint();
        var menu=Object.FindFirstObjectByType<EpisodeEntryMenu>();Check(menu!=null,"No Continue menu in actual Prologue scene");
        menu.ContinueSaved();yield return null;yield return null;
        mission=Object.FindFirstObjectByType<HouseCleaningMission>();
        Check(mission!=null&&mission.Ended&&mission.ToolsReturned,"Continue did not restore completed episode from real intro scene");
        Check(mission.Targets.Where(t=>t.Kind==HouseCleaningKind.Broom||t.Kind==HouseCleaningKind.Mop).All(t=>t.gameObject.activeSelf),"Returned tools missing after reload");
        Check(Resources.Load<Shader>("EpisodeDirt")!=null&&Resources.Load<AudioClip>("EpisodeAudio/footstep_concrete_000")!=null,"Missing new media");
        Debug.Log("HOUSE_EPISODE_CHECK_PASSED: real Play Mode bootstrap, key/collision, all 39 targets, three actions, wipe shader, occlusion, pause, ordered events, 3 wet trails, checksum/backup, full reload, tool return and ending");
        mission.PersistenceEnabled=false;EpisodeSave.NewGame();
    }
}
