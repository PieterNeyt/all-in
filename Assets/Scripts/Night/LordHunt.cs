using System;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public struct LordAsk
{
    // Pulls this body up from the floor. Or, when he throws money, where that lies.
    public int Body;
    public bool IsMoney;
    public RoomSpot At;
}

// The last chase: Gerald, whole again, comes after them and the bomb. The mind is LordRules and only runs where it is decided; every computer draws him where his room stands.
// Whom he threw is LordFallen. After Hunter, before Lord.
[DefaultExecutionOrder(44)]
public class LordHunt : Post<LordState, LordAsk>
{
    const float Glides = 0.1f, CatchesUp = 14f, Runs = 2.3f, HeadHigh = 2.4f, FaceHigh = 2.2f, Jump = 2.5f;
    // Of a roar, a step and a blow on a door, in metres: half as loud after so many, and what a shut door counts for.
    const float RoarHalves = 60f, StepHalves = 14f, BeatHalves = 30f, DoorCounts = 4f, Least = 0.08f, Near = 6f;
    const float BeatsEvery = 0.75f, Roaring = 2.2f, RoarsEvery = 14f, Stride = 1.5f;
    // A torch in his face: from this far, and how exactly.
    const float TorchFar = 9f, TorchHalf = 13f, SeesTorch = 80f;
    // How long he reels from a horn, or from the heart that screams.
    public const float Startled = 5f;
    const float FeltFrom = 20f, FeltWhole = 4f;
    // How loud the music is for somebody he is not after, and while he does not run.
    const float ForFriends = 0.7f, Calmer = 0.45f;

    // What a hand full of money costs.
    public const int Handful = 5;

    public static LordHunt Now { get; private set; }
    public static bool IsOn => Now != null && Now.State.Mood != LordMood.Away;

    protected override string Line => "lord hunt";

    LordRules rules;
    readonly LordPrey[] prey = new LordPrey[Crew.Most];
    readonly int[] thrown = new int[Crew.Most];
    RoomSpot drawn, before;
    Vector3 glide;
    float shoulders, untilBeat, untilRoar, gone, speed;
    bool isDrawn, wasStolen;
    int held = -1;
    LordMood shown;

    // On this computer now, with the way he looks.
    public RoomSpot At => isDrawn ? drawn : State.At;
    // Whose head he holds and has not hung up yet; -1 when nobody's.
    public int InHand => State.Mood == LordMood.Beheads && State.Since < LordRules.Hangs && State.Heads.Contains(State.Prey) ? State.Prey : -1;
    public bool IsDown(int body) => State.Down[body] > 0f;
    public int CatchesOf(int body) => State.Catches[body];

    void Awake() => Now = this;

