using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum BrideMood : byte { Away, Stands, Hunts, Holds, Leaves }
// In the order in which she comes nearer; Weeps with her back to the door, and Holds for whoever she has.
public enum BridePose : byte { Prays, Watches, Points, Unveils, Reaches, Weeps, Holds }

[Serializable]
public class BrideState
{
    public BrideMood Mood;
    public BridePose Pose;
    public RoomSpot At;
    // After whom she is, or whom she has. -1: nobody.
    public int Prey = -1;
    // Not in every hunt, or the lamps would be an alarm.
    public bool Flickers;
    // How often she came to a stop, breathed, knocked and made the lamps go out.
    public int Stops, Breaths, Knocks, Blinks;
}

// One player as her prey.
public struct BrideGuest
{
    // She can take him: he plays, lives and nobody else has him.
    public bool IsLoose, IsHidden;
    public RoomSpot At;
}

// How the stone bride thinks, without anything of a scene. Only runs where it is decided. She never moves while somebody looks, except one step when the lamps are out.
public class BrideRules
{
    // The first nights she is a statue. In one night she stands a step further, and from the night after it she hunts.
    public const int StepsIn = 2, HuntsFrom = 3;
    // Seconds of a night before she can wake, and of rest after a hunt.
    public const float First = 75f, RestsLeast = 45f, RestsMost = 90f;
    // Seconds: unseen before she wakes, from her breath to her first jump, and how long she waits for visitors before she stands near them.
    const float Unseen = 2.5f, Wakes = 2.5f, Moves = 40f;
    // Seconds before she gives up: a hunt, nobody she can come at, and a shut door.
    public const float Longest = 80f, GivesUp = 20f, AtDoor = 4f;
    // Metres of one jump and metres per second in it; seconds between two, early and late in the night.
    const float JumpLeast = 1f, JumpMost = 3f, Speed = 9f, StopsEarly = 0.55f, StopsLate = 0.28f;
    // Here she always stops once more, for this long. And from here she has him.
    const float LastStop = 1.6f, LastChance = 0.75f, Touch = 0.95f, TouchHigh = 1.3f;
    // How long she holds him before he goes to a hook, and how long a friend has to look.
    public const float Holds = 6f, LooksFor = 0.15f;
    // The lamps: how far before that you hear it, how long they are out, how often, and how far away it still happens. In the dark she takes one step.
    public const float Warns = 0.9f, Dark = 0.35f;
    const float BlinksLeast = 7f, BlinksMost = 13f, BlinksNear = 12f, DarkStep = 1.2f;
    // Metres to him for every pose while she hunts.
    const float FarOff = 9f, Nearer = 6.5f, Near = 4f;
    // Where she stands: free around her, off every door and off everything to touch.
    const float Free = 0.55f, OffDoors = 2.4f, OffThings = 1.4f;
    const float SilentStep = 1f, Again = 1f, Chest = 1.2f;
    // How often she looks whether somebody is near enough to wake for, and the metres around her where nobody walks while she stands.
    const float Listens = 0.25f, Around = 0.7f;

    public readonly BrideState State;
    // The house brings this body to a hook now.
    public Action<int> HandsOver;

    readonly IHunterWorld world;
    readonly BrideSight sight;
    // What is touched in every room.
    readonly Vector3[][] things;
    readonly LordWay way;
    readonly System.Random chance;

    float calm, unseen, waited, since, unreached, atDoor, pause, left, moved, blink, untilBlink, held, seenBy, untilTry, untilListen;
    bool hunts, hasToStep, isMoving, hasStepped;
    NpcGround blocked;
    RoomSpot stoodAt;
    bool stood;

    public BrideRules(IHunterWorld world, BrideSight sight, Vector3[][] things, BrideState state, int seed)
    {
        (this.world, this.sight, this.things, State, chance) = (world, sight, things, state, new System.Random(seed));
        way = new LordWay(world) { DoorHolds = float.PositiveInfinity };
    }

    float Between(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());

    public string Mind() => $"calm {calm:0}, unseen {unseen:0.0}, hunts for {since:0}, unreached {unreached:0}, at a door {atDoor:0.0}, held {held:0.0}";

    // A new night. She gets her place in the first step.
    public void Begin(int night)
    {
        GoAway();
        (hunts, hasToStep, calm, waited, untilTry) = (night >= HuntsFrom, night == StepsIn, First, 0f, 0f);
    }

    public void GoAway()
    {
        (State.Mood, State.Prey) = (BrideMood.Away, -1);
        MakeWay();
    }

    void MakeWay()
    {
        blocked?.Free();
        (blocked, stood) = (null, false);
    }

