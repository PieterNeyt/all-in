using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The castle is a dollhouse. Somebody lifts the roof, finds you, picks you up to put you with the others, and then somebody lifts his roof.
// The dollhouse stands around the real room, so that it is the same room, with whoever is in it, and nothing goes dark. One piece without a cut.
// Every place is counted from the middle of the dollhouse, in true metres, and follows from the time.
public class TripFinale : TripAct
{
    // The film begins this many seconds later than its own clock.
    public const float Skips = 2.2f;
    const float Falls = 10.75f, Pushed = 9.75f, Trembles = 3.5f, Cracks = 4.7f, Opens = 5.6f, Lifts = 8.2f, Sees = 13.3f, Reaches = 14.6f, Holds = 16.6f, Rises = 17f, Shelf = 21.2f, Dusted = 25.5f, Unroofed = 26.6f, Drops = 30.65f, Lands = 33.7f;
    const float High = 45.5f, Half = 35f;
    // As DollCastle makes them: the walls of every room, and those of the hall.
    const float Rim = 4.6f, HallRim = 8.4f, UnderGallery = 4.7f;
    // As much room as you need to be lifted.
    const float Wide = 1.2f;
    // Where he stands before the table, how far he always leans a little, from his neck to his hips, and from where on nothing of the table is in his way.
    const float TableEdge = -54f, Leans = 8f, Tall = 36f, TableHalf = 61f;
    // How many times larger than people he is, and whoever looks at him.
    public const float Scale = 60f, FarScale = 480f;
    // The pages below this are not seen meanwhile.
    const int Order = 45;

    [Serializable]
    public struct Place
    {
        // As the real room calls itself.
        public string Name;
        public Transform Room, Things;
        // Seen from the dollhouse.
        public Bounds Walls;
        // How high the real room is sawn off, what of the dollhouse makes place for it, and the edge around it.
        public float Saw;
        public GameObject[] Own;
        public GameObject Cap;
        // Of the hall: the edge below its gallery.
        public GameObject LowCap;
    }

    // Of a giant, from his neck, in his own metres.
    static readonly Vector3 EyesAt = new Vector3(0f, 0.2f, 0.06f);

    // Off as long as nobody dreams of it.
    public Transform World;
    // By number of the room; empty where there is none.
    public Place[] Places;
    public Transform Lid, NurseryLid, Empty;
    public Giant Host, FarHost;
    public GiantHand Left, Right, FarLeft, FarRight;
    public Light Sun, Edge, Candle, Gap, Low;
    public Mesh Chunk, Splinter, Sheet;
    public Material Clay, Cloud, Beam;

    // ---- Time and value in turn ----

    static readonly float[]
        // Metres that the lid stands open above your wall.
        Gaps = { Trembles, 0f, Cracks, 0f, Cracks + 0.09f, 0.42f, Cracks + 0.3f, 0.3f, Opens, 0.34f, Opens + 0.25f, 1.4f, Opens + 0.6f, 1.25f, 7f, 3.4f, 7.8f, 3.3f, Lifts, 3.7f },
        // Degrees that it opens further: he lifts it as far as he can, gives it a push, and it falls open on its hinges.
        Swings = { Lifts, 0f, 9.4f, 33f, Falls, 112f, Falls + 0.22f, 106f, Falls + 0.55f, 112f },
        Closes = { 15.4f, 0f, 16.1f, 0.05f, Rises, 0.45f, Drops, 0.45f, Drops + 0.12f, 0f },
        HandYaw = { Shelf, 180f, 23.4f, 90f, Dusted + 0.4f, 90f, 27.8f, 180f },
        // How far his fingers point behind you. When you look down they would hide the castle.
        Tilts = { 18.4f, 25f, 19.4f, 50f, 21.2f, 50f, 22.6f, 25f },
        Grins = { 12.6f, 0.1f, Sees + 0.2f, 0.1f, 14.5f, 1f, Dusted, 0.8f, Dusted + 0.5f, 0f },
        Jaws = { Sees, 0f, 13.7f, 0.25f, 14.4f, 0.08f, Dusted, 0.06f, 26.6f, 0.3f, 27.6f, 0.35f, 28.8f, 1f },
        Fears = { Sees, 0f, Sees + 0.25f, 0.5f, 15f, 0.4f, Dusted, 0.1f, 26.4f, 0.35f, 27.4f, 0.7f, 28.6f, 1f },
        Lids = { 12.4f, 0.15f, Sees, 0.15f, Sees + 0.2f, 0f, 14f, 0.35f, Reaches, 0.4f, 19.5f, 0.2f, Dusted, 0.3f, Dusted + 0.4f, 0f },
        SunLight = { Cracks, 0f, Lifts, 0.5f, 10.5f, 0.95f, 26.8f, 0.95f, 29f, 1.3f },
        GapLight = { Cracks, 0f, Cracks + 0.1f, 60f, Opens, 50f, Opens + 0.3f, 190f, Lifts, 260f, 10f, 0f },
        LowLight = { 9.5f, 0f, 12f, 1f, 17f, 1f, 19.5f, 0.75f },
        Hazes = { Trembles, 0.012f, Lifts, 0.014f, 12f, 0.0046f, 26.6f, 0.0042f, 28f, 0.0016f },
        Bright = { Cracks, 0.4f, Lifts, 0.75f, 11.5f, 2.3f, 27f, 2.2f, 29f, 2.4f },
        Shadowed = { Lifts, 45f, 10f, 70f, 17f, 70f, 19f, 110f, 31f, 110f, 32.5f, 70f },
        Sways = { Rises, 0f, Rises + 0.6f, 1f, Drops, 1f, Drops + 0.1f, 0f };

