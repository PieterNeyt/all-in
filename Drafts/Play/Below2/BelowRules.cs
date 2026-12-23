using System;
using System.Collections.Generic;
using UnityEngine;
using static BelowLook;

public struct BelowBody
{
    public Vector3 Place;
    // Metres in a second.
    public float Speed;
    // Through the microphone, from 0 to 1.
    public float Voice;
    public bool IsLow, CanStand;
}

public interface IBelowWorld
{
    bool IsClear(Vector3 from, Vector3 to);
    // A line of the story, by the last part of its name.
    void Say(string what);
    // Black for a moment.
    void Blink();
    void Harm(int body);
}

// The kitchen and the comfort room without anything that is seen. Runs on the computer that decides.
public class BelowRules
{
    enum Dark { No, Take, Come, Go, TimeUp }

    struct Station
    {
        public int Place;
        public float Turn, Seconds;
        public BelowWork Work;
    }

    static readonly Station[] Kitchen =
    {
        new Station { Place = BelowMap.Stove, Turn = 0f, Seconds = 13f, Work = BelowWork.Stir }, new Station { Place = BelowMap.Block, Turn = 180f, Seconds = 11f, Work = BelowWork.Chop }, new Station { Place = BelowMap.Board, Turn = 180f, Seconds = 8f, Work = BelowWork.Write },
        new Station { Place = BelowMap.Jars, Turn = 270f, Seconds = 5f, Work = BelowWork.Peek }, new Station { Place = BelowMap.ColdDoor, Turn = 90f, Seconds = 5f, Work = BelowWork.Peek },
    };
    static readonly Station[] Round =
    {
        new Station { Place = BelowMap.Desk, Turn = 180f, Seconds = 2f, Work = BelowWork.Write }, new Station { Place = BelowMap.Wheel, Turn = 0f, Seconds = 4f, Work = BelowWork.Peek }, new Station { Place = BelowMap.Maiden, Turn = 0f, Seconds = 3f, Work = BelowWork.Peek },
        new Station { Place = BelowMap.BladeFrom, Turn = 0f, Seconds = 4f, Work = BelowWork.Listen }, new Station { Place = BelowMap.DeskSide, Turn = 330f, Seconds = 1f, Work = BelowWork.Listen },
    };
    static readonly Station[] ToMaiden = { new Station { Place = BelowMap.Maiden, Turn = 0f, Seconds = 9f, Work = BelowWork.Peek }, new Station { Place = BelowMap.DeskSide, Turn = 330f, Seconds = 1f, Work = BelowWork.Listen } };

    static readonly Vector3 PlateAt = BelowMap.Comfort + new Vector3(2.3f, 0f, 4.95f), MaidenAt = BelowMap.Comfort + new Vector3(-2.1f, 0f, 5.72f), ColdGap = new Vector3(3.5f, 0f, 2.05f);
    // Below or behind something, for who is low: the trolley, the dumb waiter, the desk, the lounger.
    static readonly Vector3[] Covers = { new Vector3(-5.2f, 0f, -2.1f), new Vector3(-6.6f, 0.28f, 3.95f), BelowMap.Comfort + new Vector3(2.7f, 0f, -5.75f), BelowMap.Comfort + new Vector3(6.4f, 0f, 4.4f) };
    // Which hooks carry something to hide behind, in the order of Kitchen.Places.
    static readonly bool[] IsFull = { true, true, true, false, true, true, false, true, true, false, true, false };

    public static float HostWalk = 1.3f, HostTurn = 170f, SeesFar = 10f, SeesHalf = 55f, NoticeNear = 0.9f, NoticeFar = 3.4f, StareSeconds = 1.5f, RailSeconds = 70f, RackSeconds = 45f, CreepFirst = 1.3f, CreepSecond = 3f, Together = 0.6f, HintSeconds = 45f, ComingSeconds = 5f, Mercy = 0.75f;

    public BelowState Now = new BelowState { Work = BelowWork.Stir };
    public Vector3 HostAt = BelowMap.Places[BelowMap.Stove];
    public float HostFaces;
    public bool IsHostHere = true, IsHostWalking;
    // From 0 to 1, per body.
    public readonly float[] Noticed = new float[2];
    // Where the body of the computer wants to be: a place of the map, or -1 to follow.
    public int Errand { get; private set; } = Nobody;

