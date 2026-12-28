using System.Collections.Generic;
using UnityEngine;

// What he does besides running and grabbing, one at a time and never the same twice in a row. Each is announced, and each has its own answer:
// Hurls: a piece of furniture at where somebody will be, so step aside. Brings: a piece of the ceiling down on the way, so look up and stop. Hushes: the lights out, and he listens, so be still.
// Climbs and Blocks: over the ceiling into the doorway ahead, so drive him off with a voice, a torch, a noise or coins.
// Pinned and Picks are what happens to him: something fell on him (LordPieces), or there is money on the floor.
public partial class LordRules
{
    // Seconds from the beginning of a trick. Hurls: he has it over his head and chooses where, lets go, it is there, and he goes on.
    public const float Lifts = 0.5f, Locks = 1f, LetsGo = 1.35f, Strikes = 2.2f, Hurled = 2.9f;
    // Brings: when it comes down, and until he goes on.
    public const float Cracks = 1.9f, Brought = 2.6f;
    // Hushes: the lights are out, he begins to listen, and he has heard enough.
    public const float Blows = 0.9f, Listens = 1.7f, Heard = 5.2f;
    // Climbs: up through the ceiling and down out of it. Blocks: until he has had enough of waiting.
    public const float Up = 0.7f, Down = 0.45f, Waits = 6.5f;
    // Pinned: how soon he lies under it.
    public const float Falls = 0.35f;
    // Metres around the place where it comes down.
    public const float HurlWide = 0.95f, BringWide = 1.35f;
    // He throws it where somebody will be who just goes on.
    const float Leads = Strikes - Locks, Ahead = 1.5f, TooNear = 1f, Farthest = 13f, HearsFar = 16f, Searches = 2.5f, Overhead = 8.5f, BeforeDoor = 0.9f, RoomToDoor = 3f, Carrying = 2.6f, DrivenFrom = 9f;
    // How loud a voice may be while he listens, and how fast somebody may go. And how long he has to hear it.
    const float Whisper = 0.2f, Creeps = 1f, Certain = 0.35f;
    // Whoever was heard: he comes this much faster, for so long.
    const float Rushes = 1.3f, RushLasts = 5f;
    // Between two hits of the same one.
    const float HitAgain = 8f;
    const float First = 2f, HushAgain = 45f, BlockAgain = 36f, TriesAgain = 0.7f, LooksAgain = 0.4f;

    // Between two tricks, for one to four who still live.
    static readonly float[] tricksAgain = { 6.8f, 5.6f, 5.2f, 5f };
    // How long the first coins keep him, and how long the next.
    static readonly float[] picks = { 5.5f, 4.5f, 3.5f, 2.5f };

    readonly System.Random chance;
    readonly float[] rests = new float[4], struck = new float[4], listened = new float[4];
    readonly Vector3[] speeds = new Vector3[4], placed = new Vector3[4];
    readonly int[] rooms = { -1, -1, -1, -1 };
    readonly List<RoomSpot> over = new List<RoomSpot>();
    readonly List<LordMood> open = new List<LordMood>();
    LordMood last;
    float untilTrick, untilHush, untilBlock, rush, driven, length, arrived, untilLook;
    bool isDone, isLeaving;

    void ForgetTricks()
    {
        for (int i = 0; i < 4; i++) (rests[i], struck[i], listened[i], rooms[i]) = (0f, 0f, 0f, -1);
        (untilTrick, untilHush, untilBlock, rush, last) = (First, 0f, 0f, 0f, LordMood.Away);
    }

    void CountTricks(float delta)
    {
        (untilTrick, untilHush, untilBlock, rush) = (untilTrick - delta, untilHush - delta, untilBlock - delta, rush - delta);
        for (int i = 0; i < 4; i++)
        {
            (rests[i], struck[i]) = (rests[i] - delta, struck[i] - delta);
            Vector3 now = rooms[i] == prey[i].At.Room && delta > 0f ? Vector3.ClampMagnitude((prey[i].At.At - placed[i]) / delta, 5f) : Vector3.zero;
            speeds[i] = Vector3.Lerp(speeds[i], new Vector3(now.x, 0f, now.z), 1f - Mathf.Exp(-9f * delta));
            (rooms[i], placed[i]) = (prey[i].At.Room, prey[i].At.At);
        }
    }

