using System;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public struct BrideAsk { }

// The stone bride: a statue that only moves while nobody looks. The mind is BrideRules and only runs where it is decided; every computer shows her where her room stands, and never moves her before the eyes of its own player.
// After the players, House, NightClock and ChoreLight.
[DefaultExecutionOrder(44)]
public class Bride : Post<BrideState, BrideAsk>
{
    // Not in the last seconds of a night, so that she never holds somebody when he changes.
    const float LastSeconds = 30f;
    // Lamps, metres to whoever plays here: from where they flicker and where most. How deep, how often, and for whoever wants no flashes.
    const float FlickersFrom = 12f, FlickersMost = 2.5f, Deep = 0.6f, Often = 2.2f, Calm = 0.35f;
    // The low tone begins somewhere between these two, and in one hunt out of so many not at all.
    const float ToneLeast = 7f, ToneMost = 14f, ToneLoud = 0.5f;
    const int Toneless = 5;
    // Of her sounds in rooms that do not stand here, see Maid.
    const float Halves = 14f, ShutDoor = 5f, Near = 3f, Least = 0.1f, Middle = 1f;
    // Seconds to turn his head to her face.
    const float Turns = 0.18f;
    const string Grinds = "Stone bride grinds", Breathes = "Stone bride breath", Knocks = "Stone bride knock", Hums = "Stone bride tone", Buzzes = "Stone bride flicker", Grabs = "Stone bride grabs";

    public static Bride Now { get; private set; }

    // What all poses share, and one for every BridePose.
    public GameObject Body;
    public GameObject[] Poses;
    public Collider Solid;
    // Between her eyes when she holds somebody.
    public Transform Face;

    BrideRules rules;
    BrideSight sight;
    HunterCastle castle;
    readonly BrideGuest[] guests = new BrideGuest[Crew.Most];
    readonly BrideEye[] eyes = new BrideEye[Crew.Most];
    RoomSpot drawn;
    BridePose pose;
    bool isOut, isDrawn, holdsMe;
    // As the others heard her last.
    int told;
    int marked = -1, stops, breaths, knocks, blinks, shownPrey = -1;
    float blinkAt = float.NegativeInfinity, tone, heldFor;
    BrideMood shown;

    protected override string Line => "bride";
    static Player Mine => Crew.Now.Mine;
    static bool IsNight => !LastDay.Now.IsOn && !GreatDoor.IsEnd && Night.Now.State.Phase is NightPhase.Out or NightPhase.Demon;
    // He, Gerald or a minion is at work.
    static bool IsHunt => Hunter.Now.State.Mood is HunterMood.Hunts or HunterMood.Stares or HunterMood.Drags || Minions.Now.IsBusy || LastBlow.Now.IsBusy || LordHunt.IsOn;
    // Nor beside him or the maid: they would walk through each other.
    bool IsAlone => !(Hunter.Now.IsAbout && Hunter.Now.Where.Room == State.At.Room) && !(Maid.Now.State.Mood != MaidMood.Away && Maid.Now.State.At.Room == State.At.Room);
    bool MayHunt => IsAlone && Night.Now.State.Phase == NightPhase.Out && Night.Now.State.Left > LastSeconds && !IsHunt && !GreatDoor.IsBlown && GreatDoor.Now.State.Left < 0f;

    // Not any more as soon as a minion has him: a guest can hear that before her own word.
    public bool Has(int body) => State.Mood == BrideMood.Holds && State.Prey == body && IsNight && Night.Now.IsLoose(body) && !Minions.Now.Has(body);
    // Where she stands still in this room.
    public Vector3? StandsIn(int room) => State.Mood is BrideMood.Stands or BrideMood.Leaves or BrideMood.Holds && State.At.Room == room ? State.At.At : null;
    public bool HoldsMe => Has(Crew.Now.Me);
    // Every lamp around whoever plays here is out for a moment, his own torch too.
    public bool IsDark { get; private set; }

    void Awake() => Now = this;

