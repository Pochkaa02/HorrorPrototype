using UnityEditor;
using UnityEngine;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class ImportSingleDoors
{
    [Serializable] sealed class Data {public string kind;public float[] hinge;public Mat[] materials;public Part[] parts;}
    [Serializable] sealed class Mat {public string name,albedo,normal,packed,ao;public float[] color;public float metal,smooth,bump;}
    [Serializable] sealed class Part {public string name;public bool frame;public int material;public float[] vertices,normals,uv;public int[] triangles;}
    static Vector3 V(float[] a,int i=0)=>new Vector3(a[i],a[i+1],a[i+2]);
    static T Asset<T>(T value,string path) where T:UnityEngine.Object
    {
        var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(existing==null){AssetDatabase.CreateAsset(value,path);return value;}
        EditorUtility.CopySerialized(value,existing);UnityEngine.Object.DestroyImmediate(value);return existing;
    }
    [MenuItem("Mother House/Assets/Import single doors")]
    public static void Run()
    {
        AssetDatabase.Refresh();
        foreach(string kind in new[]{"Entry","Interior"})
        {
            string dir="Assets/Art/SingleDoors/"+kind;
            var data=JsonUtility.FromJson<Data>(File.ReadAllText(dir+"/unity-door-data.json"));
            foreach(string path in Directory.GetFiles(dir).Where(p=>p.EndsWith(".png")||p.EndsWith(".jpg")))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.maxTextureSize=2048;importer.anisoLevel=8;
                string file=Path.GetFileName(path);
                if(data.materials.Any(m=>m.normal==file)){importer.textureType=TextureImporterType.NormalMap;importer.sRGBTexture=false;}
                else if(data.materials.Any(m=>m.packed==file||m.ao==file)){importer.sRGBTexture=false;}
                importer.SaveAndReimport();
            }
            var materials=new List<Material>();
            foreach(var source in data.materials)
            {
                var m=new Material(Shader.Find("Standard")){name=source.name,color=new Color(source.color[0],source.color[1],source.color[2],source.color[3])};
                if(!string.IsNullOrEmpty(source.albedo))m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"/"+source.albedo);
                if(!string.IsNullOrEmpty(source.normal)){m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"/"+source.normal));m.SetFloat("_BumpScale",source.bump);m.EnableKeyword("_NORMALMAP");}
                if(!string.IsNullOrEmpty(source.packed)){m.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"/"+source.packed));m.SetFloat("_GlossMapScale",1);m.EnableKeyword("_METALLICGLOSSMAP");}
                else {m.SetFloat("_Metallic",source.metal);m.SetFloat("_Glossiness",source.smooth);}
                if(!string.IsNullOrEmpty(source.ao))m.SetTexture("_OcclusionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"/"+source.ao));
                materials.Add(Asset(m,dir+"/Material-"+materials.Count+".mat"));
            }
            Directory.CreateDirectory(dir+"/Meshes");AssetDatabase.Refresh();
            var root=new GameObject(kind+" single door");
            var frame=new GameObject("Door frame").transform;frame.SetParent(root.transform,false);
            var hinge=new GameObject("Door hinge").transform;hinge.SetParent(root.transform,false);hinge.localPosition=V(data.hinge);
            var frameBounds=new Dictionary<string,Bounds>();var leafBounds=new Bounds();bool first=true;
            for(int index=0;index<data.parts.Length;index++)
            {
                var part=data.parts[index];var vertices=new Vector3[part.vertices.Length/3];var normals=new Vector3[vertices.Length];var uv=new Vector2[vertices.Length];
                for(int i=0;i<vertices.Length;i++){vertices[i]=V(part.vertices,i*3)-(part.frame?Vector3.zero:hinge.localPosition);normals[i]=V(part.normals,i*3);uv[i]=new Vector2(part.uv[i*2],part.uv[i*2+1]);}
                var mesh=new Mesh{name=part.name,vertices=vertices,normals=normals,uv=uv,triangles=part.triangles};mesh.RecalculateBounds();mesh.RecalculateTangents();
                mesh=Asset(mesh,dir+"/Meshes/Part-"+index+".asset");
                var obj=new GameObject(part.name);obj.transform.SetParent(part.frame?frame:hinge,false);obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=materials[part.material];
                if(part.frame)
                {if(frameBounds.TryGetValue(part.name,out var b)){b.Encapsulate(mesh.bounds);frameBounds[part.name]=b;}else frameBounds.Add(part.name,mesh.bounds);}
                else {if(first){leafBounds=mesh.bounds;first=false;}else leafBounds.Encapsulate(mesh.bounds);}
                if(part.name.StartsWith("Latch"))
                {
                    // The downloaded assembly has one hardware set. Mirror that original set onto the rear face.
                    var backVertices=new Vector3[vertices.Length];var backNormals=new Vector3[vertices.Length];
                    for(int i=0;i<vertices.Length;i++)
                    {
                        var world=V(part.vertices,i*3);world.z=-world.z;backVertices[i]=world-hinge.localPosition;
                        var n=V(part.normals,i*3);n.z=-n.z;backNormals[i]=n;
                    }
                    var triangles=(int[])part.triangles.Clone();for(int i=0;i<triangles.Length;i+=3){int v=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=v;}
                    var back=new Mesh{name=part.name+" rear",vertices=backVertices,normals=backNormals,uv=uv,triangles=triangles};back.RecalculateBounds();back.RecalculateTangents();
                    back=Asset(back,dir+"/Meshes/Rear-"+index+".asset");
                    var rear=new GameObject(part.name+" rear");rear.transform.SetParent(hinge,false);rear.AddComponent<MeshFilter>().sharedMesh=back;rear.AddComponent<MeshRenderer>().sharedMaterial=materials[part.material];
                    leafBounds.Encapsulate(back.bounds);
                }
            }
            foreach(var pair in frameBounds)
            {
                var c=new GameObject("Frame collision — "+pair.Key);c.transform.SetParent(frame,false);var box=c.AddComponent<BoxCollider>();box.center=pair.Value.center;box.size=Vector3.Max(pair.Value.size,Vector3.one*.004f);
            }
            var leaf=hinge.gameObject.AddComponent<BoxCollider>();leaf.center=leafBounds.center;leaf.size=Vector3.Max(leafBounds.size,Vector3.one*.01f);
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/HouseModels/Single"+kind+"Door.prefab");UnityEngine.Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();Debug.Log("SINGLE_DOORS_IMPORTED: Entry and Interior, original meshes and PBR textures, one hinge each");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
