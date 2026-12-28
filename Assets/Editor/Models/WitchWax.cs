using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;
using static Joinery;
using static DrugParts;
using static WitchParts;

// A wall of candles. Below them stand a sideboard, a cupboard and a chair, but in all those years the wax has run over everything. Origin on the floor in the middle of the back, the front looks along +z.
public static class WitchWax
{
    public const string Name = "Witch candle wall";
    const float BoardHigh = 0.9f, CupHigh = 1.5f, SeatHigh = 0.47f, Edge = 0.26f;
    // Half as wide, and how high.
    static readonly (float half, float high)[] Ledges = { (1.5f, 1.48f), (1.12f, 2.02f), (0.74f, 2.55f), (0.36f, 3.05f) };

    public static RoomPlan.Piece Candles(Vector3 at, float turn) => Piece(Name, at, turn, new[] { Solid("Candle wall", -2.2f, 2.22f, 0f, 1.7f, 0f, 0.66f), Solid("Candle wall", -1.95f, 1.95f, 0f, 1.7f, 0.66f, 1.08f) });

    // Wax over a top and down its front, in tongues. Drop: how far the longest one comes.
    static void Blanket(Sculpt s, float x0, float x1, float z0, float z1, float y, float drop, float seed)
    {
        float wide = x1 - x0;
        HallFurniture.Soft(s, Tallow.Times(0.8f), 12, Mathf.CeilToInt(wide * 13f) + 5, (r, c) =>
        {
            float x = Mathf.LerpUnclamped(x0, x1, c), edge = Mathf.SmoothStep(0f, 1f, Mathf.Min(c, 1f - c) * wide / 0.13f), tongue = 0.3f + 0.7f * Mathf.Abs(0.62f * Mathf.Sin(x * 7.3f + seed) + 0.38f * Mathf.Sin(x * 15.1f + seed * 2.3f)), falls = (1f - edge) * drop * 0.7f;
            float over = r / 0.45f;
            if (over <= 1f) return V(x, y + 0.012f + 0.008f * Mathf.Sin(x * 11f + seed) * Mathf.Sin(over * Mathf.PI) - falls, Mathf.LerpUnclamped(z0, z1, over));
            float down = (r - 0.45f) / 0.55f, bend = Mathf.Min(1f, down * 5f) * Mathf.PI / 2f;
            return V(x, y + 0.012f - 0.025f * (1f - Mathf.Cos(bend)) - down * drop * tongue - falls, z1 + 0.028f * Mathf.Sin(bend) * (1f - 0.7f * Mathf.Pow(down, 5f)) + 0.018f * down * tongue);
        }, (r, c) => 0.72f + 0.4f * Mathf.Min(1f, r * 2f));
    }

    // Down along the wall, from one ledge to the next.
    static void Fall(Sculpt s, float x0, float x1, float from, float to, float seed) =>
        HallFurniture.Soft(s, Tallow.Times(0.7f), 6, Mathf.CeilToInt((x1 - x0) * 14f) + 3, (r, c) =>
        {
            float x = Mathf.LerpUnclamped(x0, x1, c), rope = Mathf.Abs(Mathf.Sin(x * 9.7f + seed) * 0.6f + Mathf.Sin(x * 21f + seed) * 0.4f);
            return V(x + 0.01f * Mathf.Sin(r * 6f + x * 9f), Mathf.LerpUnclamped(from, to, r), 0.025f + 0.075f * rope * (1f - 0.35f * Mathf.Sin(r * Mathf.PI)));
        }, (r, c) => 0.75f + 0.25f * r);

    // A tongue that reached the floor and spread there.
    static void Pillar(Sculpt s, Vector3 top, float thick) =>
        Lean.Cord(s, Tallow.Times(R(0.65f, 0.9f)), new[] { top, V(top.x + R(-0.02f, 0.02f), top.y * 0.6f, top.z + 0.02f), V(top.x + R(-0.03f, 0.03f), 0.12f, top.z + 0.025f), V(top.x, 0.03f, top.z + 0.03f), V(top.x, 0.004f, top.z + 0.03f) }, t => thick * (t > 0.9f ? 3.4f : t > 0.7f ? 1.9f : 1f), 8);

