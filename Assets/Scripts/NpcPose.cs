using UnityEngine;

// Where one hand goes. Measured from its own shoulder in arm lengths: x away from the body, y up, z forward.
public struct NpcHand
{
    public Vector3 Place, Fingers, Palm, Elbow;
    public float Much; // 0 leaves it where walking and standing put it

    public NpcHand(Vector3 place, Vector3 fingers, Vector3 palm, Vector3 elbow, float much = 1f) => (Place, Fingers, Palm, Elbow, Much) = (place, fingers, palm, elbow, much);

    public static NpcHand Between(NpcHand a, NpcHand b, float t)
    {
        // Each counts for as much as it is there, otherwise a hand jumps when one of the two is gone.
        float of = a.Much * (1f - t), to = b.Much * t, all = of + to;
        if (all <= 0f) return default;
        t = to / all;
        return new NpcHand(Vector3.Lerp(a.Place, b.Place, t), Vector3.Lerp(a.Fingers, b.Fingers, t), Vector3.Lerp(a.Palm, b.Palm, t), Vector3.Lerp(a.Elbow, b.Elbow, t), all);
    }

    public NpcHand Times(float much) => new NpcHand(Place, Fingers, Palm, Elbow, Much * much);
}

// What a body does at one moment of a bit, on top of how Gait lets it stand. Nothing but numbers, the same on every machine.
public struct NpcPose
{
    // The thing is in the hand between these moments.
    public const float CurlFrom = 1.9f, CurlUntil = 7.9f, StampFrom = 0.9f, StampUntil = 7.3f;
    const float Rep = 1.4f;
    static readonly float[] Pats = { 1.1f, 1.55f, 2f, 3.6f }, Stamps = { 1.3f, 2.1f, 2.8f, 3.4f, 3.85f, 4.2f, 4.5f, 4.75f, 4.97f, 5.17f, 6.8f }, None = new float[0];

