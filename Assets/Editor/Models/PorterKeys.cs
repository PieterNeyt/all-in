using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The night porter: far too big for his desk, his head sewn into leather, and on him the key of every room that nobody gave back. See NightPorter.
// His joints and the lengths of his arms are those PorterBody and PorterMoves were measured for.
public static class PorterKeys
{
    public const string Name = "Porter keys";
    const float High = 1.32f, Torso = 0.66f, Upper = 0.56f, Lower = 0.6f;

    static readonly Paint Hide = Paint.Of("#4a3222", 0.34f).Worn(Pattern.Leather, 0.4f, 3f), Pale = Paint.Of("#624630", 0.36f).Worn(Pattern.Leather, 0.42f, 4f), Belt = Paint.Of("#2b1b12", 0.45f).Worn(Pattern.Leather, 0.5f, 5f), Wool = Paint.Of("#1f1b1b", 0.06f).Worn(Pattern.Cloth, 0.45f, 3f),
        Apron = Paint.Of("#3d2a1c", 0.3f).Worn(Pattern.Leather, 0.4f, 2f), Thread = Paint.Of("#b3a27c", 0.12f), Hollow = Paint.Of("#060404", 0.1f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Night/Porter")]
    static void Again() => Debug.Log(Model.Report(Build(), 17000));

    public static GameObject Build()
    {
        var model = new Model(Name);
        Transform hips = model.Part("Hips", null, V(0f, High, 0f), Skirt());
        Transform chest = model.Part("Chest", hips, V(0f, 0.1f, 0f), Coat(), Quaternion.Euler(20f, 0f, 0f));
        Scales(model, chest);
        Transform neck = model.Part("Neck", chest, V(0f, Torso - 0.02f, 0.01f), Neck(), Quaternion.Euler(28f, 0f, 0f));
        Transform head = model.Joint("Head", neck, V(0f, 0.21f, 0.01f), Quaternion.Euler(-40f, 0f, 9f));
        model.Part("Face", head, Vector3.zero, Head());
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            Transform upper = model.Part("Upper arm" + which, chest, V(side * 0.215f, Torso - 0.085f, 0f), UpperArm(side), Quaternion.Euler(-30f, 0f, side * 13f));
            Transform lower = model.Part("Lower arm" + which, upper, V(0f, -Upper, 0f), LowerArm(side), Quaternion.Euler(-24f, 0f, side * -9f));
            model.Part("Hand" + which, lower, V(0f, -Lower, 0f), Hand(side), Quaternion.Euler(12f, side * -50f, 0f));
        }
        return model.Save();
    }

    // Large and plain, or covered with keys: that needs few triangles. What is added after it is not touched.
    static Sculpt Rough(Sculpt s, float worth)
    {
        Sculpt.Lighten(worth, s);
        return s;
    }

    // ---- What he wears

    // Down to the floor: nobody has to know what he stands on.
    static Sculpt Skirt()
    {
        var s = new Sculpt();
        new Volume().Ball(V(0f, 0.04f, -0.09f), V(0.36f, 0.24f, 0.19f)).Limb(V(-0.17f, -0.12f, -0.1f), V(-0.22f, -1.28f, -0.08f), 0.18f, 0.18f, 0.12f).Limb(V(0.17f, -0.12f, -0.1f), V(0.22f, -1.28f, -0.08f), 0.18f, 0.18f, 0.12f).Limb(V(0f, -0.1f, -0.09f), V(0f, -1.28f, -0.07f), 0.19f, 0.21f, 0.12f)
            .Drape(-0.9f, 0.5f, 0.03f, 9, 0.6f).Cut(V(0f, -High + 0.02f, 0f), Vector3.down).Dress(s, Apron, 0.05f);
        return Rough(s, 0.25f);
    }

    static Volume Body()
    {
        var body = new Volume()
            .Ball(V(0f, 0.08f, -0.06f), V(0.385f, 0.32f, 0.235f))
            .Ball(V(0f, 0.4f, -0.09f), V(0.4f, 0.3f, 0.25f), 0.12f)
            .Ball(V(0f, 0.64f, -0.2f), V(0.36f, 0.26f, 0.21f), 0.12f);
        foreach (float side in Sides)
            body.Ball(V(side * 0.33f, 0.58f, -0.04f), V(0.19f, 0.19f, 0.17f), 0.1f).Limb(V(side * 0.3f, 0.7f, -0.09f), V(side * 0.1f, 0.83f, -0.1f), 0.12f, 0.1f, 0.1f);
        return body.Cut(V(0f, -0.16f, 0f), Vector3.down, 0.02f);
    }