    readonly IBelowWorld world;
    readonly System.Random chance;
    readonly Vector3[] rail;
    readonly float railLong;
    readonly List<Vector3> way = new List<Vector3>();
    readonly float[] safe = new float[2];
    readonly BelowBody[] bodies = new BelowBody[2];
    Station[] stations = Kitchen;
    Dark dark;
    int computer = Nobody, station, caught, taken, stretched;
    float until = 20f, untilBell, untilNoise, untilDark, untilVisit = -1f, inStep, sinceHint, sinceA, sinceB, ready;
    bool isStaring, isMissed, wantsCold, hasVisitedMaiden, hasSaidBye;

    // The rail as points at its own height, in the kitchen.
    public BelowRules(IBelowWorld world, Vector3[] rail, int seed) => (this.world, this.rail, railLong, chance) = (world, rail, Length(rail), new System.Random(seed));

    bool IsVisiting => stations != Kitchen;

    // ---- Every frame

    // Alone is the body of the computer: -1 when somebody sits behind both.
    public void Step(BelowBody big, BelowBody thin, int alone, float delta)
    {
        if (Now.Step == BelowStep.Gone) return;
        (bodies[Big], bodies[Thin]) = (big, thin);
        if (computer != alone) (computer, Errand, ready, wantsCold) = (alone, Nobody, 0f, false);
        float cold = Now.Cold;
        Drift(Now, delta);
        if (cold > 0f && Now.Cold == 0f) Noise(ColdGap, 7f);
        (inStep, sinceHint, untilBell, untilNoise) = (inStep + delta, sinceHint + delta, untilBell - delta, untilNoise - delta);
        for (int i = 0; i < 2; i++) safe[i] -= delta;
        if (sinceHint > HintSeconds)
        {
            // The first hint takes long, the next ones less.
            sinceHint = HintSeconds * 0.35f;
            Now.Hint++;
        }
        if (Now.ColdBy != Nobody && (!IsFree(Now.ColdBy) || Flat(bodies[Now.ColdBy].Place, ColdGap) > 2.1f)) Now.ColdBy = Nobody;
        Now.IsOccupied = IsFree(Thin) && Flat(bodies[Thin].Place, MaidenAt) < 0.45f;
        Levers(delta);
        Bounds();
        Host(delta);
        Now.Alarm = isStaring ? 4 : IsHostHere ? Mathf.Min(3, (int)(Mathf.Max(Noticed[0], Noticed[1]) * 4f)) : 0;
        if (computer != Nobody) Help(delta);
        if (Now.Step == BelowStep.Tool && !Now.IsShutIn) ShutIn();
        if (Now.Step == BelowStep.Out) LookOut();
    }

    // Everything with the hands. Asked again here, because the other computer can be behind.
    public void Use(BelowUse use, int body)
    {
        if (!bodies[body].CanStand || !See(Now, use, body, bodies[body].Place, computer != Nobody).can) return;
        switch (use)
        {
            case BelowUse.Bell:
                if (untilBell > 0f) return;
                (untilBell, Now.Rings) = (12f, Now.Rings + 1);
                if (isStaring || dark != Dark.No) return;
                Leave(BelowMap.Waiter, 9f);
                world.Say("service");
                break;
            case BelowUse.Cold:
                if (body == Thin && !IsInCold(bodies[body].Place)) wantsCold = true;
                else Now.ColdBy = body;
                break;
            case BelowUse.Key:
                (Now.HasKey, sinceHint) = (true, 0f);
                break;
            case BelowUse.Cleaver:
                (Now.CleaverBy, sinceHint) = (body, 0f);
                break;
            case BelowUse.Door:
                (isStaring, untilDark, dark, IsHostWalking, Now.Work) = (false, 0f, Dark.No, false, BelowWork.Stare);
                way.Clear();
                Enter(BelowStep.Tool);
                break;
            case BelowUse.Tool:
                Now.CleaverBy = Wall;
                Enter(BelowStep.First);
                break;
            case BelowUse.LeverA: (Now.IsPulledA, sinceA) = (true, 0f); break;
            case BelowUse.LeverB: (Now.IsPulledB, sinceB) = (true, 0f); break;
            case BelowUse.Lid:
                (Now.IsLidShut, hasVisitedMaiden) = (true, false);
                if (!IsHostHere) untilVisit = 5f;
                break;
            case BelowUse.Ring:
                Now.DeskRings++;
                if (!IsHostHere && (untilVisit < 0f || untilVisit > 7f)) untilVisit = 7f;
                break;
            case BelowUse.Free: Loosen(1 - body); break;
            case BelowUse.Struck:
                Now.Cuts++;
                world.Harm(body);
                break;
            case BelowUse.Crushed:
                Now.Crushes++;
                world.Harm(body);
                break;
        }
    }

