using System;
using System.Collections.Generic;
using UnityEngine;

public enum VampireMood : byte { Sleeps, Sniffs, Wakes, Hunts, Cowers, Bites, Seeks, Returns, LiesDown, Shut }

// One guest of the crypt. All places are in the room itself.
[Serializable]
public class Vampire
{
    public VampireMood Mood;
    // Seconds in this mood, and how many moods there were: that only goes up.
    public float Since;
    public int Turns;
    // How often he was disturbed tonight.
    public int Rings;
    public Vector3 At;
    public float Turn;
    // Whom he is after, -1 for nobody.
    public int Prey = -1;
    // Seconds of torchlight in his face since he got up.
    public float Lit;
    // He has had his bite, and sleeps better than before.
    public bool IsFull;

    public bool IsOut => Mood is VampireMood.Hunts or VampireMood.Cowers or VampireMood.Bites or VampireMood.Seeks or VampireMood.Returns;
    public bool IsUp => IsOut || Mood is VampireMood.Wakes or VampireMood.LiesDown;
    // The first moments that he gets up he can still be pushed down.
    public bool CanBeShut => Mood is VampireMood.Sleeps or VampireMood.Sniffs || Mood == VampireMood.Wakes && Since < VampireRules.StillSits;
}

// Where he sleeps. Aside is the side where he climbs out, the lid is on the other one.
[Serializable]
public struct VampireBed
{
    public Vector3 At;
    public float Turn, Aside;

    public Quaternion Way => Quaternion.Euler(0f, Turn, 0f);
    // On the floor beside it, and the way he looks when he has just got out.
    public Vector3 Beside => At + Way * new Vector3(Aside * VampireRules.BesideBed, 0f, VampireRules.HipsAt);
    public float Outward => Turn + Aside * 90f;
}

// Somebody who plays, as the vampires know him.
public struct VampirePrey
{
    // In the crypt, alive and loose, not hidden, not pale and with nobody else holding him.
    public bool IsThere;
    // He is in one of the hiding places here, and Front is the floor before it.
    public bool HasHidden;
    public Vector3 At, Front;
    // Metres per second, and how far his voice carries.
    public float Speed, Voice;
    public bool IsLow, HasLight;
    // Where his torch points.
    public Vector3 Eye, Beam;
}

// What the guests of the crypt do when they are woken, without anything of a scene. Only runs where it is decided.
public class VampireRules
{
    public const float SitsUp = 0.7f, SniffsFor = 5.5f, LiesBack = 1.1f, ClimbsFor = 3.3f, GoesInFor = 2.7f, BitesFor = 1.6f, BiteHits = 0.3f, SniffsStanding = 3.6f, ShutFor = 24f;
    public const float BesideBed = 0.86f, HipsAt = 0.98f, Fast = 3.4f, Slow = 1.35f, Flees = 3.6f;
    public const float StillSits = 1.4f;
    // Of somebody who moves near a guest that sits up: how far that is noticed, and for how long it has to go on.
    const float HearsLow = 2.4f, HearsWalk = 5f, HearsRun = 11f, Still = 0.35f, Runs = 3.3f, Grace = 1.2f, Notices = 0.35f;
    const float Reach = 0.95f, HighReach = 1.4f, HuntsFor = 22f, TurnSpeed = 420f, RouteEvery = 0.2f, Near = 0.35f, SeekSpeed = 2.2f;
    const float LightReach = 6f, LightHalf = 15f, LightHurts = 0.25f, LightLeaves = 0.9f, LightEnough = 3f, BacksOff = 1.3f, Chest = 1.3f;

    public readonly Vampire[] All;
    readonly VampireBed[] beds;
    readonly NpcGround ground;
    // Whoever has just been bitten, by which one.
    readonly Action<int, int> bitten;

    readonly float[] stirred, untilRoute, dark, burns;
    readonly Vector3[] goals;
    readonly List<Vector3>[] ways;

