using System;
using System.Collections.Generic;
using UnityEngine;

public enum LordMood : byte { Away, Wakes, Hunts, Looks, Grabs, Throws, Bends, Carries, Reels, Beheads, Hurls, Brings, Hushes, Climbs, Blocks, Pinned, Picks }

[Serializable]
public class LordState
{
    public LordMood Mood;
    public RoomSpot At;
    // Seconds in this mood.
    public float Since;
    // Whom he goes for; -1 when that is the bomb or nobody.
    public int Prey = -1;
    public bool IsAtDoor, IsDazzled;
    // By body. Seconds until he stands again, the last ones are for getting up; how often he was caught; and only going up: how often he was thrown, and where he lands.
    public float[] Down = new float[4];
    public int[] Catches = new int[4], Throws = new int[4];
    public RoomSpot[] Lands = new RoomSpot[4];
    // Whom he killed for good, in that order.
    public List<int> Heads = new List<int>();
    // Where what he throws or pulls down lands, which doorway he goes to, and where the coins lie.
    public RoomSpot Aim;
    // Only going up: every trick he does, how often each body was hit by one, and how often he fell for coins.
    public int Tricks, Picked;
    public int[] Hits = new int[4];
    // Of the way over the ceiling and of lying under something: how long it takes, in seconds.
    public float Lasts;
    // From 0 to 1, with every head on his belt and when it takes long.
    public float Fury;
    // How often he has to hurt the same one until he kills him.
    public int Lives = 3;
}

public struct LordPrey
{
    // Alive and able to walk, apart from lying down.
    public bool IsLoose;
    public RoomSpot At;
    // Has the bomb in his hands.
    public bool Carries;
    // The voice from 0 to 1, and a torch that shines in his face.
    public float Loudness;
    public bool Dazzles;
    // Metres a second, and on his knees: how well he hears him in the dark.
    public float Speed;
    public bool IsLow;
}

public enum LordBomb : byte { None, Lies, Carried, Stolen, Burns }

// The last chase, without anything of a scene, so that thousands of them can be tried outside Unity (AgentScripts/chase-sim.sh). Only runs where it is decided.
// What he does besides running and grabbing is in LordTricks.
// He goes for whoever is nearest. Who carries the bomb seems nearer than he is, and who shouts even more: that is how friends draw him away. With the bomb in his arms he hurts nobody.
public partial class LordRules
{
    // Seconds. How long he shows himself before he comes, lifts and throws, bends for the bomb, looks where something fell, and is deaf after that.
    public const float Wakes = 4f, Reaches = 1f, Misses = 2.1f, Bends = 1.4f, Looks = 4.5f, Deaf = 20f;
    // Until he reaches he only comes nearer this long.
    const float Follows = 0.6f;
    // Of whoever he throws: in the air, on the floor, getting up, how long a friend pulls, and how long at least between two throws of the same one.
    public const float Flies = 0.9f, Lies = 2.4f, Rises = 1.3f, PullsUp = 1f, Thrown = 3.5f;
    // The last time: when he has the head, when it hangs on his belt, and how long he stands there.
    public const float Pulls = Flies, Hangs = 2.3f, Stands = 3.2f;
    // How often he hurts somebody until he kills him. One less with every head on his belt: then he wants the others too.
    const int Lives = 3;
    // Metres.
    const float Grab = 1.6f, Holds = 2.1f, High = 1.7f, AtBomb = 1f, KeepsOff = 5f, Looms = 3f;
    // So many metres nearer it seems to him.
    const float Bomb = 6f, Shout = 9f, Same = 2f;
    const float Shouts = 0.45f, Remembers = 2f;
    // Whoever only draws him away has him for so long, and then not again for a while.
    const float Bored = 12f, BoredMetres = 15f;
    const float Dazzled = 2.5f, NotDazzled = 12f, DazzledPace = 0.3f, Slowest = 2.4f, Grabbing = 3.6f, Dragged = 0.25f, Chooses = 0.5f;
    // Seconds: how far he takes the bomb, until he wants it again, and between two times that he reaches for anybody.
    const float Takes = 5f, StealsAgain = 28f;
    // Of the fury: what it is at least once they are in the hall with it, when he loses his patience and how long that goes on, and how much faster he gets by it.
    const float InFront = 0.1f, Patience = 150f, Boils = 100f, Faster = 0.3f, Rages = 4f;
    // Further away than this he comes much faster: he is never long out of sight.
    const float FarOff = 13f, FromFar = 1.45f;

