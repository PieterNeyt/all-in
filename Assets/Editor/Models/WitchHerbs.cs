using System.Linq;
using UnityEngine;
using static Stonework;
using static Joinery;
using static DrugParts;
using static WitchParts;

// Three lines full of what is drying, a bench where it is cut, and in the middle something that had more ribs than anybody has. Origin on the floor in the middle of the back, the front looks along +z.
public static class WitchHerbs
{
    public const string Name = "Witch herbs";
    // Where the sack drips.
    public const float SackX = -1.9f, SackZ = 0.6f;
    const float Reach = 2.28f, BenchHalf = 1.25f, BenchHigh = 0.86f;
    // From the wall, how high at the ends, how far it hangs through, and how long a thing on it may be. Nobody walks into the first one.
    static readonly (float away, float high, float sag, float most)[] Lines = { (0.92f, 2.95f, 0.16f, 0.66f), (0.55f, 2.86f, 0.14f, 0.95f), (0.2f, 2.8f, 0.1f, 1.25f) };

    static readonly Paint[] Leaves = { Paint.Of("#3a3b22", 0.05f), Paint.Of("#4a4026", 0.05f), Paint.Of("#2c3323", 0.06f), Paint.Of("#4b3323", 0.04f), Paint.Of("#3d2430", 0.05f) };

    public static RoomPlan.Piece Bench(Vector3 at, float turn) => Piece(Name, at, turn, new[] { Solid("Herb bench", -BenchHalf - 0.03f, BenchHalf + 0.03f, 0f, BenchHigh + 0.1f, 0f, 0.57f) });

    static Vector3 On(int line, float x) => V(x, Lines[line].high - Lines[line].sag * (1f - x * x / (Reach * Reach)), Lines[line].away);

    static void Leaf(Sculpt s, Paint paint, Vector3 foot, Vector3 way, float size, float turn)
    {
        way = way.normalized;
        Vector3 aside = Quaternion.AngleAxis(turn, way) * Vector3.Cross(way, V(0.31f, 0.2f, 0.93f)).normalized * (size * 0.26f), normal = Vector3.Cross(aside, way).normalized, middle = foot + way * size * 0.45f;
        int first = s.Add(foot, normal, paint);
        s.Add(middle + aside, normal, paint);
        s.Add(foot + way * size - Vector3.up * size * 0.2f, normal, paint.Times(0.7f));
        s.Add(middle - aside, normal, paint);
        s.BothSides(first, first + 1, first + 2);
        s.BothSides(first, first + 2, first + 3);
    }

    // Tied at the stems, heads down.
    static void Bundle(Sculpt s, Vector3 top, float along, float wide, int seed)
    {
        float C(int what) => Own(V(seed, what, 0f), 351);
        Paint leaf = Leaves[seed % Leaves.Length];
        Lean.Cord(s, Twine, 0.0035f, 3, top + V(0f, 0.01f, 0f), top - V(0f, 0.07f, 0f));
        s.Lathe(Twine, top - V(0f, 0.12f, 0f), Vector3.up, 7, H(0.02f, 0f), H(0.024f, 0.015f), H(0.02f, 0.03f));
        Vector3 tied = top - V(0f, 0.06f, 0f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f + seed, spread = wide * Mathf.Sqrt((i + 0.5f) / 9f), length = along * Mathf.Lerp(0.72f, 1f, C(i));
            Vector3 aside = V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * spread, knee = tied + aside * 0.22f - V(0f, length * 0.32f, 0f), end = tied + aside - V(0f, length, 0f);
            Lean.Cord(s, Bark.Times(1.2f), new[] { tied + aside * 0.08f, knee, end }, t => Mathf.Lerp(0.0038f, 0.0015f, t), 3);
            if (seed % 4 == 1)
            {
                // Heads full of seeds.
                Egg(s, leaf.Times(1.2f), end - V(0f, 0.012f, 0f), V(0.017f, 0.024f, 0.017f), null, 4, 6);
                continue;
            }
            for (int k = 0; k < 5; k++)
            {
                float turn = a + k * 2.1f;
                Leaf(s, leaf.Times(0.65f + 0.7f * C(20 + i * 5 + k)), Vector3.Lerp(knee, end, k / 4f), V(Mathf.Cos(turn), -1.1f, Mathf.Sin(turn)), Mathf.Lerp(0.055f, 0.1f, C(70 + i * 5 + k)), turn * 40f);
            }
        }
    }

