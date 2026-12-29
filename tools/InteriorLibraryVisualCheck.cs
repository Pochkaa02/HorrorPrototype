// Copy to Assets/Editor of the isolated QA project, then execute Run in Unity batch mode.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Collections.Generic;

public static class InteriorLibraryVisualCheck
{
    [Serializable] class Row { public string id; public float width, height, depth; public int renderers; }
    [Serializable] class Report { public List<Row> assets = new List<Row>(); }
    public static void Run()
    {
        try { InteriorLibraryBuilder.Build(); Check(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
    static void Check()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.5f, .5f, .5f);
        var camera = new GameObject("Preview Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.14f, .16f, .19f);
        camera.fieldOfView = 35; camera.nearClipPlane = .001f; camera.farClipPlane = 1000;
        var sun = new GameObject("Key").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.2f; sun.transform.rotation = Quaternion.Euler(45, -35, 0);
        var fill = new GameObject("Fill").AddComponent<Light>();
        fill.type = LightType.Directional; fill.intensity = .6f; fill.transform.rotation = Quaternion.Euler(15, 150, 0);
        var previews = new HashSet<string>(new[] { "ArmChair_01", "GothicBed_01", "Sofa_01", "GothicCabinet_01",
            "Rockingchair_01", "wooden_bookshelf_worn", "electric_stove", "vintage_microwave", "Television_01",
            "vintage_electric_kettle", "Chandelier_01", "desk_lamp_arm_01", "tea_set_01", "wine_bottles_01",
            "ornate_mirror_01", "vintage_grandfather_clock_01" });
        string output = Path.GetFullPath("../previews"); Directory.CreateDirectory(output);
        var report = new Report();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { InteriorLibraryBuilder.Prefabs }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid), id = Path.GetFileNameWithoutExtension(path);
            var obj = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var renderers = obj.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new Exception("No renderers " + id);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                foreach (var mat in renderer.sharedMaterials)
                    if (mat == null || mat.shader == null || mat.shader.name != "Standard")
                        throw new Exception("Invalid material " + id);
            }
            if (bounds.size.magnitude <= .001f || bounds.size.magnitude > 30)
                throw new Exception("Unexpected model dimensions " + id + " " + bounds.size);
            report.assets.Add(new Row { id = id, width = bounds.size.x, height = bounds.size.y, depth = bounds.size.z, renderers = renderers.Length });
            if (previews.Contains(id))
            {
                float radius = bounds.extents.magnitude;
                camera.transform.position = bounds.center + new Vector3(1, .65f, -1.2f).normalized * radius * 3.9f;
                camera.transform.LookAt(bounds.center);
                var rt = new RenderTexture(600, 600, 24) { antiAliasing = 4 };
                camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(600, 600, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 600, 600), 0, 0); tex.Apply();
                File.WriteAllBytes(output + "/" + id + ".png", tex.EncodeToPNG());
                camera.targetTexture = null; RenderTexture.active = null; rt.Release();
                UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
            }
            UnityEngine.Object.DestroyImmediate(obj);
        }
        File.WriteAllText(output + "/validation.json", JsonUtility.ToJson(report, true));
        if (report.assets.Count != 125) throw new Exception("Expected 125 prefabs; got " + report.assets.Count);
        Debug.Log("INTERIOR_VISUAL_CHECK_PASSED " + report.assets.Count);
    }
}
