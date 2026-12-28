using System;

// How a night goes, apart from the scene. Bodies and rooms are bits by number.
public class NightRules
{
    public const float StareLength = 8.5f;
    public const int KeyPlaces = 12, Lives = 3;

    readonly NightState state;
    readonly Random chance;
    // How the rooms hang together, from a seed and the opened rooms.
    readonly Func<uint, int, int[]> deal;
    float stared;
    // At Home the door only counts as opened after it was shut.
    bool wasShut;
    // Somebody is being killed: the night waits for that.
    public bool IsWaiting;
    // The front door is open, or its fuse burns: then there is no one o'clock.
    public bool HasNoEnd;

    public NightRules(NightState state, Random chance, Func<uint, int, int[]> deal) => (this.state, this.chance, this.deal) = (state, chance, deal);

    public bool IsRunning => state.Phase == NightPhase.Out || state.Phase == NightPhase.Demon;

    public static bool Has(int bits, int number) => (bits >> number & 1) != 0;

    // Never in the place of the game before; -1 when there was none.
    public void Begin(int opened, int lastPlace)
    {
        (state.Phase, state.Number, state.Money, state.Opened, state.KeyPlace) = (NightPhase.Locked, 1, 0, opened, (lastPlace + 1 + chance.Next(KeyPlaces - 1)) % KeyPlaces);
        state.GeraldSeed = NewSeed();
        Refresh();
        Shuffle(1);
    }

    // A game that was kept goes on with the door shut.
    public void GoOn(int number, int money, int opened, uint geraldSeed, int dead)
    {
        state.Dead = dead;
        (state.Number, state.Money, state.Opened, state.HasKey, state.GeraldSeed) = (number, money, opened, true, geraldSeed);
        GoHome();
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
        else if (isEverybodyIn) GoHome();
        else if (state.Phase == NightPhase.Demon) state.Late = HasNoEnd ? state.Late : Math.Max(0f, state.Late - delta);
        else if (state.Left == 0f) state.Phase = NightPhase.Demon;
    }

    // Nobody is left to save anybody: they all wake up, for half of the money.
    void Lose()
    {
        int lost = (state.Money + 1) / 2;
        (state.Money, state.Dead) = (state.Money - lost, 0);
        GoHome();
        state.Lost = lost;
    }

    void Refresh()
    {
        for (int i = 0; i < state.Lives.Length; i++) state.Lives[i] = Lives;
    }

    void GoHome()
    {
        (state.Phase, state.Left, state.Tied, state.WentOut, wasShut) = (NightPhase.Home, Night.Length, 0, false, false);
        (state.Late, state.Lost) = (Night.LateFor, 0);
        Refresh();
        LookForGerald();
        Shuffle(state.Number + 1);
    }

    void LookForGerald() => state.IsGeraldAway = AwayRules.IsAway(state.GeraldSeed, state.Number);

    // For the night with that number.
    void Shuffle(int number)
    {
        state.Seed = NewSeed();
        state.Order = deal(state.Seed, state.Opened);
        state.Event = EventRules.Deal(state.Seed, number, state.Event);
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

    public void Unlock(int room) => state.Opened |= 1 << room;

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
