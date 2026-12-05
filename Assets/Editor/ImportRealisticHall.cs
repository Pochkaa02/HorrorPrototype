using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
public static class ImportRealisticHall
{
    [MenuItem("Mother House/Assets/Import realistic hall")]
    public static void Run()
    {
        string root="Assets/Art/RealisticHall";
        Directory.CreateDirectory("Assets/Resources/HallMaterials");AssetDatabase.Refresh();
        foreach(string path in Directory.GetFiles(root,"*.jpg",SearchOption.AllDirectories))
        {
            var ti=(TextureImporter)AssetImporter.GetAtPath(path);
            ti.maxTextureSize=2048;ti.anisoLevel=8;
            if(path.Contains("Normal"))ti.textureType=TextureImporterType.NormalMap;
            if(path.Contains("Rough")||path.Contains("Metal"))ti.sRGBTexture=false;
            ti.SaveAndReimport();
        }
        foreach(string path in Directory.GetFiles(root,"MetallicSmoothness.png",SearchOption.AllDirectories))
        {
            var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.sRGBTexture=false;ti.SaveAndReimport();
        }
        foreach(string name in new[]{"PlasterColor","PlasterNormal","PlasterRough"})
        {
            string target="Assets/Resources/HallMaterials/"+name+".jpg";
            if(!File.Exists(target))AssetDatabase.CopyAsset(root+"/"+name+".jpg",target);
        }
        foreach(string name in new[]{"ClassicConsole_01","modern_ceiling_lamp_01"})
        {
            string dir=root+"/"+name;
            var model=(ModelImporter)AssetImporter.GetAtPath(dir+"/"+name+".fbx");model.isReadable=true;model.SaveAndReimport();
            var instance=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(dir+"/"+name+".fbx"));
            var material=new Material(Shader.Find("Standard"));material.name=name+" PBR";
            material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"/Color.jpg");
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"/Normal.jpg"));material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_BumpScale",.55f);material.SetFloat("_Glossiness",name.Contains("lamp")?.32f:.22f);
            material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"/MetallicSmoothness.png"));
            material.EnableKeyword("_METALLICGLOSSMAP");
            string mp=dir+"/PBR.mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(mp);
            if(existing!=null){EditorUtility.CopySerialized(material,existing);Object.DestroyImmediate(material);material=existing;}else AssetDatabase.CreateAsset(material,mp);
            foreach(var r in instance.GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=Enumerable.Repeat(material,r.sharedMaterials.Length).ToArray();
            string prefab=name.Contains("Console")?"HallConsole":"HallCeilingLamp";
            PrefabUtility.SaveAsPrefabAsset(instance,"Assets/Resources/HouseModels/"+prefab+".prefab");Object.DestroyImmediate(instance);
        }
        AssetDatabase.SaveAssets();Debug.Log("REALISTIC_HALL_IMPORTED");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
