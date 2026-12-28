using System;
using UnityEngine;
using static Stonework;
using static DrugParts;
using static WitchParts;

// Where the kettle stands: a hood that catches the smoke, tools behind it, wood and a block beside it. The kettle and its fire are not in it. Origin on the floor in the middle of the back, the front looks along +z.
public static class WitchHearth
{
    public const string Name = "Witch hearth";
    const float HoodLow = 2.62f, HoodHigh = 4.5f, HoodHalf = 1.15f, HoodDeep = 2.05f, RailHigh = 2.02f, WoodX = 1.95f, BlockX = -1.85f, BlockZ = 0.5f;

    // Nothing within 1.2 m of the kettle, which stands 1.45 m from the wall.
    public static RoomPlan.Piece Hood(Vector3 at, float turn) => Piece(Name, at, turn, new[] { Solid("Fire wood", WoodX - 0.45f, WoodX + 0.45f, 0f, 0.85f, 0f, 0.52f), Solid("Chopping block", BlockX - 0.25f, BlockX + 0.25f, 0f, 0.52f, BlockZ - 0.25f, BlockZ + 0.25f), Solid("Bellows", BlockX - 0.56f, BlockX - 0.25f, 0f, 0.5f, 0f, 0.4f) });

    static Vector3 Inside(float x, float up, float z) => V(x * Mathf.Lerp(HoodHalf, 0.42f, up), Mathf.Lerp(HoodLow, HoodHigh, up), 0.02f + z * Mathf.Lerp(HoodDeep, 0.62f, up));

    static void Plate(Sculpt s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float light)
    {
        Vector3 less = outward.normalized * 0.012f;
        Flat(s, OldCopper.Times(light), outward, a, b, c, d);
        Flat(s, Dark, -outward, a - less, b - less, c - less, d - less);
    }

    // Copper that was hammered flat and went green, black below.
    static Sculpt Smoke()
    {
        var s = new Sculpt();
        Vector3 ahead = V(0f, 0.55f, 0.8f);
        const int rows = 3, plates = 4;
        for (int r = 0; r < rows; r++)
        {
            float low = r / (float)rows, high = (r + 1f) / rows;
            for (int i = 0; i < plates; i++)
            {
                float a = i / (float)plates, b = (i + 1f) / plates, left = a * 2f - 1f, right = b * 2f - 1f;
                Plate(s, Inside(left, low, 1f), Inside(right, low, 1f), Inside(right, high, 1f), Inside(left, high, 1f), ahead, 0.7f + 0.4f * Own(V(r, i, 0f), 371));
                foreach (float side in Sides) Plate(s, Inside(side, low, a), Inside(side, low, b), Inside(side, high, b), Inside(side, high, a), V(side * 0.9f, 0.3f, 0f), 0.6f + 0.4f * Own(V(r, i, side), 372));
                foreach (float up in new[] { low + 0.04f, high - 0.04f }) Ironwork.Rivet(s, Iron, Inside(right - 0.03f, up, 1f), ahead, 0.013f);
            }
        }
        // A band around the edge, held up by the wall.
        foreach (float side in Sides)
        {
            s.Beam(Iron, Inside(side, 0f, 0f), Inside(side, 0f, 1f), 0.02f, 0.03f);
            Lean.Cord(s, Iron, 0.018f, 6, V(side * HoodHalf, 2.05f, 0f), V(side * HoodHalf, 2.28f, 0.45f), Inside(side, 0f, 0.55f));
        }
        s.Beam(Iron, Inside(-1.01f, 0f, 1f), Inside(1.01f, 0f, 1f), 0.03f, 0.02f);
        // Fat that never fell.
        for (int i = 0; i < 17; i++)
        {
            Vector3 at = Inside(-0.96f + 0.12f * i, 0f, 1f) + V(0f, -0.02f, 0f);
            Lean.Cord(s, Paint.Of("#0b0705", 0.8f), new[] { at, at + V(0f, -0.03f - 0.05f * Own(V(i, 0f, 0f), 373), 0f) }, t => Mathf.Lerp(0.007f, 0.003f, t), 5);
        }
        return s;
    }