    void Start()
    {
        Mixer.Here.Prepare(new[] { "Demon horns", "Gerald step", "Demon growls", "Door banging", "Blow falls", "Hung lands", "Hung groans", "Turn neck", "Wet slap", "Cloth slides" });
        Tune.Button("Lord/Hunt from here", () => { if (Decides) Begin(Crew.Now.At(Me), Crew.Now.At(Me), BombRun.Front); }, this);
        Tune.Button("Lord/End the hunt", () => { if (Decides) End(); }, this);
        Tune.Text("Lord/Now", () => $"{State.Mood} in {State.At.Room}, after {State.Prey}, down {string.Join(" ", State.Down.Select(d => $"{d:0}"))}, caught {string.Join(" ", State.Catches)}, stuck {rules?.Stuck}", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- Only where it is decided

    // There he stands, there he brings the bomb back to, and there they want to go with it.
    public void Begin(RoomSpot at, RoomSpot home, RoomSpot front)
    {
        var castle = new HunterCastle(House.Now);
        rules = new LordRules(castle, State, Random.Range(1, int.MaxValue))
        {
            Dropped = () => BombRun.Now.Drop(), Stole = () => BombRun.Now.Steal(), Killed = body => Night.Now.Die(body, Crew.Now.At(body)),
        };
        rules.Begin(at, home, front);
        LordPieces.Now.Begin(castle, front);
        Changed();
    }

    public void End()
    {
        rules?.End();
        LordPieces.Now.End();
        Changed();
    }

    public void Noise(RoomSpot at, float reach) => rules.Noise(at, reach);
    public void Daze(float seconds) => rules.Daze(seconds);

    protected override void Judge(LordAsk ask, int body)
    {
        if (IsOn && ask.IsMoney && Night.Now.IsLoose(body) && Night.Now.State.Money >= Handful && rules.Coins(ask.At))
        {
            Night.Now.Pay(Handful);
            Changed();
        }
        if (ask.IsMoney) return;
        if (!IsOn || !Night.Now.IsLoose(body) || IsDown(body) || Stretch.Between(Crew.Now.At(body), Crew.Now.At(ask.Body)) > Player.HandsReach) return;
        // The key that stays down comes again after this long.
        rules.PullUp(ask.Body, Player.PushAgain);
        Changed();
    }

    // From any computer.
    public void Scatter(RoomSpot at) => Ask(new LordAsk { IsMoney = true, At = at });
    public void PullUp(int body) => Ask(new LordAsk { Body = body });

    void Decide()
    {
        if (!LastDay.Now.Is(EndStage.Chase))
        {
            End();
            return;
        }
        for (int body = 0; body < Crew.Most; body++)
        {
            prey[body] = default;
            if (!Crew.Now.IsPlaying(body) || !Night.Now.IsLoose(body)) continue;
            BodyState his = Crew.Now.StateOf(body);
            prey[body] = new LordPrey { IsLoose = true, At = Crew.Now.At(body), Carries = BombRun.Now.State.Where == BombWhere.Carried && BombRun.Now.Holds(body), Loudness = Crew.Now.Loudness(body), Dazzles = IsDazzledBy(body), Speed = Vector3.ProjectOnPlane(his.Speed, Vector3.up).magnitude, IsLow = his.Crouched > 0.5f };
        }
        rules.Step(Time.deltaTime, prey, BombRun.Now.State.Where switch
        {
            BombWhere.Lies => LordBomb.Lies, BombWhere.Carried => LordBomb.Carried, BombWhere.Stolen => LordBomb.Stolen, BombWhere.Door => LordBomb.Burns, _ => LordBomb.None,
        }, BombRun.Now.At, BombRun.Now.IsStolen && BombRun.Now.State.Holders.Count > 0);
        LordPieces.Now.Step(Time.deltaTime, rules, prey, BombRun.Now.At);
        Changed();
    }

    // His torch shines in Gerald's face.
    bool IsDazzledBy(int body)
    {
        RoomSpot at = Crew.Now.At(body);
        if (!Tools.Now.IsLit(body) || at.Room != State.At.Room) return false;
        Vector3 to = State.At.At + Vector3.up * FaceHigh - at.At - Vector3.up * Physique.Of((Speaker)body).Eye;
        Vector3 back = -Vector3.ProjectOnPlane(to, Vector3.up);
        return to.magnitude < TorchFar && Vector3.Angle(Quaternion.Euler(-Crew.Now.StateOf(body).Up, at.Turn, 0f) * Vector3.forward, to) < TorchHalf && Vector3.Angle(Quaternion.Euler(0f, State.At.Turn, 0f) * Vector3.forward, back) < SeesTorch;
    }

    // ---- On every computer

    protected override void Update()
    {
        if (Decides && IsOn) Decide();
        base.Update();
        if (IsOn) Advise();
    }

    // Who and where, and what can still be done.
    void Advise()
    {
        bool isStolen = BombRun.Now.IsStolen;
        if (isStolen && !wasStolen) NetNotice.Show("Gerald has the bomb! Pull it out of his arms, all of you.");
        wasStolen = isStolen;
        for (int body = 0; body < Crew.Most; body++)
        {
            if (thrown[body] == State.Throws[body]) continue;
            thrown[body] = State.Throws[body];
            if (body != Me && CatchesOf(body) < State.Lives) NetNotice.Show($"{NetPlayer.NameOf(body)} lies in the {House.Now.Rooms[State.Lands[body].Room].Name.ToLowerInvariant()}. {(CatchesOf(body) == State.Lives - 1 ? "Once more and Gerald kills them." : "Pull them up.")}");
        }
    }

    protected override void Heard(LordState before)
    {
        // Whoever comes in later does not see what is over.
        if (before == null) Array.Copy(State.Throws, thrown, thrown.Length);
    }

    void LateUpdate()
    {
        if (!IsOn)
        {
            if (isDrawn) Lord.Now.Hide();
            isDrawn = false;
            shown = LordMood.Away;
            return;
        }
        Glide(Time.deltaTime);
        if (House.Now.IsPlaced(drawn.Room)) Show();
        else if (Lord.Now.gameObject.activeSelf) Lord.Now.Hide();
        Sound(Time.deltaTime);
        shown = State.Mood;
    }

    // In places of the room, so that it does not matter when the room itself is put elsewhere. As Hunter does it.
    void Glide(float delta)
    {
        if (delta <= 0f) return;
        RoomSpot to = State.At, from = drawn;
        if (isDrawn && from.Room != to.Room && House.Now.Behind(from.Room, PortTo(from.Room, to.Room), out int own) == to.Room)
        {
            // Through that doorway, as if the two rooms were one.
            RoomSpot here = House.Now.PortOf(from.Room, PortTo(from.Room, to.Room)), there = House.Now.PortOf(to.Room, own);
            Quaternion turned = Quaternion.Euler(0f, there.Turn + 180f - here.Turn, 0f);
            (drawn, glide) = (new RoomSpot(to.Room, there.At + turned * (from.At - here.At), from.Turn + turned.eulerAngles.y), turned * glide);
        }
        if (!isDrawn || drawn.Room != to.Room || (drawn.At - to.At).sqrMagnitude > Jump * Jump) (drawn, glide, shoulders) = (to, Vector3.zero, 0f);
        isDrawn = true;
        drawn.At = Vector3.SmoothDamp(drawn.At, to.At, ref glide, Glides, CatchesUp);
        drawn.Turn = Mathf.SmoothDampAngle(drawn.Turn, to.Turn, ref shoulders, Glides);
        speed = new Vector3(glide.x, 0f, glide.z).magnitude;
    }

    static int PortTo(int room, int behind)
    {
        for (int port = 0; port < House.Ports(room); port++) if (House.Now.Behind(room, port, out _) == behind) return port;
        return 0;
    }

    void Show()
    {
        float high = LordActs.Now.High;
        if (high < 0f)
        {
            Lord.Now.Hide();
            return;
        }
        Lord.Now.Prey = LooksAt();
        Lord.Now.Show(PoseNow(), House.Now.World(drawn) + Vector3.up * high, House.Now.Rooms[drawn.Room].transform.eulerAngles.y + drawn.Turn, speed);
    }

    LordPose PoseNow() => State.Mood switch
    {
        LordMood.Wakes => State.Since is > 0.8f and < 0.8f + Roaring ? LordPose.Roar : LordPose.Stand,
        LordMood.Grabs => State.Since < LordRules.Reaches ? LordPose.Reach : LordPose.Stand,
        LordMood.Throws => LordPose.Throw,
        LordMood.Beheads => LordPose.Behead,
        LordMood.Bends => LordPose.Grab,
        LordMood.Carries => BombRun.Now.State.Holders.Count > 0 ? LordPose.Tugged : LordPose.CarryBomb,
        LordMood.Hurls => State.Since < LordRules.LetsGo ? LordPose.Lift : LordPose.Hurl,
        LordMood.Brings => LordPose.Pull,
        LordMood.Hushes => State.Since < LordRules.Blows ? LordPose.Roar : LordPose.Listen,
        LordMood.Climbs => LordPose.Climb,
        LordMood.Blocks => LordPose.Block,
        LordMood.Pinned => State.Since < State.Lasts - 0.7f ? LordPose.Pinned : LordPose.Roar,
        LordMood.Picks when speed <= 0.3f => LordPose.Pick,
        LordMood.Reels => State.Since < 0.6f ? LordPose.Tugged : State.Since < 0.6f + Roaring ? LordPose.Roar : LordPose.Stand,
        _ => State.IsAtDoor ? LordPose.Tear : speed > Runs ? LordPose.Run : speed > 0.1f ? LordPose.Walk : LordPose.Stand,
    };

    Vector3? LooksAt()
    {
        if (State.Mood is LordMood.Hurls or LordMood.Picks) return House.Now.World(State.Aim) + Vector3.up * (State.Mood == LordMood.Picks ? 0.1f : 1.2f);
        if (State.Mood == LordMood.Brings) return LordActs.Now.Loose;
        if (State.Mood is LordMood.Hushes or LordMood.Pinned or LordMood.Climbs) return null;
        if (State.Mood == LordMood.Bends) return House.Now.World(BombRun.Now.At) + Vector3.up * 0.5f;
        if (State.Mood == LordMood.Carries && BombRun.Now.State.Holders.Count > 0) return EyeOf(BombRun.Now.State.Holders[0]);
        return State.Prey >= 0 ? EyeOf(State.Prey) : null;
    }

    static Vector3? EyeOf(int body) => Crew.Now.Bodies[body].gameObject.activeSelf ? Crew.Now.Bodies[body].Eye.position : null;

    // ---- What is heard of him, wherever he is

    void Sound(float delta)
    {
        bool isNew = shown != State.Mood;
        untilRoar -= delta;
        if (isNew && State.Mood is LordMood.Wakes or LordMood.Reels || State.Mood == LordMood.Hunts && untilRoar <= 0f)
        {
            untilRoar = RoarsEvery * Random.Range(0.8f, 1.4f);
            Say("Demon horns", RoarHalves, Settings.JumpScares.IsOn ? 1f : 0.45f);
        }
        if (isNew && State.Mood == LordMood.Grabs) Say("Demon growls", StepHalves, 1f);
        // Then he stands there, and that is worse.
        int inHand = InHand;
        if (inHand != held && inHand >= 0) Say(Settings.Gore.IsOn ? "Turn neck" : "Cloth slides", StepHalves, 1f);
        else if (inHand != held && Settings.Gore.IsOn) Say("Wet slap", StepHalves, 0.7f);
        held = inHand;
        untilBeat = State.IsAtDoor ? untilBeat - delta : 0f;
        if (State.IsAtDoor && untilBeat <= 0f)
        {
            untilBeat = BeatsEvery;
            Say("Door banging", BeatHalves, 1f);
        }
        float moved = before.Room == drawn.Room ? Vector3.Distance(before.At, drawn.At) : 0f;
        before = drawn;
        // Over their heads LordActs lets him be heard.
        if (moved < Jump && State.Mood != LordMood.Climbs) gone += moved;
        if (gone < Stride) return;
        gone = 0f;
        Say(DemonLook.StepOn(Mixer.Here.FloorIn(drawn)), StepHalves, Settings.BodyLoudness);
        Say("Gerald step", StepHalves, Settings.BodyLoudness);
    }

    void Say(string name, float halves, float loudness)
    {
        if (!House.Now.Hear(drawn, out Vector3 from, out float length, out int shut)) return;
        // In a room that stands here the Mixer does the rest.
        if (House.Now.IsPlaced(drawn.Room)) from = House.Now.World(drawn) + Vector3.up * HeadHigh;
        else loudness *= halves / (halves + length + shut * DoorCounts);
        if (loudness < Least) return;
        AudioSource heard = Mixer.Here.Play(name, from, loudness);
        (heard.pitch, heard.minDistance) = (Random.Range(0.8f, 0.88f), Near);
    }

    // For Tension: how loud the music of the chase is for whoever is afraid here, and how close he is, both from 0 to 1.
    public void Frighten(int who, out float size, out float close)
    {
        close = who < 0 || !House.Now.IsPlaced(drawn.Room) ? 0f : Mathf.InverseLerp(FeltFrom, FeltWhole, Vector3.Distance(House.Now.World(drawn), Crew.Now.Mine.transform.position));
        bool isRunning = State.Mood is LordMood.Hunts or LordMood.Grabs or LordMood.Throws or LordMood.Hurls or LordMood.Brings or LordMood.Blocks;
        size = !isRunning ? Calmer : State.Prey == who || who >= 0 && BombRun.Now.Holds(who) ? 1f : ForFriends;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
