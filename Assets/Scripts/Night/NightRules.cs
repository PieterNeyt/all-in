using System;

// How a night goes, apart from the scene. Bodies are bits by number.
public class NightRules
{
    public const float StareLength = 10.7f;
    public const int KeyPlaces = 12, Lives = 3;
    const float First = 360f, Others = 480f;

    readonly NightState state;
    readonly Random chance;
    // Which rooms there are and how they hang together in the night with this number, see House.Deal.
    readonly Func<NightState, int, (int[] order, bool[] cast)> deal;
    float stared;
    // At Home the door only counts as opened after it was shut.
    bool wasShut;
    // Somebody is being killed: the night waits for that.
    public bool IsWaiting;
    // The front door is open, or its fuse burns: then there is no one o'clock.
    public bool HasNoEnd;
    // The last day: no clock, every lock is off, and the rooms hang in one row.
    public bool IsLast { get; private set; }
    public Func<uint, bool[], int[]> Road;
    // As it was before the last day.
    bool[] known;
    public Func<bool[]> Stays;

    public NightRules(NightState state, Random chance, Func<NightState, int, (int[] order, bool[] cast)> deal) => (this.state, this.chance, this.deal) = (state, chance, deal);

    public bool IsRunning => state.Phase == NightPhase.Out || state.Phase == NightPhase.Demon;

    // Seconds of the night with that number.
    public static float LongOf(int number) => number == 1 ? First : Others;

    public static bool Has(int bits, int number) => (bits >> number & 1) != 0;

    // Never in the place of the game before; -1 when there was none.
    public void Begin(bool[] opened, int lastPlace)
    {
        (state.Phase, state.Number, state.Money, state.Opened, state.KeyPlace) = (NightPhase.Locked, 1, 0, opened, (lastPlace + 1 + chance.Next(KeyPlaces - 1)) % KeyPlaces);
        (state.GameSeed, state.Met, state.Since, state.HasEnteredThrone) = (NewSeed(), Array.Empty<int>(), new int[NightRing.Most], false);
        Refresh();
        Shuffle(1, new bool[NightRing.Most]);
    }

    // A game that was kept goes on with the door shut. Since and stays: as they were when the next night was dealt.
    public void GoOn(int number, int money, bool[] opened, uint gameSeed, int[] met, int[] since, bool[] stays, int dead, bool hasEnteredThrone)
    {
        (state.Dead, state.Met, state.Since, state.HasEnteredThrone) = (dead, met, since, hasEnteredThrone);
        (state.Number, state.Money, state.Opened, state.HasKey, state.GameSeed) = (number, money, opened, true, gameSeed);
        GoHome(stays);
    }

    // Also to begin it again: nothing is lost, and whoever is dead lives.
    public void BeginLast()
    {
        if (!IsLast) known = state.Known;
        (IsLast, state.Opened, state.Dead) = (true, NightRooms.Every, 0);
        GoHome(Stays());
    }

    // True when something changed that everybody has to know.
    public bool Advance(float delta, int playing, int inside, bool isDoorOpen)
    {
        if (playing == 0) return false;
        NightPhase before = state.Phase;
        switch (state.Phase)
        {
            case NightPhase.Locked:
                if (state.HasKey && isDoorOpen) (state.Phase, stared) = (NightPhase.Stare, 0f);
                break;
            case NightPhase.Stare:
                stared += delta;
                if (stared >= StareLength) state.Phase = NightPhase.Out;
                break;
            case NightPhase.Home:
                if (!isDoorOpen) wasShut = true;
                else if (wasShut) (state.Phase, state.Number, state.Caught) = (NightPhase.Out, state.Number + 1, 0);
                break;
            default:
                Run(delta, playing, inside, isDoorOpen);
                break;
        }
        return state.Phase != before;
    }

