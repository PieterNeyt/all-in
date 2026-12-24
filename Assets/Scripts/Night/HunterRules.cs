using System;
using System.Collections.Generic;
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
    // Seconds left that he runs from a horn or lies from a broom.
    public float Scared, Dazed;
    // By body: the number of the hiding place it is in, or -1. See HunterPlace.Code.
    public int[] Hidden = { -1, -1, -1, -1 };
    // The hiding place he stands before, and whether he has it open.
    public int Before = -1;
    public bool IsOpening;
}

// Somebody who plays, at this moment.
public struct HunterPrey
{
    // Plays, and does not lie tied to a bed.
    public bool IsLoose;
    public RoomSpot At;
    // How high the eyes are above the feet, metres per second, and the voice from 0 to 1.
    public float Eye, Speed, Loudness;
    public bool IsLow, HasLight, IsLaden;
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
    public const float WanderSpeed = 1.6f, WanderSpeedLate = 2.6f, LookSpeed = 2.2f, LookSpeedLate = 3f, FleeSpeed = 4.6f, LastMinute = 0.8f;
    public const float SeesLit = 12f, SeesDark = 7f, Cone = 50f, ConeLate = 70f, SeesEarly = 0.5f, SensesLate = 1.5f, Feels = 1.5f;
    public const float HearsRunning = 10f, HearsWalking = 4f, HearsLow = 1f, HearsLaden = 5f, HearsWhisper = 2f, HearsVoice = 6f, HearsShout = 12f, ShutDoor = 5f;
    public const float NoHunt = 45f, NearestStart = 10f, SearchFor = 9f, BreathesFor = 3f, OpensFor = 0.7f, DragsFor = 8f, DragsForLate = 4f, StaresFor = 3f;
    const int Hall = 0, LooksAtHis = 6;
    const float EyeHigh = 2f, Speaks = 0.12f, Inside = 1.1f, HandOnDoor = 0.45f, HandOnDoorLate = 0.1f, HidingCosts = 100f, DoorSwings = 0.5f, LookEvery = 0.1f, Around = 0.35f, HomeClear = 8f;
    const float Reach = 1.05f, AtHand = 1f, HighReach = 1.5f, HighReachLate = 2.4f, IntoHome = 1.5f, Lifts = 2f, CalmAfterCatch = 20f, LeavesFor = 22f, LeavesForLate = 6f;

    public readonly HunterState State;
    // He has somebody and begins to walk; and nobody came to help.
    public Action<int> Grabbed = _ => { }, Took = _ => { };

    readonly IHunterWorld world;
    readonly Random chance;
    readonly int home, homePort;

    struct Memory
    {
        // Unseen: neither seen nor heard; Hid: not seen.
        public float Notice, Unseen, Hid;
        public RoomSpot Last;
        public bool IsSeen, SawHide;
    }

    readonly Memory[] known = new Memory[4];
    readonly List<Vector3> way = new List<Vector3>();
    readonly List<HunterPlace> toSearch = new List<HunterPlace>();
    HunterPrey[] prey = new HunterPrey[4];
    RoomSpot goal, planned;
    Vector3 last;
    bool hasGoal, hasWay;
    // The corner he walks to, the door after the last one, and the door he comes in by.
    int corner, exit = -1, entry, visits;
    // Metres through a doorway; below 0 when he is in none.
    float across = -1f;
    float atDoor, since, untilLook, untilPlan, untilGlance, pause, calm, leaving, still, danger, dragSpeed, turnsTo, searched;

    // It thunders: he hears nothing, but sees as well as ever.
    public bool IsDeaf;
    // How often he could not go where he wanted.
    public int Stuck { get; private set; }
    public bool IsDemon => danger >= 1f;
    // The first night, until he has met somebody: once he steps into the hall far from whoever is there, looks, and goes back.
    public bool MayShow;
    const float ShowsFrom = 11f, ShowsFor = 14f;
    int shownTo = -1;
    Vector3 Heading => Quaternion.Euler(0f, State.At.Turn, 0f) * Vector3.forward;

