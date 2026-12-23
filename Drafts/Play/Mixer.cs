using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// Everything that is heard and does not belong to one thing: the music, the air of the room you are in, steps, and the castle far away.
// The volume of the player is already on the listener (Settings.Apply), so nothing here knows about it.
public class Mixer : MonoBehaviour
{
    static readonly string[] LayerNames = { "Music calm", "Music curious", "Music afraid", "Music hunted" };
    // Volume of every layer at danger 0, 0.25, 0.5, 0.75 and 1.
    static readonly float[][] Curves = { new[] { 1f, 0.75f, 0.2f, 0f, 0f }, new[] { 0f, 0.9f, 0.55f, 0f, 0f }, new[] { 0f, 0.1f, 0.9f, 1f, 0.7f }, new[] { 0f, 0f, 0f, 0.55f, 1f } };
    static readonly (string word, string air, Floor floor)[] Rooms =
    {
        ("Dining", "Room dining hall", Floor.Stone), ("edroom", "Room bedroom", Floor.Wood), ("Library", "Room library", Floor.Wood), ("Bath", "Room bath house", Floor.Tiles), ("Chair", "Room chairs", Floor.Wood),
        ("Clock", "Room clock", Floor.Stone), ("gallery", "Room gallery", Floor.Wood), ("Cellar", "Room cellar", Floor.Stone), ("orridor", "Corridor draught", Floor.Stone), ("orture", "Room torture", Floor.Stone)
    };
    static readonly string[] FarNames = { "Far door", "Far steps", "Far laugh", "Far dragging", "Far pipes", "Muffled scream" };
    // A laugh and a scream are only strange while they are rare.
    static readonly float[] FarOften = { 1f, 1.2f, 0.35f, 0.8f, 1f, 0.25f };
    static readonly Speaker[] Speakers = (Speaker[])Enum.GetValues(typeof(Speaker));

    const string HallAir = "Hall air";
    const float RingInside = 5.6f, RingOutside = 7f, WallTone = 750f, OpenTone = 22000f, FearedBreath = 0.55f;
    static readonly Vector2 RingMiddle = new Vector2(0f, 9f);
    static float MusicLoud = 0.6f, AirLoud = 1f, FarShortest = 18f, FarLongest = 50f, UnderVoices = 0.4f, WallLoud = 0.45f;

    class Sound
    {
        public AudioSource Source;
        public AudioLowPassFilter Wall;
        public float Loudness;
        // 0 in the open, 1 behind a wall.
        public float Behind;
        public bool IsFar;
        public Transform On;
    }

    public AudioClip[] Clips;

    public static Mixer Here { get; private set; }

    // 0 is a holiday, 1 is somebody right behind you. Set it as often as you like: the music takes its time, more to calm down than to get scared.
    [NonSerialized] public float Danger;

    readonly Dictionary<string, AudioClip[]> groups = new Dictionary<string, AudioClip[]>();
    readonly Dictionary<string, AudioClip> last = new Dictionary<string, AudioClip>();
    readonly List<Sound> sounds = new List<Sound>();
    readonly Collider[] under = new Collider[16];
    AudioSource[] layers;
    AudioSource piece, sting, air, oldAir, breath;
    Room[] rooms;
    AudioListener ears;
    float danger, music = 1f, still = 1f, stillUntil, stingUntil, talk = 1f, untilFar, untilLook;
    string wantedPiece = "", frightClip;
    Vector3 frightPlace;
    bool isFrightPlaced;
    int lastFar = -1;

    // Where the air of the room is, in seconds. The pendulum and the walls of the cellar follow it (RoomSound.PendulumSwing, CellarBreath).
    public float AirTime => air.time;

    void Awake()
    {
        Here = this;
        foreach (var group in Clips.GroupBy(c => c.name.TrimEnd(' ', '1', '2', '3', '4'))) groups[group.Key] = group.ToArray();
        layers = Array.ConvertAll(LayerNames, name => Flat(name));
        (piece, sting, air, oldAir, breath) = (Flat(null), Flat(null), Flat(null), Flat(null), Flat("Breath scared"));
        sting.loop = false;
        breath.Play();
        untilFar = FarLongest;
    }