    static Sculpt Coat()
    {
        var s = new Sculpt();
        Volume body = Body();
        body.Rumple(0.75f, 0.14f, 0.016f, 0.075f, 0.4f).Rumple(-0.05f, 0.12f, 0.012f, 0.07f, 1f).Dress(s, Wool, 0.04f);
        Rough(s, 0.3f);
        Collar(s);
        // Two belts crosswise carry everything, and one goes round.
        foreach (float side in Sides)
        {
            Vector3[] front = body.Front(side * 0.24f, 0.7f, side * 0.17f, 0.55f, side * 0.08f, 0.38f, side * -0.02f, 0.2f, side * -0.13f, 0.02f);
            Strap(s, body, front, 0.026f);
            for (int i = 1; i < front.Length; i++) Stud(s, body, Vector3.Lerp(front[i - 1], front[i], 0.5f), 0.007f);
        }
        Strap(s, body, body.Around(V(0f, -0.06f, -0.06f), 20), 0.03f);
        return s;
    }

    // Turned up around his neck, open at the front, so that there is no neck to be seen.
    static void Collar(Sculpt s)
    {
        const int Around = 15, Rows = 4;
        Vector3 At(float r, float c)
        {
            float angle = Mathf.Lerp(26f, 334f, c) * Mathf.Deg2Rad, back = 0.5f - 0.5f * Mathf.Cos(angle), end = Mathf.Pow(Mathf.Abs(c * 2f - 1f), 8f), wide = 0.165f + 0.05f * r + 0.05f * Mathf.Max(0f, r - 0.6f) + 0.05f * end * r;
            return V(Mathf.Sin(angle) * wide * 1.08f, 0.66f + 0.03f * back + r * (0.13f + 0.13f * back - 0.03f * end) + 0.008f * Mathf.Sin(c * 19f) * r, -0.02f + Mathf.Cos(angle) * wide * 0.85f);
        }
        Vector3 Out(float r, float c) => Vector3.Cross(At(r, Mathf.Min(1f, c + 0.02f)) - At(r, Mathf.Max(0f, c - 0.02f)), At(Mathf.Min(1f, r + 0.05f), c) - At(Mathf.Max(0f, r - 0.05f), c)).normalized;
        float way = Vector3.Dot(Out(0.5f, 0.5f), Vector3.back) > 0f ? 1f : -1f;
        s.Sheet(Belt, (r, c) => (At(r, c) + Out(r, c) * (way * 0.009f), Out(r, c) * way), Rows, Around);
        s.Sheet(Hide, (r, c) => (At(r, c), Out(r, c) * -way), Rows, Around);
        s.Sheet(Belt, (r, c) => (At(1f, c) + Out(1f, c) * (way * 0.009f * r), Vector3.up), 2, Around);
        foreach (float end in new[] { 0f, 1f }) s.Sheet(Belt, (r, c) => (At(r, end) + Out(r, end) * (way * 0.009f * c), V(end < 0.5f ? -0.5f : 0.5f, 0f, 1f).normalized), Rows, 2);
    }

    static Vector3 On(Volume body, Vector3 p) => p - body.Normal(p) * body.At(p);