    // Where: 0 the lid, 1 his face, 2 in front of you, 3 far above, 4 all around.
    static readonly (float at, string name, float loud, int where)[] Sounds =
    {
        (Trembles, "Dust trickle", 0.5f, 0), (Trembles + 0.1f, "Castle moves", 0.6f, 0), (Cracks, "Planks crack", 0.7f, 0), (Cracks + 0.1f, "Slab sinks", 0.7f, 0), (Opens, "Planks crack", 0.6f, 0), (Opens + 0.1f, "Creak", 0.6f, 0),
        (6.6f, "Old floor creaks", 0.5f, 0), (Lifts, "Gate groans", 0.45f, 0), (Lifts + 0.3f, "Castle moves", 0.8f, 0), (Falls, "Great bang", 0.5f, 4), (12.2f, "Breath behind", 0.6f, 1), (Sees, "Turn twitch", 0.4f, 1), (14.5f, "Host hums", 0.5f, 1),
        (Holds + 0.1f, "Rope creaks", 0.5f, 2), (Rises + 0.2f, "Cloth slides", 0.6f, 2), (19.8f, "Breath behind", 0.7f, 1), (23.5f, "Mask creaks", 0.35f, 2), (24f, "Mask creaks", 0.4f, 2), (24.5f, "Whisper beside", 0.35f, 2),
        (Dusted, "Great bang", 0.4f, 3), (Dusted + 0.3f, "Dust trickle", 0.5f, 1), (Unroofed, "Planks crack", 0.5f, 3), (Unroofed + 0.4f, "Castle moves", 0.9f, 3), (28.6f, "Breath scared", 0.6f, 1), (Drops, "Cloth slides", 0.6f, 2),
        (Drops + 0.2f, "Corridor draught", 0.7f, 4),
    };

    readonly List<(AudioSource source, AudioClip clip)> heard = new List<(AudioSource, AudioClip)>();
    readonly List<(FinaleFolk folk, Func<RoomSpot> at)> folk = new List<(FinaleFolk, Func<RoomSpot>)>();
    FinaleAir before;
    FinaleDust dust;
    FinaleLook look;
    SawnRoom sawn;
    Camera view;
    AudioListener ears, realEars;
    Canvas[] others;
    Bounds walls;
    // The top of the walls of your room, where the lid lies.
    float saw;
    bool isLow;
    int here;
    Vector3 me, feet, eye;
    Vector4[] eyePath, gripPath, neckPath, stare, farLidPath, farNeckPath;
    float now;
    int nextSound;
    bool isOpen, hadControl;

    // Where people are, in the real castle and in this one.
    (Room room, int number)[] rooms;
    Player mine;

    // ---- In and out ----

    public override void Begin(Tripping trip)
    {
        mine = trip.View.GetComponentInParent<Player>();
        rooms = FindObjectsByType<Room>().Select(r => (r, Array.FindIndex(Places, p => p.Name == r.Name))).Where(r => r.Item2 >= 0).ToArray();
        if (rooms.Length == 0) throw new InvalidOperationException("No room of this scene is in the dollhouse.");
        if (House.Now != null) House.Now.ShowOnlyHere(true);
        RoomSpot at = SpotOf(mine.transform);
        Set(trip, FindAnyObjectByType<Air>(), Array.Find(rooms, r => r.number == at.Room).room, at, mine.Eye.position - mine.transform.position);
        foreach (TripFriend friend in trip.Friends) Add(new FinaleFolk(friend.Root, friend.Head), () => SpotOf(friend.Root));
        // The real one goes on hunting, and from up here you see where.
        foreach (DemonLook demon in FindObjectsByType<DemonLook>()) Add(new FinaleFolk(demon.transform, demon.Walker.Head), () => SpotOf(demon.transform));

        others = FindObjectsByType<Canvas>().Where(c => c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay && c.sortingOrder < Order).ToArray();
        foreach (Canvas other in others) other.enabled = false;
        // You hear the real castle where your body stands, so nobody comes near without a sound.
        ears = trip.View.GetComponent<AudioListener>();
        ears.enabled = false;
        realEars = mine.Eye.gameObject.AddComponent<AudioListener>();
        Mixer.Here.Prepare(Sounds.Select(s => s.name).Distinct().ToArray());
        (nextSound, hadControl) = (0, false);
    }

    // Everything the film itself needs. Real: the room where it begins. Up: from the feet to the eye.
    public void Set(Tripping trip, Air air, Room real, RoomSpot at, Vector3 up)
    {
        (view, isOpen, here) = (trip.View, false, at.Room);
        before = new FinaleAir(view, air);
        dust = new FinaleDust(Chunk, Splinter, Sheet, Clay, Cloud, Beam);
        folk.Clear();
        Place place = Places[here];
        (walls, saw, isLow) = (place.Walls, place.Saw, false);
        Shut();
        // The dollhouse comes to the room, so that this one room is the real one.
        Quaternion turn = real.transform.rotation * Quaternion.Inverse(Quaternion.Inverse(World.rotation) * place.Room.rotation);
        World.SetPositionAndRotation(real.transform.position - turn * World.InverseTransformPoint(place.Room.position), turn);
        Vector3 above = real.transform.TransformPoint(at.At) + up;
        if (place.LowCap != null && Physics.SphereCast(above, Wide, Vector3.up, out _, saw - at.At.y - up.y, Physics.AllLayers, QueryTriggerInteraction.Ignore)) (saw, isLow) = (UnderGallery, true);
        sawn = new SawnRoom(real, here == NightRing.Hall, saw, above, Lid);
        Change(place, true);
        feet = World.InverseTransformPoint(real.transform.TransformPoint(at.At));
        eye = me = feet + Quaternion.Inverse(turn) * up;
        Stage();
        look = new FinaleLook(Quaternion.Inverse(turn) * view.transform.rotation, Aims());
        Strew();
    }

    // What is drawn without a renderer, for whoever counts.
    public string Counted => dust.Counted + (now < Rises || folk.Count == 0 ? "" : $" | {folk.Count} friends, each {folk[0].folk.Counted(eye.y)}");

    void Change(Place place, bool isReal)
    {
        foreach (GameObject own in place.Own) own.SetActive(!isReal);
        (isLow ? place.LowCap : place.Cap).SetActive(isReal);
    }

