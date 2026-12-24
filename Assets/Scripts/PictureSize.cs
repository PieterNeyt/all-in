using System;
using System.Collections.Generic;

// How large the picture is drawn and on how many turns of the screen. It only hears milliseconds, so it can be tried outside Unity.
public class PictureSize
{
    // Between 0.95 and 1 URP draws the whole size anyway. Few steps, because the smoothing starts over with every other size.
    static readonly float[] Steps = { 1f, 0.9f, 0.82f, 0.74f, 0.67f, 0.61f, 0.55f, 0.5f, 0.45f, 0.4f, 0.35f };
    // Frames a second. A faster screen than Most gets a frame every second turn, and Least is what it goes back to when the fast pace is out of reach.
    const double Most = 165.0, Least = 59.0;
    // Shares of the time there is for one frame.
    const float TooMuch = 0.95f, FarTooMuch = 1.3f, Aim = 0.85f, GrowTo = 0.8f, OutOfReach = 1f, InReach = 0.85f;
    // How much of a frame does not get cheaper with fewer pixels. Growing counts on little of it and shrinking on more, so that both are careful.
    const float FixedGrowing = 0.15f, FixedShrinking = 0.35f, FixedLowest = 0.5f;
    // Seconds.
    const float Window = 0.25f, Settles = 0.3f, Regret = 8f;
    // Windows in a row.
    const int HeavyLooks = 2, SlowLooks = 4, GrowLooks = 8, FastLooks = 16, MostLooks = 120, StuckLooks = 20;

    readonly List<float> drawn = new List<float>(), passed = new List<float>();
    double hertz;
    int step, lowest, fast = 1, calm = 1, heavy, late, easy, quick, stuck, growLooks = GrowLooks, fastLooks = FastLooks;
    float time, sinceGrown = Regret, sinceFast = Regret;
    bool isCalm;

    public float Share => Steps[step];
    // For QualitySettings.vSyncCount.
    public int Turns => isCalm ? calm : fast;
    public int Pace => (int)Math.Round(hertz / Turns);
    // For five seconds in a row too slow for 60, with the smallest picture and the calm pace: there is nothing left to do here.
    public bool IsStuck => stuck >= StuckLooks;
    float Budget => Of(Turns);

    float Of(int turns) => (float)(1000.0 * turns / hertz);

    // For this screen, and never fewer lines than this.
    public void Fit(int lines, int fewest, double screenHertz)
    {
        hertz = screenHertz;
        fast = Math.Max(1, (int)Math.Ceiling(hertz / Most));
        calm = Math.Max(fast, Math.Min(4, (int)(hertz / Least)));
        lowest = Math.Max(0, Array.FindLastIndex(Steps, s => lines * s >= fewest));
        step = Math.Min(step, lowest);
    }

    // Another scene: what was tried in the last one says nothing here. The size stays.
    public void Forget()
    {
        (growLooks, fastLooks, sinceGrown, sinceFast) = (GrowLooks, FastLooks, Regret, Regret);
        Wait(1f);
    }

    public void Wait(float seconds)
    {
        (time, heavy, late, easy, quick, stuck) = (-seconds, 0, 0, 0, 0, 0);
        Clear();
    }

    void Clear()
    {
        drawn.Clear();
        passed.Clear();
    }

    // Milliseconds of the graphics card (0 when it does not say) and of the whole frame. True when something changed.
    public bool Add(float gpu, float frame)
    {
        float seconds = frame / 1000f;
        (time, sinceGrown, sinceFast) = (time + seconds, sinceGrown + seconds, sinceFast + seconds);
        if (time < 0f) return false;
        if (gpu > 0f) drawn.Add(gpu);
        passed.Add(frame);
        if (time < Window || passed.Count < 3) return false;
        float cost = drawn.Count > 0 ? Middle(drawn) : Guess(Middle(passed));
        time = 0f;
        Clear();
        return Judge(cost);
    }

    // The middle one, so that a hitch does not count.
    static float Middle(List<float> all)
    {
        all.Sort();
        return all[all.Count / 2];
    }

    // In time says only that it fits, because the frame waits for the screen. Then it may try one step.
    float Guess(float frame) => frame < Budget * 1.1f ? Budget * 0.6f : frame;

    float At(int other, float cost, float part)
    {
        float less = Steps[other] / Share;
        return cost * (part + (1f - part) * less * less);
    }

    int Largest(float cost, float part, float room)
    {
        int found = 0;
        while (found < lowest && At(found, cost, part) > room) found++;
        return found;
    }

    bool Judge(float cost)
    {
        float room = Budget;
        stuck = step == lowest && Turns == calm && cost > Math.Max(room * OutOfReach, 1000.0 / Least) ? stuck + 1 : 0;
        heavy = cost > room * TooMuch ? heavy + 1 : 0;
        if (heavy >= HeavyLooks || cost > room * FarTooMuch)
        {
            (easy, quick) = (0, 0);
            if (step < lowest) return Shrink(cost, room);
            late = !isCalm && calm > fast && cost > room * OutOfReach ? late + 1 : 0;
            return late >= SlowLooks && CalmDown(cost);
        }
        late = 0;
        quick = isCalm && At(lowest, cost, FixedLowest) < Of(fast) * InReach ? quick + 1 : 0;
        if (quick >= fastLooks) return SpeedUp(cost);
        int larger = Largest(cost, FixedGrowing, room * GrowTo);
        easy = larger < step ? easy + 1 : 0;
        if (easy < growLooks) return false;
        sinceGrown = 0f;
        return Take(larger);
    }

    bool Shrink(float cost, float room)
    {
        // Larger was too much here, so it waits longer before it tries that again.
        if (sinceGrown < Regret) growLooks = Math.Min(growLooks * 2, MostLooks);
        return Take(Math.Max(step + 1, Largest(cost, FixedShrinking, room * Aim)));
    }

    // Steady and sharp is better than restless and small.
    bool CalmDown(float cost)
    {
        if (sinceFast < Regret) fastLooks = Math.Min(fastLooks * 2, MostLooks);
        isCalm = true;
        return Take(Math.Min(step, Largest(cost, FixedGrowing, Budget * GrowTo)));
    }

    bool SpeedUp(float cost)
    {
        (isCalm, sinceFast) = (false, 0f);
        return Take(Math.Max(step, Largest(cost, FixedShrinking, Budget * Aim)));
    }

    bool Take(int next)
    {
        step = next;
        Wait(Settles);
        return true;
    }
}
