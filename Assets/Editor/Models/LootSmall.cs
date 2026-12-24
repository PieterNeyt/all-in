using System.Linq;
using UnityEngine;

// What goes into a pocket.
public static partial class LootModels
{
    // Tied together by somebody who came back for it, and did not get away. 22 x 4 x 8 cm.
    public static GameObject Cutlery()
    {
        var s = new Sculpt();
        void Handle(float z, float y, float turn, System.Action<Quaternion, Vector3> head)
        {
            Quaternion way = Quaternion.Euler(0f, turn, 0f);
            Vector3 from = V(-0.104f, y, z), neck = from + way * V(0.135f, 0.002f, 0f);
            Rod(s, Silver, new[] { from, from + way * V(0.02f, 0.001f, 0f), from + way * V(0.07f, 0.004f, 0f), neck }, t => Mathf.Lerp(0.0065f, 0.0034f, Mathf.Clamp01(t * 1.6f)), 5);
            head(way, neck);
        }
        void Spoon(Quaternion way, Vector3 at) => Egg(s, Silver, at + way * V(0.03f, 0f, 0f), V(0.033f, 0.006f, 0.019f), way, 4, 8);
        void Fork(Quaternion way, Vector3 at)
        {
            Block(s, Silver, at + way * V(0.012f, 0f, 0f), V(0.014f, 0.002f, 0.012f), way);
            // One tooth is bent.
            for (int i = 0; i < 4; i++) s.Beam(Silver, at + way * V(0.024f, 0f, -0.0098f + i * 0.0065f), at + way * V(0.07f, i == 3 ? 0.014f : 0.004f, -0.0098f + i * 0.0065f + (i == 3 ? 0.006f : 0f)), 0.0017f, 0.0014f);
        }
        void Knife(Quaternion way, Vector3 at) => Block(s, Silver, at + way * V(0.038f, 0f, 0.002f), V(0.042f, 0.0012f, 0.0095f), way);
        Handle(-0.024f, 0.007f, 4f, Spoon);
        Handle(0f, 0.007f, -1f, Knife);
        Handle(0.023f, 0.007f, -5f, Fork);
        Handle(-0.012f, 0.02f, 3f, Fork);
        Handle(0.012f, 0.02f, -4f, Spoon);
        foreach (float x in new[] { -0.03f, -0.024f, -0.019f }) Rod(s, Cord, Circle(V(x, 0.0145f, 0f), V(0.002f, 0f, 0.034f), V(0f, 0.0165f, 0f), 7), _ => 0.0018f, 3);
        Rod(s, Cord, 0.0016f, 3, V(-0.024f, 0.031f, 0.004f), V(-0.018f, 0.036f, 0.016f), V(-0.006f, 0.028f, 0.032f));
        for (int i = 0; i < s.Count; i++) s.Points[i] = Vector3.Scale(s.Points[i], V(1f, 1f, 0.76f));
        Flake(s, 0, "#0d0c0b", 0.52f, 34f);
        return Save(Good.Cutlery, s, 0.7f);
    }

    // Half open, as if it still wants to say something. 8 x 5 x 7 cm.
    public static GameObject Dentures()
    {
        var s = new Sculpt();
        Paint gum = Paint.Of("#4f2a26", 0.22f), tooth = Paint.Of("#857648", 0.25f);
        for (int row = 0; row < 2; row++)
        {
            float up = row == 0 ? 1f : -1f, y = row == 0 ? 0.034f : 0.013f, tilt = row == 0 ? 10f : 0f;
            Vector3 At(float a, float grow, float lift)
            {
                float turn = Mathf.Lerp(-104f, 104f, a) * Mathf.Deg2Rad;
                Vector3 p = V(Mathf.Sin(turn) * (0.033f + grow), lift, Mathf.Cos(turn) * (0.038f + grow) - 0.008f);
                return Quaternion.Euler(-tilt, 0f, 0f) * p + V(0f, y, 0f);
            }
            Rod(s, gum, Enumerable.Range(0, 11).Select(i => At(i / 10f, 0f, up * 0.005f)).ToArray(), _ => 0.0072f, 6);
            // The palate, and below a rim without one.
            if (row == 0) s.Sheet(gum, (r, c) => (At(c, -r * 0.034f, up * (0.006f + 0.007f * Mathf.Sin(r * Mathf.PI / 2f))), Vector3.up), 3, 9);
            for (int i = 0; i < 12; i++)
            {
                // One was never put back.
                if (row == 1 && i == 7) continue;
                float a = (i + 0.5f) / 12f, front = 1f - Mathf.Abs(a * 2f - 1f);
                Vector3 root = At(a, 0.0015f, 0f), tip = At(a, 0.001f, -up * Mathf.Lerp(0.006f, 0.0105f, front));
                Vector3 look = At(a, 0.01f, 0f) - At(a, 0f, 0f);
                s.Prism(row == 0 && i == 4 ? Gold : tooth.Times(0.75f + 0.25f * Patches(root, 190f)), root, P(0.0057f, 0.0032f), root + V(0f, (tip - root).magnitude, 0f), P(0.0048f, 0.002f), Quaternion.LookRotation(Vector3.ProjectOnPlane(look, tip - root), tip - root));
            }
        }
        return Save(Good.Dentures, s, 0.55f);
    }