    public VampireRules(Vampire[] all, VampireBed[] beds, NpcGround ground, Action<int, int> bitten)
    {
        (All, this.beds, this.ground, this.bitten) = (all, beds, ground, bitten);
        (stirred, untilRoute, dark, burns, goals, ways) = (new float[all.Length], new float[all.Length], new float[all.Length], new float[all.Length], new Vector3[all.Length], new List<Vector3>[all.Length]);
        for (int i = 0; i < all.Length; i++) ways[i] = new List<Vector3>();
    }

    // Two at once are only fair when there are friends to help.
    public static int MostOut(int players) => players > 2 ? 2 : 1;

    int Out => Array.FindAll(All, v => v.IsUp).Length;

    // ---- What people do to them

    public void Ring(int i, int body, int players)
    {
        Vampire one = All[i];
        if (one.Mood == VampireMood.Sleeps) (one.Rings, one.IsFull) = (one.Rings + 1, false);
        else if (one.Mood == VampireMood.Sniffs) one.Rings++;
        else return;
        if (one.Rings < 2) Enter(i, VampireMood.Sniffs);
        else Wake(i, body, players);
    }

    // Something is gone out of his coffin.
    public void Rob(int i, int body, int players)
    {
        if (All[i].Mood is VampireMood.Sleeps or VampireMood.Sniffs) Wake(i, body, players);
    }

    public void Shut(int i)
    {
        if (All[i].CanBeShut) Enter(i, VampireMood.Shut);
    }

    // The bed is made again for a new night.
    public void Reset()
    {
        for (int i = 0; i < All.Length; i++)
        {
            (All[i].Rings, All[i].Lit, All[i].IsFull) = (0, 0f, false);
            if (All[i].Mood == VampireMood.Sleeps) continue;
            Enter(i, VampireMood.Sleeps);
            All[i].Since = LiesBack;
        }
    }

    // With too many out of bed already he only sits there, and waits until one is back.
    void Wake(int i, int body, int players)
    {
        if (Out >= MostOut(players))
        {
            if (All[i].Mood == VampireMood.Sleeps) Enter(i, VampireMood.Sniffs);
            All[i].Rings = Mathf.Max(All[i].Rings, 1);
            return;
        }
        Enter(i, VampireMood.Wakes);
        (All[i].Prey, All[i].Lit, All[i].Rings) = (body, 0f, 2);
        (All[i].At, All[i].Turn) = (beds[i].Beside, beds[i].Outward);
        burns[i] = 0f;
    }

    void Enter(int i, VampireMood mood)
    {
        (All[i].Mood, All[i].Since) = (mood, 0f);
        All[i].Turns++;
        (stirred[i], dark[i], untilRoute[i]) = (0f, 0f, 0f);
        ways[i].Clear();
    }

    // ---- Every frame

    // MayRise: it is an ordinary night and he is not in the room. When he comes in they all go to bed, for of him they are afraid too.
    public void Step(float delta, VampirePrey[] now, bool mayRise, int players)
    {
        for (int i = 0; i < All.Length; i++)
        {
            Vampire one = All[i];
            one.Since += delta;
            switch (one.Mood)
            {
                case VampireMood.Sniffs: Sniff(i, delta, now, mayRise, players); break;
                case VampireMood.Wakes:
                    if (one.Since >= ClimbsFor) Enter(i, mayRise ? VampireMood.Hunts : VampireMood.Returns);
                    break;
                case VampireMood.Hunts: Hunt(i, delta, now, mayRise); break;
                case VampireMood.Cowers: Cower(i, delta, now, mayRise); break;
                case VampireMood.Bites: Bite(i, delta, now); break;
                case VampireMood.Seeks: Seek(i, delta, now, mayRise); break;
                case VampireMood.Returns: Return(i, delta, mayRise); break;
                case VampireMood.LiesDown:
                    if (one.Since < GoesInFor) break;
                    one.Rings = one.IsFull ? 0 : 1;
                    Enter(i, VampireMood.Sleeps);
                    one.Since = LiesBack;
                    break;
                case VampireMood.Shut:
                    if (one.Since < ShutFor) break;
                    // He listens before he comes after somebody again.
                    one.Rings = 1;
                    Enter(i, mayRise ? VampireMood.Sniffs : VampireMood.Sleeps);
                    break;
            }
        }
    }

