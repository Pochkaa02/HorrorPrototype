using System;
using UnityEngine;

[RequireComponent(typeof(IntroShot))]
public sealed class IntroSubtitles : MonoBehaviour
{
    [SerializeField]
    private TextAsset monologue;
    [SerializeField]
    private Font font;
    [Serializable]
    private sealed class Cue
    {
        public float start;
        public float end;
        public string text;
    }

    [Serializable]
    private sealed class Track
    {
        public float duration;
        public Cue[] cues;
    }

    private IntroShot shot;
    private Track track;
    private GUIStyle captionStyle;
    private readonly GUIContent caption = new GUIContent();
    private int cueIndex;
    private void Awake()
    {
        shot = GetComponent<IntroShot>();
        if (monologue != null)
            track = JsonUtility.FromJson<Track>(monologue.text);
    }

    private void Update()
    {
        if (track?.cues == null)
            return;
        float position = shot.Progress * track.duration;
        while (cueIndex < track.cues.Length && position >= track.cues[cueIndex].end)
            cueIndex++;
        caption.text = cueIndex < track.cues.Length && position >= track.cues[cueIndex].start ? track.cues[cueIndex].text : string.Empty;
    }

    internal void Draw()
    {
        if (string.IsNullOrEmpty(caption.text))
            return;
        captionStyle ??= new GUIStyle(GUI.skin.label)
        {font = font, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = false, normal = {textColor = new Color(0.96f, 0.95f, 0.91f)}};
        float referenceHeight = Mathf.Min(Screen.height, Screen.width * 9f / 16f);
        captionStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(referenceHeight * 0.037f), 12, 64);
        float width = Mathf.Min(Screen.width * 0.84f, Mathf.Ceil(captionStyle.CalcSize(caption).x) + 2f);
        float height = captionStyle.CalcHeight(caption, width);
        var textRect = new Rect((Screen.width - width) * 0.5f, Screen.height - height - referenceHeight * 0.062f, width, height);
        var shadowRect = textRect;
        float shadowOffset = Mathf.Max(1f, captionStyle.fontSize * 0.055f);
        shadowRect.position += new Vector2(shadowOffset, shadowOffset);
        Color previousColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.88f);
        GUI.Label(shadowRect, caption, captionStyle);
        GUI.color = Color.white;
        GUI.Label(textRect, caption, captionStyle);
        GUI.color = previousColor;
    }
}
