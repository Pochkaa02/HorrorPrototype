using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public sealed class PhoneNotifications : MonoBehaviour
{
    [SerializeField]
    private IntroShot shot;
    [SerializeField]
    private Texture2D[] arrivals;
    [SerializeField, Min(0.05f)]
    private float slideSeconds = 0.55f;
    private static readonly float[] ArrivalProgress = {0.23f, 0.72f};
    private static readonly int MainTexture = Shader.PropertyToID("_MainTex");
    private static readonly int IncomingTexture = Shader.PropertyToID("_IncomingTex");
    private static readonly int Alert = Shader.PropertyToID("_Alert");
    private static readonly int Slide = Shader.PropertyToID("_Slide");
    private MeshRenderer display;
    private MaterialPropertyBlock properties;
    private Texture initialFeed;
    private int displayed;
    private int incoming;
    private float slideElapsed;
    private float alertRemaining;
    private void OnEnable()
    {
        display = GetComponent<MeshRenderer>();
        initialFeed = display.sharedMaterial != null ? display.sharedMaterial.mainTexture : null;
        if (initialFeed == null && arrivals != null)
            foreach (var texture in arrivals)
                if (texture != null)
                {
                    initialFeed = texture;
                    break;
                }

        if (initialFeed == null)
            initialFeed = Texture2D.blackTexture;
        properties = new MaterialPropertyBlock();
        display.GetPropertyBlock(properties);
        displayed = 0;
        incoming = 0;
        alertRemaining = 0f;
        SetFeed(initialFeed, initialFeed, 0f, 0f);
    }

    private float afterIntro;
    private void Update()
    {
        if (shot == null || arrivals == null)
            return;
        int due = incoming;
        int count = Mathf.Min(arrivals.Length, ArrivalProgress.Length);
        if (shot.Progress < 1f)
        {
            while (due < count && shot.SceneProgress >= ArrivalProgress[due])
                due++;
        }
        else
        {
            afterIntro += Time.deltaTime;
            due = count;
            if (afterIntro >= 18f) due++;
            if (afterIntro >= 58f) due++;
            due = Mathf.Min(due, arrivals.Length);
        }
        if (due > incoming)
        {
            displayed = due - 1;
            incoming = due;
            slideElapsed = 0f;
            alertRemaining = 3.6f;
        }

        if (displayed == incoming && alertRemaining <= 0f)
            return;
        alertRemaining = Mathf.Max(0f, alertRemaining - Time.deltaTime);
        float alert = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(alertRemaining / 0.65f));
        slideElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(slideElapsed / slideSeconds);
        if (progress >= 1f)
        {
            displayed = incoming;
            SetFeed(Feed(displayed), Feed(displayed), 0f, alert);
            return;
        }

        float eased = 1f - Mathf.Pow(1f - progress, 3f);
        SetFeed(Feed(displayed), Feed(incoming), eased, alert);
    }

    private void OnDisable()
    {
        if (display != null)
            SetFeed(initialFeed, initialFeed, 0f, 0f);
    }

    private Texture Feed(int index)
    {
        if (index <= 0 || arrivals == null || arrivals.Length == 0)
            return initialFeed;
        var texture = arrivals[Mathf.Clamp(index - 1, 0, arrivals.Length - 1)];
        return texture != null ? texture : initialFeed;
    }

    private void SetFeed(Texture current, Texture next, float progress, float alert)
    {
        if (current != null)
            properties.SetTexture(MainTexture, current);
        if (next != null)
            properties.SetTexture(IncomingTexture, next);
        properties.SetFloat(Slide, progress);
        properties.SetFloat(Alert, alert);
        display.SetPropertyBlock(properties);
    }
}
