using System;
using UnityEngine;

// How the woods go, apart from the scene. Bodies are bits by number; places are in the space of the woods. Everybody inside goes on together.
public class WoodsRules
{
    // After he spat them out: until the host has heard where everybody is, and nobody who hunts gets them right away.
    public const float Settles = 4f;
    // How near the wall of trunks everybody has to be before the holes open.
    const float BeforeHoles = 4f;
    // How often the throat swallows on the way, and how much of its pace goes into that.
    const float Swallows = 6f, Jolts = 0.85f;

    readonly WoodsState state;

    public WoodsRules(WoodsState state) => this.state = state;

    public static int Count(int bodies)
    {
        int count = 0;
        for (int i = 0; i < 4; i++) count += bodies >> i & 1;
        return count;
    }

    // Which one of those inside this is, by number of the body.
    public static int PlaceOf(int bodies, int body) => Count(bodies & (1 << body) - 1);

    static bool Has(int bodies, int body) => (bodies >> body & 1) != 0;

    public void Enter(int bodies)
    {
        (state.IsOn, state.In, state.Lost, state.Safe, state.Caught, state.IsHome, state.Heart, state.Pulled) = (true, bodies, 0, 0, 0, false, -1, 0f);
        Go(WoodsStage.Throat);
    }

    void Go(WoodsStage next)
    {
        (state.Stage, state.Since, state.Idle) = (next, 0f, 0f);
        for (int i = 0; i < state.Hands.Length; i++) state.Hands[i] = -1;
    }

    // Living: whoever plays now and is not dead. True when something changed that everybody has to know at once.
    public bool Step(float delta, int living, Func<int, Vector3> at)
    {
        if (!state.IsOn) return false;
        int inside = state.In, safe = state.Safe, caught = state.Caught;
        state.In &= living;
        // One root less.
        for (int i = 0; i < state.Hands.Length; i++) if (state.Hands[i] >= 0 && (i >= Count(state.In) || !Has(state.In, state.Hands[i]))) state.Hands[i] = -1;
        WoodsStage before = state.Stage;
        Run(delta);
        if (state.Stage == WoodsStage.Chase) Flee(at);
        if (state.In == 0 && state.Stage != WoodsStage.Over) Go(WoodsStage.Over);
        else if (IsDone(at)) Next();
        return state.Stage != before || state.In != inside || state.Safe != safe || state.Caught != caught || !state.IsOn;
    }

    // Who still has to come.
    public int Out => state.In & ~state.Safe & ~state.Caught;

    void Flee(Func<int, Vector3> at)
    {
        for (int i = 0; i < 4; i++)
        {
            if (!Has(Out, i)) continue;
            if (IsInMouth(at(i))) state.Safe |= 1 << i;
            else if (WoodsChase.Catches(state.Since, at(i))) (state.Caught, state.Idle) = (state.Caught | 1 << i, 0f);
        }
    }

    // What only follows from time, on every computer.
    public void Run(float delta)
    {
        (state.Since, state.Idle) = (state.Since + delta, state.Idle + delta);
        if (state.Stage != WoodsStage.Tree || state.Pulled >= 1f) return;
        if (IsEverybodyPulling) state.Idle = 0f;
        state.Pulled = Mathf.Clamp01(state.Pulled + (IsEverybodyPulling ? delta / WoodsTimes.Pull : -delta / WoodsTimes.Creep));
    }

    bool IsEverybodyPulling
    {
        get
        {
            int roots = Count(state.In);
            for (int i = 0; i < roots; i++) if (state.Hands[i] < 0) return false;
            return roots > 0;
        }
    }

    bool IsDone(Func<int, Vector3> at) => state.Stage switch
    {
        WoodsStage.Throat => state.Since >= WoodsTimes.Throat,
        WoodsStage.Silence => state.Since >= WoodsTimes.Silence,
        WoodsStage.Tree => state.Heart >= 0 || state.Idle >= WoodsTimes.Longest || state.Since >= WoodsTimes.TreeLongest,
        WoodsStage.Hush => state.Since >= WoodsTimes.Hush,
        WoodsStage.Chase => state.Since >= WoodsTimes.Chase || Out == 0 && (state.Caught == 0 || state.Idle >= WoodsTimes.Taken),
        WoodsStage.Spit => state.Since >= new WoodsSpitPlan(state.In, state.Lost).Lasts,
        WoodsStage.Over => state.Since >= Settles,
        _ => state.Since >= WoodsTimes.Longest || IsEverybodyPast(LeastFor(state.Stage + 1), at),
    };

    void Next()
    {
        if (state.Stage == WoodsStage.Over)
        {
            state.IsOn = false;
            return;
        }
        if (state.Stage == WoodsStage.Chase) state.Lost = state.In & ~state.Safe;
        Go(state.Stage + 1);
    }

    bool IsEverybodyPast(float z, Func<int, Vector3> at)
    {
        for (int i = 0; i < 4; i++) if (Has(state.In, i) && at(i).z < z) return false;
        return true;
    }

    // How far along the way everybody is when this stage begins. Whoever stayed behind is brought there.
    public static float LeastFor(WoodsStage stage) => stage switch
    {
        WoodsStage.Silence or WoodsStage.Rings => WoodsMap.BeforeMouth,
        WoodsStage.Holes => WoodsMap.HolesFrom - BeforeHoles,
        WoodsStage.Rim => WoodsMap.HolesTo,
        WoodsStage.Tree => WoodsMap.Trunk.z - WoodsMap.TrunkClearing,
        _ => float.NegativeInfinity,
    };

    public static bool IsInMouth(Vector3 at) => new Vector2(at.x - WoodsMap.WayOut.x, at.z - WoodsMap.WayOut.z).magnitude < WoodsMap.InMouth;

    // How far the throat has swallowed whoever does nothing: in gulps, never back, and out of it exactly in time.
    public static float SwallowedTo(float since)
    {
        float t = Mathf.Clamp01(since / WoodsTimes.Throat), round = 2f * Mathf.PI * Swallows;
        return WoodsMap.ThroatLong * (t - Jolts * Mathf.Sin(round * t) / round - 1f);
    }

    // One root for everybody, and nobody has two.
    public bool Pull(int body, int root)
    {
        if (state.Stage != WoodsStage.Tree || state.Pulled >= 1f || !Has(state.In, body) || root < 0 || root >= Count(state.In) || state.Hands[root] >= 0) return false;
        LetGo(body);
        state.Hands[root] = body;
        return true;
    }

    public bool LetGo(int body)
    {
        int root = Array.IndexOf(state.Hands, body);
        if (root < 0) return false;
        state.Hands[root] = -1;
        return true;
    }

    public bool IsHeartBare => state.Stage == WoodsStage.Tree && state.Pulled >= 1f && state.Heart < 0;

    public void TakeHeart(int body) => state.Heart = body;
}
