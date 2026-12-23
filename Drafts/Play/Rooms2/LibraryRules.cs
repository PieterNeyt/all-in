using System;
using System.Collections.Generic;

[Serializable]
public class LibraryState
{
    // How many of the books are out.
    public int Found;
    public float[] Places = new float[LibraryRules.Books];
    public int Rider = -1, Pusher = -1, Wrong;
    // Along the wall. To the left for whoever looks at the books.
    public float Ladder = LibraryRules.Start;
    // What the big book has written down, as places in LibraryGame.Written.
    public List<int> Told = new List<int>();
    public bool IsMenu;
}

// Some books knock behind the shelves. Only who stands on the ladder hears them, and only who stands on the floor can move the ladder.
public class LibraryRules
{
    public const int Books = 5;
    public const float Reach = 2.6f, Start = 1.2f, Speed = 1.1f, HighBook = -2.2f;
    const float Apart = 1.7f, LastApart = 1.2f, Near = 0.3f, Kinder = 0.08f, Kindest = 0.7f;

    readonly LibraryState state;

    public bool IsDone => state.Found == Books;
    public float Target => state.Places[Math.Min(state.Found, Books - 1)];
    // Whoever keeps guessing wrong gets help.
    public float Tolerance => Math.Min(Near + Kinder * state.Wrong, Kindest);

    public LibraryRules(LibraryState state, int seed)
    {
        this.state = state;
        var chance = new Random(seed);
        // The last one is the only book on its shelf; every other one is a walk away from the one before.
        state.Places[Books - 1] = HighBook;
        float last = Start;
        for (int i = 0; i < Books - 1; i++)
        {
            float next;
            do next = (float)(chance.NextDouble() * 2.0 - 1.0) * (Reach - 0.1f);
            while (Math.Abs(next - last) < (i == Books - 2 ? LastApart : Apart) || i == Books - 2 && Math.Abs(next - HighBook) < Apart);
            state.Places[i] = last = next;
        }
    }

    public bool Climb(int body, bool isThin)
    {
        if (!isThin || state.Rider >= 0 || IsDone) return false;
        if (state.Pusher == body) state.Pusher = -1;
        state.Rider = body;
        return true;
    }

    public bool Grab(int body, bool isStrong)
    {
        if (!isStrong || state.Pusher >= 0 || state.Rider == body || IsDone) return false;
        state.Pusher = body;
        return true;
    }

    public bool Leave(int body)
    {
        if (state.Rider != body && state.Pusher != body) return false;
        if (state.Rider == body) state.Rider = -1;
        if (state.Pusher == body) state.Pusher = -1;
        return true;
    }

    public bool Roll(float to, float delta)
    {
        to = Math.Clamp(to, -Reach, Reach);
        float way = Math.Clamp(to - state.Ladder, -Speed * delta, Speed * delta);
        state.Ladder += way;
        return Math.Abs(way) > 0.0005f;
    }

    public bool Pull(int body, float at)
    {
        if (state.Rider != body || IsDone || Math.Abs(at - state.Ladder) > 1.3f) return false;
        if (Math.Abs(at - Target) > Tolerance)
        {
            state.Wrong++;
            return true;
        }
        (state.Found, state.Wrong) = (state.Found + 1, 0);
        if (IsDone) (state.Rider, state.Pusher) = (-1, -1);
        return true;
    }

    public void Tell(int sentence)
    {
        if (!state.Told.Contains(sentence)) state.Told.Add(sentence);
    }
}
