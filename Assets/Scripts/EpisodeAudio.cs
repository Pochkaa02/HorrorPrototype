using UnityEngine;
using System.Collections.Generic;

public sealed class EpisodeAudio : MonoBehaviour
{
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly List<AudioClip> generated = new List<AudioClip>();
    AudioSource work, room;
    System.Random random = new System.Random(7401);
    int stepIndex;
    public int PlayedCues
    {
        get;
        private set;
    }

    public void Initialize()
    {
        if (room != null)
            return;
        clips["tile"] = Resources.Load<AudioClip>("EpisodeAudio/footstep_concrete_000");
        clips["wood"] = Resources.Load<AudioClip>("EpisodeAudio/impactWood_heavy_000");
        clips["pipe"] = Resources.Load<AudioClip>("EpisodeAudio/impactMetal_medium_000");
        clips["glass"] = Resources.Load<AudioClip>("EpisodeAudio/impactGlass_heavy_000");
        clips["key"] = Resources.Load<AudioClip>("EpisodeAudio/impactMetal_medium_002");
        clips["paper"] = Noise("Paper rustle", .5f, 0);
        clips["sweep"] = Noise("Dry bristle stroke", .85f, 1);
        clips["mop"] = Noise("Damp cloth stroke", 1.1f, 2);
        clips["room"] = Noise("Quiet room air", 8, 3);
        work = gameObject.AddComponent<AudioSource>();
        work.playOnAwake = false;
        work.loop = true;
        work.spatialBlend = 0;
        work.volume = 0;
        room = gameObject.AddComponent<AudioSource>();
        room.playOnAwake = false;
        room.clip = clips["room"];
        room.loop = true;
        room.volume = .10f;
        room.Play();
    }

    AudioClip Noise(string name, float length, int mode)
    {
        const int rate = 22050;
        var samples = new float[Mathf.CeilToInt(length * rate)];
        float low = 0, previous = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            float n = (float)random.NextDouble() * 2 - 1;
            low = Mathf.Lerp(low, n, mode == 2 ? .025f : .12f);
            float envelope = mode == 3 ? 1 : Mathf.Sin(Mathf.PI * i / samples.Length);
            float sweep = .45f + .55f * Mathf.Pow(Mathf.Sin(t * Mathf.PI * (mode == 2 ? 2 : 3.6f)), 2);
            samples[i] = mode == 3 ? low * .13f + Mathf.Sin(t * Mathf.PI * 100) * .004f : (mode == 0 ? (n - previous) * .12f : mode == 1 ? (n - low) * .12f : low * .65f) * envelope * sweep;
            previous = n;
        }

