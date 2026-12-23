using System;

[Serializable]
public class ClockState
{
    // Who hangs on the lever, how long it stays down, and how often it went back too early.
    public int Holder = -1, Late;
    public float Left;
    // How many hours have struck. Seven is breakfast.
    public int Hour, Hits;
    // Where the pendulum is, in seconds. It stands still while the host holds his breath.
    public float Swing, Breath;
    public bool HasBreathed;
}

// The lever is too high for one and too stiff for the other. While it is down every walk of both under the pendulum in one swing counts as an hour.
public class ClockRules
{
    public const int Breakfast = 7;
    public const float Period = 6.9f, Loop = Period * 7f, BreathTime = 5f;
    const float First = 75f, Kinder = 15f;
    const int BreathAt = 3, Lost = 3;

    readonly ClockState state;
    readonly float[] crossed = { -100f, -100f };
    readonly int[] sides = new int[2];
    float now;

    public bool IsDone => state.Hour >= Breakfast;
    public bool IsDown => state.Left > 0f;

    public ClockRules(ClockState state) => this.state = state;

    // How long the lever stays down, in seconds.
    public static float Whole(ClockState state) => First + Kinder * state.Late;

    public bool Grab(int body, bool isTall)
    {
        if (!isTall || state.Holder >= 0 || IsDown || IsDone) return false;
        state.Holder = body;
        return true;
    }

    public bool Leave(int body)
    {
        if (state.Holder != body) return false;
        state.Holder = -1;
        return true;
    }

    // Somebody pulls at whoever hangs on the lever.
    public bool Tug(int body)
    {
        if (state.Holder < 0 || state.Holder == body) return false;
        (state.Holder, state.Left) = (-1, Whole(state));
        return true;
    }

    // On which side of the pendulum somebody stands: -1, 1, or 0 in its way. True when the clock strikes.
    public bool Stand(int body, int side)
    {
        if (side == 0 || side == sides[body]) return false;
        bool isFirst = sides[body] == 0;
        sides[body] = side;
        if (isFirst || !IsDown || IsDone) return false;
        crossed[body] = now;
        int other = 1 - body;
        // Together is: before the pendulum was back.
        if (sides[other] != side || now - crossed[other] > Period / 2f) return false;
        crossed[0] = crossed[1] = -100f;
        state.Hour++;
        if (state.Hour == BreathAt && !state.HasBreathed) (state.HasBreathed, state.Breath) = (true, BreathTime);
        return true;
    }

    public void Hit(int body)
    {
        // Thrown to the other side is not walked through.
        (sides[body], crossed[body]) = (0, -100f);
        state.Hits++;
        if (!IsDone && state.Hour > 0) state.Hour--;
    }

    // True when the others have to know about it.
    public bool Step(float delta)
    {
        if (state.Breath > 0f)
        {
            state.Breath = Math.Max(0f, state.Breath - delta);
            return state.Breath == 0f;
        }
        now += delta;
        float before = state.Swing;
        state.Swing = (state.Swing + delta) % Loop;
        bool isBeat = (int)(before / Period * 2f) != (int)(state.Swing / Period * 2f);
        if (!IsDown || IsDone) return isBeat;
        state.Left = Math.Max(0f, state.Left - delta);
        if (IsDown) return isBeat;
        (state.Late, state.Hour) = (state.Late + 1, Math.Max(0, state.Hour - Lost));
        return true;
    }
}