    static bool IsTrick(LordMood mood) => mood is >= LordMood.Hurls and <= LordMood.Blocks;

    void EndTrick()
    {
        warm *= 0.5f;
        Hunt();
    }

    // ---- Which one

    bool BeginTrick()
    {
        RoomSpot one = prey[State.Prey].At;
        float far = feet.Far(one);
        bool isWith = one.Room == feet.At.Room && !State.IsDazzled && far < Farthest;
        open.Clear();
        if (isWith && far > TooNear) open.Add(LordMood.Hurls);
        if (isWith) open.Add(LordMood.Brings);
        // Not in the great hall: whoever chains the bomb stands still anyway.
        if (untilHush <= 0f && one.Room != front.Room && far < HearsFar && !State.IsDazzled) open.Add(LordMood.Hushes);
        if (untilBlock <= 0f && far < HearsFar && FindDoor(one)) open.Add(LordMood.Climbs);
        open.Remove(last);
        if (open.Count == 0)
        {
            untilTrick = TriesAgain;
            return false;
        }
        // The two that are rare go first when they can.
        last = open[open.Count > 1 && open[open.Count - 1] >= LordMood.Hushes && chance.Next(2) == 0 ? open.Count - 1 : chance.Next(open.Count)];
        State.Tricks++;
        isDone = false;
        Enter(last);
        switch (last)
        {
            case LordMood.Hurls: State.Aim = one; break;
            case LordMood.Brings: State.Aim = WalksTo(Ahead); break;
            case LordMood.Hushes:
                untilHush = HushAgain;
                for (int i = 0; i < 4; i++) listened[i] = 0f;
                break;
            case LordMood.Climbs:
                (untilBlock, State.Aim, isLeaving) = (BlockAgain, door, false);
                PlanOver(door);
                break;
        }
        return true;
    }

    RoomSpot door;

    // Where whoever he is after will be by then, as far as there is floor. When he stands still that is where he stands.
    RoomSpot WalksTo(float seconds)
    {
        RoomSpot at = prey[State.Prey].At;
        for (float far = seconds; far > 0f; far -= 0.3f)
            if (world.Ground(at.Room).Stands(at.At + speeds[State.Prey] * far, 0.3f, out Vector3 floor) && Mathf.Abs(floor.y - at.At.y) < 0.6f) return new RoomSpot(at.Room, floor);
        return at;
    }

    // The first doorway on their way where he is sooner than they are.
    bool FindDoor(RoomSpot who)
    {
        List<(int room, int port)> way = world.Way(who.Room, front.Room);
        Vector3 from = who.At;
        float walks = 0f;
        for (int i = 0; i < Mathf.Min(3, way.Count); i++)
        {
            NpcGround ground = world.Ground(way[i].room);
            Vector3 port = ground.Ports[way[i].port], outwards = ground.PortsOut[way[i].port];
            walks += (port - from).magnitude;
            from = EntryOf(way[i]);
            if (!ground.Stands(port - outwards * BeforeDoor, 0.2f, out Vector3 floor)) continue;
            door = new RoomSpot(way[i].room, floor, Mathf.Atan2(-outwards.x, -outwards.z) * Mathf.Rad2Deg);
            if ((walks - RoomToDoor) / Carrying > Up + Mathf.Max(1f, feet.Far(door) / Overhead) + Down) return true;
        }
        return false;
    }

    Vector3 EntryOf((int room, int port) way)
    {
        int next = world.Behind(way.room, way.port, out int own);
        return world.Ground(next).Ports[own];
    }

    // ---- Each of them