    // As long as she stands still, he, the maid and the minions go around her.
    void StandInWay()
    {
        bool isStill = State.Mood is BrideMood.Stands or BrideMood.Leaves or BrideMood.Holds;
        if (stood == isStill && stoodAt.Room == State.At.Room && (stoodAt.At - State.At.At).sqrMagnitude < 1e-6f) return;
        MakeWay();
        (stood, stoodAt) = (isStill, State.At);
        if (isStill && world.Ground(State.At.Room) is NpcGround ground && ground.Block(State.At.At, Around)) blocked = ground;
    }

    // For a trial.
    public void WakeNow() => (hunts, calm, unseen) = (true, 0f, Unseen);
    public void PutAt(RoomSpot at)
    {
        MakeWay();
        State.At = at;
        way.Put(at);
    }

    // May: nothing else hunts and the night is still long enough. Danger from 0 to 1.
    public void Step(float delta, BrideGuest[] guests, BrideEye[] eyes, bool may, float danger)
    {
        Think(delta, guests, eyes, may, danger);
        StandInWay();
    }

    void Think(float delta, BrideGuest[] guests, BrideEye[] eyes, bool may, float danger)
    {
        if (State.Mood == BrideMood.Away)
        {
            if (TriesAgain(delta) && Settle(guests, eyes, false, false)) (State.Mood, State.Pose) = (BrideMood.Stands, BridePose.Prays);
            return;
        }
        bool isSeen = false;
        for (int i = 0; i < eyes.Length && !isSeen; i++) isSeen = sight.IsSeen(State.At, eyes[i]);
        unseen = isSeen ? 0f : unseen + delta;
        switch (State.Mood)
        {
            case BrideMood.Stands: Stand(delta, guests, eyes, may); break;
            case BrideMood.Hunts: Hunt(delta, guests, isSeen, may, danger); break;
            case BrideMood.Holds: Hold(delta, guests, eyes); break;
            case BrideMood.Leaves: Leave(delta, guests, eyes); break;
        }
    }

    // Looking for a free place takes time, so not every frame.
    bool TriesAgain(float delta)
    {
        if ((untilTry -= delta) > 0f) return false;
        untilTry = Again;
        return true;
    }

    // ---- A statue

    void Stand(float delta, BrideGuest[] guests, BrideEye[] eyes, bool may)
    {
        calm -= delta;
        if (calm > 0f || !may || unseen < Unseen) return;
        if (hasToStep && TriesAgain(delta)) StepAside(eyes);
        if (!hunts || (untilListen -= delta) > 0f) return;
        untilListen = Listens;
        if (Array.Exists(guests, g => way.IsOpenTo(g.At.Room) && !float.IsInfinity(Far(g))))
        {
            (State.Mood, State.Flickers, since, unreached, atDoor, pause, waited) = (BrideMood.Hunts, chance.Next(3) > 0, 0f, 0f, 0f, Wakes, 0f);
            (isMoving, moved, blink, untilBlink) = (false, 0f, -1f, Between(BlinksLeast, BlinksMost));
            State.Breaths++;
            return;
        }
        if ((waited += Listens) < Moves || !TriesAgain(Listens)) return;
        if (Settle(guests, eyes, false, true)) (State.Pose, waited) = (BridePose.Prays, 0f);
    }

    // Once, without a sound: did she not stand there?
    void StepAside(BrideEye[] eyes)
    {
        for (int i = 0; i < 12; i++)
        {
            Vector3 to = State.At.At + Quaternion.Euler(0f, Between(0f, 360f), 0f) * Vector3.forward * SilentStep;
            if (!IsFree(State.At.Room, to, out Vector3 floor)) continue;
            var next = new RoomSpot(State.At.Room, floor, State.At.Turn + Between(-50f, 50f));
            if (Array.Exists(eyes, e => sight.IsSeen(next, e))) continue;
            PutAt(next);
            (State.Pose, hasToStep) = (BridePose.Watches, false);
            return;
        }
    }

    // Another place in a room where nobody is and nobody looks. Beside: near somebody, if there is such a room.
    bool Settle(BrideGuest[] guests, BrideEye[] eyes, bool turnsAway, bool beside)
    {
        int[] rooms = Enumerable.Range(0, world.Rooms).Where(room => room != State.At.Room && CanStand(room) && !Array.Exists(eyes, e => e.Sees && e.At.Room == room)).OrderBy(_ => chance.Next()).ToArray();
        if (beside) rooms = rooms.OrderBy(room => IsBeside(room, guests) ? 0 : 1).ToArray();
        foreach (int room in rooms)
        {
            if (!Place(room, turnsAway, out RoomSpot spot) || Array.Exists(eyes, e => sight.IsSeen(spot, e))) continue;
            // Never where nobody could get past her.
            if (!world.Ground(room).Block(spot.At, Around)) continue;
            world.Ground(room).Free();
            PutAt(spot);
            unseen = 0f;
            return true;
        }
        return false;
    }