    // For one to four who still live: his fastest, how many seconds until he is that fast again after a stop, how long he reels when the bomb is torn from him, how fast he goes with it, how long a shut door holds him, how long he needs to throw somebody, how long he lets himself be drawn away, how long he leaves somebody alone who stands again, how long before he throws the same one again, how angry a head makes him, and how long between two grabs.
    static readonly float[] fast = { 4.2f, 4.5f, 4.9f, 5.2f }, warmsUp = { 2.6f, 2.2f, 2f, 1.8f }, reels = { 5f, 2.8f, 1.5f, 1.5f }, hauls = { 1.7f, 2f, 2.3f, 2.6f }, doorHolds = { 4f, 3.5f, 3f, 2.6f }, throwing = { 1.6f, 1.4f, 1.2f, 1.1f }, patience = { 7f, 5.5f, 4.5f, 4f }, spares = { 5f, 5f, 4f, 4f }, again = { 35f, 38f, 32f, 29f }, perHead = { 0f, 1f, 1f, 1f }, grabsAgain = { 8f, 6.5f, 3f, 3f };

    public readonly LordState State;
    public Action Dropped, Stole;
    public Action<int> Killed;

    readonly IHunterWorld world;
    readonly LordWay feet;
    readonly bool[] doomed = new bool[4];
    readonly float[] spared = new float[4], bored = new float[4], loud = new float[4], pulled = new float[4];
    LordPrey[] prey = new LordPrey[4];
    LordBomb bomb;
    RoomSpot bombAt, home, front, noise;
    // How long he goes on without a stop, and how long after the same one.
    float warm, after, deaf, dazzled, untilChoose, busy, untilGrab, untilSteal, clock;
    int players = 1, began = 1;

    public int Stuck => feet.Stuck;
    public float Fast => fast[players - 1] * (1f + Faster * State.Fury) * (rush > 0f ? Rushes : 1f);

    public LordRules(IHunterWorld world, LordState state, int seed) => (this.world, State, feet, chance) = (world, state, new LordWay(world), new System.Random(seed));

    // Here he stands, there he brings the bomb back to, and there they want to go with it.
    public void Begin(RoomSpot at, RoomSpot home, RoomSpot front)
    {
        feet.Put(at);
        (State.At, this.home, this.front) = (at, home, front);
        for (int i = 0; i < 4; i++) (State.Down[i], State.Catches[i], spared[i], bored[i], loud[i], pulled[i]) = (0f, 0, 0f, 0f, 0f, 0f);
        (warm, after, deaf, dazzled, untilGrab, untilSteal, clock) = (0f, 0f, 0f, 0f, 0f, 0f, 0f);
        (State.Fury, State.Picked) = (0f, 0);
        State.Heads.Clear();
        Array.Clear(doomed, 0, 4);
        Enter(LordMood.Wakes);
        ForgetTricks();
    }

    // Nobody dies any more, also not whoever was just thrown for the last time.
    public void End()
    {
        for (int i = 0; i < 4; i++) State.Down[i] = 0f;
        Enter(LordMood.Away);
    }

    void Enter(LordMood mood)
    {
        // However it ended: also when a horn, coins or a cabinet came in between.
        if (IsTrick(State.Mood) && !IsTrick(mood)) untilTrick = tricksAgain[players - 1] * (0.8f + 0.5f * (float)chance.NextDouble());
        (State.Mood, State.Since, State.IsAtDoor) = (mood, 0f, false);
        if (mood is not (LordMood.Hunts or LordMood.Grabs or LordMood.Throws or LordMood.Beheads or LordMood.Hurls or LordMood.Brings)) State.Prey = -1;
        feet.Stop();
    }

    // ---- What players do to him

    // Something fell or rang there. Only when he hunts, and not again and again.
    public void Noise(RoomSpot at, float reach)
    {
        if (State.Mood == LordMood.Blocks && feet.Far(at) < reach) driven = 1f;
        if (State.Mood != LordMood.Hunts || deaf > 0f || feet.Far(at) > reach) return;
        (noise, deaf) = (at, Deaf);
        Enter(LordMood.Looks);
    }

    // A broom, a horn, a flash or a rope. What he holds he lets go.
    public void Daze(float seconds)
    {
        if (State.Mood is LordMood.Away or LordMood.Wakes or LordMood.Throws or LordMood.Beheads or LordMood.Climbs or LordMood.Pinned) return;
        if (State.Mood == LordMood.Reels && busy - State.Since >= seconds) return;
        if (State.Mood == LordMood.Carries) Dropped();
        Reel(seconds);
    }

