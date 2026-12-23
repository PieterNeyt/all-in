using System;
using System.Collections.Generic;
using UnityEngine;

// Don't look away: all rules, without anything of a scene, so that it can also be played a thousand times outside Unity.
// Runs only on the computer that decides. Player 0 is the IT nerd, player 1 the big one.

public enum HuntPhase : byte { Ready, Playing, Caught, Over }
public enum HuntEnd : byte { None, Free, Midnight, Twice, Forgotten }
public enum HuntItem : byte { None, Candle, Camera, Bell }
public enum HouseRule : byte { None, Running, Looking, Jumping, Still, Pulling, Ringing, Crouching, Candle }
public enum HuntUse : byte { None, Key, Lock, Friend, Item, DeskBell }
// The rules of the house first, in the same order.
public enum HuntSay : byte { Welcome, Running, Looking, Jumping, Still, Pulling, Ringing, Crouching, Candle, Broken, Caught, Hung, Freed, Key, LastKey, Flash, Bell, Free, Midnight, Twice, Forgotten }
public enum HuntKind : byte { High, Low, Held }
// The one thing that is different this round: portraits upside down, no light on the left, the things on the tables changed places, he begins below, or everything burns green.
public enum HuntChange : byte { UpsideDown, DarkSide, Swapped, Below, Green }

// What a computer knows about a body at this moment.
public struct HuntBody
{
    public Vector3 Place, Eye, Look;
    public bool IsLow, InAir;
}

// What a player wants. The counts only go up, so nothing gets lost on the way and nothing happens twice.
public struct HuntWish
{
    // Portrait and Glows only count for whoever hangs on the hook.
    public bool Use, Glows;
    public byte Portrait, Blinks, Items, Starts, Rattles;
}

public struct HuntPlayer
{
    // Dry goes from 0 to 1; Shut is how long the eyes stay shut.
    public float Dry, Shut, Progress, Watched;
    public HuntItem Item;
    public HuntUse Doing;
    public byte Which;
    public short Blinks, Noises, Broken, Keys, Caught;
}

public struct HuntThing
{
    public Vector3 Place;
    // -1: lies there.
    public sbyte Holder;
}

// Everything another computer has to know. The counts go up; every computer shows what is new.
public struct HuntState
{
    public HuntPhase Phase;
    public HuntEnd End;
    public HouseRule Rule;
    public HuntSay Say;
    public uint Seed;
    public float Left, Out, Frozen, Grab, HungLeft, Burns, RingsIn, RingsFor, RattleIn;
    public int Round, Points;
    public Vector3 HostAt;
    public float HostTurn;
    // Found has a bit for every one of the five.
    public byte Hour, Pose, Found, Locks, Shots, Catches, Stars, Variant;
    public byte Said, Strokes, Flashes, Rings, Broken, Grabs, Rattles, Portrait;
    public sbyte Hung, Taken;
    public bool IsLit, IsEating, IsAlert, HasRung, IsGlowing;
    public HuntPlayer Nerd, Big;
    public HuntThing Candle, Camera, Bell;
}

public readonly struct HuntSpot
{
    public readonly Vector3 Place;
    public readonly HuntKind Kind;
    // Hold is what the first of the two does.
    public readonly string Clue, Hold;
    public HuntSpot(HuntKind kind, float x, float y, float z, string clue, string hold = null) => (Kind, Place, Clue, Hold) = (kind, new Vector3(x, y, z), clue, hold);
}

// What the rules ask of the hall.
public interface IHuntWorld
{
    // The heights of everything you could stand on, there.
    void Floors(float x, float z, List<float> heights);
    bool HasRoom(Vector3 place);
    bool IsClear(Vector3 from, Vector3 to);
    // Whether this player could see the host if he stood there, with open eyes and in the light.
    bool Sees(int player, Vector3 place);
}

public struct HuntChance
{
    uint now;
    public HuntChance(uint seed) => now = seed * 2654435761u | 1u;

    public uint Next()
    {
        now ^= now << 13;
        now ^= now >> 17;
        now ^= now << 5;
        return now;
    }

    // From the high bits, because the low ones of neighbouring seeds look alike.
    public int Below(int count) => (int)((ulong)Next() * (ulong)count >> 32);
    public float Between(float a, float b) => a + (b - a) * (Next() / 4294967295f);
}

// Where one can walk, in cells of 0.75 m on every floor. Made once.
public class HuntGround
{
    const float Cell = 0.75f, Climb = 0.72f, Left = -12.75f, Front = 0.75f;
    const int Wide = 35, Deep = 36;

    readonly List<Vector3> places = new List<Vector3>();
    readonly List<int>[] columns = new List<int>[Wide * Deep];
    readonly int[][] beside;
    readonly float[] far;
    readonly bool[] isWaiting;
    readonly Queue<int> waiting = new Queue<int>();
    int goal = -1;

    public HuntGround(IHuntWorld world, Vector3 start)
    {
        var all = new List<Vector3>();
        var cells = new List<int>[Wide * Deep];
        var heights = new List<float>();
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = new List<int>();
            float x = Left + i % Wide * Cell, z = Front + i / Wide * Cell;
            heights.Clear();
            world.Floors(x, z, heights);
            foreach (float y in heights)
            {
                if (!world.HasRoom(new Vector3(x, y, z))) continue;
                cells[i].Add(all.Count);
                all.Add(new Vector3(x, y, z));
            }
        }
        var ways = new List<int>[all.Count];
        for (int i = 0; i < ways.Length; i++) ways[i] = new List<int>();
        for (int i = 0; i < cells.Length; i++)
            foreach ((int right, int ahead) in new[] { (1, 0), (0, 1), (1, 1), (-1, 1) })
            {
                int column = i % Wide + right, row = i / Wide + ahead;
                if (column < 0 || column >= Wide || row >= Deep) continue;
                foreach (int a in cells[i])
                    foreach (int b in cells[row * Wide + column])
                    {
                        if (Mathf.Abs(all[a].y - all[b].y) > Climb || !world.IsClear(all[a], all[b])) continue;
                        ways[a].Add(b);
                        ways[b].Add(a);
                    }
            }