    void Shut()
    {
        Lid.localPosition = NurseryLid.localPosition = Vector3.zero;
        Lid.localRotation = NurseryLid.localRotation = Quaternion.identity;
    }

    // The nearest room, and of two in the same place the one that is seen. A room that is not seen stands somewhere aside, with whoever is in it.
    RoomSpot SpotOf(Transform who)
    {
        float least = float.MaxValue;
        (Room room, int number) best = default;
        Vector3 inside = Vector3.zero;
        foreach ((Room room, int number) one in rooms)
        {
            Vector3 at = one.room.transform.InverseTransformPoint(who.position);
            float far = one.room.Bounds.SqrDistance(at) + (one.room.IsShown ? 0f : 0.01f);
            if (far < least) (least, best, inside) = (far, one, at);
        }
        return new RoomSpot(best.number, inside, who.eulerAngles.y - best.room.transform.eulerAngles.y);
    }

    public void Add(FinaleFolk one, Func<RoomSpot> at) => folk.Add((one, at));

    public override void Show(Tripping trip, float at, float length)
    {
        if (mine.HasControl) (hadControl, mine.HasControl) = (true, false);
        Mixer.Here.Hold(1f);
        Film(trip, at + Skips, Time.deltaTime, Player.Turning);
        Hear(at + Skips);
    }

    public override void End(Tripping trip)
    {
        Leave();
        if (House.Now != null) House.Now.ShowOnlyHere(false);
        // Whoever has landed goes on looking where he looks.
        if (now > Lands - 0.2f) mine.Look(new Vector2(Mathf.DeltaAngle(mine.Eye.eulerAngles.y, view.transform.eulerAngles.y), Mathf.DeltaAngle(view.transform.eulerAngles.x, mine.Eye.eulerAngles.x)));
        view.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        // The Mixer may have given a source to something else since then.
        foreach ((AudioSource source, AudioClip clip) in heard) if (source != null && source.clip == clip) source.Stop();
        heard.Clear();
        Destroy(realEars);
        ears.enabled = true;
        foreach (Canvas other in others) if (other != null) other.enabled = true;
        if (hadControl) mine.HasControl = true;
    }

    public void Leave()
    {
        World.gameObject.SetActive(false);
        sawn.Mend();
        Change(Places[here], false);
        Shut();
        before.Leave();
    }

    void Hear(float t)
    {
        while (nextSound < Sounds.Length && Sounds[nextSound].at <= t)
        {
            (float at, string name, float loud, int where) = Sounds[nextSound++];
            if (t - at > 0.3f) continue;
            Vector3 place = where switch { 0 => new Vector3(me.x, saw, walls.min.z), 1 => HeadOf(Host), 2 => eye + Turned(t) * Vector3.forward, 3 => new Vector3(0f, 110f, -60f), _ => eye + Vector3.up };
            // On the side where it is seen, and so near that no real wall is in between.
            Vector3 way = view.transform.InverseTransformDirection(World.rotation * (place - eye)).normalized;
            AudioSource source = Mixer.Here.Play(name, realEars.transform.TransformPoint(way * 0.8f), loud);
            heard.Add((source, source.clip));
        }
    }

    // ---- Who is where when ----

    static Vector4 At(float t, Vector3 place) => new Vector4(place.x, place.y, place.z, t);
    static Vector4 At(float t, float x, float y, float z) => new Vector4(x, y, z, t);

    void Stage()
    {
        Vector3 shelf = World.InverseTransformPoint(Empty.position) + Vector3.up * 1.4f, over = new Vector3(me.x * 0.6f, High, me.z * 0.6f), home = new Vector3(me.x, High, me.z), low = new Vector3(me.x, 0f, me.z);
        Vector3 near = shelf + new Vector3(-3.3f, -0.6f, 0.2f);
        eyePath = new[]
        {
            At(Rises, me), At(Rises + 0.35f, me + Vector3.up * 0.25f), At(Rises + 0.75f, me + Vector3.up * 1.4f), At(18.7f, Vector3.Lerp(me, over, 0.62f)), At(20f, over), At(Shelf, over + new Vector3(0.6f, 0.8f, 0.4f)),
            At(22.3f, Vector3.Lerp(over, shelf, 0.45f) + new Vector3(0f, 4f, 10f)), At(23.7f, shelf + new Vector3(-8.5f, 0.7f, 0.6f)), At(Dusted - 0.1f, near), At(Dusted + 0.4f, near),
            At(26.9f, Vector3.Lerp(home, shelf, 0.4f) + Vector3.up * 5f), At(28.2f, home + new Vector3(2f, 1f, 0f)), At(29.4f, home), At(Drops, home),
        };
        gripPath = new[] { At(13f, me + new Vector3(20f, 48f, -30f)), At(Reaches, me + new Vector3(18f, 46f, -26f)), At(15.6f, me + new Vector3(6f, 25f, -8f)), At(16.15f, me + new Vector3(0.4f, 6.5f, 0f)), At(Holds, me) };
        // Beside the walls that are in the way, or over them.
        var leans = (from up in new[] { 0f, 5f, 10f, 15f } from x in new[] { 0f, 5f, -5f, 10f, -10f, 15f, -15f, 20f, -20f } select new Vector2(x, up)).ToArray();
        int seen = Array.FindIndex(leans, l => IsSeen(low + new Vector3(l.x, 17f + l.y, -21f)));
        float higher = leans[seen < 0 ? leans.Length - 1 : seen].y;
        aside = seen < 0 ? 0f : leans[seen].x;
        neckPath = new[]
        {
            At(Cracks, 0f, 31f, -54f), At(Lifts, 0f, 33f, -54f), At(9.4f, 0f, 46f, -50f), At(Pushed + 0.2f, 0f, 47f, -45f), At(11.2f, low + new Vector3(4f, 38f, -36f)), At(12.6f, low + new Vector3(3f + aside, 24f + higher, -29f)), At(Sees + 0.9f, low + new Vector3(1f + aside, 15f + higher, -23f)), At(Reaches + 0.4f, low + new Vector3(aside, 14.5f + higher, -22.5f)), At(Holds, low + new Vector3(aside * 0.6f - 4f, 20f + higher * 0.5f, -27f)),
            At(19.6f, over + new Vector3(-3f, -9f, -33f)), At(Shelf, over + new Vector3(-2f, -8f, -31f)), At(23.6f, shelf.x - 38f, 37f, shelf.z - 22f), At(Dusted, shelf.x - 37f, 37f, shelf.z - 22f), At(Dusted + 0.6f, shelf.x - 40f, 34f, shelf.z - 24f),
            At(28.2f, home + new Vector3(8f, -10f, -35f)), At(29.6f, home + new Vector3(10f, -16f, -37f)), At(32.6f, home + new Vector3(10f, -23f, -44f)),
        };
        // What his eyes go to: over the rooms, past you, on, and back.
        stare = new[]
        {
            At(12f, 24f, 0f, 14f), At(12.14f, -16f, 0f, 8f), At(12.5f, -16f, 0f, 8f), At(12.62f, me + new Vector3(3f, 0f, 2f)), At(12.74f, me + new Vector3(3f, 0f, 2f)), At(12.86f, me + new Vector3(22f, 0f, 3f)), At(Sees, me + new Vector3(22f, 0f, 3f)), At(Sees + 0.1f, me),
        };
        farLidPath = new[] { At(Unroofed, Vector3.zero), At(Unroofed + 0.7f, 0f, 6f, 4f), At(28.2f, 20f, 60f, 90f), At(29.6f, 60f, 130f, 330f) };
        farNeckPath = new[] { At(Unroofed, -20f, 170f, -290f), At(27.7f, -42f, 138f, -255f), At(29.6f, -48f, 132f, -222f), At(31.5f, -46f, 128f, -205f) };
    }