    void Trick(float delta)
    {
        switch (State.Mood)
        {
            case LordMood.Hurls:
                RoomSpot one = prey[State.Prey].At;
                if (State.Since < Locks && one.Room == feet.At.Room && prey[State.Prey].IsLoose) State.Aim = WalksTo(Leads);
                feet.Face(State.Aim.At);
                feet.Rest(delta);
                if (State.Since >= Strikes && !isDone) Crush(HurlWide);
                if (State.Since >= Hurled) EndTrick();
                break;
            case LordMood.Brings:
                feet.Face(State.Aim.At);
                feet.Rest(delta);
                if (State.Since >= Cracks && !isDone) Crush(BringWide);
                if (State.Since >= Brought) EndTrick();
                break;
            case LordMood.Hushes: Hushes(delta); break;
            case LordMood.Climbs: Climbs(delta); break;
            case LordMood.Blocks: Blocks(delta); break;
            case LordMood.Pinned:
                if (State.Since < Falls) feet.Go(noise, 6f, delta);
                else feet.Rest(delta);
                if (State.Since >= busy) Hunt();
                break;
            case LordMood.Picks:
                if (arrived < 0f && (feet.Go(noise, Mathf.Max(2.5f, Pace), delta) || IsBy(noise, 0.7f))) arrived = State.Since;
                else feet.Rest(delta);
                if (arrived >= 0f && State.Since - arrived > busy || State.Since > busy + 4f) Hunt();
                break;
        }
    }

    // It comes down there. Whoever stands under it is hurt and lets go, but stays on his feet. Nobody dies of it: that he does with his own hands.
    void Crush(float wide)
    {
        isDone = true;
        for (int i = 0; i < 4; i++)
        {
            if (!prey[i].IsLoose || IsDown(i) || struck[i] > 0f || prey[i].At.Room != State.Aim.Room || (prey[i].At.At - State.Aim.At).magnitude > wide) continue;
            struck[i] = HitAgain;
            State.Hits[i]++;
            if (prey[i].Carries) Dropped();
            State.Catches[i] = Mathf.Min(State.Catches[i] + 1, State.Lives - 1);
        }
    }

    void Hushes(float delta)
    {
        feet.Rest(delta);
        if (State.Since < Listens) return;
        for (int i = 0; i < 4; i++)
        {
            if (!MayHunt(i) || feet.Far(prey[i].At) > HearsFar) continue;
            bool isHeard = prey[i].Loudness > Whisper || prey[i].Speed > Creeps && !prey[i].IsLow;
            listened[i] = isHeard ? listened[i] + delta : Mathf.Max(0f, listened[i] - delta);
            if (listened[i] < Certain) continue;
            EndTrick();
            (State.Prey, rush, untilGrab, untilChoose, warm) = (i, RushLasts, 0f, RushLasts, 2f);
            return;
        }
        if (State.Since < Heard) return;
        // Nothing. Then it was over there.
        EndTrick();
        (noise, deaf) = (Elsewhere(), Deaf);
        Enter(LordMood.Looks);
        State.Since = Looks - Searches;
    }

    // A place in this room, as far as possible from everybody.
    RoomSpot Elsewhere()
    {
        world.Size(feet.At.Room, out Vector3 low, out Vector3 high);
        RoomSpot best = feet.At;
        float most = 0f;
        for (int i = 0; i < 14; i++)
        {
            var at = new Vector3(Mathf.Lerp(low.x, high.x, (float)chance.NextDouble()), feet.At.At.y, Mathf.Lerp(low.z, high.z, (float)chance.NextDouble()));
            if (!world.Ground(feet.At.Room).Stands(at, 0.35f, out Vector3 floor) || Mathf.Abs(floor.y - feet.At.At.y) > 0.5f) continue;
            float least = 8f;
            for (int k = 0; k < 4; k++) if (prey[k].IsLoose && prey[k].At.Room == feet.At.Room) least = Mathf.Min(least, (prey[k].At.At - floor).magnitude);
            if (least > most) (best, most) = (new RoomSpot(feet.At.Room, floor, feet.At.Turn), least);
        }
        return best;
    }

    // Straight over the walls and doors, from doorway to doorway.
    void PlanOver(RoomSpot to)
    {
        over.Clear();
        over.Add(feet.At);
        length = 0f;
        foreach ((int room, int port) in world.Way(feet.At.Room, to.Room))
        {
            Vector3 hole = world.Ground(room).Ports[port];
            length += (hole - over[over.Count - 1].At).magnitude;
            over.Add(new RoomSpot(room, hole));
            int next = world.Behind(room, port, out int own);
            over.Add(new RoomSpot(next, world.Ground(next).Ports[own]));
        }
        length += (to.At - over[over.Count - 1].At).magnitude;
        over.Add(to);
        State.Lasts = Up + Mathf.Max(1f, length / Overhead) + Down;
    }