    // Lies on its two cups. Somebody cut the line. 22 x 7 x 7 cm.
    public static GameObject Receiver()
    {
        var s = new Sculpt();
        Paint shell = Paint.Of("#15120f", 0.3f), copper = Paint.Of("#7a4a2a", 0.2f, 0.3f);
        foreach (float side in Sides)
        {
            Vector3 cup = V(side * 0.077f, 0f, 0f), up = V(-side * 0.12f, 1f, 0f);
            s.Lathe(shell, cup, up, 14, P(0f, 0.002f), P(0.026f, 0.002f), P(0.032f, 0.006f), P(0.031f, 0.018f), P(0.019f, 0.034f), P(0.015f, 0.048f));
        }
        Rod(s, shell, new[] { V(-0.088f, 0.05f, 0f), V(-0.06f, 0.057f, 0f), V(0f, 0.06f, 0f), V(0.06f, 0.057f, 0f), V(0.088f, 0.05f, 0f) }, t => 0.0135f - 0.003f * Mathf.Sin(t * Mathf.PI), 8);
        // Taped where it once broke.
        Rod(s, Cord.Times(0.6f), 0.0125f, 8, V(0.014f, 0.0598f, 0f), V(0.036f, 0.059f, 0f));
        Vector3[] line = Enumerable.Range(0, 29).Select(i => V(-0.05f + i * 0.0034f, 0.0085f + Mathf.Sin(i * 1.571f) * 0.0065f, 0.016f + Mathf.Cos(i * 1.571f) * 0.0065f + i * 0.0004f)).ToArray();
        Rod(s, shell, line, _ => 0.0022f, 4);
        Rod(s, shell, 0.0022f, 4, V(-0.07f, 0.012f, 0.012f), V(-0.06f, 0.005f, 0.016f), line[0]);
        for (int i = 0; i < 3; i++) Rod(s, copper, 0.0006f, 3, line[28], line[28] + V(0.008f, 0.001f + i * 0.002f, (i - 1) * 0.004f));
        return Save(Good.Receiver, s, 0.4f);
    }