    // Small ones below each other.
    static void Bones(Sculpt s, Vector3 top, float along, int seed)
    {
        float C(int what) => Own(V(seed, what, 0f), 352);
        int count = Mathf.Max(2, Mathf.RoundToInt(along / 0.13f));
        Lean.Cord(s, Twine, 0.003f, 3, top + V(0f, 0.01f, 0f), top - V(0f, along, 0f));
        for (int i = 0; i < count; i++)
        {
            Vector3 at = top - V(0f, along * (i + 1f) / count, 0f), way = Quaternion.Euler(0f, 360f * C(i), 30f * (C(i + 20) - 0.5f)) * Vector3.right * Mathf.Lerp(0.05f, 0.11f, C(i + 40));
            Bit(s, OldBone.Times(0.7f + 0.5f * C(i + 60)), at - way, at + way, 0.0085f, 4);
        }
    }

    // One long bone with what is still on it.
    static void Shank(Sculpt s, Vector3 top, float along, int seed)
    {
        Lean.Cord(s, Twine, 0.004f, 3, top + V(0f, 0.01f, 0f), top - V(0f, 0.1f, 0f));
        Vector3 from = top - V(0f, 0.08f, 0f), to = top - V(0.03f, along, 0.02f);
        Vector3 At(float t, float x = 0f, float y = 0f, float z = 0f) => Vector3.Lerp(from, to, t) + V(x, y, z);
        Bit(s, OldBone, from, to, 0.02f, 7);
        float[] thick = { 0.018f, 0.044f, 0.052f, 0.016f };
        Lean.Cord(s, Raw.Times(0.55f + 0.3f * Own(V(seed, 0f, 0f), 353)), new[] { At(0.3f), At(0.5f, 0.012f), At(0.7f, 0.01f, 0f, 0.012f), At(0.88f) }, t => thick[Mathf.RoundToInt(t * 3f)], 8);
        for (int i = 0; i < 3; i++) Lean.Cord(s, Raw.Times(0.4f), new[] { At(0.75f, 0.02f * (i - 1), 0f, 0.02f), At(0.95f, 0.034f * (i - 1), -0.03f * i, 0.03f) }, t => Mathf.Lerp(0.009f, 0.002f, t), 4);
    }

    // Three strands of somebody who had it to the waist.
    static void Plait(Sculpt s, Vector3 top, float along, int seed)
    {
        float Sways(float t) => 0.02f * Mathf.Sin(t * 3f + seed);
        for (int strand = 0; strand < 3; strand++)
        {
            float shift = strand * 2f * Mathf.PI / 3f;
            Lean.Cord(s, Hair.Times(1.2f + 0.5f * strand), Ironwork.Curve(20, t => top + V(0.014f * Mathf.Sin(t * 32f + shift) + Sways(t), -along * t, 0.009f * Mathf.Cos(t * 32f + shift))), t => 0.013f * Mathf.Lerp(1f, 0.6f, t), 4);
        }
        foreach (float tie in new[] { 0.02f, 0.94f }) s.Lathe(Clotted, top + V(Sways(tie), -along * tie - 0.012f, 0f), Vector3.up, 7, H(0.02f, 0f), H(0.025f, 0.012f), H(0.02f, 0.024f));
        Vector3 end = top + V(Sways(1f), -along * 0.95f, 0f);
        for (int i = 0; i < 5; i++) Lean.Cord(s, Hair, new[] { end, end + V(0.02f * (i - 2), -0.12f - 0.01f * (i % 2), 0.01f * (i % 3 - 1)) }, t => Mathf.Lerp(0.006f, 0.001f, t), 3);
    }

    static Sculpt Line(int line)
    {
        var s = new Sculpt();
        float most = Lines[line].most;
        Lean.Cord(s, Twine, Ironwork.Curve(10, t => On(line, Mathf.Lerp(-Reach, Reach, t))), _ => 0.006f, 4);
        int seed = 40 * line;
        for (float x = -Reach + 0.2f; x < Reach - 0.12f; x += R(0.17f, 0.27f))
        {
            seed++;
            // In the middle stays free what hangs behind it, and at the side the sack.
            if (line > 0 && (Mathf.Abs(x) < 0.42f || Mathf.Abs(x - SackX) < 0.27f)) continue;
            Vector3 top = On(line, x);
            float along = most * R(0.6f, 1f);
            int kind = (seed * 5 + line * 3) % 9;
            if (kind < 4) Bundle(s, top, Mathf.Min(along, R(0.38f, 0.6f)), R(0.1f, 0.17f), seed);
            else if (kind < 6) Rootlet(s, Rooted.Times(R(0.6f, 1f)), top, along * 0.8f, R(0.016f, 0.03f), seed);
            else if (kind == 6) Bones(s, top, along, seed);
            else if (kind == 7) Shank(s, top, Mathf.Min(along, 0.55f), seed);
            else Plait(s, top, along * 0.85f, seed);
        }
        return s;
    }

