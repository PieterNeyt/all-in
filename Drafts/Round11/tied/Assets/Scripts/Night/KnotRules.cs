using System;

[Serializable]
public class KnotState
{
    // By number of the body: how many good pulls the ropes have given way to.
    public int[] Pulls = new int[4];
    // Only goes up; who rang last, and the room where he heard him.
    public int Calls, Caller, Room;
}

// How ropes come loose. Only where it is decided.
public class KnotRules
{
    // The fastest pull with its rest lasts 3 s, so nobody who asks more often is right.
    public const int Needs = 18, Slip = 1, SlipNear = 3;
    public const float Every = 2.8f, CallEvery = 20f;

    readonly KnotState state;
    readonly float[] last = new float[4];
    float called = -CallEvery;

    public KnotRules(KnotState state) => this.state = state;

    // True when he is free.
    public bool Loosen(int body, float now)
    {
        if (now - last[body] < Every) return false;
        last[body] = now;
        return ++state.Pulls[body] >= Needs;
    }

    public void Tighten(int body, bool isNear) => state.Pulls[body] = Math.Max(0, state.Pulls[body] - (isNear ? SlipNear : Slip));

    public bool Call(int body, int room, float now)
    {
        if (now - called < CallEvery) return false;
        (called, state.Caller, state.Room) = (now, body, room);
        state.Calls++;
        return true;
    }
}

public enum KnotWhat { Nothing, Pulled, Slipped, Call }

// One pull at the ropes, on the computer of whoever lies there: hold on until the bed creaks, and let go at once.
public class KnotPull
{
    public const float Soonest = 1.2f, Latest = 2.8f, Window = 0.6f, Rests = 1.8f, RestsLong = 3f, RestsEarly = 0.8f;

    float held, creaks, rest;

    public bool IsPulling { get; private set; }
    public bool IsNow => IsPulling && held >= creaks;
    public bool IsResting => rest > 0f;

    // The part says when the bed creaks, from 0 to 1.
    public void Begin(float part) => (IsPulling, held, creaks) = (true, 0f, Soonest + (Latest - Soonest) * part);

    // Moving while he stands at the door.
    public void Lose() => rest = RestsLong;

    public void Stop() => (IsPulling, rest) = (false, 0f);

    public KnotWhat Step(float delta, bool isHeld)
    {
        rest -= delta;
        if (!IsPulling) return KnotWhat.Nothing;
        if (!isHeld) return End(IsNow ? KnotWhat.Pulled : KnotWhat.Nothing, IsNow ? Rests : RestsEarly);
        held += delta;
        return held > creaks + Window ? End(KnotWhat.Slipped, RestsLong) : KnotWhat.Nothing;
    }

    KnotWhat End(KnotWhat what, float rests)
    {
        (IsPulling, rest) = (false, rests);
        return what;
    }
}