    static Sculpt Furniture()
    {
        var s = new Sculpt();
        // The sideboard, one door open a little.
        Boards(s, Wood, -1.35f, 1.35f, BoardHigh - 0.04f, BoardHigh, 0.03f, 0.6f, 3);
        Board(s, Wood.Times(0.6f), -1.3f, 1.3f, 0.14f, BoardHigh - 0.04f, 0.04f, 0.5f);
        foreach (float x in new[] { -1.26f, -0.42f, 0.42f, 1.26f })
        {
            Board(s, Wood, x - 0.035f, x + 0.035f, 0.1f, BoardHigh - 0.04f, 0.5f, 0.55f);
            s.Lathe(Wood, V(x, 0f, 0.5f), Vector3.up, 8, H(0.022f, 0f), H(0.038f, 0.05f), H(0.024f, 0.09f), H(0.036f, 0.13f));
        }
        for (int i = 0; i < 3; i++)
        {
            int first = s.Count;
            Board(s, Pale.Times(0.75f), 0f, 0.75f, 0.17f, 0.8f, 0f, 0.022f);
            Board(s, Wood, 0.09f, 0.66f, 0.26f, 0.71f, 0.02f, 0.034f);
            Lean.Head(s, Brass, V(0.7f, 0.5f, 0.022f), Vector3.forward, 0.018f, 0.025f, 7);
            s.Move(first, V(-1.215f + i * 0.84f, 0f, 0.505f), Quaternion.Euler(0f, i == 2 ? -8f : 0f, 0f), 1f);
        }
        // The cupboard to the one side.
        Board(s, Wood, 1.55f, 2.17f, 0f, CupHigh, 0.03f, 0.5f);
        foreach (float x in new[] { 1.71f, 2.01f }) Board(s, Pale.Times(0.7f), x - 0.135f, x + 0.135f, 0.12f, CupHigh - 0.1f, 0.5f, 0.52f);
        // The chair to the other side, for whoever lit them.
        Board(s, Wood, -2.14f, -1.62f, SeatHigh - 0.04f, SeatHigh, 0.1f, 0.6f);
        foreach (float x in new[] { -2.1f, -1.66f })
        {
            s.Beam(Wood, V(x, 0f, 0.56f), V(x, SeatHigh, 0.56f), 0.024f, 0.024f);
            s.Beam(Wood, V(x, 0f, 0.13f), V(x, 1.2f, 0.09f), 0.026f, 0.026f);
        }
        foreach (float y in new[] { 0.72f, 0.94f, 1.15f }) Board(s, Wood, -2.1f, -1.66f, y - 0.045f, y + 0.045f, 0.095f, 0.123f);
        // Ledges on what was once hammered into the joints.
        foreach ((float half, float high) in Ledges)
        {
            Board(s, Pale, -half, half, high - 0.04f, high, 0.02f, Edge);
            foreach (float side in Sides) Lean.Cord(s, Iron, 0.012f, 5, V(side * half * 0.8f, high - 0.17f, 0.01f), V(side * half * 0.8f, high - 0.05f, Edge - 0.03f));
        }
        return s;
    }

    static List<Vector2> Places(int count, float x0, float x1, float z0, float z1, float between)
    {
        var found = new List<Vector2>();
        for (int k = 0; k < count * 12 && found.Count < count; k++)
        {
            Vector2 at = H(R(x0, x1), R(z0, z1));
            if (found.All(f => (f - at).magnitude > between)) found.Add(at);
        }
        return found;
    }

    static Sculpt Low()
    {
        var s = new Sculpt();
        Blanket(s, -1.42f, 1.42f, 0.02f, 0.61f, BoardHigh, 0.5f, 1.3f);
        Blanket(s, -2.2f, -1.57f, 0.12f, 0.61f, SeatHigh, 0.3f, 4.1f);
        Blanket(s, 1.5f, 2.22f, 0.02f, 0.51f, CupHigh, 0.7f, 2.2f);
        foreach (float x in new[] { -1.28f, -0.95f, -0.3f, 0.12f, 0.5f, 1.22f }) Pillar(s, V(x, BoardHigh - 0.02f, 0.63f), R(0.03f, 0.05f));
        foreach (float x in new[] { -2.02f, -1.7f }) Pillar(s, V(x, SeatHigh - 0.02f, 0.63f), 0.034f);
        foreach (float x in new[] { 1.62f, 2.1f }) Pillar(s, V(x, CupHigh - 0.5f, 0.53f), 0.036f);
        for (int i = 0; i < 26; i++) Run(s, V(R(-1.38f, 1.38f), BoardHigh - 0.01f, 0.645f), Vector3.forward, R(0.12f, 0.55f));
        return s;
    }

