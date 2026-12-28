using System;

// How somebody pulls himself loose, on his own computer: all the way to the left, all the way to the right, and again. The same side twice does nothing. On a hook he swings like this, on a cross he throws himself against the ropes.
public class KnotPull
{
    // Strands for every time he gets to the other side: some fifteen times, a second each for whoever takes it easy.
    public const float Each = 0.41f;
    // A second, from -1 at the left to 1 at the right.
    const float Goes = 3.1f, Falls = 1.6f;

    int side, goal;

    // Where he is now, from -1 to 1.
    public float At { get; private set; }
    // What was worn away in this step.
    public float Gained { get; private set; }

    public void Stop() => (At, Gained, side, goal) = (0f, 0f, 0, 0);

    // Held is -1 for left, 1 for right and 0 for nothing. A short press is enough: he goes on until he is there.
    public void Step(float delta, int held)
    {
        Gained = 0f;
        if (held != 0) goal = held;
        float most = (goal == 0 ? Falls : Goes) * delta;
        At += Math.Clamp(goal - At, -most, most);
        if (goal == 0 || Math.Abs(goal - At) > 0.001f) return;
        if (side != goal) (side, Gained) = (goal, Each);
        if (held == 0) goal = 0;
    }
}