        // Only what can be reached from the front door counts.
        int first = 0;
        for (int i = 1; i < all.Count; i++) if ((all[i] - start).sqrMagnitude < (all[first] - start).sqrMagnitude) first = i;
        var number = new Dictionary<int, int> { [first] = 0 };
        var order = new List<int> { first };
        for (int i = 0; i < order.Count; i++)
            foreach (int next in ways[order[i]])
                if (!number.ContainsKey(next))
                {
                    number[next] = order.Count;
                    order.Add(next);
                }
        beside = new int[order.Count][];
        for (int i = 0; i < columns.Length; i++) columns[i] = new List<int>();
        for (int i = 0; i < order.Count; i++)
        {
            Vector3 place = all[order[i]];
            places.Add(place);
            beside[i] = ways[order[i]].ConvertAll(n => number[n]).ToArray();
            columns[Mathf.RoundToInt((place.z - Front) / Cell) * Wide + Mathf.RoundToInt((place.x - Left) / Cell)].Add(i);
        }
        (far, isWaiting) = (new float[order.Count], new bool[order.Count]);
    }

    public int Count => places.Count;
    public Vector3 this[int cell] => places[cell];

    public int At(Vector3 place)
    {
        int column = Mathf.RoundToInt((place.x - Left) / Cell), row = Mathf.RoundToInt((place.z - Front) / Cell), best = -1;
        float nearest = float.PositiveInfinity;
        for (int around = 1; best < 0; around += 2)
        {
            if (around > Deep) throw new InvalidOperationException($"No floor anywhere near {place}.");
            for (int r = Mathf.Max(0, row - around); r <= Mathf.Min(Deep - 1, row + around); r++)
                for (int c = Mathf.Max(0, column - around); c <= Mathf.Min(Wide - 1, column + around); c++)
                    foreach (int cell in columns[r * Wide + c])
                    {
                        Vector3 way = places[cell] - place;
                        // The floor above you is not near, however close it is on the map.
                        if (Mathf.Abs(way.y) > 1.5f) continue;
                        float size = way.sqrMagnitude;
                        if (size < nearest) (nearest, best) = (size, cell);
                    }
        }
        return best;
    }

    // How far to walk from every cell to the goal.
    public void Measure(int to)
    {
        if (to == goal) return;
        goal = to;
        for (int i = 0; i < far.Length; i++) far[i] = float.PositiveInfinity;
        far[to] = 0f;
        waiting.Enqueue(to);
        while (waiting.Count > 0)
        {
            int cell = waiting.Dequeue();
            isWaiting[cell] = false;
            foreach (int next in beside[cell])
            {
                float length = far[cell] + Vector3.Distance(places[cell], places[next]);
                if (length >= far[next] - 0.001f) continue;
                far[next] = length;
                if (isWaiting[next]) continue;
                isWaiting[next] = true;
                waiting.Enqueue(next);
            }
        }
    }

    public float Far(int cell) => far[cell];

    // One piece of the way to the goal that was measured last.
    public Vector3 Toward(Vector3 from, Vector3 to, float length)
    {
        int cell = At(from);
        while (length > 0f)
        {
            int next = cell;
            foreach (int other in beside[cell]) if (far[other] < far[next]) next = other;
            Vector3 aim = next == cell ? new Vector3(to.x, places[cell].y, to.z) : places[next];
            float way = Vector3.Distance(from, aim);
            if (way > length) return Vector3.MoveTowards(from, aim, length);
            (from, length) = (aim, length - way);
            if (next == cell) return from;
            cell = next;
        }
        return from;
    }
}

public class HuntRules
{
    public const int KeyCount = 5, Hours = 6, FirstHour = 18, AllShots = 3;
    public static float HourLength = 60f, OutTime = 2.2f, Penalty = 10f;
    public static float BlinkAfter = 10f, ForcedBlink = 0.6f, ChosenBlink = 0.22f, Tired = 0.2f;
    public static float Stroll = 1.3f, Hurry = 2.7f, PerHour = 0.07f, InTheDark = 1.8f, NoticesAt = 6f;
    public static float CatchAt = 0.9f, CatchTime = 0.45f, GrabTime = 2.4f, HangTime = 60f, RestTime = 5f, FreeTime = 3f;
    public static float CandleTime = 40f, CandleFar = 3.5f, FreezeTime = 4f, FlashFar = 14f, BellWait = 4f, BellTime = 9f;
    public static float TakeTime = 1.1f, LockTime = 1.3f, StillTime = 7f, EatTime = 7f, EatRest = 14f, RattleRest = 15f, RattleTime = 4f;
    const float Reach = 1.6f, WideReach = 2.4f, Narrow = 28f, Running = 3.1f;

    public static readonly Vector3 Door = new Vector3(0f, 1.2f, 0.25f), Hook = new Vector3(1.9f, 0f, 24.2f), DeskBell = new Vector3(-8.2f, 1.1f, 4.6f), HostStart = new Vector3(0f, 5.4f, 23.4f);
    public static readonly Vector3[] Starts = { new Vector3(-0.6f, 0f, 1.6f), new Vector3(0.6f, 0f, 1.6f) };

