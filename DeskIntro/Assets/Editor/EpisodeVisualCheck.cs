using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class EpisodeVisualCheck
{
    static EpisodeVisualCheck()
    {EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("EpisodeVisual",false)){SessionState.SetBool("EpisodeVisual",false);EditorApplication.update+=Render;}};}
    public static void Run()
    {EditorSceneManager.OpenScene("Assets/Scenes/CedarCreek.unity");SessionState.SetBool("EpisodeVisual",true);EditorApplication.isPlaying=true;}
    static void Shot(Camera camera,string name)
    {
        Directory.CreateDirectory("../episode-previews");
        var rt=new RenderTexture(1600,1000,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();
        File.WriteAllBytes("../episode-previews/"+name+".png",tex.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=null;Object.Destroy(rt);Object.Destroy(tex);
    }
    static void Render()
    {
        EditorApplication.update-=Render;
        try
        {
            EpisodeSave.DirectoryOverride="/tmp/episode-visual-checkpoint";
            var m=Object.FindFirstObjectByType<HouseCleaningMission>();m.PersistenceEnabled=false;m.Initialize(false);m.enabled=false;
            if(m.Targets.Any(t=>t.Kind==HouseCleaningKind.Note||t.Id=="family-note"))throw new System.Exception("Unwanted assignment note still exists");
            var camera=m.GetComponent<Camera>();var walk=m.GetComponentInParent<DeskFreeWalk>();walk.enabled=false;
            StoryInventory.CollectHouseKeys();m.Step(m.Targets.First(t=>t.Kind==HouseCleaningKind.Door),true,false,.01f);m.FrontDoor.Tick(1);
            walk.RestorePose(new Vector3(-.85f,.15f,-4.05f),0,0);
            camera.transform.LookAt(new Vector3(2.1f,.52f,-2.9f));Shot(camera,"Arrival-hall");
            walk.RestorePose(new Vector3(3.9f,.15f,3.48f),0,0);
            camera.transform.LookAt(new Vector3(5.0f,.76f,4.94f));Shot(camera,"Arrival-dining");
            walk.RestorePose(new Vector3(0,-3.88f,-1.65f),0,0);
            camera.transform.LookAt(new Vector3(0,-3.38f,.62f));Shot(camera,"Arrival-cellar");
            walk.RestorePose(new Vector3(-.65f,.15f,-4.30f),0,0);camera.transform.LookAt(new Vector3(-1.63f,1,-3.1f));Shot(camera,"Console-no-note");
            walk.RestorePose(new Vector3(1.65f,.15f,2.35f),180,0);camera.transform.LookAt(new Vector3(.85f,.8f,1.55f));Shot(camera,"Utility-tools");
            foreach(var t in m.Targets.Where(t=>t.Kind==HouseCleaningKind.Broom||t.Kind==HouseCleaningKind.Mop))m.Step(t,true,false,.01f);
            var dust=m.Targets.First(t=>t.Id=="dust-1");
            walk.RestorePose(new Vector3(-1.2f,.15f,-1.6f),0,0);camera.transform.LookAt(dust.transform.position);Physics.SyncTransforms();
            Shot(camera,"Floor-before");m.Step(dust,false,true,1);
            var vm=camera.GetComponent<EpisodeViewmodel>();for(int i=0;i<20;i++)vm.Animate(HouseCleaningKind.Dust,true,false,.05f,dust.transform.position);
            Shot(camera,"Floor-wiping");
            m.AddWetFootprints();walk.RestorePose(new Vector3(-.9f,.15f,-2.6f),180,0);camera.transform.LookAt(new Vector3(-.1f,.08f,-3.65f));
            vm.Animate(null,false,true,1);Shot(camera,"Wet-footprints");
            var shader=Resources.Load<Shader>("EpisodeDirt");if(shader==null||!shader.isSupported)throw new System.Exception("Dirt shader unsupported");
            Debug.Log("EPISODE_VISUAL_CHECK_PASSED: tools, floor wipe, wet footprints rendered with runtime lighting");EditorApplication.Exit(0);
        }
        catch(System.Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
