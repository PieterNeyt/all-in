using UnityEngine;

// The two doors of the bedroom that lead nowhere in the nights, and what was pulled over the floor to the one that does.
public static partial class Bedroom
{
    public const string BricksName = "Bricked door";

    static readonly Paint Brick = Paint.Of("#5b382d", 0.08f).With(Pattern.Stone, "#38211c", 1.2f), Slurry = Paint.Of("#4f494a", 0.05f).With(Pattern.Stone, "#332f33", 0.8f);

    // In the space of a door of a room: z goes out of the room. Laid from inside, over the shut leaf, and never finished.
    static Sculpt Bricks()
    {
        const float half = 1.2f, wide = 0.3f, high = 0.125f, back = -0.6f, front = -0.7f;
        const int rows = 21, unfinished = 17;
        var s = new Sculpt();
        // As the opening: straight up, and then to a point.
        float Reach(float y) => y < 1.55f ? half : half * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((y - 1.55f) / 1.85f, 2f)));
        for (int row = 0; row < rows; row++)
        {
            float y = row * high, end = Reach(y + high), from = -end;
            // Whoever did it stopped on the right, and began to hurry.
            float to = row < unfinished ? end : Mathf.Lerp(end * 0.5f, -end * 0.6f, (row - unfinished) / (rows - 1f - unfinished));
            Flat(s, Slurry, Vector3.back, V(from, y, front + 0.022f), V(to - 0.03f, y, front + 0.022f), V(to - 0.03f, y + high, front + 0.022f), V(from, y + high, front + 0.022f));
            for (float x = -half - (row % 2) * wide / 2f; x < to; x += wide)
            {
                float left = Mathf.Max(x, from), right = Mathf.Min(x + wide, to);
                if (right - left < 0.06f) continue;
                float hurry = row / (float)rows, lean = R(-2.4f, 2.4f) * hurry, sunk = R(-0.012f, 0.012f) * (0.5f + hurry);
                Lean.Slab(s, Brick.Times(R(0.75f, 1.45f)), V((left + right) / 2f, y + high / 2f, (front + back) / 2f + sunk), V((right - left) / 2f - 0.007f, high / 2f - 0.007f, (back - front) / 2f), 0.007f, Quaternion.Euler(0f, 180f, lean));
            }
        }
        // What ran out of the joints.
        for (int i = 0; i < 16; i++)
        {
            float x = R(-1.05f, 1.05f), y = Mathf.Floor(R(2f, 16f)) * high, length = R(0.05f, 0.15f);
            s.Prism(Slurry.Times(1.15f), V(x, y + 0.01f, front - 0.006f), H(R(0.02f, 0.05f), 0.012f), V(x, y - length, front - 0.002f), H(0.008f, 0.005f));
        }
        // The last one, still on the floor.
        Lean.Slab(s, Brick, V(0.78f, 0.052f, front - 0.12f), V(0.14f, 0.055f, 0.05f), 0.007f, Quaternion.Euler(0f, 158f, 0f));
        return s;
    }

    // Two heels, from the bed to the door of the hall. Before it somebody still had hold of the floor.
    static void Dragged(Sculpt s)
    {
        const float high = 0.0125f;
        Vector3 Way(float t) => V(Mathf.Lerp(-0.25f, 0.42f, t) + 0.2f * Mathf.Sin(t * 5.2f), high, Mathf.Lerp(1.15f, -3.95f, t));
        const int steps = 80;
        // Thin where they were lifted over it.
        float Wide(int i, float side) => 0.03f * Mathf.Clamp01(0.45f + 0.5f * Mathf.Sin(i * 0.31f + side) + 0.35f * Mathf.Sin(i * 0.83f + side * 3f));
        foreach (float side in Sides)
            for (int i = 0; i < steps; i++)
            {
                Vector3 Heel(int k) => Way(k / (float)steps) + V(side * (0.13f + 0.025f * Mathf.Sin(k * 0.34f)), 0f, 0f);
                float wide = Wide(i, side), then = Wide(i + 1, side);
                if (wide + then > 0f) Flat(s, Stain.Times(1.5f), Vector3.up, Heel(i) - V(wide, 0f, 0f), Heel(i) + V(wide, 0f, 0f), Heel(i + 1) + V(then, 0f, 0f), Heel(i + 1) - V(then, 0f, 0f));
            }
        foreach (float side in Sides)
            for (int i = 0; i < 4; i++) Lean.Stroke(s, Stain.Times(0.6f), V(0.4f + side * 0.42f + i * 0.026f, high, -2.55f + 0.03f * (i % 2)), V(0.42f + side * 0.36f + i * 0.02f, high, -3.2f - 0.05f * i), Vector3.up, 0.007f);
    }
}