    static Sculpt Tools()
    {
        var s = new Sculpt();
        const float end = 1.3f, away = 0.1f;
        Lean.Cord(s, Iron, 0.013f, 7, V(-end, RailHigh, away), V(end, RailHigh, away));
        foreach (float x in new[] { -end, 0f, end }) Lean.Cord(s, Iron, 0.012f, 5, V(x, RailHigh, 0f), V(x, RailHigh, away + 0.005f));
        // Whatever hangs has a hook at the top and turns a little its own way.
        void Hung(float x, Action tool)
        {
            int first = s.Count;
            Lean.Cord(s, Iron, 0.006f, 5, V(0f, 0.012f, -0.014f), V(0f, 0.02f, 0f), V(0f, 0.008f, 0.018f), V(0f, -0.06f, 0.012f));
            tool();
            s.Move(first, V(x, RailHigh, away), Quaternion.Euler(0f, 24f * (Own(V(x, 0f, 0f), 374) - 0.5f), 5f * (Own(V(x, 1f, 0f), 374) - 0.5f)), 1f);
        }
        void Handle(float along) => Lean.Cord(s, Iron, 0.0075f, 6, V(0f, -0.05f, 0.012f), V(0f, -along, 0.012f));
        void Grip() => Lean.Cord(s, Wood, 0.016f, 7, V(0f, -0.06f, 0.012f), V(0f, -0.21f, 0.012f));

        // Two ladles, one of them still full of something that went hard.
        foreach ((float x, float size) in new[] { (-1.18f, 0.075f), (-0.96f, 0.055f) })
            Hung(x, () =>
            {
                Handle(0.52f);
                Vector3 bowl = V(0f, -0.52f - size * 0.7f, 0.012f + size * 0.6f), faces = V(0f, 0.35f, 1f);
                s.Lathe(Iron, bowl, faces, 11, H(0f, -size * 0.7f), H(size * 0.7f, -size * 0.5f), H(size, 0f), H(size * 0.93f, 0f), H(size * 0.6f, -size * 0.35f), H(0f, -size * 0.45f));
                if (size > 0.06f) s.Lathe(Clotted, bowl, faces, 11, H(size * 0.9f, -0.012f), H(0f, -0.008f));
            });
        // A sieve of bone.
        Hung(-0.72f, () =>
        {
            Handle(0.5f);
            s.Lathe(OldBone.Times(0.8f), V(0f, -0.6f, 0.012f), Vector3.forward, 14, H(0f, -0.005f), H(0.1f, -0.005f), H(0.105f, 0.006f), H(0f, 0.004f));
            for (int i = 0; i < 11; i++) Lean.Head(s, Dark, V(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f), 0f) * (0.026f * Mathf.Sqrt(i + 0.3f)) + V(0f, -0.6f, 0.0165f), Vector3.forward, 0.009f, 0.001f, 6);
        });
        // A fork for what does not want to stay under.
        Hung(-0.47f, () =>
        {
            Handle(0.58f);
            foreach (float side in new[] { -1f, 0f, 1f }) Lean.Cord(s, Iron, new[] { V(0f, -0.56f, 0.012f), V(side * 0.05f, -0.61f, 0.014f), V(side * 0.05f, -0.7f, 0.022f), V(side * 0.047f, -0.79f, 0.045f) }, t => Mathf.Lerp(0.0075f, 0.0015f, t), 5);
        });
        // Tongs, as long as an arm.
        Hung(-0.2f, () =>
        {
            foreach (float side in Sides) Lean.Cord(s, Iron, 0.008f, 5, V(side * 0.03f, -0.05f, 0.012f), V(side * 0.034f, -0.42f, 0.012f), V(0f, -0.5f, 0.012f + 0.006f * side), V(side * -0.045f, -0.6f, 0.012f), V(side * -0.012f, -0.72f, 0.02f));
            Ironwork.Rivet(s, Iron, V(0f, -0.5f, 0.022f), Vector3.forward, 0.014f);
        });
        // Hooks on a ring; on the largest somebody forgot something.
        Hung(0.1f, () =>
        {
            Ironwork.Hoop(s, Iron, V(0f, -0.1f, 0.012f), Vector3.forward, 0.045f, 0.006f, 14, 5);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.05f, along = 0.24f + 0.06f * i;
                Lean.Cord(s, Steel, new[] { V(x * 0.7f, -0.14f, 0.014f), V(x * 1.4f, -along, 0.016f), V(x * 1.4f, -along - 0.05f, 0.03f), V(x * 1.4f, -along - 0.055f, 0.062f), V(x * 1.4f, -along - 0.01f, 0.074f) }, t => Mathf.Lerp(0.0065f, 0.002f, t * t), 5);
            }
            Lean.Cord(s, Raw.Times(0.5f), new[] { V(0.07f, -0.38f, 0.05f), V(0.075f, -0.46f, 0.05f), V(0.06f, -0.55f, 0.045f), V(0.07f, -0.64f, 0.045f) }, t => 0.004f + 0.024f * Mathf.Sin((t * 0.9f + 0.05f) * Mathf.PI), 7);
        });
        // A cleaver and a saw for the larger ingredients.
        Hung(0.42f, () =>
        {
            Grip();
            s.Prism(Steel, V(0.035f, -0.47f, 0.012f), H(0.075f, 0.0035f), V(0.03f, -0.2f, 0.012f), H(0.055f, 0.0035f));
            Filth.Stain(s, Clotted, new WallFace(V(0.05f, -0.4f, 0.0165f), Vector3.right, Vector3.forward), 0f, 0f, 0f, 0.045f, 0.06f);
        });
        Hung(0.72f, () =>
        {
            Grip();
            s.Prism(Steel, V(0.02f, -0.72f, 0.012f), H(0.03f, 0.0015f), V(0.02f, -0.2f, 0.012f), H(0.055f, 0.0015f));
            for (int i = 0; i < 21; i++)
            {
                float y = -0.7f + 0.023f * i, x = 0.021f - Mathf.Lerp(0.03f, 0.055f, (y + 0.72f) / 0.52f);
                Flat(s, Steel, Vector3.forward, V(x, y, 0.0135f), V(x, y + 0.02f, 0.0135f), V(x - 0.014f, y + 0.006f, 0.0135f));
            }
        });
        // A small pan that was scratched empty.
        Hung(1.06f, () =>
        {
            Handle(0.3f);
            s.Lathe(Iron, V(0f, -0.42f, 0.02f), Vector3.forward, 15, H(0f, -0.012f), H(0.115f, -0.012f), H(0.135f, 0.03f), H(0.128f, 0.03f), H(0.11f, -0.004f), H(0f, -0.004f));
            Filth.Nails(s, new WallFace(V(0f, -0.38f, 0.0175f), Vector3.right, Vector3.forward), 0f, 0f, 0f, 0.09f);
        });
        return s;
    }

    static Sculpt Beside()
    {
        var s = new Sculpt();
        // Wood that was sawn, and some that was not wood.
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < 5 - row % 2; i++)
            {
                float C(int what) => Own(V(row, i, what), 375);
                if (row == 4 && C(0) < 0.4f) continue;
                Vector3 at = V(WoodX - 0.34f + 0.17f * i + 0.085f * (row % 2), 0.08f + 0.145f * row, 0.05f + 0.03f * C(1)), way = V(0.06f * (C(5) - 0.5f), 0f, 1f);
                if (row == 3 && i == 1 || row == 1 && i == 3)
                {
                    RitualThings.Knuckle(s, OldBone, at, at + V(0.02f, 0f, 0.5f), 0.034f);
                    continue;
                }
                float thick = Mathf.Lerp(0.064f, 0.08f, C(2)), length = Mathf.Lerp(0.36f, 0.44f, C(3));
                s.Lathe(Bark.Times(0.8f + 0.5f * C(4)), at, way, 7, H(thick, 0f), H(thick * 0.94f, length));
                s.Lathe(Pale.Times(0.8f), at, way, 7, H(thick * 0.94f, length), H(0f, length + 0.002f));
            }
        // The block, with the axe in it.
        Vector3 block = V(BlockX, 0f, BlockZ);
        s.Lathe(Bark, block, Vector3.up, 11, H(0.27f, 0f), H(0.245f, 0.07f), H(0.235f, 0.44f), H(0.225f, 0.455f));
        s.Lathe(Pale.Times(0.7f), block, Vector3.up, 11, H(0.225f, 0.455f), H(0f, 0.457f));
        var top = new WallFace(block + V(0f, 0.459f, 0f), Vector3.right, Vector3.forward, Vector3.up);
        Filth.Stain(s, Clotted.Times(0.8f), top, 0.03f, 0.02f, 0f, 0.19f, 0.15f);
        for (int i = 0; i < 9; i++) Lean.Stroke(s, Dark, top.At(-0.12f + 0.03f * i, 0.09f - 0.02f * (i % 4), 0.001f), top.At(-0.08f + 0.028f * i, -0.06f - 0.02f * (i % 3), 0.001f), Vector3.up, 0.0025f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 way = Quaternion.Euler(0f, -40f + 24f * i, 0f) * Vector3.forward;
            Lean.Cord(s, Clotted, new[] { block + way * 0.215f + V(0f, 0.46f, 0f), block + way * 0.236f + V(0f, 0.44f, 0f), block + way * 0.24f + V(0f, 0.4f - 0.06f * (i * 3 % 4), 0f) }, t => Mathf.Lerp(0.01f, 0.005f, t), 5);
        }
        // Along x lies its handle, the edge looks down.
        int first = s.Count;
        Lean.Cord(s, Wood, Ironwork.Curve(5, t => V(0.62f * t, 0.035f * Mathf.Sin(t * 5f), 0f)), t => t > 0.9f ? 0.022f : 0.017f, 7);
        s.Prism(Steel, V(0.02f, -0.13f, 0f), H(0.07f, 0.0008f), V(0.02f, 0.04f, 0f), H(0.035f, 0.02f));
        s.Move(first, block + V(-0.02f, 0.56f, 0.02f), Quaternion.Euler(0f, -65f, 22f), 1f);
        // Bellows on the floor, against the wall.
        Vector3 lies = V(BlockX - 0.41f, 0.01f, 0.16f);
        Quaternion leans = Quaternion.Euler(-9f, 0f, 0f);
        foreach (float out_ in new[] { 0f, 0.1f }) s.Prism(Wood, lies + V(0f, 0f, out_), H(0.13f, 0.013f), lies + V(0f, 0.36f, out_ * 0.4f), H(0.1f, 0.013f), leans);
        s.Prism(Leather.Times(0.8f), lies + V(0f, 0.01f, 0.05f), H(0.115f, 0.04f), lies + V(0f, 0.34f, 0.02f), H(0.085f, 0.012f), leans);
        return s;
    }

    public static GameObject Build()
    {
        var model = new Model(Name);
        model.Part("Hood", null, Vector3.zero, Smoke());
        model.Part("Tools", null, Vector3.zero, Tools());
        model.Part("Wood and block", null, Vector3.zero, Beside());
        Vector3[] fires = { V(0f, 1.1f, 0.4f), V(0f, 1.3f, 1.45f) };
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Filth.Dull(color, 0.95f, 0.5f + 0.8f * Field(at, 0.35f, 376)), fires));
        return model.Save();
    }
}