    bool IsBeside(int room, BrideGuest[] guests)
    {
        for (int port = 0; port < NightRing.Ports(room); port++)
        {
            int behind = world.Behind(room, port, out _);
            if (Array.Exists(guests, g => g.IsLoose && g.At.Room == behind)) return true;
        }
        return false;
    }

    // Rooms where she hunts, and those where she can stand for a long time without being in the way.
    // Not where the pit boss sits: nothing scares anybody there but he.
    static readonly int gambling = NightRooms.NumberOf("Gambling room");
    static bool IsHers(int room) => room == NightRing.Hall || room != gambling && !NightRooms.All[room].Has(RoomIs.Fixed | RoomIs.Strange | RoomIs.LowDoor);
    bool CanStand(int room) => room != NightRing.Hall && room != NightRing.Throne && IsHers(room) && !NightRooms.All[room].Has(RoomIs.Narrow | RoomIs.Slim) && world.Ground(room) != null && world.Way(NightRing.Hall, room).Count > 0;

    // Along a wall rather than in the middle, with her face to the nearest door or away from it.
    bool Place(int room, bool turnsAway, out RoomSpot spot)
    {
        world.Size(room, out Vector3 low, out Vector3 high);
        NpcGround ground = world.Ground(room);
        var route = new List<Vector3>();
        float best = float.PositiveInfinity;
        spot = default;
        for (int i = 0, found = 0; i < 300 && found < 10; i++)
        {
            var at = new Vector3(Between(low.x, high.x), Between(low.y, high.y), Between(low.z, high.z));
            if (!IsFree(room, at, out Vector3 floor)) continue;
            float wall = Mathf.Min(Mathf.Min(floor.x - low.x, high.x - floor.x), Mathf.Min(floor.z - low.z, high.z - floor.z));
            if (wall >= best || !ground.Route(floor, ground.Ports[0] - ground.PortsOut[0], route)) continue;
            Vector3 door = ground.Ports.OrderBy(p => (p - floor).sqrMagnitude).First() - floor;
            found++;
            best = wall;
            spot = new RoomSpot(room, floor, Mathf.Atan2(door.x, door.z) * Mathf.Rad2Deg + (turnsAway ? 180f : 0f));
        }
        return !float.IsInfinity(best);
    }

    bool IsFree(int room, Vector3 at, out Vector3 floor)
    {
        NpcGround ground = world.Ground(room);
        if (!ground.Stands(at, Free, out floor)) return false;
        Vector3 here = floor;
        return !Array.Exists(ground.Ports, p => (p - here).magnitude < OffDoors) && !Array.Exists(things[room], p => new Vector2(p.x - here.x, p.z - here.z).magnitude < OffThings && Mathf.Abs(p.y - here.y) < 2.5f);
    }

    // ---- After somebody

    bool IsOpenTo(BrideGuest guest) => guest.IsLoose && !guest.IsHidden && IsHers(guest.At.Room);

    // On foot to him, infinite when a door is shut or a room on the way is not hers.
    float Far(BrideGuest guest)
    {
        if (!IsOpenTo(guest)) return float.PositiveInfinity;
        if (guest.At.Room != State.At.Room)
        {
            List<(int room, int port)> doors = world.Way(State.At.Room, guest.At.Room);
            if (doors.Count == 0 || doors.Exists(d => !world.IsDoorOpen(d.room, d.port) || !IsHers(world.Behind(d.room, d.port, out _)))) return float.PositiveInfinity;
        }
        return way.Far(guest.At);
    }

    void Hunt(float delta, BrideGuest[] guests, bool isSeen, bool may, float danger)
    {
        since += delta;
        int prey = -1;
        float far = float.PositiveInfinity;
        for (int i = 0; i < guests.Length; i++)
            if (Far(guests[i]) is float his && his < far) (prey, far) = (i, his);
        bool canReach = prey >= 0;
        // Behind a door or in a cupboard: she goes and stands before it, but only for the one she was after.
        if (!canReach)
        {
            unreached += delta;
            prey = State.Prey;
        }
        atDoor = way.IsAtDoor ? atDoor + delta : 0f;
        if (!may || since > Longest || unreached > GivesUp || atDoor > AtDoor || prey < 0 || !guests[prey].IsLoose || !IsHers(guests[prey].At.Room))
        {
            if (may && atDoor > AtDoor) State.Knocks++;
            GiveUp();
            return;
        }
        State.Prey = prey;
        Blink(delta, guests[prey], far, isSeen);
        if (isSeen)
        {
            if (isMoving) Stop(far, danger);
            return;
        }
        if ((pause -= delta) > 0f) return;
        Jump(delta, guests[prey], far, canReach, danger);
    }