    // Where the painted eyes are, and which way they look out of the wall.
    public static readonly (Vector3 place, float turn)[] Portraits = { (new Vector3(-5.6f, 2.35f, 0.05f), 0f), (new Vector3(-12.95f, 2.65f, 3.6f), 90f), (new Vector3(12.95f, 2.65f, 3.6f), -90f), (new Vector3(12.95f, 2.2f, 17f), -90f) };
    static readonly Vector3 LeftTable = new Vector3(-8.35f, 0.7f, 17.1f), RightTable = new Vector3(9.4f, 0.7f, 3.3f), Desk = new Vector3(-8.2f, 1.13f, 6.3f), Foot = new Vector3(0f, 0f, 11.4f);

    const string Warm = "Up high, where it is warm.", Flowers = "Up high, where flowers used to be.", Numbers = "Up high, above a thing with numbers on it.", Heads = "Up high, where the heads are missing.",
        Chair = "Down low, below somebody's favourite chair.", Three = "Down low, where three can sit.", Laces = "Down low, in something with laces.", Plates = "Down low, below the good cabinet.",
        Cloth = "Behind cloth. One holds, one takes.", Lid = "Below a lid. One holds, one takes.", Glass = "Behind glass that ticks. One holds, one takes.";

    // Nineteen, as many as there are chairs at dinner.
    public static readonly HuntSpot[] Spots =
    {
        new HuntSpot(HuntKind.High, -12.65f, 2.3f, 6f, Warm), new HuntSpot(HuntKind.High, 12.65f, 2.3f, 12.6f, Warm),
        new HuntSpot(HuntKind.High, -12.6f, 2.14f, 3.1f, Flowers), new HuntSpot(HuntKind.High, 12.6f, 2.14f, 3.1f, Flowers),
        new HuntSpot(HuntKind.High, 12.55f, 2.48f, 14.6f, Numbers), new HuntSpot(HuntKind.High, -12.86f, 2.13f, 5.3f, Numbers),
        new HuntSpot(HuntKind.High, -0.95f, 2.03f, 26.68f, Heads),
        new HuntSpot(HuntKind.Low, -9.63f, 0.03f, 13.75f, Chair), new HuntSpot(HuntKind.Low, -9.63f, 0.03f, 16.25f, Chair), new HuntSpot(HuntKind.Low, 7.46f, 0.03f, 3.1f, Chair),
        new HuntSpot(HuntKind.Low, 8.85f, 0.03f, 5.9f, Three), new HuntSpot(HuntKind.Low, 0.6f, 0.2f, 22.75f, Laces),
        new HuntSpot(HuntKind.Low, -12.28f, 0.03f, 3.9f, Plates), new HuntSpot(HuntKind.Low, 12.28f, 0.03f, 3.9f, Plates),
        new HuntSpot(HuntKind.Held, 9.9f, 5.95f, 20.5f, Cloth, "hold the sheet up"), new HuntSpot(HuntKind.Held, 0.6f, 1.2f, 26.35f, Cloth, "hold the coats aside"),
        new HuntSpot(HuntKind.Held, -3.6f, 0.3f, 24f, Lid, "hold the hatch open"), new HuntSpot(HuntKind.Held, -3.45f, 1.33f, 26.2f, Lid, "hold the case open"),
        new HuntSpot(HuntKind.Held, 12.45f, 1.1f, 14.6f, Glass, "hold the little door open"),
    };

    public HuntState Now;
    public HuntSpot[] Keys { get; private set; }

    readonly IHuntWorld world;
    readonly HuntGround ground;
    HouseRule[] order;
    readonly HuntWish[] was = new HuntWish[2];
    readonly Vector3[] before = new Vector3[2];
    readonly float[] still = new float[2], pace = new float[2], sinceBreach = new float[2], offending = new float[2];
    readonly bool[] wasInAir = new bool[2];
    HuntBody[] bodies;
    HuntChance chance;
    Vector3 heard, stroll;
    float alert, behind, rest, untilStroll, untilMeal, meal, untilRule, sincePose, sinceMeasure;
    bool isKnown;

    public HuntRules(IHuntWorld world, HuntGround ground, uint seed)
    {
        (this.world, this.ground) = (world, ground);
        Begin(seed);
        Now.Phase = HuntPhase.Ready;
    }

    public static ref HuntPlayer Of(ref HuntState state, int player)
    {
        if (player == 0) return ref state.Nerd;
        return ref state.Big;
    }

    public static ref HuntThing Thing(ref HuntState state, HuntItem item)
    {
        if (item == HuntItem.Candle) return ref state.Candle;
        if (item == HuntItem.Camera) return ref state.Camera;
        return ref state.Bell;
    }

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // Two high, two low and one that needs both, never next to each other. The same on every computer.
    public static HuntSpot[] Choose(uint seed)
    {
        var chance = new HuntChance(seed);
        while (true)
        {
            var chosen = new List<HuntSpot>();
            foreach (HuntKind kind in new[] { HuntKind.High, HuntKind.High, HuntKind.Low, HuntKind.Low, HuntKind.Held })
            {
                HuntSpot[] left = Array.FindAll(Spots, s => s.Kind == kind && !chosen.Exists(c => Flat(c.Place, s.Place) < 4f || c.Clue == s.Clue));
                if (left.Length > 0) chosen.Add(left[chance.Below(left.Length)]);
            }
            if (chosen.Count == KeyCount) return chosen.ToArray();
        }
    }