    void Start()
    {
        rooms = FindObjectsByType<Room>();
        // At exactly the same moment, otherwise the drums do not fit the strings.
        double start = AudioSettings.dspTime + 0.3;
        foreach (AudioSource layer in layers) layer.PlayScheduled(start);
        Tune.Slider("Sound/Danger", () => Danger, v => Danger = v, 0f, 1f, this, false);
        Tune.Slider("Sound/Music", () => MusicLoud, v => MusicLoud = v, 0f, 1f);
        Tune.Slider("Sound/Air", () => AirLoud, v => AirLoud = v, 0f, 1f);
        Tune.Slider("Sound/Under voices", () => UnderVoices, v => UnderVoices = v, 0f, 1f);
        Tune.Slider("Sound/Behind a wall", () => WallLoud, v => WallLoud = v, 0f, 1f);
        Tune.Slider("Sound/Far, soonest (s)", () => FarShortest, v => FarShortest = v, 1f, 120f);
        Tune.Slider("Sound/Far, latest (s)", () => FarLongest, v => FarLongest = v, 1f, 240f);
        Tune.Button("Sound/Far sound now", PlayFar, this);
        Tune.Button("Sound/Swell", () => Frighten("Scare swells"), this);
        Tune.Button("Sound/Jump", () => Frighten("Scare jumps"), this);
    }

    void OnDestroy()
    {
        if (Here == this) Here = null;
    }

    // ---- For the rest of the game ----

    // One sound at a place. Of "Chain clink 1" to "4" you ask for "Chain clink", and never get the same one twice in a row.
    public AudioSource Play(string name, Vector3 place, float loudness = 1f) => Play(name, place, loudness, null, false);

    // Goes on until you call Stop on what you get, or until the thing it sits on is gone.
    public AudioSource Loop(string name, Transform on, float loudness = 1f) => Play(name, on.position, loudness, on, true);

    // Another piece instead of the layers: "Music host" or "Music safe". Nothing or null gives the layers back.
    public void Piece(string name = null) => wantedPiece = name ?? "";

    // "Music won", "Music lost" or "Music caught". The music makes room for it.
    public void Sting(string name)
    {
        sting.clip = Pick(name);
        sting.Play();
        stingUntil = Time.time + sting.clip.length;
    }

    // Everything falls away, the silence lasts, and only then it comes. Without a place it is everywhere.
    public void Frighten(string name, float silence = 1.4f, Vector3? place = null)
    {
        (frightClip, frightPlace, isFrightPlaced) = (name, place ?? Vector3.zero, place != null);
        stillUntil = Time.time + silence;
    }

    // Nothing but steps and voices, for as long as the host holds his breath.
    public void Hold(float seconds) => stillUntil = Mathf.Max(stillUntil, Time.time + seconds);

    // The one place for steps: of the players and of the friends. Loudness as in Player.Step, from 0 to 1.
    public void Step(Vector3 feet, float loudness)
    {
        AudioSource source = Play("Step " + FloorAt(feet).ToString().ToLowerInvariant(), feet, loudness * Random.Range(0.9f, 1.1f));
        source.pitch = Random.Range(0.92f, 1.08f);
    }

    public Floor FloorAt(Vector3 feet)
    {
        int count = Physics.OverlapSphereNonAlloc(feet, 0.15f, under, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide), top = -1;
        for (int i = 0; i < count; i++)
        {
            var ground = under[i].GetComponentInParent<Ground>();
            if (ground != null) top = Mathf.Max(top, (int)ground.Floor);
        }
        if (top >= 0) return (Floor)top;
        Room room = RoomAt(feet);
        int kind = room == null ? -1 : KindOf(room);
        if (kind >= 0) return Rooms[kind].floor;
        // The great hall has a ring of stone in its boards. The stairs stand over a part of it, so only at the height of the floor.
        float distance = Vector2.Distance(new Vector2(feet.x, feet.z), RingMiddle);
        return feet.y < 0.1f && distance > RingInside && distance < RingOutside ? Floor.Stone : Floor.Wood;
    }

    // ---- Every frame ----

