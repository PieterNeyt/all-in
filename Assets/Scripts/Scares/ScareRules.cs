using System;
using System.Collections.Generic;

// The first five really make you jump, up to Towel both players get it. The rest is for one of the two only.
public enum Scare : byte
{
    DoorSlams, HostIsClose, ChandelierDrops, FaceInCrack, FlashFigure,
    HostFarAway, GalleryRunner, Towel,
    PortraitTurns, FriendsSteps, Breath, NameTag, HandUnderBed, GhostTug, WardrobeKnocks, WardrobeAnswers, HandleTried, BellRings,
}

// Decides when somebody is scared, and of what. Knows nothing of Unity, so an hour can be tried out in a second.
public class ScareRules
{
    public enum Phase { Rest, Build, Top }

    public struct Moment
    {
        // The story speaks, or holds the players.
        public bool IsBusy;
        public bool IsFirstCalm, IsSecondCalm;
        // Somebody asked for fewer jump scares.
        public bool IsFewer;
    }

    public struct Order
    {
        public Scare What;
        // 0 or 1, or Both.
        public int Victim;
    }

    public const int Both = -1;
    public const float LeastRest = 75f;

    // Seconds. Between two big ones, after a top, on the way up, and between two small ones.
    public static float BigRest = LeastRest, RestShort = 30f, RestLong = 45f, BuildShort = 45f, BuildLong = 100f, SmallShort = 50f, SmallLong = 130f;
    const float Fading = 20f, SmallAfterTop = 20f, BigAfterSmall = 8f, AskedAfter = 12f, Patience = 15f, LookAgain = 4f, FewerTimes = 1.7f;
    const int GrandAt = 6;

    // Whether this can happen now, to this victim.
    readonly Func<Scare, int, bool> fits;
    readonly Random chance;
    readonly Queue<bool> deck = new Queue<bool>();
    readonly int[] times = new int[Enum.GetValues(typeof(Scare)).Length];
    readonly List<Scare> found = new List<Scare>();
    float left, hush, untilSmall, lastBig = -LeastRest, lastTop = float.NegativeInfinity, lastSmall = float.NegativeInfinity;
    int lastVictim;
    Scare? lastBigOne;
    bool isMeant, isGrand;

    public Phase Now { get; private set; }
    // From 0 to 1; the music follows it.
    public float Tension { get; private set; }
    public float Top { get; private set; }
    public float Clock { get; private set; }
    public int BuildUps { get; private set; }
    public int Nothings { get; private set; }
    public Scare? Last { get; private set; }

    public ScareRules(int seed, Func<Scare, int, bool> fits)
    {
        (chance, this.fits) = (new Random(seed), fits);
        (left, untilSmall) = (Between(RestShort, RestLong), Between(SmallShort, SmallLong));
    }

    public static bool IsJump(Scare what) => what <= Scare.FlashFigure;
    public static bool IsBig(Scare what) => what <= Scare.Towel;

    // These wait for something that a player or a friend does, see Ask.
    static bool IsAsked(Scare what) => what == Scare.FlashFigure || what == Scare.HandUnderBed || what == Scare.WardrobeAnswers;

    public Order? Step(float delta, Moment moment)
    {
        Clock += delta;
        untilSmall -= delta;
        switch (Now)
        {
            case Phase.Rest:
                Tension = Math.Max(0f, Tension - delta / Fading);
                // Rest while running or while the story goes on is no rest.
                if (Tension == 0f && !moment.IsBusy && moment.IsFirstCalm && moment.IsSecondCalm) left -= delta;
                if (left <= 0f) Build();
                break;
            case Phase.Build:
                if (!moment.IsBusy) Tension = Math.Min(Top, Tension + Top * delta / left);
                if (Tension < Top) break;
                // Just as quiet whether something comes or not.
                (Now, hush, left) = (Phase.Top, Between(2f, 5f), Patience);
                break;
            case Phase.Top:
                hush -= delta;
                left -= delta;
                if (hush > 0f) return null;
                if ((isMeant || isGrand) && MayBig(moment) && ChooseBig(moment.IsFewer) is Scare big) return Give(big, Both, moment);
                if ((isMeant || isGrand) && left > 0f) return null;
                Nothings++;
                Rest();
                return null;
        }
        return untilSmall <= 0f && Now != Phase.Top ? ChooseSmall(moment) : null;
    }

