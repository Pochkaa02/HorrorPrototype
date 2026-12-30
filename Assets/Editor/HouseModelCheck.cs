using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
public static class HouseModelCheck
{
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        HouseBlockout.Build(); Physics.SyncTransforms();
        var house=Object.FindFirstObjectByType<HouseBlockout>();
        if(house==null)throw new System.Exception("House did not build");
        foreach(var r in house.GetComponentsInChildren<MeshRenderer>())
            foreach(var m in r.sharedMaterials)if(m==null)throw new System.Exception("Missing material: "+r.name);
        var hinges=house.GetComponentsInChildren<Transform>().Where(t=>t.name=="Door hinge").ToArray();
        if(hinges.Length!=9 || hinges.Any(t=>t.childCount<1))throw new System.Exception("Expected nine single-leaf doors");
        int models=house.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Imported"));
        if(models<50)throw new System.Exception("Missing imported architecture");
        foreach(var z in new[]{-5.3f,-4.9f,-4.35f,-3.8f})
            if(Physics.CheckCapsule(new Vector3(-.9f,.42f,z),new Vector3(-.9f,1.55f,z),.3f))
                throw new System.Exception("Entrance obstructed at "+z);
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(45,-35,0);sun.intensity=.32f;sun.shadows=LightShadows.Soft;
        HallArtDirection.Lighting();
        var camera=new GameObject("Preview").AddComponent<Camera>();
        camera.transform.position=new Vector3(15.5f,11f,-19f);camera.transform.LookAt(new Vector3(0,2,0));
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.48f,.65f,.73f);camera.farClipPlane=200;
        var rt=new RenderTexture(1400,900,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        var image=new Texture2D(1400,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1400,900),0,0);image.Apply();
        System.IO.Directory.CreateDirectory("Previews");
        System.IO.File.WriteAllBytes("Previews/DownloadedHouse.png",image.EncodeToPNG());
        camera.transform.position=new Vector3(-.65f,1.65f,-4.30f);camera.transform.LookAt(new Vector3(-1.1f,1.45f,0));camera.fieldOfView=70;
        camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1400,900),0,0);image.Apply();
        System.IO.File.WriteAllBytes("Previews/RealisticHall.png",image.EncodeToPNG());
        Debug.Log("HOUSE_MODEL_CHECK_PASSED imported="+models);
        EditorApplication.Exit(0);
    }
}
