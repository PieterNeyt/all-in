using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// He comes out of the bedroom. The demon of all those nights runs at him, is stopped with one hand and torn in two from his crown down; the cleaning lady goes on mopping, until he uses her for it.
// After LordTurning: that one has to be over before this one begins, in the same frame.
[DefaultExecutionOrder(51)]
public class LordSlaughter : LordFilm
{
    // It goes on where LordTurning stopped, on a beat of the same piece: all blows are on one.
    const float B = LordTurning.Beat;
    // The door goes, he stands in the hall, the demon runs, one hand has him, both have him, he pulls, the skin gives, he tears, the light behind him, he lets go.
    const float Door = B, In = 5f * B, Runs = 5.5f * B, Has = 8f * B, Swaps = 9.5f * B, Pulls = 12f * B, Gives = 14f * B, Tears = 17f * B, Wide = 20f * B, Drops = 23f * B;
    // She mops, his shadow comes, she looks up, he has her, three times round, over the cart, he mops, he lets it fall, he turns to you.
    const float Mopping = 25f * B, Sees = 29f * B, Takes = 31f * B, Wring1 = 34f * B, Below = 35.5f * B, Wring2 = 36f * B, Wring3 = 38f * B, Hangs = 40f * B, Tidy = 41f * B, Mops1 = 43.5f * B, Lets = 46f * B, Turns = 47f * B, Ends = 51f * B;
    // Seen from the doorway, the hall ahead: where he stops, where the demon comes from and where she mops. The way he goes to her, and the way to her cart, that stands beside her.
    static readonly Vector3 Stops = new Vector3(0f, 0f, 1.7f), Waits = new Vector3(-1.1f, 0f, 8.6f), Mopped = new Vector3(-1.9f, 0f, 4.6f), Ahead = new Vector3(-0.548f, 0f, 0.836f), ToCart = new Vector3(0.836f, 0f, 0.548f);
    // In metres: how far before him the demon is stopped and hangs, how far before her he stands, and how far before the bucket.
    const float Stopped = 1.75f, Before = 0.98f, BeforeHer = 1.3f, BeforeBucket = 0.95f;
    // Every joint of her back, in degrees, after the third time.
    const float Wrings = 118f;
    // The first moment of every shot, for whoever takes pictures of them.
    public static readonly float[] Shots = { 0f, Runs, Wide, Mopping, Takes, Below, Hangs, Turns };

    // Of agent maidlook. She is only there in this film.
    public MaidLook Maid;

    protected override EndStage When => EndStage.Slaughter;
    protected override float Lasts => Ends;
    protected override (float, string)[] Says => new[] { (Tidy + 0.2f, "lord.mess"), (Turns + 0.7f, "lord.you") };

    protected override Sound[] Sounds => new[]
    {
        new Sound(Door, "Door flies open", 1f, 0.8f), new Sound(Door + 0.05f, "Hall door slams", 0.9f, 0.8f), new Sound(In - 0.5f, "Turn spine", 0.6f, 0.7f),
        new Sound(Runs, "Demon screams", 0.9f, 1.05f, true), new Sound(Has, "Loot thuds 2", 1f, 0.6f), new Sound(Has + 0.03f, "Bone cracks 1", 0.9f, 0.8f), new Sound(Swaps - 0.25f, "Demon growls", 0.6f, 1.5f), new Sound(Swaps + 0.4f, "Bone cracks 3", 0.8f, 0.9f),
        new Sound(Pulls - 0.5f, "Pip shrieks", 0.5f, 0.6f), new Sound(Pulls, "Rope creaks 2", 0.9f, 0.5f), new Sound(Gives, "Turn stretch", 1f, 0.6f), new Sound(Gives + 0.45f, "Rope snaps", 0.7f, 1.3f), new Sound(Gives + 0.8f, "Rope snaps", 0.8f, 1.1f), new Sound(Gives + 1.1f, "Rope snaps", 0.9f, 0.9f),
        new Sound(Tears, "Turn tear", 1f, 0.8f), new Sound(Tears, "Turn ribs", 1f, 0.8f), new Sound(Tears + 0.02f, "Turn arm", 1f, 0.7f, true), new Sound(Tears + 0.75f, "Wet slap 3", 0.9f, 0.7f), new Sound(Tears + 1.05f, "Wet slap 2", 0.8f, 0.6f),
        new Sound(Wide + 0.2f, "Heart beats", 0.6f, 0.7f), new Sound(Drops + 0.38f, "Wet slap 1", 1f, 0.7f), new Sound(Drops + 0.46f, "Turn fall", 0.7f, 0.9f),
        new Sound(Mopping + 0.1f, "Broom swishes 1", 0.8f, 0.8f), new Sound(Mopping + 0.9f, "Broom swishes 2", 0.8f, 0.8f), new Sound(Mopping + 1.6f, "Broom swishes 3", 0.6f, 0.7f), new Sound(Sees, "Stair whispers", 0.6f, 0.7f),
        new Sound(Takes, "Cloth slides", 1f, 0.8f), new Sound(Takes + 0.3f, "Rope creaks 3", 0.7f, 0.7f),
        new Sound(Wring1, "Rope creaks 3", 1f, 0.6f), new Sound(Wring1 + 0.12f, "Maid wrings", 1f, 0.9f), new Sound(Wring2, "Turn stretch", 1f, 0.8f), new Sound(Wring2 + 0.12f, "Bone cracks 2", 1f, 0.8f), new Sound(Wring2 + 0.2f, "Maid wrings", 1f, 0.7f), new Sound(Wring3, "Turn spine", 1f, 0.8f), new Sound(Wring3 + 0.1f, "Bone cracks 3", 1f, 0.7f), new Sound(Wring3 + 0.16f, "Rope snaps", 1f, 0.9f), new Sound(Wring3 + 0.3f, "Wet slap 3", 0.8f, 0.8f),
        new Sound(Hangs + 0.3f, "Wet slap 2", 1f, 0.6f), new Sound(Hangs + 0.36f, "Loot clangs 1", 0.6f, 0.6f), new Sound(Mops1, "Broom swishes 1", 0.9f, 0.6f), new Sound(Mops1 + 0.7f, "Broom swishes 2", 0.9f, 0.6f), new Sound(Lets + 0.42f, "Planks fall", 0.4f, 1.4f), new Sound(Turns + 0.15f, "Turn neck 2", 0.9f, 0.7f),
    };