    bool IsFree(int body) => Now.Bound[body].By == BelowHold.None && bodies[body].CanStand;

    void Enter(BelowStep step)
    {
        (Now.Step, inStep, sinceHint, Now.IsPulledA, Now.IsPulledB, Errand, ready) = (step, 0f, 0f, false, false, Nobody, 0f);
        Now.Clunks++;
        if (step == BelowStep.Second) untilVisit = Between(24f, 45f);
        world.Say(step.ToString().ToLowerInvariant());
    }

    // Once both are in, the door behind them shuts. He stays in his kitchen.
    void ShutIn()
    {
        bool isIn(int i) => bodies[i].Place.x > BelowMap.Comfort.x - 7f;
        if (computer != Nobody && isIn(1 - computer) && !isIn(computer) && inStep > 10f) Free(computer, BelowMap.In);
        if (!isIn(0) || !isIn(1)) return;
        (Now.IsShutIn, IsHostHere, Now.Work) = (true, false, BelowWork.Walk);
        Noticed[0] = Noticed[1] = 0f;
    }

    void Levers(float delta)
    {
        Now.IsPlateDown = IsFree(Big) && Flat(bodies[Big].Place, PlateAt) < 0.62f;
        if (!IsLevers(Now)) return;
        (sinceA, sinceB) = (sinceA + delta, sinceB + delta);
        bool isFirst = Now.Step == BelowStep.First;
        // Pulled a moment too soon is still together.
        if (Now.IsPulledA && Now.IsPulledB) Enter(isFirst ? BelowStep.Second : BelowStep.Maiden);
        else if (Now.IsPulledA && !(isFirst && Now.IsPlateDown) && sinceA > (isFirst ? CreepFirst : CreepSecond)) Now.IsPulledA = false;
        else if (Now.IsPulledB && sinceB > Together) Now.IsPulledB = false;
    }

    // ---- Caught and helped

    void Bounds()
    {
        for (int i = 0; i < 2; i++)
        {
            BelowBound bound = Now.Bound[i];
            if (bound.By == BelowHold.None) continue;
            // Nobody can come.
            if (!IsFree(1 - i)) bound.Left = Mathf.Min(bound.Left, 9f);
            if (bound.By == BelowHold.Rack && stretched < 2 && bound.Left < RackSeconds * (0.67f - stretched * 0.33f))
            {
                stretched++;
                Now.Stretches++;
                world.Say("stretch");
            }
            if (bound.Left > 0f || dark != Dark.No) continue;
            world.Say(bound.By == BelowHold.Rail ? "unripe" : "taller");
            Blackout(Dark.TimeUp);
        }
    }

    void Loosen(int body)
    {
        BelowBound bound = Now.Bound[body];
        bound.Straps--;
        Now.Rattles++;
        Noise(bodies[1 - body].Place, 4f);
        if (bound.Straps > 0) return;
        Free(body, bound.By == BelowHold.Rail ? BelowMap.Nearest(bodies[1 - body].Place) : BelowMap.South);
        safe[1 - body] = safe[body];
    }

    void Free(int body, int place)
    {
        BelowBound bound = Now.Bound[body];
        (bound.By, bound.Straps, bound.Left, bound.FreeAt) = (BelowHold.None, 0, 0f, BelowMap.Places[place]);
        bound.Frees++;
        (safe[body], Noticed[body], sinceHint) = (8f, 0f, 0f);
    }

    void Take()
    {
        BelowBound bound = Now.Bound[taken];
        caught++;
        (bound.Straps, isStaring) = (AllStraps, false);
        safe[1 - taken] = 8f;
        Noticed[0] = Noticed[1] = 0f;
        if (!IsVisiting)
        {
            (bound.Hook, bound.By, bound.Left) = (EmptyHook(), BelowHold.Rail, RailSeconds);
            Next();
            return;
        }
        (bound.By, bound.Left, stretched) = (BelowHold.Rack, RackSeconds, 0);
        Vanish();
    }