    void Sniff(int i, float delta, VampirePrey[] now, bool mayRise, int players)
    {
        Vampire one = All[i];
        if (!mayRise || one.Since >= SniffsFor)
        {
            Enter(i, VampireMood.Sleeps);
            return;
        }
        if (one.Since < Grace) return;
        int loudest = -1;
        for (int body = 0; body < now.Length; body++) if (now[body].IsThere && Flat(now[body].At - beds[i].At) < Heard(now[body])) loudest = body;
        stirred[i] = Mathf.Max(0f, stirred[i] + (loudest >= 0 ? delta : -delta));
        if (stirred[i] >= Notices) Wake(i, loudest, players);
    }

    static float Heard(VampirePrey one) => Mathf.Max(one.Voice, one.Speed < Still ? 0f : one.IsLow ? HearsLow : one.Speed < Runs ? HearsWalk : HearsRun);

    // He smells blood, so in his own room he needs no light and no line of sight.
    int Choose(int i, VampirePrey[] now)
    {
        int best = -1;
        float closest = float.PositiveInfinity;
        for (int body = 0; body < now.Length; body++)
        {
            if (!now[body].IsThere || Array.Exists(All, v => v != All[i] && v.Prey == body && v.Mood == VampireMood.Bites)) continue;
            float far = Flat(now[body].At - All[i].At) - (body == All[i].Prey ? 2f : 0f);
            if (far < closest) (best, closest) = (body, far);
        }
        return best;
    }

    void Hunt(int i, float delta, VampirePrey[] now, bool mayRise)
    {
        Vampire one = All[i];
        int prey = Choose(i, now);
        if (!mayRise || one.Since > HuntsFor)
        {
            Enter(i, VampireMood.Returns);
            return;
        }
        if (prey < 0)
        {
            // Into a hiding place: he stands before it. Out of the room: he stays at the door.
            if (one.Prey >= 0 && now[one.Prey].HasHidden) goals[i] = now[one.Prey].Front;
            Enter(i, VampireMood.Seeks);
            return;
        }
        one.Prey = prey;
        goals[i] = now[prey].At;
        if (Burns(i, delta, now))
        {
            Enter(i, VampireMood.Cowers);
            return;
        }
        Vector3 to = now[prey].At - one.At;
        if (Flat(to) < Reach && Mathf.Abs(to.y) < HighReach)
        {
            Enter(i, VampireMood.Bites);
            return;
        }
        // In pushes: three steps that are too fast, and one that hangs.
        float push = one.Since * 0.9f % 1f;
        Walk(i, now[prey].At, Fast * Mathf.Lerp(0.72f, 1.12f, Mathf.SmoothStep(0f, 1f, Mathf.Sin(push * Mathf.PI) * 1.4f)), delta);
    }

    // A torch that shines in his face, from near enough.
    bool IsLit(int i, VampirePrey[] now, out Vector3 from)
    {
        Vector3 face = All[i].At + Vector3.up * Chest;
        foreach (VampirePrey one in now)
        {
            from = one.At;
            if (one.HasLight && (face - one.Eye).magnitude < LightReach && Vector3.Angle(one.Beam, face - one.Eye) < LightHalf && ground.Sees(All[i].At, one.At)) return true;
        }
        from = default;
        return false;
    }

    bool Burns(int i, float delta, VampirePrey[] now)
    {
        burns[i] = IsLit(i, now, out _) ? burns[i] + delta : 0f;
        return burns[i] >= LightHurts;
    }

