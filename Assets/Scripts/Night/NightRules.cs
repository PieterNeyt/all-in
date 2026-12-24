using System;

// How a night goes, apart from the scene. Bodies and rooms are bits by number.
public class NightRules
{
    public const float StareLength = 8.5f;
    public const int KeyPlaces = 6;

    readonly NightState state;
    readonly Random chance;
    // The rooms of the ring in a new order, from a seed and the opened rooms.
    readonly Func<uint, int, int[]> deal;
    float stared;
    // At Home the door only counts as opened after it was shut.
    bool wasShut;

    public NightRules(NightState state, Random chance, Func<uint, int, int[]> deal) => (this.state, this.chance, this.deal) = (state, chance, deal);

    public bool IsRunning => state.Phase == NightPhase.Out || state.Phase == NightPhase.Demon;

    public static bool Has(int bits, int number) => (bits >> number & 1) != 0;

    public void Begin(int opened)
    {
        (state.Phase, state.Number, state.Money, state.Opened, state.KeyPlace) = (NightPhase.Locked, 1, 0, opened, chance.Next(KeyPlaces));
        Shuffle(1);
    }

    // A game that was kept goes on with the door shut.
    public void GoOn(int number, int money, int opened)
    {
        (state.Number, state.Money, state.Opened, state.HasKey) = (number, money, opened, true);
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
        int loose = playing & ~state.Tied;
        if ((loose & ~inside) != 0) state.WentOut = true;
        // Whoever only opened the door and shut it again has not had a night, until time is up.
        bool isEverybodyIn = (loose & ~inside) == 0 && !isDoorOpen && (state.WentOut || state.Left == 0f);
        if (loose == 0 || isEverybodyIn) GoHome();
        else if (state.Left == 0f) state.Phase = NightPhase.Demon;
    }

    void GoHome()
    {
        (state.Phase, state.Left, state.Tied, state.WentOut, wasShut) = (NightPhase.Home, Night.Length, 0, false, false);
        Shuffle(state.Number + 1);
    }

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
}