    void Climbs(float delta)
    {
        float lands = State.Lasts - Down;
        if (State.Since > Up && State.Since < lands) feet.Put(OverAt(Mathf.Clamp01((State.Since - Up) / (lands - Up)) * length));
        else if (State.Since >= lands) feet.Put(State.Aim);
        if (State.Since < State.Lasts) return;
        if (isLeaving) EndTrick();
        else
        {
            (driven, untilGrab) = (0f, 0f);
            Enter(LordMood.Blocks);
        }
    }

    RoomSpot OverAt(float gone)
    {
        for (int i = 0; i + 1 < over.Count; i++)
        {
            if (over[i].Room != over[i + 1].Room) continue;
            float part = (over[i + 1].At - over[i].At).magnitude;
            if (gone <= part) return new RoomSpot(over[i].Room, Vector3.Lerp(over[i].At, over[i + 1].At, part < 0.01f ? 1f : gone / part), State.At.Turn);
            gone -= part;
        }
        return State.Aim;
    }

    // Arms wide in the doorway. Whoever comes near he takes; light in his eyes, a voice, a noise or money and he is gone again, over their heads and behind them.
    void Blocks(float delta)
    {
        feet.Rest(delta);
        untilLook -= delta;
        for (int i = 0; i < 4; i++)
        {
            if (!MayHunt(i)) continue;
            if (prey[i].Dazzles) driven += delta * 1.7f;
            if (prey[i].Loudness > Shouts && feet.Far(prey[i].At) < DrivenFrom) driven += delta * 1.5f;
            if (driven < 1f && MayGrab(i) && IsBy(prey[i].At, Grab))
            {
                EndTrick();
                Enter(LordMood.Grabs);
                State.Prey = i;
                return;
            }
        }
        if (driven >= 1f) Leave();
        else if (State.Since >= Waits) EndTrick();
        else if (untilLook <= 0f)
        {
            untilLook = LooksAgain;
            if (IsPassed()) EndTrick();
        }
    }

    // Everybody is through already.
    bool IsPassed()
    {
        for (int i = 0; i < 4; i++) if (prey[i].IsLoose && (prey[i].At.Room == State.At.Room || world.Way(prey[i].At.Room, front.Room).Exists(step => step.room == State.At.Room))) return false;
        return true;
    }

    void Leave()
    {
        RoomSpot who = Nearest() is int near and >= 0 ? prey[near].At : feet.At, to = home;
        List<(int room, int port)> back = world.Way(who.Room, home.Room);
        if (back.Count > 0)
        {
            NpcGround ground = world.Ground(who.Room);
            Vector3 outwards = ground.PortsOut[back[0].port];
            to = new RoomSpot(who.Room, ground.Ports[back[0].port] - outwards * 1.1f, Mathf.Atan2(-outwards.x, -outwards.z) * Mathf.Rad2Deg);
        }
        Enter(LordMood.Climbs);
        (State.Aim, isLeaving) = (to, true);
        PlanOver(to);
    }

    // ---- What happens to him

    // Something heavy falls on him there. False when he is not to be hit now.
    public bool Pin(RoomSpot at, float seconds)
    {
        if (State.Mood is LordMood.Away or LordMood.Wakes or LordMood.Throws or LordMood.Beheads or LordMood.Climbs or LordMood.Pinned || at.Room != feet.At.Room) return false;
        if (State.Mood == LordMood.Carries) Dropped();
        Enter(LordMood.Pinned);
        (noise, busy, State.Lasts, warm, State.Aim) = (at, seconds, seconds, 0f, at);
        return true;
    }

    // Money on the floor. He counts every coin, but the next time he is quicker.
    public bool Coins(RoomSpot at)
    {
        if (State.Mood is not (LordMood.Hunts or LordMood.Looks or LordMood.Blocks or LordMood.Hushes or LordMood.Bends) || feet.Far(at) > Farthest) return false;
        Enter(LordMood.Picks);
        (noise, busy, arrived, warm, State.Aim) = (at, picks[Mathf.Min(State.Picked, picks.Length - 1)], -1f, 0f, at);
        State.Picked++;
        return true;
    }
}
