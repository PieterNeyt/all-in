using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

// Looks: she stands before a hiding place. Warns, Lunges: she saw somebody, and comes for him without her cart. Grabs: she has him by the collar. Carries, Loads: back to the cart, and into it. Drives: with him to a hook, where she tips him out. Returns: back to the cart with empty hands.
public enum MaidMood : byte { Away, Walks, Mops, Signs, Looks, Loads, Drives, Tips, Stares, Grabs, Carries, Warns, Lunges, Returns }

[Serializable]
public class MaidState
{
    public MaidMood Mood;
    public RoomSpot At;
    // Between its two big wheels, in the room where she is, also when it is still in the doorway behind her; it looks to where she holds it.
    public RoomSpot Cart;
    // She has it before her, and not behind her.
    public bool IsPushing;
    // The hiding place she has open, or -1. See HunterPlace.Code.
    public int Opened = -1;
    // Whom she is after, or -1. Who is in her hands or in her cart, or -1.
    public int Prey = -1, Load = -1;
    // How many times he threw himself aside, and how far he leans now, from -1 to 1.
    public float Rocked, Leans;
    // Which friend pulls him out, or -1, and for how many seconds already.
    public int Helper = -1;
    public float Helped;
    // Who came out of it last, or -1 when somebody else took him; where he stands or lies, and whether she tipped him out.
    public int Freed = -1;
    public RoomSpot Lands;
    public bool IsTipped;
    // Only go up.
    public int Grumbles, Angers, Shrieks;
}

// Somebody who plays, at this moment. Not loose: dead, hung, gone, or in the hands of the demon.
public struct MaidGuest
{
    public bool IsLoose;
    public RoomSpot At;
    // The hiding place he is in, or -1.
    public int Hidden;
}

// What she does, without anything of a scene. She cleans, and whoever comes too near goes into her cart. Only runs where it is decided.
public class MaidRules
{
    enum Errand { None, Room, Dirt, Hide, Aside, Tip }

    // In seconds, and the same as in the poses of MaidLook: she wrings the mop before the floor gets wet, the sign stands, she has him by the collar, he hangs in her hands, he sits, the cart is over, the cart stands again.
    public const float Wets = 2f, SignStands = 2.05f, Signs = 2.8f, Has = 0.75f, Lifts = 0.8f, Loads = 1.5f, Spills = 1.05f, Tips = 2.6f, Stares = 4.5f;
    public const int MostWet = 6;
    const float Turns = 160f, TurnsFast = 420f, TurnsFirst = 60f, Hand = 0.4f, DoorSwings = 0.7f, DrivesMost = 100f, Helping = 0.45f;
    const float FromPatch = 0.8f, SignAhead = 0.62f, Narrowest = 0.3f, Forgets = 120f, AfterChase = 10f, NextWay = 0.25f, ToHook = 1.7f, Seat = 0.2f, Sees = 1.5f, DriesSoon = 3f;
    // Of the demon: this near she lets him past, at a door or in a room, and how long until she does that again.
    const float Meets = 3.2f, MeetsAtDoor = 2.4f, MeetsAgain = 12f, WaitsAtDoor = 4f;
    // Parts of the search in one step.
    const int Thinks = 250;
    // Where somebody comes down who leaves the cart: degrees from its handle, and metres.
    static readonly float[] Around = { 90f, -90f, 60f, -60f, 120f, -120f, 180f, 0f }, Far = { 1f, 1.3f, 1.7f, 0.8f };

    public readonly MaidState State;
    // She has him now: out of his hiding place.
    public Action<int> Took = _ => { };
    // He goes on this hook, by number.
    public Action<int, int> Hangs = (_, _) => { };
    public Predicate<int> IsHookTaken = _ => false;
    // This many metres.
    public Action<float> Heard = _ => { };

    readonly IHunterWorld world;
    readonly CartGround[] grounds;
    readonly CartThings things;
    // By room and end: see CartThings.Way.
    readonly int[][] ends;
    readonly MaidFloorRules floor;
    readonly IReadOnlyList<RoomSpot> hooks;
    readonly CartWay search;
    readonly Random chance;
    readonly float[] cleaned;
    readonly List<CartStep> way = new List<CartStep>();
    readonly List<Vector3> path = new List<Vector3>();
    // Hooks that the cart does not come near. The rooms never change, so she only finds that out once.
    readonly HashSet<int> far = new HashSet<int>();
    MaidGuest[] guests = new MaidGuest[4];
    RoomSpot him, goal;
    Errand errand;
    MaidPatch patch;
    HunterPlace place;
    // Where the cart is or was at the last piece of the way, in places of this room, and the doorway it is still in, or -1.
    CartPose rig;
    int room, through = -1;
    // The end of which doorway it came in by.
    int came;
    // Degrees that the room she stands in is turned to this one, while she still is in that doorway.
    float turned;
    // Of the way: which piece, and which part of it.
    int step;
    float part;
    float clock, since, pause, atDoor, waited, turnsTo, untilGrumbles, looksFrom, meetsFrom, attacksFrom, untilWay;
    int exit = -1, done, hook = -1, corner;
    bool hasWay, isThinking, hasLooked, isLate;

