using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// Everything that is heard and does not belong to one thing: the music, the air of the room you are in, steps, and the castle far away.
// It also tells the Ears of every sound in the castle where it comes from and what walls and doors leave of it.
// The volume of the player is already on the listener (Settings.Apply), so nothing here knows about it.
// After everybody has moved, so that a voice is where the head is.
[DefaultExecutionOrder(30)]
public class Mixer : MonoBehaviour
{
    static readonly string[] LayerNames = { "Music calm", "Music curious", "Music afraid", "Music hunted" };
    // Volume of every layer at danger 0, 0.25, 0.5, 0.75 and 1.
    static readonly float[][] Curves = { new[] { 1f, 0.75f, 0.2f, 0f, 0f }, new[] { 0f, 0.9f, 0.55f, 0f, 0f }, new[] { 0f, 0.1f, 0.9f, 1f, 0.7f }, new[] { 0f, 0f, 0f, 0.55f, 1f } };
    // Seconds, damp and wet are the echo: how long, how dull and how much. A corridor has the echo of its length.
    static readonly (string word, string air, Floor floor, float seconds, float damp, float wet)[] Rooms =
    {
        ("Dining", "Room dining hall", Floor.Stone, 2f, 0.4f, 0.3f), ("edroom", "Room bedroom", Floor.Wood, 0.5f, 0.75f, 0.15f), ("Library", "Room library", Floor.Wood, 0.45f, 1f, 0.1f),
        ("Bath", "Room bath house", Floor.Tiles, 3.4f, 0.05f, 0.45f), ("Chair", "Room chairs", Floor.Wood, 0.9f, 0.5f, 0.2f), ("Clock", "Room clock", Floor.Stone, 1.6f, 0.3f, 0.3f),
        ("gallery", "Room gallery", Floor.Wood, 1.3f, 0.5f, 0.25f), ("Cellar", "Room wine cellar", Floor.Stone, 1.4f, 0.8f, 0.35f), ("Crypt", "Room cellar", Floor.Stone, 1.4f, 0.8f, 0.35f), ("Drug", "Room cellar", Floor.Stone, 1.1f, 0.8f, 0.3f), ("Witch", "Room cellar", Floor.Stone, 1.9f, 0.6f, 0.4f), ("Throne", "Room cellar", Floor.Stone, 2.1f, 0.5f, 0.4f), ("Glutton", "Room cellar", Floor.Stone, 1.7f, 0.6f, 0.4f), ("Orangery", "Room orangery", Floor.Stone, 1.9f, 0.25f, 0.35f), ("Jester", "Room theatre", Floor.Stone, 0.9f, 0.75f, 0.2f), ("Ballroom", "Room ballroom", Floor.Stone, 2.2f, 0.35f, 0.4f), ("Wedding", "Room wedding", Floor.Stone, 1.8f, 0.5f, 0.35f), ("orridor", "Corridor draught", Floor.Stone, 0f, 0.4f, 0.3f), ("orture", "Room torture", Floor.Stone, 1.5f, 0.6f, 0.35f),
        ("itchen", "Room kitchen", Floor.Tiles, 1.1f, 0.3f, 0.25f), ("Duct", "Corridor draught", Floor.Stone, 0.35f, 0.7f, 0.3f), ("Yard", "Air yard", Floor.Stone, 1.3f, 0.6f, 0.08f), ("Van", "Air van", Floor.Wood, 0.25f, 1f, 0.05f),
        ("Gullet", "Corridor draught", Floor.Water, 0.5f, 0.9f, 0.25f), ("Corkscrew", "Corridor draught", Floor.Carpet, 0f, 0.4f, 0.3f), ("Cliff", "Corridor draught", Floor.Carpet, 0f, 0.3f, 0.4f), ("Split", "Corridor draught", Floor.Stone, 1.5f, 0.5f, 0.35f), ("Armoury", "Room armoury", Floor.Stone, 1.6f, 0.35f, 0.35f), ("Upside", "Room upside", Floor.Stone, 0.9f, 0.6f, 0.25f), ("Gambling", "Room gambling", Floor.Wood, 0.7f, 0.85f, 0.2f)
    };
    static readonly string[] FarNames = { "Far door", "Far steps", "Far laugh", "Far dragging", "Far pipes", "Muffled scream", "Real door slams", "Far creaks", "Far chains", "Rats", "Real heels", "Stone drips" };
    // A laugh and a scream are only strange while they are rare.
    static readonly float[] FarOften = { 0.5f, 0.6f, 0.35f, 0.8f, 0.6f, 0.25f, 0.8f, 1.1f, 0.5f, 0.6f, 0.5f, 0.5f };
    // A recording below the air, by the word of Rooms; the same name with "dread" behind it takes its place. The bedroom has none: there you are safe.
    static readonly Dictionary<string, string> Beds = new Dictionary<string, string>
    {
        ["Dining"] = "Bed hall", ["gallery"] = "Bed hall", ["Library"] = "Bed library", ["Upside"] = "Bed library", ["Chair"] = "Bed library", ["Bath"] = "Bed bath", ["orridor"] = "Bed corridor", ["Crypt"] = "Bed corridor", ["Drug"] = "Bed corridor", ["Witch"] = "Bed corridor", ["Throne"] = "Bed hall", ["Glutton"] = "Bed corridor", ["Orangery"] = "Bed corridor", ["Jester"] = "Bed hall", ["Ballroom"] = "Bed hall", ["Wedding"] = "Bed hall", ["Gullet"] = "Bed corridor", ["Corkscrew"] = "Bed corridor", ["Cliff"] = "Bed corridor", ["Split"] = "Bed corridor", ["orture"] = "Bed corridor", ["Cellar"] = "Bed corridor", ["itchen"] = "Bed corridor", ["Armoury"] = "Bed corridor", ["Gambling"] = "Bed hall"
    };
    const string HallBed = "Bed hall";
    static readonly Speaker[] Speakers = (Speaker[])Enum.GetValues(typeof(Speaker));

