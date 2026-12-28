using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// The orchestra of the ballroom: three skeletons in what is left of their tail coats, wired back into their chairs by somebody, and a harp without a harpist. Origin on the floor below the seat; they look along +z.
// Of each of them one bone is a part of its own, with its joint as origin: that one can be missing (MusicianBones).
public static class Orchestra
{
    public const string Cellist = "Ballroom cellist", Violinist = "Ballroom violinist", Hornist = "Ballroom hornist", Harp = "Ballroom harp", Case = "Ballroom cello case";
    public const string Head = "Head", Forearm = "Forearm", Shin = "Shin", Bow = "Bow";
    const float Seat = 0.46f;

    static readonly Paint Hollow = Paint.Of("#0c0908", 0.02f), Coat = Paint.Of("#211e22", 0.05f).With(Pattern.Cloth, "#0d0b0d", 1f), Lining = Paint.Of("#2b1214", 0.05f).With(Pattern.Cloth, "#120708", 1f), Shoe = Paint.Of("#1a1412", 0.35f).With(Pattern.Leather, "#0a0706", 2f),
        Oak = Paint.Of("#3a2517", 0.25f).With(Pattern.Wood, "#170d07", 1f), Varnish = Paint.Of("#5a2a12", 0.55f).With(Pattern.Wood, "#24100a", 1.4f), Ebony = Paint.Of("#120e0d", 0.4f), Hair = Paint.Of("#6d6350", 0.1f), Brass = Paint.Of("#6f5426", 0.5f, 0.7f).With(Pattern.Metal, "#23301f", 2f),
        Velvet = Paint.Of("#4d1016", 0.08f).With(Pattern.Cloth, "#22060a", 1f), Leather = Paint.Of("#1f1714", 0.3f).With(Pattern.Leather, "#0e0a08", 1f), Linen = Paint.Of("#574d3c", 0.04f).With(Pattern.Cloth, "#2c2519", 1f);
    static readonly Color Dust = new Color(0.105f, 0.092f, 0.075f), Damp = new Color(0.012f, 0.01f, 0.009f);

    public static GameObject[] All() => new[] { CellistModel(), ViolinistModel(), HornistModel(), HarpModel(), CaseModel() };

    // Of one body, seated. The first of two is his left, at -x.
    class Pose
    {
        public Vector3 Hips = V(0f, Seat + 0.075f, -0.05f), Neck = V(0f, 1.09f, -0.02f);
        public Vector3[] Elbows, Wrists, Knees = { V(-0.15f, 0.53f, 0.38f), V(0.15f, 0.53f, 0.38f) }, Ankles = { V(-0.15f, 0.1f, 0.4f), V(0.15f, 0.1f, 0.4f) };
        // Another number, other stains and tears.
        public int What;
        public Vector3 Shoulder(int i) => Neck + V(i == 0 ? -0.175f : 0.175f, -0.075f, -0.01f);
    }

    // ---- Clothes and chairs

    // Cloth that is seen from both sides, and dust on whatever looks up.
    static void Cloth(Sculpt s, Paint outside, Paint inside, int rows, int columns, Func<float, float, Vector3> at, int what)
    {
        int from = s.Count;
        HallFurniture.Soft(s, outside, rows, columns, at, (r, c) => Mathf.Lerp(0.7f, 1.2f, Own(V(c, r, what), 761)));
        HallFurniture.Soft(s, inside, rows, columns, (r, c) => at(r, 1f - c), (r, c) => 0.6f);
        Worn(s, from, what);
    }

