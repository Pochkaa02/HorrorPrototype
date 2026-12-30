using UnityEngine;

// Ordered, checkpointed events. Visual changes wait until the player looks away.
public sealed class EpisodeDirector : MonoBehaviour
{
    HouseCleaningMission mission;
    Camera view;
    EpisodeAudio episodeAudio;
    static readonly int[] Thresholds = {2, 6, 12, 20, 28};
    float quietSeconds, sinceEvent = 18, endingClock;
    Vector3 previousPosition;
    Transform chair;
    Vector3 chairRest;
    static readonly Vector3 ChairShift = new Vector3(.65f, 0, -.3f);
    readonly Plane[] chairPlanes = new Plane[6];
    CharacterController player;
    BoxCollider chairBody;
    public int EventMask
    {
        get;
        private set;
    }

    public bool EndingStarted
    {
        get;
        private set;
    }

    // Время помех следует игровым часам и замирает вместе с паузой.
    public float VisionTime { get; private set; }
    public float VisionTension
    {
        get
        {
            if (mission != null && mission.StoryTension > 0) return mission.StoryTension;
            if (EndingStarted)
                return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.6f, 5.1f, endingClock))
                    * (1 - Mathf.InverseLerp(5.3f, EntranceDuration, endingClock));

            // Трубы остаются бытовым звуком. Остальные события дают короткий импульс.
            float peak = EventMask switch
            {
                3 => .32f,
                7 => .56f,
                15 => .9f,
                31 => .68f,
                _ => 0f
            };
            float rise = Mathf.SmoothStep(0, 1, sinceEvent / .38f);
            float fall = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.48f, 2.8f, sinceEvent));
            return peak * rise * fall;
        }
    }

    public float EndingSeconds => endingClock;
    const float EntranceDuration = 7.5f;
    public bool IntruderInside => endingClock >= EntranceDuration;
    public float Blackout => mission != null ? mission.StoryBlackout : 0;
    public void Initialize(HouseCleaningMission owner, int savedEvents = 0, bool returned = false, float endingSeconds = 0)
    {
        mission = owner;
        view = GetComponent<Camera>();
        episodeAudio = owner.Audio;
        EventMask = savedEvents;
        sinceEvent = 18;
        VisionTime = 0;
        previousPosition = transform.position;
        endingClock = returned ? Mathf.Min(endingSeconds, EntranceDuration) : 0;
        EndingStarted = returned && !IntruderInside;
        chair = owner.MarthaChair;
        player = owner.GetComponentInParent<CharacterController>();
        chairBody = chair == null ? null : chair.GetComponent<BoxCollider>();
        if (chair != null)
            chairRest = chair.position;
        ApplyWorldState();
    }

    bool ChairCanMove()
    {
        if (chairBody == null) return true;
        // Видимость и свободное место проверяются по всему пути, включая спинку.
        var path = chairBody.bounds;
        var end = path;
        end.center += ChairShift;
        path.Encapsulate(end);
        path.Expand(.14f);
        if (player != null && path.Intersects(player.bounds)) return false;
        GeometryUtility.CalculateFrustumPlanes(view, chairPlanes);
        return !GeometryUtility.TestPlanesAABB(chairPlanes, path);
    }

    bool Hidden(Vector3 p)
    {
        var v = view.WorldToViewportPoint(p);
        return v.z < 0 || v.x < -.1f || v.x > 1.1f || v.y < -.1f || v.y > 1.1f;
    }

    void ApplyWorldState()
    {
        if ((EventMask & 4) != 0)
            mission.UtilityDoor.Set(false, true);
        if ((EventMask & 8) != 0)
        {
            if (chair != null)
                chair.position = chairRest + ChairShift;
            mission.DarkenCorridor();
        }

        if ((EventMask & 16) != 0)
            mission.AddWetFootprints();
    }

    public void Advance(float dt)
    {
        if (mission == null || mission.Paused || mission.Ended) return;
        if (mission.ReadingNote && !mission.InFinalMirror) return;
        VisionTime += Mathf.Max(0, dt);
        if (mission.InFinalMirror || IntruderInside) return;
        if (EndingStarted)
        {
            Ending(dt);
            return;
        }

        sinceEvent += dt;
        float distance = Vector3.Distance(transform.position, previousPosition);
        previousPosition = transform.position;
        quietSeconds = distance < .015f ? quietSeconds + dt : 0;
        int count = mission.CleanedCount;
        int next = (EventMask & 1) == 0 ? 0 : (EventMask & 2) == 0 ? 1 : (EventMask & 4) == 0 ? 2 : (EventMask & 8) == 0 ? 3 : (EventMask & 16) == 0 ? 4 : -1;
        if (mission.StoryBusy || transform.position.y < .5f) return;
        if (next < 0 || count < Thresholds[next] || sinceEvent < (mission.CleaningComplete ? 4f : 12f))
            return;
        if (next == 1 && quietSeconds < 1.1f)
            return;
        if (next == 2 && (mission.InUtilityRoom || !Hidden(new Vector3(1.725f, 1.3f, 2.8f))))
            return;
        if (next == 3 && !ChairCanMove())
            return;
        if (next == 4 && !Hidden(new Vector3(-.15f, .2f, -3.6f)))
            return;
        EventMask |= 1 << next;
        sinceEvent = 0;
        switch (next)
        {
            case 0:
                episodeAudio.Cue("pipe", new Vector3(-2.2f, 2.7f, -.5f), .38f, .72f);
                mission.Caption("Старые трубы. Наверное.", 3);
                break;
            case 1:
                StartCoroutine(Upstairs());
                break;
            case 2:
                mission.UtilityDoor.Set(false);
                episodeAudio.Cue("wood", new Vector3(1.7f, 1.2f, 2.8f), .42f, .8f);
                break;
            case 3:
                if (chair != null)
                {
                    chair.position = chairRest + ChairShift;
                    episodeAudio.Cue("wood", chair.position, .26f, .62f);
                }

                mission.DarkenCorridor();
                break;
            case 4:
                mission.AddWetFootprints();
                episodeAudio.Cue("mop", new Vector3(-.15f, .2f, -3.6f), .3f, .8f);
                mission.Caption("Я ведь уже убирал здесь…", 4);
                break;
        }

        mission.SaveNow();
    }

    System.Collections.IEnumerator Upstairs()
    {
        for (int i = 0; i < 4; i++)
        {
            while (mission.Paused || mission.ReadingNote)
                yield return null;
            episodeAudio.Cue("wood", new Vector3(1.2f + i * .25f, 4.5f, 4.7f - i * .4f), .4f, .82f + i * .03f);
            yield return new WaitForSeconds(.62f);
        }
    }

    public void StartEnding()
    {
        if (EndingStarted || IntruderInside)
            return;
        EndingStarted = true;
        endingClock = 0;
        mission.FrontDoor.Set(false);
        mission.Caption("Готово. Осталось закрыть дом.", 3);
        mission.SaveNow();
    }

    void Ending(float dt)
    {
        float before = endingClock;
        endingClock += Mathf.Max(0, dt);
        if (before < 1.5f && endingClock >= 1.5f)
            episodeAudio.Cue("wood", new Vector3(-.9f, .1f, -5.8f), .5f, .82f);
        if (before < 2.3f && endingClock >= 2.3f)
            episodeAudio.Cue("wood", new Vector3(-.9f, .1f, -5.1f), .55f, .9f);
        if (before < 3.4f && endingClock >= 3.4f)
        {
            episodeAudio.Cue("key", new Vector3(-.9f, 1.1f, -4.6f), .65f, .85f);
            mission.Caption("Кто-то отпирает дверь снаружи.", 4);
        }

        if (before < 5 && endingClock >= 5)
        {
            episodeAudio.Cue("wood", new Vector3(-.9f, 1.3f, -4.5f), .48f, .6f);
            mission.FrontDoor.Set(true);
        }

        if (endingClock >= EntranceDuration)
        {
            endingClock = EntranceDuration;
            EndingStarted = false;
            episodeAudio.Cue("glass", new Vector3(-.2f, 1.5f, 4.99f), .46f, .72f);
            mission.Caption("Стекло звякнуло за дверью у лестницы. Там же никого не было.", 6);
            mission.SaveNow();
        }
    }
}
