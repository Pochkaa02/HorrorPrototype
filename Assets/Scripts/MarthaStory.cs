using UnityEngine;

public sealed partial class HouseCleaningMission
{
    public bool DiaryRead { get; private set; }
    public bool MirrorSeen { get; private set; }
    public bool BoxUnlocked { get; private set; }
    public bool BoxWound { get; private set; }
    public bool InFinalMirror { get; private set; }
    public bool CanReturnTools => MirrorSeen && BoxWound && CleaningComplete && Director.EventMask == 31 && !ToolsReturned;

    const float MirrorDuration = 5.2f;
    const string DiaryEntry =
        "В половине второго ночи в дверь позвонили. Я услышала голос Эвана и сразу открыла.\n\n" +
        "Он стоял у меня за плечом. Я видела его в зеркале над раковиной. Обернулась — пусто. " +
        "А в стекле он всё улыбался. Завесила все зеркала в доме.\n\n" +
        "Утром набрала сына. Он сказал, что всю ночь спал.\n\n" +
        "Я заперла шкатулку внизу. На замке оставила сегодняшнюю дату. Сначала день, потом месяц. " +
        "Соль надо досыпать до утра.";

    float inspectionTime;
    bool firstLook;
    AudioSource clockwork, mirrorImpact;
    Transform apparition;
    bool cellarFigureSeen;
    float figureTime = -1, knockTime = -1, clockworkTime = -1;