    // What came down lies on the floor like a frozen pond.
    static Sculpt Pond()
    {
        var s = new Sculpt();
        foreach ((float x, float z, float size) in new[] { (-1.5f, 0.62f, 0.5f), (-0.75f, 0.68f, 0.46f), (0.1f, 0.6f, 0.52f), (0.95f, 0.68f, 0.45f), (1.5f, 0.62f, 0.48f) })
            HallFurniture.Soft(s, Tallow.Times(0.65f), 6, 25, (r, c) =>
            {
                float a = (1f - c) * 2f * Mathf.PI, far = (0.004f + 0.996f * r) * size * (1f + 0.13f * Mathf.Sin(a * 3f + x * 5f) * r + 0.07f * Mathf.Sin(a * 7f + x * 9f) * r);
                return V(x + Mathf.Cos(a) * far, 0.034f * (1f - r * r * r * r) - 0.004f, z + Mathf.Sin(a) * far * 0.95f);
            }, (r, c) => 1.05f - 0.25f * r);
        return s;
    }

    static Sculpt High()
    {
        var s = new Sculpt();
        for (int i = 0; i < Ledges.Length; i++)
        {
            (float half, float up) = Ledges[i];
            Blanket(s, -half - 0.03f, half + 0.03f, 0.02f, Edge, up, 0.3f, 1.7f * i + 0.6f);
            Fall(s, -half * 0.92f, half * 0.92f, up - 0.04f, i == 0 ? BoardHigh : Ledges[i - 1].high, i * 2.1f);
            for (int k = 0; k < 5; k++) Run(s, V(R(-half, half), up - 0.01f, Edge + 0.03f), Vector3.forward, R(0.15f, 0.42f));
        }
        return s;
    }

    public static GameObject Build()
    {
        Seed(71);
        var model = new Model(Name);
        model.Part("Furniture", null, Vector3.zero, Furniture());
        foreach (Sculpt wax in new[] { Low(), Pond(), High() }) model.Part("Wax", null, Vector3.zero, wax);

        // In eight groups, so that each of them may be fine enough to come close to.
        const int across = 4;
        Sculpt[] sticks = Enumerable.Range(0, across * 2).Select(_ => new Sculpt()).ToArray(), fires = sticks.Select(_ => new Sculpt()).ToArray();
        void Stand(Vector2 at, float y, float tall, float thick)
        {
            int own = (y > 1.2f ? across : 0) + Mathf.Clamp((int)((at.x + 1.6f) / 3.2f * across), 0, across - 1);
            Stick(sticks[own], fires[own], V(at.x, y, at.y), tall, thick);
        }
        foreach (Vector2 at in Places(70, -1.85f, 1.85f, 0.7f, 1.02f, 0.085f)) Stand(at, 0.022f, R(0.06f, 0.3f) * Mathf.Lerp(1f, 0.55f, (at.y - 0.7f) / 0.32f), R(0.016f, 0.034f));
        foreach (Vector2 at in Places(88, -1.34f, 1.34f, 0.12f, 0.58f, 0.07f)) Stand(at, BoardHigh + 0.008f, Mathf.Lerp(0.4f, 0.09f, at.y / 0.6f) * R(0.6f, 1.15f), R(0.014f, 0.032f));
        foreach (Vector2 at in Places(13, -2.1f, -1.67f, 0.2f, 0.56f, 0.08f)) Stand(at, SeatHigh + 0.008f, R(0.07f, 0.24f), R(0.016f, 0.03f));
        foreach (Vector2 at in Places(16, 1.58f, 2.14f, 0.1f, 0.46f, 0.085f)) Stand(at, CupHigh + 0.008f, R(0.08f, 0.3f), R(0.016f, 0.034f));
        foreach ((float half, float up) in Ledges) foreach (Vector2 at in Places(Mathf.RoundToInt(half * 24f), -half + 0.04f, half - 0.04f, 0.1f, Edge - 0.03f, 0.062f)) Stand(at, up + 0.008f, R(0.07f, 0.27f), R(0.013f, 0.028f));
        for (int i = 0; i < sticks.Length; i++)
        {
            model.Part("Candles", null, Vector3.zero, sticks[i]);
            Flames(model, fires[i]);
        }

        var stubs = new Sculpt();
        Vector3[] wicks = new[] { V(-0.62f, BoardHigh, 0.5f), V(0.33f, BoardHigh, 0.47f), V(1.05f, BoardHigh, 0.52f), V(-1.2f, 0.02f, 1f), V(0.55f, 0.02f, 1.02f), V(-0.4f, Ledges[1].high, 0.17f), V(0.2f, Ledges[3].high, 0.17f) }.Select(foot => Stub(stubs, foot, R(0.16f, 0.34f), R(0.036f, 0.046f))).ToArray();
        model.Part("Stubs", null, Vector3.zero, stubs);
        Lick(model, wicks);
        return model.Save();
    }
}