    readonly Vector3[] heldBy = new Vector3[2], letAt = new Vector3[2], palmsWere = new Vector3[2];
    readonly Quaternion[] letTurn = new Quaternion[2];
    DemonLook mould, look;
    BlowDemon demon;
    LordHalves halves;
    TearGore gore;
    BlowBlood[] blood;
    BlowBlood shards, suds, pink;
    Transform[] stream, spine, arms;
    Transform pool, wet, inside, jaw;
    GameObject clean, dirty;
    Quaternion[] straight;
    FilmRoom room;
    Volume blur;
    // Where her cart stands, and where her mop was before it was moved.
    Vector3 door, bucket, dropAt, mopAt;
    Quaternion inwards, dropTurn, mopTurn;
    bool hasLet;

    Vector3 S(Vector3 at) => door + inwards * at;
    Vector3 S(float x, float y, float z) => S(new Vector3(x, y, z));
    float Heading => inwards.eulerAngles.y;
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static LordStance Rests => LordPoses.Of(LordPose.Stand, 0f, 0f, 0f, 0f, 0f);
    static Vector3 Palm(int i) => LordGrip.At(i);
    static float Fast(float t, float from, float lasts, float power) => 1f - Mathf.Pow(1f - Mathf.Clamp01((t - from) / lasts), power);
    static float Hit(float t, float at) => t < at ? 0f : Mathf.Exp(-(t - at) * 6f);
    static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
    // Where he stands before her, before the bucket, and where he looks for you at the end.
    static Vector3 Reaches => Mopped - Ahead * BeforeHer;
    Vector3 Beside => bucket - Ahead * BeforeBucket;
    Vector3 You => Beside + V(0.35f, 0f, 3.1f);
    // Without blood he breaks at once, like the mask he was.
    static float Cuts => IsGory ? Gives : Tears;

    // For whoever checks it: how far a hand is from what it holds, and how many things were in the way.
    public float Apart { get; private set; }
    public int Aside => room == null ? 0 : room.Count;

    protected override void Start()
    {
        base.Start();
        mould = Instantiate(Hunter.Now.Look, transform);
        mould.gameObject.SetActive(false);
        Maid.gameObject.SetActive(false);
    }

    protected override void Rooms(float t)
    {
        int room = House.Now.Behind(NightRing.Hall, NightRing.Left, out int port);
        House.Now.Fly(NightRing.Hall, t < Door ? Array.Empty<int>() : new[] { NightRing.DoorId(NightRing.Hall, NightRing.Left), NightRing.DoorId(room, port) });
        RoomSpot way = House.Now.PortOf(NightRing.Hall, NightRing.Left);
        door = House.Now.World(way);
        inwards = Quaternion.Euler(0f, way.Turn + House.Now.Rooms[NightRing.Hall].transform.eulerAngles.y + 180f, 0f);
    }

    protected override void Set()
    {
        look = Instantiate(mould, Stage);
        demon = new BlowDemon(look) { Danger = 1f, Blood = IsGory ? DemonLook.BloodEnds : 0f };
        (clean, dirty) = (Tinted(demon.Drop, new Color(0.42f, 0.44f, 0.4f)), Tinted(demon.Drop, new Color(0.45f, 0.16f, 0.15f)));
        blood = new[] { new BlowBlood(demon.Drop, Stage, 70, 0f), new BlowBlood(demon.Drop, Stage, 46, 3f), new BlowBlood(demon.Drop, Stage, 34, 6f), new BlowBlood(demon.Drop, Stage, 26, 2f) };
        (shards, suds, pink) = (new BlowBlood(look.Turn.Chip, Stage, 90, 1f), new BlowBlood(clean, Stage, 40, 9f), new BlowBlood(IsGory ? dirty : clean, Stage, 40, 4f));
        stream = Array.ConvertAll(new int[22], _ => Instantiate(IsGory ? demon.Drop : clean, Stage).transform);
        foreach (Transform drop in stream) drop.gameObject.SetActive(false);
        (pool, wet, inside) = (Stain(), Stain(), Stain());
        Maid.gameObject.SetActive(true);
        Transform waist = Maid.Body.Find("Hips/Waist"), chest = waist.Find("Chest"), neck = chest.Find("Neck"), head = neck.Find("Head");
        (spine, arms, jaw) = (new[] { waist, chest, neck, head }, new[] { chest.Find("Upper arm L"), chest.Find("Upper arm R") }, head.Find("Jaw"));
        (straight, halves, gore, hasLet) = (null, null, null, false);
        // Until the cart stands there.
        bucket = Mopped + ToCart * 0.8f;
        House.Mark(Stage, -1);
        House.Mark(Maid, -1);
        House.MarkLamp(Maid.Lamp, NightRing.Hall);
        room = new FilmRoom(NightRing.Hall, door, inwards, V(-3.4f, 0.05f, 0.6f), V(1.6f, 3.4f, 8.8f), null);
        blur = Stage.gameObject.AddComponent<Volume>();
        (blur.isGlobal, blur.priority, blur.weight) = (true, 50f, 0f);
        blur.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var depth = blur.profile.Add<DepthOfField>(true);
        depth.mode.value = DepthOfFieldMode.Gaussian;
        (depth.gaussianStart.value, depth.gaussianEnd.value, depth.gaussianMaxRadius.value) = (1.2f, 3f, 1.5f);
    }

