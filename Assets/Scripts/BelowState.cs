using System;
using UnityEngine;

public enum BelowStep { Kitchen, Tool, First, Second, Maiden, Out, Gone }
public enum BelowHold { None, Rail, Rack }
public enum BelowWork { Walk, Stir, Chop, Write, Listen, Peek, Stare }
public enum BelowUse { Bell, Cold, Key, Cleaver, Door, Tool, LeverA, LeverB, Lid, Ring, Free, Struck, Crushed }

// Everything both computers have to know. Body 0 is the big one, 1 the thin one.
[Serializable]
public class BelowState
{
    public BelowStep Step;
    // Everything that moves by itself follows from this one: the rail and the blade.
    public float Clock;
    public bool HasKey, IsShutIn, IsOccupied, IsLidShut, IsPulledA, IsPulledB, IsPlateDown, IsComing;
    // Whose: -1 is nobody, and for the cleaver 2 is the wall.
    public int CleaverBy = -1, ColdBy = -1;
    // From 0 to 1.
    public float Cold, A, B, Press, Lid;
    public BelowWork Work;
    // How sure he is that he sees somebody, from 0 to 4.
    public int Alarm;
    public BelowBound[] Bound = { new BelowBound(), new BelowBound() };
    // Counters: whoever shows them compares with what it showed before.
    public int Rings, DeskRings, Rattles, Cuts, Crushes, Stretches, Hint, Clunks;
}

// Somebody who hangs or lies somewhere until the other one comes.
[Serializable]
public class BelowBound
{
    public BelowHold By;
    public int Straps, Hook, Frees;
    public float Left;
    public Vector3 FreeAt;
}

// What follows from the state alone, so what both computers can work out.
public static class BelowLook
{
    public const int Big = 0, Thin = 1, Nobody = -1, Wall = 2, AllStraps = 3, Hooks = 12;
    public const float BladePeriod = 5.2f, BladeSwing = 26f, BladeLong = 6.7f, PressDown = 2.2f, SpikesHigh = 3f;
    static readonly Vector3 Blade = BelowMap.Comfort + new Vector3(3.85f, 0f, 3.2f);

    public static float RailSpeed = 0.2f, PressSeconds = 9f;

    public static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    public static float Length(Vector3[] rail)
    {
        float all = 0f;
        for (int i = 0; i < rail.Length; i++) all += Vector3.Distance(rail[i], rail[(i + 1) % rail.Length]);
        return all;
    }

    public static Vector3 HookAt(Vector3[] rail, float railLong, int hook, float clock, out Vector3 along)
    {
        float metres = Mathf.Repeat(1.2f + hook * railLong / Hooks + clock * RailSpeed, railLong);
        int i = 0;
        while (true)
        {
            Vector3 from = rail[i], step = rail[(i + 1) % rail.Length] - from;
            float part = step.magnitude;
            along = step.normalized;
            if (metres <= part || i == rail.Length - 1) return from + along * metres;
            metres -= part;
            i++;
        }
    }

    public static float BladeAngle(float clock) => BladeSwing * Mathf.Sin(clock * 2f * Mathf.PI / BladePeriod);

    // Asked on the computer that plays this body, because only that one knows exactly where it is.
    public static bool IsStruck(float clock, Vector3 place, float radius)
    {
        float at = Blade.x + Mathf.Sin(BladeAngle(clock) * Mathf.Deg2Rad) * BladeLong;
        return Mathf.Abs(place.z - Blade.z) < 0.05f + radius && Mathf.Abs(place.x - at) < 0.45f + radius * 0.6f;
    }

    // Only while it comes down. After that it is solid, and who fits below it is safe.
    public static bool IsCrushed(BelowState now, Vector3 place, float tall)
    {
        Vector3 at = place - BelowMap.Comfort;
        return IsPressing(now) && now.Press > 0f && now.Press < 1f && at.x < -4.55f && at.z > 3.6f && SpikesHigh - now.Press * PressDown < tall - 0.12f;
    }

    static bool IsPressing(BelowState now) => now.Step == BelowStep.Second || now.Step == BelowStep.First && now.IsPulledA;

    public static bool IsInCold(Vector3 place) => place.x > 3.75f && place.x < 7.6f && place.z > 1.1f;

    public static bool IsLevers(BelowState now) => now.Step == BelowStep.First || now.Step == BelowStep.Second;

    // The part that both computers work out for themselves in between.
    public static void Drift(BelowState now, float delta)
    {
        now.Clock += delta;
        now.Cold = Mathf.MoveTowards(now.Cold, now.ColdBy != Nobody ? 1f : 0f, delta / (now.ColdBy != Nobody ? 1.1f : 2.4f));
        now.A = Mathf.MoveTowards(now.A, now.IsPulledA ? 1f : 0f, delta / (now.IsPulledA ? 0.25f : 1.4f));
        now.B = Mathf.MoveTowards(now.B, now.IsPulledB ? 1f : 0f, delta / 0.3f);
        now.Press = Mathf.MoveTowards(now.Press, IsPressing(now) ? 1f : 0f, delta / (IsPressing(now) ? PressSeconds : 5f));
        now.Lid = Mathf.MoveTowards(now.Lid, now.IsLidShut ? 1f : 0f, delta / 0.9f);
        foreach (BelowBound bound in now.Bound) if (bound.By != BelowHold.None) bound.Left = Mathf.Max(0f, bound.Left - delta);
    }