    void Reel(float seconds)
    {
        Enter(LordMood.Reels);
        (busy, warm) = (seconds, 0f);
    }

    // A friend pulls at somebody on the floor.
    public void PullUp(int body, float seconds)
    {
        if (State.Down[body] <= Rises || State.Down[body] > Rises + Lies || doomed[body]) return;
        if ((pulled[body] += seconds) < PullsUp) return;
        State.Down[body] = Rises;
    }

    public bool IsDown(int body) => State.Down[body] > 0f;

    // ---- Every moment

    public void Step(float delta, LordPrey[] now, LordBomb bomb, RoomSpot bombAt, bool isPulled)
    {
        if (State.Mood == LordMood.Away) return;
        (prey, this.bomb, this.bombAt) = (now, bomb, bombAt);
        players = 0;
        for (int i = 0; i < 4; i++) if (prey[i].IsLoose) players++;
        players = Mathf.Max(1, players);
        feet.DoorHolds = State.Mood == LordMood.Carries ? 0.4f : doorHolds[players - 1];
        if (State.Mood == LordMood.Wakes) (began, State.Lives) = (players, Lives);
        State.Since += delta;
        clock += delta;
        State.Fury = Mathf.Clamp01(Mathf.Max(State.Heads.Count * perHead[began - 1], bomb == LordBomb.Carried && bombAt.Room == front.Room ? InFront : 0f) + Mathf.Max(0f, clock - Patience) / Boils);
        Count(delta);
        CountTricks(delta);
        Dazzle(delta);
        // Whoever pulled it loose gets time to go; also when he was hit in the same moment.
        if (State.Mood == LordMood.Carries && bomb != LordBomb.Stolen) Reel(reels[began - 1]);
        Act(delta, isPulled);
        State.At = feet.At;
        State.IsAtDoor = feet.IsAtDoor;
    }

    void Count(float delta)
    {
        (deaf, untilGrab, untilSteal) = (deaf - delta, untilGrab - delta, untilSteal - delta);
        for (int i = 0; i < 4; i++)
        {
            (spared[i], bored[i], loud[i]) = (spared[i] - delta, bored[i] - delta, prey[i].Loudness > Shouts ? Remembers : loud[i] - delta);
            // Dead, or he left.
            if (!prey[i].IsLoose) State.Down[i] = 0f;
            if (State.Down[i] <= 0f) continue;
            State.Down[i] = Mathf.Max(0f, State.Down[i] - delta);
            if (doomed[i] && State.Down[i] <= Rises + Lies)
            {
                // Down stays until he is really gone, so that he does not stand up for one frame.
                State.Heads.Add(i);
                State.Lives = Mathf.Max(1, Lives - State.Heads.Count);
                Killed(i);
            }
            else if (State.Down[i] == 0f) (rests[i], pulled[i]) = (spares[players - 1], 0f);
        }
    }

    void Dazzle(float delta)
    {
        dazzled -= delta;
        bool isShone = false;
        for (int i = 0; i < 4; i++) isShone |= prey[i].Dazzles && prey[i].IsLoose && !IsDown(i);
        if (isShone && dazzled <= -NotDazzled) dazzled = Dazzled;
        State.IsDazzled = dazzled > 0f;
    }

    // How much less time he leaves them.
    float Rage => 1f + Rages * State.Fury;

    // From a walk to as fast as he can.
    float Pace => Mathf.Lerp(Slowest, Fast, warm / warmsUp[players - 1]) * (State.IsDazzled ? DazzledPace : 1f);

    void Act(float delta, bool isPulled)
    {
        switch (State.Mood)
        {
            case LordMood.Wakes:
                Rest(delta, Nearest());
                if (State.Since >= Wakes) Hunt();
                break;
            case LordMood.Hunts: Hunts(delta); break;
            case LordMood.Looks:
                if (feet.Go(noise, Pace, delta) && State.Since < Looks) feet.Face(noise.At);
                if (State.Since >= Looks) Hunt();
                break;
            case LordMood.Grabs: Grabs(delta); break;
            case LordMood.Throws:
                feet.Rest(delta);
                if (State.Since >= throwing[players - 1]) Hunt();
                break;
            case LordMood.Beheads:
                feet.Rest(delta);
                if (State.Since >= Stands) Hunt();
                break;
            case LordMood.Bends:
                feet.Face(bombAt.At);
                feet.Rest(delta);
                if (bomb != LordBomb.Lies) Hunt();
                else if (!State.IsDazzled && State.Since >= Bends)
                {
                    Enter(LordMood.Carries);
                    Stole();
                }
                break;
            case LordMood.Carries: Carries(delta, isPulled); break;
            case LordMood.Reels:
                feet.Rest(delta);
                if (State.Since >= busy) Hunt();
                break;
            default: Trick(delta); break;
        }
    }

