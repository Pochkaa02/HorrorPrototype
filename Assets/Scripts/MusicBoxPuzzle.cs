using UnityEngine;

public sealed partial class HouseCleaningMission
{
    const string BoxCode = "311";
    const float LidSeconds = 1.15f;
    const float WindSeconds = 2.1f;
    static readonly Color BoxBrass = new Color(.86f, .72f, .47f);
    static readonly Color BoxInk = new Color(.036f, .031f, .028f, .94f);

    Transform boxModel, boxLid, boxChain, boxKey, boxFigure, boxCylinder;
    readonly Transform[] boxWheels = new Transform[3];
    Vector3 figureRest;
    Light boxLight;
    float originalBoxFov, originalBoxNear, openingTime, windingTime;
    bool inspectingBox, canUseLock, lockReleased, windFinished, waitForRelease;
    string dialEntry = "";
    GUIStyle dialStyle, keypadStyle;

    void SetupBox()
    {
        var target = targets.Find(t => t.Kind == HouseCleaningKind.MusicBox);
        boxModel = target.transform.Find("Closed walnut music box");
        boxLid = boxModel.Find("Lid hinge pivot");
        boxChain = boxModel.Find("Detachable silver chain");
        boxKey = boxModel.Find("Winding key pivot");
        boxFigure = boxModel.Find("Ballerina turntable");
        figureRest = boxFigure.localPosition;
        boxCylinder = boxModel.Find("Music mechanism/Pinned cylinder pivot");
        for (int i = 0; i < boxWheels.Length; i++)
            boxWheels[i] = boxModel.Find("Combination lock/Number wheel " + (i + 1));

        boxLight = new GameObject("Reflected light on the lock").AddComponent<Light>();
        boxLight.transform.SetParent(target.transform, false);
        boxLight.transform.localPosition = new Vector3(.21f, .27f, .34f);
        boxLight.type = LightType.Point;
        boxLight.range = 1.45f;
        boxLight.intensity = 1.45f;
        boxLight.color = new Color(1f, .82f, .62f);
        boxLight.enabled = false;
        SetBoxUnlocked(false);
    }

    void SetBoxUnlocked(bool unlocked)
    {
        lockReleased = unlocked;
        openingTime = unlocked ? LidSeconds : 0f;
        windingTime = 0;
        dialEntry = unlocked ? BoxCode : "";
        UpdateBoxWheels();
        PoseBox();
    }