    // The one that is furthest from him and not in the cold.
    int EmptyHook()
    {
        int best = Nobody;
        float most = -1f;
        BelowBound other = Now.Bound[1 - taken];
        for (int i = 0; i < Hooks; i++)
        {
            if (IsFull[i] || other.By == BelowHold.Rail && other.Hook == i) continue;
            Vector3 at = HookAt(rail, railLong, i, Now.Clock, out _);
            float far = at.z > 0.5f ? 0f : Flat(at, HostAt);
            if (far > most) (best, most) = (i, far);
        }
        return best;
    }

    void Blackout(Dark next)
    {
        (dark, untilDark) = (next, 0.6f);
        world.Blink();
    }

    // Now that nobody sees anything.
    void InTheDark()
    {
        Dark now = dark;
        dark = Dark.No;
        switch (now)
        {
            case Dark.Take: Take(); break;
            case Dark.Go: Vanish(); break;
            case Dark.Come:
                (IsHostHere, HostAt, HostFaces, station) = (true, BelowMap.Places[BelowMap.DeskSide], 330f, -1);
                (isAside, Now.IsComing) = (false, false);
                stations = Now.Step == BelowStep.Maiden ? ToMaiden : Round;
                Next();
                break;
            case Dark.TimeUp:
                for (int i = 0; i < 2; i++)
                {
                    BelowBound bound = Now.Bound[i];
                    if (bound.By == BelowHold.None || bound.Left > 0f) continue;
                    bool isRack = bound.By == BelowHold.Rack;
                    Free(i, isRack ? BelowMap.South : BelowMap.Entry);
                    if (isRack) world.Harm(i);
                }
                break;
        }
    }

    void Vanish()
    {
        (IsHostHere, IsHostWalking, untilVisit, Now.Work) = (false, false, -1f, BelowWork.Walk);
        way.Clear();
        if (!Now.IsLidShut) return;
        if (stations != ToMaiden)
        {
            untilVisit = 3f;
            return;
        }
        Now.IsLidShut = false;
        if (hasVisitedMaiden) Enter(BelowStep.Out);
    }

    // ---- The host

    void Host(float delta)
    {
        if (dark != Dark.No)
        {
            untilDark -= delta;
            if (untilDark <= 0f) InTheDark();
            return;
        }
        if (!IsHostHere)
        {
            // Not while somebody lies on the rack: he has just been.
            bool isOn = untilVisit >= 0f && Now.Bound[0].By == BelowHold.None && Now.Bound[1].By == BelowHold.None, wasComing = Now.IsComing;
            Now.IsComing = isOn && untilVisit <= ComingSeconds;
            if (!isOn) return;
            if (Now.IsComing && !wasComing) world.Say("coming");
            untilVisit -= delta;
            if (untilVisit < 0f) Blackout(Dark.Come);
            return;
        }
        // They are leaving his kitchen. He only looks.
        if (Now.Step == BelowStep.Tool && !Now.IsShutIn)
        {
            Turn(bodies[Flat(bodies[0].Place, HostAt) < Flat(bodies[1].Place, HostAt) ? 0 : 1].Place, delta);
            return;
        }
        if (isStaring)
        {
            Turn(bodies[taken].Place, delta);
            until -= delta;
            if (until <= 0f) Blackout(Dark.Take);
            return;
        }
        Notice(delta);
        if (isStaring) return;
        if (way.Count > 0)
        {
            Walk(delta);
            return;
        }
        IsHostWalking = false;
        if (Now.Work == BelowWork.Walk) Arrive();
        if (station >= 0 && !isAside) TurnTo(stations[station].Turn, delta);
        until -= delta;
        if (until <= 0f) Next();
    }

    // Away from his round for a moment, because he heard something.
    bool isAside;

    void Leave(int place, float seconds)
    {
        (isAside, until, Now.Work) = (true, seconds, BelowWork.Walk);
        GoTo(place);
    }

    void Arrive()
    {
        if (isAside)
        {
            Now.Work = BelowWork.Listen;
            return;
        }
        Now.Work = stations[station].Work;
        if (Now.Work == BelowWork.Chop && Now.CleaverBy != Nobody)
        {
            Now.Work = BelowWork.Peek;
            if (!isMissed) world.Say("missing");
            isMissed = true;
        }
        if (stations != ToMaiden || station != 0) return;
        hasVisitedMaiden = true;
        world.Say("occupied");
    }

