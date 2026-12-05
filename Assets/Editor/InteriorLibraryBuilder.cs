using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Builds ready-to-place Standard/PBR prefabs without opening or modifying a scene.
public static class InteriorLibraryBuilder
{
    public const string Root = "Assets/Art/InteriorLibrary";
    public const string Prefabs = Root + "/Prefabs";
#pragma warning disable 0649
    [Serializable] sealed class Catalog { public Entry[] assets; }
    [Serializable] sealed class Entry { public string id, category, name; }
    [Serializable] sealed class MaterialList { public MaterialData[] materials; public Binding[] bindings; }
    [Serializable] sealed class Binding { public string name; public string[] materials; }
    [Serializable] sealed class MaterialData
    {
        public string name, albedo, normal, arm, ao, alphaMode;
        public float[] color;
        public float metallic, roughness, alphaCutoff;
        public bool doubleSided;
    }
#pragma warning restore 0649
    [Serializable] sealed class Report
    {
        public int expected, imported, materialCount;
        public List<string> failures = new List<string>();
        public List<string> verified = new List<string>();
    }

    [MenuItem("Mother House/Assets/Interior Library/Build or update prefabs")]
    public static void Build()
    {
        if (!File.Exists(Root + "/catalog.json"))
            throw new FileNotFoundException("Сначала скачай библиотеку: Tools/download_interiors.py");
        var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(Root + "/catalog.json"));
        var report = new Report { expected = catalog.assets.Length };
        Directory.CreateDirectory(Prefabs);
        AssetDatabase.Refresh();
        try
        {
            foreach (var entry in catalog.assets)
            {
                EditorUtility.DisplayProgressBar("Interior Library", entry.name,
                    (float)(report.imported + report.failures.Count) / report.expected);
                try
                {
                    BuildOne(entry, report);
                    report.imported++;
                    report.verified.Add(entry.id);
                }
                catch (Exception e)
                {
                    report.failures.Add(entry.id + ": " + e.Message);
                    Debug.LogError("INTERIOR_ASSET_FAILED " + entry.id + ": " + e);
                }
            }
            AssetDatabase.SaveAssets();
        }
        finally { EditorUtility.ClearProgressBar(); }
        File.WriteAllText(Root + "/import-report.json", JsonUtility.ToJson(report, true));
        AssetDatabase.Refresh();
        if (report.failures.Count > 0)
            throw new InvalidOperationException("Interior Library: " + report.failures.Count + " model(s) failed; see import-report.json.");
        Debug.Log("INTERIOR_LIBRARY_READY " + report.imported + " prefabs, " + report.materialCount + " materials");
    }

    public static void BuildBatch()
    {
        try { Build(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    [MenuItem("Mother House/Assets/Interior Library/Open prefab library")]
    public static void OpenPrefabs()
    {
        var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(Prefabs);
        if (folder == null) { Debug.LogWarning("Сначала выбери Mother House → Assets → Interior Library → Build or update prefabs."); return; }
        Selection.activeObject = folder;
        EditorGUIUtility.PingObject(folder);
    }

    static void BuildOne(Entry entry, Report report)
    {
        string dir = Root + "/" + entry.category + "/" + entry.id;
        var data = JsonUtility.FromJson<MaterialList>(File.ReadAllText(dir + "/materials.json"));
        if (data.materials == null || data.materials.Length == 0) throw new InvalidDataException("No PBR materials.");
        string matDir = dir + "/UnityMaterials";
        Directory.CreateDirectory(matDir);
        AssetDatabase.Refresh();
        var materials = new Dictionary<string, Material>();
        foreach (var item in data.materials)
        {
            string safeName = string.Concat(item.name.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_'));
            var mat = new Material(Shader.Find("Standard")) { name = item.name };
            mat.color = item.color != null && item.color.Length == 4
                ? new Color(item.color[0], item.color[1], item.color[2], item.color[3]) : Color.white;
            mat.mainTexture = Texture(dir, item.albedo, false, true);
            if (!string.IsNullOrEmpty(item.albedo) && mat.mainTexture == null) throw new InvalidDataException("Missing albedo " + item.albedo);
            var normal = Texture(dir, item.normal, true, false);
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (!string.IsNullOrEmpty(item.arm))
            {
                string packed = PackMetallic(dir, item, matDir + "/" + safeName + "_MetallicSmoothness.png");
                mat.SetTexture("_MetallicGlossMap", Texture(matDir, Path.GetFileName(packed), false, false));
                mat.SetFloat("_GlossMapScale", 1);
                mat.EnableKeyword("_METALLICGLOSSMAP");
            }
            else
            {
                mat.SetFloat("_Metallic", item.metallic);
                mat.SetFloat("_Glossiness", 1 - item.roughness);
            }
            var ao = Texture(dir, item.ao, false, false);
            if (ao != null) mat.SetTexture("_OcclusionMap", ao);
            mat.doubleSidedGI = item.doubleSided;
            if (item.alphaMode == "MASK")
            {
                mat.SetFloat("_Mode", 1); mat.SetFloat("_Cutoff", item.alphaCutoff);
                mat.EnableKeyword("_ALPHATEST_ON"); mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = 2450;
            }
            else if (item.alphaMode == "BLEND")
            {
                mat.SetFloat("_Mode", 3); mat.SetInt("_SrcBlend", 1); mat.SetInt("_DstBlend", 10);
                mat.SetInt("_ZWrite", 0); mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.SetOverrideTag("RenderType", "Transparent"); mat.renderQueue = 3000;
            }
            string matPath = matDir + "/" + safeName + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing != null)
            { EditorUtility.CopySerialized(mat, existing); UnityEngine.Object.DestroyImmediate(mat); mat = existing; }
            else AssetDatabase.CreateAsset(mat, matPath);
            EditorUtility.SetDirty(mat);
            materials[item.name] = mat;
            report.materialCount++;
        }

        string modelPath = dir + "/" + entry.id + ".fbx";
        var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer == null) throw new InvalidDataException("FBX did not import.");
        importer.importAnimation = false;
        importer.useFileScale = true;
        importer.globalScale = 1;
        importer.isReadable = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.SaveAndReimport();
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (source == null) throw new InvalidDataException("No imported model.");
        var instance = UnityEngine.Object.Instantiate(source);
        try
        {
            instance.name = entry.name;
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidDataException("Model contains no renderers.");
            int meshes = instance.GetComponentsInChildren<MeshFilter>(true).Count(m => m.sharedMesh != null && m.sharedMesh.vertexCount > 0)
                + instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(m => m.sharedMesh != null && m.sharedMesh.vertexCount > 0);
            if (meshes == 0) throw new InvalidDataException("Model contains no mesh geometry.");
            foreach (var renderer in renderers)
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string originalName = slots[i] != null ? slots[i].name : "";
                    if (!materials.TryGetValue(originalName, out var replacement))
                    {
                        string key = materials.Keys.FirstOrDefault(k => Normalize(k) == Normalize(originalName));
                        var binding = data.bindings?.FirstOrDefault(b => Normalize(b.name) == Normalize(renderer.name));
                        if (key == null && binding != null && binding.materials.Length == slots.Length)
                            key = binding.materials[i];
                        if (key != null) replacement = materials[key];
                        else if (materials.Count == 1) replacement = materials.Values.First();
                        else throw new InvalidDataException("Unknown material slot " + originalName + "; expected: " + string.Join(",", materials.Keys));
                    }
                    slots[i] = replacement;
                    if (replacement.shader == null || replacement.shader.name.Contains("InternalErrorShader"))
                        throw new InvalidDataException("Invalid material shader.");
                }
                renderer.sharedMaterials = slots;
            }
            string category = Prefabs + "/" + entry.category;
            Directory.CreateDirectory(category);
            AssetDatabase.Refresh();
            if (PrefabUtility.SaveAsPrefabAsset(instance, category + "/" + entry.id + ".prefab") == null)
                throw new IOException("Could not save prefab.");
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }
    }

    static string Normalize(string name) => name.Replace("_", "").Replace(".", "").Replace(" ", "").Replace("(Instance)", "").ToLowerInvariant();

    static Texture2D Texture(string dir, string name, bool normal, bool srgb)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string path = dir + "/" + name;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        var kind = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (importer.textureType != kind || importer.textureShape != TextureImporterShape.Texture2D || importer.sRGBTexture != srgb || importer.maxTextureSize != 1024 || importer.isReadable)
        {
            importer.textureType = kind; importer.sRGBTexture = srgb;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.maxTextureSize = 1024; importer.isReadable = false;
            importer.anisoLevel = 4; importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static string PackMetallic(string dir, MaterialData item, string output)
    {
        // glTF ARM = occlusion in R, roughness in G, metallic in B.
        // Unity Standard needs metallic in R and smoothness in A.
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        try
        {
            if (!ImageConversion.LoadImage(source, File.ReadAllBytes(dir + "/" + item.arm)))
                throw new InvalidDataException("Could not decode ARM texture.");
            var pixels = source.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                pixels[i] = new Color32((byte)Mathf.RoundToInt(p.b * item.metallic), 0, 0,
                    (byte)Mathf.RoundToInt(255 - p.g * item.roughness));
            }
            source.SetPixels32(pixels); source.Apply();
            File.WriteAllBytes(output, ImageConversion.EncodeToPNG(source));
            AssetDatabase.ImportAsset(output, ImportAssetOptions.ForceSynchronousImport);
            return output;
        }
        finally { UnityEngine.Object.DestroyImmediate(source); }
    }
}
