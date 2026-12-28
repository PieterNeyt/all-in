using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What stands in the orangery: the tree, the well and the tubs in which nothing grows any more.
public static class OrangeryThings
{
    public const string WellName = "Orangery well", PlanterName = "Orangery planter", PulleyPart = "Pulley";
    // Of the well: its rim, half of its mouth, and where the rope comes down from the pulley.
    public const float WellHigh = 0.78f, Mouth = 0.5f, Water = -2.9f, PulleyHigh = 2.25f, PulleySize = 0.12f;

    static readonly Paint Bark = Paint.Of("#342b22", 0.04f).With(Pattern.Wood, "#120e0a", 0.7f), Stone = Weathered("#5a5548", "#2a2920", 0.08f), Oak = Paint.Of("#3a2a1c", 0.12f).With(Pattern.Wood, "#170f09", 1f), Dark = Paint.Of("#05070a", 0.9f), Clay = Paint.Of("#6e4330", 0.1f).With(Pattern.Stone, "#38211a", 1.2f), Soil = Paint.Of("#1d1710", 0.02f);

    public static GameObject[] All() => new[] { WellModel(), PlanterModel() }.Concat(OrangeryBeds.All()).Concat(OrangeryGroups.All()).ToArray();

    // On top of the soil lies one more place for loot.
    public static RoomPlan.Piece Planter(int number, Vector3 at, float turn) => new RoomPlan.Piece
    {
        Things = new[] { new RoomPlan.Spot(PlanterName, at, turn) },
        Solid = new[] { new RoomPlan.Box("Planter", at + V(0f, 0.3f, 0f), V(0.66f, 0.6f, 0.66f), V(0f, turn, 0f)) },
        Loots = new[] { new RoomPlan.Loot(number, StashKind.Open, Size.Small, at + Quaternion.Euler(0f, turn, 0f) * V(0f, 0.565f, 0.17f), turn) },
    };

    // ---- The tree. Its origin is on the floor, in the middle of its bed.

    // What grew on it: how high, on which side, how large and how far out.
    static readonly (float high, float turn, float size, float far)[] Burls = { (1.15f, 250f, 0.2f, 0.13f), (1.95f, 300f, 0.15f, 0.1f), (0.95f, 20f, 0.17f, 0.1f), (2.3f, 160f, 0.2f, 0.14f), (2.7f, 60f, 0.14f, 0.09f) };
    static readonly Vector3[] Heart = { V(0f, 0.3f, 0f), V(0.05f, 0.75f, 0.02f), V(-0.06f, 1.35f, 0.05f), V(0.03f, 2f, -0.02f), V(0.14f, 2.7f, 0.05f), V(0.05f, 3.4f, 0.02f) };