    void Next()
    {
        if (!IsVisiting)
        {
            // He comes back to his soup more than to anything else.
            int next = chance.Next(Kitchen.Length - 1);
            station = station != 0 && chance.NextDouble() < 0.4 ? 0 : next >= station ? next + 1 : next;
        }
        // What he left for a noise he still has to look at.
        else if (!isAside && ++station >= stations.Length)
        {
            Blackout(Dark.Go);
            return;
        }
        (isAside, until, Now.Work) = (false, stations[station].Seconds * Between(0.8f, 1.25f), BelowWork.Walk);
        GoTo(stations[station].Place);
    }

    void GoTo(int place) => BelowMap.Find(HostAt, place, way);

    void Walk(float delta)
    {
        IsHostWalking = true;
        Vector3 to = way[0];
        Turn(to, delta);
        HostAt = Vector3.MoveTowards(HostAt, to, HostWalk * delta);
        if (Flat(HostAt, to) < 0.02f) way.RemoveAt(0);
    }

    void Turn(Vector3 place, float delta)
    {
        if (Flat(place, HostAt) > 0.05f) TurnTo(Towards(place), delta);
    }

    float Towards(Vector3 place) => Mathf.Atan2(place.x - HostAt.x, place.z - HostAt.z) * Mathf.Rad2Deg;

    void TurnTo(float turn, float delta) => HostFaces = Mathf.MoveTowardsAngle(HostFaces, turn, HostTurn * delta);

    void Notice(float delta)
    {
        for (int i = 0; i < 2; i++)
        {
            Noticed[i] = Mathf.Max(0f, Noticed[i] - 0.22f * delta);
            // The body of the computer never gives anybody away.
            if (i == computer || !IsFree(i)) continue;
            BelowBody body = bodies[i];
            Noise(body.Place, (body.Speed < 0.3f ? 0f : body.IsLow ? 1f : body.Speed > 3f ? 8f : 3.3f) * (Now.Work == BelowWork.Chop ? 0.5f : 1f));
            Noise(body.Place, body.Voice * 9f);
            float far = Flat(body.Place, HostAt);
            if (safe[i] > 0f || !IsSeen(i, far)) continue;
            Noticed[i] += delta * (0.22f + (body.IsLow ? 0.55f : 1f) * Mathf.Pow(Mercy, Mathf.Min(caught, 4)) / Mathf.Lerp(NoticeNear, NoticeFar, far / SeesFar));
            if (Noticed[i] < 1f) continue;
            (taken, isStaring, until, IsHostWalking, Now.Work) = (i, true, StareSeconds, false, BelowWork.Stare);
            way.Clear();
            world.Say("caught");
            return;
        }
    }

    // Heard up to so far away.
    void Noise(Vector3 place, float far)
    {
        // At the maiden he only has eyes for the maiden.
        if (Flat(place, HostAt) >= far || untilNoise > 0f || isStaring || !IsHostHere || dark != Dark.No || stations == ToMaiden || Now.Step == BelowStep.Tool && !Now.IsShutIn) return;
        untilNoise = 9f;
        Leave(BelowMap.Nearest(place), 3.5f);
        world.Say("heard");
    }

    bool IsSeen(int i, float far)
    {
        BelowBody body = bodies[i];
        if (far > SeesFar || far > 0.9f && Mathf.Abs(Mathf.DeltaAngle(HostFaces, Towards(body.Place))) > SeesHalf || IsHidden(i)) return false;
        return world.IsClear(HostAt + Vector3.up * 1.8f, body.Place + Vector3.up * ((body.IsLow ? 0.85f : 1.5f) * (i == Big ? 0.8f : 1f)));
    }

    public bool IsHidden(int i)
    {
        BelowBody body = bodies[i];
        if (i == Thin && Now.IsLidShut && Now.IsOccupied) return true;
        if (body.IsLow) foreach (Vector3 cover in Covers) if (Flat(cover, body.Place) < 0.85f) return true;
        if (IsVisiting || body.Speed > 1.5f) return false;
        for (int k = 0; k < Hooks; k++) if (IsFull[k] && Flat(HookAt(rail, railLong, k, Now.Clock, out _), body.Place) < 0.7f) return true;
        return false;
    }