    // It hangs from one hook and reaches from the lines to the bench.
    static Sculpt Ribs()
    {
        var s = new Sculpt();
        const int count = 21;
        Vector3[] path = Enumerable.Range(0, count).Select(i => V(0.012f * Mathf.Sin(i * 0.5f), 2.62f - 0.076f * i, 0.13f + 0.03f * Mathf.Sin(i * 0.3f))).ToArray();
        Spine(s, OldBone, path, Vector3.back, 0.072f);
        for (int i = 2; i < 17; i++)
        {
            float size = 0.13f + 0.15f * Mathf.Sin((i - 1f) / 17f * Mathf.PI);
            Vector3 root = path[i];
            foreach (float side in Sides)
            {
                // Two are broken, and one is gone.
                if (i == 10 && side > 0f) continue;
                float end = i == 7 && side > 0f || i == 12 && side < 0f ? 0.5f : 1f;
                Lean.Cord(s, OldBone.Times(0.75f + 0.35f * Own(V(i, side, 0f), 354)), Ironwork.Curve(6, t => root + V(side * (0.03f + size * Mathf.Sin(t * end * 2.5f)), -0.13f * t * end - 0.02f, size * 0.85f * (1f - Mathf.Cos(t * end * 2.5f)) - 0.01f)), t => Mathf.Lerp(0.0125f, 0.0065f, t), 5);
            }
        }
        Lean.Cord(s, Iron, 0.011f, 6, V(0f, 2.78f, 0.01f), V(0f, 2.8f, 0.1f), V(0f, 2.72f, 0.16f), V(0f, 2.63f, 0.14f), V(0f, 2.62f, 0.09f));
        // What is left between them.
        for (int i = 3; i < 16; i += 2)
        {
            float side = i % 4 == 3 ? 1f : -1f;
            Lean.Cord(s, Raw.Times(0.35f), new[] { path[i] + V(side * 0.12f, -0.05f, 0.03f), path[i] + V(side * 0.13f, -0.12f, 0.04f), path[i] + V(side * 0.12f, -0.2f - 0.03f * (i % 3), 0.05f) }, t => Mathf.Lerp(0.014f, 0.002f, t), 4);
        }
        return s;
    }