    void Rest(float delta, int looksAt)
    {
        if (looksAt >= 0 && prey[looksAt].At.Room == feet.At.Room) feet.Face(prey[looksAt].At.At);
        feet.Rest(delta);
    }

    void Hunt()
    {
        Enter(LordMood.Hunts);
        (after, untilChoose) = (0f, 0f);
    }

    int Nearest()
    {
        int best = -1;
        for (int i = 0; i < 4; i++) if (prey[i].IsLoose && (best < 0 || feet.Far(prey[i].At) < feet.Far(prey[best].At))) best = i;
        return best;
    }

    // Once the bomb hangs on the door it is over: nobody is hurt any more.
    bool MayHunt(int body) => bomb != LordBomb.Burns && prey[body].IsLoose && !IsDown(body) && rests[body] <= 0f;
    // Whoever was just thrown he only comes after with something else than his hands.
    bool MayGrab(int body) => MayHunt(body) && spared[body] <= 0f && untilGrab <= 0f && !State.IsDazzled;

    // The bomb lies there for him to take. In the room where he brings it he only keeps watch.
    bool WantsBomb => bomb == LordBomb.Lies && bombAt.Room != home.Room && untilSteal <= 0f;

    // Whom he goes for: -1 is the bomb, -2 is nobody.
    int Choose()
    {
        int best = -2;
        float least = float.PositiveInfinity;
        if (WantsBomb) (best, least) = (-1, feet.Far(bombAt) - Bomb);
        for (int i = 0; i < 4; i++)
        {
            if (!MayHunt(i)) continue;
            float far = feet.Far(prey[i].At) - (prey[i].Carries ? Bomb : 0f) - (loud[i] > 0f ? Shout : 0f) - (State.Prey == i ? Same : 0f) + (bored[i] > 0f && !prey[i].Carries ? BoredMetres : 0f);
            if (far < least) (best, least) = (i, far);
        }
        return best;
    }

    void Hunts(float delta)
    {
        warm += delta;
        untilChoose -= delta;
        if (untilChoose <= 0f)
        {
            int before = State.Prey, next = Choose();
            untilChoose = Chooses;
            if (next != before) after = 0f;
            State.Prey = Mathf.Max(next, -1);
            isIdle = next == -2;
        }
        if (isIdle)
        {
            Lurk(delta);
            return;
        }
        if (State.Prey < 0)
        {
            if (!WantsBomb) untilChoose = 0f;
            else if (IsBy(bombAt, AtBomb)) Enter(LordMood.Bends);
            else if (feet.Go(bombAt, Pace, delta) && IsBy(bombAt, AtBomb * 2f)) Enter(LordMood.Bends);
            return;
        }
        LordPrey one = prey[State.Prey];
        if (!MayHunt(State.Prey))
        {
            untilChoose = 0f;
            return;
        }
        after += delta;
        if (after > patience[players - 1] && !one.Carries && bomb is LordBomb.Carried or LordBomb.Lies)
        {
            (bored[State.Prey], after, untilChoose) = (Bored, 0f, 0f);
            if (Choose() == State.Prey) bored[State.Prey] = 0f;
        }
        if (untilTrick <= 0f && rush <= 0f && BeginTrick()) return;
        if (MayGrab(State.Prey) && IsBy(one.At, Grab)) Enter(LordMood.Grabs);
        // Right behind them, until he may take hold of somebody again.
        else if (!MayGrab(State.Prey) && one.At.Room == feet.At.Room && feet.Far(one.At) < Looms) Rest(delta, State.Prey);
        else feet.Go(one.At, feet.Far(one.At) > FarOff ? Fast * FromFar : Pace, delta);
    }

    bool isIdle;

