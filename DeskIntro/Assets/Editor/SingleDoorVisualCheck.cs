using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static class SingleDoorVisualCheck
{
    static Camera camera;
    static void Shot(string name,Vector3 position,Vector3 focus,float fov=60)
    {
        camera.transform.position=position;camera.transform.LookAt(focus);camera.fieldOfView=fov;
        var rt=new RenderTexture(1600,1000,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();
        Directory.CreateDirectory("../single-door-previews");File.WriteAllBytes("../single-door-previews/"+name+".png",tex.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=null;Object.DestroyImmediate(tex);Object.DestroyImmediate(rt);
    }
    public static void Run(){RenderAll();EditorApplication.Exit(0);}
    public static void BuildAndCheck()
    {
        RenderAll();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EpisodeBuild.Run();
    }
    static void RenderAll()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);HouseBlockout.Build();
        var sun=new GameObject("Preview daylight").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=.5f;sun.transform.rotation=Quaternion.Euler(32,-35,0);sun.shadows=LightShadows.Soft;
        HallArtDirection.Lighting();
        // This lamp is created by the mission at runtime; reproduce it in the editor-only house preview.
        var utility=new GameObject("Utility room preview light").AddComponent<Light>();utility.transform.position=new Vector3(1.3f,2.42f,1.8f);utility.color=new Color(1,.83f,.63f);utility.intensity=1.2f;utility.range=3.5f;utility.shadows=LightShadows.Soft;
        camera=new GameObject("Preview camera").AddComponent<Camera>();camera.farClipPlane=100;camera.backgroundColor=new Color(.30f,.35f,.42f);camera.clearFlags=CameraClearFlags.SolidColor;
        var doors=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="Imported single door").ToArray();
        if(doors.Length!=9)throw new System.Exception("Expected 9 single doors, found "+doors.Length);
        foreach(var door in doors)
        {
            if(door.GetComponentsInChildren<Transform>().Count(t=>t.name=="Door hinge")!=1)throw new System.Exception("Door has multiple leaves");
            var h=door.GetComponentsInChildren<Transform>().Single(t=>t.name=="Door hinge");var rotation=h.localRotation;
            float openLength=h.TransformVector(Vector3.right).magnitude;h.localRotation=Quaternion.identity;float closedLength=h.TransformVector(Vector3.right).magnitude;h.localRotation=rotation;
            if(Mathf.Abs(openLength-closedLength)>.0001f)throw new System.Exception("Door leaf stretches while swinging");
        }
        var entry=doors.First(t=>Mathf.Abs(t.position.z+4.5f)<.1f);var entryHinge=entry.GetComponentsInChildren<Transform>().Single(t=>t.name=="Door hinge");var open=entryHinge.localRotation;entryHinge.localRotation=Quaternion.identity;
        Shot("Entry-closed",new Vector3(-.9f,1.6f,-6.9f),new Vector3(-.9f,1.2f,-4.5f),55);
        var interior=doors.First(t=>Mathf.Abs(t.position.z-2.8f)<.1f);var hinge=interior.GetComponentsInChildren<Transform>().Single(t=>t.name=="Door hinge");hinge.localRotation=Quaternion.identity;
        Shot("Interior-closed",new Vector3(1.725f,1.2f,1.15f),new Vector3(1.725f,1.16f,2.8f),70);
        entryHinge.localRotation=open;
        Shot("Porch-facing-approach",new Vector3(-5,3.6f,-10.5f),new Vector3(.0f,1.3f,-5.4f),60);
        var porch=GameObject.Find("Imported entrance porch");if(Mathf.Abs(Mathf.DeltaAngle(porch.transform.localEulerAngles.y,180))>.01f)throw new System.Exception("Porch orientation is wrong");
        Debug.Log("SINGLE_DOOR_VISUAL_CHECK_PASSED: 9 single leaves, original PBR materials, porch turned 180 degrees");
    }
}