    // Home is the bedroom, with its door to the hall.
    public HunterRules(IHunterWorld world, HunterState state, int home, int homePort, int seed) => (this.world, State, this.home, this.homePort, chance) = (world, state, home, homePort, new Random(seed));

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static float Turn(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

    public static float HuntSpeed(float danger) => danger >= 1f ? 6.6f : danger >= LastMinute ? 4.3f : danger >= 0.5f ? Mathf.Lerp(3.8f, 4.3f, (danger - 0.5f) / (LastMinute - 0.5f)) : Mathf.Lerp(3f, 3.8f, danger / 0.5f);

    // ---- From outside

    public void GoAway()
    {
        Enter(HunterMood.Away);
        (State.Scared, State.Dazed, across) = (0f, 0f, -1f);
        for (int i = 0; i < 4; i++) (known[i], State.Hidden[i]) = (default, -1);
    }

    // The clock runs. He begins where nobody is.
    public void Begin(HunterPrey[] now)
    {
        prey = now;
        (calm, leaving) = (NoHunt, NoHunt);
        float best = -1f;
        for (int i = 0; i < 60; i++)
        {
            int room = chance.Next(world.Rooms);
            if (room == home || room == Hall || world.Ground(room) == null || world.Way(home, room).Count == 0 || !Somewhere(room, out Vector3 at)) continue;
            float nearest = Nearest(new RoomSpot(room, at));
            if (nearest > best) (best, State.At) = (nearest, new RoomSpot(room, at, Between(0f, 360f)));
        }
        if (best < 0f) throw new InvalidOperationException("There is no place where he can begin.");
        turnsTo = State.At.Turn;
        Wander();
    }

    // Not where nobody is, but in this room, and there he looks around for a while.
    public void BeginIn(int room, HunterPrey[] now)
    {
        prey = now;
        (calm, leaving) = (NoHunt, 0f);
        if (!Somewhere(room, out Vector3 at)) throw new InvalidOperationException($"There is no place in room {room} where he can begin.");
        State.At = new RoomSpot(room, at, Between(0f, 360f));
        turnsTo = State.At.Turn;
        Wander();
        visits = LooksAtHis;
    }

    float Nearest(RoomSpot from)
    {
        float nearest = 1e9f;
        foreach (HunterPrey one in prey) if (one.IsLoose) nearest = Mathf.Min(nearest, Length(from, one.At, 0f));
        return nearest;
    }

    // One in every place, and nobody he holds.
    public bool Hide(int body, int code)
    {
        if (Array.IndexOf(State.Hidden, code) >= 0 || State.Mood == HunterMood.Drags && State.Prey == body) return false;
        State.Hidden[body] = code;
        known[body].SawHide = State.Mood == HunterMood.Hunts && known[body].Hid < 0.5f;
        return true;
    }

    public void ComeOut(int body) => State.Hidden[body] = -1;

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

    // The front door: no rest any more. When time is up he comes into the hall by the door he would take, unless somebody has him in sight.
    public void Call(RoomSpot at, float danger)
    {
        if (State.Mood == HunterMood.Away) return;
        (calm, leaving, this.danger) = (0f, 0f, danger);
        if (State.Mood is HunterMood.Hunts or HunterMood.Drags || State.Scared > 0f || State.Dazed > 0f) return;
        Wander();
        List<(int room, int port)> doors = world.Way(State.At.Room, Hall);
        if (IsDemon && doors.Count > 0 && !Array.Exists(prey, p => p.IsLoose && p.At.Room == State.At.Room))
        {
            world.Behind(doors[doors.Count - 1].room, doors[doors.Count - 1].port, out int port);
            NpcGround hall = world.Ground(Hall);
            world.Open(Hall, port);
            (turnsTo, across) = (Turn(-hall.PortsOut[port]), -1f);
            State.At = new RoomSpot(Hall, Inner(hall, port), turnsTo);
        }
        if (!IsDemon) Hear(at, 0f);
    }

    public void Noise(RoomSpot at, float reach)
    {
        if (IsDeaf || State.Mood == HunterMood.Away || calm > 0f || at.Room == home) return;
        float length = Length(State.At, at, ShutDoor);
        if (length < reach * (IsDemon ? SensesLate : 1f)) Hear(at, length);
    }

    // ---- Every frame

    public void Step(float delta, float danger, HunterPrey[] now)
    {
        (prey, this.danger) = (now, danger);
        if (State.Mood == HunterMood.Away) return;
        if (State.Dazed > 0f)
        {
            State.Dazed = Mathf.Max(0f, State.Dazed - delta);
            return;
        }
        since += delta;
        calm -= delta;
        leaving -= delta;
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
                if (calm <= 0f && State.Mood != HunterMood.Drags) Sense();
                if (MayShow && calm <= 0f && !IsDemon && State.Mood == HunterMood.Wanders) Show();
            }
            Act(delta);
        }
        float quick = State.Mood == HunterMood.Hunts ? 540f : pause > 0f ? 70f : 300f;
        State.At.Turn = Mathf.MoveTowardsAngle(State.At.Turn, turnsTo, quick * delta);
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
            case HunterMood.Drags: Drags(delta); break;
        }
    }

    void Enter(HunterMood mood, int whom = -1)
    {
        (State.Mood, State.Prey, State.Before, State.IsOpening, since) = (mood, whom, -1, false, 0f);
        (hasGoal, hasWay, atDoor, still, pause) = (false, false, 0f, 0f, 0f);
        shownTo = -1;
    }

    // ---- Eyes and ears

    // A place in the room behind that door, as if the two rooms were one.
    static Vector3 Through(NpcGround here, int port, NpcGround there, int behind, Vector3 place)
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
        if (State.Hidden[body] >= 0 || !Sight(one.At, one.Eye, out Vector3 place, out bool isClear) || !isClear) return false;
        Vector3 to = place - State.At.At;
        far = to.magnitude;
        most = (one.HasLight || world.IsLit(one.At.Room, one.At.At) ? SeesLit : SeesDark) * (IsDemon ? SensesLate : Mathf.Lerp(SeesEarly, 1f, danger * 2f));
        return far < Feels || far < most && Vector3.Angle(Heading, Flat(to)) < (IsDemon ? ConeLate : Cone);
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
        float steps = one.Speed < 0.3f ? 0f : one.IsLow ? HearsLow : one.Speed > 3f ? HearsRunning : one.IsLaden ? HearsLaden : HearsWalking;
        return Mathf.Max(steps, Voice(one.Loudness));
    }

    // Loudness as in Hearing: 0.25 is a whisper, 0.5 an ordinary voice.
    public static float Voice(float loudness) => loudness < Speaks ? 0f : loudness < 0.5f ? Mathf.Lerp(HearsWhisper, HearsVoice, (loudness - 0.25f) / 0.25f) : Mathf.Lerp(HearsVoice, HearsShout, (loudness - 0.5f) / 0.5f);

    void Sense()
    {
        int best = -1;
        float nearest = 1e9f, sharper = IsDemon ? SensesLate : 1f;
        for (int i = 0; i < 4; i++)
        {
            ref Memory one = ref known[i];
            if (!prey[i].IsLoose || prey[i].At.Room == home)
            {
                (one.Notice, one.IsSeen) = (0f, false);
                continue;
            }
            one.IsSeen = Sees(i, out float far, out float most);
            (one.Unseen, one.Hid) = one.IsSeen ? (0f, 0f) : (one.Unseen + LookEvery, one.Hid + LookEvery);
            if (one.IsSeen)
            {
                (one.Last, one.SawHide) = (prey[i].At, false);
                MayShow = false;
                // Nobody is noticed at once: not far away, and even less when low.
                float takes = Mathf.Lerp(0.2f, 1.1f, far / most) * Mathf.Lerp(1.5f, 1f, danger * 2f) * (prey[i].IsLow ? 2f : 1f) / (IsDemon ? 2f : 1f);
                one.Notice = Mathf.Min(1f, one.Notice + LookEvery / takes);
                if (one.Notice >= 1f && far < nearest) (best, nearest) = (i, far);
                continue;
            }
            one.Notice = Mathf.Max(0f, one.Notice - LookEvery * 0.4f);
            float loud = IsDeaf ? 0f : Loud(prey[i]) * sharper;
            if (loud <= 0f) continue;
            float length = Length(State.At, prey[i].At, ShutDoor);
            if (length > loud) continue;
            if (State.Hidden[i] >= 0) HearHidden(i);
            else if (State.Mood == HunterMood.Hunts && State.Prey == i) (one.Last, one.Unseen) = (prey[i].At, 0f);
            else Hear(prey[i].At, length);
        }
        if (best < 0 || State.Mood == HunterMood.Hunts && (best == State.Prey || !IsBetter(nearest))) return;
        Enter(HunterMood.Hunts, best);
    }

    // Not back and forth between two who run together.
    bool IsBetter(float near) => known[State.Prey].Unseen > 1f || near + 3f < Length(State.At, prey[State.Prey].At, 0f);

    void Hear(RoomSpot at, float length)
    {
        if (State.Mood != HunterMood.Wanders && (State.Mood != HunterMood.Listens || since < 1f)) return;
        float off = Mathf.Min(2.5f, length * 0.15f);
        at.At += new Vector3(Between(-off, off), 0f, Between(-off, off));
        Enter(HunterMood.Listens);
        Go(at);
    }

    // Whoever speaks in a cupboard brings him before it.
    void HearHidden(int body)
    {
        HunterPlace place = PlaceOf(State.Hidden[body]);
        if (State.Mood == HunterMood.Hunts || State.Mood == HunterMood.Waits || State.Mood == HunterMood.Searches && toSearch.Count > 0 && toSearch[0].Code == place.Code) return;
        if (State.Mood != HunterMood.Searches) toSearch.Clear();
        toSearch.Insert(0, place);
        Enter(HunterMood.Searches);
    }

    HunterPlace PlaceOf(int code)
    {
        foreach (HunterPlace place in world.Places(HunterPlace.RoomOf(code))) if (place.Code == code) return place;
        throw new ArgumentException($"There is no hiding place {code}.");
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
        if (since >= StaresFor) Leaves();
    }

    // Only through a shut door, out of a room where nobody is, and never out of anybody's sight.
    void Show()
    {
        if (across >= 0f || State.At.Room == Hall || IsSomebodyIn(State.At.Room)) return;
        NpcGround hall = world.Ground(Hall);
        for (int port = 0; port < hall.Ports.Length; port++)
        {
            int room = world.Behind(Hall, port, out int behind);
            if (room == home || !IsHis(room) || world.Way(room, Hall).Count != 1 || world.IsDoorOpen(Hall, port) || IsSomebodyIn(room)) continue;
            Vector3 stand = Inner(hall, port);
            int whom = Watcher(stand);
            if (whom < 0) continue;
            NpcGround dark = world.Ground(room);
            Wander();
            turnsTo = Turn(dark.PortsOut[behind]);
            State.At = new RoomSpot(room, Inner(dark, behind), turnsTo);
            (MayShow, shownTo, calm) = (false, whom, ShowsFor);
            Go(new RoomSpot(Hall, stand));
            return;
        }
    }

    bool IsSomebodyIn(int room) => Array.Exists(prey, p => p.IsLoose && p.At.Room == room);

    // Somebody in the hall who can see that place, when nobody there is close to it.
    int Watcher(Vector3 stand)
    {
        int whom = -1;
        for (int i = 0; i < 4; i++)
        {
            if (!prey[i].IsLoose || prey[i].At.Room != Hall) continue;
            if ((prey[i].At.At - stand).magnitude < ShowsFrom) return -1;
            if (State.Hidden[i] < 0 && world.IsClear(Hall, stand + Vector3.up * EyeHigh, prey[i].At.At + Vector3.up * prey[i].Eye)) whom = i;
        }
        return whom;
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
        leaving = IsDemon ? LeavesForLate : LeavesFor;
        GoFar();
    }

    // When time is up he goes for whoever is outside, wherever that is. Of whoever hides he only knows the room.
    bool HuntsNearest()
    {
        int best = -1;
        float nearest = 1e9f;
        for (int i = 0; i < 4; i++)
        {
            float far = IsOutside(i) ? Length(State.At, prey[i].At, 0f) + (State.Hidden[i] < 0 ? 0f : HidingCosts) : 1e9f;
            if (far < nearest) (best, nearest) = (i, far);
        }
        if (best < 0) return false;
        if (State.Hidden[best] >= 0)
        {
            SearchAll(prey[best].At.Room);
            return true;
        }
        Enter(HunterMood.Hunts, best);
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
        if (!hasGoal)
        {
            Choose();
            if (!hasGoal) return;
        }
        if (!Walk(IsDemon ? WanderSpeedLate : WanderSpeed, delta)) return;
        if (shownTo >= 0 && State.At.Room == Hall)
        {
            (pause, untilGlance) = (StaresFor, StaresFor + 1f);
            turnsTo = Turn(prey[shownTo].At.At - State.At.At);
            shownTo = -1;
            int dark = world.Behind(Hall, entry, out int port);
            Go(new RoomSpot(dark, Inner(world.Ground(dark), port)));
            return;
        }
        visits--;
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
            GoFar();
            return;
        }
        // The later it is, the more often he is drawn to where somebody is.
        float drawn = IsDemon ? 1f : Mathf.Lerp(0.1f, 0.75f, danger);
        for (int i = 0; i < 20; i++)
        {
            int room = i == 0 && visits > 0 ? State.At.Room : i < 10 && chance.NextDouble() < drawn ? NearSomebody() : chance.Next(world.Rooms);
            if (!IsHis(room) || !Somewhere(room, out Vector3 at)) continue;
            if (room != State.At.Room) visits = chance.Next(1, 4);
            Go(new RoomSpot(room, at));
            return;
        }
    }

    bool IsHis(int room) => room >= 0 && room != home && world.Ground(room) != null && (room == State.At.Room || world.Way(State.At.Room, room).Count > 0);

    // The room of somebody, or one next to it.
    int NearSomebody()
    {
        int whom = chance.Next(4);
        for (int i = 0; i < 4 && !IsOutside(whom); i++) whom = (whom + 1) % 4;
        if (!IsOutside(whom)) return -1;
        int room = prey[whom].At.Room;
        return chance.NextDouble() < (IsDemon ? 0.8 : 0.4) ? room : world.Behind(room, chance.Next(world.Ground(room).Ports.Length), out _);
    }

    bool IsOutside(int body) => prey[body].IsLoose && prey[body].At.Room != home;

    // Away from everybody.
    void GoFar()
    {
        float best = -1f;
        var to = default(RoomSpot);
        for (int i = 0; i < 12; i++)
        {
            int room = chance.Next(world.Rooms);
            if (!IsHis(room) || room == Hall || !Somewhere(room, out Vector3 at)) continue;
            var spot = new RoomSpot(room, at);
            float far = Mathf.Min(60f, Nearest(spot));
            if (far > best) (best, to) = (far, spot);
        }
        if (best >= 0f) Go(to);
        else pause = 0.5f;
    }

    // Never close to the door they have to go home through.
    bool Somewhere(int room, out Vector3 at)
    {
        NpcGround ground = world.Ground(room);
        world.Size(room, out Vector3 low, out Vector3 high);
        for (int i = 0; i < 120; i++)
        {
            at = new Vector3(Between(low.x, high.x), Between(low.y, high.y), Between(low.z, high.z));
            if (!ground.Stands(at, Around, out Vector3 floor)) continue;
            at = floor;
            if (room != Hall || (at - ground.Ports[HomeInHall]).magnitude > HomeClear) return true;
        }
        at = default;
        return false;
    }

    int HomeInHall
    {
        get
        {
            world.Behind(home, homePort, out int port);
            return port;
        }
    }

    void Listens(float delta)
    {
        if (pause > 0f)
        {
            pause -= delta;
            Glance(delta);
            if (pause <= 0f) Wander();
            return;
        }
        if (Walk(Mathf.Lerp(LookSpeed, LookSpeedLate, danger), delta)) pause = Between(2f, 3.5f);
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
        // First he stands still and looks: that is the moment to go.
        if (since < (IsDemon ? 0.2f : Mathf.Lerp(2f, 0.8f, danger * 2f)))
        {
            if (hidden < 0 && Sight(prey[whom].At, 1f, out Vector3 there, out _)) turnsTo = Turn(there - State.At.At);
            return;
        }
        if (prey[whom].At.Room == home)
        {
            WaitsOutside(whom, delta);
            return;
        }
        if (hidden >= 0 && one.SawHide)
        {
            HunterPlace place = PlaceOf(hidden);
            Go(new RoomSpot(HunterPlace.RoomOf(hidden), place.Front));
            if (!Walk(HuntSpeed(danger), delta)) return;
            if (IsBefore(place)) Open(place, 0f);
            else Search();
            return;
        }
        if (hidden < 0)
        {
            // For a moment he still knows where somebody went who just turned a corner; when time is up he always does.
            if (IsDemon || one.Unseen < 1.2f + danger) one.Last = prey[whom].At;
            if (HasHold(whom))
            {
                Grab(whom);
                return;
            }
        }
        Go(one.Last);
        if (Walk(HuntSpeed(danger), delta) && (!one.IsSeen || since > 25f)) Search();
    }

    bool HasHold(int whom)
    {
        if (!Sight(prey[whom].At, prey[whom].Eye, out Vector3 place, out bool isClear) || !isClear) return false;
        Vector3 to = place - State.At.At;
        // Whoever climbs on something is not out of reach.
        bool isLevel = Mathf.Abs(to.y) < 0.4f;
        return Flat(to).magnitude < (isLevel ? Reach : Reach + 0.4f) && Mathf.Abs(to.y) < (IsDemon ? HighReachLate : HighReach);
    }

    // The bedroom is theirs. He stops in the hall before its door and then leaves the way free.
    void WaitsOutside(int whom, float delta)
    {
        NpcGround hall = world.Ground(Hall);
        int door = HomeInHall;
        if (Length(State.At, new RoomSpot(Hall, hall.Ports[door]), 0f) > 20f)
        {
            Leaves();
            return;
        }
        Go(new RoomSpot(Hall, Inner(hall, door)));
        if (!Walk(HuntSpeed(danger), delta)) return;
        if (!IsCloseTo(new RoomSpot(Hall, Inner(hall, door))))
        {
            Leaves();
            return;
        }
        Enter(HunterMood.Stares, whom);
        turnsTo = Turn(hall.PortsOut[door]);
    }

    // When time is up his arm comes in, as long as they leave the door open.
    bool Reaches(int body) => IsDemon && prey[body].IsLoose && prey[body].At.Room == home && world.IsDoorOpen(home, homePort) && Flat(prey[body].At.At - world.Ground(home).Ports[homePort]).magnitude < IntoHome;

    void Search()
    {
        Enter(HunterMood.Searches);
        toSearch.Clear();
        var left = new List<(float far, HunterPlace place)>();
        foreach (HunterPlace place in world.Places(State.At.Room)) left.Add(((place.Front - State.At.At).magnitude + Between(0f, 5f), place));
        left.Sort((a, b) => a.far.CompareTo(b.far));
        int count = Mathf.Min(left.Count, chance.Next(1, 4));
        for (int i = 0; i < count; i++) toSearch.Add(left[i].place);
    }

    // One after the other, and he opens every one.
    void SearchAll(int room)
    {
        Enter(HunterMood.Searches);
        toSearch.Clear();
        foreach (HunterPlace place in world.Places(room)) toSearch.Insert(chance.Next(toSearch.Count + 1), place);
    }

    void Searches(float delta)
    {
        if (IsDemon ? toSearch.Count == 0 : since > SearchFor)
        {
            Leaves();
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
            if (toSearch.Count > 0) Go(new RoomSpot(HunterPlace.RoomOf(toSearch[0].Code), toSearch[0].Front));
            else if (Somewhere(State.At.Room, out Vector3 at)) Go(new RoomSpot(State.At.Room, at));
        }
        if (!Walk(Mathf.Lerp(LookSpeed, LookSpeedLate, danger), delta)) return;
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
            if (inside >= 0) Grab(inside);
            else GoOn();
            return;
        }
        HunterPlace place = PlaceOf(State.Before);
        bool isHeard = !IsDeaf && inside >= 0 && prey[inside].Loudness >= Speaks && since > 0.4f;
        if (isHeard || since >= BreathesFor && (IsDemon || chance.Next(place.OneIn) == 0)) Open(place, searched + since);
        else if (since >= BreathesFor) GoOn();
    }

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
        // Slowly to the nearest door, so that others can still do something.
        float shortest = DarkDoor(out Vector3 door);
        if (shortest < 1e9f) Go(new RoomSpot(State.At.Room, door));
        dragSpeed = Mathf.Clamp(shortest / ((IsDemon ? DragsForLate : DragsFor) - Lifts - 0.5f), 0.4f, 2.4f);
    }

    float DarkDoor(out Vector3 door)
    {
        NpcGround ground = world.Ground(State.At.Room);
        float shortest = 1e9f;
        door = default;
        for (int port = 0; port < ground.Ports.Length; port++)
        {
            int behind = world.Behind(State.At.Room, port, out _);
            if (behind == State.At.Room || !IsHis(behind) || world.Way(State.At.Room, behind).Count != 1) continue;
            var to = new List<Vector3>();
            if (!ground.Route(State.At.At, Inner(ground, port), to)) continue;
            float length = 0f;
            Vector3 at = State.At.At;
            foreach (Vector3 next in to) (length, at) = (length + (next - at).magnitude, next);
            if (length < shortest) (shortest, door) = (length, Inner(ground, port));
        }
        return shortest;
    }

    void Drags(float delta)
    {
        int body = State.Prey;
        if (!prey[body].IsLoose)
        {
            Wander();
            return;
        }
        // First he stands with him before his face, as long as the scare lasts.
        if (since >= Lifts && since - delta < Lifts) Grabbed(body);
        if (since > Lifts && (hasGoal || across >= 0f)) Walk(dragSpeed, delta);
        if (since < (IsDemon ? DragsForLate : DragsFor)) return;
        Wander();
        calm = leaving = IsDemon ? 0f : CalmAfterCatch;
        GoFar();
        Took(body);
    }

    // ---- Walking

    static Vector3 Inner(NpcGround ground, int port) => ground.Ports[port] - ground.PortsOut[port] * Inside;

    void Go(RoomSpot to) => (goal, hasGoal) = (to, true);

    // Whoever does something with a place or a body asks this: Walk also ends when he cannot get there.
    bool IsCloseTo(RoomSpot place) => State.At.Room == place.Room && Flat(State.At.At - place.At).magnitude < AtHand && Mathf.Abs(State.At.At.y - place.At.y) < 1f;
    bool IsBefore(HunterPlace place) => IsCloseTo(new RoomSpot(HunterPlace.RoomOf(place.Code), place.Front));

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
            atDoor = 0f;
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

    // The hand on it first, then it swings, and then he comes.
    bool AtDoor(float delta)
    {
        turnsTo = Turn(world.Ground(State.At.Room).PortsOut[exit]);
        bool isOpen = world.IsDoorOpen(State.At.Room, exit);
        float hand = IsDemon ? HandOnDoorLate : HandOnDoor;
        if (isOpen && (atDoor == 0f || atDoor > hand + DoorSwings))
        {
            (across, atDoor) = (0f, 0f);
            return false;
        }
        if (atDoor < hand && atDoor + delta >= hand) world.Open(State.At.Room, exit);
        atDoor += delta;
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
