using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

public enum HunterMood : byte { Away, Stares, Wanders, Listens, Hunts, Searches, Waits, Drags }

[Serializable]
public class HunterState
{
    public HunterMood Mood;
    public RoomSpot At;
    // Whom he hunts or drags; -1 for nobody.
    public int Prey = -1;
    // Who has him behind him, from the first look until he has lost him; -1 for nobody. The music of whoever it is goes on as long.
    public int Chased = -1;
    // While he hunts: he still stands and looks, and does not run yet.
    public bool IsLooking;
    // Seconds left that he runs from a horn or lies from a broom.
    public float Scared, Dazed;
    // By body: the number of the hiding place it is in, or -1. See HunterPlace.Code.
    public int[] Hidden = { -1, -1, -1, -1 };
    // The hiding place he stands before, and whether he has it open.
    public int Before = -1;
    public bool IsOpening;
    // A bit for every body whose last way in or out of a cupboard was through its loose back.
    public int Through;
    // His hand is on a shut door.
    public bool IsAtDoor;
    // While he drags: it is the last life, and he kills him there.
    public bool Kills;
}

// Somebody who plays, at this moment.
public struct HunterPrey
{
    // Plays, lives, and nobody has him. Or he hangs on a hook, and At is the floor below it.
    public bool IsLoose, IsHung;
    // A task of tonight in the room where he is asks for more time.
    public bool HasWork;
    public RoomSpot At;
    // How high the eyes are above the feet, metres per second, and the voice from 0 to 1.
    public float Eye, Speed, Loudness;
    public bool IsLow, HasLight, IsLaden;
    // In a secret passage, that he knows nothing about.
    public bool IsInDuct;
    // On a trip or just out of it: he sees and hears him, and neither begins a hunt nor takes hold of him.
    public bool IsRapt;
}

public struct HunterPlace
{
    public int Code, OneIn;
    // Where he stands before it, and the middle of the place itself, in the room.
    public Vector3 Front, Middle;
    public const int PerRoom = 64;
    public static int CodeOf(int room, int which) => room * PerRoom + which;
    public static int RoomOf(int code) => code / PerRoom;
}

// What the rules ask of the castle. Every place is one of the room itself.
public interface IHunterWorld
{
    int Rooms { get; }
    // Null where there is no room.
    NpcGround Ground(int room);
    void Size(int room, out Vector3 low, out Vector3 high);
    int Behind(int room, int port, out int behindPort);
    bool IsDoorOpen(int room, int port);
    void Open(int room, int port);
    // The doors one after the other; empty when there is no way.
    List<(int room, int port)> Way(int from, int to);
    // Nothing of this room is between the two, doors not counted.
    bool IsClear(int room, Vector3 a, Vector3 b);
    bool IsLit(int room, Vector3 at);
    IReadOnlyList<HunterPlace> Places(int room);
}

// How he thinks, without anything of a scene, so that thousands of nights can be tried outside Unity. Only runs where it is decided.
public class HunterRules
{
    public const float WanderSpeed = 1.6f, WanderSpeedLate = 2.6f, LookSpeed = 2.2f, LookSpeedLate = 3f, FleeSpeed = 4.6f;
    public const float SeesLit = 12f, SeesDark = 7f, Cone = 50f, ConeLate = 70f, SeesEarly = 0.6f, SensesLate = 1.5f, Feels = 1.5f;
    public const float HearsRunning = 10f, HearsWalking = 4f, HearsLaden = 5f, HearsWhisper = 2f, HearsVoice = 6f, HearsShout = 12f, ShutDoor = 5f;
    public const float LooksFor = 1.6f, LooksForMidnight = 0.9f, LooksForLate = 0.2f, SearchFor = 12f, SearchForLate = 12f, BreathesFor = 3f, BreathesForLate = 2f, OpensFor = 0.7f, Lifts = 2f, CalmAfterLetGo = 4f, StaresFor = 3f;
    // Metres per second at most where nobody can see him, on his way to the front door: as fast as Hunter can draw him.
    public const float Unseen = 14f;
    // As many metres as a shut door takes him then.
    const float DoorCosts = 10f;
    // A noise this near the door of the bedroom comes from behind it.
    const float OfTheBed = 0.2f;
    // How often he opens it while somebody who is loose is at home too, and how long he keeps to that.
    const float LooksInOnAll = 0.15f, KeepsTo = 40f, Straight = 10f;
    const int Hall = 0, LooksAtHis = 6, FarOf = 6, Tries = 8;
    const float FindsEarly = 0.1f, FindsLate = 0.2f;
    // Before midnight he is never faster than somebody who runs. How long he follows with his ears what just went out of sight, and how often he guesses on from there.
    const float FastestMan = 4.65f, Follows = 0.3f;
    const int Guesses = 2;
    // Seconds a clue counts, a room stays fresh in his mind and a hiding place stays checked; metres a used hiding place is worth, and how much sooner he opens it.
    const float ClueLasts = 45f, Forgets = 90f, StaysChecked = 25f, UsedNearer = 4f, UsedOpens = 0.15f;
    const int MostUsed = 3;
    // How often he waits on their way home, pretends to go, and searches a room he only passes: at seven and before midnight.
    const float CutsEarly = 0.25f, CutsLate = 0.6f, FeignsEarly = 0.25f, FeignsLate = 0.5f, RoundsEarly = 0.2f, RoundsLate = 0.4f, CutsFrom = 7f;
    // Seconds before he cuts somebody off again, and that he keeps to whom he hunts.
    const float CutsAgain = 25f, Keeps = 2f;
    // More metres for whom he hunted last. Standing still without a reason, in seconds. And nobody this close loses him to a car.
    const float Again = 4f, Idles = 2.5f, TooCloseToLure = 3f;
    const float EyeHigh = 2f, Speaks = 0.12f, Inside = 1.1f, HandOnDoor = 0.45f, HandOnDoorLate = 0.1f, HandOnLastDoor = 1.2f, HidingCosts = 100f, DoorSwings = 0.5f, LookEvery = 0.1f, Around = 0.35f, Hesitates = 0.2f;
    // As long as he hunts nobody he stays this far from the two doors where he may not come in and from whoever hangs, and after he lost somebody at such a door he hears nothing near it for so long.
    public const float KeepsClear = 12f, LeavesDoorFor = 30f;
    // Seconds that a strange corridor shelters somebody; outside it that comes back as fast as it went.
    public const float Shelters = 30f;
    // As much slower for whoever is in a strange room with a task that is not finished.
    const float Working = 1f / 3f;
    // At the start of the night, as long as Quiet lasts: as many doors as this between him and everybody.
    const int DoorsOff = 3;
    const float Reach = 1.05f, AtHand = 1f, HighReach = 1.5f, HighReachLate = 2.4f, IntoHome = 1.5f, LeavesFor = 20f, LeavesForLate = 3f, TrailLasts = 15f;

    public readonly HunterState State;
    // He has somebody. Gives how many seconds he is busy with him.
    public Func<int, float> Took = _ => Lifts;
    float holds;

    readonly IHunterWorld world;
    readonly Random chance;
    readonly HunterTravel travel;
    readonly int home, homePort;

    struct Memory
    {
        // Unseen: neither seen nor heard; Hid: not seen.
        public float Notice, Unseen, Hid;
        public RoomSpot Last;
        public bool IsSeen, SawHide;
        // Seconds that he does not notice him yet.
        public float Start;
        // The way he went, and how many times he was guessed further.
        public Vector3 Way;
        public int Guessed;
    }

    readonly Memory[] known = new Memory[4];
    readonly float[] sheltered = new float[4];
    readonly List<Vector3> way = new List<Vector3>();
    readonly List<HunterPlace> toSearch = new List<HunterPlace>();
    HunterPrey[] prey = new HunterPrey[4];
    RoomSpot goal, planned;
    Vector3 last;
    bool hasGoal, hasWay, looksIn, looksInOnAll;
    // What he remembers of the night: by room when he last was there and when he last saw or heard somebody, by hiding place when he last looked and how often it was used.
    readonly float[] lookedIn, clue;
    readonly Dictionary<int, float> looked = new Dictionary<int, float>();
    readonly Dictionary<int, int> used = new Dictionary<int, int>();
    float clock, cutsFrom, backIn, idle, lured;
    int hunted = -1, searchRoom, roundIn = -1, backTo, hung;
    // On his way to where they have to come past, and the noise he goes to after that.
    bool cuts, hasFeigned, isCalled;
    RoomSpot after, idleAt, lure;
    string heard = "nothing";
    float untilChooses;
    // The corner he walks to, the door after the last one, and the door he comes in by.
    int corner, exit = -1, entry, visits;
    // Metres through a doorway; below 0 when he is in none.
    float across = -1f;
    float atDoor, since, looks, untilLook, untilPlan, untilGlance, untilTrail, pause, calm, leaving, awayFromDoor, still, danger, turnsTo, searched;
    // Called to the front door: in how many seconds he has to be there, where he comes into the hall, and the metres from there.
    float due, run;
    RoomSpot enters;

