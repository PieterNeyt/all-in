using System;
using System.Collections.Generic;

[Serializable]
public class LibraryState
{
    // How many of the knocking books are out, and how many of the books upstairs.
    public int Out, Up;
    public float[] Places = new float[LibraryRules.Books];
    public int Rider = -1, Pusher = -1, Wrong;
    // Along the wall. To the left for whoever looks at the books.
    public float Ladder = LibraryRules.Start;
    // Upstairs: on which wall and which shelf the next book is, one after the other.
    public int[] Walls = new int[LibraryRules.Above], Shelves = new int[LibraryRules.Above];
    // The star on the floor burns only while somebody looks at it.
    public bool IsLit;
    // Wrong ones upstairs, how often a book held on because nobody watched the star, and which book that was.
    public int Mistakes, Held, Last = -1;
    // Things that only answer.
    public int Spins, Knocks, Drops;
    // What the big book has written down, as places in LibraryGame.Written.
    public List<int> Told = new List<int>();
    public bool HasMenu;
}

// First some books knock behind the shelves: only who stands on the ladder hears them, and only who stands on the floor can move the ladder.
// Then the floor shows from above which book is next, for as long as one looks down. The other one has the shelves behind him.
public class LibraryRules
{
    public const int Books = 3, Above = 4, FirstWall = 2, LastWall = 7, Low = 1, High = 3;
    public const float Reach = 2.6f, Start = 1.2f, Speed = 1.1f, HighBook = -2.2f, Grace = 0.6f;
    const float Apart = 1.7f, LastApart = 1.2f, Near = 0.3f, Kinder = 0.08f, Kindest = 0.7f, Rests = 1.2f, Sulks = 3f;

    readonly LibraryState state;
    readonly float[] unseen = { 100f, 100f };
    float dark;

    public bool IsDone => state.Up == Above;
    public bool IsUpstairs => state.Out == Books;
    public float Target => state.Places[Math.Min(state.Out, Books - 1)];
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
        if (IsDone) return;
        // A low one and a high one are always among them: each of the two bodies is needed at the shelves once.
        int[] shelves = { Low, High, chance.Next(Low, High + 1), Low + 1 };
        int wall = 1;
        for (int i = 0; i < Above; i++)
        {
            int other = chance.Next(i, Above), next;
            (shelves[i], shelves[other]) = (shelves[other], shelves[i]);
            do next = chance.Next(FirstWall, LastWall + 1);
            while (Between(next, wall) > 3 || Array.IndexOf(state.Walls, next, 0, i) >= 0);
            (state.Walls[i], state.Shelves[i], wall) = (next, shelves[i], next);
        }
    }

    // How many walls further, the short way around.
    static int Between(int a, int b) => Math.Min((a - b + 8) % 8, (b - a + 8) % 8);

    public bool Climb(int body, bool isThin)
    {
        if (!isThin || state.Rider >= 0 || IsUpstairs) return false;
        if (state.Pusher == body) state.Pusher = -1;
        state.Rider = body;
        return true;
    }

    public bool Grab(int body, bool isStrong)
    {
        if (!isStrong || state.Pusher >= 0 || state.Rider == body || IsUpstairs) return false;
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
        if (state.Rider != body || IsUpstairs || Math.Abs(at - state.Ladder) > 1.3f) return false;
        if (Math.Abs(at - Target) > Tolerance)
        {
            state.Wrong++;
            return true;
        }
        (state.Out, state.Wrong) = (state.Out + 1, 0);
        if (IsUpstairs) (state.Rider, state.Pusher) = (-1, -1);
        return true;
    }

    // Who of the two looks down at the star from above. True when it begins to burn or goes out.
    public bool Watch(bool first, bool second, float delta)
    {
        dark -= delta;
        (unseen[0], unseen[1]) = (first ? 0f : unseen[0] + delta, second ? 0f : unseen[1] + delta);
        bool isLit = IsUpstairs && !IsDone && dark <= 0f && Math.Min(unseen[0], unseen[1]) < Grace;
        if (isLit == state.IsLit) return false;
        state.IsLit = isLit;
        return true;
    }

    // Low ones are stuck and need somebody strong, high ones somebody tall.
    public static bool Fits(int shelf, bool isTall) => shelf == Low ? !isTall : shelf != High || isTall;

    // One pulls while the other one watches. Whoever plays alone may do both.
    public bool Take(int body, int wall, int shelf, bool isTall, bool isAlone)
    {
        if (!IsUpstairs || IsDone || dark > 0f || !isAlone && !Fits(shelf, isTall)) return false;
        for (int i = 0; i < state.Up; i++) if (state.Walls[i] == wall && state.Shelves[i] == shelf) return false;
        state.Last = wall * 4 + shelf;
        if (!state.IsLit || !isAlone && unseen[1 - body] >= Grace)
        {
            state.Held++;
            return true;
        }
        bool isRight = state.Walls[state.Up] == wall && state.Shelves[state.Up] == shelf;
        if (isRight) state.Up++;
        else state.Mistakes++;
        (state.IsLit, dark) = (false, isRight ? Rests : Sulks);
        return true;
    }

    public void Tell(int sentence)
    {
        if (!state.Told.Contains(sentence)) state.Told.Add(sentence);
    }
}
