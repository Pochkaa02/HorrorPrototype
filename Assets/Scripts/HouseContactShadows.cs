using UnityEngine;

// Мягкое затенение в местах соприкосновения мебели, стен и пола.
[RequireComponent(typeof(Camera))]
public sealed class HouseContactShadows : MonoBehaviour
{
    Material contact;

    void OnEnable()
    {
        var shader = Resources.Load<Shader>("Restoration/Contact");
        if (shader == null || !shader.isSupported) return;
        GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
        contact = new Material(shader);
    }

    [ImageEffectOpaque]
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (contact == null)
            Graphics.Blit(source, destination);
        else
            Graphics.Blit(source, destination, contact);
    }

    void OnDisable()
    {
        if (contact != null) Destroy(contact);
    }
}