    // How often she could not go where she wanted.
    public int Stuck { get; private set; }
    // The stone bride stands there. In a room where she could not get past, she goes on as if nobody did.
    public Func<int, Vector3?> StatueIn = _ => null;
    int passes = -1;

    public MaidRules(IHunterWorld world, CartGround[] grounds, CartThings things, MaidState state, MaidFloorRules floor, IReadOnlyList<RoomSpot> hooks, int seed)
    {
        (this.world, this.grounds, this.things, State, this.floor, this.hooks, chance) = (world, grounds, things, state, floor, hooks, new Random(seed));
        (cleaned, search, ends) = (new float[world.Rooms], new CartWay(world, grounds), new int[world.Rooms][]);
        for (int i = 0; i < world.Rooms; i++) ends[i] = new int[grounds[i] == null ? 0 : grounds[i].Ports.Length * 2];
        foreach (CartThings.Way one in things.Ways) ends[one.Room][one.End] = one.Ends;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static float Turn(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
    static Vector3 Ahead(float turn) => Quaternion.Euler(0f, turn, 0f) * Vector3.forward;
    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    bool IsSomebodyIn(int room) => Array.Exists(guests, g => g.IsLoose && g.At.Room == room);

    // ---- From outside

    public void GoAway()
    {
        Enter(MaidMood.Away);
        Empties();
        State.Freed = -1;
    }

    // Somewhere on a floor of hers where nobody is. False when there is none yet.
    public bool Begin(MaidGuest[] now)
    {
        guests = now;
        var rooms = new List<int>();
        for (int i = 0; i < world.Rooms; i++) if (i != NightRing.Hall && floor.IsHers(i) && !IsSomebodyIn(i)) rooms.Add(i);
        while (rooms.Count > 0)
        {
            int next = rooms[chance.Next(rooms.Count)];
            rooms.Remove(next);
            if (!PutIn(next)) continue;
            (clock, looksFrom, meetsFrom, attacksFrom, untilGrumbles) = (0f, 0f, 0f, 0f, Between(5f, MaidNumbers.GrumblesMost));
            for (int i = 0; i < cleaned.Length; i++) cleaned[i] = -Forgets;
            Empties();
            State.Freed = -1;
            Arrives();
            return true;
        }
        return false;
    }

    // Somewhere from where she gets out by a door. False when the cart does not fit in there.
    bool PutIn(int next)
    {
        if (!Somewhere(next, out CartThings.Start start)) return false;
        (room, through, rig, part, came) = (next, -1, new CartPose(start.At, start.Heading), 0f, start.End);
        Stand(rig.Axle, rig.Turn);
        State.At.Turn = turnsTo = rig.Turn;
        return true;
    }

    // He threw himself to the other side so many times.
    public void Rock(int body, float times, float leans)
    {
        if (State.Load != body || State.Mood == MaidMood.Tips) return;
        (State.Rocked, State.Leans) = (State.Rocked + Mathf.Max(0f, times), Mathf.Clamp(leans, -1f, 1f));
        if (State.Rocked >= MaidNumbers.Rocks - 0.01f) JumpsOut();
    }

    // A friend takes hold of him, or lets go. Whoever was first keeps him.
    public void Help(int helper, bool isPulling)
    {
        if (isPulling ? State.Helper >= 0 || State.Load < 0 || State.Mood == MaidMood.Tips : State.Helper != helper) return;
        (State.Helper, State.Helped) = (isPulling ? helper : -1, 0f);
    }

    // A horn: she lets go of anybody, and forgets whom she was after.
    public void Scare()
    {
        if (State.Load >= 0 && State.Mood != MaidMood.Tips) JumpsOut();
        else if (State.Mood is MaidMood.Warns or MaidMood.Lunges) GivesHimUp();
    }

    // Something thrown hit her: the same, and at her work she stands there and is angry.
    public void Struck()
    {
        Scare();
        if (State.Mood is not (MaidMood.Walks or MaidMood.Mops) || through >= 0) return;
        Anger();
        GoesBack();
    }

    void JumpsOut()
    {
        LetsOut(false);
        Anger();
        GoesBack();
    }

    // ---- Every moment

    // Him: where the demon is, in room -1 when he is nowhere. Late: it is midnight or they run for the front door.
    public void Step(float delta, MaidGuest[] now, RoomSpot him, bool isLate)
    {
        (guests, this.him, this.isLate) = (now, him, isLate);
        if (State.Mood == MaidMood.Away) return;
        clock += delta;
        since += delta;
        // The demon took him, he died or he left the game.
        if (State.Load >= 0 && !guests[State.Load].IsLoose)
        {
            Empties();
            State.Freed = -1;
            Anger();
            GoesBack();
        }
        if ((untilGrumbles -= delta) <= 0f) Grumble();
        if (State.Helper >= 0 && (State.Helped += delta) >= MaidNumbers.Helps) JumpsOut();
        MeetsHim();
        SeesSomebody();
        Act(delta);
        State.At.Turn = Mathf.MoveTowardsAngle(State.At.Turn, turnsTo, (State.Mood is MaidMood.Warns or MaidMood.Lunges ? TurnsFast : Turns) * delta);
    }

    void Act(float delta)
    {
        switch (State.Mood)
        {
            case MaidMood.Walks: Walks(delta); break;
            case MaidMood.Mops: Mops(); break;
            case MaidMood.Signs: PutsSign(); break;
            case MaidMood.Looks: Looks(); break;
            case MaidMood.Warns: Warns(); break;
            case MaidMood.Lunges: Lunges(delta); break;
            case MaidMood.Grabs: if (since >= Lifts) Enter(MaidMood.Carries); break;
            case MaidMood.Carries: if (BackAtCart(MaidNumbers.Carrying, delta)) Enter(MaidMood.Loads); break;
            case MaidMood.Returns: if (BackAtCart(MaidNumbers.Walks, delta)) Enter(MaidMood.Stares); break;
            case MaidMood.Loads: if (since >= Loads) Departs(); break;
            case MaidMood.Drives: Drives(delta); break;
            case MaidMood.Tips: TipsOut(); break;
            case MaidMood.Stares: if (since >= Stares) Resumes(); break;
        }
    }

    void Enter(MaidMood mood)
    {
        Settles();
        (State.Mood, State.Opened, since) = (mood, -1, 0f);
        (hasWay, isThinking, pause, atDoor, waited, errand, corner, untilWay) = (false, false, 0f, 0f, 0f, Errand.None, 0, 0f);
        path.Clear();
    }

    void Empties() => (State.Load, State.Rocked, State.Leans, State.Helper, State.Helped, State.Prey) = (-1, 0f, 0f, -1, 0f, -1);

    void Grumble()
    {
        untilGrumbles = Between(MaidNumbers.GrumblesLeast, Mathf.Max(MaidNumbers.GrumblesLeast, MaidNumbers.GrumblesMost));
        State.Grumbles++;
        Heard(MaidNumbers.Carries);
    }

    void Anger()
    {
        State.Angers++;
        Heard(MaidNumbers.AngryCarries);
    }

    // After she stood still: with somebody in the cart she goes on with him.
    void Resumes()
    {
        if (State.Load >= 0) Departs();
        else Enter(MaidMood.Walks);
    }

    void GoesBack() => Enter(IsAtCart ? MaidMood.Stares : MaidMood.Returns);

    // ---- The demon

    // They leave each other alone. She stops, steps out of his way and lets him past.
    void MeetsHim()
    {
        if (State.Mood is not (MaidMood.Walks or MaidMood.Drives) || errand == Errand.Aside || through >= 0 || clock < meetsFrom || !IsHeAt(State.At, Meets)) return;
        meetsFrom = clock + MeetsAgain;
        Enter(State.Mood);
        if (StepsAside(out Vector3 at)) Go(Errand.Aside, new RoomSpot(State.At.Room, at));
        else Enter(MaidMood.Stares);
    }

    bool StepsAside(out Vector3 best)
    {
        NpcGround ground = world.Ground(State.At.Room);
        Vector3 ahead = Ahead(him.Turn);
        float most = OffHisWay(State.At.At) + 0.3f;
        best = default;
        for (int i = 0; i < 12; i++)
        {
            if (!ground.Stands(State.At.At + Ahead(i * 30f) * 1.3f, Narrowest, out Vector3 at) || !ground.Sees(State.At.At, at) || OffHisWay(at) <= most) continue;
            (most, best) = (OffHisWay(at), at);
        }
        return most > OffHisWay(State.At.At) + 0.3f;

        float OffHisWay(Vector3 at)
        {
            Vector3 to = Flat(at - him.At);
            return (to - ahead * Mathf.Max(0f, Vector3.Dot(to, ahead))).magnitude;
        }
    }

    bool IsHeAt(RoomSpot at, float near) => him.Room == at.Room && (him.At - at.At).magnitude < near;

    // ---- Somebody comes too near

    bool IsPrey(int body, float near) => guests[body].IsLoose && guests[body].Hidden < 0 && guests[body].At.Room == State.At.Room
        && (guests[body].At.At - State.At.At).magnitude < near && world.IsClear(State.At.Room, State.At.At + Vector3.up * Sees, guests[body].At.At + Vector3.up);

    // Only what is before her, or right beside her: behind her back somebody can sneak past.
    void SeesSomebody()
    {
        if (State.Mood is not (MaidMood.Walks or MaidMood.Mops) || through >= 0 || isLate || clock < attacksFrom) return;
        int best = -1;
        for (int i = 0; i < guests.Length; i++)
        {
            if (!IsPrey(i, MaidNumbers.SeesNear)) continue;
            Vector3 to = Flat(guests[i].At.At - State.At.At);
            if (Mathf.Abs(Mathf.DeltaAngle(State.At.Turn, Turn(to))) > MaidNumbers.SeesAside && to.magnitude > MaidNumbers.Feels) continue;
            if (best < 0 || to.magnitude < Flat(guests[best].At.At - State.At.At).magnitude) best = i;
        }
        if (best < 0) return;
        Enter(MaidMood.Warns);
        State.Prey = best;
        State.Shrieks++;
        Heard(MaidNumbers.AngryCarries);
    }

    void Warns()
    {
        turnsTo = Turn(guests[State.Prey].At.At - State.At.At);
        if (since < MaidNumbers.WarnsFor) return;
        if (IsPrey(State.Prey, MaidNumbers.GivesUpAt)) Enter(MaidMood.Lunges);
        else GivesHimUp();
    }

    void GivesHimUp()
    {
        State.Prey = -1;
        attacksFrom = clock + AfterChase;
        GoesBack();
    }

    void Lunges(float delta)
    {
        MaidGuest prey = guests[State.Prey];
        bool isGone = !prey.IsLoose || prey.Hidden >= 0 || prey.At.Room != State.At.Room || (prey.At.At - State.At.At).magnitude > MaidNumbers.GivesUpAt;
        if (isGone || isLate || since > MaidNumbers.LungesFor)
        {
            GivesHimUp();
            return;
        }
        if (IsPrey(State.Prey, MaidNumbers.Grasps))
        {
            Catches(State.Prey);
            return;
        }
        if ((untilWay -= delta) <= 0f)
        {
            untilWay = NextWay;
            if (!FindPath(prey.At.At))
            {
                GivesHimUp();
                return;
            }
        }
        Follow(MaidNumbers.Lunges * delta);
    }

    void Catches(int body)
    {
        turnsTo = Turn(guests[body].At.At - State.At.At);
        Enter(MaidMood.Grabs);
        Empties();
        (State.Load, State.Freed) = (body, -1);
        Took(body);
        Anger();
    }

    // ---- On her own feet, without the cart

    bool IsAtCart => Flat(CartPose.On(State.Cart.At, State.Cart.Turn, CartPose.Arm) - State.At.At).magnitude < 0.02f;

    // Around the cart, not through it.
    bool FindPath(Vector3 to)
    {
        path.Clear();
        corner = 0;
        NpcGround ground = world.Ground(State.At.Room);
        Vector3 from = State.At.At, middle = CartPose.On(rig.Axle, rig.Turn, 0.45f), aside = Ahead(rig.Turn + 90f);
        if (Crosses(from, to, middle))
        {
            if (Vector3.Dot(from + to - 2f * middle, aside) < 0f) aside = -aside;
            foreach (Vector3 side in new[] { aside, -aside })
                if (ground.Stands(middle + side * 1.05f, Narrowest, out Vector3 at) && ground.Route(from, at, path))
                {
                    from = at;
                    break;
                }
        }
        return ground.Route(from, to, path);
    }

    bool Crosses(Vector3 from, Vector3 to, Vector3 middle)
    {
        Vector3 along = Ahead(rig.Turn), across = Ahead(rig.Turn + 90f), line = Flat(to - from);
        for (float at = 0f; at <= 1f; at += 0.05f)
        {
            Vector3 off = Flat(from + line * at - middle);
            if (Mathf.Abs(Vector3.Dot(off, along)) < 0.85f && Mathf.Abs(Vector3.Dot(off, across)) < 0.5f) return true;
        }
        return false;
    }

    // True at the end.
    bool Follow(float left)
    {
        NpcGround ground = world.Ground(State.At.Room);
        while (corner < path.Count && left > 0f)
        {
            Vector3 to = Flat(path[corner] - State.At.At);
            float metres = to.magnitude;
            if (metres > 0.02f) turnsTo = Turn(to);
            if (metres > left)
            {
                Vector3 next = State.At.At + to / metres * left;
                State.At.At = ground.Stands(next, 0f, out Vector3 at) ? at : next;
                return false;
            }
            left -= metres;
            State.At.At = path[corner++];
        }
        return corner >= path.Count;
    }

    // With her hands on the handle and her face to the cart.
    bool BackAtCart(float speed, float delta)
    {
        if (!IsAtCart)
        {
            if (path.Count == 0 && !FindPath(rig.Her)) path.Add(rig.Her);
            if (Follow(speed * delta)) State.At.At = rig.Her;
            return false;
        }
        turnsTo = rig.Turn + 180f;
        State.IsPushing = true;
        return Mathf.Abs(Mathf.DeltaAngle(State.At.Turn, turnsTo)) < 5f;
    }

    // ---- Cleaning

    void Walks(float delta)
    {
        if (pause > 0f)
        {
            pause -= delta;
            return;
        }
        if (errand == Errand.None) Choose();
        if (errand == Errand.None || !Goes(MaidNumbers.Walks, delta, out bool isThere)) return;
        Errand was = errand;
        errand = Errand.None;
        switch (was)
        {
            case Errand.Room when isThere: Arrives(); break;
            case Errand.Aside: Enter(MaidMood.Stares); break;
            // What she cannot reach stays dirty, and she does not try again.
            case Errand.Dirt when !isThere: floor.State.Dirt.Remove(patch); break;
            case Errand.Dirt:
                Enter(MaidMood.Mops);
                turnsTo = Turn(patch.At.At - State.At.At);
                break;
            case Errand.Hide when isThere && !IsHeAt(goal, Meets):
                Enter(MaidMood.Looks);
                turnsTo = Turn(place.Middle - State.At.At);
                Grumble();
                break;
        }
    }

    void Arrives()
    {
        Enter(MaidMood.Walks);
        (done, hasLooked, cleaned[State.At.Room], pause) = (0, false, clock, Between(0.3f, 1.2f));
    }

    // First the dirt in this room, now and then a hiding place, and then another room.
    void Choose()
    {
        patch = done < 2 && !isLate && floor.State.Wet.Count < MostWet ? Nearest(room) : null;
        if (patch != null)
        {
            done++;
            Go(Errand.Dirt, patch.At);
            return;
        }
        if (!hasLooked && !isLate && clock >= looksFrom)
        {
            hasLooked = true;
            IReadOnlyList<HunterPlace> places = world.Places(room);
            if (places.Count > 0 && chance.NextDouble() < MaidNumbers.Looks)
            {
                var taken = places.Where(p => Array.Exists(guests, g => g.IsLoose && g.Hidden == p.Code)).ToList();
                place = taken.Count > 0 && chance.NextDouble() < MaidNumbers.Finds ? taken[chance.Next(taken.Count)] : places[chance.Next(places.Count)];
                Go(Errand.Hide, new RoomSpot(room, place.Front));
                return;
            }
        }
        (int[] doors, _) = Doors();
        float best = float.NegativeInfinity;
        for (int i = 0; i < world.Rooms; i++)
        {
            if (i == room || doors[i] < 0 || !Somewhere(i, out CartThings.Start there)) continue;
            float worth = Mathf.Min(1f, (clock - cleaned[i]) / Forgets) + 0.5f * floor.State.Dirt.FindAll(p => p.At.Room == i).Count - 0.25f * doors[i] + Between(0f, 0.7f);
            if (worth <= best) continue;
            best = worth;
            Go(Errand.Room, new RoomSpot(i, there.At));
        }
        if (errand != Errand.None) return;
        pause = 1f;
        // A sign stands in the way: back into the room she comes from.
        if (through >= 0) Swap(through);
    }

    MaidPatch Nearest(int room)
    {
        MaidPatch best = null;
        foreach (MaidPatch one in floor.State.Dirt)
            if (one.At.Room == room && (best == null || (one.At.At - State.At.At).sqrMagnitude < (best.At.At - State.At.At).sqrMagnitude)) best = one;
        return best;
    }

    void Mops()
    {
        if (since >= Wets && patch.Left <= 0f) floor.MakeWet(patch);
        if (since >= MaidNumbers.Mops) Enter(MaidMood.Signs);
    }

    void PutsSign()
    {
        if (since >= SignStands && !patch.HasSign) (patch.Sign, patch.HasSign) = (new RoomSpot(State.At.Room, State.At.At + Ahead(State.At.Turn) * SignAhead, State.At.Turn), true);
        if (since >= Signs) Enter(MaidMood.Walks);
    }

    // ---- Hiding places

    // First he hears her, and he still can get away.
    void Looks()
    {
        if (State.Opened < 0)
        {
            if (since >= MaidNumbers.Warns) (State.Opened, since) = (place.Code, 0f);
            return;
        }
        if (since < Has) return;
        int inside = isLate ? -1 : Array.FindIndex(guests, g => g.IsLoose && g.Hidden == place.Code);
        if (inside < 0) Enter(MaidMood.Walks);
        else Catches(inside);
    }

    // ---- With somebody in the cart

    // A good way off, to a hook or a cross that nobody hangs on.
    void Departs()
    {
        Enter(MaidMood.Drives);
        (int[] doors, _) = Doors();
        List<int> near = Enumerable.Range(0, hooks.Count).Where(i => hooks[i].Room != room && hooks[i].Room != NightRing.Hall && doors[hooks[i].Room] > 0 && !far.Contains(i) && !IsHookTaken(i)).ToList(), away = near.FindAll(i => doors[hooks[i].Room] >= 2);
        if (away.Count > 0) near = away;
        if (near.Count == 0)
        {
            hook = -1;
            Enter(MaidMood.Tips);
            return;
        }
        int[] rooms = near.Select(i => hooks[i].Room).Distinct().ToArray();
        int to = rooms[chance.Next(rooms.Length)];
        near.RemoveAll(i => hooks[i].Room != to);
        hook = near[chance.Next(near.Count)];
        Go(Errand.Tip, hooks[hook]);
    }

    void Drives(float delta)
    {
        if (isLate || since > DrivesMost)
        {
            hook = -1;
            Enter(MaidMood.Tips);
            return;
        }
        if (!Goes(MaidNumbers.Drives * (State.Helper >= 0 ? Helping : 1f), delta, out bool isThere)) return;
        if (errand == Errand.Aside) Enter(MaidMood.Stares);
        else if (isThere) Enter(MaidMood.Tips);
        else
        {
            far.Add(hook);
            float drove = since;
            Departs();
            since = State.Mood == MaidMood.Drives ? drove : 0f;
        }
    }

    void TipsOut()
    {
        if (State.Load >= 0 && since >= Spills)
        {
            looksFrom = attacksFrom = clock + MaidNumbers.Forgives;
            int load = State.Load;
            if (hook < 0 || IsHookTaken(hook)) LetsOut(true);
            else
            {
                Empties();
                State.Freed = -1;
                Hangs(load, hook);
            }
        }
        if (since >= Tips) Arrives();
    }

    void LetsOut(bool isTipped)
    {
        (State.Freed, State.Lands, State.IsTipped) = (State.Load, LandsAt(), isTipped);
        Empties();
        looksFrom = attacksFrom = clock + MaidNumbers.Forgives;
    }

    // Beside the cart, or beside her. Where she stands there always is floor.
    RoomSpot LandsAt()
    {
        NpcGround ground = world.Ground(State.At.Room);
        bool isInHands = State.Mood is MaidMood.Grabs or MaidMood.Carries;
        Vector3 from = isInHands ? State.At.At : CartPose.On(State.Cart.At, State.Cart.Turn, Seat);
        float ahead = isInHands ? State.At.Turn + 90f : State.Cart.Turn;
        foreach (float metres in Far)
            foreach (float turn in Around)
                if (ground.Stands(from + Ahead(ahead + turn) * metres, Narrowest, out Vector3 at) && ground.Sees(State.At.At, at)) return new RoomSpot(State.At.Room, at, State.At.Turn);
        return State.At;
    }

    // ---- Which way

    // Where the cart comes.
    bool Somewhere(int room, out CartThings.Start start)
    {
        CartThings.Start[] here = Array.FindAll(things.Starts, s => s.Room == room);
        start = here.Length == 0 ? null : here[chance.Next(here.Length)];
        return start != null;
    }

    void Go(Errand errand, RoomSpot to) => (this.errand, goal, hasWay, isThinking) = (errand, to, false, false);

    // To every room: through how many doors, or -1, and the first of them with the end of the cart that goes first. Only where the cart fits, so never over stairs.
    (int[] doors, int[] first) Doors()
    {
        var (doors, first, seen) = (new int[world.Rooms], new int[world.Rooms], new HashSet<(int, int)> { (room, came) });
        Array.Fill(doors, -1);
        var line = new Queue<(int room, int came, int doors, int first)>();
        doors[room] = 0;
        line.Enqueue((room, came, 0, -1));
        while (line.Count > 0)
        {
            var from = line.Dequeue();
            for (int end = 0; end < ends[from.room].Length; end++)
            {
                if ((ends[from.room][from.came] >> end & 1) == 0) continue;
                int to = world.Behind(from.room, end / 2, out int own);
                if (!floor.IsHers(to) || world.Way(from.room, to).Count != 1) continue;
                // Who goes out first there comes in first here.
                int into = CartThings.EndOf(own, end % 2 != 0);
                if (ends[to][into] == 0 || !seen.Add((to, into))) continue;
                int begins = from.first < 0 ? end : from.first;
                if (doors[to] < 0) (doors[to], first[to]) = (from.doors + 1, begins);
                line.Enqueue((to, into, from.doors + 1, begins));
            }
        }
        return (doors, first);
    }

    // True when it is over, there or not.
    bool Goes(float speed, float delta, out bool isThere)
    {
        isThere = false;
        if (!hasWay)
        {
            if (!isThinking && !Think()) return GivesUp();
            if (!search.Step(Thinks, out bool isFound)) return false;
            isThinking = false;
            if (!isFound) return GivesUp();
            (hasWay, step, part) = (true, 0, 0f);
            way.Clear();
            way.AddRange(search.Found);
        }
        if (through >= 0 && !world.IsDoorOpen(room, through))
        {
            // Shut on her cart: open it again.
            world.Open(room, through);
            return false;
        }
        if (!Roll(speed * delta)) return false;
        if (exit >= 0)
        {
            AtDoor(delta);
            return false;
        }
        hasWay = false;
        return isThere = true;
    }

    bool GivesUp()
    {
        Stuck++;
        (hasWay, passes) = (false, room);
        // Her own signs may stand before the only way out: the floor in this room is dry sooner.
        foreach (MaidPatch wet in floor.State.Wet) if (wet.HasSign && wet.Sign.Room == room) wet.Left = Mathf.Min(wet.Left, DriesSoon);
        return true;
    }

    // Only for this room: to the door that leads on, or to the end. False when there is no door.
    bool Think()
    {
        (exit, atDoor, waited) = (-1, 0f, 0f);
        search.Signs.Clear();
        foreach (MaidPatch wet in floor.State.Wet) if (wet.HasSign && wet.Sign.Room == room) search.Signs.Add(wet.Sign.At);
        if (passes != room) passes = -1;
        if (passes < 0 && StatueIn(room) is Vector3 statue) search.Signs.Add(statue);
        bool isLoaded = State.Load >= 0;
        if (goal.Room != room)
        {
            (int[] doors, int[] first) = Doors();
            if (doors[goal.Room] < 0) return false;
            exit = first[goal.Room] / 2;
            CartPort door = grounds[room].Ports[exit];
            (bool isHerFirst, bool isNoseFirst) = (Leads(exit, true, first[goal.Room]), Leads(exit, false, first[goal.Room]));
            search.Begin(room, through, rig, isLoaded, door.At, pose => IsInside(pose) && CartWay.IsBefore(pose, door, isHerFirst, isNoseFirst));
        }
        else
        {
            Vector3 to = goal.At;
            bool isTip = errand == Errand.Tip;
            // What she bends to is not behind her cart.
            Vector3? front = errand switch { Errand.Dirt => to, Errand.Hide => place.Middle, _ => null };
            float near = errand switch { Errand.Room => 2f, Errand.Dirt => FromPatch + 0.15f, Errand.Hide => 0.22f, Errand.Tip => ToHook, _ => 0.4f }, least = errand == Errand.Dirt ? FromPatch - 0.15f : 0f;
            float Off(CartPose pose) => Flat((isTip ? pose.Axle : pose.Her) - to).magnitude;
            search.Begin(room, through, rig, isLoaded, to, pose =>
            {
                float metres = Off(pose);
                return metres <= near && metres >= least && Mathf.Abs(pose.Axle.y - to.y) < 0.6f && IsInside(pose) && (front is not Vector3 free || Vector3.Dot(Ahead(pose.Turn), Flat(free - pose.Her)) > 0f);
            });
        }
        return isThinking = true;
    }

    // Can this end go first, and is it then the same in the next room as with the one that was chosen?
    bool Leads(int port, bool isHerOut, int chosen)
    {
        int next = world.Behind(room, port, out int own);
        return (ends[room][came] >> CartThings.EndOf(port, isHerOut) & 1) != 0 && ends[next][CartThings.EndOf(own, !isHerOut)] == ends[next][CartThings.EndOf(own, chosen % 2 != 0)];
    }

    // Out of the doorway it came through.
    bool IsInside(CartPose pose) => through < 0 || search.IsOut(room, through, pose);

    // On the same floor, but from now on in places of the room behind this door.
    void Swap(int port)
    {
        Vector3 axle = search.Behind(room, port, rig.Axle, out int next, out int own, out float by);
        bool isHerOut = Vector3.Dot(Ahead(grounds[room].Ports[port].Turn), Ahead(rig.Turn)) > 0f;
        (rig, room, through, came) = (new CartPose(axle, rig.Heading + CartPose.HeadingOf(by)), next, own, CartThings.EndOf(own, !isHerOut));
        Stand(rig.Axle, rig.Turn);
    }

    // True at the end of the way.
    bool Roll(float left)
    {
        while (step < way.Count && left > 0f)
        {
            CartPose to = way[step].To;
            float metres = Mathf.Max(0.05f, Flat(to.Her - rig.Her).magnitude, Flat(to.Axle - rig.Axle).magnitude);
            State.IsPushing = way[step].IsPushed;
            // Behind her she looks where she goes, a little ahead; before her she looks at it.
            Vector3 ahead = Flat(way[Mathf.Min(way.Count - 1, step + 2)].To.Her - rig.Her);
            if (State.IsPushing) turnsTo = Mathf.LerpAngle(rig.Turn, to.Turn, part) + 180f + turned;
            else if (ahead.magnitude > 0.1f) turnsTo = Turn(ahead) + turned;
            // Not before she looks that way, otherwise she slides.
            if (Mathf.Abs(Mathf.DeltaAngle(State.At.Turn, turnsTo)) > TurnsFirst) return false;
            float goes = Mathf.Min(left, metres * (1f - part));
            (part, left) = (part + goes / metres, left - goes);
            if (part < 1f - 1e-4f)
            {
                Stand(Vector3.Lerp(rig.Axle, to.Axle, part), Mathf.LerpAngle(rig.Turn, to.Turn, part));
                return false;
            }
            (rig, step, part) = (to, step + 1, 0f);
            Stand(rig.Axle, rig.Turn);
            if (IsInside(rig)) through = -1;
        }
        return step >= way.Count;
    }

    // She and her cart as everybody hears it: in the room where her feet are, and in a doorway that can be the one she comes from.
    void Stand(Vector3 axle, float turn)
    {
        (int into, Vector3 her, float was) = (room, CartPose.On(axle, turn, CartPose.Arm), turned);
        turned = 0f;
        if (through >= 0 && search.Past(room, through, her) > 0f)
        {
            axle = search.Behind(room, through, axle, out _, out _, out _);
            her = search.Behind(room, through, her, out into, out _, out turned);
        }
        // She keeps looking the same way.
        if (into != State.At.Room) (State.At.Turn, turnsTo) = (State.At.Turn + turned - was, turnsTo + turned - was);
        (State.At.Room, State.At.At, State.Cart) = (into, her, new RoomSpot(into, axle, turn + turned));
    }

    // Between two pieces of the way nobody stops: back to the nearest end of it.
    void Settles()
    {
        if (part <= 0f) return;
        if (part > 0.5f) rig = way[step].To;
        part = 0f;
        Stand(rig.Axle, rig.Turn);
    }

    // When he comes through it she waits, but not for ever.
    void AtDoor(float delta)
    {
        int behind = world.Behind(room, exit, out int own);
        bool isHeThere = IsHeAt(new RoomSpot(room, grounds[room].Ports[exit].At), MeetsAtDoor) || IsHeAt(new RoomSpot(behind, grounds[behind].Ports[own].At), MeetsAtDoor);
        if (isHeThere && (waited += delta) < WaitsAtDoor) return;
        if (world.IsDoorOpen(room, exit) && (atDoor == 0f || atDoor > Hand + DoorSwings))
        {
            Swap(exit);
            (hasWay, isThinking, exit) = (false, false, -1);
            return;
        }
        if (atDoor < Hand && atDoor + delta >= Hand) world.Open(room, exit);
        atDoor += delta;
        // Shut in her face: once more.
        if (atDoor > Hand + 2f * DoorSwings) atDoor = 0f;
    }

    public string Mind() => $"{State.Mood} {errand}{(errand == Errand.None ? "" : $" to {goal.Room}")}{(isThinking ? ", thinks" : "")}, stuck {Stuck}, came by {came}";
}