    // How deep the bark is split here, from 0 to 1; it winds around the trunk.
    static float Split(float r, float a)
    {
        float bend = Field(V(Mathf.Cos(a), r * 5f, Mathf.Sin(a)), 0.45f, 622), along = Mathf.Sqrt(Mathf.Abs(Mathf.Sin(a * 7f + r * 4f + 2.4f * bend)));
        return along * (1f - 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Sin(r * 24f + bend * 9f + 2f * Mathf.Sin(a * 3f))), 10f));
    }

    // Where the largest bough broke off, and rot got in: 0 in the middle of the hole, 1 at its lip.
    static float Hollow(Vector3 middle, float a)
    {
        float aside = Mathf.DeltaAngle(a * Mathf.Rad2Deg, 212f) * Mathf.Deg2Rad * 0.36f / 0.12f, over = (middle.y - 1.62f) / 0.2f;
        return Mathf.Sqrt(aside * aside + over * over);
    }

    static Vector3 Side(float r, float c)
    {
        Vector3 middle = OrangeryGrowth.Through(Heart, r);
        float a = (c - Mathf.Floor(c)) * 2f * Mathf.PI, foot = Mathf.Pow(1f - Mathf.Clamp01(r), 7f), root = RootTurns.Max(turn => Mathf.Max(0f, Mathf.Cos(a - turn * Mathf.Deg2Rad)));
        float far = Mathf.Lerp(0.4f, 0.26f, r) + foot * (0.03f + 0.16f * Mathf.Pow(root, 6f)) + 0.05f * Split(r, a) + 0.03f * Mathf.Sin(a * 2f + r * 5f), hole = Hollow(middle, a);
        far += 0.075f * Mathf.Exp(-Mathf.Pow((hole - 1.25f) / 0.4f, 2f)) - 0.24f * Mathf.SmoothStep(0f, 1f, (1.05f - hole) / 0.5f);
        foreach ((float high, float turn, float size, float up) in Burls)
        {
            float aside = Mathf.DeltaAngle(a * Mathf.Rad2Deg, turn) * Mathf.Deg2Rad * 0.36f, over = middle.y - high;
            far += up * Mathf.Exp(-(aside * aside + over * over) / (size * size * 0.45f));
        }
        // At the top it goes over into the boughs.
        far *= Mathf.Lerp(1f, 0.3f, Mathf.SmoothStep(0f, 1f, (r - 0.84f) / 0.16f));
        return middle + V(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far);
    }

    public static Sculpt Trunk()
    {
        Seed(1611);
        var s = new Sculpt();
        HallFurniture.Soft(s, Bark, 78, 84, Side, (r, c) => Mathf.Lerp(0.3f, 1.2f, Split(r, c * 2f * Mathf.PI)) * Mathf.Lerp(0.08f, 1f, Hollow(OrangeryGrowth.Through(Heart, r), c * 2f * Mathf.PI) - 0.35f));
        Vector3 Bent(Vector3 a, Vector3 way, float length, float t, float bow, Vector3 aside) => a + way * (length * t) + aside * (bow * Mathf.Sin(t * Mathf.PI)) + Vector3.up * (0.2f * length * t * t);
        // Never through the glass, and never down to where somebody walks.
        Vector3 Kept(Vector3 at)
        {
            float far = V(at.x, 0f, at.z).magnitude, low = Mathf.Lerp(0.5f, 2.35f, (far - 0.5f) / 0.9f);
            return V(at.x, Mathf.Clamp(at.y, low, Orangery.RoofAt(at.x + Orangery.Tree.x) - 0.18f), at.z);
        }
        var hangs = new List<Vector3>();
        void Bough(Vector3 from, Vector3 way, float length, float thick, int depth)
        {
            int pieces = new[] { 9, 6, 4, 2 }[depth];
            Vector3 aside = Vector3.Cross(way, V(R(-1f, 1f), R(-0.4f, 1f), R(-1f, 1f))).normalized;
            float bow = length * R(-0.16f, 0.16f), crooked = length * 0.03f;
            Vector3[] path = Enumerable.Range(0, pieces + 1).Select(i => i == 0 ? from : Kept(Bent(from, way, length, i / (float)pieces, bow, aside) + V(R(-crooked, crooked), R(-crooked, crooked), R(-crooked, crooked)))).ToArray();
            float knots = R(0f, 9f);
            Lean.Cord(s, Bark.Times(R(0.75f, 1.05f)), depth == 0 ? Ironwork.Curve(20, t => OrangeryGrowth.Through(path, t)) : path, t => (depth == 3 ? thick * (1f - t) : Mathf.Lerp(thick, thick * 0.5f, t)) * (1f + 0.13f * Mathf.Sin(t * 17f + knots)), new[] { 11, 8, 5, 3 }[depth]);
            if (depth == 0) hangs.Add(path[6]);
            if (depth == 3) return;
            int twigs = new[] { 4, 3, 2 }[depth];
            for (int i = 0; i < twigs; i++)
            {
                // The last one goes on where this one ends.
                int at = i == twigs - 1 ? pieces : Mathf.Max(1, pieces - 1 - 2 * i % pieces);
                Vector3 on = (path[at] - path[at - 1]).normalized;
                Bough(path[at], (on + V(R(-0.8f, 0.8f), R(-0.25f, 0.6f), R(-0.8f, 0.8f))).normalized, length * R(0.45f, 0.65f), thick * 0.48f, depth + 1);
            }
        }
        for (int i = 0; i < 6; i++)
        {
            float a = (i + R(-0.2f, 0.2f)) * Mathf.PI / 3f, up = R(0.2f, 0.75f);
            Bough(Vector3.Lerp(Heart[4], Heart[5], i / 5f) - Vector3.up * 0.15f, V(Mathf.Cos(a), up, Mathf.Sin(a)).normalized, R(2.1f, 2.9f), 0.15f, 0);
        }
        foreach (Vector3[] root in Roots)
        {
            float Thick(float t) => 0.125f * Mathf.Pow(1f - t, 0.7f) * (1f + 0.12f * Mathf.Sin(t * 23f + root[0].x * 30f));
            Vector3 On(float t) => OrangeryGrowth.Through(root, t);
            Lean.Cord(s, Bark.Times(0.8f), Ironwork.Curve(18, On), Thick, 10);
            // Strands that wind over it, and one that goes its own way.
            for (int k = 0; k < 4; k++)
                Lean.Cord(s, Bark.Times(R(0.75f, 1.1f)), Ironwork.Curve(18, t =>
                {
                    Vector3 along = (On(Mathf.Min(1f, t + 0.02f)) - On(Mathf.Max(0f, t - 0.02f))).normalized, aside = Vector3.Cross(Vector3.up, along).normalized, over = Vector3.Cross(along, aside);
                    float a = k * 0.9f - 1.3f + 0.7f * Mathf.Sin(t * 9f + k * 2f);
                    return On(t) + (aside * Mathf.Sin(a) + over * Mathf.Cos(a)) * (Thick(t) * 0.84f);
                }), t => Thick(t) * 0.34f, 6);
            Vector3 fork = On(0.62f), way = On(0.75f) - fork, off = Quaternion.Euler(0f, root[0].x > 0f ? 38f : -38f, 0f) * way;
            Lean.Cord(s, Bark.Times(0.85f), OrangeryGrowth.Smooth(7, fork, V(fork.x + off.x, 0.05f, fork.z + off.z), V(fork.x + off.x * 2f + way.x * 0.4f, 0.01f, fork.z + off.z * 2f + way.z * 0.4f)), t => 0.05f * Mathf.Pow(1f - t, 0.8f), 7);
        }
        // What it bears. Above every head, and none over the side where somebody prunes.
        for (int i = 0; i < hangs.Count; i++)
        {
            Vector3 bough = hangs[i], top = bough - Vector3.up * R(0.22f, 0.4f);
            float length = Mathf.Min(R(1.15f, 1.5f), top.y - 2.45f);
            if (length < 0.7f) continue;
            Lean.Cord(s, OrangeryGrowth.Stem, OrangeryGrowth.Smooth(5, bough, (bough + top) / 2f + V(0.03f, 0f, -0.02f), top), t => Mathf.Lerp(0.02f, 0.028f, t), 7);
            OrangeryGrowth.Pod(s, top, length, length * 0.18f, i == Torn ? 180f : i * 70f, i == Torn);
        }
        Shoe(s, V(0.62f, Orangery.BedHigh - 0.02f, -0.5f));
        return s;
    }

    // The pod that hangs nearest to whoever comes in.
    const int Torn = 4;

    // It fell out of one of them.
    static void Shoe(Sculpt s, Vector3 at)
    {
        Paint leather = Paint.Of("#2a1812", 0.4f).With(Pattern.Leather, "#120a07", 3f);
        Quaternion way = Quaternion.Euler(0f, 215f, 12f);
        s.Box(leather.Times(0.6f), at + way * V(0f, 0.012f, 0f), V(0.042f, 0.012f, 0.13f), 0.01f, way, 2);
        HallFurniture.Soft(s, leather, 10, 13, (r, c) =>
        {
            float a = c * Mathf.PI, round = Mathf.Sqrt(Mathf.Max(0.0001f, 1f - Mathf.Pow(r * 2f - 1f, 6f))), high = Mathf.Lerp(0.09f, 0.045f, Mathf.SmoothStep(0f, 1f, r * 1.5f));
            return at + way * V(-Mathf.Cos(a) * 0.04f * round, 0.022f + Mathf.Sin(a) * high * round, Mathf.Lerp(-0.125f, 0.128f, r));
        }, (r, c) => 1f);
    }

    // Over the edge of the bed and on across the floor. Not at the south side, for there somebody prunes, and not to the north, where the floor stays flat for the way down below it.
    static readonly float[] RootTurns = { 24f, 48f, 126f, 184f, 212f, 244f, 338f };
    public static readonly Vector3[][] Roots = RootTurns.Select((turn, i) =>
    {
        float length = Mathf.Lerp(0.8f, 1.5f, Own(V(turn, 0f, 0f), 621));
        Vector3 On(float far, float high, float bend) { float a = (turn + bend) * Mathf.Deg2Rad; return V(Mathf.Cos(a) * far, high, Mathf.Sin(a) * far); }
        const float rim = Orangery.BedHalf, high = Orangery.BedHigh;
        return new[] { On(0.3f, high + 0.12f, -8f), On(0.85f, high + 0.02f, 4f), On(rim - 0.08f, high + 0.05f, 0f), On(rim + 0.11f, high - 0.12f, -1f), On(rim + 0.18f, 0.07f, 2f), On(rim + 0.3f + length * 0.5f, 0.03f, i % 2 == 0 ? 9f : -8f), On(rim + 0.3f + length, 0.01f, i % 2 == 0 ? 3f : -14f) };
    }).ToArray();

    // ---- The well. Origin on the floor; the shaft goes on below it.

    static GameObject WellModel()
    {
        Seed(1612);
        var model = new Model(WellName);
        var s = new Sculpt();
        const int sides = 16;
        // Its rim is of loose blocks, and the shaft goes down behind them.
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 9; i++)
            {
                float a = (i + row * 0.5f) * 40f, high = row == 0 ? 0f : 0.36f;
                Quaternion turn = Quaternion.Euler(0f, a, 0f);
                s.Prism(Stone.Times(R(0.7f, 1.05f)), turn * V(0f, high, 0.68f), H(0.255f, 0.17f), turn * V(0f, high + 0.345f, 0.675f), H(0.25f, 0.165f), turn);
            }
        s.Lathe(Stone.Times(1.05f), Vector3.zero, Vector3.up, sides, H(0.86f, 0.7f), H(0.88f, WellHigh - 0.02f), H(0.86f, WellHigh), H(Mouth, WellHigh), H(Mouth - 0.02f, WellHigh - 0.05f), H(Mouth, 0f), H(Mouth, Water - 0.1f));
        s.Lathe(Dark, V(0f, Water, 0f), Vector3.up, sides, H(Mouth, 0f), H(0f, 0.001f));
        // Two posts with a beam, along x; whoever hauls stands south of it.
        foreach (float side in Sides)
        {
            s.Prism(Oak, V(side * 0.72f, WellHigh, 0f), H(0.05f, 0.05f), V(side * 0.66f, 2.45f, 0f), H(0.042f, 0.042f));
            s.Beam(Oak, V(side * 0.66f, 2.05f, 0f), V(side * 0.36f, 2.42f, 0f), 0.03f, 0.03f);
        }
        s.Beam(Oak, V(-0.92f, 2.46f, 0f), V(0.92f, 2.46f, 0f), 0.05f, 0.06f);
        Lean.Cord(s, Ironwork.Iron, 0.012f, 4, V(0f, 2.41f, 0f), V(0f, PulleyHigh, 0f));
        model.Part("Well", null, Vector3.zero, s);
        s = new Sculpt();
        s.Lathe(Oak.Times(0.8f), V(-0.025f, 0f, 0f), Vector3.right, 12, H(0f, 0f), H(PulleySize + 0.02f, 0f), H(PulleySize, 0.018f), H(PulleySize, 0.032f), H(PulleySize + 0.02f, 0.05f), H(0f, 0.05f));
        // So that one sees it turn.
        foreach (float side in Sides) s.Prism(Dark, V(0.026f * side, 0f, 0.03f), H(0.002f, 0.012f), V(0.026f * side, 0f, 0.09f), H(0.002f, 0.012f));
        model.Part(PulleyPart, null, V(0f, PulleyHigh, 0f), s);
        return model.Save();
    }

    static GameObject PlanterModel()
    {
        Seed(1613);
        var model = new Model(PlanterName);
        var s = new Sculpt();
        s.Lathe(Clay, Vector3.zero, Vector3.up, 12, H(0.2f, 0f), H(0.3f, 0.42f), H(0.31f, 0.5f), H(0.35f, 0.51f), H(0.35f, 0.6f), H(0.29f, 0.6f), H(0.28f, 0.55f));
        s.Lathe(Soil, V(0f, 0.55f, 0f), Vector3.up, 12, H(0.29f, 0f), H(0f, 0.012f));
        // An orange tree, once.
        Lean.Cord(s, Bark, new[] { V(0f, 0.54f, -0.06f), V(0.02f, 0.95f, -0.07f), V(-0.02f, 1.35f, -0.05f) }, t => Mathf.Lerp(0.032f, 0.02f, t), 5);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 137f * Mathf.Deg2Rad, up = Mathf.Lerp(1.05f, 1.35f, i / 8f);
            Vector3 way = V(Mathf.Cos(a), 0.75f, Mathf.Sin(a)), at = V(0f, up, -0.055f);
            Lean.Cord(s, Bark, new[] { at, at + way * 0.2f, at + way * 0.36f + V(0f, -0.04f, 0f) }, t => 0.012f * (1f - t), 3);
        }
        // One orange stayed.
        s.Lathe(Paint.Of("#4a2a12", 0.1f), V(0.16f, 1.2f, 0.06f), Vector3.up, 7, H(0f, 0f), H(0.026f, 0.012f), H(0.03f, 0.032f), H(0.018f, 0.054f), H(0f, 0.058f));
        model.Part("Planter", null, Vector3.zero, s);
        return model.Save();
    }
}