    // The same drop in another colour.
    GameObject Tinted(GameObject drop, Color color)
    {
        GameObject made = Instantiate(drop, Stage);
        made.SetActive(false);
        Mesh mesh = made.GetComponent<MeshFilter>().mesh;
        var colors = new Color[mesh.vertexCount];
        Array.Fill(colors, color);
        mesh.colors = colors;
        return made;
    }

    Transform Stain()
    {
        Transform made = Instantiate(LastBlow.Now.Pool, Stage).transform;
        made.gameObject.SetActive(false);
        return made;
    }

    protected override void Clear()
    {
        room.Back();
        LastDayMusic.Now.Left = 1f;
        halves?.Gone();
        Destroy(clean.GetComponent<MeshFilter>().sharedMesh);
        Destroy(dirty.GetComponent<MeshFilter>().sharedMesh);
        Destroy(blur.profile);
        if (straight != null) for (int i = 0; i < spine.Length; i++) spine[i].localRotation = straight[i];
        Maid.gameObject.SetActive(false);
    }

    protected override void Play(float t, float delta)
    {
        room.Hide();
        if (Hunter.Now.Look.gameObject.activeSelf) Hunter.Now.Look.gameObject.SetActive(false);
        // It holds its breath when he is stopped and before he is torn, she mops in silence, and so does he.
        float Breath(float from, float to) => Rise(t, from - 0.12f, 0.12f) * (1f - Rise(t, to - 0.03f, 0.06f));
        LastDayMusic.Now.Left = 1f - Mathf.Max(Mathf.Max(Breath(Has, Has + B), Breath(Tears - 0.5f * B, Tears)), Mathf.Max(Breath(Mopping - B, Takes), Breath(Turns, Ends + 1f)));
        blur.weight = Rise(t, Mopping - 0.01f, 0.01f) * (1f - Rise(t, Mopping + 0.8f, 0.7f));
        Apart = 0f;
        Walks(t);
        if (t < Cuts) Fights(t, delta);
        else Halves(t);
        Cleaning(t, delta);
        Spills(t);
        Shines(t);
    }

    // ---- The lord

    // Where he is, how he is turned and how fast he goes, seen from the doorway.
    (Vector3 at, float turn, float speed) His(float t)
    {
        const float begins = -2.2f, waits = 0.15f;
        float pace = (Stops.z - begins) / (In - Door - waits), way = Yaw(Ahead);
        if (t < In) return (V(0f, 0f, begins + pace * Mathf.Max(0f, t - Door - waits)), 0f, t > Door + waits ? pace : 0f);
        if (t < Mopping) return (Stops, 0f, 0f);
        float goes = Rise(t, Mopping + 0.9f, Takes - Mopping - 1.4f), steps = Rise(t, Takes + 0.75f, Wring1 - Takes - 1f);
        Vector3 at = Vector3.Lerp(Vector3.Lerp(Stops, Reaches, goes), Beside, steps);
        return (at, Mathf.LerpAngle(way * Rise(t, Mopping + 0.6f, 0.6f), Yaw(You - Beside), Rise(t, Turns, 0.8f)), goes is > 0.02f and < 0.98f ? 1.2f : steps is > 0.02f and < 0.98f ? 0.8f : 0f);
    }

    void Walks(float t)
    {
        (Vector3 at, float turn, float speed) = His(t);
        Him.Pinned = 0.22f;
        if (t < Has - 0.45f || t is > Mopping and < Takes - 0.45f)
        {
            Him.Prey = t < In - 0.3f ? null : t < Mopping ? demon.HeadAt : Maid.Body.position + Vector3.up * 1.2f;
            Him.Show(LordPose.Walk, S(at), Heading + turn, speed);
            return;
        }
        Him.Show(t < Mopping ? Breaks(t) : Uses(t), S(at), Heading + turn, speed);
        if (t < Swaps + 0.5f)
        {
            // One hand, flat against his throat, and that is all.
            Vector3 throat = look.Neck.position - inwards * V(0f, 0f, 0.09f);
            LordGrip.Take(1, throat, inwards * V(-0.35f, 0.75f, 0.4f), inwards * Vector3.forward, Fast(t, Has - 0.3f, 0.26f, 2f) * (1f - Rise(t, Swaps, 0.4f)));
            if (t > Has && t < Swaps) Apart = LordGrip.Gap(1, throat);
        }
        if (t > Tidy + 0.3f && t < Lets) WithMop(t);
    }