    void ShowBox(HouseCleaningTarget target, bool diaryRead, bool unlocked)
    {
        inspectingBox = true;
        canUseLock = diaryRead;
        windFinished = false;
        waitForRelease = Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);
        originalBoxFov = view.fieldOfView;
        originalBoxNear = view.nearClipPlane;
        view.nearClipPlane = .045f;
        viewmodel.Animate(null, false, true, 1f);
        boxLight.enabled = true;
        SetBoxUnlocked(unlocked);
        FrameBox();
        Audio.Cue("key", target.transform.position, .09f, .8f);
    }

    void HideBox()
    {
        if (!inspectingBox) return;
        inspectingBox = false;
        view.fieldOfView = originalBoxFov;
        view.nearClipPlane = originalBoxNear;
        boxLight.enabled = false;
        SetBoxUnlocked(lockReleased);
    }

    void FrameBox()
    {
        // При открытии камера поднимается, чтобы над бортом стали видны фигурка и штифты.
        float t = Mathf.SmoothStep(0, 1, openingTime / LidSeconds);
        var seat = boxModel.position;
        var from = canUseLock ? new Vector3(-.018f, .105f, .405f) : new Vector3(-.125f, .235f, .45f);
        var focus = canUseLock ? new Vector3(0, .037f, .08f) : new Vector3(0, .029f, 0);
        view.transform.position = seat + Vector3.Lerp(from, new Vector3(-.235f, .47f, .413f), t);
        view.transform.LookAt(seat + Vector3.Lerp(focus, new Vector3(0, .11f, 0), t));
        float angle = Mathf.Lerp(43f, 50f, t);
        float fit = Mathf.Max(1f, 1.35f / Mathf.Max(.5f, view.aspect));
        view.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(angle * .5f * Mathf.Deg2Rad) * fit);
    }

    void PoseBox()
    {
        // FBX экспортирован в сантиметрах, ось Z модели направлена вверх.
        float slide = Mathf.SmoothStep(0, 1, openingTime / .34f);
        boxChain.localPosition = new Vector3(-.0011f * slide, 0, -.0009f * slide * slide);
        boxChain.gameObject.SetActive(openingTime < .34f);
        float open = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, LidSeconds, openingTime));
        boxLid.localRotation = Quaternion.Euler(-101f * open, 0, 0);
        boxFigure.localPosition = figureRest + Vector3.forward * (.00035f * open * open);
        float progress = windingTime / WindSeconds;
        boxKey.localRotation = Quaternion.Euler(720f * progress, 0, 0);
        boxFigure.localRotation = Quaternion.Euler(0, 0, -360f * progress);
        boxCylinder.localRotation = Quaternion.Euler(-360f * progress, 0, 0);
    }

    void UpdateBoxWheels()
    {
        for (int i = 0; i < boxWheels.Length; i++)
        {
            int number = i < dialEntry.Length ? dialEntry[i] - '0' : 0;
            boxWheels[i].localRotation = Quaternion.Euler(36 * number, 0, 0);
        }
    }

    void EnterBoxDigit(char digit)
    {
        if (lockReleased) return;
        if (dialEntry.Length == BoxCode.Length) dialEntry = "";
        dialEntry += digit;
        UpdateBoxWheels();
        if (dialEntry.Length == BoxCode.Length)
            TryBoxCode(dialEntry);
        else
            Audio.Cue("key", boxModel.position, .085f, 1.45f);
    }

    public bool TryBoxCode(string code)
    {
        if (!inspectingBox || !canUseLock || lockReleased || Paused ||
            code == null || code.Length != BoxCode.Length) return false;
        foreach (char digit in code)
            if (digit < '0' || digit > '9') return false;

        dialEntry = code;
        UpdateBoxWheels();
        if (code != BoxCode)
        {
            Audio.Cue("pipe", boxModel.position, .22f, .68f);
            return false;
        }

        lockReleased = true;
        Audio.Cue("key", boxModel.position, .31f, .78f);
        OnBoxUnlocked();
        return true;
    }

    void EraseBoxDigit()
    {
        if (dialEntry.Length == 0 || lockReleased) return;
        dialEntry = dialEntry.Substring(0, dialEntry.Length - 1);
        UpdateBoxWheels();
        Audio.Cue("key", boxModel.position, .07f, 1.25f);
    }

    void TickBox(float dt)
    {
        if (!inspectingBox || !canUseLock || Paused) return;
        bool held = Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);
        if (!held) waitForRelease = false;
        if (lockReleased)
        {
            WindBox(held && !waitForRelease, dt);
            return;
        }

        if (Input.GetKeyDown(KeyCode.Backspace)) EraseBoxDigit();
        for (int i = 0; i < 10; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
                EnterBoxDigit((char)('0' + i));
        }
    }

    public void WindBox(bool held, float dt)
    {
        if (!inspectingBox || !lockReleased || !canUseLock || windFinished || Paused || dt <= 0) return;
        if (openingTime < LidSeconds)
        {
            float used = Mathf.Min(dt, LidSeconds - openingTime);
            if (openingTime < .34f && openingTime + used >= .34f)
                Audio.Cue("wood", boxModel.position, .14f, .68f);
            openingTime += used;
            dt -= used;
            PoseBox();
            FrameBox();
        }

        if (dt <= 0) return;
        float previous = windingTime;
        windingTime = Mathf.MoveTowards(windingTime, held ? WindSeconds : 0, dt * (held ? 1f : 2f));
        if (windingTime == previous) return;
        if (held && (previous == 0 || (int)(windingTime * 5) != (int)(previous * 5)))
            Audio.Cue("key", boxKey.position, .1f, 1.35f);

        PoseBox();
        if (windingTime >= WindSeconds)
        {
            windFinished = true;
            OnBoxWound();
        }
    }

    void DrawBoxUI()
    {
        if (Paused || !inspectingBox) return;
        float center = 450f * Screen.width / Screen.height;
        if (!canUseLock)
        {
            Box(new Rect(center - 356, 695, 712, 161), BoxInk);
            Box(new Rect(center - 356, 695, 712, 2), BoxBrass);
            GUI.Label(new Rect(center - 332, 712, 664, 25), "МУЗЫКАЛЬНАЯ ШКАТУЛКА", small);
            GUI.Label(new Rect(center - 332, 744, 664, 66),
                "Цепь на крышке, три цифры на замке. Мама всё записывала в дневник. Может, там есть код?", body);
            GUI.Label(new Rect(center - 332, 815, 664, 28), "E / ESC  ·  закончить осмотр", small);
            return;
        }

        if (lockReleased)
        {
            if (openingTime < LidSeconds) return;
            Box(new Rect(center - 325, 787, 650, 90), BoxInk);
            Box(new Rect(center - 325, 787, 650 * windingTime / WindSeconds, 4), BoxBrass);
            GUI.Label(new Rect(center - 320, 800, 640, 32), "Удерживайте E или ЛКМ, чтобы завести шкатулку", hint);
            GUI.Label(new Rect(center - 320, 835, 640, 28), "ESC  ·  отойти", hint);
            return;
        }

        if (dialStyle == null)
        {
            dialStyle = new GUIStyle(hint) {fontSize = 34, wordWrap = false};
            keypadStyle = new GUIStyle(hint) {fontSize = 23, wordWrap = false};
        }

        bool wrong = dialEntry.Length == BoxCode.Length;
        Color accent = wrong ? new Color(.94f, .46f, .35f) : BoxBrass;
        Box(new Rect(center - 362, 637, 724, 228), BoxInk);
        Box(new Rect(center - 362, 637, 724, 2), accent);
        GUI.Label(new Rect(center - 352, 650, 704, 34),
            wrong ? "Замок не поддаётся. Попробуйте ещё раз." : "День и месяц из маминого дневника", hint);
        for (int i = 0; i < boxWheels.Length; i++)
        {
            var wheel = new Rect(center - 89 + i * 62, 696, 54, 51);
            Box(wheel, new Color(.16f, .13f, .095f));
            if (wrong || i == dialEntry.Length)
                Box(new Rect(wheel.x, wheel.yMax - 2, wheel.width, 2), accent);
            GUI.Label(wheel, i < dialEntry.Length ? dialEntry[i].ToString() : "·", dialStyle);
        }

        for (int i = 0; i < 10; i++)
        {
            char digit = "1234567890"[i];
            if (BoxButton(new Rect(center - 338 + i * 57, 763, 51, 46), digit.ToString()))
                EnterBoxDigit(digit);
        }

        if (BoxButton(new Rect(center + 232, 763, 106, 46), "Стереть")) EraseBoxDigit();
        GUI.Label(new Rect(center - 352, 823, 704, 28), "0–9  ·  ввести код      Backspace  ·  стереть      ESC  ·  отойти", hint);
    }

    bool BoxButton(Rect area, string label)
    {
        bool over = area.Contains(Event.current.mousePosition);
        Box(area, over ? new Color(.36f, .26f, .15f) : new Color(.145f, .129f, .112f));
        if (over) Box(new Rect(area.x, area.yMax - 2, area.width, 2), BoxBrass);
        GUI.Label(area, label, keypadStyle);
        return GUI.Button(area, GUIContent.none, GUIStyle.none);
    }
}