    // What the dot says at a thing, and whether it does something.
    public static (string words, bool can) See(BelowState now, BelowUse use, int body, Vector3 place, bool isAlone)
    {
        if (now.Bound[body].By != BelowHold.None) return ("", false);
        BelowBound other = now.Bound[1 - body];
        switch (use)
        {
            case BelowUse.Bell: return now.Step == BelowStep.Kitchen ? ("Ring for service", true) : ("", false);
            case BelowUse.Cold:
                if (now.ColdBy != Nobody) return ("", false);
                if (IsInCold(place)) return ("Push", true);
                return body == Big ? ("Hold it open", true) : isAlone ? ("Let the big one hold it", true) : (Prompts.Other("Only the big one can open this"), false);
            case BelowUse.Key: return now.HasKey ? ("", false) : body == Thin ? ("Take the key", true) : (Prompts.Other("Only the tall one can reach it"), false);
            case BelowUse.Cleaver: return now.CleaverBy != Nobody ? ("", false) : now.Work == BelowWork.Chop ? ("He is using it", false) : ("Borrow the cleaver", true);
            case BelowUse.Door:
                if (now.Step != BelowStep.Kitchen) return ("", false);
                if (!now.HasKey) return ("Locked. The key is kept cold", false);
                if (now.CleaverBy == Nobody) return ("Not without the cleaver", false);
                return other.By != BelowHold.None ? ("Not without the other one", false) : ("Unlock", true);
            case BelowUse.Tool: return now.Step != BelowStep.Tool ? ("", false) : now.CleaverBy == body || isAlone ? ("Hang it back", true) : ("The cleaver goes here", false);
            case BelowUse.LeverA: return now.Step == BelowStep.Tool ? ("Stuck", false) : IsLevers(now) && !now.IsPulledA ? ("Pull", true) : ("", false);
            case BelowUse.LeverB: return now.Step == BelowStep.Tool ? ("Stuck", false) : IsLevers(now) && !now.IsPulledB ? ("Pull", true) : ("", false);
            case BelowUse.Lid:
                if (now.Step != BelowStep.Maiden || now.IsLidShut) return ("", false);
                if (!now.IsOccupied) return (body == Thin ? "Quiet time. Step in" : "Nobody is in it", false);
                return body == Big ? ("Shut it", true) : ("", false);
            case BelowUse.Ring: return now.Step == BelowStep.Tool || IsLevers(now) ? ("Ring", true) : ("", false);
            case BelowUse.Free: return other.By == BelowHold.Rail ? (other.Straps == AllStraps ? "Lift" : "Higher", true) : other.By == BelowHold.Rack ? ("Turn it back", true) : ("", false);
            default: return ("", true);
        }
    }

    // A few words after a long time without anything new.
    public static string HintOf(BelowState now, int body)
    {
        bool isBig = body == Big;
        if (now.Bound[body].By != BelowHold.None) return "Only the other one can get you loose. Call";
        if (now.Bound[1 - body].By != BelowHold.None) return now.Bound[1 - body].By == BelowHold.Rail ? "Lift the other one off the hook" : "Turn the rack back, quickly";
        if (now.IsComing && now.Step != BelowStep.Maiden) return "He is coming. Crouch behind something";
        switch (now.Step)
        {
            case BelowStep.Kitchen:
                if (!now.HasKey && now.ColdBy == Big) return isBig ? "Stay there" : "It hangs high, in the cold";
                if (!now.HasKey) return isBig ? "You can hold the cold door" : "The cold door needs somebody strong";
                if (now.CleaverBy == Nobody) return isBig ? "The bell calls him away" : "Take the cleaver when he is away";
                return "The door to Guest Comfort";
            case BelowStep.Tool: return "One tool is missing on the wall. Hang the cleaver there";
            case BelowStep.First:
                if (isBig) return now.IsPulledA ? "Now pull your lever" : "Stand on the plate, past the blade. It holds the first lever";
                return now.IsPlateDown ? "Pull the lever below the press, and get out" : "The first lever is below the press. It needs the plate";
            case BelowStep.Second: return isBig ? "You fit below the press. Crawl to the lever" : now.IsPulledA ? "Now pull your lever" : "Past the blade. Pull right after the big one";
            case BelowStep.Maiden:
                if (now.IsLidShut) return isBig ? "Hide. Low, behind the desk" : "Stay in there. Quiet time";
                return isBig ? "Shut the maiden on the thin one. Then hide" : "Quiet time. You are thin enough for the maiden";
            case BelowStep.Out: return "Out. Both of you";
            default: return "";
        }
    }
}
