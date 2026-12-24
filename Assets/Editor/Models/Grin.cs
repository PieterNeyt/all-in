using System;
using UnityEngine;

// The laugh that the clock and the visitor share: far too wide, with far too many teeth.
public static class Grin
{
    static readonly Paint Dark = Paint.Of("#0b0203", 0.15f), Gums = Paint.Of("#35100f", 0.25f);

    // Face gives the point and the direction of the surface at x, y. Rise lifts the corners, open is the height in the middle.
    public static void On(Sculpt sculpt, Func<float, float, (Vector3 point, Vector3 normal)> face, float half, float bottom, float rise, float open, int teeth, string enamel, int seed, float drop = 0f)
    {
        float Opening(float u) => open * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.6f);
        // Drop lets the lower jaw fall, teeth and all.
        float Rest(float u) => bottom + rise * u * u;
        float Lower(float u) => Rest(u) - drop * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.6f);
        float Upper(float u) => Rest(u) + Opening(u);
        (Vector3 point, Vector3 normal) At(float u, float y, float lift)
        {
            (Vector3 point, Vector3 normal) = face(u * half, y);
            return (point + normal * lift, normal);
        }

        sculpt.Sheet(Dark, (r, c) => At(c * 2f - 1f, Mathf.Lerp(Lower(c * 2f - 1f), Upper(c * 2f - 1f), r), open * 0.02f), 6, 33);

        var random = new System.Random(seed);
        float Jitter(float size) => ((float)random.NextDouble() * 2f - 1f) * size;
        Paint enamelPaint = Paint.Of(enamel, 0.32f);
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < teeth; i++)
            {
                float u = ((i + 0.5f) / teeth * 2f - 1f) * 0.95f, gap = Opening(u), length = gap * (0.47f + Jitter(0.03f));
                float from = row == 0 ? Upper(u) : Lower(u), way = row == 0 ? -1f : 1f;
                (Vector3 root, Vector3 normal) = At(u, from, open * 0.03f);
                (Vector3 tip, _) = At(u, from + way * length, open * 0.05f);
                Vector3 along = tip - root;
                if (along.magnitude < open * 0.05f) continue;
                Quaternion turn = Quaternion.LookRotation(normal, along) * Quaternion.Euler(0f, 0f, Jitter(4f));
                // The width follows the curve of the face.
                float width = (At(u + 0.95f / teeth, from, 0f).point - At(u - 0.95f / teeth, from, 0f).point).magnitude * 0.47f;
                sculpt.Box(enamelPaint.Times(0.82f + Jitter(0.16f)), (root + tip) / 2f, new Vector3(width, along.magnitude / 2f, open * 0.055f), width * 0.45f, turn, 1);
            }

        foreach (bool isUpper in new[] { true, false })
        {
            var edge = new Vector3[33];
            for (int i = 0; i < edge.Length; i++)
            {
                float u = i / 16f - 1f;
                edge[i] = At(u, isUpper ? Upper(u) : Lower(u), open * 0.02f).point;
            }
            sculpt.Tube(Gums, edge, t => open * Mathf.Lerp(0.03f, 0.1f, Mathf.Sin(t * Mathf.PI)), 8);
        }
    }
}
