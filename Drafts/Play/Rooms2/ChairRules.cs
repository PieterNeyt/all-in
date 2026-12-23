using System;

[Serializable]
public class ChairState
{
    // The chair every body sits on, or -1.
    public int[] Sits = { -1, -1 };
    // One bit for every cord.
    public int Pulled;
    // How many places every row has moved up.
    public int[] Moved = Array.Empty<int>();
    public int LastRow = -1, Drops;
}

// Pairs of chairs hang together below the floor: whoever is heavier goes down, and the other one goes up. High enough to reach the cord above it.
public class ChairRules
{
    public const int Cords = 3;
    public const float Highest = 1.25f;
    // The lightest difference that lifts all the way, in kilos.
    const float Whole = 30f;

    // Of every pair: the chair below the cord, and the other one.
    public readonly int[] Below, Beside, RowOf;
    readonly ChairState state;

    public bool IsDone => state.Pulled == (1 << Cords) - 1;

    public ChairRules(ChairState state, int[] below, int[] beside, int[] rowOf, int rows)
    {
        (this.state, Below, Beside, RowOf) = (state, below, beside, rowOf);
        if (state.Moved.Length == 0) state.Moved = new int[rows];
    }

    static float Weight(ChairState state, int chair, float[] mass) => (state.Sits[0] == chair ? mass[0] : 0f) + (state.Sits[1] == chair ? mass[1] : 0f);

    // How high the chair below the cord hangs, from 0 to 1. An empty chair stays where it is.
    public static float Lift(ChairState state, int below, int beside, float[] mass)
    {
        float own = Weight(state, below, mass);
        return own == 0f ? 0f : Math.Clamp((Weight(state, beside, mass) - own) / Whole, 0f, 1f);
    }

    public bool Sit(int body, int chair)
    {
        if (state.Sits[0] == chair || state.Sits[1] == chair || state.Sits[body] >= 0) return false;
        state.Sits[body] = chair;
        return true;
    }

    // The whole row moves up one place.
    public bool Rise(int body, float[] mass)
    {
        int chair = state.Sits[body];
        if (chair < 0) return false;
        int pair = Array.IndexOf(Beside, chair);
        if (pair >= 0 && Lift(state, Below[pair], chair, mass) > 0.3f) state.Drops++;
        state.Sits[body] = -1;
        int row = RowOf[chair];
        if (row < 0) return true;
        state.Moved[row]++;
        state.LastRow = row;
        return true;
    }

    public bool Pull(int body, int cord, float[] mass)
    {
        if ((state.Pulled & 1 << cord) != 0 || state.Sits[body] != Below[cord] || Lift(state, Below[cord], Beside[cord], mass) < 0.9f) return false;
        state.Pulled |= 1 << cord;
        return true;
    }
}
