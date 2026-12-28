using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum MaidWhat { Rock, Pull, LetGo }

[Serializable]
public struct MaidAsk
{
    public int What, Body;
    // Of whoever sits in the cart: how many times he threw himself aside since the last time, and how far he leans.
    public float Times, Leans;
}

// The cleaning lady: dirt, wet floors, and now and then somebody out of a hiding place into her cart. The mind is MaidRules and only runs where it is decided; every computer draws her where her room stands.
// Nobody bumps into her, her cart or her signs. After Hunter and Minions: whoever they have is not hers.
[DefaultExecutionOrder(44)]
public class Maid : Post<MaidState, MaidAsk>
{
    const float HeadHigh = 1.5f, HisEyes = 2f, Reaches = 4f;
    // Of her grumbling in rooms that do not stand here: after how many metres it is half as loud, how many of them a shut door counts for, how near a doorway it is loudest, and how soft is nothing.
    const float Halves = 12f, ShutDoor = 5f, Near = 4f, Least = 0.1f;
    const string Grumbles = "Maid mutters", Angry = "Maid gasps", Shrieks = "Maid shrieks";
    // How far somebody stays from the middle of the cart, and how fast it shoves him aside.
    const float Aside = 0.72f, Shoves = 2.6f;

    public static Maid Now { get; private set; }

    public MaidLook Look;
    public MaidFloor Floor;
    public CartThings Things;

    MaidRules rules;
    MaidFloorRules floor;
    HunterCastle castle;
    readonly MaidRider[] riders = new MaidRider[Crew.Most];
    readonly MaidGuest[] guests = new MaidGuest[Crew.Most];
    readonly MaidGlide body = new MaidGlide(), cart = new MaidGlide();
    int marked = -1, grumbled, angered, shrieked, opened = -1;
    bool isOut, hasToBegin;

    protected override string Line => "maid";
    static bool IsNight => !LastDay.Now.IsOn && Night.Now.State.Phase is (NightPhase.Out or NightPhase.Demon);
    static bool IsLate => Night.Now.State.Phase == NightPhase.Demon || GreatDoor.IsBlown || GreatDoor.Now.State.Left >= 0f;

    // In her cart. Not any more as soon as the demon has him or he hangs: a guest can hear that before her own word.
    public bool Has(int body) => State.Load == body && IsNight && Night.Now.IsLoose(body) && !Hunter.Now.Drags(body) && !LastBlow.Now.Has(body);

    void Awake() => Now = this;

