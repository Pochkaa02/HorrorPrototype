using System.Collections.Generic;
using UnityEngine;

public sealed class DeskWallPosters : MonoBehaviour
{
    private readonly List<Material> materials = new List<Material>();
    private void Start()
    {
        var room = GameObject.Find("Study");
        if (room == null || GameObject.Find("Wall posters") != null)
            return;
        var root = new GameObject("Wall posters").transform;
        root.SetParent(room.transform, false);
        Add(root, 3, new Vector3(-0.82f, 1.98f, 0.697f), 1.05f, 0f, -2f);
    }

    private void Add(Transform root, int number, Vector3 position, float height, float yaw, float tilt)
    {
        var texture = Resources.Load<Texture2D>($"Posters/Poster-{number:00}");
        if (texture == null)
        {
            Debug.LogError($"Poster {number} is missing.");
            return;
        }

        var material = new Material(Shader.Find("Standard"));
        material.mainTexture = texture;
        material.SetFloat("_Mode", 1);
        material.SetFloat("_Cutoff", 0.15f);
        material.SetFloat("_Glossiness", 0.05f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.renderQueue = 2450;
        materials.Add(material);
        var poster = GameObject.CreatePrimitive(PrimitiveType.Quad);
        poster.name = $"Poster {number:00}";
        poster.transform.SetParent(root, false);
        poster.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, tilt));
        poster.transform.localScale = new Vector3(height * texture.width / texture.height, height, 1);
        poster.GetComponent<Renderer>().sharedMaterial = material;
        Destroy(poster.GetComponent<Collider>());
    }

    private void OnDestroy()
    {
        foreach (var material in materials)
            Destroy(material);
    }
}