    // It thunders: he hears nothing, but sees as well as ever.
    public bool IsDeaf;
    // Everybody who plays tonight, tied or not.
    public int Players = 1;
    // How long he stays away from everybody at the start: he goes to no sound, looks for nobody, and leaves when he sees somebody.
    public float Quiet;
    bool IsQuiet => clock < Quiet;
    // How often he could not go where he wanted.
    public int Stuck { get; private set; }
    public bool IsDemon => danger >= 1f;
    Vector3 Heading => Quaternion.Euler(0f, State.At.Turn, 0f) * Vector3.forward;

    // Home is the bedroom, with its door to the hall.
    public HunterRules(IHunterWorld world, HunterState state, int home, int homePort, int seed)
    {
        (this.world, State, this.home, this.homePort, chance) = (world, state, home, homePort, new Random(seed));
        travel = new HunterTravel(chance);
        (lookedIn, clue) = (new float[world.Rooms], new float[world.Rooms]);
        Forget();
    }

    void Forget()
    {
        for (int i = 0; i < world.Rooms; i++) lookedIn[i] = clue[i] = float.NegativeInfinity;
        looked.Clear();
        Array.Clear(sheltered, 0, sheltered.Length);
        travel.Begin();
        hung = 0;
        (clock, cutsFrom, backIn, idle, lured, hunted, roundIn, cuts, isCalled, heard) = (0f, 0f, 0f, 0f, 0f, -1, -1, false, false, "nothing");
    }

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static float Turn(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

    // In the first nights they get to know the castle first.
    public static float QuietOf(int number) => number == 1 ? 120f : number == 2 ? 45f : 0f;

    // From 0 at seven to 1 from eleven on, a step every hour.
    static float Hour(float danger) => Mathf.Min(4, (int)(danger * 5f)) / 4f;
    float Late => Hour(danger);
    float Alert => 1f + 0.04f * (Players - 1);
    float Hears => (IsDemon ? SensesLate : Mathf.Lerp(1f, 1.3f, Late)) * Alert;
    public static float HuntSpeed(float danger) => danger >= 1f ? 6.6f : Mathf.Lerp(3.4f, 4.6f, Hour(danger));
    float Chase => IsDemon ? HuntSpeed(1f) : Mathf.Min(FastestMan, HuntSpeed(danger) * (1f + 0.02f * (Players - 1)));
    public static float FirstLook(float danger) => Mathf.Lerp(LooksFor, LooksForMidnight, danger);

    // ---- From outside

    public void GoAway()
    {
        Enter(HunterMood.Away);
        (State.Scared, State.Dazed, across) = (0f, 0f, -1f);
        for (int i = 0; i < 4; i++) (known[i], State.Hidden[i]) = (default, -1);
        Forget();
        // Tomorrow he still half knows where they like to sit.
        foreach (int code in new List<int>(used.Keys)) used[code] /= 2;
    }

    // The clock runs. He begins in the room furthest on foot from the bedroom, and never in or next to one where somebody is: false when there is none yet.
    // First is where he looks first, and for a while; -1 for nowhere.
    public bool Begin(HunterPrey[] now, int first)
    {
        prey = now;
        var bed = new RoomSpot(home, world.Ground(home).Ports[homePort]);
        float furthest = -1f;
        for (int room = 0; room < world.Rooms; room++)
        {
            if (IsTheirs(room) || room == Hall || world.Ground(room) == null || world.Way(home, room).Count == 0 || IsSomebodyAt(room)) continue;
            for (int i = 0; i < Tries; i++)
            {
                if (!Somewhere(room, out Vector3 at)) continue;
                float far = Length(bed, new RoomSpot(room, at), 0f);
                if (far > furthest) (furthest, State.At) = (far, new RoomSpot(room, at, Between(0f, 360f)));
            }
        }
        if (furthest < 0f) return false;
        (turnsTo, calm, leaving, awayFromDoor) = (State.At.Turn, 0f, 0f, 0f);
        Wander();
        visits = 0;
        if (first < 0 || !Somewhere(first, out Vector3 there)) return true;
        Go(new RoomSpot(first, there));
        (visits, untilTrail) = (LooksAtHis, float.PositiveInfinity);
        return true;
    }

    // In this room, or behind one of its doors.
    bool IsSomebodyAt(int room)
    {
        if (IsSomebodyIn(room)) return true;
        for (int port = 0; port < world.Ground(room).Ports.Length; port++) if (IsSomebodyIn(world.Behind(room, port, out _))) return true;
        return false;
    }

    bool IsSomebodyIn(int room) => Array.Exists(prey, p => p.IsLoose && !p.IsInDuct && p.At.Room == room);

    // One in every place, and nobody he holds.
    public bool Hide(int body, int code)
    {
        if (Array.IndexOf(State.Hidden, code) >= 0 || State.Mood == HunterMood.Drags && State.Prey == body) return false;
        State.Hidden[body] = code;
        known[body].SawHide = State.Mood == HunterMood.Hunts && known[body].IsSeen;
        return true;
    }

    // Only what was used before counts, so it never tells where somebody is now.
    public void ComeOut(int body)
    {
        if (State.Hidden[body] >= 0) Uses(State.Hidden[body], 1);
        State.Hidden[body] = -1;
    }

    void Uses(int code, int times) => used[code] = Mathf.Min(MostUsed + 1, Used(code) + times);
    int Used(int code) => used.TryGetValue(code, out int times) ? times : 0;

    // He lets go and runs.
    public void Scare(float seconds)
    {
        if (State.Mood == HunterMood.Away) return;
        Wander();
        (State.Scared, State.Dazed, leaving, calm) = (seconds, 0f, seconds + 5f, seconds);
        GoFar();
    }

    public void Daze(float seconds)
    {
        if (State.Mood == HunterMood.Away) return;
        if (State.Mood == HunterMood.Drags) Wander();
        State.Dazed = seconds;
    }

    // He knows who did it and where that one is now, and goes there as soon as he can. Not after somebody he cannot have.
    public void Anger(int body)
    {
        HunterPrey who = prey[body];
        if (State.Mood == HunterMood.Away || State.Scared > 0f || !who.IsLoose || who.IsInDuct || who.IsRapt || IsTheirs(who.At.Room)) return;
        (calm, leaving) = (0f, 0f);
        Hunt(body);
        (known[body].Last, known[body].Unseen, known[body].Hid) = (who.At, 0f, 0f);
    }

    // The front door is open.
    public void Call(RoomSpot at, float danger)
    {
        if (State.Mood == HunterMood.Away) return;
        (calm, leaving, lured, this.danger, isCalled) = (0f, 0f, 0f, danger, true);
        if (State.Mood is HunterMood.Hunts or HunterMood.Drags || State.Scared > 0f || State.Dazed > 0f) return;
        Wander();
        if (!IsDemon) Hear(at, 0f);
    }

    // The horn of the car: he comes and looks around there as long as it goes on.
    public bool Lure(RoomSpot at, float seconds)
    {
        if (State.Mood is HunterMood.Away or HunterMood.Drags || State.Scared > 0f || State.Dazed > 0f) return false;
        if (State.Mood == HunterMood.Hunts && Length(State.At, prey[State.Prey].At, 0f) < TooCloseToLure) return false;
        Enter(HunterMood.Listens);
        // A moment in which he turns away, or he would see the same one again at once.
        (lure, lured, calm, leaving) = (at, seconds, 1.5f, 0f);
        for (int i = 0; i < 4; i++) known[i].Notice = 0f;
        Go(at);
        return true;
    }

    public void Noise(RoomSpot at, float reach)
    {
        if (IsDeaf || lured > 0f || State.Mood == HunterMood.Away || calm > 0f || IsTheirs(at.Room) || awayFromDoor > 0f && ToDoor(at) <= KeepsClear) return;
        float length = Length(State.At, at, ShutDoor);
        if (length >= reach * Hears) return;
        Hear(at, length);
        if (State.Mood != HunterMood.Listens || at.Room != Hall || Flat(at.At - DoorTo(home).At).magnitude > OfTheBed) return;
        looksIn = true;
        Go(Before(home));
    }

    // In the hall, before the door of that room.
    RoomSpot Before(int room) => new RoomSpot(Hall, Inner(world.Ground(Hall), PortTo(room)));

    // Alone with whoever lies there he always does.
    bool MayLookIn()
    {
        if (untilChooses <= 0f) (untilChooses, looksInOnAll) = (KeepsTo, chance.NextDouble() < LooksInOnAll);
        return looksInOnAll || !IsSomebodyIn(home);
    }

    // Somebody tied to a bed was loud: a look round the door, and on he goes.
    void LooksIn()
    {
        Enter(HunterMood.Stares);
        turnsTo = Turn(world.Ground(Hall).PortsOut[PortTo(home)]);
    }

    // ---- Every frame

    public void Step(float delta, float danger, HunterPrey[] now)
    {
        (prey, this.danger) = (now, danger);
        if (State.Mood == HunterMood.Away) return;
        for (int i = 0; i < 4; i++) sheltered[i] = Mathf.Clamp(sheltered[i] + (prey[i].IsLoose && IsStrange(prey[i].At.Room) ? prey[i].HasWork ? Working * delta : delta : -delta), 0f, Shelters);
        if (State.Dazed > 0f)
        {
            State.Dazed = Mathf.Max(0f, State.Dazed - delta);
            return;
        }
        since += delta;
        calm -= delta;
        awayFromDoor -= delta;
        due -= delta;
        clock += delta;
        if (lured > 0f && (lured -= delta) <= 0f) Wander();
        untilTrail -= delta;
        untilChooses -= delta;
        if (!IsQuiet) travel.Step(delta);
        if (leaving > 0f && (leaving -= delta) <= 0f) untilTrail = 0f;
        MakesRoom();
        if (State.Scared > 0f)
        {
            State.Scared = Mathf.Max(0f, State.Scared - delta);
            if (Walk(FleeSpeed, delta)) GoFar();
        }
        else
        {
            untilLook -= delta;
            if (untilLook <= 0f)
            {
                untilLook += LookEvery;
                if (calm <= 0f && State.Mood != HunterMood.Drags && !IsCalled) Sense();
            }
            Act(delta);
        }
        float quick = State.Mood == HunterMood.Hunts ? 540f : pause > 0f ? 70f : 300f;
        State.At.Turn = Mathf.MoveTowardsAngle(State.At.Turn, turnsTo, quick * delta);
        Watch(delta);
    }

    // Whatever went wrong: he never stands still without a reason.
    void Watch(float delta)
    {
        bool hasReason = pause > 0f || backIn > 0f || State.IsAtDoor || IsCalled || State.Mood is HunterMood.Stares or HunterMood.Waits or HunterMood.Drags || State.Mood == HunterMood.Hunts && since < looks;
        bool hasMoved = State.At.Room != idleAt.Room || (State.At.At - idleAt.At).sqrMagnitude > 1e-6f;
        (idle, idleAt) = (hasReason || hasMoved ? 0f : idle + delta, State.At);
        if (idle < Idles) return;
        Stuck++;
        idle = 0f;
        // Somebody he sees and cannot reach: he pretends to give up.
        if (State.Mood == HunterMood.Hunts)
        {
            calm = Idles;
            if (MayStay(State.At)) Feigns(State.At.Room);
            else Leaves();
            return;
        }
        Wander();
        GoFar();
    }

    void Act(float delta)
    {
        switch (State.Mood)
        {
            case HunterMood.Stares: Stares(); break;
            case HunterMood.Wanders: Wanders(delta); break;
            case HunterMood.Listens: Listens(delta); break;
            case HunterMood.Hunts: Hunts(delta); break;
            case HunterMood.Searches: Searches(delta); break;
            case HunterMood.Waits: Waits(); break;
            case HunterMood.Drags: Drags(); break;
        }
    }

    void Enter(HunterMood mood, int whom = -1)
    {
        State.Chased = mood is HunterMood.Hunts or HunterMood.Stares ? whom : mood is HunterMood.Searches or HunterMood.Waits ? State.Chased : -1;
        (State.Mood, State.Prey, State.Before, State.IsOpening, State.IsAtDoor, State.IsLooking, since) = (mood, whom, -1, false, false, false, 0f);
        (hasGoal, hasWay, looksIn, atDoor, still, pause) = (false, false, false, 0f, 0f, 0f);
        (cuts, backIn, lured) = (false, 0f, 0f);
    }

    // Only whoever he was not after yet gets the look: that is the moment to go.
    void Hunt(int whom)
    {
        looks = State.Chased == whom ? 0f : IsDemon ? Mathf.Max(LooksForLate, due - run / HuntSpeed(1f)) : FirstLook(danger);
        Enter(HunterMood.Hunts, whom);
        (hunted, hasFeigned, known[whom].Guessed, State.IsLooking) = (whom, false, 0, looks > 0f);
    }

    // ---- Eyes and ears

    // A place in the room behind that door, as if the two rooms were one.
    public static Vector3 Through(NpcGround here, int port, NpcGround there, int behind, Vector3 place)
    {
        Vector3 off = place - there.Ports[behind], outThere = there.PortsOut[behind], outHere = here.PortsOut[port];
        float along = off.x * outThere.x + off.z * outThere.z, aside = off.x * outThere.z - off.z * outThere.x;
        return here.Ports[port] + new Vector3(-outHere.x * along - outHere.z * aside, off.y, -outHere.z * along + outHere.x * aside);
    }

    // Where somebody is as he sees it: only in his own room, or through a door that stands open.
    bool Sight(RoomSpot at, float high, out Vector3 place, out bool isClear)
    {
        Vector3 eye = State.At.At + Vector3.up * EyeHigh, head = Vector3.up * high, chest = head * 0.55f;
        (place, isClear) = (at.At, false);
        if (at.Room == State.At.Room)
        {
            isClear = world.IsClear(at.Room, eye, place + head) || world.IsClear(at.Room, eye, place + chest);
            return true;
        }
        NpcGround here = world.Ground(State.At.Room), there = world.Ground(at.Room);
        for (int port = 0; port < here.Ports.Length; port++)
        {
            if (world.Behind(State.At.Room, port, out int behind) != at.Room || !world.IsDoorOpen(State.At.Room, port)) continue;
            place = Through(here, port, there, behind, at.At);
            isClear = world.IsClear(State.At.Room, eye, place + head) && world.IsClear(at.Room, Through(there, behind, here, port, eye), at.At + head);
            return true;
        }
        return false;
    }

    bool Sees(int body, out float far, out float most)
    {
        HunterPrey one = prey[body];
        (far, most) = (1e9f, 0f);
        if (State.Hidden[body] >= 0 || one.IsInDuct || !Sight(one.At, one.Eye, out Vector3 place, out bool isClear) || !isClear) return false;
        Vector3 to = place - State.At.At;
        far = to.magnitude;
        most = (one.HasLight || world.IsLit(one.At.Room, one.At.At) ? SeesLit : SeesDark) * (IsDemon ? SensesLate : Mathf.Lerp(SeesEarly, 1f, danger * 2f)) * Alert;
        return far < Feels || far < most && Vector3.Angle(Heading, Flat(to)) < (IsDemon ? ConeLate : Mathf.Lerp(Cone, 60f, Late));
    }

    // The way a sound goes: straight in the same room, otherwise from door to door.
    float Length(RoomSpot from, RoomSpot to, float shut)
    {
        if (from.Room == to.Room) return (from.At - to.At).magnitude;
        List<(int room, int port)> doors = world.Way(from.Room, to.Room);
        if (doors.Count == 0) return 1e9f;
        float length = 0f;
        Vector3 at = from.At;
        foreach ((int room, int port) in doors)
        {
            length += (world.Ground(room).Ports[port] - at).magnitude + (world.IsDoorOpen(room, port) ? 0f : shut);
            at = world.Ground(world.Behind(room, port, out int behind)).Ports[behind];
        }
        return length + (to.At - at).magnitude;
    }

    static float Loud(HunterPrey one)
    {
        float steps = one.Speed < 0.3f ? 0f : one.IsLow ? 0f : one.Speed > 3f ? HearsRunning : one.IsLaden ? HearsLaden : HearsWalking;
        return Mathf.Max(steps, Voice(one.Loudness));
    }

    // Loudness: 0.25 is a whisper, 0.5 an ordinary voice.
    public static float Voice(float loudness) => loudness < Speaks ? 0f : loudness < 0.5f ? Mathf.Lerp(HearsWhisper, HearsVoice, (loudness - 0.25f) / 0.25f) : Mathf.Lerp(HearsVoice, HearsShout, (loudness - 0.5f) / 0.5f);

    void Sense()
    {
        int best = -1;
        float nearest = 1e9f, sharper = Hears;
        for (int i = 0; i < 4; i++)
        {
            ref Memory one = ref known[i];
            // Whoever comes down from a hook or up out of the cellar first gets away.
            if (!prey[i].IsLoose || IsTheirs(prey[i].At.Room)) one.Start = prey[i].At.Room == home ? 0f : CalmAfterLetGo;
            else one.Start -= LookEvery;
            if (!prey[i].IsLoose || IsTheirs(prey[i].At.Room) || one.Start > 0f)
            {
                (one.Notice, one.IsSeen) = (0f, false);
                continue;
            }
            one.IsSeen = Sees(i, out float far, out float most);
            (one.Unseen, one.Hid) = one.IsSeen ? (0f, 0f) : (one.Unseen + LookEvery, one.Hid + LookEvery);
            if (one.IsSeen)
            {
                Follow(ref one, prey[i].At);
                one.SawHide = false;
                Notices(prey[i].At.Room);
                travel.Met(i);
                // Nobody is noticed at once: not far away, and even less when low.
                float takes = Mathf.Lerp(0.2f, 1.1f, far / most) * Mathf.Lerp(1.5f, 1f, danger * 2f) * (prey[i].IsLow ? 2f : 1f) / (IsDemon ? 2f : 1f) / Alert;
                one.Notice = Mathf.Min(1f, one.Notice + LookEvery / takes);
                if (one.Notice >= 1f && (!prey[i].IsRapt || State.Mood == HunterMood.Hunts && State.Prey == i))
                {
                    // Of two he takes the other one this time.
                    if (i == hunted && State.Mood != HunterMood.Hunts) far += Again;
                    if (far < nearest) (best, nearest) = (i, far);
                }
                continue;
            }
            one.Notice = Mathf.Max(0f, one.Notice - LookEvery * 0.4f);
            float loud = IsDeaf || prey[i].IsInDuct ? 0f : (State.Hidden[i] < 0 ? Loud(prey[i]) : Voice(prey[i].Loudness)) * sharper;
            if (loud <= 0f) continue;
            float length = Length(State.At, prey[i].At, ShutDoor);
            if (length > loud) continue;
            if (State.Hidden[i] >= 0) HearHidden(i);
            else if (State.Mood == HunterMood.Hunts && State.Prey == i)
            {
                FollowSteps(ref one, prey[i].At.Room);
                one.Unseen = 0f;
                Notices(prey[i].At.Room);
                travel.Met(i);
            }
            else Hear(prey[i].At, length);
        }
        if (best < 0 || State.Mood == HunterMood.Hunts && (best == State.Prey || since < looks + Keeps || !IsBetter(nearest))) return;
        if (!IsQuiet) Hunt(best);
        else if (leaving <= 0f) Leaves();
    }

    // Not back and forth between two who run together.
    bool IsBetter(float near) => known[State.Prey].Unseen > 1f || near + 3f < Length(State.At, prey[State.Prey].At, 0f);

    void Follow(ref Memory one, RoomSpot now)
    {
        if (one.Last.Room == now.Room)
        {
            Vector3 went = Flat(now.At - one.Last.At);
            if (went.magnitude > 0.02f) one.Way = Vector3.Lerp(one.Way, went.normalized, 0.3f);
        }
        else
            for (int port = 0; port < world.Ground(now.Room).Ports.Length; port++)
                if (world.Behind(now.Room, port, out _) == one.Last.Room) one.Way = -world.Ground(now.Room).PortsOut[port];
        (one.Last, one.Guessed) = (now, 0);
    }

    // Steps only tell him through which door somebody went, not where in the room he is.
    void FollowSteps(ref Memory one, int room)
    {
        List<(int room, int port)> doors = world.Way(one.Last.Room, room);
        if (doors.Count == 0) return;
        world.Behind(doors[doors.Count - 1].room, doors[doors.Count - 1].port, out int behind);
        ComesIn(ref one, room, behind);
        one.Guessed = 0;
    }

    void ComesIn(ref Memory one, int room, int port)
    {
        NpcGround there = world.Ground(room);
        one.Last = new RoomSpot(room, there.Stands(there.Ports[port] - there.PortsOut[port] * 3f, Around, out Vector3 inside) ? inside : Inner(there, port));
        one.Way = -there.PortsOut[port];
    }

    void Hear(RoomSpot at, float length)
    {
        bool isFree = State.Mood is HunterMood.Wanders or HunterMood.Searches || State.Mood == HunterMood.Waits && !State.IsOpening || State.Mood == HunterMood.Listens && since >= 1f;
        if (!isFree || IsQuiet || lured > 0f || awayFromDoor > 0f && ToDoor(at) <= KeepsClear || ToHung(at) <= KeepsClear) return;
        float off = Mathf.Min(2.5f, length * 0.15f);
        at.At += new Vector3(Between(-off, off), 0f, Between(-off, off));
        Notices(at.Room);
        heard = $"{length:0} m away in {at.Room}";
        if (cuts)
        {
            after = at;
            return;
        }
        Enter(HunterMood.Listens);
        if (!IsDemon && clock >= cutsFrom && length > CutsFrom && chance.NextDouble() < Mathf.Lerp(CutsEarly, CutsLate, Late) && OnTheirWay(at, out RoomSpot before))
        {
            (cuts, after, cutsFrom) = (true, at, clock + CutsAgain);
            Go(before);
        }
        else Go(at);
    }

    // A room they have to come through on their way home, where he is sooner than they are.
    bool OnTheirWay(RoomSpot from, out RoomSpot before)
    {
        before = default;
        foreach ((int room, int port) in world.Way(from.Room, Hall))
        {
            int next = world.Behind(room, port, out int behind);
            if (next == Hall) return false;
            before = new RoomSpot(next, Inner(world.Ground(next), behind));
            if (MayStay(before) && Length(State.At, before, 0f) < Length(from, before, 0f)) return true;
        }
        return false;
    }

    // Whoever speaks in a cupboard brings him before it.
    void HearHidden(int body)
    {
        HunterPlace place = PlaceOf(State.Hidden[body]);
        if (ToHung(FrontOf(place)) <= KeepsClear || State.Mood == HunterMood.Hunts || State.Mood == HunterMood.Waits || State.Mood == HunterMood.Searches && toSearch.Count > 0 && toSearch[0].Code == place.Code) return;
        if (State.Mood != HunterMood.Searches) toSearch.Clear();
        toSearch.Insert(0, place);
        Enter(HunterMood.Searches);
        searchRoom = HunterPlace.RoomOf(place.Code);
        Notices(searchRoom);
    }

    HunterPlace PlaceOf(int code)
    {
        foreach (HunterPlace place in world.Places(HunterPlace.RoomOf(code))) if (place.Code == code) return place;
        throw new ArgumentException($"There is no hiding place {code}.");
    }

    static RoomSpot FrontOf(HunterPlace place) => new RoomSpot(HunterPlace.RoomOf(place.Code), place.Front);

    // ---- Where he does not stay

    // The bedroom and the witch room: whoever is in there is safe from him. A strange corridor only until somebody stays too long.
    bool IsTheirs(int room) => room == home || room == NightRing.Ritual || IsStrange(room) && room != State.At.Room && !IsOverstayed(room);

    static bool IsStrange(int room) => room >= 0 && NightRooms.All[room].Has(RoomIs.Strange);

    bool IsOverstayed(int room)
    {
        for (int i = 0; i < 4; i++) if (prey[i].IsLoose && prey[i].At.Room == room && sheltered[i] >= Shelters) return true;
        return false;
    }

    int PortTo(int room)
    {
        for (int port = 0; port < world.Ground(Hall).Ports.Length; port++) if (world.Behind(Hall, port, out _) == room) return port;
        throw new InvalidOperationException($"The hall has no door to room {room}.");
    }

    RoomSpot DoorTo(int room) => new RoomSpot(Hall, world.Ground(Hall).Ports[PortTo(room)]);

    // On foot to the nearest of their two doors, and to the nearest who hangs.
    float ToDoor(RoomSpot at) => Mathf.Min(Length(DoorTo(home), at, 0f), Length(DoorTo(NightRing.Ritual), at, 0f));

    float ToHung(RoomSpot at)
    {
        float nearest = 1e9f;
        foreach (HunterPrey one in prey) if (one.IsHung) nearest = Mathf.Min(nearest, Length(one.At, at, 0f));
        return nearest;
    }

    bool MayStay(RoomSpot at) => ToDoor(at) > KeepsClear && ToHung(at) > KeepsClear;

    // Somebody hangs from now on: when that is near he goes.
    void MakesRoom()
    {
        int now = 0;
        for (int i = 0; i < 4; i++) if (prey[i].IsHung) now |= 1 << i;
        bool isNew = (now & ~hung) != 0;
        hung = now;
        if (!isNew || isCalled || lured > 0f) return;
        toSearch.RemoveAll(place => ToHung(FrontOf(place)) <= KeepsClear);
        bool huntsNobody = State.Scared <= 0f && (State.Mood is HunterMood.Wanders or HunterMood.Listens or HunterMood.Searches || State.Mood == HunterMood.Waits && !State.IsOpening);
        if (huntsNobody && (ToHung(State.At) <= KeepsClear || hasGoal && ToHung(goal) <= KeepsClear)) Leaves();
    }

    // ---- What he does

    void Stares()
    {
        for (int i = 0; i < 4; i++)
            if (Reaches(i))
            {
                Grab(i);
                return;
            }
        if (since < StaresFor) return;
        awayFromDoor = LeavesDoorFor;
        Leaves();
    }

    void Wander()
    {
        Enter(HunterMood.Wanders);
        visits = chance.Next(1, 3);
    }

    // Gives them room to breathe.
    void Leaves()
    {
        Wander();
        leaving = IsDemon ? LeavesForLate : Mathf.Lerp(LeavesFor, LeavesFor / 2f, Late);
        GoOut();
    }

    // One room towards their way home, a moment of silence, and back.
    void Feigns(int room)
    {
        List<(int room, int port)> doors = world.Way(room, Hall);
        if (doors.Count == 0)
        {
            Leaves();
            return;
        }
        int next = world.Behind(doors[0].room, doors[0].port, out int behind);
        var outside = new RoomSpot(next, Inner(world.Ground(next), behind));
        Wander();
        if (MayStay(outside)) Go(outside);
        else GoOut();
        (backTo, backIn, hasFeigned) = (room, Between(2f, 5f), true);
    }

    // When time is up he goes for whoever is outside, wherever that is.
    bool HuntsNearest()
    {
        int best = -1;
        float nearest = 1e9f;
        for (int i = 0; i < 4; i++)
        {
            float far = MayHunt(i) ? Length(State.At, prey[i].At, 0f) + (State.Hidden[i] < 0 ? 0f : HidingCosts) : 1e9f;
            if (far < nearest) (best, nearest) = (i, far);
        }
        if (best < 0) return false;
        // Unless the front door burns he only knows the room. Near their own door, where he searches nothing, he knows the place, or the night never ends.
        if (State.Hidden[best] >= 0 || !isCalled && Length(DoorTo(home), prey[best].At, 0f) > KeepsClear)
        {
            SearchIn(prey[best].At.Room, int.MaxValue);
            return true;
        }
        Hunt(best);
        (known[best].Last, known[best].Unseen) = (prey[best].At, 0f);
        return true;
    }

    void Wanders(float delta)
    {
        if (IsDemon && calm <= 0f && leaving <= 0f && HuntsNearest()) return;
        if (pause > 0f)
        {
            pause -= delta;
            Glance(delta);
            return;
        }
        if (backIn > 0f && !hasGoal && across < 0f)
        {
            if ((backIn -= delta) > 0f) Glance(delta);
            else SearchIn(backTo, Finds + 1);
            return;
        }
        // They walk on too: on a long way he looks for the trail again, just inside a door.
        if (!hasGoal || untilTrail <= 0f && backIn <= 0f && !hasWay && across < 0f && goal.Room != State.At.Room)
        {
            Choose();
            if (!hasGoal) return;
        }
        if (!Walk(IsDemon ? WanderSpeedLate : Mathf.Lerp(WanderSpeed, 2.2f, Late), delta)) return;
        if (backIn > 0f) return;
        visits--;
        lookedIn[State.At.Room] = clock;
        // He came no further than here.
        if (!MayStay(State.At))
        {
            pause = Hesitates;
            return;
        }
        if (roundIn != State.At.Room)
        {
            (roundIn, hasFeigned) = (State.At.Room, false);
            if (leaving <= 0f && chance.NextDouble() < Mathf.Lerp(RoundsEarly, RoundsLate, Late))
            {
                SearchIn(State.At.Room, Finds);
                return;
            }
        }
        pause = IsDemon ? Between(0.2f, 0.8f) : Between(1.5f, 5f) * (1f - 0.6f * danger);
    }

    // Slowly from side to side: whoever is behind him has to go on time.
    void Glance(float delta)
    {
        untilGlance -= delta;
        if (untilGlance > 0f) return;
        untilGlance = Between(1f, 2f);
        turnsTo = State.At.Turn + Between(-70f, 70f);
    }

    void Choose()
    {
        if (leaving > 0f)
        {
            GoOut();
            return;
        }
        untilTrail = TrailLasts;
        // In the same room or the next one is near enough, also when he found nobody.
        for (int i = 0; i < 4; i++) if (prey[i].IsLoose && (prey[i].At.Room == State.At.Room || world.Way(State.At.Room, prey[i].At.Room).Count == 1)) travel.Met(i);
        if (!IsQuiet) travel.Choose(body => prey[body].IsLoose, AnyRoom);
        if ((visits > 0 || travel.Stays(State.At.Room)) && State.At.Room != Hall && Somewhere(State.At.Room, out Vector3 here) && MayStay(new RoomSpot(State.At.Room, here)))
        {
            Go(new RoomSpot(State.At.Room, here));
            return;
        }
        int trail = IsQuiet ? -1 : OnTrail();
        float best = float.NegativeInfinity;
        var to = default(RoomSpot);
        for (int room = 0; room < world.Rooms; room++)
        {
            if (room == State.At.Room || room == Hall || !IsHis(room) || !Somewhere(room, out Vector3 at)) continue;
            var spot = new RoomSpot(room, at);
            if (!MayStay(spot)) continue;
            float worth = Mathf.Min(1f, (clock - lookedIn[room]) / Forgets) + (room == trail ? travel.Whom < 0 || travel.IsLong ? Straight : 1.3f : 0f) + (IsQuiet ? Straight * Mathf.Min(DoorsOff, DoorsFrom(room)) : Clue(room)) + Between(0f, 0.5f) - Length(State.At, spot, 0f) / 80f;
            if (worth > best) (best, to) = (worth, spot);
        }
        if (float.IsNegativeInfinity(best))
        {
            GoFar();
            return;
        }
        visits = chance.Next(1, 3);
        Go(to);
    }

    // How much he saw or heard there or next door since he last looked.
    float Clue(int room)
    {
        float most = Fresh(room);
        for (int port = 0; port < world.Ground(room).Ports.Length; port++)
        {
            int behind = world.Behind(room, port, out _);
            if (IsHis(behind)) most = Mathf.Max(most, Fresh(behind) * 0.6f);
        }
        return most * 1.5f;
    }

    void Notices(int room)
    {
        clue[room] = clock;
    }

    float Fresh(int room) => clue[room] > lookedIn[room] ? Mathf.Max(0f, 1f - (clock - clue[room]) / ClueLasts) : 0f;

    bool IsHis(int room) => room >= 0 && !IsTheirs(room) && world.Ground(room) != null && (room == State.At.Room || world.Way(State.At.Room, room).Count > 0);

    // Of somebody he only knows the part of the castle: his room, or one that is one or two doors away. Whoever is safe has nobody at his door.
    int OnTrail()
    {
        int whom = travel.Whom;
        if (whom < 0) return travel.Room;
        int room = prey[whom].At.Room;
        for (int doors = IsTheirs(room) ? 2 : IsStrange(room) ? 0 : travel.IsLong ? 1 : chance.NextDouble() < Mathf.Lerp(FindsEarly, FindsLate, danger) ? 0 : chance.Next(1, 3); doors > 0; doors--)
        {
            int next = world.Behind(room, chance.Next(world.Ground(room).Ports.Length), out _);
            if (!IsHis(next)) return -1;
            room = next;
        }
        // The hall is everybody's way: he goes through it and does not stay.
        return room == Hall ? -1 : room;
    }

    // -1 when he can go nowhere.
    int AnyRoom()
    {
        int[] rooms = Enumerable.Range(0, world.Rooms).Where(room => room != Hall && IsHis(room)).ToArray();
        if (rooms.Length == 0) return -1;
        return rooms.OrderBy(_ => chance.Next()).Take(FarOf).OrderByDescending(DoorsFrom).First();
    }

    // To the nearest of them.
    int DoorsFrom(int room) => Enumerable.Range(0, 4).Where(body => prey[body].IsLoose).Select(body => world.Way(room, prey[body].At.Room).Count).DefaultIfEmpty(0).Min();

    // Nobody who is safe, who just came loose or up, or who helps somebody down. Only when the front door burns that last one too.
    bool MayHunt(int body) => prey[body].IsLoose && !prey[body].IsInDuct && !prey[body].IsRapt && !IsTheirs(prey[body].At.Room) && known[body].Start <= 0f && (isCalled || ToHung(prey[body].At) > KeepsClear);

    // To the nearest room, and rather not where he just was.
    void GoOut()
    {
        float nearest = 1e9f;
        var to = default(RoomSpot);
        for (int room = 0; room < world.Rooms; room++)
        {
            if (room == State.At.Room || room == Hall || !IsHis(room) || !Somewhere(room, out Vector3 at)) continue;
            var spot = new RoomSpot(room, at);
            float far = Length(State.At, spot, 0f) + (clock - lookedIn[room] < StaysChecked ? 15f : 0f);
            if (far < nearest && MayStay(spot)) (nearest, to) = (far, spot);
        }
        if (nearest < 1e9f) Go(to);
        else GoFar();
    }

    // Far away from here. When he may stay nowhere, to where he is least in the way.
    void GoFar()
    {
        float best = float.NegativeInfinity;
        var to = default(RoomSpot);
        for (int i = 0; i < 12; i++)
        {
            int room = chance.Next(world.Rooms);
            if (!IsHis(room) || room == Hall || !Somewhere(room, out Vector3 at)) continue;
            var spot = new RoomSpot(room, at);
            float clear = Mathf.Min(ToDoor(spot), ToHung(spot)), far = clear > KeepsClear ? Mathf.Min(60f, Length(State.At, spot, 0f)) : clear - KeepsClear;
            if (far > best) (best, to) = (far, spot);
        }
        if (best > float.NegativeInfinity) Go(to);
        else pause = 0.5f;
    }

    // In the hall never close to the doors they have to go through.
    bool Somewhere(int room, out Vector3 at)
    {
        NpcGround ground = world.Ground(room);
        world.Size(room, out Vector3 low, out Vector3 high);
        for (int i = 0; i < 120; i++)
        {
            at = new Vector3(Between(low.x, high.x), Between(low.y, high.y), Between(low.z, high.z));
            if (!ground.Stands(at, Around, out Vector3 floor)) continue;
            at = floor;
            if (room != Hall || MayStay(new RoomSpot(room, at))) return true;
        }
        at = default;
        return false;
    }

    bool IsCalled => due > 0f && lured <= 0f && State.Mood == HunterMood.Listens;

    static float Far(NpcGround ground, Vector3 from, Vector3 to)
    {
        var corners = new List<Vector3>();
        ground.Route(from, to, corners);
        float length = 0f;
        foreach (Vector3 next in corners) (length, from) = (length + (next - from).magnitude, next);
        return length;
    }

    // Where nobody can see him he makes up for the way. Through the hall he runs, and everybody sees him come.
    float Rush(float speed)
    {
        if (due <= 0f || State.At.Room == Hall || IsInView()) return speed;
        float left = due - run / HuntSpeed(1f);
        return left <= 0f ? Unseen : Mathf.Clamp(Length(State.At, enters, DoorCosts) / left, speed, Unseen);
    }

    bool IsInView()
    {
        if (IsSomebodyIn(State.At.Room)) return true;
        for (int port = 0; port < world.Ground(State.At.Room).Ports.Length; port++) if (world.IsDoorOpen(State.At.Room, port) && IsSomebodyIn(world.Behind(State.At.Room, port, out _))) return true;
        return false;
    }

    // Whoever is near enough stands and looks, until it is time to run.
    void Comes(float delta)
    {
        float runs = HuntSpeed(1f);
        bool isInHall = State.At.Room == Hall;
        if (across < 0f && run + (isInHall ? 0f : Length(State.At, enters, DoorCosts)) < runs * due)
        {
            if (isInHall) turnsTo = Turn(goal.At - State.At.At);
            return;
        }
        if (isInHall) run -= runs * delta;
        Walk(Rush(runs), delta);
    }

    void Listens(float delta)
    {
        if (IsCalled)
        {
            Comes(delta);
            return;
        }
        if (pause > 0f)
        {
            pause -= delta;
            Glance(delta);
            if (pause > 0f) return;
            if (lured > 0f) Go(NearTo(lure));
            else if (cuts)
            {
                cuts = false;
                Go(after);
            }
            else SearchIn(State.At.Room, Finds + 1);
            return;
        }
        if (!Walk(IsDemon ? HuntSpeed(1f) * 0.8f : Mathf.Lerp(LookSpeed, LookSpeedLate, danger), delta)) return;
        lookedIn[State.At.Room] = clock;
        if (looksIn && IsCloseTo(Before(home)) && MayLookIn()) LooksIn();
        else pause = cuts ? Between(3f, 6f) : Between(1.5f, 3f);
    }

    RoomSpot NearTo(RoomSpot place)
    {
        Vector3 aside = Quaternion.Euler(0f, Between(0f, 360f), 0f) * Vector3.forward * Between(1f, 3f);
        return world.Ground(place.Room).Stands(place.At + aside, Around, out Vector3 floor) ? new RoomSpot(place.Room, floor) : place;
    }

    void Hunts(float delta)
    {
        int whom = State.Prey, hidden = State.Hidden[whom];
        ref Memory one = ref known[whom];
        if (!prey[whom].IsLoose)
        {
            Wander();
            return;
        }
        State.IsLooking = since < looks;
        if (State.IsLooking)
        {
            if (hidden < 0 && Sight(prey[whom].At, 1f, out Vector3 there, out _)) turnsTo = Turn(there - State.At.At);
            return;
        }
        if (IsTheirs(prey[whom].At.Room))
        {
            WaitsOutside(whom, delta);
            return;
        }
        if (hidden >= 0 && one.SawHide)
        {
            HunterPlace place = PlaceOf(hidden);
            Go(FrontOf(place));
            if (!Walk(Chase, delta)) return;
            if (IsBefore(place)) Open(place, 0f);
            else Search();
            return;
        }
        if (hidden < 0)
        {
            // For a moment he still hears where somebody went who just turned a corner. Only when the front door burns he always does.
            if (!prey[whom].IsInDuct && (IsDemon && isCalled || one.Hid < Follows)) Follow(ref one, prey[whom].At);
            if (HasHold(whom))
            {
                Grab(whom);
                return;
            }
        }
        Go(one.Last);
        if (!Walk(Rush(Chase), delta) || one.IsSeen) return;
        lookedIn[State.At.Room] = clock;
        if (one.Guessed >= Guesses || !Guess(ref one)) Search();
    }

    // Where somebody must have gone who is not where he was: the door he ran to, or on in the same direction.
    bool Guess(ref Memory one)
    {
        if (one.Way.sqrMagnitude < 0.01f || State.At.Room != one.Last.Room) return false;
        one.Guessed++;
        NpcGround ground = world.Ground(one.Last.Room);
        int door = -1;
        float best = 90f;
        for (int port = 0; port < ground.Ports.Length; port++)
        {
            if (!IsHis(world.Behind(one.Last.Room, port, out _))) continue;
            Vector3 to = Flat(ground.Ports[port] - one.Last.At);
            float off = Vector3.Angle(one.Way, to.magnitude < 1.6f ? ground.PortsOut[port] : to), worth = off + to.magnitude * 4f;
            if (off < 50f && worth < best) (best, door) = (worth, port);
        }
        if (door >= 0)
        {
            int next = world.Behind(one.Last.Room, door, out int behind);
            ComesIn(ref one, next, behind);
            return true;
        }
        for (float far = 6f; far >= 2f; far--)
        {
            if (!ground.Stands(one.Last.At + one.Way.normalized * far, Around, out Vector3 floor) || !ground.Sees(one.Last.At, floor)) continue;
            one.Last.At = floor;
            return true;
        }
        return false;
    }

    bool HasHold(int whom)
    {
        if (prey[whom].IsInDuct) return false;
        if (!Sight(prey[whom].At, prey[whom].Eye, out Vector3 place, out bool isClear) || !isClear) return false;
        Vector3 to = place - State.At.At;
        // Whoever climbs on something is not out of reach.
        bool isLevel = Mathf.Abs(to.y) < 0.4f;
        return Flat(to).magnitude < (isLevel ? Reach : Reach + 0.4f) && Mathf.Abs(to.y) < (IsDemon ? HighReachLate : HighReach);
    }

    // He stops in the hall before their door and then leaves the way free.
    void WaitsOutside(int whom, float delta)
    {
        int room = prey[whom].At.Room;
        // A strange corridor hangs anywhere: before that one he does not wait.
        if (IsStrange(room) || Length(State.At, DoorTo(room), 0f) > 20f)
        {
            Leaves();
            return;
        }
        Go(Before(room));
        if (!Walk(Chase, delta)) return;
        if (!IsCloseTo(Before(room)))
        {
            Leaves();
            return;
        }
        Enter(HunterMood.Stares, whom);
        turnsTo = Turn(world.Ground(Hall).PortsOut[PortTo(room)]);
    }

    // When time is up his arm comes in, as long as they leave the door open.
    bool Reaches(int body) => IsDemon && !prey[body].IsRapt && IsCloseTo(Before(home)) && prey[body].IsLoose && prey[body].At.Room == home && world.IsDoorOpen(home, homePort) && Flat(prey[body].At.At - world.Ground(home).Ports[homePort]).magnitude < IntoHome;

    // So many hiding places he looks at in one go.
    int Finds => 1 + Mathf.RoundToInt(Late * 2f) + chance.Next(2);

    // He lost somebody. At one of their doors or near whoever hangs he goes at once.
    void Search()
    {
        if (isCalled || MayStay(State.At))
        {
            SearchIn(State.At.Room, IsDemon ? Finds + 1 : 1 + chance.Next(2));
            return;
        }
        if (ToDoor(State.At) <= KeepsClear) awayFromDoor = LeavesDoorFor;
        Leaves();
    }

    // The nearest first, but sooner where somebody sat before, and later where he just looked.
    void SearchIn(int room, int count)
    {
        Enter(HunterMood.Searches);
        toSearch.Clear();
        (searchRoom, lookedIn[room]) = (room, clock);
        Vector3 from = State.At.At;
        foreach ((int one, int port) in world.Way(State.At.Room, room)) from = world.Ground(world.Behind(one, port, out int behind)).Ports[behind];
        var left = new List<(float worth, HunterPlace place)>();
        foreach (HunterPlace place in world.Places(room))
        {
            RoomSpot front = FrontOf(place);
            if (!isCalled && (ToHung(front) <= KeepsClear || !IsDemon && ToDoor(front) <= KeepsClear)) continue;
            float wait = looked.TryGetValue(place.Code, out float when) && clock - when < StaysChecked ? 12f : 0f;
            left.Add(((place.Front - from).magnitude + Between(0f, 4f) + wait - UsedNearer * Mathf.Min(MostUsed, Used(place.Code)), place));
        }
        left.Sort((a, b) => a.worth.CompareTo(b.worth));
        for (int i = 0; i < left.Count && i < count; i++) toSearch.Add(left[i].place);
        if (toSearch.Count == 0) GoAbout(room);
    }

    void GoAbout(int room)
    {
        if (Somewhere(room, out Vector3 at) && (isCalled || ToHung(new RoomSpot(room, at)) > KeepsClear)) Go(new RoomSpot(room, at));
    }

    // Nobody here. After a hunt he goes, or does as if.
    void Finishes()
    {
        bool wasHunt = State.Chased >= 0;
        if (!IsDemon && !hasFeigned && MayStay(State.At) && chance.NextDouble() < Mathf.Lerp(FeignsEarly, FeignsLate, Late) * (wasHunt ? 1f : 0.5f)) Feigns(State.At.Room);
        else if (wasHunt || IsDemon) Leaves();
        else Wander();
    }

    void Searches(float delta)
    {
        bool isThere = State.At.Room == searchRoom;
        // The way there does not count.
        if (!isThere && (hasGoal && goal.Room != State.At.Room || across >= 0f)) since = 0f;
        bool hasNothing = toSearch.Count == 0 && !hasGoal && (IsDemon || !MayStay(State.At));
        if (across < 0f && (hasNothing || !IsDemon && since > Mathf.Lerp(SearchFor, SearchForLate, Late)))
        {
            Finishes();
            return;
        }
        if (pause > 0f)
        {
            pause -= delta;
            Glance(delta);
            return;
        }
        if (!hasGoal)
        {
            if (toSearch.Count > 0) Go(FrontOf(toSearch[0]));
            else GoAbout(State.At.Room);
        }
        if (!Walk(IsDemon && !isThere ? HuntSpeed(1f) * 0.8f : Mathf.Lerp(LookSpeed, LookSpeedLate, danger), delta)) return;
        if (toSearch.Count == 0)
        {
            pause = Between(0.6f, 1.2f);
            return;
        }
        HunterPlace place = toSearch[0];
        toSearch.RemoveAt(0);
        if (IsBefore(place)) WaitBefore(place, false, since);
    }

    void WaitBefore(HunterPlace place, bool isOpening, float searchedSoFar)
    {
        Enter(HunterMood.Waits);
        looked[place.Code] = clock;
        (State.Before, State.IsOpening, searched, turnsTo) = (place.Code, isOpening, searchedSoFar, Turn(place.Middle - State.At.At));
    }

    void Open(HunterPlace place, float searchedSoFar) => WaitBefore(place, true, searchedSoFar);

    // Three seconds of breath, and mostly he goes on.
    void Waits()
    {
        int inside = Array.IndexOf(State.Hidden, State.Before);
        if (State.IsOpening)
        {
            if (since < OpensFor) return;
            if (inside >= 0 && !prey[inside].IsRapt)
            {
                Uses(State.Before, 2);
                Grab(inside);
            }
            else GoOn();
            return;
        }
        HunterPlace place = PlaceOf(State.Before);
        bool isHeard = !IsDeaf && inside >= 0 && prey[inside].Loudness >= Speaks && since > 0.4f;
        float breathes = Mathf.Lerp(BreathesFor, BreathesForLate, Late);
        if (isHeard || since >= breathes && chance.NextDouble() < Opens(place)) Open(place, searched + since);
        else if (since >= breathes) GoOn();
    }

    // How often he opens the place he stands before. Whoever always takes the same one is found.
    float Opens(HunterPlace place) => IsDemon ? 1f : (1f + 0.25f * Late) / place.OneIn + UsedOpens * Mathf.Min(MostUsed, Used(place.Code));

    void GoOn()
    {
        float before = searched + since;
        Enter(HunterMood.Searches);
        since = before;
    }

    // ---- Taking somebody

    void Grab(int body)
    {
        Enter(HunterMood.Drags, body);
        (State.Hidden[body], known[body]) = (-1, default);
        holds = Took(body);
    }

    // He stands with him before his face as long as the scare lasts. Then the minion has him, or he is dead, and he hunts on.
    void Drags()
    {
        if (since >= holds || !prey[State.Prey].IsLoose) Wander();
    }

    // Whoever came loose, from him or from the minion, first gets away.
    public void LetGo()
    {
        if (State.Mood == HunterMood.Drags) Wander();
        calm = Mathf.Max(calm, CalmAfterLetGo);
    }

    // ---- To look into his head

    // Where he goes now, and where he thinks somebody is.
    public bool Aims(out RoomSpot at)
    {
        at = goal;
        return hasGoal;
    }

    public bool Knows(int body, out RoomSpot at, out bool isSeen)
    {
        (at, isSeen) = (known[body].Last, known[body].IsSeen);
        return known[body].Notice > 0f || State.Mood == HunterMood.Hunts && State.Prey == body;
    }

    public string Mind()
    {
        string sees = "";
        for (int i = 0; i < 4; i++) if (known[i].IsSeen || known[i].Notice > 0f) sees += $" {i} ({known[i].Notice * 100f:0}%{(known[i].IsSeen ? "" : ", lost")})";
        string plan = State.Scared > 0f ? "flees" : State.Dazed > 0f ? "lies" : lured > 0f ? $"looks at the car, {lured:0} s" : cuts ? $"cuts off the way home, then to {after.Room}" : backIn > 0f ? $"pretends to go, back to {backTo}" : State.Mood switch
        {
            HunterMood.Hunts => since < looks ? $"looks at {State.Prey}" : known[State.Prey].Guessed > 0 ? $"guesses where {State.Prey} went" : $"after {State.Prey}",
            HunterMood.Searches => $"searches {searchRoom}, {toSearch.Count} places left",
            HunterMood.Waits => State.IsOpening ? "opens it" : "listens at a hiding place",
            HunterMood.Listens => "goes to a noise",
            HunterMood.Wanders => leaving > 0f ? "gives them room" : travel.Whom < 0 ? $"goes to {travel.Room}" : $"follows the part where {travel.Whom} is",
            _ => State.Mood.ToString(),
        };
        return $"sees{(sees == "" ? " nobody" : sees)}\nheard {heard}\n{plan}{(hasGoal ? $", to {goal.Room}" : "")}";
    }

    // ---- Walking

    static Vector3 Inner(NpcGround ground, int port) => ground.Ports[port] - ground.PortsOut[port] * Inside;

    void Go(RoomSpot to) => (goal, hasGoal) = (to, true);

    // Whoever does something with a place or a body asks this: Walk also ends when he cannot get there.
    bool IsCloseTo(RoomSpot place) => State.At.Room == place.Room && Flat(State.At.At - place.At).magnitude < AtHand && Mathf.Abs(State.At.At.y - place.At.y) < 1f;
    bool IsBefore(HunterPlace place) => IsCloseTo(FrontOf(place));

    // True when he is there, or cannot get there.
    bool Walk(float speed, float delta)
    {
        if (across >= 0f)
        {
            Cross(speed * delta);
            return false;
        }
        if (!hasGoal) return true;
        untilPlan -= delta;
        bool isElsewhere = planned.Room != goal.Room || (planned.At - goal.At).sqrMagnitude > 0.04f;
        if (!hasWay || isElsewhere && untilPlan <= 0f)
        {
            untilPlan = 0.2f;
            if (!Plan()) return GiveUp();
            isElsewhere = false;
        }
        Follow(speed * delta);
        still = (State.At.At - last).magnitude < speed * delta * 0.2f ? still + delta : 0f;
        last = State.At.At;
        if (corner < way.Count)
        {
            (atDoor, State.IsAtDoor) = (0f, false);
            return still > 2f && GiveUp();
        }
        if (exit >= 0) return AtDoor(delta);
        if (isElsewhere) return false;
        (hasGoal, hasWay) = (false, false);
        return true;
    }

    bool GiveUp()
    {
        Stuck++;
        (hasGoal, hasWay, atDoor, still) = (false, false, 0f, 0f);
        return true;
    }

    void Follow(float left)
    {
        NpcGround ground = world.Ground(State.At.Room);
        while (corner < way.Count && left > 0f)
        {
            Vector3 to = Flat(way[corner] - State.At.At);
            float far = to.magnitude;
            if (far > 0.02f) turnsTo = Turn(to);
            // Not before he looks that way, otherwise he slides.
            if (far > 0.3f && Mathf.Abs(Mathf.DeltaAngle(State.At.Turn, turnsTo)) > 100f) return;
            if (far > left)
            {
                // A line over a landing and then a stair is not the floor.
                Vector3 next = State.At.At + to / far * left;
                State.At.At = ground.Stands(next, 0f, out Vector3 floor) ? floor : next;
                return;
            }
            left -= far;
            State.At.At = way[corner++];
        }
    }

    bool Plan()
    {
        (planned, corner, exit) = (goal, 0, -1);
        way.Clear();
        NpcGround ground = world.Ground(State.At.Room);
        Vector3 to = goal.At;
        if (goal.Room != State.At.Room)
        {
            List<(int room, int port)> doors = world.Way(State.At.Room, goal.Room);
            if (doors.Count == 0) return false;
            exit = doors[0].port;
            to = Inner(ground, exit);
        }
        else if (!Beside(ground, ref to)) return false;
        return hasWay = ground.Route(State.At.At, to, way);
    }

    // Somebody on a table or a ladder: as close as he gets.
    static bool Beside(NpcGround ground, ref Vector3 to)
    {
        Vector3 wanted = to;
        if (ground.Stands(wanted, 0.3f, out to)) return true;
        for (float far = 0.25f; far < 2.6f; far += 0.25f)
            for (int i = 0; i < 12; i++)
                for (float down = 0f; down < 3.5f; down += 0.75f)
                    if (ground.Stands(wanted + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * far + Vector3.down * down, 0.3f, out to)) return true;
        return false;
    }

    // Only the door he stands at leads there.
    bool IsDeadEnd(int room)
    {
        int doors = 0;
        for (int port = 0; port < world.Ground(room).Ports.Length; port++) if (IsHis(world.Behind(room, port, out _))) doors++;
        return doors == 1;
    }

    // The hand on it first, then it swings, and then he comes. Whoever sits in a dead end hears him longer at the door.
    bool AtDoor(float delta)
    {
        turnsTo = Turn(world.Ground(State.At.Room).PortsOut[exit]);
        bool isOpen = world.IsDoorOpen(State.At.Room, exit);
        float hand = IsDemon || IsCalled ? HandOnDoorLate : State.Chased < 0 && IsDeadEnd(world.Behind(State.At.Room, exit, out _)) ? HandOnLastDoor : HandOnDoor;
        if (isOpen && (atDoor == 0f || atDoor > hand + DoorSwings))
        {
            (across, atDoor, State.IsAtDoor) = (0f, 0f, false);
            return false;
        }
        if (atDoor < hand && atDoor + delta >= hand) world.Open(State.At.Room, exit);
        atDoor += delta;
        State.IsAtDoor = !isOpen;
        // Shut in his face: once more.
        if (!isOpen && atDoor > hand + DoorSwings) atDoor = 0f;
        return false;
    }

    // Straight through the hole. Halfway he is in the other room.
    void Cross(float step)
    {
        across += step;
        NpcGround ground = world.Ground(State.At.Room);
        if (exit >= 0)
        {
            Vector3 outwards = ground.PortsOut[exit];
            turnsTo = Turn(outwards);
            State.At.At = ground.Ports[exit] - outwards * (Inside - across);
            if (across < Inside) return;
            float off = State.At.Turn - turnsTo;
            (State.At.Room, exit) = (world.Behind(State.At.Room, exit, out entry), -1);
            ground = world.Ground(State.At.Room);
            turnsTo = Turn(-ground.PortsOut[entry]);
            State.At.Turn = turnsTo + off;
        }
        State.At.At = ground.Ports[entry] - ground.PortsOut[entry] * Mathf.Min(across - Inside, Inside);
        if (across < Inside * 2f) return;
        ground.Stands(State.At.At, 0.1f, out State.At.At);
        (across, hasWay, last) = (-1f, false, State.At.At);
    }
}