    void Jump(float delta, BrideGuest guest, float far, bool canReach, float danger)
    {
        if (!isMoving) (isMoving, left) = (true, far > LastStop + 0.3f ? Mathf.Min(Between(JumpLeast, JumpMost), far - LastStop) : far);
        bool isThere = Go(guest, Speed, delta);
        left -= Speed * delta;
        far = Far(guest);
        Pose(far);
        if (canReach && IsTouching(guest))
        {
            Grab();
            return;
        }
        // On a table, or where she does not fit.
        if (isThere && canReach) unreached += delta + Between(StopsLate, StopsEarly);
        else if (canReach && moved > 0.3f) unreached = 0f;
        if (isThere || left <= 0f || way.IsAtDoor) Stop(far, danger);
    }

    // True when she is as near as she can come.
    bool Go(BrideGuest guest, float speed, float delta)
    {
        RoomSpot before = State.At;
        bool isThere = way.Go(guest.At, speed, delta);
        State.At = way.At;
        moved += before.Room == State.At.Room ? (before.At - State.At.At).magnitude : speed * delta;
        // Her face is always to him, also when her way goes round something.
        if (guest.At.Room == State.At.Room && guest.At.At - State.At.At is Vector3 to && new Vector2(to.x, to.z).magnitude > 0.1f) State.At.Turn = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        return isThere;
    }

    void Stop(float far, float danger)
    {
        if (moved > 0.1f) State.Stops++;
        (isMoving, moved) = (false, 0f);
        pause = far <= LastStop + 0.3f ? LastChance : Mathf.Lerp(StopsEarly, StopsLate, danger) * Between(0.7f, 1.3f);
    }

    // Behind a door he is as far as she can guess: her hand is out already.
    void Pose(float far) => State.Pose = float.IsInfinity(far) ? BridePose.Points : far > FarOff ? BridePose.Prays : far > Nearer ? BridePose.Watches : far > Near ? BridePose.Points : far > LastStop + 0.6f ? BridePose.Unveils : BridePose.Reaches;

    // First the sound, then the dark, and in the dark one step. That never brings her near enough to take him.
    void Blink(float delta, BrideGuest guest, float far, bool isSeen)
    {
        if (blink < 0f)
        {
            if (!State.Flickers || far > BlinksNear || (untilBlink -= delta) > 0f) return;
            (blink, hasStepped) = (0f, false);
            State.Blinks++;
            return;
        }
        blink += delta;
        if (!hasStepped && blink > Warns + Dark * 0.4f)
        {
            hasStepped = true;
            float step = Mathf.Min(DarkStep, far - LastStop);
            if (isSeen && step > 0.2f)
            {
                Go(guest, step, 1f);
                Pose(Far(guest));
                State.Stops++;
                moved = 0f;
            }
        }
        if (blink > Warns + Dark) (blink, untilBlink) = (-1f, Between(BlinksLeast, BlinksMost));
    }

    bool IsTouching(BrideGuest guest)
    {
        Vector3 to = guest.At.At - State.At.At;
        return guest.At.Room == State.At.Room && new Vector2(to.x, to.z).magnitude < Touch && Mathf.Abs(to.y) < TouchHigh && world.IsClear(State.At.Room, State.At.At + Vector3.up * Chest, guest.At.At + Vector3.up * Chest);
    }

    // ---- She has him

    void Grab()
    {
        (State.Mood, State.Pose, held, seenBy, isMoving, moved) = (BrideMood.Holds, BridePose.Holds, 0f, 0f, false, 0f);
        State.Stops++;
    }

    void Hold(float delta, BrideGuest[] guests, BrideEye[] eyes)
    {
        held += delta;
        bool isSeen = false;
        for (int i = 0; i < eyes.Length; i++) isSeen |= i != State.Prey && !eyes[i].IsHung && sight.IsSeen(State.At, eyes[i]);
        seenBy = isSeen ? seenBy + delta : 0f;
        if (guests[State.Prey].IsLoose && seenBy < LooksFor && held < Holds) return;
        int prey = State.Prey;
        bool isDone = guests[prey].IsLoose && held >= Holds;
        GiveUp();
        if (isDone) HandsOver(prey);
    }

    // ---- She lets it be

    void GiveUp()
    {
        (State.Mood, State.Prey, isMoving, calm, waited) = (BrideMood.Leaves, -1, false, Between(RestsLeast, RestsMost), 0f);
        way.Stop();
    }

    // Harmless, until nobody looks: then she is somewhere else, with her back to the door.
    void Leave(float delta, BrideGuest[] guests, BrideEye[] eyes)
    {
        if (unseen < LooksFor || !TriesAgain(delta) || !Settle(guests, eyes, true, false)) return;
        (State.Mood, State.Pose) = (BrideMood.Stands, BridePose.Weeps);
    }
}
