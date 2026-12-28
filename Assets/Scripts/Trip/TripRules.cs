using System;
using System.Collections.Generic;
using System.Linq;

public enum TripWhat : byte { Fingers, Melt, Throat, Balloons, Paper, AllFaces, Fold, Tiny, Finale, Zipper, Landing }

public enum TripKind : byte { Green, Blue, Red }

public struct TripTurn
{
    public TripWhat What;
    public float From, Length;
}

// What everybody knows about the trips of tonight. By body.
[Serializable]
public class TripsState
{
    // A bit for every body: the person who plays it now has seen the finale to its end in this game.
    public int Had;
    // Since he ate; below 0 for whoever is sober.
    public float[] Seconds = { -1f, -1f, -1f, -1f };
    // By TripKind: what he ate last.
    public int[] Kind = new int[4];
    // A bit for every body: who plays it now ate one tonight.
    public int Ate;
    // A bit for every TripWhat that he gets, with how it ends: the finale or the landing.
    public int[] Acts = new int[4];
    public uint[] Seeds = new uint[4];
    // Only goes up: how often each body was sick of it.
    public int[] Sick = new int[4];
}

// By person and not by body: bodies can be swapped. Kept with the game.
[Serializable]
public class TripBook
{
    [Serializable]
    public class Page
    {
        public string Person;
        // Has seen the finale to its end.
        public bool HasHad;
        // The seed of the night in which he ate last.
        public uint Night;
    }

    public List<Page> Pages = new List<Page>();
}

// Who may eat, which acts he gets, and when it is over. Without the scene. Only what Turns gives is needed on every computer, the rest runs where it is decided.
public class TripRules
{
    // Nothing at all, then what he gets with a breath in between, then how it ends. In seconds.
    public const float Quiet = 8f, Breath = 1.2f, FinaleLong = 31.5f, LandingLong = 5f;
    // How far in the landing he is sick. After the finale it is when he lies on the floor.
    public const float LandingSick = 2.4f;
    // How long the hand is on its way to the mouth.
    public const float Eats = 1.7f;
    public const int Kinds = 3;
    // How long the key stays down, how near nobody may be who hunts, in metres, and how long he is left alone after it.
    public const float Holds = 1.5f, Clear = 12f, After = 3f;
    // By TripWhat.
    static readonly float[] lengths = { 8f, 14f, 11f, 11f, 11f, 11f, 11f, 7f, FinaleLong, 10.5f, LandingLong };
    // By TripKind: your own flesh, a castle of paper and toys, a party that goes wrong.
    static readonly TripWhat[][] inside =
    {
        new[] { TripWhat.Fingers, TripWhat.Melt, TripWhat.Throat },
        new[] { TripWhat.Paper, TripWhat.Fold, TripWhat.Tiny },
        new[] { TripWhat.Balloons, TripWhat.AllFaces, TripWhat.Zipper },
    };
    static readonly TripWhat[] All = inside.SelectMany(acts => acts).ToArray();

    readonly TripsState state;
    // Of whoever trips now, by body.
    readonly TripBook.Page[] pages = new TripBook.Page[4];
    TripBook book = new TripBook();
    // Seconds, by body: how long he is still left alone.
    readonly float[] after = new float[4];

    public TripRules(TripsState state) => this.state = state;

    public TripBook Kept { get => book; set => book = value; }

    public static bool Has(int bits, int which) => (bits >> which & 1) != 0;
    public static TripKind KindOf(TripWhat act) => (TripKind)Array.FindIndex(inside, acts => Array.IndexOf(acts, act) >= 0);
    public static bool HasFinale(int acts) => Has(acts, (int)TripWhat.Finale);
    public static int ActsOf(TripKind kind, bool hasFinale) => inside[(int)kind].Aggregate(1 << (int)(hasFinale ? TripWhat.Finale : TripWhat.Landing), (bits, one) => bits | 1 << (int)one);