    public static HuntChange ChangeOf(uint seed) => (HuntChange)new HuntChance(seed ^ 0x2f6e2b1u).Below(5);

    // Never twice the same evening: something else is changed, he asks something else first, and most keys lie elsewhere.
    uint Another()
    {
        while (true)
        {
            uint seed = chance.Next();
            HuntSpot[] keys = Choose(seed);
            int same = Array.FindAll(keys, k => Array.Exists(Keys, old => old.Place == k.Place)).Length;
            if (ChangeOf(seed) != ChangeOf(Now.Seed) && Order(seed)[1] != order[1] && same <= 2) return seed;
        }
    }

    public void Begin(uint seed)
    {
        HuntState last = Now;
        chance = new HuntChance(seed ^ 0x5bd1e995u);
        Keys = Choose(seed);
        order = Order(seed);
        HuntChange change = ChangeOf(seed);
        bool isSwapped = change == HuntChange.Swapped;
        Now = new HuntState
        {
            Phase = HuntPhase.Playing, Seed = seed, Round = last.Round + 1, Left = Hours * HourLength, HostAt = change == HuntChange.Below ? Foot : HostStart, HostTurn = 180f, Hung = -1, Taken = -1, Burns = CandleTime, Shots = AllShots,
            Said = last.Said, Strokes = last.Strokes, Flashes = last.Flashes, Rings = last.Rings, Broken = last.Broken, Grabs = last.Grabs, Rattles = last.Rattles,
            Candle = new HuntThing { Place = isSwapped ? RightTable : LeftTable, Holder = -1 },
            Camera = new HuntThing { Place = isSwapped ? Desk : RightTable, Holder = -1 },
            Bell = new HuntThing { Place = isSwapped ? LeftTable : Desk, Holder = -1 },
        };
        (alert, behind, rest, untilStroll, untilRule) = (0f, 0f, 6f, 0f, 0f);
        for (int i = 0; i < 2; i++) (still[i], pace[i], sinceBreach[i], offending[i], wasInAir[i]) = (0f, 0f, 9f, 0f, true);
        isKnown = false;
        Tell(HuntSay.Welcome);
    }

    // The first hour asks nothing, and nobody has to stop running before nine.
    static HouseRule[] Order(uint seed)
    {
        var chance = new HuntChance(seed ^ 0x71d67fffu);
        var order = new HouseRule[Hours];
        var left = new List<HouseRule>();
        for (var rule = HouseRule.Running; rule <= HouseRule.Candle; rule++) left.Add(rule);
        order[0] = HouseRule.None;
        for (int hour = 1; hour < Hours; hour++)
        {
            int which;
            do which = chance.Below(left.Count);
            while (left[which] == HouseRule.Running && hour < 3);
            order[hour] = left[which];
            left.RemoveAt(which);
        }
        return order;
    }

    void Tell(HuntSay what)
    {
        (Now.Say, Now.Variant) = (what, (byte)chance.Below(250));
        Now.Said++;
    }

    static bool IsNew(byte now, ref byte was)
    {
        // Somebody who comes in again starts counting from nothing.
        bool isNew = (byte)(now - was) is > 0 and < 128;
        was = now;
        return isNew;
    }

    public void Step(HuntBody[] bodies, HuntWish[] wishes, float delta)
    {
        if (delta <= 0f) return;
        this.bodies = bodies;
        bool wantsStart = IsNew(wishes[0].Starts, ref was[0].Starts) | IsNew(wishes[1].Starts, ref was[1].Starts);
        bool blinks0 = IsNew(wishes[0].Blinks, ref was[0].Blinks), blinks1 = IsNew(wishes[1].Blinks, ref was[1].Blinks);
        bool uses0 = IsNew(wishes[0].Items, ref was[0].Items), uses1 = IsNew(wishes[1].Items, ref was[1].Items);
        bool rattles0 = IsNew(wishes[0].Rattles, ref was[0].Rattles), rattles1 = IsNew(wishes[1].Rattles, ref was[1].Rattles);
        if (Now.Phase == HuntPhase.Ready || Now.Phase == HuntPhase.Over)
        {
            if (wantsStart) Begin(Another());
            return;
        }
        // In the first moment of a round everybody is still being put in place.
        if (!isKnown) for (int i = 0; i < 2; i++) before[i] = bodies[i].Place;
        isKnown = true;

        RunClock(delta);
        if (Now.Phase == HuntPhase.Over) return;
        RunEyes(0, blinks0, delta);
        RunEyes(1, blinks1, delta);
        for (int i = 0; i < 2; i++) Listen(i, delta);
        if (Now.Phase == HuntPhase.Caught)
        {
            Now.Grab -= delta;
            if (Now.Grab <= 0f) LetGo();
            return;
        }
        if (Now.Hung >= 0)
        {
            LookOut(wishes[Now.Hung], Now.Hung == 0 ? rattles0 : rattles1, delta);
            Now.HungLeft -= delta;
            if (Now.HungLeft <= 0f)
            {
                Finish(HuntEnd.Forgotten);
                return;
            }
        }
        for (int i = 0; i < 2; i++) Work(i, wishes[i].Use, delta);
        if (Now.Phase == HuntPhase.Over) return;
        if (uses0) UseItem(0);
        if (uses1) UseItem(1);
        RunItems(delta);
        MoveHost(delta);
    }

    // ---- The clock and the rules of the house