    static FinaleLook.Aim To(float at, float lasts, float leash, Func<Vector3> where) => new FinaleLook.Aim { At = at, Lasts = lasts, Leash = leash, Where = where };

    FinaleLook.Aim[] Aims() => new[]
    {
        To(Trembles, 0.9f, 45f, () => new Vector3(me.x * 0.7f + walls.center.x * 0.3f, saw + 0.4f, walls.min.z)),
        // The lid goes, and behind it is his face.
        To(Lifts + 0.2f, 1.4f, 30f, () => Vector3.Lerp(new Vector3(me.x, 34f, me.z - 24f), HeadOf(Host), FilmTrack.Rise(now, 9f, 1.8f))),
        To(Reaches + 0.6f, 0.9f, 30f, () => me + new Vector3(0f, 9f, -9f)),
        To(Holds - 0.2f, 0.8f, 24f, () => eye + new Vector3(0f, 0.8f, -1f)),
        To(Rises + 0.5f, 1f, 24f, () => HeadOf(Host)),
        To(18.9f, 1.2f, 24f, () => new Vector3(me.x * 0.4f, 0f, me.z * 0.4f - 13f)),
        To(Shelf - 0.3f, 1.3f, 18f, () => World.InverseTransformPoint(Empty.position) + Vector3.up * Mathf.Lerp(1f, 0.2f, FilmTrack.Rise(now, 23.4f, 1.4f))),
        To(Dusted + 0.35f, 0.9f, 26f, () => HeadOf(Host)),
        To(27.3f, 1.1f, 20f, () => eye + (HeadOf(Host) - eye).normalized + (HeadOf(FarHost) - eye).normalized * 3f),
        To(Drops + 0.15f, 1f, 12f, () => me + new Vector3(0f, -0.4f, -0.8f)),
    };

    void Strew()
    {
        Vector3 crack = new Vector3(me.x, saw, walls.min.z + 0.3f), along = new Vector3(walls.extents.x * 0.9f, 0.1f, 0.2f), middle = new Vector3(walls.center.x, saw, walls.center.z), all = new Vector3(walls.extents.x * 0.8f, 0.1f, walls.extents.z * 0.8f);
        Vector3 hat = (Vector3)neckPath[13] + new Vector3(4f, 46f, 0f);
        void Fall(FinaleDust.Kind kind, float at, float lasts, int count, float size, Vector3 from, Vector3 spread, Vector3 way, float wild, float floor) =>
            dust.Bursts.Add(new FinaleDust.Burst { Kind = kind, At = at, Lasts = lasts, Count = count, Size = size, From = from, Spread = spread, Way = way, Wild = wild, Floor = floor });
        Fall(FinaleDust.Kind.Chunk, Trembles, 1.2f, 60, 0.035f, middle, all, Vector3.zero, 0.2f, feet.y);
        Fall(FinaleDust.Kind.Cloud, Trembles, 1.3f, 8, 1.1f, middle, all, Vector3.down * 0.6f, 0.4f, 0f);
        Fall(FinaleDust.Kind.Chunk, Cracks, 0.25f, 80, 0.16f, crack, along, new Vector3(0f, 0.5f, 1.8f), 1.5f, feet.y);
        Fall(FinaleDust.Kind.Splinter, Cracks, 0.12f, 70, 0.34f, crack, along, new Vector3(0f, 0.8f, 3.2f), 2.4f, feet.y);
        Fall(FinaleDust.Kind.Cloud, Cracks, 0.3f, 12, 1.4f, crack, along, new Vector3(0f, -0.8f, 1.8f), 0.8f, 0f);
        Fall(FinaleDust.Kind.Chunk, Opens, 0.9f, 110, 0.24f, crack, along, new Vector3(0f, 0.4f, 1.6f), 1.6f, feet.y);
        Fall(FinaleDust.Kind.Splinter, Opens, 0.3f, 60, 0.5f, crack, along, new Vector3(0f, 1f, 2.6f), 2.2f, feet.y);
        Fall(FinaleDust.Kind.Cloud, Opens, 0.8f, 12, 1.8f, crack, along, new Vector3(0f, -0.5f, 2f), 1f, 0f);
        // The lid leaves a trail.
        Fall(FinaleDust.Kind.Chunk, Lifts, 2f, 150, 0.3f, new Vector3(me.x, saw + 3f, me.z), new Vector3(9f, 1f, 9f), Vector3.zero, 1f, feet.y);
        Fall(FinaleDust.Kind.Splinter, Lifts, 1f, 50, 0.6f, new Vector3(me.x, saw + 1f, me.z), new Vector3(8f, 0.5f, 8f), Vector3.zero, 1.6f, feet.y);
        Fall(FinaleDust.Kind.Cloud, Lifts, 1.8f, 16, 6f, new Vector3(me.x, saw + 5f, me.z - 6f), new Vector3(18f, 3f, 14f), Vector3.up * 2f, 2f, 0f);
        // Down on his hat and past his face.
        Fall(FinaleDust.Kind.Chunk, Dusted, 2.6f, 190, 1.1f, hat, new Vector3(8f, 2f, 8f), Vector3.zero, 1f, -45f);
        Fall(FinaleDust.Kind.Cloud, Dusted + 0.2f, 2f, 14, 9f, hat, new Vector3(8f, 6f, 8f), Vector3.down * 14f, 3f, 0f);
        Fall(FinaleDust.Kind.Chunk, Unroofed, 2f, 160, 3f, new Vector3(me.x, 100f, me.z - 60f), new Vector3(70f, 3f, 30f), Vector3.zero, 3f, -45f);
        Fall(FinaleDust.Kind.Splinter, Unroofed, 0.8f, 60, 8f, new Vector3(me.x, 104f, me.z - 90f), new Vector3(90f, 2f, 20f), Vector3.zero, 6f, -45f);
        Fall(FinaleDust.Kind.Cloud, Unroofed, 1.6f, 14, 26f, new Vector3(me.x, 100f, me.z - 80f), new Vector3(100f, 6f, 30f), Vector3.down * 8f, 6f, 0f);
    }