    static Sculpt Table()
    {
        var s = new Sculpt();
        for (int i = 0; i < 3; i++) Board(s, Pale.Times(0.7f), -BenchHalf + 0.02f * i, BenchHalf - 0.03f * (i % 2), BenchHigh - 0.055f, BenchHigh - 0.002f * i, 0.03f + i * 0.175f, 0.2f + i * 0.175f);
        foreach (float x in Sides)
        {
            foreach (float z in new[] { 0.09f, 0.48f }) s.Prism(Wood, V(x * 1.13f, 0f, z), H(0.045f, 0.04f), V(x * 1.13f, BenchHigh - 0.055f, z), H(0.05f, 0.045f));
            Board(s, Wood, x * 1.13f - 0.03f, x * 1.13f + 0.03f, 0.2f, 0.27f, 0.1f, 0.47f);
        }
        Board(s, Wood, -1.13f, 1.13f, 0.21f, 0.255f, 0.26f, 0.31f);
        Board(s, Wood, -1.1f, 1.1f, 0.7f, BenchHigh - 0.055f, 0.47f, 0.505f);
        WallFace top = Top(BenchHigh + 0.0015f);
        Filth.Stain(s, Clotted.Times(0.6f), top, 0.3f, 0.3f, 0f, 0.34f, 0.17f);
        Filth.Stain(s, Clotted, top, 0.32f, 0.33f, 0.001f, 0.17f, 0.1f);
        Filth.Drips(s, Front(0.557f), 0.05f, 0.6f, BenchHigh - 0.004f, 0f, 0.05f, 6);
        Filth.Nails(s, top, -0.35f, 0.42f, 0.001f, 0.2f, 0.4f);

        // A block with a cleaver in it, and what it was cutting.
        s.Box(Pale.Times(0.85f), V(0.34f, BenchHigh + 0.022f, 0.3f), V(0.2f, 0.022f, 0.13f), 0.008f, Quaternion.Euler(0f, 7f, 0f), 1);
        int first = s.Count;
        s.Prism(Steel, Vector3.zero, H(0.085f, 0.0008f), V(0f, 0.085f, 0f), H(0.085f, 0.0035f));
        Lean.Cord(s, Wood, 0.014f, 6, V(0.08f, 0.07f, 0f), V(0.21f, 0.078f, 0f));
        s.Move(first, V(0.4f, BenchHigh + 0.034f, 0.29f), Quaternion.Euler(9f, 25f, 6f), 1f);
        for (int i = 0; i < 7; i++) s.Lathe(Rooted.Times(1.1f), V(0.2f + 0.017f * i, BenchHigh + 0.066f, 0.32f - 0.006f * i), V(1f, 0.12f * (i % 3), 0.2f), 7, H(0f, 0f), H(0.024f - 0.001f * i, 0f), H(0.024f - 0.001f * i, 0.006f), H(0f, 0.006f));
        Rootlet(s, Rooted, V(0.52f, BenchHigh + 0.13f, 0.4f), 0.12f, 0.022f, 77);

        // Mortar and pestle, with something grey.
        Vector3 bowl = V(-0.22f, BenchHigh, 0.27f);
        s.Lathe(Iron.Times(1.3f), bowl, Vector3.up, 14, H(0.055f, 0f), H(0.06f, 0.012f), H(0.045f, 0.03f), H(0.075f, 0.08f), H(0.09f, 0.14f), H(0.096f, 0.145f), H(0.08f, 0.145f), H(0.06f, 0.08f));
        s.Lathe(OldBone.Times(0.7f), bowl, Vector3.up, 12, H(0.07f, 0.105f), H(0.03f, 0.118f), H(0f, 0.12f));
        Bit(s, OldBone, bowl + V(-0.01f, 0.1f, 0f), bowl + V(0.1f, 0.3f, 0.03f), 0.014f, 7);

        // Cuttings and small bones, sorted by nobody.
        for (int i = 0; i < 26; i++)
        {
            Vector3 at = V(R(-1.1f, 1.1f), BenchHigh + 0.006f, R(0.08f, 0.5f)), way = Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.right;
            if (i % 3 == 0) Bit(s, OldBone.Times(R(0.6f, 1f)), at - way * 0.03f, at + way * 0.03f, 0.005f, 4);
            else Leaf(s, Leaves[i % Leaves.Length], at, way + Vector3.up * 0.25f, R(0.05f, 0.09f), 0f);
        }
        // Below the bench: a bin of roots.
        Vector3 bin = V(-0.55f, 0f, 0.3f);
        s.Lathe(Wood.Times(0.8f), bin, Vector3.up, 11, H(0.2f, 0f), H(0.24f, 0.36f), H(0.225f, 0.36f), H(0.2f, 0.26f), H(0f, 0.27f));
        for (int i = 0; i < 7; i++) Rootlet(s, Rooted.Times(0.6f + 0.07f * i), bin + V(0.12f * Mathf.Cos(i * 0.9f), 0.46f + 0.02f * (i % 3), 0.12f * Mathf.Sin(i * 0.9f)), 0.26f, 0.024f, 90 + i);
        return s;
    }

    // Tied in linen, and it has been dripping for a while. The basin stands below it.
    static Sculpt Sack()
    {
        var s = new Sculpt();
        Vector3 foot = V(SackX, 1.42f, SackZ);
        Paint cloth = Linen.Times(0.55f), soaked = cloth.Stained("#2a0807", 0.85f), wet = Paint.Of("#1f0304", 0.95f);
        s.Lathe(soaked, foot, Vector3.up, 12, H(0f, 0f), H(0.07f, 0.02f), H(0.125f, 0.1f), H(0.14f, 0.2f));
        s.Lathe(cloth.Stained("#2a0807", 0.45f), foot, Vector3.up, 12, H(0.14f, 0.2f), H(0.12f, 0.33f), H(0.07f, 0.44f), H(0.03f, 0.5f));
        s.Lathe(cloth, foot, Vector3.up, 12, H(0.03f, 0.5f), H(0.055f, 0.56f), H(0.09f, 0.6f), H(0f, 0.57f));
        // Something in it is not round.
        foreach ((float a, float y, float far) in new[] { (0.4f, 0.17f, 0.12f), (1.9f, 0.26f, 0.105f), (3.6f, 0.13f, 0.11f) }) Egg(s, soaked.Times(1.1f), foot + V(Mathf.Cos(a) * far, y, Mathf.Sin(a) * far), V(0.045f, 0.06f, 0.045f), null, 5, 8);
        s.Lathe(Twine, foot + V(0f, 0.485f, 0f), Vector3.up, 8, H(0.034f, 0f), H(0.04f, 0.014f), H(0.034f, 0.028f));
        Lean.Cord(s, Twine, 0.008f, 5, foot + V(0f, 0.5f, 0f), foot + V(0f, 1.5f, 0f));
        for (int i = 0; i < 4; i++) Lean.Cord(s, wet, new[] { foot + V(0.02f * (i - 1.5f), 0.02f, 0.012f * (i % 2)), foot + V(0.02f * (i - 1.5f), -0.05f - 0.04f * (i * 3 % 4), 0.012f * (i % 2)) }, t => Mathf.Lerp(0.004f, 0.0065f, t), 5);
        return s;
    }