    public bool StoryBusy => knockTime >= 0 || figureTime >= 0 || clockworkTime >= 0;
    public float StoryTension
    {
        get
        {
            if (InFinalMirror) return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.6f, 4.2f, inspectionTime));
            if (figureTime >= 0) return Mathf.SmoothStep(.9f, 0, Mathf.InverseLerp(.45f, 1.6f, figureTime));
            if (knockTime >= 0) return Mathf.SmoothStep(.66f, 0, knockTime / 1.9f);
            return 0;
        }
    }

    public float StoryBlackout
    {
        get
        {
            if (InFinalMirror) return Mathf.InverseLerp(4.65f, MirrorDuration, inspectionTime);
            if (figureTime >= .62f && figureTime < 1)
                return .94f * Mathf.Min(Mathf.InverseLerp(.62f, .68f, figureTime), Mathf.InverseLerp(1, .79f, figureTime));
            if (knockTime >= 0) return .64f * Mathf.InverseLerp(.54f, .11f, knockTime);
            return 0;
        }
    }

    void SetupStory()
    {
        SetupBox();
        SetupMirror();
        var bowl = GameObject.Find("Bedroom 07 Diary bowl").GetComponent<Renderer>();
        var center = bowl.bounds.center;
        center.y = bowl.bounds.max.y + .012f;
        var page = AddTarget("Дневник Марты", HouseCleaningKind.Diary, center,
            new Vector3(.29f, .16f, .26f), "martha-diary");
        page.Description = DiaryEntry;
        // Листок лежит на краях чаши. Он остаётся доступен, если игрок забыл дату.
        var stock = Surface("Folded diary page", new Color(.91f, .79f, .59f));
        var ink = Surface("Brown ink", new Color(.25f, .09f, .045f));
        var paper = new GameObject("Loose page").transform;
        paper.SetParent(page.transform, false);
        paper.localRotation = Quaternion.Euler(0, -17, 0);
        ClutterBlock(paper, "Page", Vector3.zero, new Vector3(.15f, .003f, .196f), stock);
        for (int i = 0; i < 9; i++)
        {
            float length = i == 0 ? .044f : .087f + .025f * Mathf.Sin(i * 2.25f);
            ClutterBlock(paper, "Ink", new Vector3(-.059f + length / 2, .0017f, .072f - .017f * i),
                new Vector3(length, .0004f, .002f), ink);
        }

        clockwork = StorySource(boxModel, "Clockwork", .66f, true);
        mirrorImpact = StorySource(view.transform, "BehindGlass", .74f, false);
    }

    AudioSource StorySource(Transform parent, string clip, float volume, bool spatial)
    {
        var source = new GameObject(clip).AddComponent<AudioSource>();
        source.transform.SetParent(parent, false);
        source.playOnAwake = false;
        source.clip = Resources.Load<AudioClip>("EpisodeAudio/" + clip);
        source.volume = volume;
        source.spatialBlend = spatial ? .86f : 0;
        source.dopplerLevel = 0;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2;
        source.maxDistance = 12;
        return source;
    }

    void EndEarlierScares()
    {
        // Входная дверь забирает звуковой акцент, даже если игрок сразу вернул инструменты.
        knockTime = figureTime = clockworkTime = -1;
        clockwork.Stop();
        if (apparition != null) Destroy(apparition.gameObject);
        cellarFigureSeen = true;
    }

    void PauseStory(bool pause)
    {
        if (pause)
        {
            clockwork.Pause();
            mirrorImpact.Pause();
        }
        else
        {
            clockwork.UnPause();
            mirrorImpact.UnPause();
        }
    }

    void RestoreStory(EpisodeCheckpoint saved)
    {
        BoxWound = saved.boxWound;
        BoxUnlocked = saved.boxUnlocked || BoxWound;
        DiaryRead = saved.diaryRead || BoxUnlocked;
        MirrorSeen = saved.mirrorSeen;
        boxExamined = saved.boxExamined || BoxUnlocked;
        cellarFigureSeen = saved.cellarFigureSeen;
        SetMirrorUncovered(MirrorSeen);
        SetBoxUnlocked(BoxUnlocked);
    }

    void BeginInspection(HouseCleaningTarget target)
    {
        if (target.Kind == HouseCleaningKind.MusicBox && BoxWound)
        {
            Caption("Пружина дошла до упора. Изнутри кто-то стучит.", 3);
            Audio.Cue("wood", target.transform.position, .28f, .6f);
            return;
        }
        ResetWork();
        hovered = null;
        viewmodel.Animate(null, false, true, 1);
        reading = target;
        seatedViewPosition = view.transform.localPosition;
        seatedViewRotation = view.transform.localRotation;
        inspectionTime = 0;
        firstLook = false;
        captionUntil = 0;
        walk?.SetCursorLocked(false);
        switch (target.Kind)
        {
            case HouseCleaningKind.Diary:
                firstLook = !DiaryRead;
                DiaryRead = true;
                Audio.Cue("paper", transform.position, .26f);
                break;
            case HouseCleaningKind.MusicBox:
                boxExamined = true;
                ShowBox(target, DiaryRead, BoxUnlocked);
                break;
            case HouseCleaningKind.Mirror:
                InFinalMirror = MirrorSeen && BoxWound && ToolsReturned && Director.IntruderInside;
                firstLook = !MirrorSeen;
                if (firstLook) Audio.Cue("sweep", target.transform.position, .25f, .64f);
                ShowMirror(InFinalMirror);
                break;
        }
        SaveNow(false);
    }

    public void FinishInspection()
    {
        if (Paused || !ReadingNote || InFinalMirror) return;
        if (reading.Kind == HouseCleaningKind.Mirror)
        {
            HideMirror();
            MirrorSeen = true;
            if (firstLook) Caption("Я один. Зачем она это завесила?", 4);
        }
        else if (reading.Kind == HouseCleaningKind.MusicBox)
        {
            HideBox();
        }
        else if (reading.Kind == HouseCleaningKind.Diary && firstLook)
        {
            knockTime = 0;
            var door = PassagePoint(Area.Bedroom);
            foreach (var pair in interiorDoors)
                if (Vector3.Distance(pair.Key.transform.position, door) < .38f)
                    pair.Value.Set(false);
            Audio.Cue("wood", door, .72f, .65f);
        }
        RestoreInspectionPose();
        SaveNow(false);
    }

    void RestoreInspectionPose()
    {
        view.transform.localPosition = seatedViewPosition;
        view.transform.localRotation = seatedViewRotation;
        reading = null;
        walk?.SetCursorLocked(true);
    }

    public void AdvanceInspection(float dt)
    {
        if (!ReadingNote || Paused || Ended || dt <= 0) return;
        float before = inspectionTime;
        inspectionTime += dt;
        if (reading.Kind == HouseCleaningKind.MusicBox)
        {
            if (!DiaryRead && Input.GetKeyDown(KeyCode.E)) FinishInspection();
            else TickBox(dt);
            return;
        }
        if (reading.Kind == HouseCleaningKind.Mirror)
        {
            TickMirror(inspectionTime, InFinalMirror);
            if (InFinalMirror)
            {
                Director.Advance(dt);
                if (before < .46f && inspectionTime >= .46f) mirrorImpact.Play();
                if (before < 4.26f && inspectionTime >= 4.26f)
                    Audio.Cue("glass", GlassCenter, .46f, .72f);
                if (inspectionTime >= MirrorDuration)
                {
                    HideMirror();
                    InFinalMirror = false;
                    RestoreInspectionPose();
                    FinishEpisode();
                }
                return;
            }
            if (firstLook && inspectionTime < .95f) return;
        }
        if (Input.GetKeyDown(KeyCode.E)) FinishInspection();
    }

    void OnBoxUnlocked()
    {
        BoxUnlocked = true;
        SaveNow(false);
    }

    void OnBoxWound()
    {
        BoxWound = true;
        FinishInspection();
        clockwork.Play();
        clockworkTime = 0;
    }

    internal void AdvanceStory(float dt)
    {
        if (dt <= 0 || Paused || ReadingNote || Ended) return;
        if (knockTime >= 0)
        {
            float before = knockTime;
            knockTime += dt;
            if (before < .74f && knockTime >= .74f)
                Audio.Cue("wood", PassagePoint(Area.Bedroom), .43f, .74f);
            if (before < 1.24f && knockTime >= 1.24f)
                Audio.Cue("wood", transform.position - transform.forward * .65f, .58f, .63f);
            if (knockTime >= 1.9f) knockTime = -1;
        }

        if (clockworkTime >= 0)
        {
            clockworkTime += dt;
            if (clockworkTime >= 2.85f)
            {
                clockworkTime = -1;
                Audio.Cue("tile", new Vector3(.57f, -3.84f, 2.55f), .42f, .61f);
            }
        }
        if (!BoxWound || cellarFigureSeen || clockworkTime >= 0 || (figureTime < 0 && transform.position.y > -1.45f)) return;
        // Фигура ждёт взгляда у лестницы, исчезает за один провал света и не блокирует путь.
        Vector3 foot = new Vector3(.57f, -3.995f, 2.46f);
        if (figureTime < 0)
        {
            Vector3 chest = foot + Vector3.up * 1.3f;
            var onScreen = view.WorldToViewportPoint(chest);
            bool visible = onScreen.z > 0 && onScreen.x > .13f && onScreen.x < .87f
                && onScreen.y > .08f && onScreen.y < .92f
                && !Physics.Linecast(transform.position, chest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (!visible && Vector3.Distance(player.transform.position, foot) > .94f) return;
            if (visible && onScreen.z > .85f)
            {
                apparition = CreateApparition(root.transform);
                apparition.position = foot;
                apparition.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.position - foot, Vector3.up));
            }
            figureTime = 0;
            dt = 0;
            Audio.Cue("tile", foot, .45f, .55f);
        }

        float previous = figureTime;
        figureTime += dt;
        if (apparition != null)
        {
            apparition.position = foot + apparition.forward * (.54f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, .70f, figureTime)));
            if (figureTime >= .69f) apparition.gameObject.SetActive(false);
        }
        if (previous < .67f && figureTime >= .67f)
            Audio.Cue("pipe", transform.position - transform.forward, .54f, .53f);
        if (figureTime >= 1.6f || transform.position.z > 3.1f)
        {
            if (apparition != null) Destroy(apparition.gameObject);
            cellarFigureSeen = true;
            figureTime = -1;
            SaveNow(false);
        }
    }
}
