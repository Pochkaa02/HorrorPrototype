using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class ImportHouseAssets
{
    [MenuItem("Mother House/Assets/Import downloaded models")]
    public static void Run()
    {
        Directory.CreateDirectory("Assets/Resources/HouseModels");
        AssetDatabase.Refresh();
        foreach (string dir in Directory.GetDirectories("Assets/Art/DownloadedHouse"))
        {
            string file = Directory.GetFiles(dir, "*.obj").FirstOrDefault();
            if (file == null) continue;
            file = file.Replace('\\', '/');
            var importer = (ModelImporter)AssetImporter.GetAtPath(file);
            importer.isReadable = true;
            importer.SaveAndReimport();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            var instance = Object.Instantiate(source);
            instance.name = Path.GetFileName(dir);
            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string name = materials[i] != null ? materials[i].name : renderer.name + "_pbr";
                    string path = dir + "/" + name + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(Shader.Find("Standard"));
                        material.name = name;
                        string stem = name.Replace("_pbr", "");
                        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + stem + "_basecolor.jpg");
                        material.mainTexture = texture;
                        material.SetFloat("_Glossiness", .18f);
                        if (name.Contains("pane"))
                        {
                            material.color = new Color(.43f,.61f,.66f,.35f);
                            material.SetFloat("_Mode",3);
                            material.SetInt("_SrcBlend",5); material.SetInt("_DstBlend",10);
                            material.SetInt("_ZWrite",0); material.EnableKeyword("_ALPHABLEND_ON");
                            material.renderQueue=3000;
                        }
                        AssetDatabase.CreateAsset(material, path);
                    }
                    if (instance.name == "modular-roof-segment") material.color=new Color(.22f,.25f,.27f);
                    EditorUtility.SetDirty(material);
                    materials[i] = material;
                }
                renderer.sharedMaterials = materials;
            }
            // OBJ imports merge objects; split submeshes so door leaves retain hinges.
            if (instance.name == "double-door")
            {
                foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
                {
                    var original = filter.sharedMesh;
                    var renderer = filter.GetComponent<MeshRenderer>();
                    for(int sub=0;sub<original.subMeshCount;sub++)
                    {
                        var indices=original.GetTriangles(sub);
                        var unique=indices.Distinct().ToArray();
                        var map=new Dictionary<int,int>();for(int k=0;k<unique.Length;k++)map[unique[k]]=k;
                        string partName=renderer.sharedMaterials[sub].name.Replace("_pbr", "").Replace("_mat_x", "");
                        var mesh=new Mesh {name=partName};
                        mesh.vertices=unique.Select(k=>original.vertices[k]).ToArray();
                        mesh.normals=unique.Select(k=>original.normals[k]).ToArray();
                        mesh.uv=unique.Select(k=>original.uv[k]).ToArray();
                        mesh.triangles=indices.Select(k=>map[k]).ToArray();mesh.RecalculateBounds();
                        string meshPath="Assets/Resources/HouseModels/"+partName+".asset";
                        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                        if(existing!=null){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}
                        else AssetDatabase.CreateAsset(mesh,meshPath);
                        var part=new GameObject(partName);part.transform.SetParent(filter.transform.parent,false);
                        part.AddComponent<MeshFilter>().sharedMesh=mesh;
                        part.AddComponent<MeshRenderer>().sharedMaterial=renderer.sharedMaterials[sub];
                    }
                    Object.DestroyImmediate(filter.gameObject);
                }
            }
            PrefabUtility.SaveAsPrefabAsset(instance,"Assets/Resources/HouseModels/" + instance.name + ".prefab");
            Object.DestroyImmediate(instance);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("HOUSE_MODELS_IMPORTED");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
