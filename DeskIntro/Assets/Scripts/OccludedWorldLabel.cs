using UnityEngine;

[RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
public sealed class OccludedWorldLabel : MonoBehaviour
{
    Material ink;
    TextMesh label;
    public void Initialize()
    {
        label = GetComponent<TextMesh>();
        if (ink == null)
            ink = new Material(Resources.Load<Shader>("WorldLabel"));
        GetComponent<MeshRenderer>().sharedMaterial = ink;
        RefreshAtlas();
    }

    void OnEnable()
    {
        Font.textureRebuilt += Rebuilt;
    }

    void OnDisable()
    {
        Font.textureRebuilt -= Rebuilt;
    }

    void Rebuilt(Font font)
    {
        if (label != null && label.font == font)
            RefreshAtlas();
    }

    void RefreshAtlas()
    {
        if (ink != null && label != null && label.font != null)
            ink.mainTexture = label.font.material.mainTexture;
    }

    void OnDestroy()
    {
        if (ink != null)
            Destroy(ink);
    }
}
