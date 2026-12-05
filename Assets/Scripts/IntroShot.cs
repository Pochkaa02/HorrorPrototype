using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class IntroShot : MonoBehaviour
{
    [SerializeField]
    private Transform endPose;
    [SerializeField]
    private AudioSource narration;
    [SerializeField, Min(1)]
    private float duration = 114f;
    [SerializeField, Range(0f, 0.95f)]
    private float revealProgress;
    [SerializeField, Min(0.01f)]
    private float fadeDuration = 1.6f;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private float elapsed;
    private float shotLength;
    private IntroSubtitles subtitles;
    private GUIStyle titleStyle;
    public float Progress => shotLength > 0f ? Mathf.Clamp01(elapsed / shotLength) : 0f;
    public float SceneProgress => Mathf.InverseLerp(revealProgress, 1f, Progress);
    private void Start()
    {
        subtitles = GetComponent<IntroSubtitles>();
        startPosition = transform.position;
        startRotation = transform.rotation;
        shotLength = narration != null && narration.clip != null ? narration.clip.length : duration;
        if (narration != null && narration.clip != null)
            narration.Play();
        DeskComputer.Install();
        DeskDrawer.Install();
        gameObject.AddComponent<WinterWindow>();
        gameObject.AddComponent<DeskWallPosters>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
            Skip();
    }

    public void Skip()
    {
        if (!enabled)
            return;
        if (endPose != null)
            transform.SetPositionAndRotation(endPose.position, endPose.rotation);
        elapsed = shotLength;
        if (narration != null)
            narration.Stop();
        Finish();
    }

    private void Finish()
    {
        if (GetComponent<DeskInteraction>() == null)
            gameObject.AddComponent<DeskInteraction>();
        enabled = false;
    }

    private void LateUpdate()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= shotLength)
        {
            if (endPose != null)
                transform.SetPositionAndRotation(endPose.position, endPose.rotation);
            // Keep OnGUI alive through both halves of the transition.
            if (elapsed >= shotLength + 2f * Mathf.Max(0.01f, fadeDuration))
                Finish();
            return;
        }

        if (endPose == null)
            return;
        float progress = Mathf.SmoothStep(0f, 1f, SceneProgress);
        transform.SetPositionAndRotation(Vector3.Lerp(startPosition, endPose.position, progress), Quaternion.Slerp(startRotation, endPose.rotation, progress));
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || shotLength <= 0)
            return;
        if (Progress < revealProgress)
        {
            DrawBlackout(1f);
            DrawOpeningTitle();
        }
        if (subtitles != null && subtitles.isActiveAndEnabled)
            subtitles.Draw();
        float fadeProgress = (elapsed - shotLength) / Mathf.Max(0.01f, fadeDuration);
        DrawBlackout(Mathf.Clamp01(1f - Mathf.Abs(fadeProgress - 1f)));
        if (elapsed >= shotLength)
            return;
        var previousColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.65f);
        GUI.Label(new Rect(Screen.width - 230f, Screen.height - 35f, 220f, 25f), "ПРОБЕЛ — пропустить");
        GUI.color = previousColor;
    }

    private void DrawOpeningTitle()
    {
        // Титр идёт поверх начального затемнения, не удлиняя монолог.
        float opacity = Mathf.SmoothStep(0, 1, (elapsed - .6f) / 1.4f)
            * (1f - Mathf.SmoothStep(0, 1, (elapsed - 4.8f) / 1.8f));
        if (opacity <= 0)
            return;
        titleStyle ??= new GUIStyle(GUI.skin.label)
        {
            font = Resources.Load<Font>("ObjectiveFont"),
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            normal = {textColor = new Color(.91f, .85f, .75f)}
        };
        float height = Mathf.Min(Screen.height, Screen.width * 9f / 16f);
        titleStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(height * .073f));
        Color previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, opacity);
        GUI.Label(new Rect(0, Screen.height * .46f - height * .07f, Screen.width, height * .14f),
            Application.productName.ToUpperInvariant(), titleStyle);
        GUI.color = previous;
    }

    private static void DrawBlackout(float alpha)
    {
        if (alpha <= 0f)
            return;
        Color previous = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