    static Sculpt Arms()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            s.Beam(Wood, V(side * (Reach + 0.03f), 2.95f, -0.02f), V(side * (Reach - 0.02f), 2.99f, 1f), 0.035f, 0.045f);
            s.Beam(Wood, V(side * (Reach + 0.03f), 2.5f, 0f), V(side * Reach, 2.94f, 0.55f), 0.028f, 0.03f);
            foreach (var line in Lines) Lean.Cord(s, Twine, 0.008f, 4, V(side * Reach, line.high - 0.03f, line.away), V(side * Reach, 3.05f, line.away));
        }
        // The sack hangs from a beam of its own.
        s.Beam(Wood, V(SackX, 2.92f, -0.02f), V(SackX, 2.94f, SackZ + 0.12f), 0.03f, 0.04f);
        return s;
    }

    public static GameObject Build()
    {
        Seed(73);
        var model = new Model(Name);
        model.Part("Arms", null, Vector3.zero, Arms());
        model.Part("Bench", null, Vector3.zero, Table());
        model.Part("Bones", null, Vector3.zero, Ribs());
        for (int i = 0; i < Lines.Length; i++) model.Part("Drying", null, Vector3.zero, Line(i));
        model.Part("Sack", null, Vector3.zero, Sack());
        WitchJars.LooseJar(model, 6, V(-0.92f, BenchHigh + 0.001f, 0.3f), Quaternion.Euler(0f, 14f, 0f), 0.09f, 0.26f, JarKind.Moved, 611);
        WitchJars.LooseJar(model, 7, V(0.93f, BenchHigh + 0.001f, 0.24f), Quaternion.Euler(0f, -12f, 0f), 0.085f, 0.23f, JarKind.Heart, 612);

        // Beside the mortar what goes in the kettle, with the name below it on the edge of the bench.
        var kept = new Sculpt();
        foreach ((Good good, float x) in new[] { (Good.Nightshade, -0.42f), (Good.Thistle, 0.01f) })
        {
            Vector3 foot = V(x, BenchHigh, 0.41f);
            Ingredients.Crock(kept, foot, 0.062f);
            Ingredients.Label(kept, new WallFace(V(x, BenchHigh - 0.05f, 0.562f), Vector3.left, Vector3.forward), good, 0.38f);
            model.Joint(WitchJars.PlaceOf + good, null, foot + V(0f, Ingredients.CrockFloor, 0f));
        }
        model.Part("Names", null, Vector3.zero, kept);

        var wax = new Sculpt();
        var fire = new Sculpt();
        Vector3[] wicks = { Stub(wax, V(-0.6f, BenchHigh, 0.2f), 0.19f, 0.03f), Stub(wax, V(0.7f, BenchHigh, 0.16f), 0.13f, 0.034f) };
        foreach ((float x, float z, float high) in new[] { (-0.67f, 0.26f, 0.09f), (-0.53f, 0.27f, 0.12f), (0.77f, 0.2f, 0.07f), (0.63f, 0.22f, 0.1f), (1.12f, 0.42f, 0.08f), (-1.13f, 0.44f, 0.11f) }) Stick(wax, fire, V(x, BenchHigh, z), high, 0.02f);
        model.Part("Wax", null, Vector3.zero, wax);
        Flames(model, fire);
        Lick(model, wicks);
        Filth.Over(model, (at, way, color) => color.r > 0.9f ? color : Filth.Sooty(at, Filth.Dull(color, 0.95f, 0.55f + 0.75f * Field(at, 0.3f, 355)), wicks));
        return model.Save();
    }
}