    // A belt with a thickness, lying on something.
    static void Strap(Sculpt s, Volume body, IReadOnlyList<Vector3> path, float half)
    {
        const float Thick = 0.006f;
        int first = s.Count;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 at = On(body, path[i]), normal = body.Normal(at), side = Vector3.Cross(path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)], normal).normalized;
            s.Add(at + side * half - normal * 0.004f, side, Belt);
            s.Add(at + side * half + normal * Thick, (side + normal).normalized, Belt);
            s.Add(at - side * half + normal * Thick, (normal - side).normalized, Belt);
            s.Add(at - side * half - normal * 0.004f, -side, Belt);
            if (i == 0) continue;
            for (int k = 0; k < 3; k++)
            {
                int a = first + (i - 1) * 4 + k;
                s.Triangle(a, a + 1, a + 5);
                s.Triangle(a, a + 5, a + 4);
            }
        }
    }

    static void Stud(Sculpt s, Volume body, Vector3 near, float size)
    {
        Vector3 at = On(body, near), normal = body.Normal(at);
        s.Lathe(RoomKeys.Iron, at + normal * 0.004f, normal, 6, new Vector2(size, 0f), new Vector2(size * 0.7f, size * 0.7f), new Vector2(0f, size));
    }

    // ---- The keys

    // How a key hangs from here: its end lies on him too, or a little over it, on the row below.
    static Quaternion Lying(Volume body, Vector3 at, Vector3 down, float length, float aside)
    {
        Vector3 normal = body.Normal(at), end = On(body, at + Vector3.ProjectOnPlane(Quaternion.AngleAxis(aside, normal) * down, normal).normalized * length), way = end + body.Normal(end) * 0.017f - at - normal * 0.011f;
        return Quaternion.LookRotation(Vector3.ProjectOnPlane(normal, way), -way);
    }

    // Row over row like scales, the lower ones first, in pieces that each get their own number of triangles.
    static void Scales(Model model, Transform chest)
    {
        Volume body = Body();
        var random = new System.Random(1911);
        float Odd(float size) => ((float)random.NextDouble() * 2f - 1f) * size;
        var pieces = new Dictionary<string, Sculpt>();
        Sculpt Of(string name) => pieces.TryGetValue(name, out Sculpt s) ? s : pieces[name] = new Sculpt();
        int[] rooms = { 13, 27, 104, 66, 31, 212, 8, 119, 45, 301, 72, 19 };
        int tags = 0;
        void Hang(Sculpt s, Vector3 at, float length, int room, Vector3 down)
        {
            if (room > 0) RoomKeys.Tag(s, room, at + body.Normal(at) * 0.034f, Lying(body, at, down, 0.08f, Odd(8f)), 0.038f);
            else RoomKeys.Key(s, random, at + body.Normal(at) * 0.011f, Lying(body, at, down, length, Odd(12f)), length);
        }
        // Around him, from below his belt to over his shoulders.
        const int Rows = 8;
        for (int row = 0; row < Rows; row++)
        {
            float y = Mathf.Lerp(0.04f, 0.68f, row / (Rows - 1f));
            Vector3 middle = V(0f, y, -0.08f);
            for (float angle = -180f + row % 2 * 5f; angle < 180f;)
            {
                bool isFront = Mathf.Abs(angle) < 105f;
                Vector3 outward = Quaternion.Euler(0f, angle, 0f) * Vector3.forward, at = body.Touch(middle + outward * 0.8f, -outward);
                float step = (isFront ? 0.06f : 0.115f) * (1f + Odd(0.16f)) / Vector3.ProjectOnPlane(at - middle, Vector3.up).magnitude * Mathf.Rad2Deg;
                // Nothing under his arms, where nobody looks and everything would rub. At the back every other row.
                bool isArm = Mathf.Abs(Mathf.Abs(angle) - 93f) < 14f && y > 0.4f;
                bool isThroat = row == Rows - 1 && Mathf.Abs(angle) < 38f;
                if (!isArm && !isThroat && (isFront || row % 2 == 0))
                {
                    bool isTag = isFront && Mathf.Abs(angle) < 62f && random.Next(13) == 0 && tags < rooms.Length;
                    Hang(Of(isFront ? (row < 4 ? "Low " : "High ") + (angle < 0f ? "L" : "R") : "Back"), at + Vector3.up * Odd(0.012f), 0.14f + Odd(0.024f), isTag ? rooms[tags++] : 0, V(0f, -1f, 0.12f));
                }
                angle += step;
            }
        }
        // Over the shoulders, up to his collar.
        foreach (float side in Sides)
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 5; i++)
                {
                    float x = Mathf.Lerp(0.42f, 0.24f, row / 2f);
                    Vector3 at = body.Touch(V(side * (x + Odd(0.01f)), 1.2f, Mathf.Lerp(-0.14f, 0.06f, i / 4f) + Odd(0.01f)), Vector3.down);
                    Hang(Of("Shoulder " + (side < 0f ? "L" : "R")), at, 0.135f + Odd(0.02f), 0, V(side, -1f, 0.25f));
                }
        // And over his hump.
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 7; i++)
            {
                Vector3 outward = Quaternion.Euler(0f, 180f + Mathf.Lerp(-78f, 78f, (i + row % 2 * 0.5f) / 6.5f), 0f) * Quaternion.Euler(-12f - row * 19f, 0f, 0f) * Vector3.forward;
                Hang(Of("Back"), body.Touch(V(0f, 0.62f, -0.12f) + outward * 0.8f, -outward), 0.14f + Odd(0.02f), 0, V(outward.x, -1f, outward.z));
            }
        foreach (var piece in pieces) model.Part("Scales " + piece.Key, chest, Vector3.zero, piece.Value);

        // On his belts, loose: these swing, see PorterBody.Swing.
        (Vector3 from, int count, float length, int room)[] bundles = { (V(-0.21f, -0.06f, 1f), 4, 0.17f, 7), (V(0.2f, -0.07f, 1f), 4, 0.18f, 24), (V(-0.17f, 0.5f, 1f), 4, 0.14f, 13), (V(0.04f, -0.08f, 1f), 3, 0.15f, 88), (V(0.33f, 0.04f, 1f), 4, 0.16f, 51) };
        for (int i = 0; i < bundles.Length; i++)
        {
            (Vector3 from, int count, float length, int room) = bundles[i];
            Vector3 at = body.Touch(from, Vector3.back), normal = body.Normal(at);
            model.Part("Keys " + i, chest, at + normal * 0.022f, RoomKeys.Bundle(40 + i, count, length, room), Quaternion.Euler(-20f, 0f, 0f));
        }
    }

    // ---- His head

    static Sculpt Neck()
    {
        var s = new Sculpt();
        var neck = new Volume().Limb(V(0f, -0.1f, -0.03f), V(0f, 0.22f, 0f), 0.12f, 0.1f).Rumple(0.08f, 0.12f, 0.012f, 0.055f, 2f);
        neck.Dress(s, Belt, 0.026f);
        return Rough(s, 0.3f);
    }

    static Volume Bag()
    {
        var head = new Volume()
            .Ball(V(0f, 0.13f, -0.01f), V(0.127f, 0.112f, 0.127f))
            .Ball(V(0f, 0.04f, 0.024f), V(0.12f, 0.095f, 0.106f), 0.05f)
            .Limb(V(0f, -0.055f, -0.03f), V(0f, 0.02f, -0.01f), 0.088f, 0.1f, 0.04f)
            // Drawn together on top, like a sack.
            .Limb(V(0f, 0.2f, -0.02f), V(0.008f, 0.262f, -0.034f), 0.075f, 0.025f, 0.05f).Limb(V(0.008f, 0.27f, -0.036f), V(0.03f, 0.305f, -0.06f), 0.023f, 0.05f, 0.012f);
        // Pleats run into the knot.
        head.Fold(p =>
        {
            float much = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.25f, p.y));
            return much == 0f ? 0f : 0.009f * much * (0.5f - Needle.Round(Mathf.Atan2(p.x, p.z + 0.03f) * 5.5f + 0.4f));
        });
        // Tight over what is under it: a brow, and nothing where it should go on.
        head.Crease(0.02f, 0.006f, V(-0.08f, 0.135f, 0.11f), V(-0.02f, 0.125f, 0.13f)).Crease(0.02f, 0.006f, V(0.08f, 0.13f, 0.11f), V(0.02f, 0.125f, 0.13f));
        foreach (float side in Sides) head.Crease(0.007f, 0.005f, V(side * 0.07f, 0.08f, 0.12f), V(side * 0.11f, 0.12f, 0.06f), V(side * 0.12f, 0.15f, 0f)).Crease(0.006f, 0.004f, V(side * 0.07f, 0.06f, 0.12f), V(side * 0.105f, 0.03f, 0.05f), V(side * 0.09f, -0.02f, 0f));
        return head;
    }

    static Vector3 Lip(float t) => V(t * 0.068f, 0.078f - 0.012f * t * t, 0.13f);

    static Sculpt Head()
    {
        var s = new Sculpt();
        Volume head = Bag();
        // The slit at his mouth, with swollen edges: what he gets goes in there. PorterMoves.AtFace holds it at (0, 0.08, 0.2).
        Vector3[] slit = Enumerable.Range(0, 9).Select(i => { Vector3 p = Lip(i / 4f - 1f); return head.Touch(V(p.x, p.y, 0.4f), Vector3.back); }).ToArray();
        head.Crease(0.019f, -0.009f, slit);
        for (int i = 1; i < slit.Length; i++)
        {
            float Open(int k) => 0.0022f + 0.0085f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(k / 4f - 1f, 2f)));
            head.CarveLimb(slit[i - 1], slit[i], Open(i - 1), Open(i), 0.004f);
        }
        int from = s.Count;
        head.Dress(s, Pale, 0.0135f);
        s.Stain(from, "#1a0a07", 0.75f, slit[4] + V(0f, -0.006f, 0f), V(0.085f, 0.036f, 0.06f));
        s.Stain(from, "#241410", 0.6f, V(0.01f, 0.01f, 0.12f), V(0.035f, 0.09f, 0.06f));
        // Sewn together from more than one hide.
        s.Shade(from, (p, _, color) => p.x > 0.03f + Mathf.Clamp(0.2f - p.y, 0f, 0.09f) * 0.8f && p.y > -0.03f && p.y < 0.215f ? color * 0.62f : color);
        s.Shade(from, (p, _, color) => color * Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(-0.045f, -0.025f, p.y)));
        Rough(s, 0.6f);
        // Deep inside there is nothing.
        s.Shade(from, (p, _, color) => slit.Any(q => (V(p.x, p.y, 0f) - V(q.x, q.y, 0f)).magnitude < 0.011f && p.z < q.z - 0.0035f) ? Hollow.Color : color);
        // Thick thread, pulled tight over the hole. One has already gone.
        for (int i = 0; i < 9; i++)
        {
            float t = -0.92f + i * 0.23f, lean = 0.007f * Mathf.Sin(i * 2.3f);
            Vector3 p = Lip(t);
            Vector3 On2(float x, float y) => head.Touch(V(x, y, 0.4f), Vector3.back);
            Vector3 top = On2(p.x + lean, p.y + 0.021f), low = On2(p.x - lean, p.y - 0.021f);
            if (i == 5) { Cord(s, 0.0022f, 4, top - V(0f, 0f, 0.003f), top + V(0.002f, -0.006f, 0.006f), top + V(0.008f, -0.024f, 0.009f), top + V(0.006f, -0.036f, 0.006f)); continue; }
            Vector3 over = Vector3.forward * 0.004f;
            Cord(s, 0.0026f, 5, top - over, top + over * 0.6f, (top + low) * 0.5f + over * 1.7f, low + over * 0.6f, low - over);
        }
        // The long seam over his skull and one beside it, where another piece was needed.
        Vector3 middle = V(0f, 0.12f, 0f);
        Vector3[] seam = head.Over(middle, 9, 10f, 62f), rear = head.Over(middle, 10, 130f, 200f);
        foreach (Vector3[] path in new[] { seam, rear })
        {
            s.Line(head, Hollow, 0.0035f, path);
            s.Stitch(head, Thread, 0.017f, 0.021f, 5, path);
        }
        Vector3[] cheek = { V(0.03f, 0.2f, 0.1f), V(0.07f, 0.18f, 0.095f), V(0.105f, 0.13f, 0.07f), V(0.115f, 0.07f, 0.05f), V(0.105f, 0.01f, 0.05f) };
        cheek = cheek.Select(p => On(head, On(head, p))).ToArray();
        s.Line(head, Hollow, 0.003f, cheek);
        s.Stitch(head, Thread, 0.014f, 0.017f, 9, cheek);
        // A cord round the knot, and the ring he was hung up by.
        for (int i = 0; i < 3; i++) RoomKeys.Hoop(s, Thread, V(0.008f + i * 0.001f, 0.256f + i * 0.0075f, -0.034f - i * 0.001f), Vector3.right, Vector3.forward, 0.0275f, 0.0042f, 10, 3);
        RoomKeys.Hoop(s, RoomKeys.Iron, V(0.012f, 0.325f, -0.045f), V(0.9f, 0f, 0.43f), Vector3.up, 0.046f, 0.006f, 14, 5);
        // The belt round his throat has a lock, not a buckle.
        Vector3[] throat = head.Around(V(0f, -0.022f, 0f), 18);
        Strap(s, head, throat, 0.015f);
        Vector3 front = head.Touch(V(0.03f, -0.022f, 0.5f), Vector3.back);
        s.Box(RoomKeys.Iron, front + V(0f, -0.024f, 0.012f), V(0.019f, 0.017f, 0.007f), 0.004f, null, 1);
        RoomKeys.Hoop(s, RoomKeys.Iron, front + V(0f, -0.005f, 0.011f), Vector3.right, Vector3.up, 0.0125f, 0.003f, 10);
        s.Box(Hollow, front + V(0f, -0.026f, 0.0192f), V(0.0022f, 0.006f, 0.0006f), 0.0002f, null, 1);
        return s;
    }

    // ---- His arms

    static Sculpt UpperArm(float side)
    {
        var s = new Sculpt();
        var sleeve = new Volume().Limb(Vector3.zero, V(0f, -Upper, 0f), 0.135f, 0.092f).Rumple(-Upper + 0.02f, 0.13f, 0.013f, 0.055f, side).Rumple(-0.12f, 0.1f, 0.012f, 0.06f, side + 2f);
        sleeve.Dress(s, Wool, 0.034f);
        Rough(s, 0.22f);
        var random = new System.Random(side < 0f ? 3 : 4);
        foreach (float y in new[] { -0.2f, -0.29f })
        {
            Strap(s, sleeve, sleeve.Around(V(0f, y + 0.012f, 0f), 10), 0.012f);
            for (int i = 0; i < 7; i++)
            {
                Vector3 outward = Quaternion.Euler(0f, i * 51.4f + y * 90f, 0f) * Vector3.forward, at = sleeve.Touch(V(0f, y, 0f) + outward * 0.4f, -outward), normal = sleeve.Normal(at);
                RoomKeys.Key(s, random, at + normal * 0.011f, Lying(sleeve, at, Vector3.down, 0.125f, (float)random.NextDouble() * 24f - 12f), 0.125f);
            }
        }
        return s;
    }

    static Sculpt LowerArm(float side)
    {
        var s = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Lower * 0.5f, 0f), 0.092f, 0.078f).Rumple(-0.1f, 0.12f, 0.012f, 0.05f, side + 1f).Dress(s, Wool, 0.034f);
        var guard = new Volume().Limb(V(0f, -Lower * 0.36f, 0f), V(0f, -Lower * 0.93f, 0f), 0.093f, 0.06f).Limb(V(0f, -Lower * 0.9f, 0f), V(0f, -Lower - 0.012f, 0f), 0.052f, 0.043f, 0.02f)
            .Cut(V(0f, -Lower * 0.34f, 0f), Vector3.up, 0.01f).Rumple(-Lower * 0.9f, 0.05f, 0.007f, 0.032f, side);
        guard.Dress(s, Hide, 0.026f);
        Rough(s, 0.3f);
        // Laced up on the outside.
        Vector3 At(float y, float x) { Vector3 outward = V(side, 0f, x).normalized; return guard.Touch(V(0f, y, 0f) + outward * 0.3f, -outward); }
        Vector3[] seam = Enumerable.Range(0, 6).Select(i => At(-0.25f - i * 0.055f, 0f)).ToArray();
        s.Line(guard, Hollow, 0.009f, seam);
        for (int i = 0; i < 6; i++)
            foreach (float way in Sides)
            {
                Vector3 a = At(-0.25f - i * 0.046f, 0.34f * way), b = At(-0.29f - i * 0.046f, -0.34f * way), up = V(side * 0.004f, 0f, 0f);
                Cord(s, 0.0027f, 3, a, (a + b) * 0.5f + up, b);
            }
        Strap(s, guard, guard.Around(V(0f, -Lower * 0.4f, 0f), 14), 0.013f);
        Strap(s, guard, guard.Around(V(0f, -Lower * 0.87f, 0f), 14), 0.011f);
        return s;
    }

    // Without ends: they are in the leather.
    static void Cord(Sculpt s, float thick, int sides, params Vector3[] path)
    {
        int first = s.Count;
        Vector3 along = (path[path.Length - 1] - path[0]).normalized, x = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(along, x);
        foreach (Vector3 p in path)
            for (int k = 0; k < sides; k++)
            {
                Vector3 outward = x * Mathf.Cos(k * Mathf.PI * 2f / sides) + y * Mathf.Sin(k * Mathf.PI * 2f / sides);
                s.Add(p + outward * thick, outward, Thread);
            }
        for (int i = 0; i < path.Length - 1; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = first + i * sides + k, b = first + i * sides + (k + 1) % sides;
                s.Triangle(a, b, b + sides);
                s.Triangle(a, b + sides, a + sides);
            }
    }

    // Wrist at the origin, fingers along -y, palm towards the middle. Sewn into the same leather as his head, with iron caps on his fingers.
    static Sculpt Hand(float side)
    {
        var s = new Sculpt();
        var hand = new Volume().Limb(V(0f, 0.02f, 0f), V(0f, -0.05f, 0f), 0.04f, 0.037f).Block(V(0f, -0.09f, 0f), V(0.027f, 0.062f, 0.062f), 0.024f, 0.03f).Ball(V(-side * 0.014f, -0.075f, 0.035f), V(0.022f, 0.045f, 0.028f), 0.02f);
        var caps = new List<(Vector3 from, Vector3 to, float thick)>();
        var knuckles = new List<Vector3>();
        void Finger(Vector3 root, float thick, params Vector3[] links)
        {
            Vector3 a = root + links[0], b = a + links[1], c = b + links[2];
            hand.Limb(root, a, thick, thick * 0.94f, 0.012f).Ball(a, Vector3.one * thick * 1.12f, 0.008f).Limb(a, b, thick * 0.93f, thick * 0.88f, 0.006f).Ball(b, Vector3.one * thick * 1.03f, 0.007f).Limb(b, c, thick * 0.86f, thick * 0.74f, 0.005f);
            caps.Add((Vector3.Lerp(b, c, 0.4f), c, thick * 0.92f));
            knuckles.Add(root);
            foreach (Vector3 joint in new[] { a, b }) hand.Rumple(joint.y, 0.012f, 0.0014f, 0.009f, joint.z * 40f);
        }
        float[] lengths = { 0.94f, 1.06f, 0.98f, 0.8f };
        for (int i = 0; i < 4; i++)
        {
            float z = 0.048f - i * 0.032f, spread = (1.5f - i) * 0.014f;
            Finger(V(0f, -0.138f, z), 0.0178f, V(-side * 0.005f, -0.092f, spread) * lengths[i], V(-side * 0.028f, -0.072f, spread * 0.6f) * lengths[i], V(-side * 0.032f, -0.04f, 0f) * lengths[i]);
        }
        Finger(V(-side * 0.01f, -0.06f, 0.046f), 0.0195f, V(-side * 0.012f, -0.045f, 0.036f), V(-side * 0.018f, -0.055f, 0.012f), V(-side * 0.014f, -0.034f, -0.002f));
        hand.Dress(s, Hide, 0.0155f);
        Rough(s, 0.45f);
        foreach ((Vector3 a, Vector3 b, float thick) in caps)
        {
            float length = (b - a).magnitude;
            s.Lathe(RoomKeys.Iron, a, b - a, 8, new Vector2(thick * 1.08f, 0f), new Vector2(thick * 1.02f, length * 0.6f), new Vector2(thick * 0.86f, length + thick * 0.45f), new Vector2(0f, length + thick * 0.9f));
        }
        // A seam between the bones on the back of his hand.
        for (int i = 0; i < 3; i++)
        {
            float z = 0.032f - i * 0.032f;
            Vector3[] seam = { V(side * 0.03f, -0.045f, z * 0.6f), V(side * 0.03f, -0.085f, z * 0.85f), V(side * 0.026f, -0.13f, z) };
            s.Line(hand, Hollow, 0.0028f, seam);
            s.Stitch(hand, Thread, 0.013f, 0.013f, 20 + i, seam);
        }
        return s;
    }
}