    void LateUpdate()
    {
        if (ears == null || !ears.isActiveAndEnabled) ears = FindAnyObjectByType<AudioListener>();
        if (ears == null) return;
        float delta = Time.deltaTime;
        bool isStill = Time.time < stillUntil;
        if (!isStill && frightClip != null) Come();
        still = Mathf.MoveTowards(still, isStill ? 0f : 1f, delta * (isStill ? 4f : 0.25f));
        talk = Mathf.MoveTowards(talk, IsTalking() ? UnderVoices : 1f, delta * 2f);
        danger = Mathf.MoveTowards(danger, Mathf.Clamp01(Danger), delta * (Danger > danger ? 0.5f : 0.1f));

        MixMusic(delta);
        MixAir(delta);
        Muffle(delta);
        ListenFar(delta);
    }

    void MixMusic(float delta)
    {
        bool isOther = wantedPiece != "";
        if (isOther && (piece.clip == null || piece.clip.name != wantedPiece) && piece.volume < 0.01f)
        {
            piece.clip = Pick(wantedPiece);
            piece.Play();
        }
        bool isRight = isOther && piece.clip != null && piece.clip.name == wantedPiece;
        float room = still * talk * (Time.time < stingUntil ? 0.15f : 1f) * MusicLoud;
        music = Mathf.MoveTowards(music, isOther ? 0f : 1f, delta / 2.5f);
        piece.volume = Mathf.MoveTowards(piece.volume, isRight ? room : 0f, delta / 2.5f);
        if (!isOther && piece.volume == 0f && piece.isPlaying) piece.Stop();
        float at = danger * 4f;
        int from = Mathf.Min((int)at, 3);
        for (int i = 0; i < layers.Length; i++) layers[i].volume = Mathf.Lerp(Curves[i][from], Curves[i][from + 1], at - from) * music * room;
        breath.volume = Mathf.InverseLerp(FearedBreath, 1f, danger) * still;
    }

    void MixAir(float delta)
    {
        Room room = RoomAt(ears.transform.position);
        int kind = room == null ? -1 : KindOf(room);
        string name = kind < 0 ? HallAir : Rooms[kind].air;
        if (air.clip == null || air.clip.name != name && oldAir.volume < 0.01f)
        {
            (air, oldAir) = (oldAir, air);
            air.clip = Pick(name);
            air.volume = 0f;
            air.Play();
        }
        float loud = still * Mathf.Lerp(talk, 1f, 0.5f) * AirLoud;
        air.volume = Mathf.MoveTowards(air.volume, loud, delta / (still < 1f ? 0.25f : 1.5f));
        oldAir.volume = Mathf.MoveTowards(oldAir.volume, 0f, delta / 1.5f);
        if (oldAir.volume == 0f && oldAir.isPlaying) oldAir.Stop();
    }

    // What stands behind a wall is dull and soft. Looked at ten times a second, and it slides, so that a corner does not click.
    void Muffle(float delta)
    {
        untilLook -= delta;
        bool isLooking = untilLook <= 0f;
        if (isLooking) untilLook = 0.1f;
        foreach (Sound sound in sounds)
        {
            if (!sound.Source.isPlaying) continue;
            if (sound.Source.loop)
            {
                if (sound.On == null)
                {
                    sound.Source.Stop();
                    continue;
                }
                sound.Source.transform.position = sound.On.position;
            }
            if (isLooking || sound.Behind < 0f)
            {
                float wanted = sound.IsFar || IsBehindWall(sound.Source.transform.position) ? 1f : 0f;
                sound.Behind = sound.Behind < 0f ? wanted : Mathf.MoveTowards(sound.Behind, wanted, 0.35f);
            }
            sound.Wall.cutoffFrequency = OpenTone * Mathf.Pow(WallTone / OpenTone, sound.Behind);
            // What is far has the walls in its sound already.
            sound.Source.volume = sound.Loudness * (sound.IsFar ? still : Mathf.Lerp(1f, WallLoud, sound.Behind));
        }
    }

    void ListenFar(float delta)
    {
        untilFar -= delta;
        // Not under a voice, not in a silence, and not while something is really there.
        if (untilFar > 0f || still < 1f || talk < 1f || danger > 0.7f) return;
        PlayFar();
    }

    // ---- The parts ----