    public static float EndingFrom(int acts) => Quiet + All.Where(c => Has(acts, (int)c)).Sum(c => lengths[(int)c] + Breath);
    public static float WakesAt(int acts) => EndingFrom(acts) + (HasFinale(acts) ? FinaleLong : LandingLong);
    static float SickAt(int acts) => HasFinale(acts) ? WakesAt(acts) : EndingFrom(acts) + LandingSick;
    // On tiptoe with the head back.
    public static bool IsRapt(float seconds, int acts) => HasFinale(acts) && seconds >= EndingFrom(acts) && seconds < WakesAt(acts);

    // Only while the clock runs, alive and on his own feet, and never through the end of the game.
    public static bool MayTrip(bool isPlaying, bool isOut, bool isLoose, bool isTaken, bool isFrontDoorLit, bool isLastDay) => isPlaying && isOut && isLoose && !isTaken && !isFrontDoorLit && !isLastDay;

    TripBook.Page PageOf(string person) => book.Pages.Find(p => p.Person == person);

    // The person behind a body can be another one than before. True when everybody has to know.
    public bool Know(int body, string person, uint night)
    {
        TripBook.Page page = PageOf(person);
        int had = With(state.Had, body, page is { HasHad: true }), ate = With(state.Ate, body, page != null && page.Night == night);
        if (had == state.Had && ate == state.Ate) return false;
        (state.Had, state.Ate) = (had, ate);
        return true;
    }

    static int With(int bits, int body, bool isOn) => isOn ? bits | 1 << body : bits & ~(1 << body);

    // Nobody who hunts begins with him.
    public bool IsSafe(int body) => state.Seconds[body] >= 0f || after[body] > 0f;

    public void Rest(float delta)
    {
        for (int body = 0; body < after.Length; body++) after[body] = Math.Max(0f, after[body] - delta);
    }

    public void Eat(int body, string person, TripKind kind, uint seed, uint night)
    {
        TripBook.Page page = PageOf(person);
        if (page == null) book.Pages.Add(page = new TripBook.Page { Person = person });
        pages[body] = page;
        page.Night = night;
        state.Ate |= 1 << body;
        (state.Seconds[body], state.Kind[body], state.Acts[body], state.Seeds[body]) = (0f, (int)kind, ActsOf(kind, !page.HasHad), seed);
    }

    public void Stop(int body) => state.Seconds[body] = -1f;

    // True when it is over. Whoever is pulled out of the finale before that gets it again.
    public bool Step(int body, float delta)
    {
        int acts = state.Acts[body];
        float before = state.Seconds[body], now = state.Seconds[body] = before + delta;
        if (before < SickAt(acts) && now >= SickAt(acts)) state.Sick[body]++;
        if (now < WakesAt(acts)) return false;
        pages[body].HasHad |= HasFinale(acts);
        Stop(body);
        after[body] = After;
        return true;
    }

    // The whole trip, the same on every computer. The tiny ones all point up, so before the finale they come last: right before what comes from above.
    public static List<TripTurn> Turns(uint seed, int acts)
    {
        var turns = new List<TripTurn>();
        float from = Quiet;
        foreach (TripWhat what in Shuffled(All, seed).Where(c => Has(acts, (int)c)).OrderBy(c => c == TripWhat.Tiny && HasFinale(acts)))
        {
            turns.Add(new TripTurn { What = what, From = from, Length = lengths[(int)what] });
            from += lengths[(int)what] + Breath;
        }
        TripWhat ending = HasFinale(acts) ? TripWhat.Finale : TripWhat.Landing;
        turns.Add(new TripTurn { What = ending, From = EndingFrom(acts), Length = lengths[(int)ending] });
        return turns;
    }

    static TripWhat[] Shuffled(TripWhat[] all, uint seed)
    {
        var order = (TripWhat[])all.Clone();
        var chance = new Random(unchecked((int)seed * 23 + 7));
        for (int i = order.Length - 1; i > 0; i--)
        {
            int other = chance.Next(i + 1);
            (order[i], order[other]) = (order[other], order[i]);
        }
        return order;
    }
}