    void RunClock(float delta)
    {
        Now.Left -= delta;
        Now.Out = Mathf.Max(0f, Now.Out - delta);
        if (Now.Left <= 0f)
        {
            Now.Left = 0f;
            Finish(HuntEnd.Midnight);
            return;
        }
        int hour = Mathf.Min(Hours - 1, (int)(Hours - Now.Left / HourLength));
        if (hour > Now.Hour)
        {
            if (Now.Rule == HouseRule.Ringing && !Now.HasRung) Break(chance.Below(2));
            Now.Hour = (byte)hour;
            Now.Strokes++;
            Now.Out = OutTime;
            (Now.Rule, Now.HasRung, Now.IsEating) = (HouseRule.None, false, false);
            (Now.Nerd.Dry, Now.Big.Dry) = (0f, 0f);
            untilRule = OutTime + 0.8f;
        }
        if (Now.Rule == HouseRule.Looking) Eat(delta);
        if (untilRule <= 0f) return;
        untilRule -= delta;
        if (untilRule > 0f) return;
        Now.Rule = order[Now.Hour];
        (untilMeal, meal, still[0], still[1], offending[0], offending[1]) = (5f, 0f, 0f, 0f, 0f, 0f);
        Tell((HuntSay)Now.Rule);
    }

    void Eat(float delta)
    {
        if (meal > 0f)
        {
            meal -= delta;
            Now.IsEating = meal > 0f;
            if (!Now.IsEating) untilMeal = EatRest;
            return;
        }
        untilMeal -= delta;
        if (untilMeal > 0f) return;
        (meal, Now.IsEating, offending[0], offending[1]) = (EatTime, true, 0f, 0f);
    }

    void Break(int who)
    {
        if (sinceBreach[who] < 5f) return;
        sinceBreach[who] = 0f;
        Of(ref Now, who).Broken++;
        Now.Broken++;
        Now.Left = Mathf.Max(1f, Now.Left - Penalty);
        Hear(who, 8f);
        Tell(HuntSay.Broken);
    }

    // Whoever hangs sees through the painted eyes. Those do not stop him, but they shine, and the frame makes a noise.
    void LookOut(HuntWish wish, bool rattles, float delta)
    {
        (Now.Portrait, Now.IsGlowing) = ((byte)(wish.Portrait % Portraits.Length), wish.Glows);
        Now.RattleIn = Mathf.Max(0f, Now.RattleIn - delta);
        if (!rattles || Now.RattleIn > 0f) return;
        Now.RattleIn = RattleRest;
        Now.Rattles++;
        Vector3 frame = Portraits[Now.Portrait].place;
        Lure(new Vector3(frame.x, 0f, frame.z), RattleTime);
    }

    // He goes and looks there, also when he had just heard somebody.
    void Lure(Vector3 place, float seconds) => (heard, Now.RingsFor, alert) = (place, Mathf.Max(Now.RingsFor, seconds), 0f);

    // What a body does that can be heard, or that is not allowed.
    void Listen(int i, float delta)
    {
        HuntBody body = bodies[i];
        float moved = Flat(body.Place, before[i]) / delta;
        before[i] = body.Place;
        // Put somewhere else is not running.
        if (moved < 12f) pace[i] = Mathf.Lerp(pace[i], moved, 1f - Mathf.Exp(-6f * delta));
        sinceBreach[i] += delta;
        bool isFree = Now.Hung != i && !(Now.Phase == HuntPhase.Caught && Now.Taken == i), isRunning = isFree && pace[i] > Running, isJumping = isFree && body.InAir && !wasInAir[i];
        wasInAir[i] = body.InAir;
        ref HuntPlayer me = ref Of(ref Now, i);
        if (isRunning) Hear(i, 3f);
        if (isJumping) Hear(i, 4f);
        still[i] = isFree && pace[i] < 0.25f && me.Doing == HuntUse.None ? still[i] + delta : 0f;
        bool isWrong = Now.Rule switch
        {
            HouseRule.Running => isRunning,
            HouseRule.Jumping => isJumping,
            HouseRule.Crouching => isFree && body.IsLow,
            HouseRule.Looking => Now.IsEating && isFree && HasOpenEyes(i) && Vector3.Angle(body.Look, Now.HostAt + Vector3.up * 1.6f - body.Eye) < 24f && world.Sees(i, Now.HostAt),
            HouseRule.Still => still[i] > StillTime,
            HouseRule.Candle => Now.IsLit && Now.Candle.Holder == i,
            _ => false,
        };
        // A moment is forgiven, and somebody who is quick can still get a low key.
        float forgiven = Now.Rule switch { HouseRule.Candle => 4f, HouseRule.Crouching => 2.5f, HouseRule.Jumping => 0f, HouseRule.Still => 0f, _ => 0.7f };
        offending[i] = isWrong ? offending[i] + delta : Mathf.Max(0f, offending[i] - delta);
        if (!isWrong || offending[i] <= forgiven) return;
        (offending[i], still[i]) = (0f, 0f);
        Break(i);
    }

    void Hear(int who, float seconds)
    {
        // Somebody who keeps running made one noise.
        if (alert <= 0f) Of(ref Now, who).Noises++;
        alert = Mathf.Max(alert, seconds);
        heard = bodies[who].Place;
    }

    // Somebody pulled the chain.
    public void Tug(int who)
    {
        if (Now.Phase != HuntPhase.Playing || bodies == null) return;
        Hear(who, 4f);
        if (Now.Rule == HouseRule.Pulling) Break(who);
    }

    // ---- Eyes

    public bool HasOpenEyes(int i) => Now.Hung != i && Now.Out <= 0f && Of(ref Now, i).Shut <= 0f;