    static void Worn(Sculpt s, int from, int what) => s.Shade(from, (at, way, color) => Color.Lerp(Color.Lerp(color, Dust, 0.75f * Mathf.Clamp01(way.y) * Field(at, 0.18f, what)), Damp, 0.7f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.24f, what + 1) - 0.5f) / 0.2f)));

    // A sleeve or a leg that lies on the bone below it and is empty for the rest. It ends in rags.
    static void Sleeve(Sculpt s, Vector3 from, Vector3 to, float end, float wide, float narrow, int what)
    {
        Vector3 way = to - from, side = Vector3.Cross(way, Vector3.up).normalized, up = Vector3.Cross(side, way).normalized;
        Cloth(s, Coat, Coat.Times(0.4f), 7, 12, (r, c) =>
        {
            float a = -c * 2f * Mathf.PI, t = r * (end + 0.09f * Mathf.Sin(a * 3f + what) * r * r), size = Mathf.Lerp(wide, narrow, r) * (1f + 0.1f * Mathf.Sin(a * 4f + r * 7f + what)), over = Mathf.Cos(a);
            // On top the bone carries it, below it hangs.
            return from + way * t + side * Mathf.Sin(a) * size * 0.85f + up * (over > 0f ? over * size * 0.5f : over * size * (1.05f + 0.25f * Mathf.Sin(r * 9f + what)));
        }, 770 + what);
    }

    // Open in front, so that his ribs are seen. The tails hang down behind the seat.
    static void TailCoat(Sculpt s, Pose p)
    {
        Vector3 up = p.Neck - p.Hips;
        float[] wide = { 0.062f, 0.13f, 0.185f, 0.178f, 0.165f, 0.16f, 0.17f, 0.175f }, deep = { 0.062f, 0.085f, 0.115f, 0.125f, 0.125f, 0.12f, 0.125f, 0.13f };
        Cloth(s, Coat, Lining, 12, 17, (r, c) =>
        {
            float open = Mathf.Lerp(24f, 62f, Mathf.Sin(Mathf.Clamp01(r * 1.05f) * Mathf.PI * 0.62f)) + 7f * Mathf.Sin(r * 11f + p.What), a = Mathf.Lerp(90f - open, open - 270f, c) * Mathf.Deg2Rad;
            float row = Mathf.Min(r / 0.72f, 1f) * (wide.Length - 1), sin = Mathf.Sin(a), fold = 1f + 0.055f * Mathf.Sin(a * 6f + p.What) * (0.3f + r);
            int i = Mathf.Min((int)row, wide.Length - 2);
            float w = Mathf.Lerp(wide[i], wide[i + 1], row - i) * fold, d = Mathf.Lerp(deep[i], deep[i + 1], row - i) * fold;
            // Below the seat only the back goes on, in two tails with torn ends.
            float over = Mathf.Clamp01((r - 0.72f) / 0.28f), back = Mathf.Clamp01(-sin * 1.6f), split = Mathf.Abs(Mathf.Cos(a)), tail = over * back * (0.42f + 0.1f * Mathf.Sin(c * 37f + p.What)) * Mathf.Clamp01(0.35f + split * 2f);
            return p.Neck + V(0f, -0.045f, -0.01f) - up * (0.96f * Mathf.Min(r / 0.72f, 1f)) + V(Mathf.Cos(a) * w, -tail, sin * d - 0.035f * Mathf.Clamp01(r * 3f) - 0.09f * over * back);
        }, 780 + p.What);
        // The collar stands, and one side of it hangs loose.
        foreach (float side in Sides)
        {
            Vector3 On(float t, float x, float z) => p.Neck + V(side * Mathf.Lerp(0.05f, 0.095f, t) + side * x, Mathf.Lerp(0.005f, -0.24f, t), Mathf.Lerp(0.045f, 0.125f, t) + z);
            float loose = side > 0f ? 0.03f : 0f;
            for (int i = 0; i < 3; i++) Flat(s, Lining.Times(1.2f - 0.2f * i), V(side * 0.4f, 0.1f, 1f), On(i / 3f, 0f, 0.012f), On((i + 1) / 3f, 0f, 0.012f), On((i + 1) / 3f, 0.055f * (3 - i) / 3f, loose * i), On(i / 3f, 0.055f, loose * i));
        }
        // What is left of a bow tie, around the bare neck.
        foreach (float side in Sides) Flat(s, Linen, Vector3.forward, p.Neck + V(0f, -0.008f, 0.05f), p.Neck + V(side * 0.05f, 0.012f - 0.02f * side, 0.045f), p.Neck + V(side * 0.056f, -0.03f - 0.02f * side, 0.042f));
    }

    static void Chair(Sculpt s, int what)
    {
        int from = s.Count;
        s.Box(Oak, V(0f, Seat - 0.02f, 0f), V(0.215f, 0.02f, 0.21f), 0.008f, null, 1);
        s.Sheet(Velvet, (r, c) => (V((c - 0.5f) * 0.37f, Seat + 0.028f * Mathf.Sin(r * Mathf.PI) * Mathf.Sin(c * Mathf.PI) - 0.012f * Mathf.Exp(-40f * ((r - 0.5f) * (r - 0.5f) + (c - 0.6f) * (c - 0.6f))), (r - 0.5f) * 0.36f), Vector3.up), 6, 6);
        foreach (float side in Sides)
        {
            s.Lathe(Oak, V(side * 0.18f, 0f, 0.175f), Vector3.up, 7, H(0.014f, 0f), H(0.022f, 0.05f), H(0.015f, 0.09f), H(0.024f, 0.26f), H(0.015f, 0.34f), H(0.026f, 0.38f), H(0.026f, Seat - 0.04f));
            Lean.Cord(s, Oak, new[] { V(side * 0.185f, 0f, -0.25f), V(side * 0.18f, Seat, -0.205f), V(side * 0.18f, 0.72f, -0.225f), V(side * 0.165f, 1.01f, -0.28f) }, _ => 0.02f, 5);
            s.Lathe(Oak, V(side * 0.165f, 1f, -0.278f), Vector3.up, 6, H(0.02f, 0f), H(0.028f, 0.025f), H(0.012f, 0.045f), H(0f, 0.06f));
            s.Beam(Oak, V(side * 0.18f, 0.17f, 0.17f), V(side * 0.183f, 0.17f, -0.235f), 0.011f, 0.011f);
        }
        // Of the three splats one is gone.
        foreach (float x in new[] { -0.09f, 0.085f }) Lean.Cord(s, Oak, new[] { V(x, 0.6f, -0.216f), V(x * 0.7f, 0.75f, -0.235f), V(x, 0.94f, -0.262f) }, t => 0.012f + 0.006f * Mathf.Sin(t * Mathf.PI), 4);
        s.Beam(Oak, V(-0.18f, 0.58f, -0.213f), V(0.18f, 0.58f, -0.213f), 0.018f, 0.01f);
        Lean.Cord(s, Oak, new[] { V(-0.17f, 0.93f, -0.262f), V(-0.07f, 0.985f, -0.272f), V(0.07f, 0.985f, -0.272f), V(0.17f, 0.93f, -0.262f) }, _ => 0.021f, 5);
        Worn(s, from, what);
    }

    // The bones of the foot are in a shoe of which the front has come open.
    static void Foot(Sculpt s, Vector3 ankle, int what)
    {
        int from = s.Count;
        Vector3 At(float x, float y, float z) => V(ankle.x + x, y, ankle.z + z);
        foreach (float side in Sides) DrugParts.Egg(s, Skeleton.Bone, ankle + V(side * 0.022f, -0.004f, 0f), Vector3.one * 0.014f, null, 4, 6);
        // Sole, heel, and leather around it.
        s.Prism(Shoe, At(0f, 0f, -0.045f), H(0.033f, 0.035f), At(0f, 0.022f, -0.045f), H(0.034f, 0.036f));
        s.Prism(Shoe, At(0f, 0.006f, 0.095f), H(0.041f, 0.085f), At(0f, 0.017f, 0.095f), H(0.043f, 0.088f));
        HallFurniture.Soft(s, Shoe, 5, 13, (r, c) =>
        {
            float a = -c * 2f * Mathf.PI, z = Mathf.Cos(a), wide = Mathf.Lerp(0.043f, 0.03f, r);
            return At(Mathf.Sin(a) * wide, 0.02f + r * (z > 0f ? 0.045f : 0.075f) + 0.004f * Mathf.Sin(a * 5f + what), z > 0f ? z * Mathf.Lerp(0.17f, 0.05f, r) : z * Mathf.Lerp(0.085f, 0.05f, r));
        }, (r, c) => 0.7f + 0.5f * r);
        // His toes look out.
        for (int i = 0; i < 4; i++) Lean.Cord(s, Skeleton.Bone, new[] { At(-0.022f + 0.014f * i, 0.034f, 0.12f), At(-0.025f + 0.016f * i, 0.036f, 0.17f), At(-0.026f + 0.0165f * i, 0.024f, 0.202f - 0.006f * i) }, t => 0.0072f - 0.0035f * t, 5);
        Skeleton.Old(s, from, what);
    }

    static void Lower(Sculpt s, Vector3 knee, Vector3 ankle, int what)
    {
        Skeleton.Pair(s, knee, ankle, 0.0145f, 0.0075f, Vector3.right);
        Foot(s, ankle, what);
    }

    // Everything but the head and what Without says: a forearm (0 or 1) or a shin (2 or 3).
    static Sculpt Body(Pose p, int without)
    {
        var s = new Sculpt();
        Chair(s, 790 + p.What);
        int from = s.Count;
        Skeleton.Chest(s, p.Neck + V(0f, -0.03f, -0.03f), p.Hips + V(0f, 0.03f, -0.055f), Vector3.forward);
        Skeleton.Pelvis(s, p.Hips);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Skeleton.Shoulder(s, p.Neck, p.Shoulder(i), side);
            Skeleton.Long(s, p.Shoulder(i), p.Elbows[i], 0.0125f, Vector3.forward);
            if (without != i) Skeleton.Pair(s, p.Elbows[i], p.Wrists[i], 0.0085f, 0.008f, V(0f, 1f, 0.3f));
            Vector3 hip = p.Hips + V(side * 0.095f, -0.01f, 0.02f);
            Skeleton.Long(s, hip, p.Knees[i], 0.017f, Vector3.right);
            // The knee cap.
            DrugParts.Egg(s, Skeleton.Bone, p.Knees[i] + V(0f, 0.012f, 0.026f), V(0.019f, 0.021f, 0.01f), null, 4, 7);
            if (without != 2 + i) Lower(s, p.Knees[i], p.Ankles[i], 800 + p.What + i);
        }
        Skeleton.Old(s, from, 810 + p.What);
        for (int i = 0; i < 2; i++)
        {
            Vector3 hip = p.Hips + V(i == 0 ? -0.09f : 0.09f, 0f, -0.01f);
            Skeleton.Wired(s, p.Elbows[i], p.Elbows[i] - p.Shoulder(i), 0.021f);
            Skeleton.Wired(s, p.Knees[i], p.Ankles[i] - p.Knees[i], 0.027f);
            Sleeve(s, p.Shoulder(i) + V(0f, 0.012f, 0f), p.Elbows[i], 0.83f, 0.072f, 0.055f, p.What + i);
            Sleeve(s, hip, p.Knees[i], 0.84f, 0.085f, 0.062f, p.What + 2 + i);
        }
        // Around his ribs and the back of the chair.
        Lean.Cord(s, Skeleton.Wire, Enumerable.Range(0, 25).Select(i => i * 0.53f).Select(a => V(0.185f * Mathf.Cos(a), 0.79f + 0.004f * a, -0.095f + (Mathf.Sin(a) > 0f ? 0.165f : 0.16f) * Mathf.Sin(a))).ToArray(), _ => 0.0017f, 3);
        TailCoat(s, p);
        return s;
    }

    static Sculpt HeadOf(float open, int what)
    {
        var s = new Sculpt();
        Skeleton.Skull(s, open, what);
        return s;
    }

    // ---- Who plays

    // The outline of a violin, from its foot (0) to its shoulders (1): how wide it is there.
    static readonly Vector2[] Outline = { H(0.05f, 0f), H(0.17f, 0.012f), H(0.255f, 0.07f), H(0.29f, 0.17f), H(0.28f, 0.28f), H(0.225f, 0.36f), H(0.232f, 0.385f), H(0.172f, 0.45f), H(0.155f, 0.53f), H(0.178f, 0.61f), H(0.222f, 0.655f), H(0.212f, 0.68f), H(0.232f, 0.76f), H(0.225f, 0.86f), H(0.17f, 0.945f), H(0.085f, 0.985f), H(0.04f, 1f) };

    // Both of a violin and of a cello: the strings on +z, the scroll up. Size is its length without the neck.
    public static void Fiddle(Sculpt s, Vector3 foot, Quaternion turn, float size, int what)
    {
        int from = s.Count, last = Outline.Length - 1;
        Vector3 At(float x, float y, float z) => foot + turn * (V(x, y, z) * size);
        const float deep = 0.075f;
        // Both sides are arched: highest in the middle, and hollow just inside the edge.
        foreach (float z in Sides)
            s.Sheet(Varnish.Times(z > 0f ? 1f : 0.8f), (r, c) =>
            {
                Vector2 p = Outline[Mathf.RoundToInt((z > 0f ? r : 1f - r) * last)];
                float x = c * 2f - 1f, arch = 0.045f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(x * Mathf.PI / 2f)), 1.3f) * Mathf.Sin(p.y * Mathf.PI);
                return (At(x * p.x * 1.03f, p.y, z * (deep + arch)), turn * V(x * 0.42f, (p.y - 0.5f) * 0.35f, z).normalized);
            }, last + 1, 7);
        foreach (float side in Sides)
        {
            for (int i = 0; i < last; i++)
            {
                Vector2 a = Outline[i], b = Outline[i + 1];
                Vector3 way = turn * V(side * (b.y - a.y), a.x - b.x, 0f).normalized;
                Flat(s, Varnish.Times(0.62f), way, At(side * a.x * 0.97f, a.y, -deep), At(side * a.x * 0.97f, a.y, deep), At(side * b.x * 0.97f, b.y, deep), At(side * b.x * 0.97f, b.y, -deep));
            }
            Vector2[] hole = { H(0.075f, 0.6f), H(0.083f, 0.615f), H(0.097f, 0.57f), H(0.115f, 0.49f), H(0.133f, 0.445f), H(0.14f, 0.425f) };
            for (int i = 0; i < hole.Length - 1; i++) Lean.Stroke(s, Hollow, At(side * hole[i].x, hole[i].y, 0.113f - 0.12f * hole[i].x), At(side * hole[i + 1].x, hole[i + 1].y, 0.113f - 0.12f * hole[i + 1].x), turn * Vector3.forward, 0.0095f * size);
            foreach (Vector2 dot in new[] { hole[0], hole[5] }) Lean.Head(s, Hollow, At(side * dot.x, dot.y, 0.112f - 0.12f * dot.x), turn * Vector3.forward, 0.014f * size, 0.001f, 6);
            // Pegs.
            foreach (float y in new[] { 1.67f, 1.74f }) s.Lathe(Ebony, At(side * 0.015f, y - (side > 0f ? 0.03f : 0f), 0.045f), turn * V(side, 0f, 0f), 5, H(0.007f * size, 0f), H(0.009f * size, 0.075f * size), H(0.021f * size, 0.09f * size), H(0.018f * size, 0.13f * size), H(0f, 0.135f * size));
        }
        // The crack goes with the grain, from the hole to the edge.
        for (int i = 0; i < 4; i++) Lean.Stroke(s, Hollow, At(0.135f + 0.006f * i, 0.42f - 0.075f * i, 0.099f - 0.004f * i), At(0.141f + 0.006f * i, 0.345f - 0.075f * i, 0.095f - 0.006f * i), turn * Vector3.forward, 0.0035f * size);
        Vector3 aside = turn * Vector3.right;
        Skeleton.Wedge(s, Oak, At(0f, 0.5f, 0.1f), H(0.085f, 0.012f) * size, At(0f, 0.5f, 0.185f), H(0.055f, 0.006f) * size, aside);
        Skeleton.Wedge(s, Ebony, At(0f, 0.04f, 0.115f), H(0.028f, 0.01f) * size, At(0f, 0.3f, 0.15f), H(0.05f, 0.01f) * size, aside);
        Skeleton.Wedge(s, Ebony, At(0f, 0.72f, 0.145f), H(0.045f, 0.014f) * size, At(0f, 1.6f, 0.085f), H(0.03f, 0.012f) * size, aside);
        Lean.Cord(s, Varnish, new[] { At(0f, 0.97f, 0.03f), At(0f, 1.04f, 0.055f), At(0f, 1.6f, 0.05f) }, t => Mathf.Lerp(0.05f, 0.03f, t) * size, 6);
        // The box of the pegs, and a scroll that turns in on itself.
        Skeleton.Wedge(s, Varnish, At(0f, 1.6f, 0.05f), H(0.028f, 0.035f) * size, At(0f, 1.8f, 0.01f), H(0.02f, 0.028f) * size, aside);
        Lean.Cord(s, Varnish, Enumerable.Range(0, 13).Select(i => (a: -0.4f + i * 0.72f, far: 0.056f * Mathf.Pow(0.83f, i))).Select(p => At(0f, 1.84f + p.far * Mathf.Sin(p.a), 0.02f + p.far * Mathf.Cos(p.a))).ToArray(), t => Mathf.Lerp(0.03f, 0.014f, t) * size, 6);
        Worn(s, from, what);
        // Two strings are still there. The others came loose and curl.
        foreach (float x in new[] { -0.012f, 0.026f }) Lean.Cord(s, Hair, 0.0028f * size, 3, At(x * 1.3f, 0.3f, 0.165f), At(x * 1.5f, 0.5f, 0.192f), At(x * 0.8f, 1.6f, 0.104f));
        foreach (float x in new[] { -0.036f, 0.008f }) Lean.Cord(s, Hair, Enumerable.Range(0, 12).Select(i => At(x + 0.05f * Mathf.Sin(i * 0.95f + x * 90f) * i / 11f, 1.6f - 0.045f * i, 0.105f + 0.085f * Mathf.Sin(i / 11f * 2.6f))).ToArray(), _ => 0.0026f * size, 3);
    }

    // Along x, the hand holds it near its origin. Half of the hair hangs loose.
    static Sculpt BowOf(float length)
    {
        var s = new Sculpt();
        Lean.Cord(s, Oak, new[] { V(0.05f, 0f, 0f), V(-length * 0.25f, 0.008f, 0f), V(-length * 0.6f, 0.009f, 0f), V(-length, -0.002f, 0f), V(-length - 0.018f, -0.03f, 0f) }, t => Mathf.Lerp(0.0062f, 0.004f, t), 6);
        s.Lathe(Brass, V(0.05f, 0f, 0f), Vector3.right, 6, H(0.0065f, 0f), H(0.007f, 0.012f), H(0f, 0.015f));
        s.Beam(Hair, V(0f, -0.026f, 0f), V(-length - 0.01f, -0.026f, 0f), 0.0012f, 0.005f);
        for (int i = 0; i < 6; i++)
        {
            float to = length * (0.35f + 0.09f * i), falls = 0.1f + 0.035f * i;
            Lean.Cord(s, Hair, new[] { V(-0.01f, -0.026f, 0f), V(-to * 0.4f, -0.03f - falls * 0.45f, 0.006f * i), V(-to * 0.62f, -0.03f - falls, 0.009f * i) }, _ => 0.0007f, 3);
        }
        s.Box(Ebony, V(0.01f, -0.014f, 0f), V(0.026f, 0.014f, 0.007f), 0.004f, null, 1);
        return s;
    }

    // The arm that bows: from the elbow along its own z. The bow lies along x of the musician.
    static void BowArm(Model model, Pose p, float length, Vector3 fingers, Vector3 palm)
    {
        Vector3 way = p.Wrists[1] - p.Elbows[1];
        Quaternion along = Quaternion.LookRotation(way), back = Quaternion.Inverse(along);
        var s = new Sculpt();
        Skeleton.Pair(s, Vector3.zero, V(0f, 0f, way.magnitude), 0.0085f, 0.008f, Vector3.up);
        Quaternion hand = Quaternion.LookRotation(palm, fingers);
        Skeleton.Hand(s, V(0f, 0f, way.magnitude + 0.008f), back * hand, 34f, -1f);
        Skeleton.Old(s, 0, 820 + p.What);
        Skeleton.Wired(s, V(0f, 0f, way.magnitude), Vector3.forward, 0.017f);
        Transform arm = model.Part(Forearm, null, p.Elbows[1], s, along);
        // In the hollow of his fingers.
        model.Part(Bow, arm, back * (way + hand * V(0f, 0.105f, 0.026f)), BowOf(length), back);
    }

    // His head hangs to the side, towards the harp.
    static GameObject CellistModel()
    {
        var model = new Model(Cellist);
        var p = new Pose
        {
            Elbows = new[] { V(-0.37f, 0.86f, 0.08f), V(0.42f, 0.85f, 0.1f) }, Wrists = new[] { V(-0.27f, 1.02f, 0.27f), V(0.27f, 0.72f, 0.31f) },
            Knees = new[] { V(-0.27f, 0.53f, 0.35f), V(0.27f, 0.53f, 0.35f) }, Ankles = new[] { V(-0.29f, 0.1f, 0.33f), V(0.29f, 0.1f, 0.33f) }, What = 1,
        };
        Sculpt s = Body(p, 1);
        Fiddle(s, V(0.04f, 0.17f, 0.45f), Quaternion.Euler(-17f, 0f, 11f), 0.66f, 830);
        s.Lathe(Ironwork.Iron, V(0.045f, 0f, 0.5f), V(-0.02f, 1f, -0.2f), 5, H(0f, 0f), H(0.006f, 0.02f), H(0.006f, 0.2f));
        int from = s.Count;
        Skeleton.Hand(s, p.Wrists[0], Quaternion.LookRotation(V(0.7f, 0f, -0.7f), V(0.35f, 0.9f, 0.1f)), 30f, 1f);
        Skeleton.Old(s, from, 831);
        model.Part("Body", null, Vector3.zero, s);
        BowArm(model, p, 0.66f, V(-0.55f, -0.75f, 0.35f), V(-0.4f, -0.1f, -0.9f));
        model.Part(Head, null, p.Neck, HeadOf(9f, 841), Quaternion.Euler(12f, 34f, -14f));
        return model.Save();
    }

    // He looks up from his violin, straight at the door.
    static GameObject ViolinistModel()
    {
        var model = new Model(Violinist);
        var p = new Pose { Elbows = new[] { V(-0.3f, 0.85f, 0.15f), V(0.39f, 0.87f, 0.1f) }, Wrists = new[] { V(-0.36f, 1.02f, 0.33f), V(0.2f, 1.03f, 0.3f) }, What = 2 };
        Sculpt s = Body(p, 1);
        Vector3 way = V(-0.66f, -0.06f, 0.72f).normalized;
        Fiddle(s, p.Neck + V(-0.06f, 0.0f, 0.06f), Quaternion.LookRotation(V(0.2f, 1f, 0.1f), way), 0.34f, 850);
        int from = s.Count;
        Skeleton.Hand(s, p.Wrists[0], Quaternion.LookRotation(V(0.75f, 0.1f, 0.6f), V(-0.1f, 1f, 0.2f)), 32f, -1f);
        Skeleton.Old(s, from, 851);
        model.Part("Body", null, Vector3.zero, s);
        BowArm(model, p, 0.6f, V(-0.8f, 0.05f, 0.3f), V(-0.1f, -1f, 0f));
        model.Part(Head, null, p.Neck, HeadOf(4f, 861), Quaternion.Euler(-3f, 0f, 0f));
        return model.Save();
    }

    // The horn has gone too far into his mouth.
    static GameObject HornistModel()
    {
        var model = new Model(Hornist);
        var p = new Pose { Elbows = new[] { V(-0.35f, 0.86f, 0.14f), V(0.36f, 0.84f, 0.1f) }, Wrists = new[] { V(-0.13f, 1.0f, 0.29f), V(0.25f, 0.95f, 0.27f) }, What = 4 };
        Sculpt s = Body(p, 2);
        int from = s.Count;
        Vector3 mouth = p.Neck + V(0f, 0.045f, 0.055f), middle = V(0.06f, 0.99f, 0.33f);
        Vector3 On(float a) => middle + V(0.125f * Mathf.Cos(a), 0.125f * Mathf.Sin(a), 0.0065f * a);
        Vector3[] coil = Enumerable.Range(0, 28).Select(i => On(2.2f - i * 0.4f)).ToArray();
        Vector3 bell = V(0.75f, -0.3f, -0.45f);
        Lean.Cord(s, Brass, coil.Prepend(mouth + V(0f, 0f, 0.07f)).Prepend(mouth).ToArray(), t => Mathf.Lerp(0.007f, 0.018f, t), 7);
        s.Lathe(Brass, coil[27], bell, 16, H(0.018f, 0f), H(0.026f, 0.09f), H(0.042f, 0.155f), H(0.078f, 0.205f), H(0.138f, 0.235f), H(0.143f, 0.232f));
        s.Lathe(Brass.Times(0.35f), coil[27], bell, 16, H(0.143f, 0.232f), H(0.07f, 0.19f), H(0.032f, 0.12f), H(0f, 0.08f));
        foreach (float a in new[] { 0.4f, -2.2f, -5f }) Lean.Cord(s, Brass, 0.004f, 4, On(a), On(a - 2f * Mathf.PI));
        Worn(s, from, 870);
        from = s.Count;
        Skeleton.Hand(s, p.Wrists[0], Quaternion.LookRotation(V(0.6f, 0f, 0.8f), V(0.7f, 0.5f, 0.35f)), 36f, 1f);
        Skeleton.Hand(s, p.Wrists[1], Quaternion.LookRotation(V(-0.5f, 0.1f, 0.8f), V(-0.55f, 0.45f, 0.5f)), 36f, -1f);
        Skeleton.Old(s, from, 871);
        model.Part("Body", null, Vector3.zero, s);
        // As the other one, but as its knee sees it: +z goes down along the bone.
        Quaternion along = Quaternion.LookRotation(p.Ankles[0] - p.Knees[0], Vector3.back), back = Quaternion.Inverse(along);
        s = new Sculpt();
        Lower(s, p.Knees[0], p.Ankles[0], 872);
        Skeleton.Old(s, 0, 873);
        s.Move(0, back * -p.Knees[0], back, 1f);
        model.Part(Shin, null, p.Knees[0], s, along);
        model.Part(Head, null, p.Neck, HeadOf(24f, 881), Quaternion.Euler(-6f, -22f, 7f));
        return model.Save();
    }

    // ---- What nobody plays

    // The strings are in the plane of x and y; its stool stands at -x, and nobody sits there. Only the hands are still playing.
    static GameObject HarpModel()
    {
        var model = new Model(Harp);
        var s = new Sculpt();
        Paint gilt = Paint.Of("#70501f", 0.45f, 0.6f).With(Pattern.Metal, "#24140a", 1.6f), dark = Oak.Times(0.7f);
        // The foot, on claws.
        s.Box(dark, V(0.1f, 0.085f, 0f), V(0.33f, 0.035f, 0.16f), 0.012f, null, 1);
        s.Box(gilt, V(0.1f, 0.135f, 0f), V(0.3f, 0.02f, 0.135f), 0.008f, null, 1);
        foreach (float x in new[] { -0.18f, 0.38f })
            foreach (float z in Sides)
                for (int i = 0; i < 3; i++) Lean.Cord(s, gilt, BallroomThings.Bent(new[] { V(x, 0.075f, z * 0.12f), V(x + (i - 1) * 0.022f, 0.055f, z * 0.165f), V(x + (i - 1) * 0.03f, 0.012f, z * 0.188f), V(x + (i - 1) * 0.031f, 0f, z * 0.2f) }), t => Mathf.Lerp(0.019f, 0.005f, t), 8);
        // The sound box is round at the back and has holes there.
        Vector3 low = V(-0.05f, 0.14f, 0f), high = V(-0.4f, 1.34f, 0f), along = (high - low).normalized, back = V(-along.y, along.x, 0f);
        Vector3 Shell(float t, float a) => Vector3.Lerp(low, high, t) + (back * Mathf.Sin(a) * 0.95f + Vector3.forward * Mathf.Cos(a)) * Mathf.Lerp(0.135f, 0.05f, t);
        s.Sheet(dark, (r, c) => (Shell(r, c * Mathf.PI), back * Mathf.Sin(c * Mathf.PI) + Vector3.forward * Mathf.Cos(c * Mathf.PI)), 9, 21);
        Flat(s, Varnish, -back, Shell(0f, 0f), Shell(1f, 0f), Shell(1f, Mathf.PI), Shell(0f, Mathf.PI));
        Flat(s, dark, along, Enumerable.Range(0, 21).Select(i => Shell(1f, i * Mathf.PI / 20f)).ToArray());
        foreach (float a in new[] { 0f, Mathf.PI }) Lean.Cord(s, gilt, 0.009f, 8, Shell(0f, a), Shell(1f, a));
        for (int i = 0; i < 4; i++) Lean.Head(s, Hollow, Shell(0.2f + i * 0.18f, Mathf.PI / 2f) + back * 0.002f, back, 0.038f - 0.005f * i, 0.001f, 18);
        Lean.Stroke(s, gilt, low - back * 0.003f, high - back * 0.003f, -back, 0.012f);
        // A pillar with grooves, rings and a crown.
        const float x0 = 0.34f;
        s.Sheet(gilt, (r, c) =>
        {
            float a = -c * 2f * Mathf.PI, groove = Mathf.Abs(Mathf.Sin(a * 4f));
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            return (V(x0, Mathf.Lerp(0.27f, 1.5f, r), 0f) + way * (0.026f + 0.007f * groove) * (1f - 0.12f * r), way);
        }, 5, 65);
        s.Lathe(gilt, V(x0, 0.15f, 0f), Vector3.up, 28, H(0.07f, 0f), H(0.072f, 0.02f), H(0.05f, 0.035f), H(0.058f, 0.06f), H(0.042f, 0.075f), H(0.046f, 0.12f), H(0.032f, 0.125f));
        s.Lathe(gilt, V(x0, 1.49f, 0f), Vector3.up, 28, H(0.032f, 0f), H(0.048f, 0.01f), H(0.036f, 0.025f), H(0.045f, 0.09f), H(0.066f, 0.15f), H(0.07f, 0.17f), H(0.05f, 0.18f), H(0.03f, 0.24f), H(0f, 0.255f));
        for (int i = 0; i < 9; i++)
        {
            // One leaf of the crown broke off.
            if (i == 2) continue;
            Vector3 way = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.right, at = V(x0, 1.5f, 0f);
            Lean.Cord(s, gilt, BallroomThings.Bent(new[] { at + way * 0.036f, at + way * 0.055f + Vector3.up * 0.08f, at + way * 0.083f + Vector3.up * 0.15f, at + way * 0.1f + Vector3.up * 0.135f }), t => 0.004f + 0.012f * Mathf.Sin(Mathf.Clamp01(t * 1.1f) * Mathf.PI), 7);
        }
        // The neck bows from the box to the pillar and rolls up at its end.
        Vector3 top = V(x0, 1.66f, 0f);
        Vector3 Neck(float t) => Vector3.Lerp(high, top, t) + Vector3.up * (0.13f * Mathf.Sin(t * 2f * Mathf.PI - 2.6f) + 0.067f) * Mathf.Sin(t * Mathf.PI);
        Vector3[] roll = Enumerable.Range(0, 17).Select(i => (a: 1.9f + i * 0.31f, far: 0.07f * Mathf.Pow(0.84f, i / 2f))).Select(p => high + V(-0.035f + p.far * Mathf.Cos(p.a), 0.015f + p.far * Mathf.Sin(p.a), 0f)).Reverse().ToArray();
        Lean.Cord(s, gilt, roll.Concat(Enumerable.Range(0, 25).Select(i => Neck(i / 24f))).ToArray(), t => Mathf.Lerp(0.014f, 0.036f, Mathf.Clamp01(t * 2.5f)), 14);
        Worn(s, 0, 880);
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.03f, 0.018f, 0.01f), 0.8f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.09f, 882) - 0.56f) / 0.12f)));
        const int strings = 23;
        for (int i = 0; i < strings; i++)
        {
            float t = (i + 1f) / (strings + 1f);
            Vector3 foot = Vector3.Lerp(low, high, 1f - t) - back * 0.004f, head = Neck(t) + V(0f, -0.02f, 0.03f);
            s.Lathe(Ebony, Neck(t) + V(0f, 0f, 0.02f), Vector3.forward, 5, H(0.0055f, 0f), H(0.0055f, 0.03f), H(0f, 0.032f));
            // What broke curls up from below.
            if (i is 4 or 9 or 10 or 17) Lean.Cord(s, Hair, Enumerable.Range(0, 9).Select(k => foot + V(0.03f * Mathf.Sin(k * 1.1f), 0.028f * k, 0.03f * Mathf.Sin(k * 0.9f))).ToArray(), _ => 0.0011f, 3);
            else Lean.Cord(s, i % 7 == 0 ? Velvet : Hair, 0.0012f, 3, foot, head);
        }
        // Wire from the wrists up to the neck, as with a puppet.
        foreach (float side in Sides)
        {
            Vector3 wrist = V(side > 0f ? -0.16f : -0.06f, side > 0f ? 1.04f : 0.84f, side * 0.1f);
            Quaternion hand = Quaternion.LookRotation(V(0.25f, -0.35f, -side), V(0.95f, 0.15f, -side * 0.35f));
            int from = s.Count;
            Skeleton.Hand(s, wrist, hand, 27f, side);
            Skeleton.Pair(s, wrist - hand * Vector3.up * 0.075f, wrist, 0.0075f, 0.007f, hand * Vector3.right);
            Skeleton.Old(s, from, 884);
            Skeleton.Wired(s, wrist, hand * Vector3.up, 0.016f);
            Lean.Cord(s, Skeleton.Wire, 0.0012f, 3, wrist, Neck(side > 0f ? 0.3f : 0.42f));
        }
        Vector3 stool = V(-0.85f, 0f, 0f);
        int seat = s.Count;
        // The cushion keeps the shape of who sat there.
        s.Lathe(Velvet, stool + Vector3.up * 0.41f, Vector3.up, 32, H(0.165f, 0f), H(0.182f, 0.02f), H(0.18f, 0.045f), H(0.15f, 0.066f), H(0.09f, 0.052f), H(0f, 0.046f));
        s.Lathe(Oak, stool + Vector3.up * 0.37f, Vector3.up, 32, H(0f, 0f), H(0.155f, 0f), H(0.168f, 0.02f), H(0.165f, 0.042f));
        s.Lathe(Oak, stool + Vector3.up * 0.14f, Vector3.up, 20, H(0.02f, 0f), H(0.042f, 0.02f), H(0.024f, 0.06f), H(0.034f, 0.13f), H(0.024f, 0.2f), H(0.05f, 0.23f));
        for (int i = 0; i < 3; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, 15f + i * 120f, 0f);
            Lean.Cord(s, Oak, BallroomThings.Bent(new[] { V(0f, 0.2f, 0.02f), V(0f, 0.17f, 0.1f), V(0f, 0.07f, 0.17f), V(0f, 0.012f, 0.215f) }.Select(p => stool + turn * p).ToArray()), t => Mathf.Lerp(0.022f, 0.012f, t), 10);
        }
        Worn(s, seat, 886);
        model.Part("Harp", null, Vector3.zero, s);
        return model.Save();
    }

    // Of what they lost, places in the open case: how high its velvet is.
    public const float CaseHigh = 0.07f;

    // Half as wide as the case is, from its foot (0) to its head (1).
    static readonly Vector2[] CaseEdge = { H(0.12f, 0f), H(0.19f, 0.012f), H(0.24f, 0.05f), H(0.273f, 0.11f), H(0.283f, 0.18f), H(0.272f, 0.25f), H(0.236f, 0.32f), H(0.206f, 0.38f), H(0.2f, 0.43f), H(0.212f, 0.49f), H(0.215f, 0.54f), H(0.195f, 0.6f), H(0.15f, 0.655f), H(0.11f, 0.7f), H(0.09f, 0.77f), H(0.084f, 0.86f), H(0.088f, 0.93f), H(0.075f, 0.975f), H(0.045f, 1f) };

    // Open on the floor, 1.44 long, 0.56 deep and 0.2 high; the lid leans back at +z.
    static GameObject CaseModel()
    {
        var model = new Model(Case);
        var s = new Sculpt();
        Vector3[] rim = CaseEdge.Select(p => V(p.y * 1.44f - 0.72f, 0f, -p.x)).Concat(CaseEdge.Reverse().Select(p => V(p.y * 1.44f - 0.72f, 0f, p.x))).ToArray();
        int count = rim.Length;
        void Shell(Vector3 at, Quaternion turn, float high, int what)
        {
            int from = s.Count;
            // Outward: the rim runs from the foot to the head at -z and back at +z.
            Vector3 Way(int i) => Vector3.Cross(rim[(i + 1) % count] - rim[(i + count - 1) % count], Vector3.down).normalized;
            void Band((float less, float y)[] rows, Paint paint, bool isInside)
            {
                int first = s.Count;
                for (int i = 0; i <= count; i++)
                    for (int row = 0; row < rows.Length; row++)
                    {
                        Vector3 way = Way(i % count), normal = isInside ? -way : row < 2 ? (way + Vector3.down * (1.2f - row)).normalized : way;
                        s.Add(at + turn * (rim[i % count] - way * rows[row].less + Vector3.up * rows[row].y), turn * normal, paint);
                    }
                for (int i = 0; i < count; i++)
                    for (int row = 0; row < rows.Length - 1; row++)
                    {
                        int a = first + i * rows.Length + row, b = a + rows.Length;
                        if (isInside) { s.Triangle(a, a + 1, b + 1); s.Triangle(a, b + 1, b); }
                        else { s.Triangle(a, a + 1, b + 1); s.Triangle(a, b + 1, b); }
                    }
            }
            // Outside with a round edge, inside padded velvet with the hollow of what lay in it.
            Band(new[] { (0.045f, 0f), (0.012f, 0.012f), (0f, 0.045f), (0f, high) }, Leather, false);
            Band(new[] { (0.012f, high), (0.022f, high * 0.7f), (0.045f, CaseHigh - 0.012f) }, Velvet.Times(0.7f), true);
            int last = CaseEdge.Length - 1;
            s.Sheet(Leather, (r, c) =>
            {
                Vector2 p = CaseEdge[Mathf.RoundToInt(r * last)];
                return (at + turn * V(p.y * 1.36f - 0.68f, 0f, (p.x - 0.04f) * (1f - c * 2f)), turn * Vector3.down);
            }, last + 1, 6);
            s.Sheet(Velvet, (r, c) =>
            {
                Vector2 p = CaseEdge[Mathf.RoundToInt(r * last)];
                float x = c * 2f - 1f, y = CaseHigh - 0.012f - 0.012f * Mathf.Cos(x * Mathf.PI / 2f) + 0.004f * Mathf.Sin(p.y * 40f + x * 5f);
                return (at + turn * V(p.y * 1.4f - 0.7f, y, (p.x - 0.035f) * x), turn * V(-0.16f * Mathf.Cos(p.y * 40f + x * 5f), 1f, -x * 0.12f).normalized);
            }, last + 1, 7);
            Vector3 Edge(int i) => at + turn * (rim[i % count] - Way(i % count) * 0.006f + Vector3.up * high);
            Lean.Cord(s, Leather.Times(1.5f), Enumerable.Range(0, count + 1).Select(Edge).ToArray(), _ => 0.0085f, 5);
            Worn(s, from, what);
            // The leather is off at the edges, and something dark dried up in the velvet.
            s.Shade(from, (p, way, color) =>
            {
                Vector3 own = Quaternion.Inverse(turn) * (p - at);
                float stain = Mathf.SmoothStep(0f, 1f, (0.2f - H(own.x + 0.25f, own.z * 1.3f).magnitude + 0.14f * (Field(own, 0.1f, what) - 0.5f)) / 0.05f);
                bool isInside = color.r > color.g * 2.2f;
                return Color.Lerp(color, isInside ? new Color(0.012f, 0.004f, 0.003f) : new Color(0.075f, 0.05f, 0.03f), isInside ? 0.85f * stain : 0.6f * Mathf.SmoothStep(0f, 1f, (Field(own, 0.06f, what + 2) - 0.62f) / 0.08f));
            });
        }
        Quaternion lid = Quaternion.Euler(-108f, 0f, 0f);
        Vector3 hinge = V(0f, 0.36f, 0.42f);
        Shell(Vector3.zero, Quaternion.identity, 0.17f, 890);
        Shell(hinge, lid, 0.09f, 894);
        // Hinges behind, latches in front of which one hangs open, and a handle.
        foreach (float x in new[] { -0.45f, -0.2f }) s.Lathe(Brass, V(x, 0.165f, 0.275f), Vector3.right, 7, H(0f, 0f), H(0.009f, 0f), H(0.009f, 0.06f), H(0f, 0.06f));
        foreach ((float x, float z) in new[] { (-0.5f, -0.288f), (-0.12f, -0.212f), (0.45f, -0.09f) })
        {
            s.Box(Brass, V(x, 0.135f, z), V(0.02f, 0.024f, 0.004f), 0.002f, null, 1);
            s.Box(Brass, V(x, 0.112f, z - 0.007f), V(0.011f, 0.02f, 0.003f), 0.002f, Quaternion.Euler(x > 0f ? 40f : 8f, 0f, 0f), 1);
        }
        Lean.Cord(s, Leather, new[] { V(-0.42f, 0.1f, -0.285f), V(-0.4f, 0.08f, -0.315f), V(-0.32f, 0.07f, -0.322f), V(-0.24f, 0.08f, -0.3f), V(-0.22f, 0.1f, -0.265f) }, t => 0.007f + 0.004f * Mathf.Sin(t * Mathf.PI), 6);
        // Somebody wanted to get out: nails went through the velvet of the lid.
        for (int i = 0; i < 4; i++)
            foreach (float x in new[] { -0.32f, -0.12f }) Lean.Stroke(s, Leather.Times(2.2f), hinge + lid * V(x + i * 0.019f, CaseHigh - 0.004f, 0.09f - 0.012f * (i % 2)), hinge + lid * V(x + 0.02f + i * 0.017f, CaseHigh - 0.004f, -0.07f + 0.01f * (i % 3)), lid * Vector3.up, 0.0028f);
        model.Part("Case", null, Vector3.zero, s);
        return model.Save();
    }
}
