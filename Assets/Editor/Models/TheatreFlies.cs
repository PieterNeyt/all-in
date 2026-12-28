using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What hangs above the stage and came down once.
public static class TheatreFlies
{
    public const string Flies = "Theatre flies", Fallen = "Theatre fallen sandbag", Pins = "Theatre pin rail";

    static readonly Paint Oak = Paint.Of("#4a3020", 0.22f).With(Pattern.Wood, "#1f120a", 1f), Hemp = Paint.Of("#6f5e3f", 0.05f), Sack = Paint.Of("#6a5a40", 0.03f).With(Pattern.Cloth, "#3a3021", 1f), Sand = Paint.Of("#574831", 0.03f), Cloud = Paint.Of("#8a8c92", 0.06f).With(Pattern.Painted, "#4d505c", 1f), Back = Paint.Of("#6b5030", 0.08f).With(Pattern.Wood, "#3a2817", 1f), Moon = Paint.Of("#a08a4c", 0.3f, 0.3f).With(Pattern.Painted, "#584820", 1f),
        Blood = Paint.Of("#1d0605", 0.35f), Red = Paint.Of("#6a1f1f", 0.1f).With(Pattern.Cloth, "#350f0f", 1f), Brass = Paint.Of("#8a6a34", 0.55f, 0.7f).With(Pattern.Metal, "#3f2d12", 2f);

    public static GameObject[] All() => new[] { FliesModel(), FallenModel(), PinsModel() };

    public static IEnumerable<RoomPlan.Piece> Pieces()
    {
        yield return ThroneThings.Lone(Flies, V(0f, JesterTheatre.StageHigh, 0f));
        yield return DrugParts.Piece(Fallen, V(4.75f, JesterTheatre.StageHigh, 4.35f), 0f, new[] { DrugParts.Solid("Sandbag", -0.26f, 0.26f, 0f, 0.3f, -0.2f, 0.2f) });
        yield return DrugParts.Piece(Pins, V(JesterTheatre.HalfX, JesterTheatre.StageHigh, 6.85f), 270f, new[] { DrugParts.Solid("Pin rail", -0.6f, 0.6f, 0.8f, 1.35f, 0f, 0.2f) });
    }

    // Tied at the top; the weight is at the bottom.
    static void Bag(Sculpt s, Vector3 knot, float size)
    {
        int first = s.Count;
        s.Lathe(Sack, Vector3.zero, Vector3.down, 16, H(0.05f, -0.07f), H(0.022f, 0f), H(0.03f, 0.02f), H(0.1f, 0.09f), H(0.135f, 0.2f), H(0.142f, 0.32f), H(0.125f, 0.42f), H(0.08f, 0.47f), H(0f, 0.485f));
        s.Reshape(first, s.Count, (at, normal) => (at + normal * (0.006f * Mathf.Sin(Mathf.Atan2(at.z, at.x) * 7f + at.y * 9f)), normal));
        for (int i = 0; i < 3; i++) Ironwork.Hoop(s, Hemp, Vector3.up * (0.004f - 0.013f * i), Vector3.up, 0.027f, 0.008f, 12, 4);
        s.Move(first, knot, Quaternion.identity, size);
    }