    // The middle of his face.
    Vector3 HeadOf(Giant giant) => World.InverseTransformPoint((giant.EyeL.position + giant.EyeR.position) / 2f);

    // ---- One moment ----

    // Turning: how far the player turned the head. Delta only makes the look smooth, all the rest follows from the time.
    public void Film(Tripping trip, float t, float delta, Vector2 turning)
    {
        Move(trip, t, delta, turning);
        dust.Show(t, World.localToWorldMatrix, view, FilmTrack.Rise(t, Cracks, 1f), Mathf.Clamp01((t - Drops) / 1.2f) * Moving(trip));
        if (t < Rises) return;
        foreach ((FinaleFolk one, Func<RoomSpot> where) in folk)
        {
            RoomSpot at = where();
            // Whoever is with you stands there himself.
            if (at.Room == here) continue;
            Transform room = Places[at.Room].Room;
            one.Draw(view, room.TransformPoint(at.At), room.rotation * Quaternion.Euler(0f, at.Turn, 0f));
        }
    }

    static float Moving(Tripping trip) => trip.IsCalm ? 0.15f : 1f;

    // Where everybody is, where you look, and the light. Draws nothing.
    public void Move(Tripping trip, float t, float delta, Vector2 turning)
    {
        now = t;
        if (t >= Cracks)
        {
            if (!isOpen)
            {
                isOpen = true;
                World.gameObject.SetActive(true);
                sawn.Saw();
                before.Enter(Sun);
            }
            Lift(t, Moving(trip));
        }
        float falls = Mathf.Max(0f, t - Drops);
        eye = t < Rises ? me : FilmTrack.Through(eyePath, t);
        eye.y = Mathf.Max(me.y, eye.y - 4.9f * falls * falls);
        eye += (Hang(t) + Shaken(t)) * Moving(trip);
        if (isOpen) Pose(t);
        look.Show(t, delta, eye, turning, trip.IsCalm ? 0.7f : 1f);
        view.transform.SetPositionAndRotation(World.TransformPoint(eye), World.rotation * look.Turn);
        if (isOpen) Glow(t, trip.IsCalm);
    }

    static float Noise(float t, float seed) => Mathf.PerlinNoise(t, seed) * 2f - 1f;

    // You swing a little between his fingers, and he breathes.
    static Vector3 Hang(float t) => FilmTrack.At(Sways, t) * new Vector3(0.22f * Noise(t * 0.55f, 1f), 0.3f * Noise(t * 0.45f, 2f), 0.22f * Noise(t * 0.5f, 3f));

    static float Knock(float t, float at) => t < at ? 0f : Mathf.Exp(-(t - at) * 3.2f);

    static Vector3 Shaken(float t)
    {
        float hard = 0.012f * FilmTrack.Rise(t, Trembles, 0.8f) * (1f - FilmTrack.Rise(t, 9f, 1.5f)) + 0.05f * Knock(t, Cracks) + 0.06f * Knock(t, Opens) + 0.04f * Knock(t, Lifts) + 0.12f * Knock(t, Falls) + 0.3f * Knock(t, Dusted) + 0.35f * Knock(t, Unroofed);
        return hard * new Vector3(Noise(t * 13f, 5f), Noise(t * 15f, 6f), Noise(t * 14f, 7f));
    }

    void Lift(float t, float moving)
    {
        // Its hinges are on the far side.
        float shivers = 0.05f * FilmTrack.Rise(t, Trembles, 0.5f) * (1f - FilmTrack.Rise(t, Lifts, 1f)) * moving;
        float tilt = Mathf.Atan2(FilmTrack.At(Gaps, t) + shivers * Mathf.Abs(Noise(t * 17f, 9f)), Half - walls.min.z) * Mathf.Rad2Deg + FilmTrack.At(Swings, t);
        Quaternion turn = Quaternion.Euler(tilt, 0f, 0f);
        var hinge = new Vector3(0f, Rim, Half);
        Lid.localPosition = hinge - turn * hinge;
        Lid.localRotation = turn;
        float since = t - Unroofed, gone = Mathf.Max(0f, since);
        NurseryLid.localRotation = Quaternion.Euler(Mathf.Min(24f, 7f * gone * gone), 0f, 0f);
        // Its prefab was made small and is scaled.
        NurseryLid.localPosition = NurseryLid.parent.InverseTransformVector(FilmTrack.Through(farLidPath, t) + (since > -1.1f && since < 1f ? 0.5f * moving * Noise(t * 15f, 3f) : 0f) * Vector3.up);
    }