    void Run(float delta, int playing, int inside, bool isDoorOpen)
    {
        if (IsLast)
        {
            if (!IsWaiting && (playing & ~state.Dead) == 0) BeginLast();
            return;
        }
        state.Left = Math.Max(0f, state.Left - delta * EventRules.Pace(state.Event));
        if (IsWaiting) return;
        int living = playing & ~state.Dead, loose = living & ~state.Tied;
        if ((loose & ~inside) != 0) state.WentOut = true;
        // He leaves and comes back while nobody can see it.
        if ((playing & inside) == 0) LookForGerald();
        // Whoever only opened the door and shut it again has not had a night, until time is up.
        // Whoever hangs is outside and can still get loose: a door that is shut does not leave him behind before one o'clock.
        bool isEverybodyIn = (living & ~inside) == 0 && (state.Late == 0f || !isDoorOpen && (state.WentOut || state.Left == 0f));
        if (living == 0) Lose();
        else if (isEverybodyIn) GoHome(Stays());
        else if (state.Phase == NightPhase.Demon) state.Late = HasNoEnd ? state.Late : Math.Max(0f, state.Late - delta);
        else if (state.Left == 0f) state.Phase = NightPhase.Demon;
    }

    // Nobody is left to save anybody: they all wake up, for half of the money.
    void Lose()
    {
        int lost = (state.Money + 1) / 2;
        (state.Money, state.Dead) = (state.Money - lost, 0);
        GoHome(Stays());
        state.Lost = lost;
    }

    void Refresh()
    {
        for (int i = 0; i < state.Lives.Length; i++) state.Lives[i] = Lives;
    }

    void GoHome(bool[] stays)
    {
        (state.Phase, state.Tied, state.WentOut, state.IsCalm, wasShut) = (NightPhase.Home, 0, false, false, false);
        state.Left = state.Long = LongOf(state.Number + 1);
        (state.Late, state.Lost) = (Night.LateFor, 0);
        Refresh();
        LookForGerald();
        Shuffle(state.Number + 1, stays);
    }

    void LookForGerald() => state.IsGeraldAway = !IsLast && AwayRules.IsAway(state.GameSeed, state.Number);

    // For the night with that number. All of it follows from the seed of the game: whoever goes on with a kept game finds the same castle.
    void Shuffle(int number, bool[] stays)
    {
        // The last day begins again with another road.
        state.Seed = IsLast ? NewSeed() : EventRules.Mixed(EventRules.Mixed(state.GameSeed) + (uint)number);
        if (IsLast)
        {
            (state.Order, state.Event) = (Road(state.Seed, known), NightEvent.None);
            return;
        }
        (state.Stays, state.Before) = (stays, state.Since);
        (int[] order, bool[] cast) = deal(state, number);
        state.Order = order;
        (state.Met, state.Since) = (NightWeb.Remember(state.Met, number, state.Order), NightCast.Remember(state.Since, number, cast));
        state.Event = EventRules.Deal(state.Seed, number, state.Event);
        state.EventRoom = EventRules.RoomOf(state.Seed, cast);
    }

    uint NewSeed() => (uint)chance.Next(1, int.MaxValue);

    // To try one. The new seed lays the loot again; the rooms stay where they are.
    public void Force(NightEvent wanted) => (state.Event, state.Seed) = (wanted, NewSeed());

    public void Skip()
    {
        if (state.Phase == NightPhase.Stare) state.Phase = NightPhase.Out;
    }

    public void Look(int place)
    {
        if (state.Phase == NightPhase.Locked) state.Searched |= 1 << place;
    }

    public void TakeKey()
    {
        if (Has(state.Searched, state.KeyPlace)) state.HasKey = true;
    }

    public void Earn(int coins) => state.Money += coins;

    public bool Pay(int coins)
    {
        if (coins > state.Money) return false;
        state.Money -= coins;
        return true;
    }

    public void Unlock(int room) => state.Opened = NightRing.With(state.Opened, room);

    public void Tie(int body)
    {
        if (!IsRunning) return;
        state.Tied |= 1 << body;
        state.Caught |= 1 << body;
    }

    public void Untie(int body) => state.Tied &= ~(1 << body);

    // He got him again. False when that was the last time.
    public bool Survives(int body)
    {
        state.Caught |= 1 << body;
        return --state.Lives[body] > 0;
    }

    public void Die(int body)
    {
        Untie(body);
        (state.Dead, state.Lives[body]) = (state.Dead | 1 << body, 0);
    }

    public void Revive(int body) => (state.Dead, state.Lives[body]) = (state.Dead & ~(1 << body), Lives);
}