    public float Low;
    public Vector3 Tilt, Head; // degrees: forward, to the right, over to the left
    public float Ahead; // metres
    public NpcHand Left, Right;
    // How much the hands rest on the knees, how much the right hand is at the thing it takes or hits, and how many metres above it.
    public float Knees, Touch, Lift;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    static float Span(float t, float from, float until, float soft = 0.35f) => Ease((t - from) / soft) * Ease((until - t) / soft);
    static float Wave(float t, float seconds) => 0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI / seconds);
    static float Shake(float t) => Mathf.Sin(t * 41f) * 0.6f + Mathf.Sin(t * 67f) * 0.4f;

    static readonly NpcHand
        Biceps = new NpcHand(V(0.5f, 0.42f, 0.08f), V(-0.7f, 0.5f, 0f), V(-0.4f, -1f, 0f), V(1f, -0.3f, 0f)),
        Overhead = new NpcHand(V(0.22f, 0.94f, -0.04f), V(0.1f, 1f, 0f), V(-0.2f, 0f, 1f), V(1f, 0.1f, 0f)),
        Hip = new NpcHand(V(0.05f, -0.68f, 0.06f), V(-0.8f, -0.5f, 0.3f), V(-0.3f, 0f, -1f), V(1f, 0f, -0.5f)),
        Clasp = new NpcHand(V(-0.38f, -0.62f, 0.52f), V(-1f, 0f, 0.2f), V(0f, -0.3f, -1f), V(1f, -0.5f, 0f)),
        Under = new NpcHand(V(-0.62f, -0.55f, 0.42f), V(-1f, 0f, 0.1f), V(0f, 1f, -0.2f), V(1f, -0.6f, 0f)),
        AtGlass = new NpcHand(V(-0.12f, -0.02f, 0.96f), V(0f, 0.05f, 1f), V(-1f, 0f, 0f), V(0.5f, -1f, 0f)),
        Thighs = new NpcHand(V(-0.1f, -0.86f, 0.3f), V(-0.2f, -1f, 0.1f), V(-0.2f, 0f, -1f), V(1f, 0f, -0.3f)),
        Behind = new NpcHand(V(-0.12f, -0.74f, -0.34f), V(-1f, -0.4f, 0f), V(0f, 0f, -1f), V(1f, 0f, -0.6f)),
        AheadOf = new NpcHand(V(-0.1f, -0.05f, 0.9f), V(0f, 0f, 1f), V(0f, -1f, 0f), V(1f, -0.6f, 0f)),
        High = new NpcHand(V(0.02f, 0.72f, 0.55f), V(0f, 1f, 0.1f), V(0f, 0f, 1f), V(1f, -0.4f, 0f));

    // Whether it is played here; what Gait and NpcBody did before the bits goes on as it was.
    public static bool Has(NpcAct act) => act == NpcAct.Lift || act > NpcAct.Sit;

    // The moments at which the hand hits the wood.
    public static float[] Hits(NpcAct act) => act == NpcAct.Pat ? Pats : act == NpcAct.Stamp ? Stamps : None;

    // How high the hand is above the wood, 1 at the top.
    static float Above(float[] hits, float t)
    {
        float last = 0f;
        foreach (float hit in hits)
        {
            if (t < hit) return Mathf.Clamp01((hit - t) / 0.13f) * Mathf.Clamp01((t - last) / 0.12f);
            last = hit;
        }
        return 0f;
    }

    public static NpcPose Of(NpcAct act, float t, bool isBro) => act switch
    {
        NpcAct.Lift => Lifting(t),
        NpcAct.Mirror => Mirror(t),
        NpcAct.Curl => Curl(t),
        NpcAct.TooClose => TooClose(t),
        NpcAct.Pat => Pat(t),
        NpcAct.Stretch => Stretch(t),
        NpcAct.Sideways => new NpcPose { Tilt = V(-5f, 0f, 0f), Head = V(-8f, 0f, 0f), Left = Thighs, Right = Thighs },
        NpcAct.CloseUp => CloseUp(t),
        NpcAct.Copy => Copy(t),
        NpcAct.Knight => Knight(t),
        NpcAct.Stamp => Stamp(t),
        NpcAct.Spot => isBro ? Spotted(t) : Spots(t),
        NpcAct.HighFive => HighFive(t, isBro),
        NpcAct.StandStill => StandStill(t, isBro),
        _ => default,
    };

    // Down to it, two honest pulls, and then it went well.
    static NpcPose Lifting(float t)
    {
        float pulls = Span(t, 0.9f, 4.1f), tremble = pulls * Mathf.Abs(Mathf.Sin((t - 0.9f) * 2f)), dust = Ease((t - 4.5f) / 0.4f), proud = Ease((t - 5.9f) / 0.4f), clap = Mathf.Sin(t * 17f) * 0.1f;
        var hold = new NpcHand(V(-0.12f, -0.62f, 0.72f), V(-0.2f, -0.6f, 1f), V(-1f, 0.4f, 0f), V(1f, -0.2f, -0.2f), Span(t, 0.2f, 4.3f));
        NpcHand Hand(float side) => NpcHand.Between(NpcHand.Between(hold, new NpcHand(V(-0.3f, -0.38f + side * clap, 0.62f), V(-0.2f, 0.3f, 1f), V(-1f, 0f, 0f), V(1f, -1f, 0f)), dust), Hip, proud);
        return new NpcPose
        {
            Low = 0.72f * Span(t, 0f, 4.5f, 0.6f) - 0.12f * tremble, Tilt = V(-9f * tremble - 7f * proud, 0f, Shake(t) * 1.6f * tremble), Head = V(18f * tremble + Mathf.Sin((t - 6f) * 7f) * 7f * proud, 0f, Shake(t + 3f) * 3f * tremble),
            Left = Hand(-1f), Right = Hand(1f),
        };
    }

    // Three poses for whoever is in the glass, and a hand for the winner.
    static NpcPose Mirror(float t)
    {
        float first = Span(t, 0f, 2.3f), second = Span(t, 2.1f, 4.6f), third = Ease((t - 4.4f) / 0.35f);
        return new NpcPose
        {
            Low = 0.12f * second, Tilt = V(-7f * first + 1.5f * second * Mathf.Sin(t * 9f), 42f * second - 14f * third, 5f * first * Mathf.Sin(t * 2.6f)), Head = V(-6f * first + 10f * third * Wave(t, 0.7f), -34f * second + 10f * third, 0f),
            Left = NpcHand.Between(NpcHand.Between(Biceps.Times(first), Clasp, second), Hip, third), Right = NpcHand.Between(NpcHand.Between(Biceps.Times(first), Under, second), AtGlass, third),
        };
    }

    // Bends for it, three times up, the last one with everything he has, and puts it back.
    static NpcPose Curl(float t)
    {
        const float starts = CurlFrom + 0.5f, stops = CurlUntil - 0.6f;
        float down = Mathf.Max(Span(t, -1f, starts, 0.6f), Span(t, stops, 9.2f, 0.6f)), last = Span(t, starts + 2f * Rep, stops);
        float up = t < starts || t > stops ? 0f : t < starts + 2f * Rep ? Wave(t - starts, Rep) : Wave(t - starts - 2f * Rep, stops - starts - 2f * Rep), bend = Mathf.Lerp(8f, 138f, up) * Mathf.Deg2Rad;
        down *= Ease(t / 0.7f);
        return new NpcPose
        {
            Low = 0.78f * down, Tilt = V(10f * down - 6f * up, 0f, (3f * up + Shake(t) * 1.4f * last) * (1f - down)), Head = V(14f * up, 26f * (1f - down) * up, Shake(t) * 2f * last), Left = Hip.Times(Span(t, starts - 0.2f, stops + 0.2f)),
            // The elbow stays at his side.
            Right = new NpcHand(V(0.1f, -0.5f - 0.47f * Mathf.Cos(bend), 0.04f + 0.47f * Mathf.Sin(bend)), V(0f, -Mathf.Cos(bend), Mathf.Sin(bend)), V(-0.3f, Mathf.Sin(bend), Mathf.Cos(bend)), V(0.2f, -1f, -0.4f), Span(t, 0.1f, 9f)),
            Touch = Mathf.Max(Span(t, 0.5f, CurlFrom + 0.4f, 0.5f), Span(t, CurlUntil - 0.5f, 8.7f, 0.5f)),
        };
    }

    // Nods, and nods, and does not say about what.
    static NpcPose TooClose(float t)
    {
        float much = Span(t, 0.3f, 5.6f, 0.6f);
        return new NpcPose { Tilt = V(9f, 0f, 0f) * much, Ahead = 0.05f * much, Head = V(-3f + 9f * Mathf.Sin(t * 3.1f), 0f, 7f * Ease((t - 3f) / 0.8f)) * much, Left = Behind.Times(much), Right = Behind.Times(much) };
    }

    static NpcPose Pat(float t)
    {
        float much = Span(t, 0.1f, 4.2f, 0.6f);
        return new NpcPose
        {
            Low = 0.12f * much, Tilt = V(17f, 8f, 0f) * much, Head = V(4f + 9f * Span(t, 2.2f, 3.4f) * Mathf.Sin(t * 8f), 0f, 0f), Left = Hip.Times(much),
            Right = new NpcHand(V(-0.05f, -0.55f, 0.75f), V(0f, -0.1f, 1f), V(0f, -1f, 0f), V(1f, 0.1f, -0.4f), much), Touch = Span(t, 0.3f, 4f), Lift = 0.17f * Above(Pats, t),
        };
    }

    // Up, back, and then over to both sides, very slowly.
    static NpcPose Stretch(float t)
    {
        float up = Span(t, 0f, 6.6f, 0.9f), left = Span(t, 2.4f, 4.4f, 0.8f), right = Span(t, 4.3f, 6.4f, 0.8f), back = Span(t, 0.6f, 2.6f, 0.8f);
        var side = new NpcHand(V(-0.22f, -0.62f, 0.06f), Hip.Fingers, Hip.Palm, Hip.Elbow);
        return new NpcPose { Tilt = V(-15f * back, 0f, 24f * left - 24f * right), Head = V(-22f * back, 0f, 8f * left - 8f * right), Left = NpcHand.Between(Overhead.Times(up), side, left), Right = NpcHand.Between(Overhead.Times(up), side, right) };
    }

    // The nose almost on the stone.
    static NpcPose CloseUp(float t)
    {
        float much = Span(t, 0f, 4.8f, 0.7f);
        return new NpcPose { Low = 0.95f * much, Tilt = V(20f, 10f * Mathf.Sin(t * 1.3f), 0f) * much, Head = V(8f, 0f, 14f * Mathf.Sin(t * 1.9f)) * much };
    }

    // Two, and then no more.
    static NpcPose Copy(float t)
    {
        float squats = Span(t, 0.2f, 3.9f, 0.3f), tired = Span(t, 3.9f, 8.1f, 0.6f), puff = Mathf.Sin(t * 8f);
        NpcHand arms = AheadOf.Times(Span(t, 0.1f, 3.8f));
        return new NpcPose { Low = 0.8f * squats * Wave(t - 0.4f, 1.7f) + 0.2f * tired, Tilt = V((44f + 6f * puff) * tired, 0f, 0f), Head = V((-14f + 5f * puff) * tired, 0f, 9f * tired * Mathf.Sin(t * 1.1f)), Left = arms, Right = arms, Knees = tired };
    }

    // As the iron one beside her. Halfway she checks whether it is still right.
    static NpcPose Knight(float t)
    {
        float much = Span(t, 0.1f, 7.8f, 0.6f), checks = Span(t, 3.6f, 4.7f, 0.22f);
        NpcHand On(Vector3 place) => new NpcHand(place, V(-1f, 0.2f, 0.1f), V(0f, 0f, -1f), V(0.8f, -1f, 0f), much);
        return new NpcPose { Tilt = V(-6f, 0f, 0f) * much, Head = V(-9f * (1f - checks), 48f * checks, 0f) * much, Left = On(V(-0.3f, -0.62f, 0.6f)), Right = On(V(0.12f, 0.02f, 0.62f)) };
    }

    // Slowly, faster, much too fast. She is done. One more.
    static NpcPose Stamp(float t)
    {
        float much = Span(t, 0.1f, 7.9f, 0.5f), rests = Span(t, 5.4f, 6.4f, 0.25f), above = Above(Stamps, t);
        return new NpcPose
        {
            Tilt = V(14f + 5f * (1f - above), 0f, 0f) * much, Head = V(-6f - 14f * rests, 30f * rests, 0f), Left = new NpcHand(V(0.02f, 0.34f, 0.8f), V(0f, 0f, 1f), V(0f, -1f, 0f), V(1f, -0.4f, 0f), much),
            Right = new NpcHand(V(-0.1f, 0.12f, 0.75f), V(-0.2f, -1f, 0.2f), V(-1f, 0f, 0f), V(1f, 0f, 0f), much), Touch = Span(t, 0.4f, 7.7f, 0.4f), Lift = t < StampFrom || t > StampUntil - 0.2f ? 0f : 0.17f * Mathf.Max(above, rests),
        };
    }

    // How deep both of them are, so that the one behind goes along.
    static float Press(float t) => t < 5f ? 0.78f * Span(t, 0.8f, 5.2f, 0.4f) * Wave(t - 0.8f, 2.1f) : 0.7f * Ease((t - 5f) / 0.5f) * Ease((7.6f - t) / 0.6f);

    static NpcPose Spotted(float t)
    {
        float much = Span(t, 0f, 8.2f, 0.5f), stuck = Span(t, 5.4f, 7.2f), done = Ease((t - 7.5f) / 0.3f);
        NpcHand hand = NpcHand.Between(new NpcHand(V(0.3f, 0.3f, 0.12f), V(0f, 1f, -0.2f), V(0f, 0.3f, 1f), V(0.6f, -1f, 0f), much), Overhead.Times(much), done);
        return new NpcPose { Low = Press(t) - 0.05f * stuck * Mathf.Abs(Mathf.Sin(t * 5f)), Tilt = V(-4f * done, 0f, Shake(t) * 2f * stuck), Head = V(-10f * stuck, 0f, Shake(t) * 3f * stuck), Left = hand, Right = hand };
    }

    static NpcPose Spots(float t)
    {
        float much = Span(t, 0f, 8f, 0.5f), helps = Span(t, 5.3f, 7.3f);
        var hand = new NpcHand(V(0.25f, 0.42f, 0.6f + 0.15f * helps), V(0f, 0.7f, 0.7f), V(-0.4f, 0f, 1f), V(1f, -0.6f, 0f), much);
        return new NpcPose { Low = Press(t) * 0.7f, Tilt = V(5f + 14f * helps, 0f, Shake(t) * helps) * much, Head = V(-8f, 0f, 0f) * much, Left = hand, Right = hand };
    }

    // Both mean it, nobody hits anything, and both had meant to do something else.
    static NpcPose HighFive(float t, bool isBro)
    {
        float up = Span(t, 0f, 1.35f, 0.45f), swing = isBro ? Span(t, 1.15f, 2.2f, 0.22f) : Span(t, 1.5f, 2.5f, 0.22f), after = Ease((t - (isBro ? 2.3f : 2.6f)) / 0.4f) * Ease((4.5f - t) / 0.4f), wave = Mathf.Sin(t * 11f);
        var through = new NpcHand(isBro ? V(-0.75f, 0.36f, 0.4f) : V(-0.35f, -0.7f, 0.55f), V(-0.6f, -0.2f, 1f), V(-1f, -0.4f, 0f), V(1f, 0f, 0f));
        // He was only doing his hair; she waves at somebody behind him.
        NpcHand excuse = isBro ? new NpcHand(V(-0.12f, 0.72f, 0.02f + 0.1f * Mathf.Sin(t * 6f)), V(-0.8f, 0.5f, -0.6f), V(-0.4f, -1f, 0f), V(1f, 0.2f, 0.3f)) : new NpcHand(V(0.35f + 0.12f * wave, 0.75f, 0.25f), V(0.4f * wave, 1f, 0f), V(0f, 0f, 1f), V(1f, -0.6f, 0f));
        return new NpcPose
        {
            Tilt = V(-5f * up + (isBro ? 13f : 24f) * swing, 16f * up - 38f * swing, 0f), Head = V(-6f * after, 14f * swing + (isBro ? 38f : -20f) * after, 0f),
            Right = NpcHand.Between(NpcHand.Between(High.Times(Ease(t / 0.45f)), through, Ease((t - (isBro ? 1.15f : 1.5f)) / 0.22f)), excuse, Ease((t - (isBro ? 2.1f : 2.4f)) / 0.4f)).Times(Ease((4.5f - t) / 0.4f)), Left = isBro ? Hip.Times(after) : default,
        };
    }

    // Nothing at all, and the big one cannot keep it up.
    static NpcPose StandStill(float t, bool isBro)
    {
        float much = Span(t, 0f, isBro ? 6.9f : 7.5f, 0.3f), strain = isBro ? Mathf.Clamp01((t - 2f) / 4.6f) * much : 0f, lost = isBro ? Span(t, 6.7f, 9.2f, 0.4f) : 0f, won = isBro ? 0f : Ease((t - 7.4f) / 0.3f);
        NpcHand hand = NpcHand.Between(new NpcHand(V(0.05f, -0.97f, 0.02f), V(0f, -1f, 0f), V(-1f, 0f, 0f), V(0.4f, 0f, -1f), Span(t, 0f, isBro ? 6.9f : 20f, 0.3f)), Overhead, won);
        return new NpcPose
        {
            Low = 0.22f * lost, Tilt = V(-4f * much + (46f + 7f * Mathf.Sin(t * 8f)) * lost, 0f, Shake(t) * 2.2f * strain * strain), Head = V(-6f * much - 10f * lost, 0f, Shake(t + 1f) * 3.5f * strain * strain), Knees = lost, Left = hand, Right = hand,
        };
    }
}
