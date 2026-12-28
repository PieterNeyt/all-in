using UnityEngine;

// The way back: where it goes, how far he is on it, and what falls on it. Everything follows from the seconds of the chase, so the host and every computer know the same without a word. Apart from the scene; the sim walks through it.
public static class WoodsChase
{
    // ---- How hard it is. Changed here and nowhere else, then run AgentScripts/woods-sim.sh: about one in eight should not make it.
    // Seconds until he is loose from the tree, and until he comes. Metres per second (a player runs 4.7), how near he has to be, and how far behind the trunk he begins.
    public const float Loose = 5.5f, Comes = 8f, Pace = 4.05f, Reach = 0.9f, Begins = -3f;
    // Along the way: in the mouth of the gate.
    const float GateAt = 50f;
    // What holds him: how far along the way, and for how many seconds.
    static readonly (float at, float lasts)[] holds = { (24f, 1.8f), (GateAt, 3.6f), (96f, 2.2f) };
    // Islands that fall: the glow is there this long before, this wide it hits, and this long somebody lies on the ground.
    public const float Glows = 1.8f, HitWide = 1.7f, Down = 1.5f, StrikesEvery = 3.9f;
    // In the lava: how deep somebody is gone, how long it is dark, and how long he then lies on the last island.
    public const float Burns = -2f, Dark = 0.9f, Lies = 1.1f;
    // The ground breaks this far behind him.
    public const float BreaksBehind = 2f;

    // ---- Where it goes
    public readonly struct Slab
    {
        public readonly Vector3 At;
        public readonly float Wide;
        public Slab(float x, float y, float z, float wide) => (At, Wide) = (new Vector3(x, y, z), wide);
    }

    // The tongue of the gate, then from one to the next: every gap is a jump, and none is wider than somebody who runs can make.
    public static readonly Slab[] Slabs =
    {
        new Slab(-29.2f, -0.1f, 89.6f, 2.1f), new Slab(-33.4f, 0f, 86.6f, 1.9f), new Slab(-34.6f, 0.15f, 81.5f, 2f), new Slab(-31.6f, 0f, 77.3f, 1.8f), new Slab(-32.4f, -0.1f, 71.5f, 2.8f),
        new Slab(-36.9f, 0.05f, 68.2f, 1.7f), new Slab(-38.6f, 0.2f, 63.5f, 1.9f), new Slab(-35.7f, 0f, 59.2f, 1.9f), new Slab(-31.6f, -0.1f, 55.7f, 2.1f), new Slab(-31.2f, 0f, 49.4f, 2.9f),
        new Slab(-35.6f, 0.1f, 45.8f, 1.7f), new Slab(-37f, 0f, 41f, 1.9f), new Slab(-33f, 0f, 32.6f, 5.8f),
    };
    public static readonly Vector3 TongueEnd = new Vector3(-25.9f, 0f, 90.4f);
    const int First = 6;
    static readonly Vector3[] way = Way();
    // Metres along it at every corner.
    static readonly float[] far = Far();
    public static float Long => far[far.Length - 1];

    static Vector3[] Way()
    {
        var all = new Vector3[First + Slabs.Length + 1];
        (all[0], all[1], all[2], all[3], all[4], all[5]) = (WoodsMap.Path[5], WoodsMap.Path[4], WoodsMap.Path[3], new Vector3(0f, 0f, 92f), WoodsMap.Gate, TongueEnd);
        for (int i = 0; i < Slabs.Length; i++) all[First + i] = Slabs[i].At;
        all[all.Length - 1] = WoodsMap.WayOut;
        return all;
    }

    static float[] Far()
    {
        var all = new float[way.Length];
        for (int i = 1; i < all.Length; i++) all[i] = all[i - 1] + Flat(way[i] - way[i - 1]).magnitude;
        return all;
    }

    static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

    public static float AlongSlab(int slab) => far[First + slab];

    // A place on the way, and which way it goes there. Before the first corner straight on into the tree.
    public static Vector3 At(float along, out Vector3 ahead)
    {
        int i = 1;
        while (i < far.Length - 1 && far[i] < along) i++;
        ahead = way[i] - way[i - 1];
        ahead.y = 0f;
        ahead.Normalize();
        return Vector3.LerpUnclamped(way[i - 1], way[i], Mathf.Min(1f, (along - far[i - 1]) / (far[i] - far[i - 1])));
    }

    // How far somebody is: at the place on the way that he is nearest to.
    public static float Progress(Vector3 at)
    {
        float best = float.MaxValue, found = 0f;
        for (int i = 1; i < way.Length; i++)
        {
            Vector2 from = Flat(way[i - 1]), leg = Flat(way[i]) - from, to = Flat(at) - from;
            float t = Mathf.Clamp01(Vector2.Dot(to, leg) / leg.sqrMagnitude), off = (to - leg * t).sqrMagnitude;
            if (off < best) (best, found) = (off, Mathf.Lerp(far[i - 1], far[i], t));
        }
        return found;
    }

    // ---- Him

    // How far he is after so many seconds, and how much he is held: 0 free, 1 he hangs in it.
    public static float ManAt(float since, out float held)
    {
        float at = Begins, left = since - Comes;
        held = 0f;
        if (left <= 0f) return at;
        foreach ((float stop, float lasts) in holds)
        {
            float takes = (stop - at) / Pace;
            if (left < takes) return at + left * Pace;
            (left, at) = (left - takes, stop);
            if (left < lasts)
            {
                held = Mathf.Clamp01(Mathf.Min(left, lasts - left) * 5f);
                return at;
            }
            left -= lasts;
        }
        return at + left * Pace;
    }

    public static float ManAt(float since) => ManAt(since, out _);

    // Whatever lies behind him is gone, and whoever is there with it.
    public static bool Catches(float since, Vector3 at) => since > Comes && ManAt(since) + Reach >= Progress(at);

    public static bool IsBroken(int slab, float since) => ManAt(since) > AlongSlab(slab) + Slabs[slab].Wide + BreaksBehind;

    // ---- What falls out of the sky

    // Where, and the seconds of the first one: in the woods, before the gate, and on the three islands that are wide enough to wait on.
    public static readonly (Vector3 at, float first)[] Strikes = { (new Vector3(5f, 0f, 102f), 5f), (new Vector3(-4f, 0f, 91.6f), 6.7f), (Slabs[4].At, 8f), (Slabs[9].At, 7f), (Slabs[12].At + new Vector3(-1.4f, 0f, 3.2f), 6f) };

    // From 0 to 1 as the glow grows, then 0 again: it is there.
    public static float Glow(int strike, float since)
    {
        float t = since - Strikes[strike].first + Glows;
        return t < 0f ? 0f : Mathf.Clamp01(Mathf.Repeat(t, StrikesEvery) / Glows) * (Mathf.Repeat(t, StrikesEvery) < Glows ? 1f : 0f);
    }

    // Seconds since the last one came down here, or a very long time.
    public static float SinceHit(int strike, float since) => since < Strikes[strike].first ? 1000f : Mathf.Repeat(since - Strikes[strike].first, StrikesEvery);

    public static bool Hits(int strike, float before, float since, Vector3 at) => SinceHit(strike, since) < since - before && Flat(at - Strikes[strike].at).magnitude < HitWide;
}
