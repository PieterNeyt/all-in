using System.Linq;
using UnityEngine;

// Four ropes over whoever lies tied, by number of the body. Origin on the blanket below the chest, the feet along +z.
public static class BedRopes
{
    const float Radius = 0.012f, Beside = 0.026f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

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
        for (int i = 0; i < 3; i++) Lean.Cord(s, rope, Enumerable.Range(0, 8).Select(k => knot + Quaternion.Euler(i * 24f - 24f, i * 62f, 20f - i * 20f) * V(Mathf.Cos(k * Mathf.PI / 3.5f) * 0.03f, Mathf.Sin(k * Mathf.PI / 3.5f) * 0.018f, 0f)).ToArray(), _ => 0.011f, 4);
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