    static Quaternion Turned(float t) => Quaternion.Euler(0f, FilmTrack.At(HandYaw, t), 0f);

    void Pose(float t)
    {
        (Host.Jaw, Host.Grin, Host.Fear, Host.Lids) = (FilmTrack.At(Jaws, t), FilmTrack.At(Grins, t), FilmTrack.At(Fears, t), FilmTrack.At(Lids, t));
        Bend(Host, AtTable(FilmTrack.Through(neckPath, t)) + Breath(t), HisAim(t), true);
        Host.LookAt(World.TransformPoint(Stare(t)));
        Host.Pose();
        bool isFar = t > Unroofed;
        FarHost.gameObject.SetActive(isFar);
        if (isFar)
        {
            (FarHost.Jaw, FarHost.Grin, FarHost.Fear, FarHost.Lids) = (0f, FilmTrack.Rise(t, 29.4f, 1.6f), 0f, 0.15f);
            Bend(FarHost, FilmTrack.Through(farNeckPath, t), eye, false);
            FarHost.LookAt(World.TransformPoint(t < 29.9f ? HeadOf(Host) : eye));
            FarHost.Pose();
        }
        Hands(t);
    }

    // What the head turns to, later than the eyes.
    Vector3 HisAim(float t)
    {
        // First at what his hands do, and after the lid when it falls.
        Vector3 aim = Vector3.Lerp(Lid.localPosition + Lid.localRotation * new Vector3(0f, Rim, -20f), new Vector3(-6f, 0f, 4f), FilmTrack.Rise(t, 10.9f, 1.4f));
        aim = Vector3.Lerp(aim, eye, FilmTrack.Rise(t, Sees + 0.15f, 0.8f));
        aim = Vector3.Lerp(aim, World.InverseTransformPoint(Empty.position), FilmTrack.Rise(t, Shelf, 1.6f) * (1f - FilmTrack.Rise(t, Dusted, 0.5f)));
        return Vector3.Lerp(aim, new Vector3(0f, 130f, 15f), FilmTrack.Rise(t, Dusted + 0.45f, 0.9f));
    }

    Vector3 Stare(float t) => t < Sees + 0.2f ? FilmTrack.Through(stare, t) : t < Shelf - 0.2f ? eye : t < Dusted + 0.3f ? World.InverseTransformPoint(Empty.position) : t < 27.2f ? new Vector3(0f, 120f, -10f) : HeadOf(FarHost);

    // He stands before the table and leans over it. What he would have to stand in for, he does not reach.
    static Vector3 AtTable(Vector3 neck)
    {
        float near = 1f - FilmTrack.Rise(Mathf.Abs(neck.x), TableHalf, 20f);
        return new Vector3(neck.x, neck.y, Mathf.Lerp(neck.z, Mathf.Min(neck.z, TableEdge + Tall - 0.5f), near));
    }

    // He breathes, and shifts from one leg to the other.
    static Vector3 Breath(float t) => new Vector3(0.7f * Noise(t * 0.31f, 11f), 0.35f * Mathf.Sin(t * 1.7f) + 0.4f * Noise(t * 0.4f, 12f), 0.4f * Noise(t * 0.27f, 13f));

    // He bends in the hips, as far as he has to with his legs before the table; the neck does the rest. From the height of his eyes, or he looks over whoever is near.
    void Bend(Giant giant, Vector3 neck, Vector3 aim, bool hasTable)
    {
        float size = giant.transform.localScale.x, long1 = Tall * size / Scale;
        Quaternion turn = Quaternion.LookRotation(aim - neck);
        for (int i = 0; i < 4; i++) turn = Quaternion.LookRotation(aim - neck - turn * EyesAt * size);
        Vector3 way = turn * Vector3.forward;
        float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, table = hasTable ? 1f - FilmTrack.Rise(Mathf.Abs(neck.x), TableHalf, 20f) : 0f;
        float back = Mathf.Min(long1 * 0.99f, Mathf.Max(Leans * size / Scale, (neck.z - TableEdge) * table));
        giant.transform.localPosition = neck;
        giant.transform.localRotation = Quaternion.Euler(0f, yaw * Mathf.Lerp(0.7f, 0.3f, table), 0f) * Quaternion.Euler(Mathf.Asin(back / long1) * Mathf.Rad2Deg, 0f, 0f);
        giant.Neck.rotation = World.rotation * turn;
    }

    static readonly Quaternion flat = Quaternion.LookRotation(Vector3.down, Vector3.back), under = Quaternion.LookRotation(Vector3.up, Vector3.back);

    void Hands(float t)
    {
        Hold(t);
        Rest(t);
        Reach(Host, Left, Right);
        bool isFar = t > Unroofed;
        FarLeft.gameObject.SetActive(isFar);
        FarRight.gameObject.SetActive(isFar);
        if (!isFar) return;
        // The same once more, on the edge of his own world: he takes the ceiling away and leans on the walls.
        float leaves = FilmTrack.Rise(t, 27.9f, 1.3f);
        foreach (GiantHand hand in new[] { FarLeft, FarRight })
        {
            float side = hand == FarLeft ? -1f : 1f;
            Vector3 edge = World.InverseTransformPoint(NurseryLid.TransformPoint(new Vector3(side * 0.75f, 2.6f, -2.2f)));
            Quaternion lid = Quaternion.Inverse(World.rotation) * NurseryLid.rotation;
            hand.transform.localPosition = Vector3.Lerp(edge + lid * new Vector3(0f, -9f, -62f), new Vector3(side * 95f, 124f, -196f), leaves) + new Vector3(side * 55f, 0f, 0f) * Mathf.Sin(leaves * Mathf.PI);
            hand.transform.localRotation = Quaternion.Slerp(lid * under, Quaternion.Euler(9f, side * -8f, 0f) * flat, leaves);
            (hand.Curl, hand.Pinch, hand.Restless) = (Mathf.Lerp(0.08f, 0.7f, leaves), 0f, 0.3f);
            hand.Pose(t);
        }
        Reach(FarHost, FarLeft, FarRight);
    }