        var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        generated.Add(clip);
        return clip;
    }

    public void Cue(string name, Vector3 position, float volume = .5f, float pitch = 1)
    {
        Initialize();
        if (!clips.TryGetValue(name, out var clip) || clip == null)
            return;
        var emitter = new GameObject("Foley — " + name);
        emitter.transform.position = position;
        var source = emitter.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume);
        source.pitch = Mathf.Clamp(pitch, .5f, 1.5f);
        source.spatialBlend = 1;
        source.minDistance = 1.2f;
        source.maxDistance = 22;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.dopplerLevel = 0;
        bool blocked = false;
        Vector3 delta = position - transform.position;
        foreach (var hit in Physics.RaycastAll(transform.position, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.GetComponentInParent<DeskFreeWalk>() != null)
                continue;
            blocked = true;
            break;
        }

        if (blocked)
        {
            emitter.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1300;
            source.volume *= .65f;
        }

        source.Play();
        PlayedCues++;
        Destroy(emitter, clip.length / source.pitch + .2f);
    }

    public void Footstep(Vector3 position, bool tile, bool sprinting)
    {
        float pitch = .91f + (stepIndex++ % 5) * .035f;
        Cue(tile ? "tile" : "wood", position, tile ? (sprinting ? .31f : .2f) : (sprinting ? .23f : .14f), pitch);
    }

    public void Work(HouseCleaningKind? kind, bool active)
    {
        Initialize();
        string key = kind == HouseCleaningKind.Dust ? "mop" : kind == HouseCleaningKind.Debris ? "sweep" : "paper";
        if (active && work.clip != clips[key])
        {
            work.Stop();
            work.clip = clips[key];
        }

        if (!active)
        {
            work.volume = 0;
            work.Stop();
            return;
        }

        float target = .34f;
        work.volume = Mathf.MoveTowards(work.volume, target, Time.unscaledDeltaTime * 2);
        if (active && !work.isPlaying)
            work.Play();
        if (!active && work.volume <= .001f)
            work.Stop();
    }

    sealed class RoomSound
    {
        public AudioSource source;
        public AudioLowPassFilter filter;
        public float volume;
        public float obstruction;
        public bool blocked;
    }

    readonly List<RoomSound> roomSounds = new List<RoomSound>();
    readonly RaycastHit[] soundHits = new RaycastHit[24];
    float untilProbe;
    bool soundsPaused;

    bool IsSeparated(Vector3 delta)
    {
        // Оставляем зазор у стекла, чтобы дождь не глушило собственное окно.
        float distance = delta.magnitude - .16f;
        if (distance <= 0) return false;
        int count = Physics.RaycastNonAlloc(transform.position, delta.normalized, soundHits,
            distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var barrier = soundHits[i].collider;
            // Корпус напольных часов охватывает сам механизм.
            if (barrier.isTrigger || barrier is CharacterController || barrier.bounds.Contains(transform.position + delta)) continue;
            var size = barrier.bounds.size;
            if (size.y >= 1.9f || (size.x > 1.5f && size.z > 1.5f))
                return true;
        }
        return false;
    }

    void LateUpdate()
    {
        if (soundsPaused) return;
        untilProbe -= Time.deltaTime;
        float blend = 1f - Mathf.Exp(-10f * Time.deltaTime);
        foreach (var sound in roomSounds)
        {
            var source = sound.source;
            if (source == null) continue;
            if (untilProbe <= 0)
            {
                Vector3 delta = source.transform.position - transform.position;
                sound.blocked = delta.sqrMagnitude <= source.maxDistance * source.maxDistance && IsSeparated(delta);
            }
            float target = sound.blocked ? 1f : 0f;
            if (sound.obstruction == target) continue;
            sound.obstruction = Mathf.Lerp(sound.obstruction, target, blend);
            if (Mathf.Abs(sound.obstruction - target) < .001f) sound.obstruction = target;
            source.volume = sound.volume * Mathf.Lerp(1f, .42f, sound.obstruction);
            sound.filter.cutoffFrequency = 22000f * Mathf.Pow(.055f, sound.obstruction);
        }
        if (untilProbe <= 0) untilProbe = .08f;
    }

    public void KitchenLoop(Transform parent, string clip, Vector3 position, float volume, float range)
    {
        RoomLoop(parent, "KitchenSet/" + clip, position, volume, range, .6f);
    }

    public AudioSource RoomLoop(Transform parent, string path, Vector3 position, float volume, float range, float near = .52f)
    {
        var clip = Resources.Load<AudioClip>(path);
        if (clip == null)
        {
            Debug.LogError("Missing room audio " + path);
            return null;
        }
        var source = new GameObject(clip.name).AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.transform.SetParent(parent, false);
        source.transform.position = position;
        source.clip = clip;
        source.loop = true;
        source.spatialBlend = 1;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = near;
        source.maxDistance = range;
        source.dopplerLevel = 0;
        source.volume = volume;
        source.Play();
        var filter = source.gameObject.AddComponent<AudioLowPassFilter>();
        filter.cutoffFrequency = 22000;
        roomSounds.Add(new RoomSound { source = source, filter = filter, volume = volume });
        return source;
    }

    public void BindRoomLoop(AudioSource source)
    {
        var filter = source.GetComponent<AudioLowPassFilter>();
        roomSounds.Add(new RoomSound { source = source, filter = filter, volume = source.volume });
        source.Play();
    }

    public void Pause(bool paused)
    {
        soundsPaused = paused;
        untilProbe = 0;
        foreach (var sound in roomSounds)
        {
            if (sound.source == null)
                continue;
            if (paused)
                sound.source.Pause();
            else
                sound.source.UnPause();
        }
        if (room != null)
        {
            if (paused)
                room.Pause();
            else
                room.UnPause();
        }

        if (paused && work != null)
            work.Stop();
    }

    void OnDestroy()
    {
        foreach (var sound in roomSounds)
            if (sound.source != null) Destroy(sound.source.gameObject);
        foreach (var clip in generated)
            if (clip != null)
                Destroy(clip);
    }
}
