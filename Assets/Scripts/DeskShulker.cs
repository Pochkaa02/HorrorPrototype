using UnityEngine;

public sealed class DeskShulker : MonoBehaviour
{
    private Material shell, head, eyes;
    private Texture2D pixels;
    public static void Install()
    {
        if (GameObject.Find("Minecraft shulker") != null)
            return;
        var toy = new GameObject("Minecraft shulker");
        toy.transform.SetParent(GameObject.Find("Desk Props").transform, false);
        toy.transform.localPosition = new Vector3(-0.54f, 0.805f, 0.29f);
        toy.transform.localRotation = Quaternion.Euler(0, -12, 0);
        toy.AddComponent<DeskShulker>().Build();
    }

    private void Build()
    {
        pixels = new Texture2D(16, 16, TextureFormat.RGB24, false);
        pixels.name = "Shulker pixel shell";
        pixels.filterMode = FilterMode.Point;
        pixels.wrapMode = TextureWrapMode.Repeat;
        var random = new System.Random(64);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float variation = (float)random.NextDouble() * 0.13f;
                float border = x == 0 || y == 0 || x == 15 || y == 15 ? -0.10f : 0;
                if (x == 2 || y == 2 || x == 13 || y == 13)
                    border += 0.07f;
                pixels.SetPixel(x, y, new Color(0.43f + variation + border, 0.29f + variation + border, 0.49f + variation + border));
            }

        pixels.Apply();
        shell = MakeMaterial(Color.white);
        shell.mainTexture = pixels;
        head = MakeMaterial(new Color(0.83f, 0.83f, 0.63f));
        eyes = MakeMaterial(new Color(0.08f, 0.07f, 0.10f));
        Box("Lower purple shell", new Vector3(0, .035f, 0), new Vector3(.18f, .07f, .18f), shell);
        Box("Lower shell rim", new Vector3(0, .07f, 0), new Vector3(.19f, .016f, .19f), shell);
        Box("Shulker head", new Vector3(0, .11f, -.006f), new Vector3(.10f, .075f, .10f), head);
        Box("Left eye", new Vector3(-.024f, .115f, -.057f), new Vector3(.014f, .024f, .003f), eyes);
        Box("Right eye", new Vector3(.024f, .115f, -.057f), new Vector3(.014f, .024f, .003f), eyes);
        Box("Raised shell lid", new Vector3(0, .182f, 0), new Vector3(.18f, .07f, .18f), shell);
        Box("Upper shell rim", new Vector3(0, .148f, 0), new Vector3(.19f, .016f, .19f), shell);
    }

    private static Material MakeMaterial(Color color)
    {
        var material = new Material(Shader.Find("Standard"));
        material.color = color;
        material.SetFloat("_Glossiness", 0.05f);
        return material;
    }

    private void Box(string name, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    private void OnDestroy()
    {
        if (shell != null)
            Destroy(shell);
        if (head != null)
            Destroy(head);
        if (eyes != null)
            Destroy(eyes);
        if (pixels != null)
            Destroy(pixels);
    }
}