    // Everybody he could take lies on the floor or has only just got up: he comes no nearer than this, so that they can go.
    void Lurk(float delta)
    {
        int near = Nearest();
        if (near < 0 || feet.Far(prey[near].At) < KeepsOff) Rest(delta, near);
        else feet.Go(prey[near].At, Slowest, delta);
    }

    bool IsBy(RoomSpot spot, float reach) => feet.Far(spot) < reach + Mathf.Abs(HighOf(spot)) * 0.4f && Mathf.Abs(HighOf(spot)) < High && feet.IsOpenTo(spot.Room);
    float HighOf(RoomSpot spot) => spot.Room == feet.At.Room ? spot.At.y - feet.At.At.y : 0f;

    // He growls, his arms come up and he stands: whoever runs gets out from under it, whoever walks on with the bomb does not. After a miss he has to find his balance.
    void Grabs(float delta)
    {
        int body = State.Prey;
        bool isBefore = State.Since < Reaches;
        if (State.Since < Follows && MayHunt(body)) feet.Go(prey[body].At, Mathf.Min(Grabbing, Pace), delta);
        else Rest(delta, body);
        if (isBefore) return;
        if (State.Since - delta < Reaches && MayHunt(body) && IsBy(prey[body].At, Holds))
        {
            for (int i = 0; i < 4; i++) if (i != body && MayHunt(i) && spared[i] <= 0f && IsBy(prey[i].At, Holds)) Sweep(i);
            Throw(body);
            return;
        }
        if (State.Since < Misses) return;
        (warm, untilGrab, rush) = (0f, grabsAgain[players - 1] / Rage, 0f);
        Hunt();
    }

    // His other arm: whoever stands too near goes along. That never kills.
    void Sweep(int body)
    {
        State.Catches[body] = Mathf.Min(State.Catches[body] + 1, State.Lives - 1);
        State.Throws[body]++;
        (State.Lands[body], State.Down[body], pulled[body], spared[body]) = (Landing(prey[body].At), Flies + Lies + Rises, 0f, again[players - 1] / Rage);
        if (prey[body].Carries) Dropped();
    }

    void Throw(int body)
    {
        State.Catches[body]++;
        State.Throws[body]++;
        // The last time he keeps what he has: down it goes, at his feet.
        bool isLast = doomed[body] = State.Catches[body] >= State.Lives;
        (State.Lands[body], State.Down[body], pulled[body], spared[body]) = (isLast ? prey[body].At : Landing(prey[body].At), Flies + Lies + Rises, 0f, again[players - 1] / Rage);
        if (prey[body].Carries) Dropped();
        Enter(isLast ? LordMood.Beheads : LordMood.Throws);
        (State.Prey, warm, untilGrab, rush) = (body, 0f, grabsAgain[players - 1] / Rage, 0f);
        feet.Face(State.Lands[body].At);
    }

    // As far as there is floor to lie on without anything in between, away from him or else aside.
    RoomSpot Landing(RoomSpot from)
    {
        NpcGround ground = world.Ground(from.Room);
        Vector3 away = from.Room == feet.At.Room ? from.At - feet.At.At : Quaternion.Euler(0f, from.Turn, 0f) * Vector3.back;
        away = new Vector3(away.x, 0f, away.z).normalized;
        if (away.sqrMagnitude < 0.5f) away = Vector3.forward;
        (Vector3 at, float far) best = (from.At, 0f);
        for (int i = 0; i < 9; i++)
        {
            Vector3 way = Quaternion.Euler(0f, (i + 1) / 2 * (i % 2 == 0 ? 25f : -25f), 0f) * away, at = from.At;
            float far = 0f;
            while (far < Thrown && ground.Stands(at + way * 0.25f, 0.35f, out Vector3 floor) && Mathf.Abs(floor.y - at.y) < 0.4f) (at, far) = (floor, far + 0.25f);
            // Straight ahead looks best.
            if (far - i * 0.3f > best.far) best = (at, far - i * 0.3f);
        }
        return new RoomSpot(from.Room, best.at, Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg + 180f);
    }

    // Only a few metres back, and then he wants them again.
    void Carries(float delta, bool isPulled)
    {
        // The word that he has it comes a moment later.
        if (State.Since < 0.2f) return;
        bool isHome = feet.Go(home, isPulled ? Dragged : State.IsDazzled ? Dragged : hauls[players - 1], delta) && IsBy(home, AtBomb * 2f);
        untilSteal = StealsAgain / Rage;
        if (!isHome && (isPulled || State.Since < Takes)) return;
        Dropped();
        Hunt();
    }
}
