using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class DeskVhsEffect : MonoBehaviour
{
    [SerializeField]
    private Shader shader;
    [SerializeField, Range(0f, 1f)]
    private float intensity = 0.75f;
    private static readonly int Intensity = Shader.PropertyToID("_Intensity");
    private static readonly int Vision = Shader.PropertyToID("_Vision");
    private HouseCleaningMission house;
    private Material material;

    private void Awake()
    {
        house = GetComponent<HouseCleaningMission>();
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (intensity <= 0f || shader == null || !shader.isSupported)
        {
            Graphics.Blit(source, destination);
            return;
        }

        if (material == null)
            material = new Material(shader)
            {hideFlags = HideFlags.HideAndDontSave};
        material.SetFloat(Intensity, intensity);
        if (house != null && house.Director != null)
        {
            var director = house.Director;
            material.SetVector(Vision, new Vector4(director.VisionTension, director.VisionTime, 0, 0));
        }
        Graphics.Blit(source, destination, material);
    }

    private void OnDisable()
    {
        if (material == null)
            return;
        Destroy(material);
        material = null;
    }
}