    void RunEyes(int i, bool wantsBlink, float delta)
    {
        ref HuntPlayer me = ref Of(ref Now, i);
        // Paint does not sting.
        if (Now.Hung == i)
        {
            (me.Dry, me.Shut) = (0f, 0f);
            return;
        }
        if (me.Shut > 0f)
        {
            me.Shut = Mathf.Max(0f, me.Shut - delta);
            return;
        }
        // In the dark they rest.
        if (Now.Out <= 0f) me.Dry += delta / BlinkAfter;
        bool isForced = me.Dry >= 1f;
        if (!isForced && !(wantsBlink && me.Dry > Tired)) return;
        (me.Dry, me.Shut) = (0f, isForced ? ForcedBlink : ChosenBlink);
        me.Blinks++;
    }

    bool IsSeen(Vector3 place, float delta)
    {
        bool isSeen = false;
        for (int i = 0; i < 2; i++)
        {
            if (!HasOpenEyes(i) || !world.Sees(i, place)) continue;
            Of(ref Now, i).Watched += delta;
            isSeen = true;
        }
        return isSeen;
    }

    // ---- Hands

    // What this player can do here, and the words for it. Words without a use say why not.
    public static (HuntUse use, int which, string words) Near(ref HuntState state, HuntSpot[] keys, int i, HuntBody me)
    {
        bool Points(Vector3 at, float reach = Reach) => Flat(me.Eye, at) < reach && Mathf.Abs(at.y - me.Eye.y) < 2.2f && Vector3.Angle(me.Look, at - me.Eye) < Narrow;
        if (state.Hung == i) return (HuntUse.None, 0, "");
        if (state.Hung == 1 - i && Points(Hook + Vector3.up * 1.7f, 1.9f)) return (HuntUse.Friend, 0, "Hold E  take your friend off the hook");
        if (Points(Door, 2.4f))
        {
            int found = CountOf(state.Found);
            if (found < KeyCount) return (HuntUse.None, 0, $"Five locks. You have {found} of the keys.");
            return state.Hung >= 0 ? (HuntUse.None, 0, "Not without your friend.") : (HuntUse.Lock, 0, $"Hold E  open lock {state.Locks + 1} of {KeyCount}");
        }
        for (int k = 0; k < keys.Length; k++)
        {
            if ((state.Found & 1 << k) != 0 || !Points(keys[k].Place, keys[k].Kind == HuntKind.Held ? WideReach : Reach)) continue;
            switch (keys[k].Kind)
            {
                case HuntKind.High when i == 1: return (HuntUse.None, 0, "Too high for you.");
                case HuntKind.Low when i == 0: return (HuntUse.None, 0, "You do not fit under there.");
                case HuntKind.Low when !me.IsLow: return (HuntUse.None, 0, "Crouch for it.");
                case HuntKind.Held:
                    HuntPlayer friend = Of(ref state, 1 - i);
                    return (HuntUse.Key, k, friend.Doing == HuntUse.Key && friend.Which == k ? "Hold E  take the key" : $"Hold E  {keys[k].Hold}");
                default: return (HuntUse.Key, k, "Hold E  take the key");
            }
        }
        for (var item = HuntItem.Candle; item <= HuntItem.Bell; item++)
        {
            HuntThing thing = Thing(ref state, item);
            if (thing.Holder < 0 && Points(thing.Place)) return (HuntUse.Item, (int)item, $"E  take the {item.ToString().ToLowerInvariant()}");
        }
        return Points(DeskBell) ? (HuntUse.DeskBell, 0, "E  ring") : (HuntUse.None, 0, "");
    }

    public static int CountOf(byte bits)
    {
        int count = 0;
        for (int left = bits; left != 0; left &= left - 1) count++;
        return count;
    }

    void Work(int i, bool isUsing, float delta)
    {
        ref HuntPlayer me = ref Of(ref Now, i);
        (HuntUse use, int which, _) = Near(ref Now, Keys, i, bodies[i]);
        if (!isUsing || use == HuntUse.None)
        {
            // Whoever keeps the key down is still busy with the same thing.
            if (!isUsing) me.Doing = HuntUse.None;
            me.Progress = 0f;
            return;
        }
        bool isPress = me.Doing == HuntUse.None;
        if (me.Doing != use || me.Which != which) me.Progress = 0f;
        // One press takes one thing, otherwise two things on a table keep changing places.
        if (!isPress && me.Doing == HuntUse.Item) return;
        (me.Doing, me.Which) = (use, (byte)which);
        switch (use)
        {
            case HuntUse.Key:
                HuntPlayer friend = Of(ref Now, 1 - i);
                // The one who began first holds, the other one takes.
                if (Keys[which].Kind == HuntKind.Held && (friend.Doing != HuntUse.Key || friend.Which != which || friend.Progress > 0f)) return;
                me.Progress += delta / TakeTime;
                if (me.Progress < 1f) return;
                Now.Found |= (byte)(1 << which);
                me.Keys++;
                me.Progress = 0f;
                Tell(CountOf(Now.Found) == KeyCount ? HuntSay.LastKey : HuntSay.Key);
                return;
            case HuntUse.Lock:
                me.Progress += delta / LockTime;
                if (me.Progress < 1f) return;
                me.Progress = 0f;
                if (++Now.Locks == KeyCount) Finish(HuntEnd.Free);
                else Hear(i, 3f);
                return;
            case HuntUse.Friend:
                me.Progress += delta / FreeTime;
                if (me.Progress < 1f) return;
                (Now.Hung, Now.IsGlowing) = (-1, false);
                me.Progress = 0f;
                Tell(HuntSay.Freed);
                return;
            case HuntUse.Item when isPress:
                Take(i, (HuntItem)which);
                return;
            case HuntUse.DeskBell when isPress:
                Ring(DeskBell);
                return;
        }
    }

