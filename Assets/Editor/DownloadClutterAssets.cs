using System;
using System.IO;
using System.Net;
using UnityEditor;
using UnityEngine;

// Runs only from the menu. Downloads on the calling thread; never edits a scene.
public static class DownloadClutterAssets
{
    [Serializable] private class FileInfo { public string url; }
    [Serializable] private class Formats { public FileInfo fbx; public FileInfo jpg; public FileInfo png; }
    [Serializable] private class Resolutions { public Formats low; }
    [Serializable] private class Files { public Resolutions fbx; public Resolutions Diffuse; public Resolutions diff; }

    [MenuItem("Mother House/Assets/Download clutter models (Poly Haven)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        string[] names = { "cardboard_box_01", "decorative_book_set_01", "spray_paint_bottles_02" };
        int completed = 0;
        try
        {
            Directory.CreateDirectory("Assets/Resources/ClutterModels");
            foreach (string name in names)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Powered by Poly Haven", "Скачивание: " + name, completed / (float)names.Length)) break;
                try
                {
                    string json = System.Text.Encoding.UTF8.GetString(Get("https://api.polyhaven.com/files/" + name));
                    var files = JsonUtility.FromJson<Files>(System.Text.RegularExpressions.Regex.Replace(json, "\"1k\"\\s*:", "\"low\":"));
                    string modelUrl = files.fbx?.low?.fbx?.url;
                    if (string.IsNullOrEmpty(modelUrl)) throw new InvalidOperationException("В API отсутствует FBX 1k: " + name);
                    string dir = "Assets/Art/DownloadedClutter/" + name;
                    Directory.CreateDirectory(dir);
                    Save(modelUrl, dir + "/" + name + ".fbx");
                    var colors = files.Diffuse?.low ?? files.diff?.low;
                    string colorUrl = colors?.jpg?.url ?? colors?.png?.url;
                    if (string.IsNullOrEmpty(colorUrl)) throw new InvalidOperationException("В API отсутствует цветовая текстура 1k: " + name);
                    string texturePath = dir + "/Color" + Path.GetExtension(new Uri(colorUrl).AbsolutePath);
                    Save(colorUrl, texturePath);
                    File.WriteAllText(dir + "/SOURCE.txt", "Powered by Poly Haven\nhttps://polyhaven.com/a/" + name + "\nLicense: CC0\n");
                    AssetDatabase.Refresh();
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/" + name + ".fbx");
                    if (source == null) throw new InvalidOperationException("Unity не импортировал FBX: " + name);
                    string matPath = dir + "/Clutter.mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (material == null)
                    {
                        material = new Material(Shader.Find("Standard"));
                        AssetDatabase.CreateAsset(material, matPath);
                    }
                    material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                    material.SetFloat("_Glossiness", .15f);
                    EditorUtility.SetDirty(material);
                    // Preview scene keeps the open scene and its Undo history untouched.
                    var preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
                    try
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, preview);
                        foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                        {
                            var materials = renderer.sharedMaterials;
                            for (int i = 0; i < materials.Length; i++) materials[i] = material;
                            renderer.sharedMaterials = materials;
                        }
                        PrefabUtility.SaveAsPrefabAsset(instance, "Assets/Resources/ClutterModels/" + name + ".prefab");
                    }
                    finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview); }
                    completed++;
                }
                catch (Exception exception) { Debug.LogError("Не удалось загрузить " + name + ": " + exception.Message); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Poly Haven: подготовлено моделей " + completed + "/" + names.Length + ". Сцена не изменена. Подробности ошибок — в Console.");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    private static byte[] Get(string url)
    {
        var uri = new Uri(url);
        if (uri.Scheme != "https" || !(uri.Host == "api.polyhaven.com" || uri.Host == "dl.polyhaven.org" || uri.Host.EndsWith(".polyhaven.com", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Неожиданный адрес загрузки: " + uri.Host);
#pragma warning disable SYSLIB0014
        var request = (HttpWebRequest)WebRequest.Create(uri);
#pragma warning restore SYSLIB0014
        request.UserAgent = "MotherHouse-ClutterImporter/1.0 (Powered by Poly Haven)";
        request.Timeout = 30000;
        request.ReadWriteTimeout = 30000;
        using (var response = request.GetResponse())
        using (var input = response.GetResponseStream())
        using (var output = new MemoryStream())
        {
            input.CopyTo(output);
            return output.ToArray();
        }
    }

    private static void Save(string url, string path)
    {
        var bytes = Get(url);
        File.WriteAllBytes(path, bytes);
    }
}