    // Something just happened that a scare can hang on. Often the answer is no.
    public Order? Ask(Scare what, int victim, Moment moment)
    {
        if (Last == what || lastBigOne == what || !fits(what, victim)) return null;
        bool isAllowed = IsBig(what)
            ? MayBig(moment) && !(moment.IsFewer && IsJump(what))
            : MaySmall(moment, victim) && Clock - lastSmall >= AskedAfter;
        return isAllowed ? Give(what, victim, moment) : (Order?)null;
    }

    void Build()
    {
        BuildUps++;
        if (deck.Count == 0) Shuffle();
        // The biggest one of all has the silliest end.
        isGrand = BuildUps >= GrandAt && times[(int)Scare.Towel] == 0 && fits(Scare.Towel, Both);
        isMeant = !isGrand && deck.Dequeue();
        (Now, Tension, Top) = (Phase.Build, 0f, isGrand ? 1f : Between(0.55f, 0.85f));
        left = Between(BuildShort, BuildLong) * (isGrand ? 1.5f : 1f);
    }

    void Rest() => (Now, lastTop, left) = (Phase.Rest, Clock, Between(RestShort, RestLong));

    // Two out of five.
    void Shuffle()
    {
        var cards = new List<bool> { true, true, false, false, false };
        while (cards.Count > 0)
        {
            int i = chance.Next(cards.Count);
            deck.Enqueue(cards[i]);
            cards.RemoveAt(i);
        }
    }

    bool MayBig(Moment moment) => !moment.IsBusy && moment.IsFirstCalm && moment.IsSecondCalm && Clock - lastSmall >= BigAfterSmall
        && Clock - lastBig >= Math.Max(LeastRest, BigRest) * (moment.IsFewer ? FewerTimes : 1f);

    bool MaySmall(Moment moment, int victim) => !moment.IsBusy && (victim == 0 ? moment.IsFirstCalm : moment.IsSecondCalm) && Clock - lastTop >= SmallAfterTop;

    Scare? ChooseBig(bool isFewer)
    {
        if (isGrand) return fits(Scare.Towel, Both) ? Scare.Towel : (Scare?)null;
        return Rarest(what => IsBig(what) && what != Scare.Towel && !(isFewer && IsJump(what))
            // First you have to know that he can be there.
            && (what != Scare.HostIsClose || times[(int)Scare.HostFarAway] > times[(int)Scare.HostIsClose]) && fits(what, Both));
    }

    Order? ChooseSmall(Moment moment)
    {
        int first = chance.Next(4) > 0 ? 1 - lastVictim : lastVictim;
        foreach (int victim in new[] { first, 1 - first })
            if (MaySmall(moment, victim) && Rarest(what => !IsBig(what) && fits(what, victim)) is Scare small) return Give(small, victim, moment);
        untilSmall = LookAgain;
        return null;
    }

    // What has been used least, never what was last.
    Scare? Rarest(Predicate<Scare> isRight)
    {
        found.Clear();
        int fewest = int.MaxValue;
        foreach (Scare what in Enum.GetValues(typeof(Scare)))
        {
            if (what == Last || what == lastBigOne || IsAsked(what) || times[(int)what] > fewest || !isRight(what)) continue;
            if (times[(int)what] < fewest) found.Clear();
            fewest = times[(int)what];
            found.Add(what);
        }
        return found.Count == 0 ? (Scare?)null : found[chance.Next(found.Count)];
    }

    Order Give(Scare what, int victim, Moment moment)
    {
        times[(int)what]++;
        Last = what;
        if (IsBig(what))
        {
            (lastBig, lastBigOne) = (Clock, what);
            Rest();
        }
        else (lastSmall, lastVictim) = (Clock, victim);
        untilSmall = Between(SmallShort, SmallLong) * (moment.IsFewer ? FewerTimes : 1f);
        return new Order { What = what, Victim = IsBig(what) ? Both : victim };
    }

    float Between(float least, float most) => least + (most - least) * (float)chance.NextDouble();
}