    const string HallAir = "Hall air";
    const float HallSeconds = 2.8f, HallDamp = 0.35f, HallWet = 0.3f, FarWet = 0.12f;
    const float RingInside = 5.6f, RingOutside = 7f, WallTone = 750f, OpenTone = 22000f, FearedBreath = 0.55f, EveningBreath = 0.35f, Near = 0.5f;
    // Rays a frame, and how many sounds get two ears.
    const int Rays = 4, Located = 12;
    const float KeepPace = 2.5f;
    static readonly Vector2 RingMiddle = new Vector2(0f, 9f);
    static float MusicLoud = 0.35f, AirLoud = 0.7f, BedLoud = 0.5f, FarShortest = 18f, FarLongest = 50f, UnderVoices = 0.4f, WallLoud = 0.45f;

    class Sound
    {
        public AudioSource Source;
        public Ears Ears;
        // Made here, and used again for something else. The others belong to a thing in the castle.
        public bool IsOwn;
        public float Loudness;
        public bool IsFar;
        public Transform On;
        // What distance leaves of it.
        public Func<float, float> Fade;
        // For who knows the way better than the walls do; it may answer nothing.
        public Func<Vector3, Ways.Way?> Known;
        // How it gets here, and how that is heard now: Aside is where it seems to be, seen from where it is.
        public Ways.Way Way;
        public Vector3 Aside;
        public float Behind, Longer, Distance;
        public bool IsLocated;
        // Voices go through a duct from end to end (Ducts.Calls).
        public bool IsTalk;
        // How much of it the room gives back, and how much is wanted.
        public float Wet, WetWanted;
    }

    // Something that goes on for as long as somebody asks for it.
    class Kept
    {
        public string Name;
        public Sound Sound;
        public float Wanted;
        public int Frame;
    }

    public AudioClip[] Clips;

    public static Mixer Here { get; private set; }

