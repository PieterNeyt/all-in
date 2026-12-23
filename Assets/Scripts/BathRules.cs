using System;

[Serializable]
public class BathState
{
    // Metres above the bottom, and from 0 to 1 how far it stands over the floor of the room.
    public float Water = 0.95f, Flood;
    // How far the plug is out in this pull, from 0 to 1, and how many pulls are done.
    public float Pull;
    public int Pulls, Puller = -1, Slips, Taps;
    // The computer looks over its shoulder.
    public bool IsScared, HasChair;
    // The tap: who holds the wheel, how far it is shut, and the pin that keeps it there.
    public int Turner = -1;
    public float Shut;
    public bool HasPin, IsPinned;
    // The drain: how high the water swells now, the flushes at the right moment and the ones that were not.
    public float Swell;
    public int Flushes, Burps;
    // One bit for every mirror.
    public int Wiped;
    public int Knocks;
}

// First the tap: the strong one holds the wheel, the tall one has the pin. Then the plug: the water only behaves while somebody looks at the hours on the wall.
// Then the drain: the tall one flushes, but only the other one sees when the water swells.
public class BathRules
{
    public const float Low = 0.2f, High = 1.4f;
    public const int Pulls = 3, Flushes = 3;
    const float Rising = 0.075f, PullTime = 4.5f, Empties = 0.3f, Sinks = 0.3f, SlipRise = 0.12f, Flooding = 1f / 14f, Dries = 0.15f, Grace = 0.35f, KindGrace = 0.9f, TapEvery = 6f;
    const int KindAfter = 4, KindAfterBurps = 3;
    const float TurnTime = 2.5f, TurnsBack = 1.2f, Stuck = 0.8f, PerFlush = 0.2f, SwellHigh = 0.35f, SwellSpeed = 2.2f, SwellFor = 3.2f, KindSwellFor = 5f, LeastCalm = 4f, MostCalm = 8f, AfterBurp = 4f;

    readonly BathState state;
    readonly Random chance = new Random();
    float unseen, sinceTap, calm = LeastCalm, swelling;

    public bool IsOut => state.Pulls >= Pulls;
    public bool IsDone => state.Flushes >= Flushes;
    // Now is the moment to flush.
    public bool IsSwelling => swelling > 0f;
    // The plug is always tight again for a moment: then both may look around.
    public float Watched => state.Slips < KindAfter ? Grace : KindGrace;

    public BathRules(BathState state)
    {
        this.state = state;
        // A night that was kept before the tap and the drain were there.
        if (state.Pulls > 0) state.IsPinned = state.HasPin = true;
        if (state.Pulls > Pulls) (state.Pulls, state.Flushes) = (Pulls, Flushes);
    }

    public bool TakePin(bool isStrong)
    {
        if (isStrong || state.HasPin) return false;
        return state.HasPin = true;
    }

    public bool Turn(int body, bool isStrong)
    {
        if (!isStrong || state.Turner >= 0 || state.IsPinned) return false;
        state.Turner = body;
        return true;
    }

    public bool LetGo(int body)
    {
        if (state.Turner != body) return false;
        state.Turner = -1;
        return true;
    }

    public bool Pin(bool isStrong)
    {
        if (isStrong || !state.HasPin || state.IsPinned || state.Shut < 1f) return false;
        (state.IsPinned, state.Turner) = (true, -1);
        return true;
    }

    public bool Flush(bool isStrong)
    {
        if (isStrong || !IsOut || IsDone) return false;
        if (IsSwelling) (state.Flushes, swelling, calm) = (state.Flushes + 1, 0f, Between());
        else (state.Burps, calm) = (state.Burps + 1, Math.Max(calm, AfterBurp));
        return true;
    }

    float Between() => LeastCalm + (float)chance.NextDouble() * (MostCalm - LeastCalm);

    public bool Grab(int body, bool isStrong)
    {
        if (!isStrong || state.Puller >= 0 || !state.IsPinned || IsOut) return false;
        (state.Puller, state.Pull, unseen) = (body, 0f, 0f);
        return true;
    }

    public bool Leave(int body)
    {
        if (state.Puller != body) return false;
        (state.Puller, state.Pull) = (-1, 0f);
        return true;
    }

    // True when the others have to know about it.
    public bool Step(float delta, bool isWatched)
    {
        (float water, float flood, float pull, int taps) = (state.Water, state.Flood, state.Pull, state.Taps);
        if (IsDone)
        {
            state.Water = Math.Max(0f, state.Water - Empties * delta);
            state.Flood = Math.Max(0f, state.Flood - Dries * delta);
            return state.Water != water || state.Flood != flood;
        }
        if (IsOut) return Drain(delta);
        float shut = state.Shut;
        if (!state.IsPinned) state.Shut = state.Turner >= 0 ? Math.Min(1f, shut + delta / TurnTime) : Math.Max(0f, shut - delta / TurnsBack);

        unseen = isWatched ? 0f : unseen + delta;
        if (isWatched) state.Flood = Math.Max(0f, state.Flood - Dries * delta);
        else if (state.Water < High) state.Water = Math.Min(High, state.Water + Rising * delta);
        else state.Flood = Math.Min(1f, state.Flood + Flooding * delta);
        // Politely, against a shoe.
        sinceTap = state.Flood >= 1f ? sinceTap + delta : 0f;
        if (sinceTap > TapEvery) (state.Taps, sinceTap) = (state.Taps + 1, 0f);

        if (state.Puller >= 0)
        {
            if (unseen > Watched)
            {
                Leave(state.Puller);
                (state.Slips, state.Water) = (state.Slips + 1, Math.Min(High, state.Water + SlipRise));
            }
            else if (isWatched) state.Pull += delta / PullTime;
            if (state.Pull >= 1f)
            {
                Leave(state.Puller);
                (state.Pulls, state.Water) = (state.Pulls + 1, Math.Max(Low, state.Water - Sinks));
            }
        }
        return state.Shut != shut || Math.Abs(state.Water - water) > 0f || state.Flood != flood || state.Pull != pull || state.Taps != taps;
    }

    // What is left stands still, and swells for a moment now and then.
    bool Drain(float delta)
    {
        (float water, float flood, float swell) = (state.Water, state.Flood, state.Swell);
        if (IsSwelling)
        {
            swelling -= delta;
            if (!IsSwelling) calm = Between();
        }
        else if ((calm -= delta) <= 0f) swelling = state.Burps < KindAfterBurps ? SwellFor : KindSwellFor;
        state.Flood = Math.Max(0f, flood - Dries * delta);
        float wanted = IsSwelling ? 1f : 0f;
        state.Swell = swell < wanted ? Math.Min(wanted, swell + SwellSpeed * delta) : Math.Max(wanted, swell - SwellSpeed * delta);
        float level = Stuck - PerFlush * state.Flushes + SwellHigh * state.Swell;
        state.Water = water < level ? Math.Min(level, water + delta) : Math.Max(level, water - delta);
        return state.Water != water || state.Flood != flood || state.Swell != swell;
    }
}