    // Up with him, open, and apart. What the right hand does before Swaps is in Walks.
    LordStance Breaks(float t)
    {
        float grabs = Fast(t, Swaps - 0.1f, 0.5f, 2f), lifts = Rise(t, Swaps + 0.15f, 0.9f), opens = Rise(t, Pulls - 0.5f, 1f), pulls = Rise(t, Pulls, 0.9f), gives = Rise(t, Gives, Tears - Gives), tears = Fast(t, Tears, 0.24f, 3f), rests = Rise(t, Drops - 0.1f, 0.8f), shuts = Rise(t, Drops + 0.1f, 1f), shakes = pulls * (1f - tears) * Mathf.Sin(t * 67f), takes = Hit(t, Has);
        Him.Prey = t < Tears ? demon.HeadAt : t < Wide ? View.transform.position : S(0f, 1f, 6f);
        LordStance s = Rests;
        // He hardly gives way when all of that runs into him.
        (s.Sink, s.Ahead) = (0.1f + 0.05f * takes + 0.2f * pulls - 0.1f * tears - 0.12f * rests, 0.05f - 0.05f * takes);
        (s.Lean, s.Belly, s.Chest) = (6f * grabs - 6f * lifts + 5f * pulls + 3f * gives - 12f * tears + 9f * rests, 4f + 6f * pulls - 10f * tears + 4f * rests, 6f - 3f * takes - 6f * lifts + 10f * pulls + 4f * gives - 28f * tears + 22f * rests);
        (s.Jaw, s.Split, s.Ribs) = ((0.12f + 0.4f * opens + 0.48f * tears) * (1f - 0.9f * shuts), (0.5f * opens + 0.5f * tears) * (1f - shuts), (0.4f * opens + 0.6f * tears) * (1f - shuts));
        (s.Tilt, s.Nod, s.Spread, s.Looks) = (20f * Rise(t, Has + B, 0.5f) * (1f - opens) + 1.2f * shakes, 4f - 8f * tears + 12f * rests, 0.3f, 1f);
        // Before him as wide as the demon, slowly wider while the skin holds, and then as wide as he goes.
        Vector3 far = V(Mathf.Lerp(0.02f, 0.18f, lifts) + 0.07f * pulls + 0.2f * gives + 0.01f * shakes, Mathf.Lerp(-0.42f, 0.4f, lifts), Mathf.Lerp(1.22f, 1.02f, lifts) - 0.05f * pulls);
        Vector3 at = Vector3.Lerp(Vector3.Lerp(V(0.2f, -1.3f, 0.2f), far, grabs), V(0.95f, 0.3f, 0.6f), tears);
        return s.Hands(Vector3.Lerp(at, V(0.2f, -1.38f, 0.16f), rests), Vector3.Slerp(V(0.25f, 0.45f, 1f), V(0.03f, -1f, 0.1f), rests), Vector3.Slerp(V(-1f, 0f, 0.35f), V(-1f, 0f, -0.2f), rests), Mathf.Max(0.72f * grabs, 0.6f * Rise(t, Has - 0.1f, 0.12f)) * (1f - 0.6f * rests));
    }