    void Take(int i, HuntItem item)
    {
        Drop(i, Thing(ref Now, item).Place);
        Of(ref Now, i).Item = item;
        Thing(ref Now, item).Holder = (sbyte)i;
        if (item == HuntItem.Bell) Now.RingsIn = 0f;
    }

    void Drop(int i, Vector3 place)
    {
        ref HuntPlayer me = ref Of(ref Now, i);
        if (me.Item == HuntItem.None) return;
        if (me.Item == HuntItem.Candle) Now.IsLit = false;
        Thing(ref Now, me.Item) = new HuntThing { Place = place, Holder = -1 };
        me.Item = HuntItem.None;
    }

    void UseItem(int i)
    {
        if (Now.Hung == i) return;
        HuntBody body = bodies[i];
        switch (Of(ref Now, i).Item)
        {
            case HuntItem.Candle:
                Now.IsLit = !Now.IsLit && Now.Burns > 0f;
                break;
            case HuntItem.Camera when Now.Shots > 0:
                Now.Shots--;
                Now.Flashes++;
                Vector3 to = Now.HostAt + Vector3.up * 1.6f - body.Eye;
                if (to.magnitude > FlashFar || Vector3.Angle(body.Look, to) > 35f || !world.Sees(i, Now.HostAt)) break;
                (Now.Frozen, behind) = (FreezeTime, 0f);
                Tell(HuntSay.Flash);
                break;
            case HuntItem.Bell:
                Drop(i, body.Place + Vector3.up * 0.01f);
                Now.RingsIn = BellWait;
                break;
        }
    }

    void Ring(Vector3 place)
    {
        Now.Rings++;
        Now.HasRung = true;
        Lure(place, BellTime);
        Tell(HuntSay.Bell);
    }

    void RunItems(float delta)
    {
        if (Now.IsLit)
        {
            Now.Burns = Mathf.Max(0f, Now.Burns - delta);
            Now.IsLit = Now.Burns > 0f;
        }
        Now.RingsFor = Mathf.Max(0f, Now.RingsFor - delta);
        if (Now.RingsIn <= 0f) return;
        Now.RingsIn -= delta;
        if (Now.RingsIn <= 0f) Ring(Now.Bell.Place);
    }

    // ---- The host

    void MoveHost(float delta)
    {
        bool isSeen = IsSeen(Now.HostAt, delta);
        alert = Mathf.Max(0f, alert - delta);
        Now.IsAlert = alert > 0f;
        rest -= delta;
        if (Now.Frozen > 0f)
        {
            Now.Frozen -= delta;
            return;
        }
        if (isSeen || rest > 0f || Now.IsEating)
        {
            behind = 0f;
            return;
        }
        int prey = Nearest();
        bool isLured = Now.RingsFor > 0f;
        if (Vector3.Distance(Now.HostAt, bodies[prey].Place) < (isLured ? 2f : NoticesAt) && world.IsClear(Now.HostAt, bodies[prey].Place))
        {
            alert = Mathf.Max(alert, 1.5f);
            isLured = false;
        }
        Now.IsAlert = alert > 0f;
        // Once he has heard you, he knows where you are.
        if (Now.IsAlert && !isLured) heard = bodies[prey].Place;
        bool isDark = Now.Out > 0f || Now.Nerd.Shut > 0f || Now.Big.Shut > 0f;
        float speed = (Now.IsAlert || isLured ? Hurry : Stroll) * (1f + PerHour * Now.Hour) * (isDark ? InTheDark : 1f);
        Vector3 to = Now.IsAlert || isLured ? heard : Wander(prey, delta);
        sinceMeasure += delta;
        if (sinceMeasure > 0.2f)
        {
            sinceMeasure = 0f;
            ground.Measure(ground.At(to));
        }
        Go(ground.Toward(Now.HostAt, to, speed * delta), prey, delta);
        Grab(prey, delta);
    }

    int Nearest()
    {
        if (Now.Hung >= 0) return 1 - Now.Hung;
        return Vector3.Distance(Now.HostAt, bodies[0].Place) < Vector3.Distance(Now.HostAt, bodies[1].Place) ? 0 : 1;
    }

    // Always somewhere around, never quite there.
    Vector3 Wander(int prey, float delta)
    {
        untilStroll -= delta;
        if (untilStroll > 0f && Flat(Now.HostAt, stroll) > 0.8f) return stroll;
        untilStroll = 9f;
        for (int i = 0; i < 40; i++)
        {
            stroll = ground[chance.Below(ground.Count)];
            if (Vector3.Distance(stroll, bodies[prey].Place) is > 3f and < 9f) break;
        }
        return stroll;
    }

    void Go(Vector3 next, int prey, float delta)
    {
        Vector3 candle = Now.Candle.Holder >= 0 ? bodies[Now.Candle.Holder].Place : Now.Candle.Place;
        if (Now.IsLit && Vector3.Distance(next, candle) < CandleFar && Vector3.Distance(next, candle) < Vector3.Distance(Now.HostAt, candle)) return;
        // Arm's length: he does not walk into you.
        if (Flat(next, bodies[prey].Place) < 0.55f && Mathf.Abs(next.y - bodies[prey].Place.y) < 1f) next = Now.HostAt;
        sincePose += delta;
        // Every time you look again he stands differently.
        if ((next - Now.HostAt).sqrMagnitude > 0f && sincePose > 0.4f) (Now.Pose, sincePose) = ((byte)chance.Below(250), 0f);
        Now.HostAt = next;
        Vector3 way = bodies[prey].Place - next;
        Now.HostTurn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
    }