    // 0 is a holiday, 1 is somebody right behind you. Set it as often as you like: the music takes its time, more to calm down than to get scared.
    [NonSerialized] public float Danger;
    // No music. The air stays: when that is gone too, he is near (DreadRules).
    [NonSerialized] public bool IsQuiet;
    // How much of the music is for ChaseMusic instead of the layers.
    [NonSerialized] public float Chase;
    // How much of the layers made place for the last day, and for the trip of whoever plays here.
    [NonSerialized] public float ForLastDay, ForTrip;
    // How loud your own breath is and how fast. Null: as much as there is to be afraid of, as in the evening.
    [NonSerialized] public (float Loud, float Pace)? Breath;
    // Less while somebody talks, so that everybody can be understood.
    public float UnderTalk => talk;
    // What is left of everything that things make; a film turns it down, and people are still heard.
    [NonSerialized] public float Things = 1f;
    // What the moment leaves of all music, and of a piece that plays on through a silence.
    public float MusicRoom { get; private set; }
    public float TuneRoom { get; private set; }
    // The clock, the wind: what belongs to the castle itself and dies away with the rest in Hold.
    [NonSerialized] public AudioSource[] Airs = new AudioSource[0];

    readonly Dictionary<string, AudioClip[]> groups = new Dictionary<string, AudioClip[]>();
    readonly Dictionary<string, AudioClip> last = new Dictionary<string, AudioClip>();
    readonly List<Sound> sounds = new List<Sound>();
    readonly List<Kept> keeps = new List<Kept>();
    readonly Collider[] under = new Collider[16];
    AudioSource[] layers;
    AudioSource piece, sting, air, oldAir, breath, bed, dreadBed;
    readonly List<Sound> near = new List<Sound>();
    Room[] rooms;
    Ways.Gap[] gaps = new Ways.Gap[0];
    AudioListener ears;
    Echoes echoes;
    int here = -1, turn, set = -1;
    float danger, music = 1f, still = 1f, stillUntil, dying = 1f, frightLoud, stingLoud, rest = 1f, stingUntil, talk = 1f, untilFar, untilLook;
    string wantedPiece = "", frightClip;
    Vector3 frightPlace;
    bool isFrightPlaced;
    int lastFar = -1;

    // For Ringing: what is not at a place, and how far the music has gone.
    public AudioSource[] Everywhere => layers.Concat(new[] { piece, sting, air, oldAir, breath, bed, dreadBed }).ToArray();
    public float Fear { get => danger; set => danger = value; }

    // Where the air of the room is, in seconds. The pendulum and the walls of the cellar follow it (RoomSound.PendulumSwing, CellarBreath).
    public float AirTime => air.time;

    void Awake()
    {
        Here = this;
        rooms = FindObjectsByType<Room>();
        foreach (var group in Clips.GroupBy(c => Group(c.name))) groups[group.Key] = group.ToArray();
        layers = Array.ConvertAll(LayerNames, name => Flat(name));
        (piece, sting, air, oldAir, breath) = (Flat(null), Flat(null), Flat(null), Flat(null), Flat("Breath rushed"));
        (bed, dreadBed) = (Flat(null), Flat(null));
        sting.loop = false;
        breath.Play();
        untilFar = FarLongest;
        echoes = new GameObject("Echo", typeof(AudioSource)).AddComponent<Echoes>();
        echoes.transform.SetParent(transform, false);
    }