    static void Reach(Giant giant, GiantHand left, GiantHand right)
    {
        giant.Reach(0, left);
        giant.Reach(1, right);
    }

    // Under the front of the lid: the roofs of the arched corridor and of the library.
    void Lifting(GiantHand hand, float side, float t)
    {
        Vector3 edge = side < 0f ? new Vector3(-16f, Rim, -34f) : new Vector3(17f, Rim, -31.7f);
        hand.transform.localPosition = Lid.localPosition + Lid.localRotation * (edge + new Vector3(0f, -1.3f, -7.6f));
        hand.transform.localRotation = Lid.localRotation * Quaternion.Euler(0f, side * -5f, 0f) * under;
    }

    // The right one: the lid, and then you.
    void Hold(float t)
    {
        float free = FilmTrack.Rise(t, Pushed, 2.4f), opens = FilmTrack.Rise(t, Drops, 0.12f), since = Mathf.Max(0f, t - Drops);
        Lifting(Right, 1f, t);
        (Right.Curl, Right.Pinch, Right.Restless) = (Mathf.Lerp(0.05f, 0.25f, free), FilmTrack.At(Closes, t), Mathf.Lerp(0.15f, 0.12f + 0.5f * opens, free));
        Vector3 wrist = Right.transform.localPosition;
        // From behind, with the palm to your back: thumb and first finger are on both sides of what you see.
        Right.transform.localRotation = Quaternion.Slerp(Right.transform.localRotation, Turned(t) * Quaternion.Euler(FilmTrack.At(Tilts, t), 0f, 0f), free);
        Right.Pose(t);
        if (free <= 0f) return;
        Vector3 grip = t < Rises ? FilmTrack.Through(gripPath, t) : FilmTrack.Through(eyePath, Mathf.Min(t, Drops)) + Hang(t) + Turned(t) * new Vector3(0f, 0f, 0.4f) + new Vector3(1.5f, 5f, -3f) * Mathf.Min(since * since, 4f);
        Right.transform.localPosition = Vector3.Lerp(wrist, grip - World.InverseTransformPoint(Right.Grip.position) + Right.transform.localPosition, free);
    }

    // Half of the hand and of his face, so that the one is not before the other.
    const float HandBeside = 13f;
    // How far to the side he leans, to see you past a wall.
    float aside;

    // The left one: the lid, then with its fingers over the wall of your room, and then he leans on the table with it. Away from the table it hangs.
    void Rest(float t)
    {
        float walls1 = FilmTrack.Rise(t, Pushed, 2.2f), leans = FilmTrack.Rise(t, Rises + 0.2f, 1.6f);
        Lifting(Left, -1f, t);
        var over = new Vector3(Mathf.Min(walls.center.x - 3f, me.x + Mathf.Min(aside, 0f) - HandBeside), 0f, walls.min.z - 7.6f);
        over.y = Mathf.Max(saw + 2.9f, Highest(over) + 2.4f);
        Quaternion dips = Quaternion.Euler(Mathf.Atan2(over.y - saw - 1.3f, 7.6f) * Mathf.Rad2Deg, 0f, 0f) * flat;
        // Never through the lid that still swings.
        Vector3 place = Vector3.Lerp(Left.transform.localPosition, over, walls1) + new Vector3(0f, 6f, -14f) * Mathf.Sin(walls1 * Mathf.PI);
        Quaternion turn = Quaternion.Slerp(Left.transform.localRotation, dips, walls1);

        Vector3 shoulder = World.InverseTransformPoint(Host.Shoulder(0));
        float hangs = FilmTrack.Rise(Mathf.Abs(shoulder.x), TableHalf - 6f, 16f);
        Quaternion body = Quaternion.Euler(0f, (Quaternion.Inverse(World.rotation) * Host.transform.rotation).eulerAngles.y, 0f);
        Vector3 beside = shoulder + body * new Vector3(-5f, -33f, 6f), table = new Vector3(shoulder.x - 7f, 1.8f, -49.5f);
        Vector3 last = Vector3.Lerp(table, beside, hangs);
        place = Vector3.Lerp(place, last, leans) + new Vector3(0f, 5f, -8f) * Mathf.Sin(leans * Mathf.PI);
        turn = Quaternion.Slerp(turn, Quaternion.Slerp(flat, body * Quaternion.Euler(0f, 80f, 0f), hangs), leans);
        Left.transform.localPosition = place;
        Left.transform.localRotation = turn;
        (Left.Curl, Left.Pinch, Left.Restless) = (Mathf.Lerp(Mathf.Lerp(0.05f, 0.75f, walls1), 0.2f, leans), 0f, Mathf.Lerp(Mathf.Lerp(0.15f, 0.9f, walls1), 0.3f, leans));
        Left.Pose(t);
    }

    // Whether you see the middle of his face and both sides of it from where you stand.
    bool IsSeen(Vector3 face)
    {
        for (int side = -1; side <= 1; side++)
            for (float t = 0.02f; t < 1f; t += 0.02f)
            {
                Vector3 p = Vector3.Lerp(me, face + new Vector3(side * 4.5f, 0f, 0f), t);
                for (int i = 0; i < Places.Length; i++)
                {
                    if (Places[i].Room == null) continue;
                    Bounds stands = Places[i].Walls;
                    float x = stands.extents.x - Mathf.Abs(p.x - stands.center.x), z = stands.extents.z - Mathf.Abs(p.z - stands.center.z);
                    if (x < 0f || z < 0f || (i == here && Mathf.Min(x, z) > 0.6f)) continue;
                    if (p.y < (i == here ? saw : i == NightRing.Hall ? HallRim : Rim)) return false;
                }
            }
        return true;
    }

