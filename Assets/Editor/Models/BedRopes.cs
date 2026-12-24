using System.Linq;
using UnityEngine;

// Four ropes over whoever lies tied, by number of the body. Origin on the blanket below the chest, the feet along +z.
public static class BedRopes
{
    const float Radius = 0.012f, Beside = 0.026f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Past his feet, by number of the body: the small one is as long as whoever lies beside her, or a friend kneels on those feet.
    static readonly float[] Feet = { 1.2f, 1.46f, 1.4f, 1.34f };

    // Where a friend unties him: on the mattress, at both ends of the rope around the belly and of the one around the shins, and past his feet.
    public static Vector3[] Knots(int body) => new[] { BedRopePaths.All[body][1], BedRopePaths.All[body][3] }.SelectMany(p => new[] { p[0], p[p.Length - 1] }).Select(p => V(p.x + Mathf.Sign(p.x) * 0.06f, 0.012f, p.z + Beside / 2f)).Append(V(0f, 0.012f, Feet[body])).ToArray();

    public static void Add(Model model, int body, Paint rope, Paint end)
    {
        model.Part("Ropes", null, Vector3.zero, Of(body, rope, end));
        Vector3[] knots = Knots(body);
        for (int i = 0; i < knots.Length; i++) model.Joint($"Knot {i}", null, knots[i], Quaternion.Euler(0f, i == 4 ? 180f : knots[i].x < 0f ? 90f : -90f, 0f));
    }

    public static Sculpt Of(int body, Paint rope, Paint end)
    {
        var s = new Sculpt();
        Vector3[][] paths = BedRopePaths.All[body];
        for (int i = 0; i < paths.Length; i++)
        {
            Lean.Cord(s, rope, paths[i], _ => Radius, 5);
            // Twice around the chest and the belly.
            if (i < 2) Lean.Cord(s, rope, paths[i].Select(p => p + V(0f, 0f, Beside)).ToArray(), _ => Radius, 5);
        }
        // The knot, on the belly.
        Vector3 top = paths[1][paths[1].Length / 2], knot = top + V(0f, 0.012f, Beside / 2f);
        Vector3[] knots = Knots(body);
        // The rope runs on to the knots beside him, and between his legs to the one past his feet.
        Vector3 shins = paths[3][paths[3].Length / 2];
        Lean.Cord(s, rope, new[] { shins, V(0f, shins.y * 0.6f, shins.z + 0.05f), V(0f, 0.014f, shins.z + 0.12f), V(0f, 0.014f, (shins.z + knots[4].z) / 2f + 0.06f), knots[4] }, _ => Radius, 5);
        for (int i = 0; i < 4; i++)
        {
            Vector3[] path = paths[i < 2 ? 1 : 3];
            Vector3 from = i % 2 == 0 ? path[0] : path[path.Length - 1];
            Lean.Cord(s, rope, new[] { V(from.x, 0.014f, from.z), Vector3.Lerp(V(from.x, 0.014f, from.z), knots[i], 0.5f), knots[i] }, _ => Radius, 5);
        }
        foreach (Vector3 at in knots.Append(knot))
            for (int i = 0; i < 3; i++) Lean.Cord(s, rope, Enumerable.Range(0, 8).Select(k => at + Quaternion.Euler(i * 24f - 24f, i * 62f, 20f - i * 20f) * V(Mathf.Cos(k * Mathf.PI / 3.5f) * 0.03f, Mathf.Sin(k * Mathf.PI / 3.5f) * 0.018f, 0f)).ToArray(), _ => 0.011f, 4);
        foreach (float side in new[] { -1f, 1f })
        {
            // The ends lie along the rope.
            Vector3 next = paths[1][paths[1].Length / 2 + (int)side], far = Vector3.Lerp(top, next, 0.9f) + V(0f, 0.012f, 0.05f);
            Lean.Cord(s, rope, new[] { knot, knot + V(side * 0.03f, 0.012f, 0.025f), far, far + (far - knot).normalized * 0.01f }, t => t > 0.99f ? 0f : 0.01f, 4);
            for (int i = 0; i < 2; i++) Lean.Cord(s, end, 0.004f, 3, far, far + V(side * (0.02f + 0.012f * i), -0.008f, 0.012f + 0.014f * i));
        }
        return s;
    }
}