    void Start()
    {
        castle = new HunterCastle(House.Now);
        sight = new BrideSight(castle);
        Body.SetActive(false);
        foreach (GameObject one in Poses) one.SetActive(false);
        Solid.enabled = false;
        Mixer.Here.Prepare(new[] { Grinds, Breathes, Knocks, Hums, Buzzes, Grabs });
        if (!Decides) return;
        // The hooks too: somebody hangs there with a friend before him.
        Vector3[][] things = Array.ConvertAll(House.Now.Rooms, room => room == null ? new Vector3[0] : room.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m is IUsable or Hook).Select(m => room.transform.InverseTransformPoint(m.transform.position)).ToArray());
        rules = new BrideRules(castle, sight, things, State, Random.Range(0, int.MaxValue)) { HandsOver = Night.Now.HandOver };
        Tune.Text("Bride/Now", () => $"{State.Mood} {State.Pose} in {State.At.Room}, after {State.Prey}\n{rules.Mind()}", this);
        Tune.Button("Bride/Wake", WakeNow, this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- Where it is decided

    protected override void Judge(BrideAsk ask, int body) { }

    // For a trial.
    public void WakeNow() => rules.WakeNow();
    public void PutAt(RoomSpot at)
    {
        rules.PutAt(at);
        Changed();
    }

    void Decide()
    {
        // Everything stands still, as with the maid.
        if (Night.Now.IsTurning || Woods.StopsNight) return;
        bool wasOut = isOut;
        isOut = IsNight;
        if (isOut && !wasOut) rules.Begin(Night.Now.State.Number);
        if (!isOut)
        {
            if (wasOut) rules.GoAway();
            TellAll();
            return;
        }
        for (int i = 0; i < Crew.Most; i++)
        {
            eyes[i] = EyeOf(i);
            bool isLoose = Crew.Now.IsPlaying(i) && Night.Now.IsLoose(i) && !Woods.Holds(i) && !Hunter.Now.Drags(i) && !LastBlow.Now.Has(i) && !GreatDoor.Now.IsOut(i) && !Ducts.Now.Holds(i) && !Maid.Now.Has(i) && !Trips.Now.IsTripping(i) && !Trips.Now.IsSafe(i);
            guests[i] = isLoose ? new BrideGuest { IsLoose = true, IsHidden = Hunter.Now.IsHidden(i), At = Crew.Now.At(i) } : default;
        }
        rules.Step(Time.deltaTime, guests, eyes, MayHunt, Night.Now.Danger);
        TellAll();
    }

    // Most of the night she only stands there.
    void TellAll()
    {
        int now = HashCode.Combine((int)State.Mood, (int)State.Pose, State.At.Room, State.At.At, State.At.Turn, State.Prey, State.Stops + State.Breaths + State.Knocks + State.Blinks);
        if (now == told) return;
        told = now;
        Changed();
    }

    // From a cupboard he looks out of its front, and on a hook from below it.
    BrideEye EyeOf(int body)
    {
        if (!Crew.Now.IsPlaying(body) || Night.Now.IsDead(body) || Woods.Holds(body) || Ducts.Now.Holds(body) || Trips.Now.IsTripping(body)) return default;
        BodyState state = Crew.Now.StateOf(body);
        Physique size = Physique.Of((Speaker)body);
        bool isHung = Night.Now.IsTied(body);
        RoomSpot at = isHung ? NightTied.Now.SpotOf(body) : Crew.Now.At(body);
        if (Hunter.Now.IsHidden(body))
        {
            RoomSpot front = castle.FrontOf(Hunter.Now.State.Hidden[body]);
            at = new RoomSpot(front.Room, front.At, at.Turn);
        }
        return new BrideEye { Sees = true, IsHung = isHung, At = at, High = size.Eye - (size.Tall - size.Low) * state.Crouched, Up = state.Up };
    }

    // ---- On every computer

    protected override void Update()
    {
        if (Decides) Decide();
        base.Update();
        if (State.Stops != stops) Say(Grinds, 0.8f);
        if (State.Breaths != breaths) Say(Breathes, 0.9f);
        if (State.Knocks != knocks) Say(Knocks, 1f);
        if (State.Blinks != blinks)
        {
            blinkAt = Time.time;
            Say(Buzzes, 0.8f);
        }
        Know();
        if (State.Mood == BrideMood.Hunts && shown != BrideMood.Hunts) tone = Random.Range(0, Toneless) == 0 ? 0f : Random.Range(ToneLeast, ToneMost);
        shown = State.Mood;
        TellFriends();
        HoldMine();
    }

    protected override void Heard(BrideState before)
    {
        if (before == null) Know();
    }

    void Know() => (stops, breaths, knocks, blinks) = (State.Stops, State.Breaths, State.Knocks, State.Blinks);

    void Say(string sound, float loud)
    {
        if (State.Mood == BrideMood.Away) return;
        if (House.Now.IsPlaced(State.At.Room))
        {
            Mixer.Here.Play(sound, House.Now.World(State.At) + Vector3.up * Middle, loud).minDistance = Near;
            return;
        }
        if (!House.Now.Hear(State.At, out Vector3 from, out float length, out int shut)) return;
        float left = loud * Halves / (Halves + length + shut * ShutDoor);
        if (left >= Least) Mixer.Here.Play(sound, from, left).minDistance = Near;
    }

    void TellFriends()
    {
        int prey = State.Mood == BrideMood.Holds && Has(State.Prey) ? State.Prey : -1;
        if (prey >= 0 && prey != shownPrey && prey != Crew.Now.Me && Crew.Now.IsIn) NetNotice.Show($"The stone bride has {NetPlayer.NameOf(prey)} in the {House.Now.Rooms[State.At.Room].Name.ToLowerInvariant()}. Go and look at her!");
        shownPrey = prey;
    }

    // Whoever plays here can only look her in the face.
    void HoldMine()
    {
        bool did = holdsMe;
        holdsMe = HoldsMe;
        if (holdsMe)
        {
            if (!did)
            {
                heldFor = 0f;
                Dread.Now.Startled();
                Mixer.Here.Play(Grabs, Mine.Eye.position, Settings.JumpScares.IsOn ? 1f : 0.4f);
            }
            heldFor += Time.deltaTime;
            Mine.HasControl = false;
            Mine.Tell(Night.Now.HasLooseFriend(Crew.Now.Me) ? "She lets go when a friend looks at her. Call them" : "She gives you to the little one, for a hook. Work yourself loose there");
            if (!isDrawn) return;
            Vector3 to = Face.position - Mine.Eye.position;
            float turn = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, up = Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, turned = 1f - Mathf.Exp(-Time.deltaTime / Turns);
            Mine.Place(Mine.transform.position, Mathf.LerpAngle(Mine.transform.eulerAngles.y, turn, turned), Mathf.Lerp(Mine.State.Up, up, turned));
        }
        // From here on Hunter keeps him, when a minion takes him over.
        else if (did && !Hunter.Now.HoldsMe && !Night.Now.IsDead(Crew.Now.Me) && !GreatDoor.IsEnd) Mine.HasControl = true;
    }

    void LateUpdate()
    {
        bool isThere = State.Mood != BrideMood.Away && House.Now.IsPlaced(State.At.Room);
        float ago = Time.time - blinkAt;
        bool isBlink = ago >= BrideRules.Warns && ago < BrideRules.Warns + BrideRules.Dark;
        IsDark = isThere && isBlink && House.Now.IsJoined(House.Now.Here, State.At.Room);
        // What the host decided can come late: before the eyes of whoever plays here she stands where she stood, until the dark or until he looks away.
        bool isWatched = isDrawn && !IsDark && State.Mood != BrideMood.Holds && House.Now.IsPlaced(drawn.Room) && !Decides && sight.IsSeen(drawn, EyeOf(Crew.Now.Me));
        if (!isWatched) (drawn, pose, isDrawn) = (State.At, State.Pose, isThere);
        bool isSeen = isDrawn && House.Now.Rooms[drawn.Room].IsShown;
        if (Body.activeSelf != isSeen) Body.SetActive(isSeen);
        for (int i = 0; i < Poses.Length; i++) if (Poses[i].activeSelf != (isSeen && i == (int)pose)) Poses[i].SetActive(!Poses[i].activeSelf);
        // Nobody walks through her, but whoever she holds stands against her.
        Solid.enabled = isDrawn && State.Mood != BrideMood.Holds;
        if (!isDrawn) return;
        transform.SetPositionAndRotation(House.Now.World(drawn), House.Now.Rooms[drawn.Room].transform.rotation * Quaternion.Euler(0f, drawn.Turn, 0f));
        int number = House.Now.DrawnIn(drawn);
        if (number != marked) House.Mark(this, marked = number);
        if (State.Mood is not (BrideMood.Hunts or BrideMood.Holds)) return;
        float far = Vector3.Distance(transform.position, Mine.transform.position);
        if (far < tone) Mixer.Here.Keep(Hums, transform, ToneLoud * Mathf.InverseLerp(tone, FlickersMost, far));
        if (State.Flickers) Flicker(far, ago);
    }

    // Slower than three times a second. The same lamps as the tasks use.
    void Flicker(float far, float ago)
    {
        bool isFew = Settings.FewFlashes.IsOn;
        float dark = Mathf.InverseLerp(FlickersFrom, FlickersMost, far) * (isFew ? Calm : Deep * Mathf.PerlinNoise(Time.time * Often, 7f));
        if (ago < BrideRules.Warns && !isFew) dark = Mathf.Max(dark, 0.45f * Mathf.PingPong(ago * Often * 2f, 1f));
        if (IsDark) dark = 1f;
        Dim(drawn.Room, dark);
        if (House.Now.Here != drawn.Room && House.Now.IsJoined(House.Now.Here, drawn.Room)) Dim(House.Now.Here, dark);
    }

    static void Dim(int room, float dark)
    {
        if (House.Now.Rooms[room].TryGetComponent(out ChoreLight light)) light.Flicker(dark);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