    // The top of whatever stands below this place.
    float Highest(Vector3 place)
    {
        float most = 0f;
        for (int i = 0; i < Places.Length; i++)
        {
            if (Places[i].Room == null) continue;
            Bounds stands = Places[i].Walls;
            // As wide as his hand.
            if (Mathf.Abs(place.x - stands.center.x) < stands.extents.x + 3f && Mathf.Abs(place.z - stands.center.z) < stands.extents.z + 3f) most = Mathf.Max(most, i == NightRing.Hall ? HallRim : i == here ? saw : Rim);
        }
        return most;
    }

    // ---- Light and mist ----

    void Glow(float t, bool isCalm)
    {
        float gap = FilmTrack.At(Gaps, t), share = FilmTrack.Rise(t, Cracks, 4f) * (1f - FilmTrack.Rise(t, Lands - 1.3f, 1.2f)), bright = FilmTrack.At(Bright, t), far = FilmTrack.Rise(t, Unroofed + 0.2f, 2f);
        Sun.intensity = FilmTrack.At(SunLight, t) * share;
        Sun.color = Color.Lerp(new Color(0.92f, 0.94f, 1f), new Color(0.8f, 0.9f, 1f), far);
        Edge.intensity = 0.55f * FilmTrack.Rise(t, 9f, 2f);
        // It hangs behind you, or his fingers would be black.
        Candle.intensity = 1.7f * FilmTrack.Rise(t, 15f, 1.5f) * (1f - FilmTrack.Rise(t, Drops, 1f));
        Candle.transform.localPosition = eye + look.Turn * new Vector3(0f, 0.6f, -0.8f);
        Gap.intensity = FilmTrack.At(GapLight, t);
        Gap.transform.localPosition = new Vector3(me.x, saw + 1.4f, walls.min.z - 1.6f);
        Gap.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.62f, 1f));
        // The light from the open castle on whoever bends over it.
        // Later the larger one gets it, and everything eight times further.
        bool isFar = t > 27f;
        Vector3 head = HeadOf(isFar ? FarHost : Host);
        Low.range = isFar ? 700f : 90f;
        Low.transform.localPosition = head + new Vector3(10f, -20f, 26f) * (isFar ? 6f : 1f);
        Low.transform.localRotation = Quaternion.LookRotation(head - Low.transform.localPosition);
        Low.intensity = isFar ? 30000f * FilmTrack.Rise(t, 27f, 1.2f) : 600f * FilmTrack.At(LowLight, t) * (1f - FilmTrack.Rise(t, 26.5f, 0.5f));
        float wider = 5f * FilmTrack.Rise(t, 11f, 2f) * (1f - FilmTrack.Rise(t, Rises, 2f)) + 9f * FilmTrack.Rise(t, Drops, 1.6f);
        Color haze = Color.Lerp(new Color(0.062f, 0.056f, 0.062f), new Color(0.11f, 0.125f, 0.145f), far) * Mathf.Lerp(0.4f, 1f, FilmTrack.Rise(t, Lifts, 2.5f));
        before.Set(share, isCalm ? 0f : wider, FilmTrack.At(Shadowed, t), Color.Lerp(new Color(0.075f, 0.07f, 0.085f), new Color(0.1f, 0.12f, 0.15f), far) * bright, new Color(0.062f, 0.055f, 0.06f) * bright, new Color(0.05f, 0.038f, 0.03f) * bright, haze, FilmTrack.At(Hazes, t), World.position.y, 90f);

        dust.Beams.Clear();
        float strong = Mathf.Clamp01(gap / 1.2f) * (1f - FilmTrack.Rise(t, Lifts + 0.6f, 1.6f)), above = FilmTrack.Rise(t, Unroofed, 1.2f) * (1f - 0.6f * FilmTrack.Rise(t, 28.6f, 2f));
        for (int i = 0; i < 5; i++)
            dust.Beams.Add(new FinaleDust.Beam
            {
                From = new Vector3(walls.center.x, saw + gap * (i + 0.5f) / 5f, walls.min.z + 0.1f), Side = new Vector3(walls.extents.x, 0f, 0f),
                Down = new Vector3(0.4f * (i - 2f), -saw * (0.75f + 0.1f * i), 7.5f - 0.6f * i), Strength = strong * 0.5f,
            });
        dust.Beams.Add(new FinaleDust.Beam { From = new Vector3(walls.center.x, saw + gap * 1.5f + 0.35f, walls.min.z + 0.9f), Side = new Vector3(walls.extents.x * 1.2f, 0f, 0f), Down = new Vector3(0f, -gap * 1.5f - 0.7f, 0f), Strength = 7f * Mathf.Clamp01(gap / 0.25f) * Mathf.Clamp01(2f - gap) });
        // What shines in through the crack; the fingers are dark against it.
        dust.Beams.Add(new FinaleDust.Beam { From = new Vector3(walls.center.x, saw + gap + 1.6f, walls.min.z + 0.25f), Side = new Vector3(walls.extents.x * 1.3f, 0f, 0f), Down = new Vector3(0f, -gap - 3.4f, 0f), Strength = Mathf.Clamp01(gap / 0.4f) * (1f - FilmTrack.Rise(t, Lifts + 0.2f, 1.4f)) * 7f });
        for (int i = 0; i < 4; i++)
            dust.Beams.Add(new FinaleDust.Beam { From = new Vector3(-90f + 60f * i, 108f, -125f), Side = new Vector3(34f, 0f, 6f), Down = new Vector3(16f, -150f, 60f + 14f * i), Strength = above * 0.35f });
    }
}