    void Start()
    {
        foreach (AudioSource source in FindObjectsByType<AudioSource>())
        {
            // What is everywhere has no place, and what is new has its Ears already.
            if (source.spatialBlend < 0.5f || source.GetComponent<Ears>() != null) continue;
            float close = source.minDistance;
            Add(source, source.gameObject.AddComponent<Ears>(), distance => close / Mathf.Max(close, distance));
        }
        // At exactly the same moment, otherwise the drums do not fit the strings.
        double start = AudioSettings.dspTime + 0.3;
        Ringing.Give(this, layers, 0.3f);
        foreach (AudioSource layer in layers) layer.PlayScheduled(start);
        Tune.Slider("Sound/Danger", () => Danger, v => Danger = v, 0f, 1f, this, false);
        Tune.Slider("Sound/Music", () => MusicLoud, v => MusicLoud = v, 0f, 1f);
        Tune.Slider("Sound/Air", () => AirLoud, v => AirLoud = v, 0f, 1f);
        Tune.Slider("Sound/Real beds", () => BedLoud, v => BedLoud = v, 0f, 1f);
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

    // The clock room keeps the time itself. Only where that air is heard, and only when it is off.
    public void FollowAir(string name, float time)
    {
        if (air.clip != null && air.clip.name == name && Mathf.Abs(air.time - time) > 0.12f) air.time = time;
    }

    // Unpacks sounds before they are needed, in the background (MixerSetup.Unpack).
    public void Prepare(string[] names)
    {
        foreach (string name in names)
            foreach (AudioClip clip in groups[name]) clip.LoadAudioData();
    }

    // "Step wood 1" to "8" are variations of "Step wood".
    public static string Group(string name) => name.TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');

    // One sound at a place. Of "Chain clink 1" to "4" you ask for "Chain clink", and never get the same one twice in a row.
    public AudioSource Play(string name, Vector3 place, float loudness = 1f) => Play(name, place, loudness, null, false);

    // Goes on until you call Stop on what you get, or until the thing it sits on is gone.
    public AudioSource Loop(string name, Transform on, float loudness = 1f) => Play(name, on.position, loudness, on, true);

    // The same, but asked for in every frame: it comes and goes without a click, and may change all the time.
    public void Keep(string name, Transform on, float loudness, float pitch = 1f)
    {
        Kept kept = null;
        // A loop and no Find: every frame, and this leaves no garbage.
        foreach (Kept one in keeps) if (one.Name == name && one.Sound.On == on) kept = one;
        if (kept == null)
        {
            AudioSource source = Loop(name, on, 0f);
            keeps.Add(kept = new Kept { Name = name, Sound = sounds.Find(s => s.Source == source) });
        }
        (kept.Wanted, kept.Frame, kept.Sound.Source.pitch) = (loudness, Time.frameCount, pitch);
    }

    // Where there are no rooms the story says where you are, by a word of Rooms. Then there is no castle around you to hear either. Null gives the rooms back.
    public void Place(string word)
    {
        set = word == null ? -1 : Array.FindIndex(Rooms, r => r.word == word);
        if (word != null && set < 0) throw new ArgumentException($"There is no place {word}.");
    }

    // A sound in the castle that somebody else plays and moves. Gone when its source is.
    public void Add(AudioSource source, Ears on, Func<float, float> fade, Func<Vector3, Ways.Way?> known = null)
    {
        (source.spread, source.panStereo) = (0f, 0f);
        var sound = new Sound { Source = source, Ears = on, Fade = fade, IsTalk = source.GetComponent<TalkVoice>() != null, Known = known };
        sounds.Add(sound);
        Look(sound);
        Settle(sound);
    }

    // Another piece instead of the layers: "Music host" or "Music safe". Nothing or null gives the layers back.
    public void Piece(string name = null) => wantedPiece = name ?? "";

    // "Music won", "Music lost", "Music caught" or "He runs". The music makes room for it.
    public void Sting(string name)
    {
        (sting.clip, sting.loop, stingLoud) = (Pick(name), false, 1f);
        sting.Play();
        stingUntil = Time.time + sting.clip.length;
    }

    // Over the names at the end: also heard when everything else has been told to be silent.
    public void Credits(string name)
    {
        Sting(name);
        (sting.loop, stingUntil) = (true, float.PositiveInfinity);
    }

    // Everything falls away, the silence lasts, and only then it comes. Without a place it is everywhere.
    public void Frighten(string name, float silence = 1.4f, Vector3? place = null, float loudness = 1f)
    {
        frightLoud = loudness;
        (frightClip, frightPlace, isFrightPlaced) = (name, place ?? Vector3.zero, place != null);
        (stillUntil, dying) = (Time.time + silence, 20f);
    }

    // Real silence: music, wind, clock and the air of the room are gone within a second, and only come back slowly after this time.
    // What people do is still heard. Call it again to keep it longer, every frame if you like.
    public void Hold(float seconds)
    {
        if (Time.time >= stillUntil) dying = 1f;
        stillUntil = Mathf.Max(stillUntil, Time.time + seconds);
    }

    // The end of a Hold, all at once. A fright that is on its way keeps its silence.
    public void Wake()
    {
        if (frightClip == null) (still, stillUntil) = (1f, Time.time);
    }

    // The one place for steps: of the players and of the friends. Loudness as in Player.Step, from 0 to 1. A heavy body has a lower pitch.
    public void Step(Vector3 feet, float loudness, Tread tread = Tread.Step, float pitch = 1f)
    {
        AudioSource source = Play($"{tread} {FloorAt(feet).ToString().ToLowerInvariant()}", feet, loudness * Random.Range(0.9f, 1.1f));
        (source.pitch, source.minDistance) = (pitch * Random.Range(0.96f, 1.04f), 3f);
    }

    // Also where the room does not stand on this computer: then the floor that most of it has.
    public Floor FloorIn(RoomSpot spot)
    {
        if (House.Now.IsPlaced(spot.Room)) return FloorAt(House.Now.World(spot));
        int kind = KindOf(House.Now.Rooms[spot.Room]);
        return kind < 0 ? Floor.Wood : Rooms[kind].floor;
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
        int kind = KindAt(feet);
        if (kind >= 0) return Rooms[kind].floor;
        // The great hall has a ring of stone in its boards. The stairs stand over a part of it, so only at the height of the floor.
        float distance = Vector2.Distance(new Vector2(feet.x, feet.z), RingMiddle);
        return feet.y < 0.1f && distance > RingInside && distance < RingOutside ? Floor.Stone : Floor.Wood;
    }

    // ---- Every frame ----

    void LateUpdate()
    {
        if (!FindEars()) return;
        float delta = Time.deltaTime;
        bool isStill = Time.time < stillUntil;
        if (!isStill && frightClip != null) Come();
        still = Mathf.MoveTowards(still, isStill ? 0f : 1f, delta * (isStill ? dying : 0.15f));
        talk = Mathf.MoveTowards(talk, IsTalking() || Voice.IsFriendTalking ? UnderVoices : 1f, delta * 2f);
        danger = Mathf.MoveTowards(danger, Mathf.Clamp01(Danger), delta * (Danger > danger ? 0.5f : 0.2f));
        rest = Mathf.MoveTowards(rest, IsQuiet ? 0f : 1f, delta / (IsQuiet ? 4f : 1.5f));

        MixMusic(delta);
        MixAir(delta);
        MixEcho();
        KeepUp(delta);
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
        TuneRoom = talk * (Time.time < stingUntil ? 0.15f : 1f) * MusicLoud * Ringing.Share;
        float room = MusicRoom = still * rest * TuneRoom;
        music = Mathf.MoveTowards(music, isOther ? 0f : 1f, delta / 2.5f);
        piece.volume = Mathf.MoveTowards(piece.volume, isRight ? room : 0f, delta / 2.5f);
        if (!isOther && piece.volume == 0f && piece.isPlaying) piece.Stop();
        float at = danger * 4f;
        int from = Mathf.Min((int)at, 3);
        for (int i = 0; i < layers.Length; i++) layers[i].volume = Mathf.Lerp(Curves[i][from], Curves[i][from + 1], at - from) * music * (1f - Chase) * (1f - ForLastDay) * (1f - ForTrip) * room;
        sting.volume = stingLoud * Mathf.Lerp(talk, 1f, 0.5f);
        (float loud, float pace) = Breath ?? (Mathf.InverseLerp(FearedBreath, 1f, danger) * EveningBreath * still, 1f);
        (breath.volume, breath.pitch) = (loud, pace);
    }

    // Whatever was not asked for any more dies away. Who moves after the Mixer asked for it in the frame before.
    void KeepUp(float delta)
    {
        for (int i = keeps.Count - 1; i >= 0; i--)
        {
            Kept kept = keeps[i];
            bool isGone = kept.Sound.On == null;
            bool isAsked = kept.Frame >= Time.frameCount - 1;
            float wanted = isAsked ? kept.Wanted : 0f;
            kept.Sound.Loudness = Mathf.MoveTowards(kept.Sound.Loudness, wanted, delta * KeepPace);
            if (!isGone && (isAsked || kept.Sound.Loudness > 0f)) continue;
            kept.Sound.Source.Stop();
            keeps.RemoveAt(i);
        }
    }

    void MixAir(float delta)
    {
        int kind = KindHere;
        string name = kind < 0 ? HallAir : Rooms[kind].air;
        if (air.clip == null || air.clip.name != name && oldAir.volume < 0.01f)
        {
            (air, oldAir) = (oldAir, air);
            air.clip = Pick(name);
            air.volume = 0f;
            air.Play();
        }
        float loud = still * Mathf.Lerp(talk, 1f, 0.5f) * AirLoud;
        air.volume = Mathf.MoveTowards(air.volume, loud, delta / (still < 1f ? 0.05f : 1.5f));
        oldAir.volume = Mathf.MoveTowards(oldAir.volume, 0f, delta / 1.5f);
        if (oldAir.volume == 0f && oldAir.isPlaying) oldAir.Stop();
        string under = kind < 0 ? HallBed : Beds.TryGetValue(Rooms[kind].word, out string found) ? found : null;
        // In the evening it is only when he is near, at the end of the night always.
        bool isOut = Night.Now != null && Night.Now.State.Phase is (NightPhase.Out or NightPhase.Demon);
        float dread = Mathf.Max(Mathf.InverseLerp(0.1f, 0.6f, danger), isOut ? (LastDay.Now.IsUnderway ? 1f : Night.Now.Danger) * 0.8f : 0f);
        float loudest = loud / AirLoud * BedLoud;
        MixBed(bed, under, loudest * Mathf.Sqrt(1f - dread), delta);
        MixBed(dreadBed, under == null ? null : under + " dread", loudest * Mathf.Sqrt(dread), delta);
    }

    // Another place: first silent, then the new one from anywhere in the middle, so that a room never begins the same.
    void MixBed(AudioSource source, string name, float loud, float delta)
    {
        bool isRight = source.clip != null && source.clip.name == name;
        if (!isRight && name != null && source.volume == 0f)
        {
            source.clip = Pick(name);
            source.time = Random.Range(0f, source.clip.length * 0.9f);
            isRight = true;
        }
        source.volume = Mathf.MoveTowards(source.volume, isRight ? loud : 0f, delta / (still < 1f ? 0.05f : 1.5f));
        if (source.volume == 0f) source.Pause();
        else if (!source.isPlaying) source.Play();
    }

    void MixEcho()
    {
        (float seconds, float damp, _) = EchoOf(KindHere, here < 0 ? null : rooms[here]);
        echoes.Become(seconds, damp);
    }

    static (float seconds, float damp, float wet) EchoOf(int kind, Room room)
    {
        if (kind < 0) return (HallSeconds, HallDamp, HallWet);
        // Bent or narrow, the longest side is what you hear.
        float seconds = Rooms[kind].seconds > 0f || room == null ? Rooms[kind].seconds : Mathf.Clamp(0.5f + 0.06f * Mathf.Max(room.Bounds.size.x, room.Bounds.size.z), 0.7f, 2.4f);
        return (seconds, Rooms[kind].damp, Rooms[kind].wet);
    }

    bool FindEars()
    {
        if (ears == null || !ears.isActiveAndEnabled) ears = FindAnyObjectByType<AudioListener>();
        return ears != null;
    }

    // What stands behind a wall is dull and soft, and through an open door it comes from the doorway. A few sounds are looked at
    // every frame, in turn, and what is heard slides, so that a corner does not click.
    void Muffle(float delta)
    {
        here = Array.IndexOf(rooms, RoomAt(ears.transform.position));
        untilLook -= delta;
        if (untilLook <= 0f)
        {
            untilLook = 0.1f;
            Tidy();
        }
        for (int i = 0, left = Rays; i < sounds.Count && left > 0; i++)
        {
            turn = (turn + 1) % sounds.Count;
            if (sounds[turn].Source == null || !sounds[turn].Source.isPlaying) continue;
            Look(sounds[turn]);
            left--;
        }
        float soon = 1f - Mathf.Exp(-9f * delta);
        foreach (Sound sound in sounds)
        {
            if (sound.Source == null || !sound.Source.isPlaying) continue;
            if (sound.IsOwn && sound.Source.loop)
            {
                if (sound.On == null)
                {
                    sound.Source.Stop();
                    continue;
                }
                sound.Source.transform.position = sound.On.position;
            }
            sound.Behind = Mathf.MoveTowards(sound.Behind, sound.Way.Behind, delta * 3.5f);
            sound.Longer = Mathf.Lerp(sound.Longer, Longer(sound), soon);
            sound.Wet = Mathf.Lerp(sound.Wet, sound.WetWanted, soon);
            sound.Aside = Vector3.Lerp(sound.Aside, sound.Way.From - sound.Source.transform.position, soon);
            if (sound.IsOwn) sound.Source.volume = sound.Loudness * Things * (sound.IsFar ? still : 1f);
            Aim(sound);
        }
    }

    // Everything that belongs to the moment, ten times a second: the doors, who is gone, and which sounds are near.
    void Tidy()
    {
        if (House.Now != null) gaps = House.Now.Gaps(rooms);
        sounds.RemoveAll(s => s.Source == null);
        near.Clear();
        foreach (Sound sound in sounds)
        {
            sound.IsLocated = false;
            if (!sound.Source.isPlaying) continue;
            sound.Distance = (sound.Source.transform.position - ears.transform.position).sqrMagnitude;
            near.Add(sound);
        }
        near.Sort((a, b) => a.Distance.CompareTo(b.Distance));
        for (int i = 0; i < near.Count && i < Located; i++) near[i].IsLocated = true;
    }

    void Look(Sound sound)
    {
        if (!FindEars()) return;
        Vector3 place = sound.Source.transform.position, ear = ears.transform.position;
        // What is far has the walls in its sound already.
        sound.Way = sound.IsFar ? new Ways.Way { From = place, Length = (place - ear).magnitude, Behind = 1f } : sound.Known?.Invoke(ear) ?? Way(ear, place);
        // From far away you hear more of the room than of the thing.
        sound.WetWanted = sound.IsFar ? FarWet : EchoOf(KindAt(place), RoomAt(place)).wet * Mathf.Min(2.5f, 1f + sound.Way.Length / 8f);
    }

    // From the ears of whoever plays here, straight.
    public float Far(Vector3 place) => FindEars() ? (place - ears.transform.position).magnitude : float.PositiveInfinity;

    // How a sound gets from a place to an ear, whoever that belongs to.
    public Ways.Way Way(Vector3 ear, Vector3 place) => IsBehindWall(ear, place)
        ? Ways.Find(ear, Array.IndexOf(rooms, RoomAt(ear)), place, Array.IndexOf(rooms, RoomAt(place)), gaps, rooms.Length, WallLoud)
        : new Ways.Way { From = place, Length = (place - ear).magnitude };

    // At once as it is, for a sound that begins.
    void Settle(Sound sound)
    {
        if (ears == null) return;
        (sound.Behind, sound.Longer, sound.Wet, sound.Aside, sound.IsLocated) = (sound.Way.Behind, Longer(sound), sound.WetWanted, sound.Way.From - sound.Source.transform.position, true);
        Aim(sound);
        sound.Ears.Forget();
    }

    // Unity counts the straight distance. What the way around takes off besides.
    float Longer(Sound sound)
    {
        float straight = sound.Fade((sound.Source.transform.position - ears.transform.position).magnitude);
        return straight <= 0f ? 0f : Mathf.Min(1f, sound.Fade(sound.Way.Length) / straight);
    }

    void Aim(Sound sound)
    {
        Vector3 way = ears.transform.InverseTransformDirection(StrangeHall.Seen(sound.Source.transform.position) + sound.Aside - ears.transform.position);
        // Against your own body there is no left or right.
        float apart = Mathf.Clamp01(way.magnitude / Near) * sound.Source.spatialBlend;
        float tone = OpenTone * Mathf.Pow(WallTone / OpenTone, Mathf.Min(sound.Behind, 1.2f));
        float loud = sound.IsFar ? 1f : Mathf.Pow(WallLoud, sound.Behind) * sound.Longer;
        if (Array.IndexOf(Airs, sound.Source) >= 0) loud *= still;
        if (Ducts.Now != null && !sound.IsTalk && !sound.IsFar) loud *= Ducts.Now.Lets(ears.transform.position, sound.Source.transform.position);
        sound.Ears.Echoes = echoes;
        sound.Ears.Aim(way, apart, tone, loud, sound.Wet, sound.IsLocated && Settings.Headphones.IsOn);
    }

    void ListenFar(float delta)
    {
        untilFar -= delta;
        // Not outside, not under a voice, not in a silence, and not while something is really there.
        if (set >= 0 || untilFar > 0f || still < 1f || talk < 1f || danger > 0.7f) return;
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
        if (isFrightPlaced) Play(frightClip, frightPlace, frightLoud);
        else
        {
            (sting.clip, stingLoud) = (Pick(frightClip), frightLoud);
            sting.Play();
            stingUntil = Time.time + sting.clip.length;
        }
        frightClip = null;
    }

    public static bool IsTalking()
    {
        foreach (Speaker who in Speakers)
        {
            Voice voice = Voice.Of(who);
            if (voice != null && voice.Source.isPlaying) return true;
        }
        return false;
    }

    // The things themselves and people do not count, only what stands in between.
    static bool IsBehindWall(Vector3 from, Vector3 place)
    {
        Vector3 way = place - from;
        float length = way.magnitude - 0.5f;
        if (length <= 0f) return false;
        return Physics.Raycast(from, way, out RaycastHit hit, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController);
    }

    public Room RoomAt(Vector3 place)
    {
        if (House.Now != null) return House.Now.Rooms[House.Now.RoomAt(place)];
        foreach (Room room in rooms)
            if (room.Bounds.Contains(room.transform.InverseTransformPoint(place))) return room;
        return null;
    }

    static readonly int DuctKindOf = Array.FindIndex(Rooms, r => r.word == "Duct");

    int KindHere => set >= 0 ? set : Ducts.Now != null && Ducts.Now.HasMe ? DuctKindOf : here < 0 ? -1 : KindOf(rooms[here]);

    int KindAt(Vector3 place)
    {
        if (set >= 0) return set;
        if (Ducts.Now != null && Ducts.Now.Has(place)) return DuctKindOf;
        Room room = RoomAt(place);
        return room == null ? -1 : KindOf(room);
    }

    static int KindOf(Room room)
    {
        for (int i = 0; i < Rooms.Length; i++) if (room.Name.Contains(Rooms[i].word)) return i;
        return -1;
    }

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
        Sound sound = sounds.Find(s => s.IsOwn && !s.Source.isPlaying);
        if (sound == null)
        {
            sound = new Sound { Source = new GameObject("Sound").AddComponent<AudioSource>(), IsOwn = true };
            sound.Source.transform.SetParent(transform, false);
            sound.Ears = sound.Source.gameObject.AddComponent<Ears>();
            AudioSource made = sound.Source;
            sound.Fade = distance => made.minDistance / Mathf.Max(made.minDistance, distance);
            (sound.Source.spatialBlend, sound.Source.dopplerLevel, sound.Source.playOnAwake) = (1f, 0f, false);
            sounds.Add(sound);
        }
        (sound.Loudness, sound.IsFar, sound.On) = (loudness, isFar, on);
        AudioSource source = sound.Source;
        source.transform.position = place;
        (source.clip, source.volume, source.pitch, source.loop) = (Pick(name), loudness, 1f, isLoop);
        (source.minDistance, source.maxDistance) = isFar ? (9f, 60f) : (2f, 40f);
        Look(sound);
        Settle(sound);
        source.Play();
        return source;
    }

    // In both ears, the same everywhere: silent and round and round until the asker says otherwise. It is the asker's to destroy.
    public AudioSource Flat(string name) => Flat(name, gameObject);

    public AudioSource Flat(string name, GameObject on)
    {
        var source = on.AddComponent<AudioSource>();
        (source.playOnAwake, source.loop, source.volume, source.spatialBlend, source.priority) = (false, true, 0f, 0f, 0);
        if (name != null) source.clip = Pick(name);
        return source;
    }
}