    void Cower(int i, float delta, VampirePrey[] now, bool mayRise)
    {
        Vampire one = All[i];
        if (IsLit(i, now, out Vector3 from))
        {
            (dark[i], one.Lit) = (0f, one.Lit + delta);
            Vector3 away = Vector3.ProjectOnPlane(one.At - from, Vector3.up).normalized;
            Face(one, -away, delta);
            if (ground.Stands(one.At + away * (BacksOff * delta), Near, out Vector3 floor)) one.At = floor;
        }
        else dark[i] += delta;
        if (!mayRise || one.Lit >= LightEnough) Enter(i, VampireMood.Returns);
        else if (dark[i] >= LightLeaves) Enter(i, VampireMood.Hunts);
    }

    void Bite(int i, float delta, VampirePrey[] now)
    {
        Vampire one = All[i];
        Vector3 to = Vector3.ProjectOnPlane(now[one.Prey].At - one.At, Vector3.up);
        Face(one, to, delta);
        bool hasHit = one.Since >= BiteHits, hadHit = one.Since - delta >= BiteHits;
        if (hasHit && !hadHit)
        {
            // Gone in the last moment: a door, a hiding place, or he has him.
            if (!now[one.Prey].IsThere || to.magnitude > Reach * 1.7f)
            {
                Enter(i, VampireMood.Hunts);
                return;
            }
            one.IsFull = true;
            bitten(i, one.Prey);
        }
        if (one.Since >= BitesFor) Enter(i, VampireMood.Returns);
    }

    void Seek(int i, float delta, VampirePrey[] now, bool mayRise)
    {
        Vampire one = All[i];
        if (!mayRise)
        {
            Enter(i, VampireMood.Returns);
            return;
        }
        if (Choose(i, now) >= 0)
        {
            Enter(i, VampireMood.Hunts);
            return;
        }
        // Since only counts while he stands there and sniffs.
        if (Walk(i, goals[i], SeekSpeed, delta))
        {
            if (one.Since < 0f) one.Since = 0f;
            if (one.Prey >= 0 && now[one.Prey].HasHidden) Face(one, now[one.Prey].At - one.At, delta);
        }
        else one.Since = -0.01f;
        if (one.Since > SniffsStanding) Enter(i, VampireMood.Returns);
    }

    void Return(int i, float delta, bool mayRise)
    {
        Vampire one = All[i];
        if (!Walk(i, beds[i].Beside, mayRise ? Slow : Flees, delta)) return;
        if (Face(one, Quaternion.Euler(0f, beds[i].Outward, 0f) * Vector3.forward, delta)) Enter(i, VampireMood.LiesDown);
    }

    // ---- On his feet

    // True when he is there.
    bool Walk(int i, Vector3 to, float speed, float delta)
    {
        Vampire one = All[i];
        untilRoute[i] -= delta;
        if (untilRoute[i] <= 0f || ways[i].Count == 0)
        {
            untilRoute[i] = RouteEvery;
            ways[i].Clear();
            ground.Route(one.At, to, ways[i]);
        }
        if (ways[i].Count == 0) return true;
        float left = speed * delta;
        while (ways[i].Count > 0)
        {
            Vector3 step = ways[i][0] - one.At;
            float far = Flat(step);
            // The last bit is only for somebody who stands on something he cannot climb.
            if (far <= Mathf.Max(left, 0.03f))
            {
                one.At = ways[i][0];
                left -= far;
                ways[i].RemoveAt(0);
                continue;
            }
            Face(one, step, delta);
            Vector3 next = one.At + step * (left / far);
            one.At = ground.Stands(next, 0f, out Vector3 floor) ? floor : next;
            return false;
        }
        return true;
    }

    static bool Face(Vampire one, Vector3 to, float delta)
    {
        if (Flat(to) < 0.02f) return true;
        float wanted = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        one.Turn = Mathf.MoveTowardsAngle(one.Turn, wanted, TurnSpeed * delta);
        return Mathf.Abs(Mathf.DeltaAngle(one.Turn, wanted)) < 3f;
    }

    static float Flat(Vector3 way) => new Vector2(way.x, way.z).magnitude;
}