    void Grab(int prey, float delta)
    {
        bool isThere = Flat(Now.HostAt, bodies[prey].Place) < CatchAt && Mathf.Abs(Now.HostAt.y - bodies[prey].Place.y) < 1.2f && !Now.IsLit;
        behind = isThere ? behind + delta : 0f;
        if (behind < CatchTime) return;
        behind = 0f;
        ref HuntPlayer me = ref Of(ref Now, prey);
        me.Caught++;
        (me.Doing, me.Progress) = (HuntUse.None, 0f);
        (Now.Phase, Now.Grab, Now.Taken) = (HuntPhase.Caught, GrabTime, (sbyte)prey);
        Now.Catches++;
        Now.Grabs++;
        Drop(prey, bodies[prey].Place + Vector3.up * 0.01f);
        Tell(HuntSay.Caught);
    }

    void LetGo()
    {
        if (Now.Catches > 1)
        {
            Finish(HuntEnd.Twice);
            return;
        }
        int free = 1 - Now.Taken;
        (Now.Phase, Now.Hung, Now.HungLeft, Now.RattleIn, Now.Taken) = (HuntPhase.Playing, Now.Taken, HangTime, 0f, -1);
        // As far from the other one as the castle goes.
        ground.Measure(ground.At(bodies[free].Place));
        int far = 0;
        for (int i = 1; i < ground.Count; i++) if (ground.Far(i) > ground.Far(far)) far = i;
        Now.HostAt = ground[far];
        (rest, alert) = (RestTime, 0f);
        Tell(HuntSay.Hung);
    }

    // ---- The end

    void Finish(HuntEnd end)
    {
        (Now.Phase, Now.End, Now.Taken, Now.IsGlowing) = (HuntPhase.Over, end, -1, false);
        int found = CountOf(Now.Found), broken = Now.Nerd.Broken + Now.Big.Broken;
        bool isFree = end == HuntEnd.Free;
        Now.Stars = (byte)Mathf.Clamp(isFree ? 5 - Now.Catches - (broken > 2 ? 1 : 0) : found > 3 ? 2 : 1, 1, 5);
        Now.Points = Mathf.Max(0, found * 100 + (isFree ? 500 + Mathf.RoundToInt(Now.Left) * 3 : 0) - Now.Catches * 100 - broken * 25);
        Tell(end switch { HuntEnd.Free => HuntSay.Free, HuntEnd.Midnight => HuntSay.Midnight, HuntEnd.Twice => HuntSay.Twice, _ => HuntSay.Forgotten });
    }
}

// The head of the computer partner: watches when you do not, blinks when it suits you, and holds what has to be held. Its legs are Partner.
public class HuntBuddy
{
    public static float SlowestToLook = 3.3f, LongestLook = 3.2f, Distracted = 7f;

    HuntChance chance = new HuntChance(77);
    HuntWish wish;
    float untilLook, looking, away;

    public bool IsWatching { get; private set; }
    // Null: looks where it likes.
    public Vector3? LookAt { get; private set; }

    // Goes on with the counts of this body, because Tab can swap the two at any moment.
    public HuntWish Step(HuntRules rules, IHuntWorld world, int me, HuntWish before, float delta)
    {
        wish = before;
        ref HuntState now = ref rules.Now;
        int human = 1 - me;
        if (now.Hung == me) return Hang(ref now);
        HuntPlayer own = HuntRules.Of(ref now, me), other = HuntRules.Of(ref now, human);
        wish.Use = other.Doing == HuntUse.Key && rules.Keys[other.Which].Kind == HuntKind.Held;
        bool isNeeded = !now.IsEating && !wish.Use && !(rules.HasOpenEyes(human) && world.Sees(human, now.HostAt));
        away -= delta;
        if (!isNeeded || away > 0f) (IsWatching, looking, untilLook) = (false, 0f, chance.Between(0.4f, SlowestToLook));
        else if ((untilLook -= delta) <= 0f)
        {
            IsWatching = true;
            looking += delta;
            if (looking > LongestLook) (away, IsWatching) = (chance.Between(0.6f, Distracted), false);
        }
        bool isFine = other.Shut <= 0f && other.Dry < 0.9f;
        if (own.Shut <= 0f && isFine && own.Dry > (isNeeded ? 0.88f : 0.5f)) wish.Blinks++;
        LookAt = wish.Use ? rules.Keys[other.Which].Place : IsWatching ? now.HostAt + Vector3.up * 1.6f : (Vector3?)null;
        return wish;
    }

    // On the hook it shines on him, and when he is after you it rattles as far away as it can.
    HuntWish Hang(ref HuntState now)
    {
        bool isRattling = now.IsAlert && now.RattleIn <= 0f && now.Phase == HuntPhase.Playing;
        for (int i = 0; i < HuntRules.Portraits.Length; i++)
        {
            float far = Vector3.Distance(HuntRules.Portraits[i].place, now.HostAt), best = Vector3.Distance(HuntRules.Portraits[wish.Portrait].place, now.HostAt);
            if (isRattling ? far > best : far < best) wish.Portrait = (byte)i;
        }
        if (isRattling) wish.Rattles++;
        (wish.Use, wish.Glows, IsWatching, LookAt) = (false, true, false, now.HostAt + Vector3.up * 1.6f);
        return wish;
    }
}