    // As one does it every day: by the head and by the skirt, and turn.
    LordStance Uses(float t)
    {
        float takes = Rise(t, Takes - 0.4f, 0.4f), lifts = Rise(t, Takes + 0.15f, 0.9f), lets = Rise(t, Hangs + 0.1f, 0.45f), turned = Wrung(t) * 3f, strains = Rise(t, Wring1 - 0.1f, 0.2f) * (1f - Rise(t, Hangs - 0.2f, 0.2f)), looks = Rise(t, Turns, 0.4f), sweeps = Rise(t, Tidy, 0.5f) * (1f - Rise(t, Lets, 0.4f));
        Him.Prey = t < Hangs ? Maid.Body.position + Vector3.up * 0.3f : t < Turns ? S(MopAt(t)) : View.transform.position;
        LordStance s = Rests;
        (s.Sink, s.Lean, s.Belly, s.Chest) = (0.3f * takes * (1f - 0.6f * lifts) + 0.14f * sweeps, 26f * takes * (1f - 0.75f * lifts) + 9f * sweeps, 8f + 4f * strains + 8f * sweeps, 12f + 6f * strains + 8f * sweeps);
        (s.Twist, s.Roll, s.Tilt, s.Nod) = (8f * Mathf.Sin(turned * 1.6f) * strains, 0f, 12f * lifts * (1f - lets) + 17f * Rise(t, Turns + 0.5f, 0.12f), 12f * takes - 6f * looks);
        (s.Jaw, s.Split, s.Looks) = (0.06f + 0.12f * strains, 0.14f * Rise(t, Ends - 0.75f, 0.12f), 1f);
        Vector3 at = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(V(0.1f, -1.2f, 0.4f), V(-0.05f, -0.62f, 1.05f), takes), V(0.24f, -0.52f, BeforeBucket - 0.06f), lifts), V(0.2f, -1.4f, 0.14f), lets);
        // One hand turns away from him, the other to him.
        float tips = 34f * Mathf.Sin(turned * 1.1f) * strains, grip = Mathf.Lerp(0.72f * takes, 0.3f, lets);
        Vector3 Fingers(float side) => Vector3.Slerp(Quaternion.Euler(side * tips, 0f, 0f) * V(-0.2f, 0.1f, 1f), Vector3.down, lets);
        Vector3 Inside(float side) => Vector3.Slerp(Quaternion.Euler(side * tips, 0f, 0f) * V(0f, -1f, 0.15f), Vector3.left, lets);
        return s.Right(at, Fingers(1f), Inside(1f), Mathf.Max(grip, 0.8f * sweeps)).Left(at, Fingers(-1f), Inside(-1f), grip);
    }

    // Three times round, every time further, with a rest to take a new hold. 1 at the end.
    static float Wrung(float t) => 0.22f * Rise(t, Wring1, 0.45f) + 0.33f * Rise(t, Wring2, 0.4f) + 0.45f * Rise(t, Wring3, 0.35f);

    // Once to and fro, where she was.
    Vector3 MopAt(float t) => Beside + Ahead * 0.62f - ToCart * (0.75f + 0.22f * Mathf.Sin(Mathf.Clamp01((t - Mops1) / (Lets - Mops1)) * 2f * Mathf.PI));

    // Up out of the wet, in his right hand.
    void WithMop(float t)
    {
        float comes = Rise(t, Tidy + 0.3f, 0.7f);
        Vector3 floor = S(MopAt(t)) + Vector3.up * MaidMop.High, up = S(Beside + Ahead * 0.55f - ToCart * 0.1f) + Vector3.up * 1.42f - floor;
        Maid.Mop.SetPositionAndRotation(Vector3.Lerp(mopAt, floor, comes), Quaternion.Slerp(mopTurn, Quaternion.LookRotation(Vector3.ProjectOnPlane(inwards * Ahead, up), up), comes));
        Vector3 stick = Maid.Mop.position + Maid.Mop.up * 1.16f, ahead = Him.transform.forward, right = Him.transform.right;
        LordGrip.Take(1, stick, ahead - right * 0.2f, -right, Rise(t, Tidy + 0.35f, 0.5f));
        if (comes >= 1f) Apart = LordGrip.Gap(1, stick);
    }

    // ---- The demon

    void Fights(float t, float delta)
    {
        demon.Delta = delta;
        demon.Shape(Mathf.Clamp01(0.2f + 0.8f * Rise(t, Runs - 0.1f, 0.2f) - 0.6f * Rise(t, Has + 0.1f, 0.3f) + 0.7f * Rise(t, Pulls - 0.4f, 0.4f)));
        if (t < Has) Charges(t);
        else Dangles(t);
    }

    // Bent over, and the last metres he only falls forward.
    void Charges(float t)
    {
        float runs = Mathf.Pow(Mathf.Clamp01((t - Runs) / (Has - Runs)), 1.4f), low = Rise(t, Runs - 0.2f, 0.35f), wave = runs * 17f;
        Vector3 at = Vector3.Lerp(S(Waits), S(Stops + Vector3.forward * Stopped), runs);
        Quaternion heading = Quaternion.LookRotation(Vector3.ProjectOnPlane(S(Stops) - at, Vector3.up));
        demon.Stand(at + Vector3.up * (0.09f * Mathf.Abs(Mathf.Sin(wave)) * low * (1f - runs)), heading, 0.3f * low, Quaternion.Euler(12f + 26f * low, 12f * Mathf.Sin(wave) * (1f - runs * runs), 0f));
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            if (low > 0f) demon.Claw(i, demon.Arms[i].Upper.position + heading * V(side * 0.14f, -0.3f + 0.5f * low, 0.3f + 0.45f * low), heading * V(0f, 0.2f, 1f), heading * Vector3.down);
            if (runs > 0f) Foot(i, at + heading * V(side * 0.12f, 0.12f + 0.12f * Mathf.Cos(wave + i * Mathf.PI), 0.42f * Mathf.Sin(wave + i * Mathf.PI)), heading);
        }
        demon.Look(Him.Bones.Head.position, 8f * Mathf.Sin(t * 3f));
    }

    // First only his head is stopped, and the rest of him runs on. He looks up. Then between two hands, and his legs still run.
    void Dangles(float t)
    {
        float hangs = Rise(t, Swaps, 0.55f), fear = Rise(t, Has + B * 0.7f, 0.7f), pulls = Rise(t, Pulls, 0.75f), kicks = (1f - 0.45f * fear) * Mathf.Lerp(0.5f, 1f, hangs), swings = Mathf.Sin(t * 5.2f) * (1f - pulls) * hangs, shivers = Mathf.Sin(t * 61f) * fear;
        Vector3 middle = (Palm(0) + Palm(1)) / 2f;
        Quaternion stopped = Quaternion.Euler(0f, Heading + 180f, 0f), faces = Quaternion.Slerp(stopped, Quaternion.LookRotation(Vector3.ProjectOnPlane(Him.Bones.Chest.position - middle, Vector3.up)), hangs);
        // Where his feet would be.
        Vector3 hung = middle + faces * V(0.05f * swings, -1.86f, -0.1f - 0.1f * fear), stands = S(Stops + V(0f, 0f, Stopped - 0.12f * Hit(t, Has))), floor = Vector3.Lerp(stands, hung, hangs);
        floor.y = Mathf.Max(floor.y, door.y + 0.02f);
        demon.Stand(floor, faces, 0.3f * (1f - hangs), Quaternion.Slerp(Quaternion.Euler(38f - 12f * fear, 0f, 0.6f * shivers), Quaternion.Euler(-6f - 9f * fear, 9f * swings, 5f * swings), hangs));
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f, wave = t * 11f + i * Mathf.PI;
            // He reaches for him and is too short; then his left is in the right hand of whoever has him.
            Vector3 misses = demon.Arms[i].Upper.position + faces * V(side * (0.2f + 0.05f * Mathf.Sin(wave)), 0.12f - 0.35f * fear, 0.62f - 0.3f * fear);
            demon.Claw(i, Vector3.Lerp(misses, Palm(1 - i), hangs), Vector3.Slerp(faces * V(0f, 0.3f, 1f), faces * V(side * 0.35f, 1f, 0.15f), hangs), Vector3.Slerp(faces * Vector3.down, faces * Vector3.forward, hangs));
            Foot(i, floor + faces * V(side * 0.15f, 0.16f + 0.16f * kicks * Mathf.Max(0f, Mathf.Sin(wave)), 0.3f * kicks * Mathf.Cos(wave) - 0.06f), faces);
        }
        demon.Look(Him.Bones.Head.position + Vector3.up * (0.2f * fear), 13f * swings * (1f - fear) + 1.5f * shivers);
        if (hangs >= 1f) for (int i = 0; i < 2; i++) Apart = Mathf.Max(Apart, (demon.Wrist(i) - Palm(1 - i)).magnitude);
    }

    void Foot(int i, Vector3 ankle, Quaternion heading)
    {
        Walker.Limb leg = look.Walker.Legs[i];
        leg.Reach(ankle, heading * Vector3.forward, heading * Vector3.forward);
        Gait.Hinge(leg, heading * Vector3.right);
        leg.End.rotation = heading * Quaternion.Euler(28f, 0f, 0f);
    }

    void Cut()
    {
        Vector3 middle = look.transform.position + Vector3.up * 1.2f;
        // Along his own middle, a little crooked.
        halves = new LordHalves(look.transform, new Plane(Quaternion.AngleAxis(4f, look.transform.forward) * look.transform.right, middle), middle, Stage);
        foreach (Transform half in halves.Sides) House.Mark(half, -1);
        demon.Show(false);
        for (int i = 0; i < 2; i++) (heldBy[i], palmsWere[i]) = (middle - Palm(1 - i), Palm(1 - i));
        if (IsGory) gore = new TearGore(demon.Drop, Him.Bones.Ribs, halves.Sides, Stage);
    }

    // Each half goes along with the hand that has it. First only its top, so that he opens from his crown down; then all of it, and it swings out.
    void Halves(float t)
    {
        if (halves == null) Cut();
        float since = t - Tears, falls = t - Drops, ripped = Mathf.Max(0f, since);
        bool isShown = IsGory || since < 0.12f;
        Quaternion body = look.transform.rotation;
        for (int i = 0; i < 2; i++)
        {
            Transform half = halves.Sides[i];
            half.gameObject.SetActive(isShown);
            float side = i == 0 ? -1f : 1f;
            if (falls <= 0f)
            {
                // His hips stay together until he is open as far as that.
                float gone = Mathf.Max(0f, side * Vector3.Dot(Palm(1 - i) - palmsWere[i], body * Vector3.right)), opens = Mathf.Asin(Mathf.Min(gone, 0.34f) / 1.25f) * Mathf.Rad2Deg;
                float swings = 7f * (1f - Mathf.Exp(-6f * ripped)) + 24f * (1f - Mathf.Exp(-9f * ripped)) * Mathf.Cos(ripped * 5.5f) * Mathf.Exp(-ripped * 1.3f);
                Quaternion hangs = Quaternion.AngleAxis(side * Mathf.Lerp(-opens, swings, Rise(ripped, 0f, 0.14f)), body * Vector3.forward) * Quaternion.AngleAxis(-side * 26f * (1f - Mathf.Exp(-3f * ripped)), Vector3.up);
                half.SetPositionAndRotation(Palm(1 - i) + hangs * heldBy[i], hangs * body);
                (letAt[i], letTurn[i]) = (half.position, half.rotation);
                continue;
            }
            // Down, and over on its back.
            float lies = Rise(falls, 0.12f, 0.42f), lands = Mathf.Clamp01(falls / 0.36f);
            Vector3 at = letAt[i] + inwards * V(-side * 0.35f, 0f, 0.55f) * lies;
            at.y = Mathf.Lerp(letAt[i].y, door.y + 0.17f, lands * lands);
            half.SetPositionAndRotation(at, Quaternion.Slerp(letTurn[i], inwards * Quaternion.Euler(-84f, 180f - side * 38f, -side * 14f), lies));
        }
        gore?.Show(since, door.y, View.transform);
    }

    // ---- The cleaning lady

    void Cleaning(float t, float delta)
    {
        Vector3 at = S(Mopped);
        float turn = Heading + Yaw(-ToCart);
        if (t < Takes)
        {
            Maid.Sees = t > Sees ? Him.Face : null;
            Maid.Move(t < Sees ? MaidPose.Mop : MaidPose.Stare, at, turn, 0f, delta);
            (mopAt, mopTurn) = (Maid.Mop.position, Maid.Mop.rotation);
            bucket = Quaternion.Inverse(inwards) * (Maid.Cart.TransformPoint(MaidCart.WaterAt) - door);
            bucket.y = 0f;
            return;
        }
        straight ??= Array.ConvertAll(spine, joint => joint.localRotation);
        float lifts = Rise(t, Takes + 0.15f, 0.9f), wrung = Wrung(t), falls = t - Hangs, jerks = Hit(t, Wring1) + Hit(t, Wring2) + 1.4f * Hit(t, Wring3);
        for (int i = 0; i < spine.Length; i++) spine[i].localRotation = Quaternion.Slerp(straight[i], Quaternion.AngleAxis(Wrings * wrung * (0.75f + 0.12f * i), Vector3.up), Mathf.Clamp01(lifts * 1.4f));
        if (falls <= 0f)
        {
            // Lying in the air between his hands: her head in his right one.
            Vector3 along = (Palm(1) - Palm(0)).normalized;
            Quaternion body = Quaternion.Slerp(Quaternion.Euler(0f, turn, 0f), Quaternion.LookRotation(Vector3.Cross(along, Him.transform.forward), along), lifts);
            Maid.Body.SetPositionAndRotation(Vector3.Lerp(at, (Palm(0) + Palm(1)) / 2f - body * V(0f, 1.12f, 0f), lifts), body);
            (dropAt, dropTurn) = (Maid.Body.position, body);
        }
        else
        {
            // Over the edge of her own cart, like a cloth.
            float down = Mathf.Clamp01(falls / 0.34f), over = Rise(falls, 0f, 0.4f);
            Quaternion hung = Maid.Cart.rotation * Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(96f, 0f, 0f);
            Vector3 to = Maid.Cart.position + Vector3.up * 0.86f - hung * V(0f, 1.05f, 0f), place = Vector3.Lerp(dropAt, to, over);
            place.y = Mathf.Lerp(dropAt.y, to.y, down * down);
            Maid.Body.SetPositionAndRotation(place, Quaternion.Slerp(dropTurn, hung, over));
            spine[0].localRotation = Quaternion.Euler(58f * over, 0f, 0f) * spine[0].localRotation;
        }
        // Her arms only hang, and swing after every time.
        for (int i = 0; i < 2; i++) arms[i].rotation = Quaternion.Slerp(arms[i].rotation, Quaternion.Euler(16f * jerks * Mathf.Sin(t * 13f + i), Heading, 20f * jerks * Mathf.Cos(t * 11f + i)), 0.9f * lifts);
        jaw.localRotation = Quaternion.Euler(8f * lifts + 34f * Fast(t, Wring3 + 0.12f, 0.12f, 2f), 0f, 0f);
        MopFalls(t);
    }

    // Her mop falls when he takes her, and once more when he is done with it.
    void MopFalls(float t)
    {
        if (t >= Tidy + 0.3f && t < Lets) return;
        if (t >= Lets && !hasLet) (hasLet, mopAt, mopTurn) = (true, Maid.Mop.position, Maid.Mop.rotation);
        float since = Mathf.Clamp01((t - (hasLet ? Lets : Takes)) / 0.45f), much = since * since;
        Vector3 lies = S(Mopped + (hasLet ? V(-0.35f, 0.03f, 0.3f) : V(-0.5f, 0.03f, -0.25f)));
        Maid.Mop.SetPositionAndRotation(Vector3.Lerp(mopAt, lies, much), Quaternion.Slerp(mopTurn, inwards * Quaternion.Euler(0f, hasLet ? 75f : 40f, 90f), much));
        if (!hasLet && much >= 1f) (mopAt, mopTurn) = (Maid.Mop.position, Maid.Mop.rotation);
    }

    // ---- What is left on the floor

    void Spills(float t)
    {
        float floor = door.y;
        Vector3 torn = S(Stops + V(0f, 1.9f, Before)), wrung = (Palm(0) + Palm(1)) / 2f, water = S(bucket) + Vector3.up * MaidCart.WaterAt.y;
        if (IsGory)
        {
            blood[0].Show(t - Tears, torn, inwards * V(0f, 0.5f, 1.9f), floor);
            blood[1].Show(t - Tears - 0.05f, torn + Vector3.down * 0.35f, inwards * V(1.4f, 0.3f, 0.7f), floor);
            blood[2].Show(t - Tears - 0.09f, torn + Vector3.down * 0.2f, inwards * V(-1.4f, 0.4f, 0.7f), floor);
            blood[3].Show(t - Wring3 - 0.12f, jaw.position, inwards * (Ahead * 0.7f) + Vector3.down * 0.3f, floor);
        }
        else shards.Show(t - Tears - 0.05f, torn + Vector3.down * 0.4f, inwards * V(0f, 0.6f, 1.2f), floor);
        // Dirty suds first, then pink, and then what is left in her.
        suds.Show(t - Wring1 - 0.15f, wrung, Vector3.down * 0.5f, floor);
        pink.Show(t - Wring2 - 0.12f, wrung, Vector3.down * 0.6f, floor);
        for (int i = 0; i < stream.Length; i++) Streams(i, t, wrung + Vector3.down * 0.12f, water);
        Lies(pool, S(Stops + V(0.35f, 0.004f, Before + 0.5f)), IsGory ? 2.3f * Rise(t, Tears + 0.25f, 3f) : 0f);
        Lies(wet, new Vector3(wrung.x, floor + 0.006f, wrung.z), IsGory ? Rise(t, Wring3 + 0.4f, 1.8f) : 0f);
        Lies(inside, water + Vector3.up * 0.012f, IsGory ? 0.24f * Rise(t, Wring3 + 0.4f, 0.5f) : 0f);
    }

    // Again and again from her into the bucket, until he hangs her away.
    void Streams(int i, float t, Vector3 from, Vector3 to)
    {
        float falls = Mathf.Sqrt(Mathf.Max(0.1f, from.y - to.y) / 4.9f), since = t - Wring3 - 0.15f - falls * i / stream.Length, down = Mathf.Repeat(since, falls);
        bool isThere = since > 0f && t - down < Hangs - 0.1f;
        stream[i].gameObject.SetActive(isThere);
        if (!isThere) return;
        Vector3 at = Vector3.Lerp(from, to, down / falls) + inwards * ToCart * (0.03f * Mathf.Sin(i * 2.3f));
        at.y = from.y - 4.9f * down * down;
        stream[i].SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.down, inwards * Ahead));
        stream[i].localScale = V(2.2f, 2.2f, 3f + 9f * down);
    }

    // It stays where it began.
    static void Lies(Transform stain, Vector3 at, float size)
    {
        bool isShown = size > 0.01f;
        if (isShown && !stain.gameObject.activeSelf) stain.position = at;
        stain.gameObject.SetActive(isShown);
        stain.localScale = new Vector3(size, 1f, size);
    }

    void Shines(float t)
    {
        Lord he = Him;
        Vector3 lens = View.transform.position, chest = he.Bones.Chest.position, way = Vector3.ProjectOnPlane(lens - chest, Vector3.up).normalized, aside = Vector3.Cross(Vector3.up, way);
        (he.Sheen.transform.position, he.Sheen.intensity) = (chest + way * 1.7f + aside * 1.4f + Vector3.up * 0.3f, 4.2f);
        (he.Rim.transform.position, he.Rim.intensity) = (chest - way * 1.4f - aside * 1.1f + Vector3.up * 1f, 10f);
        (Key.transform.position, Key.color, Key.range, Key.intensity) = (S(1.6f, 3.4f, 3.6f), new Color(1f, 0.76f, 0.5f), 9f, 2.2f);
        if (t < Cuts) demon.Light(lens, demon.Mouth, 0f);
        else if (t >= Wide && t < Mopping)
        {
            // Only what comes through the door behind him.
            he.Sheen.intensity = 0.5f;
            (he.Rim.transform.position, he.Rim.intensity) = (S(0.1f, 2.35f, 0.35f), 26f);
            (Key.transform.position, Key.color, Key.intensity) = (S(0f, 1.2f, 0.4f), new Color(0.72f, 0.82f, 1f), 7f);
        }
        else if (t >= Mopping && t < Takes)
        {
            // From behind him, so that his shadow is on her before he is.
            he.Sheen.intensity = 1.2f;
            (Key.transform.position, Key.range, Key.intensity) = (S(Reaches - Ahead * 2.6f + Vector3.up * 2.9f), 11f, 6f);
        }
        else if (t >= Below && t < Hangs) (he.Sheen.transform.position, he.Sheen.intensity) = (S(bucket + Ahead * 0.7f + Vector3.up * 0.7f), 3.2f);
        House.MarkLamp(Key, NightRing.Hall);
    }

    // ---- From where it is seen

    protected override void Shot(float t, out Vector3 at, out Quaternion turn, out float wide)
    {
        Vector3 looks, head = Him.Bones.Head.position;
        float shake = 0f;
        if (t < Runs)
        {
            // Low, at the only door that nobody ever came out of but you.
            float near = Rise(t, 0f, Runs);
            (at, looks, wide) = (S(Vector3.Lerp(V(-1.3f, 0.75f, 6.1f), V(-1.05f, 0.65f, 5.6f), near)), S(Vector3.Lerp(V(0f, 1.45f, 0.4f), V(0f, 1.75f, 1.2f), near)), 48f);
            shake = Knock(t, Door + 0.05f, 0.9f);
        }
        else if (t < Wide)
        {
            // Straight before them, a little too close, and it stays there whatever happens.
            float near = Rise(t, Has + B, Tears - Has - B);
            (at, looks, wide) = (S(Vector3.Lerp(V(0.55f, 1.55f, 6f), V(0.42f, 1.5f, 5.55f), near)), S(0f, 1.55f, 2.1f), 48f);
            shake = Knock(t, Has, 2.2f) + Knock(t, Tears, 3f) + (IsCalm ? 0f : 0.2f * Mathf.Sin(t * 60f) * Rise(t, Tears - 0.8f, 0.7f) * (1f - Rise(t, Tears, 0.1f)));
        }
        else if (t < Mopping)
        {
            float back = Rise(t, Wide, Mopping - Wide);
            (at, looks, wide) = (S(Vector3.Lerp(V(-0.5f, 0.42f, 6.2f), V(-0.55f, 0.38f, 6.7f), back)), S(0f, 1.6f, 1.7f), 46f);
            shake = Knock(t, Drops + 0.4f, 0.7f);
        }
        else if (t < Takes)
        {
            // On her clean floor. She has not noticed a thing.
            float near = Rise(t, Mopping, Takes - Mopping);
            (at, looks, wide) = (S(Mopped + Ahead * Mathf.Lerp(2.7f, 2.4f, near) - ToCart * 0.5f + Vector3.up), S(Mopped + ToCart * 0.25f + Vector3.up * Mathf.Lerp(0.95f, 1.25f, near)), 50f);
        }
        else if (t < Below)
        {
            // At the height of his hands, all of her across the picture.
            float near = Rise(t, Takes, Below - Takes);
            Vector3 middle = Vector3.Lerp(Mopped, bucket, Rise(t, Takes + 0.75f, Wring1 - Takes - 1f));
            (at, looks, wide) = (S(middle + Ahead * Mathf.Lerp(2.75f, 2.45f, near) + Vector3.up * 1.75f), S(middle - Ahead * 0.3f + Vector3.up * 1.72f), 56f);
            shake = Knock(t, Wring1 + 0.1f, 0.8f);
        }
        else if (t < Hangs)
        {
            // Out of the bucket.
            (at, looks, wide) = (S(bucket + Ahead * 0.62f + ToCart * 0.16f + Vector3.up * 0.4f), S(bucket - Ahead * 0.02f + Vector3.up * 2f), 74f);
            shake = Knock(t, Wring2 + 0.1f, 1.2f) + Knock(t, Wring3 + 0.1f, 2f);
        }
        else if (t < Turns)
        {
            float near = Rise(t, Hangs, Turns - Hangs);
            (at, looks, wide) = (S(Beside + Ahead * Mathf.Lerp(4.1f, 3.8f, near) + Vector3.up * 1.15f), S(Beside + Ahead * 0.4f + Vector3.up * 1.35f), 54f);
            shake = Knock(t, Hangs + 0.3f, 0.9f);
        }
        else
        {
            float near = Rise(t, Turns, Ends - Turns);
            (at, looks, wide) = (S(Vector3.Lerp(You, Beside, 0.28f * near) + Vector3.up * 1.66f), head + Vector3.up * 0.08f, 44f);
        }
        turn = Quaternion.LookRotation(looks - at) * Quaternion.Euler(shake, shake * 0.5f, shake * 0.3f);
    }
}