    void Start()
    {
        castle = new HunterCastle(House.Now);
        Look.gameObject.SetActive(false);
        for (int i = 0; i < Crew.Most; i++) riders[i] = Crew.Now.Bodies[i].gameObject.AddComponent<MaidRider>();
        Mixer.Here.Prepare(new[] { Grumbles, Angry, Shrieks, "Wood knock" });
        MaidNumbers.Tuned();
        if (!Decides) return;
        RoomSpot[] hooks = NightTied.Now.Hooks.Select(h => new RoomSpot(h.Room, House.Now.Rooms[h.Room].transform.InverseTransformPoint(h.transform.position))).ToArray();
        floor = new MaidFloorRules(castle, Floor.State, Night.Now.Bedroom, hooks, UnityEngine.Random.Range(0, int.MaxValue));
        rules = new MaidRules(castle, CartGround.Of(Things, House.Now.Rooms.Length), Things, State, floor, hooks, UnityEngine.Random.Range(0, int.MaxValue)) { Took = Hunter.Now.PullOut, Heard = metres => Hunter.Now.Noise(State.At, metres), IsHookTaken = hook => Night.Now.IsHookTaken(hook, -1), Hangs = Hang, StatueIn = room => Bride.Now.StandsIn(room) };
        Tune.Text("Maid/Now", () => $"{rules.Mind()}, in {State.At.Room}, has {State.Load}\ndirt {Floor.State.Dirt.Count}, wet {Floor.State.Wet.Count}", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- For everybody

    public void Rock(float times, float leans) => Ask(new MaidAsk { What = (int)MaidWhat.Rock, Times = times, Leans = leans });
    public void Pull(int body) => Ask(new MaidAsk { What = (int)MaidWhat.Pull, Body = body });
    public void LetGo() => Ask(new MaidAsk { What = (int)MaidWhat.LetGo });

    // ---- Where it is decided

    protected override void Judge(MaidAsk ask, int body)
    {
        if ((MaidWhat)ask.What == MaidWhat.Rock) rules.Rock(body, ask.Times, ask.Leans);
        else if ((MaidWhat)ask.What == MaidWhat.LetGo) rules.Help(body, false);
        else if (body != ask.Body && ask.Body == State.Load && CanHelp(body)) rules.Help(body, true);
        Changed();
    }

    bool CanHelp(int body) => Night.Now.IsLoose(body) && !Trips.Now.IsTripping(body) && !Hunter.Now.Drags(body) && IsNear(body);

    // A horn that carries this far.
    public void Scare(RoomSpot at, float reach)
    {
        if (!isOut || Stretch.Between(at, State.At) > reach) return;
        rules.Scare();
        Changed();
    }

    // Something thrown hit her.
    public void Strike()
    {
        if (!isOut) return;
        rules.Struck();
        Changed();
    }

    // As the minion does it.
    static void Hang(int body, int hook)
    {
        Bags.Now.DropAll(body);
        GreatDoor.Now.CountCatch(body);
        Night.Now.TieAt(body, hook);
    }

    // In a doorway he can stand in the other room.
    bool IsNear(int body)
    {
        RoomSpot at = Crew.Now.At(body);
        return at.Room == State.At.Room ? Vector3.Distance(at.At, State.At.At) < Reaches : House.Now.IsJoined(at.Room, State.At.Room) && Vector3.Distance(House.Now.World(at), House.Now.World(State.At)) < Reaches;
    }

    int Signs => Floor.State.Wet.Count(p => p.HasSign);

    void Decide()
    {
        // For the film of his change everything stands still, and so it does while all who live are in the woods.
        if (Night.Now.IsTurning || Woods.StopsNight) return;
        for (int i = 0; i < Crew.Most; i++)
        {
            bool isLoose = Crew.Now.IsPlaying(i) && Night.Now.IsLoose(i) && !Woods.Holds(i) && !Hunter.Now.Drags(i) && !Bride.Now.Has(i) && !LastBlow.Now.Has(i) && !GreatDoor.Now.IsOut(i) && !Ducts.Now.Holds(i);
            guests[i] = isLoose ? new MaidGuest { IsLoose = true, At = Crew.Now.At(i), Hidden = Trips.Now.IsSafe(i) ? -1 : Hunter.Now.State.Hidden[i] } : new MaidGuest { Hidden = -1 };
        }
        bool wasOut = isOut;
        isOut = IsNight && !GreatDoor.IsEnd;
        if (isOut && !wasOut)
        {
            hasToBegin = true;
            floor.Begin();
            Floor.Tell();
        }
        if (!isOut && wasOut)
        {
            rules.GoAway();
            floor.Clear();
            Floor.Tell();
        }
        if (isOut || wasOut) Changed();
        if (!isOut) return;
        if (hasToBegin) hasToBegin = !rules.Begin(guests);
        HunterState he = Hunter.Now.State;
        (int wet, int signs, MaidMood mood) = (Floor.State.Wet.Count, Signs, State.Mood);
        if (State.Helper >= 0 && (!Crew.Now.IsPlaying(State.Helper) || !CanHelp(State.Helper))) rules.Help(State.Helper, false);
        rules.Step(Time.deltaTime, guests, he.Mood == HunterMood.Away ? new RoomSpot(-1, Vector3.zero) : he.At, IsLate);
        if (floor.Step(Time.deltaTime, room => Array.Exists(guests, g => g.IsLoose && g.At.Room == room)) || wet != Floor.State.Wet.Count || signs != Signs || mood != State.Mood) Floor.Tell();
    }

    // ---- On every computer

    protected override void Update()
    {
        if (Decides) Decide();
        base.Update();
        if (Has(Me) && riders[Me].IsIn) riders[Me].Struggle(Time.deltaTime);
        if (State.Opened >= 0 && State.Opened != opened) castle.HideOf(State.Opened).Swing();
        if (State.Grumbles != grumbled) Say(Grumbles, 0.8f);
        if (State.Angers != angered) Say(Angry, 0.7f);
        if (State.Shrieks != shrieked) Say(Shrieks, 1f);
        (opened, grumbled, angered, shrieked) = (State.Opened, State.Grumbles, State.Angers, State.Shrieks);
    }

    protected override void Heard(MaidState before)
    {
        if (before == null) (opened, grumbled, angered, shrieked) = (State.Opened, State.Grumbles, State.Angers, State.Shrieks);
    }

    // Where she is drawn MaidLook mutters. Where only her room stands the Mixer knows the doors, elsewhere it comes out of the doorway that leads to her.
    void Say(string sound, float loud)
    {
        if (State.Mood == MaidMood.Away || Look.gameObject.activeSelf) return;
        if (House.Now.IsPlaced(State.At.Room))
        {
            Mixer.Here.Play(sound, House.Now.World(State.At) + Vector3.up * HeadHigh, loud).minDistance = Near;
            return;
        }
        if (!House.Now.Hear(State.At, out Vector3 from, out float length, out int shut)) return;
        float left = loud * Halves / (Halves + length + shut * ShutDoor);
        if (left >= Least) Mixer.Here.Play(sound, from, left).minDistance = Near;
    }

    void LateUpdate()
    {
        for (int i = 0; i < Crew.Most; i++) if (riders[i].IsIn && !Has(i)) GetOut(i);
        // Whoever is in the cart is where she is, also when that room did not stand here yet.
        if (Has(Me) && !House.Now.IsPlaced(State.At.Room)) House.Now.Bring(State.At);
        bool isSeen = State.Mood != MaidMood.Away && House.Now.IsPlaced(State.At.Room) && (House.Now.Rooms[State.At.Room].IsShown || Has(Me));
        if (Look.gameObject.activeSelf != isSeen) Look.gameObject.SetActive(isSeen);
        if (!isSeen)
        {
            body.IsOn = cart.IsOn = false;
            return;
        }
        body.Step(State.At, Time.deltaTime);
        cart.Step(State.Cart, Time.deltaTime);
        int number = Has(Me) ? -1 : House.Now.DrawnIn(State.At);
        if (number != marked)
        {
            House.Mark(Look, marked = number);
            House.MarkLamp(Look.Lamp, number);
        }
        Look.Sees = State.Prey >= 0 ? Crew.Now.Bodies[State.Prey].Eye.position : State.Mood is MaidMood.Stares or MaidMood.Looks ? Nearest() : null;
        Vector3 at = House.Now.World(body.At);
        Look.CartAt = (House.Now.World(cart.At), cart.WorldTurn);
        Look.Show(Pose(State), at, body.WorldTurn, body.Pace);
        LetsPass(Time.deltaTime);
        for (int i = 0; i < Crew.Most; i++)
        {
            if (!Has(i)) continue;
            if (!riders[i].IsIn && i != Me && Crew.Now.IsIn) NetNotice.Show($"{NetPlayer.NameOf(i)} is in the cart of the cleaning lady. Pull them out!");
            riders[i].Ride(Look.Held, at.y, Time.deltaTime);
            if (i != Me && State.Helper < 0 && Crew.Now.At(Me).Room == State.At.Room && Night.Now.IsLoose(Me)) Crew.Now.Mine.Tell($"{Prompts.Key(Do.Use)} Hold on to {NetPlayer.NameOf(i)} and pull them out of the cart");
        }
    }

    // The demon before all others.
    Vector3? Nearest()
    {
        HunterState he = Hunter.Now.State;
        if (he.Mood != HunterMood.Away && he.At.Room == State.At.Room) return House.Now.World(he.At) + Vector3.up * HisEyes;
        int best = -1;
        for (int i = 0; i < Crew.Most; i++)
            if (Crew.Now.IsPlaying(i) && !Night.Now.IsDead(i) && !Woods.Holds(i) && !Hunter.Now.IsHidden(i) && !Ducts.Now.Holds(i) && Crew.Now.At(i).Room == State.At.Room && (best < 0 || Far(i) < Far(best))) best = i;
        return best < 0 ? null : Crew.Now.Bodies[best].Eye.position;

        float Far(int body) => (Crew.Now.At(body).At - State.At.At).sqrMagnitude;
    }

    // Nobody bumps into the cart, but he does not stay in it either: walls stop him, and then it goes past him.
    void LetsPass(float delta)
    {
        Player mine = Crew.Now.Mine;
        if (!mine.HasControl || !mine.Walks || !House.Now.IsPlaced(cart.At.Room)) return;
        Vector3 off = Quaternion.Euler(0f, -cart.WorldTurn, 0f) * (mine.transform.position - House.Now.World(cart.At));
        var to = new Vector3(off.x, 0f, off.z - Mathf.Clamp(off.z, 0f, 0.85f));
        if (Mathf.Abs(off.y) > 1f || to.magnitude > Aside) return;
        Vector3 way = to.magnitude > 0.05f ? to.normalized : Vector3.right;
        mine.StepAside(Quaternion.Euler(0f, cart.WorldTurn, 0f) * way * Mathf.Min(Aside - to.magnitude, Shoves * delta));
    }

    public static MaidPose Pose(MaidState state) => state.Mood switch
    {
        MaidMood.Mops => MaidPose.Mop,
        MaidMood.Signs => MaidPose.PlaceSign,
        MaidMood.Looks => state.Opened >= 0 ? MaidPose.Pull : MaidPose.Stare,
        MaidMood.Warns => MaidPose.Warn,
        MaidMood.Lunges => MaidPose.Lunge,
        MaidMood.Grabs or MaidMood.Carries => MaidPose.Carry,
        MaidMood.Loads => MaidPose.Load,
        MaidMood.Tips => MaidPose.Tip,
        MaidMood.Drives or MaidMood.Walks => state.IsPushing ? MaidPose.Push : MaidPose.Walk,
        MaidMood.Stares => state.Load >= 0 ? MaidPose.Push : MaidPose.Stare,
        _ => MaidPose.Walk,
    };

    void GetOut(int body)
    {
        bool isHers = State.Freed == body && IsNight && Night.Now.IsLoose(body) && !Hunter.Now.Drags(body) && !LastBlow.Now.Has(body);
        riders[body].GetOut(isHers ? State.Lands : null);
        if (isHers && State.IsTipped) Floor.Tipped(body);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}

// Smooths what comes over the line. In places of the room, so that it does not matter when the room itself is put elsewhere.
public class MaidGlide
{
    const float Glides = 0.1f, CatchesUp = 8f, TurnsIn = 0.14f;

    RoomSpot at;
    Vector3 glide;
    float turning;

    public bool IsOn;
    public RoomSpot At => at;
    public float WorldTurn => House.Now.Rooms[at.Room].transform.eulerAngles.y + at.Turn;
    public float Pace => new Vector2(glide.x, glide.z).magnitude;

    public void Step(RoomSpot to, float delta)
    {
        if (IsOn && at.Room != to.Room && House.Now.IsJoined(at.Room, to.Room))
        {
            Transform from = House.Now.Rooms[at.Room].transform, there = House.Now.Rooms[to.Room].transform;
            glide = there.InverseTransformDirection(from.TransformDirection(glide));
            at = new RoomSpot(to.Room, there.InverseTransformPoint(from.TransformPoint(at.At)), at.Turn + from.eulerAngles.y - there.eulerAngles.y);
        }
        if (!IsOn || at.Room != to.Room) (at, glide, turning, IsOn) = (to, Vector3.zero, 0f, true);
        at.At = Vector3.SmoothDamp(at.At, to.At, ref glide, Glides, CatchesUp, delta);
        at.Turn = Mathf.SmoothDampAngle(at.Turn, to.Turn, ref turning, TurnsIn, Mathf.Infinity, delta);
    }
}