    static GameObject FliesModel()
    {
        var model = new Model(Flies);
        var s = new Sculpt();
        const float grid = JesterTheatre.OpenHigh + 0.72f;
        void Rope(Vector3 low, float high) => Lean.Cord(s, Hemp, 0.012f, 4, low, V(low.x + 0.01f, (low.y + high) / 2f, low.z), V(low.x, high, low.z));
        foreach (float z in new[] { 5.05f, 6.45f })
        {
            s.Tube(Oak, 0.035f, 8, V(-4.6f, 4.45f, z), V(4.6f, 4.5f, z));
            foreach (float x in new[] { -4.2f, -1.4f, 1.4f, 4.2f })
            {
                Rope(V(x, 4.47f, z), grid);
                for (int i = 0; i < 3; i++) Ironwork.Hoop(s, Hemp, V(x + 0.022f * (i - 1), 4.47f, z), Vector3.right, 0.041f, 0.009f, 10, 4);
                Ironwork.Hoop(s, Ironwork.Iron, V(x, grid - 0.1f, z), Vector3.right, 0.05f, 0.02f, 14, 5);
            }
        }
        // Clouds of board, with their bare back to the wall, and a moon that hangs from one rope and turned its edge.
        foreach ((float x, float y, float z, float size, int id) in new[] { (-1.9f, 3.75f, 5.05f, 1f, 1), (2.35f, 3.95f, 5.05f, 0.8f, 2), (0.5f, 3.9f, 6.45f, 0.9f, 3) })
        {
            Vector2[] rim = Enumerable.Range(0, 48).Select(i => i / 48f * 2f * Mathf.PI).Select(a => H(Mathf.Cos(a) * (0.95f + 0.1f * Mathf.Abs(Mathf.Sin(a * 3.5f + id))) * size, Mathf.Sin(a) * (Mathf.Sin(a) > 0f ? 0.36f + 0.16f * Mathf.Abs(Mathf.Sin(a * 3f + id)) : 0.2f) * size)).ToArray();
            Vector3 On(Vector2 p, float d) => V(x + p.x, y + p.y, z + d);
            for (int i = 0; i < rim.Length; i++)
            {
                Vector2 a = rim[i], b = rim[(i + 1) % rim.Length];
                foreach (float d in Sides)
                {
                    Vector3 way = Vector3.forward * d;
                    Paint paint = d < 0f ? Cloud : Back;
                    Flat(s, paint.Times(0.7f), way, On(a, 0.012f * d), On(b, 0.012f * d), On(b * 0.8f, 0.012f * d), On(a * 0.8f, 0.012f * d));
                    Flat(s, paint, way, On(a * 0.8f, 0.012f * d), On(b * 0.8f, 0.012f * d), On(H(0f, 0f), 0.012f * d));
                }
                Flat(s, Back, V(b.y - a.y, a.x - b.x, 0f).normalized, On(a, -0.012f), On(b, -0.012f), On(b, 0.012f), On(a, 0.012f));
            }
            foreach (float side in Sides) Rope(V(x + side * 0.55f * size, y + 0.2f * size, z + 0.015f), 4.47f);
        }
        int first = s.Count;
        for (int i = 0; i < 20; i++)
        {
            float a = (-70f + i * 13f) * Mathf.Deg2Rad + Mathf.PI, b = a + 13f * Mathf.Deg2Rad;
            Vector3 Out(float t, float d) => V(Mathf.Cos(t) * 0.42f, Mathf.Sin(t) * 0.42f, d);
            Vector3 In(float t, float d) => V(Mathf.Cos(t) * 0.31f + 0.14f, Mathf.Sin(t) * 0.36f, d);
            foreach (float d in Sides) Flat(s, Moon, Vector3.forward * d, Out(a, 0.02f * d), Out(b, 0.02f * d), In(b, 0.02f * d), In(a, 0.02f * d));
            Flat(s, Moon, Out((a + b) / 2f, 0f).normalized, Out(a, -0.02f), Out(b, -0.02f), Out(b, 0.02f), Out(a, 0.02f));
        }
        s.Move(first, V(-3.45f, 3.35f, 6.45f), Quaternion.Euler(0f, 38f, 24f), 1f);
        Rope(V(-3.45f, 3.75f, 6.45f), 4.47f);
        // Weights at both ends. One rope has nothing at its end.
        foreach ((float x, float z, float y) in new[] { (-4.75f, 5.05f, 2.9f), (-4.95f, 5.05f, 3.35f), (-4.8f, 6.45f, 3.1f), (4.85f, 6.45f, 2.75f), (5.05f, 6.45f, 3.3f) })
        {
            Bag(s, V(x, y, z), 1f);
            Rope(V(x, y, z), grid);
        }
        Rope(V(4.75f, 2.45f, 4.35f), grid);
        for (int i = 0; i < 6; i++) Lean.Cord(s, Hemp, new[] { V(4.75f, 2.46f, 4.35f), V(4.75f + 0.05f * Mathf.Cos(i), 2.36f, 4.35f + 0.05f * Mathf.Sin(i)), V(4.75f + 0.07f * Mathf.Cos(i), 2.28f - 0.02f * i, 4.35f + 0.07f * Mathf.Sin(i)) }, t => 0.005f * (1f - t), 3);
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.07f, 0.065f, 0.06f), 0.6f * Mathf.Clamp01(way.y) + 0.35f * Field(at, 0.6f, 761)));
        model.Part("Flies", null, Vector3.zero, s);
        return model.Save();
    }

    // It burst on somebody with a bell on his shoe. Origin on the boards.
    static GameObject FallenModel()
    {
        var model = new Model(Fallen);
        var s = new Sculpt();
        var floor = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
        Filth.Stain(s, Blood, floor, -0.12f, -0.05f, 0.008f, 0.62f, 0.45f);
        Filth.Stain(s, Blood.Times(1.3f), floor, -0.55f, 0.24f, 0.009f, 0.16f, 0.1f);
        HallFurniture.Soft(s, Sack, 13, 25, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = Mathf.Sin(Mathf.Clamp01(r * 1.02f) * Mathf.PI * 0.56f), sag = Mathf.Cos(r * Mathf.PI * 0.56f);
            return V(-Mathf.Cos(a) * (0.27f + 0.02f * Mathf.Sin(a * 3f)) * wide, Mathf.Max(0.012f, 0.07f + 0.2f * sag + 0.014f * Mathf.Sin(a * 5f + r * 8f) * wide), Mathf.Sin(a) * (0.2f + 0.015f * Mathf.Sin(a * 2f)) * wide);
        }, (r, c) => 1.1f - 0.45f * r);
        HallFurniture.Cord(s, Hemp, new[] { V(0.24f, 0.2f, 0.02f), V(0.33f, 0.16f, 0.06f), V(0.38f, 0.03f, 0.13f), V(0.29f, 0.02f, 0.27f), V(0.1f, 0.02f, 0.3f), V(0.02f, 0.02f, 0.42f) }, _ => 0.012f, 6);
        // Sand out of the seam.
        HallFurniture.Soft(s, Sand, 9, 21, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = r * (0.24f + 0.06f * Mathf.Sin(a * 2f + 1f) + 0.02f * Mathf.Sin(a * 7f));
            return V(0.16f - Mathf.Cos(a) * wide * 1.25f, 0.012f + 0.055f * Mathf.Pow(1f - r, 1.4f), -0.24f + Mathf.Sin(a) * wide * 0.8f);
        }, (r, c) => 0.9f + 0.15f * Mathf.Sin(c * 40f));
        // The shoe, with the leg of a stocking that is flat from the ankle on.
        HallFurniture.Cord(s, Red, new[] { V(-0.38f, 0.045f, 0.02f), V(-0.48f, 0.045f, 0.04f), V(-0.6f, 0.04f, 0.07f), V(-0.68f, 0.075f, 0.09f), V(-0.66f, 0.135f, 0.085f) }, t => t < 0.55f ? 0.042f : Mathf.Lerp(0.036f, 0.008f, (t - 0.55f) / 0.45f), 12);
        DrugParts.Egg(s, Brass, V(-0.65f, 0.145f, 0.083f), Vector3.one * 0.019f, null, 8, 12);
        HallFurniture.Cord(s, Paint.Of("#8a7f6a", 0.05f).With(Pattern.Cloth, "#4a4234", 1f), new[] { V(-0.38f, 0.07f, 0.02f), V(-0.33f, 0.06f, 0.01f), V(-0.24f, 0.04f, 0f), V(-0.12f, 0.03f, 0f) }, t => 0.036f - 0.006f * t, 10);
        model.Part("Sandbag", null, Vector3.zero, s);
        return model.Save();
    }

    // The ropes come down here and are tied to pins. Origin on the wall, on the boards; looks along +z.
    static GameObject PinsModel()
    {
        var model = new Model(Pins);
        var s = new Sculpt();
        Joinery.Board(s, Oak, -0.62f, 0.62f, 1.08f, 1.16f, 0.06f, 0.18f);
        foreach (float side in Sides) Joinery.Board(s, Oak, side * 0.52f - 0.04f, side * 0.52f + 0.04f, 0.85f, 1.3f, 0f, 0.07f);
        for (int i = 0; i < 5; i++)
        {
            float x = -0.4f + i * 0.2f;
            s.Lathe(Oak, V(x, 0.93f, 0.13f), Vector3.up, 9, H(0f, 0f), H(0.013f, 0.005f), H(0.014f, 0.22f), H(0.022f, 0.235f), H(0.018f, 0.3f), H(0.023f, 0.35f), H(0f, 0.37f));
            // The pin of the bag that fell. Nobody untied it: it was pulled.
            if (i == 3) continue;
            HallFurniture.Cord(s, Hemp, Enumerable.Range(0, 8).Select(k => V(x + (k % 2 == 0 ? 0.03f : -0.03f), k % 4 < 2 ? 1.2f : 1.02f, 0.13f + (k % 4 == 1 || k % 4 == 2 ? 0.045f : 0.035f) + 0.004f * k)).ToArray(), _ => 0.011f, 5);
            Lean.Cord(s, Hemp, 0.012f, 4, V(x, 1.2f, 0.16f), V(x, 3f, 0.13f), V(x, JesterTheatre.OpenHigh + 0.7f, 0.12f));
            for (int k = 0; k < 3; k++) Ironwork.Ring(s, Hemp, V(x + 0.006f * k, 0.84f - 0.02f * k, 0.15f + 0.02f * k), Vector3.forward, Vector3.right, 0.055f, 0.17f, 0.011f, 18, 4);
        }
        model.Part("Pins", null, Vector3.zero, s);
        return model.Save();
    }
}