    // On its back, stopped at twelve. 6 x 2 x 6 cm.
    public static GameObject PocketWatch()
    {
        var s = new Sculpt();
        Vector3 middle = V(0f, 0f, 0.006f);
        s.Lathe(Brass, middle, Vector3.up, 20, P(0f, 0f), P(0.017f, 0f), P(0.0225f, 0.0045f), P(0.0225f, 0.0095f), P(0.019f, 0.0125f), P(0.0178f, 0.0112f));
        int face = s.Count;
        s.Lathe(Paint.Of("#a39a7d", 0.2f), middle, Vector3.up, 20, P(0.0178f, 0.0111f), P(0f, 0.0113f));
        for (int i = 0; i < 12; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.back;
            Stroke(s, Black, middle + way * 0.0165f + V(0f, 0.0117f, 0f), middle + way * (i % 3 == 0 ? 0.012f : 0.014f) + V(0f, 0.0117f, 0f), Vector3.up, 0.0009f);
        }
        // Both hands at the crown.
        Stroke(s, Black, middle + V(0.0006f, 0.012f, 0.003f), middle + V(0.0004f, 0.012f, -0.0145f), Vector3.up, 0.0007f);
        Stroke(s, Black, middle + V(-0.0008f, 0.0122f, 0.002f), middle + V(-0.0012f, 0.0122f, -0.0095f), Vector3.up, 0.0013f);
        // The glass is cracked from the dent.
        Stroke(s, Paint.Of("#d5cfb8", 0.1f), middle + V(0.0165f, 0.0125f, 0.004f), middle + V(-0.004f, 0.0125f, 0.0075f), Vector3.up, 0.0004f);
        Stroke(s, Paint.Of("#d5cfb8", 0.1f), middle + V(0.0165f, 0.0125f, 0.004f), middle + V(0.003f, 0.0125f, -0.009f), Vector3.up, 0.0004f);
        Rod(s, Brass, 0.0032f, 6, middle + V(0f, 0.007f, -0.021f), middle + V(0f, 0.007f, -0.028f));
        Rod(s, Brass, Circle(V(0f, 0.0065f, -0.0265f), V(0.0062f, 0f, 0f), V(0f, 0.001f, -0.0062f), 8), _ => 0.0012f, 4);
        // What is left of the chain.
        for (int i = 0; i < 5; i++) Rod(s, Brass, Circle(V(0.008f + i * 0.0045f, 0.0022f + i % 2 * 0.0012f, -0.027f + i * i * 0.0011f), V(0.0032f, 0f, 0.0008f), i % 2 == 0 ? V(0f, 0f, 0.0018f) : V(0f, 0.0018f, 0f), 6), _ => 0.0007f, 3);
        // Somebody fell on it.
        for (int i = 0; i < s.Count; i++)
        {
            Vector3 p = s.Points[i], dent = p - V(0.0225f, 0.007f, 0.011f);
            s.Points[i] = p - V(1f, 0f, 0.5f) * (0.0042f * Mathf.Exp(-dent.sqrMagnitude / 0.00007f));
        }
        return Save(Good.PocketWatch, s, 0.55f);
    }

    // Of rooms where nobody asks for them any more. 14 x 3 x 10 cm.
    public static GameObject RoomKeys()
    {
        var s = new Sculpt();
        Vector3 ring = V(-0.03f, 0.012f, -0.012f);
        Rod(s, Iron, Circle(ring, V(0.034f, 0f, 0f), V(0f, 0.005f, 0.034f), 16), _ => 0.0022f, 5);
        for (int i = 0; i < 4; i++)
        {
            Quaternion way = Quaternion.Euler(0f, -28f + i * 27f, 0f);
            Vector3 from = ring + way * V(0.034f, 0f, 0f) + V(0f, -0.007f + i % 2 * 0.006f, 0f);
            float size = i == 1 ? 1.12f : 0.92f;
            Rod(s, Iron, Circle(from, way * V(0.009f, 0f, 0f), way * V(0f, 0.001f, 0.0075f), 8), _ => 0.0019f, 4);
            Rod(s, Iron, 0.0025f * size, 5, from + way * V(0.008f, 0f, 0f), from + way * V(0.058f * size, -0.001f, 0f));
            foreach (float at in new[] { 0.043f, 0.05f, 0.056f }) Block(s, Iron, from + way * V(at * size, -0.001f, 0.0065f), V(0.0021f, 0.0012f, i == 2 && at < 0.05f ? 0.003f : 0.0055f), way);
        }
        // Tags with a number, the last one scratched out.
        for (int i = 0; i < 3; i++)
        {
            Quaternion way = Quaternion.Euler(4f, 95f + i * 58f, 0f);
            Vector3 from = ring + way * V(0.034f, 0f, 0f) + V(0f, -0.004f, 0f), middle = from + way * V(0.018f, 0f, 0f);
            Block(s, Paint.Of("#77643d", 0.2f), middle, V(0.0155f, 0.0011f, 0.0095f), way);
            Vector3 up = way * Vector3.up, top = middle + up * 0.0014f;
            if (i < 2)
            {
                Stroke(s, Black, top + way * V(0.007f, 0f, -0.004f), top + way * V(-0.007f, 0f, -0.004f), up, 0.0012f);
                foreach (float x in new[] { 0.007f, 0f, -0.007f }) if (i == 0 || x != 0f) Stroke(s, Black, top + way * V(x, 0f, 0.0005f), top + way * V(x, 0f, 0.006f), up, 0.0012f);
            }
            else for (int k = 0; k < 5; k++) Stroke(s, Hollow, top + way * V(-0.01f + k * 0.004f, 0f, -0.006f), top + way * V(-0.003f + k * 0.003f, 0f, 0.006f), up, 0.0007f);
        }
        for (int i = 0; i < s.Count; i++) s.Points[i] *= 0.84f;
        Flake(s, 0, "#4a2413", 0.5f, 60f);
        return Save(Good.RoomKeys, s, 0.5f);
    }
}