    // ---- Playing alone: the other body does its half by itself

    void Help(float delta)
    {
        BelowUse? use = null;
        Errand = IsFree(0) && IsFree(1) ? Wish(computer == Big, bodies[computer].Place, bodies[1 - computer].Place, out use) : Nobody;
        bool isReady = use != null && (Errand == Nobody || Flat(bodies[computer].Place, BelowMap.Places[Errand]) < 0.55f);
        ready = isReady ? ready + delta : 0f;
        if (ready < 0.5f) return;
        ready = 0f;
        Use(use.Value, computer);
    }

    int Wish(bool isBig, Vector3 me, Vector3 you, out BelowUse? use)
    {
        use = null;
        switch (Now.Step)
        {
            case BelowStep.Kitchen when isBig:
                wantsCold &= !Now.HasKey || IsInCold(you);
                if (!wantsCold) return Nobody;
                use = BelowUse.Cold;
                return BelowMap.ColdDoor;
            case BelowStep.Kitchen:
                bool isIn = IsInCold(me);
                if (isIn && Now.ColdBy == Nobody)
                {
                    use = BelowUse.Cold;
                    return Nobody;
                }
                if (Now.HasKey) return isIn ? BelowMap.ColdDoor : Nobody;
                if (Now.ColdBy == Nobody) return Nobody;
                use = BelowUse.Key;
                return BelowMap.InCold;
            case BelowStep.First when inStep < 6f: return Nobody;
            case BelowStep.First when isBig:
                if (Now.IsPulledA) use = BelowUse.LeverB;
                return BelowMap.Plate;
            case BelowStep.First:
                if (Now.IsPulledA || !Now.IsPlateDown || Now.Press > 0.1f) return BelowMap.Alcove;
                use = BelowUse.LeverA;
                return BelowMap.LeverA;
            case BelowStep.Second when inStep < 5f: return Nobody;
            case BelowStep.Second when isBig:
                if (Flat(you, BelowMap.Places[BelowMap.LeverB]) < 1.5f) use = BelowUse.LeverA;
                return BelowMap.LeverA;
            case BelowStep.Second:
                if (Now.IsPulledA) use = BelowUse.LeverB;
                return BelowMap.LeverB;
            case BelowStep.Maiden when isBig:
                if (Now.IsLidShut) return BelowMap.BehindDesk;
                if (!Now.IsOccupied) return Nobody;
                use = BelowUse.Lid;
                return BelowMap.Maiden;
            case BelowStep.Maiden: return inStep > 5f ? BelowMap.InMaiden : Nobody;
            default: return Nobody;
        }
    }

    // ---- The end

    void LookOut()
    {
        bool isOut(int i) => IsFree(i) && bodies[i].Place.x > BelowMap.Comfort.x + 7.6f;
        if (!hasSaidBye && (isOut(0) || isOut(1)))
        {
            hasSaidBye = true;
            world.Say("leaving");
        }
        // The body of the computer follows by itself.
        if (isOut(0) && isOut(1) || computer != Nobody && isOut(1 - computer) && IsFree(computer)) Now.Step = BelowStep.Gone;
    }

    float Between(float least, float most) => Mathf.Lerp(least, most, (float)chance.NextDouble());

    // For testing: right at the beginning of a step.
    public static BelowRules At(BelowStep step, IBelowWorld world, Vector3[] rail, int seed, BelowState before)
    {
        var rules = new BelowRules(world, rail, seed);
        BelowState now = rules.Now;
        // Whoever shows it goes on counting.
        for (int i = 0; i < 2; i++) now.Bound[i].Frees = before.Bound[i].Frees;
        (now.Rings, now.DeskRings, now.Rattles, now.Cuts, now.Crushes, now.Stretches, now.Hint, now.Clunks) = (before.Rings, before.DeskRings, before.Rattles, before.Cuts, before.Crushes, before.Stretches, before.Hint, before.Clunks);
        if (step == BelowStep.Kitchen) return rules;
        (now.HasKey, now.IsShutIn, now.CleaverBy, now.Press, rules.IsHostHere) = (true, true, step == BelowStep.Tool ? Big : Wall, step == BelowStep.Second ? 1f : 0f, false);
        rules.Enter(step);
        return rules;
    }
}