    void PlayFar()
    {
        untilFar = Random.Range(FarShortest, FarLongest) * Mathf.Lerp(1f, 0.6f, danger);
        float all = 0f;
        for (int i = 0; i < FarNames.Length; i++) if (i != lastFar) all += FarOften[i];
        float left = Random.Range(0f, all);
        int chosen = lastFar == 0 ? 1 : 0;
        for (int i = 0; i < FarNames.Length; i++)
        {
            if (i == lastFar) continue;
            chosen = i;
            left -= FarOften[i];
            if (left < 0f) break;
        }
        lastFar = chosen;
        // Steps are above you, the rest is somewhere beside or behind you.
        Transform head = ears.transform;
        Vector3 way = Quaternion.Euler(0f, head.eulerAngles.y + Random.Range(60f, 300f), 0f) * Vector3.forward;
        Vector3 place = head.position + (FarNames[chosen] == "Far steps" ? way * 3f + Vector3.up * 5f : way * Random.Range(13f, 20f) + Vector3.up * Random.Range(-3f, 4f));
        AudioSource source = Play(FarNames[chosen], place, 1f, null, false, true);
        source.pitch = Random.Range(0.88f, 1.08f);
    }

    void Come()
    {
        if (isFrightPlaced) Play(frightClip, frightPlace);
        else
        {
            sting.clip = Pick(frightClip);
            sting.Play();
            stingUntil = Time.time + sting.clip.length;
        }
        frightClip = null;
    }

    static bool IsTalking()
    {
        foreach (Speaker who in Speakers)
        {
            Voice voice = Voice.Of(who);
            if (voice != null && voice.Source.isPlaying) return true;
        }
        return false;
    }

    // The things themselves and people do not count, only what stands in between.
    bool IsBehindWall(Vector3 place)
    {
        Vector3 from = ears.transform.position, way = place - from;
        float length = way.magnitude - 0.5f;
        if (length <= 0f) return false;
        return Physics.Raycast(from, way, out RaycastHit hit, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController);
    }

    Room RoomAt(Vector3 place)
    {
        foreach (Room room in rooms)
            if (room.Bounds.Contains(room.transform.InverseTransformPoint(place))) return room;
        return null;
    }

    static int KindOf(Room room) => Array.FindIndex(Rooms, r => room.Name.Contains(r.word));

    AudioClip Pick(string name)
    {
        if (!groups.TryGetValue(name, out AudioClip[] clips)) throw new ArgumentException($"There is no sound {name}.");
        last.TryGetValue(name, out AudioClip before);
        int was = Array.IndexOf(clips, before);
        AudioClip clip = clips[was < 0 ? Random.Range(0, clips.Length) : clips.Length == 1 ? 0 : (was + Random.Range(1, clips.Length)) % clips.Length];
        last[name] = clip;
        return clip;
    }

    AudioSource Play(string name, Vector3 place, float loudness, Transform on, bool isLoop, bool isFar = false)
    {
        Sound sound = sounds.Find(s => !s.Source.isPlaying);
        if (sound == null)
        {
            sound = new Sound { Source = new GameObject("Sound").AddComponent<AudioSource>() };
            sound.Source.transform.SetParent(transform, false);
            sound.Wall = sound.Source.gameObject.AddComponent<AudioLowPassFilter>();
            (sound.Source.spatialBlend, sound.Source.dopplerLevel, sound.Source.playOnAwake) = (1f, 0f, false);
            sounds.Add(sound);
        }
        // Behind below 0: not looked at yet.
        (sound.Loudness, sound.Behind, sound.IsFar, sound.On) = (loudness, -1f, isFar, on);
        AudioSource source = sound.Source;
        source.transform.position = place;
        (source.clip, source.volume, source.pitch, source.loop) = (Pick(name), loudness, 1f, isLoop);
        (source.minDistance, source.maxDistance) = isFar ? (9f, 60f) : (2f, 40f);
        source.Play();
        return source;
    }

    // In both ears, the same everywhere.
    AudioSource Flat(string name)
    {
        var source = gameObject.AddComponent<AudioSource>();
        (source.playOnAwake, source.loop, source.volume, source.spatialBlend, source.priority) = (false, true, 0f, 0f, 0);
        if (name != null) source.clip = Pick(name);
        return source;
    }
}
