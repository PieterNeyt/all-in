using UnityEngine;

// What only the cutscene of DemonTurn needs: ribs, a broken elbow, what flies off him, and the dark place where it happens.
public static class DemonBones
{
    public const int Ribs = 8;
    static readonly Paint Bone = Paint.Of("#ffffff", 0.55f), Stone = Paint.Of("#2e2a26", 0.3f).With(Pattern.Stone, "#0e0c0a", 1.2f), Wall = Paint.Of("#2a2623", 0.12f).With(Pattern.Stone, "#0c0a09", 0.8f);
    static readonly Color Pale = Flesh.Of("#a89a78"), Marrow = Flesh.Of("#4a0a08");

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static float SideOf(int i) => i % 2 == 0 ? 1f : -1f;

    // Where a rib comes out, on the chest as it is in the end. From above to below, right and left in turn.
    public static Vector3 Foot(int i)
    {
        int row = i / 2;
        return V(SideOf(i) * new[] { 0.155f, 0.17f, 0.15f, 0.115f }[row], new[] { 0.55f, 0.45f, 0.35f, 0.26f }[row], new[] { 0.115f, 0.1f, 0.095f, 0.085f }[row]);
    }

    // From its foot: outwards, forward, and back to the middle, where it broke off the breastbone.
    public static Sculpt Rib(int i)
    {
        float side = SideOf(i), size = new[] { 0.85f, 1.05f, 1f, 0.72f }[i / 2] * (side > 0f ? 1f : 0.88f);
        Vector3[] path = { V(-0.05f * side, 0f, -0.06f), V(0.015f * side, 0.004f, 0.005f), V(0.075f * side, 0.012f, 0.085f), V(0.085f * side, 0.012f, 0.175f), V(0.035f * side, 0.002f, 0.245f), V(-0.035f * side, -0.012f, 0.275f) };
        var sculpt = new Sculpt();
        sculpt.Cord(Bone, 22, 8, t => Flesh.Bent(path, t) * size, (r, c) =>
        {
            float ragged = Flesh.Noise(V(Mathf.Cos(c * 2f * Mathf.PI) * 2f, Mathf.Sin(c * 2f * Mathf.PI) * 2f, i), 1.3f);
            // Splintered, not cut.
            float ends = 1f - Flesh.Step(0.86f + 0.1f * ragged, 0.93f + 0.07f * ragged, r) * 0.9f;
            return (0.0085f - 0.002f * r + 0.0012f * Mathf.Sin(r * 17f + i)) * (1f + 0.6f * Mathf.Abs(Mathf.Sin(c * 2f * Mathf.PI))) * ends;
        }, Vector3.up, (p, n, r, c) =>
        {
            Color bone = Color.Lerp(Pale, Pale * 0.45f, Flesh.Noise(p, 55f));
            float meat = Mathf.Max(1f - Flesh.Step(0.2f, 0.52f + 0.35f * Flesh.Noise(p + Vector3.one * i, 28f), r), Flesh.Step(0.9f, 0.96f, r));
            return Color.Lerp(Color.Lerp(bone, DemonHead.Blood, 0.8f * Flesh.Step(0.55f, 0.75f, Flesh.Noise(p, 38f))), Marrow * (0.5f + 0.7f * Flesh.Noise(p, 90f)), meat);
        });
        // Cloth and skin that it took along.
        Vector3 way = V(0.72f * side, 0.05f, 0.69f).normalized, x = Vector3.Cross(way, Vector3.up).normalized, y = Vector3.Cross(x, way);
        sculpt.Hide(DemonHead.Wet, 4, 17, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, rag = Flesh.Noise(V(Mathf.Cos(a) * 3f, Mathf.Sin(a) * 3f, i * 2f), 1f);
            return V(0.012f * side, 0f, 0.004f) + way * 0.016f + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * Mathf.Lerp(0.052f, 0.016f + 0.014f * rag, Mathf.Sqrt(r)) + way * Mathf.Lerp(-0.03f, 0.014f + 0.05f * rag, r);
        }, (p, n, r, c) => Color.Lerp(DemonHead.Meat, DemonHead.Blood, r) * (0.5f + 0.8f * Flesh.Noise(p, 90f)), true);
        // What still holds on.
        for (int k = 0; k < 3; k++)
        {
            float t = 0.36f + k * 0.13f, length = 0.035f + 0.03f * Flesh.Noise(V(i, k, 0f), 3f);
            Vector3 top = Flesh.Bent(path, t) * size;
            int own = k;
            sculpt.Cord(DemonHead.Wet, 6, 5, u => top + V(0.006f * Mathf.Sin(u * 5f + own), -0.008f - length * u, 0f), (r, c) => 0.0035f * (0.35f + 0.9f * Flesh.Bell(r - 0.9f, 0.2f)) * (r > 0.98f ? 0.1f : 1f), Vector3.forward, (p, n, r, c) => Marrow * 0.6f);
        }
        return sculpt;
    }

    // His breast split from top to bottom: rags that stand up around a dark hole with strings in it. On the chest as it is after the burst.
    public static Sculpt Gash()
    {
        const float low = 0.24f, high = 0.62f;
        Vector3[] front = { V(0f, 0.2f, 0.112f), V(0f, 0.3f, 0.135f), V(0f, 0.4f, 0.158f), V(0f, 0.5f, 0.176f), V(0f, 0.6f, 0.182f), V(0f, 0.7f, 0.185f) };
        float Deep(float y) => Flesh.Bent(front, (y - 0.2f) / 0.5f).z;
        float Wide(float t, float side) => 0.062f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 0.7f) * (0.65f + 0.7f * Flesh.Noise(V(t * 9f, side * 2f, 0f), 1f));
        Vector3 On(float t, float x, float lift) => V(x + 0.012f * Mathf.Sin(t * 8f), Mathf.Lerp(high, low, t), Deep(Mathf.Lerp(high, low, t)) - 1.2f * x * x + lift);
        var sculpt = new Sculpt();
        sculpt.Hide(Paint.Of("#ffffff", 0f), 25, 9, (r, c) => On(r, Mathf.Lerp(-Wide(r, -1f), Wide(r, 1f), c), 0.003f), (p, n, r, c) =>
        {
            // Between the bones that stayed in him it is black.
            float bars = Mathf.Pow(Mathf.Abs(Mathf.Sin(r * 7f * Mathf.PI + 0.5f * Mathf.Sin(c * 5f))), 3f);
            return Color.Lerp(DemonHead.Black * 0.4f, Marrow, bars * bars * 0.9f) * (0.3f + 0.7f * Flesh.Noise(p, 90f));
        });
        foreach (float side in DemonHead.Sides)
            sculpt.Hide(DemonHead.Wet, 33, 4, (r, c) =>
            {
                float edge = Wide(r, side), rag = Flesh.Noise(V(r * 26f, side * 3f, 1f), 1f) * Mathf.Sin(r * Mathf.PI);
                return On(r, side * (edge + Mathf.Lerp(0.022f, -0.004f - 0.014f * rag, c)), Mathf.Lerp(-0.006f, 0.016f + 0.028f * rag, Mathf.Sqrt(c)));
            }, (p, n, r, c) => Color.Lerp(DemonHead.Meat * 0.8f, Marrow, c) * (0.5f + 0.8f * Flesh.Noise(p, 80f)), side > 0f);
        // Strings from one side to the other.
        for (int i = 0; i < 9; i++)
        {
            float t = 0.14f + i * 0.085f, sag = 0.012f + 0.02f * Flesh.Noise(V(i, 0f, 0f), 3.3f);
            sculpt.Cord(DemonHead.Wet, 9, 5, u => On(t + 0.03f * Mathf.Sin(i * 2.4f) * (u - 0.5f), Mathf.Lerp(-Wide(t, -1f), Wide(t, 1f), u), 0.014f) - V(0f, sag * 4f * u * (1f - u), 0f), (r, c) => 0.0022f * (0.45f + 2f * (r - 0.5f) * (r - 0.5f) * 2f), Vector3.forward, (p, n, r, c) => Color.Lerp(Marrow, Pale * 0.6f, 0.25f));
        }
        return sculpt;
    }

    // Two broken ends in the wrong place, down from the elbow along the upper arm.
    public static Sculpt Splinter()
    {
        var sculpt = new Sculpt();
        foreach (float side in DemonHead.Sides)
        {
            float length = side > 0f ? 0.13f : 0.085f;
            sculpt.Cord(Bone, 14, 8, t => V(side * 0.011f, 0.05f - t * (length + 0.05f), 0.012f * side + 0.012f * t), (r, c) =>
            {
                float jag = 0.62f + 0.34f * Flesh.Noise(V(Mathf.Cos(c * 6.283f) * 2f, Mathf.Sin(c * 6.283f) * 2f, side), 1.1f);
                return 0.0135f * (1f - Flesh.Step(jag, jag + 0.22f, r) * 0.93f);
            }, Vector3.forward, (p, n, r, c) => Color.Lerp(Marrow, Color.Lerp(Pale, Marrow, 0.7f * Flesh.Step(0.5f, 0.7f, Flesh.Noise(p, 60f))), Flesh.Step(0.4f, 0.6f, r)));
        }
        sculpt.Hide(DemonHead.Wet, 4, 17, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, rag = Flesh.Noise(V(Mathf.Cos(a) * 3f, Mathf.Sin(a) * 3f, 1f), 1f), far = Mathf.Lerp(0.045f, 0.026f + 0.012f * rag, r);
            return V(Mathf.Cos(a) * far, 0.02f - r * (0.03f + 0.05f * rag), Mathf.Sin(a) * far);
        }, (p, n, r, c) => Color.Lerp(DemonHead.Meat, DemonHead.Blood, r) * (0.5f + 0.8f * Flesh.Noise(p, 90f)));
        return sculpt;
    }

    // One drop that flies, along z.
    public static Sculpt Blob()
    {
        var sculpt = new Sculpt();
        sculpt.Cord(DemonHead.Wet, 7, 7, t => V(0f, 0f, Mathf.Lerp(-0.012f, 0.009f, t)), (r, c) => 0.0062f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.03f, 0.97f, r), 1.6f)), Vector3.up, (p, n, r, c) => Flesh.Of("#4a0504"));
        return sculpt;
    }

    // One piece of his painted face.
    public static Sculpt Chip()
    {
        var sculpt = new Sculpt();
        Color wood = Flesh.Of("#a89e85"), inside = Flesh.Of("#57492f");
        foreach (bool isFront in new[] { true, false })
            sculpt.Hide(DemonHead.Dry, 3, 8, (r, c) =>
            {
                float a = c * 2f * Mathf.PI, far = 0.017f * r * (0.7f + 0.6f * Flesh.Noise(V(Mathf.Cos(a) * 2f, Mathf.Sin(a) * 2f, 0f), 1f));
                return V(Mathf.Cos(a) * far * 1.3f, Mathf.Sin(a) * far, (isFront ? 0.0025f : -0.0025f) * (1f - r * r));
            }, (p, n, r, c) => isFront ? wood : inside, !isFront);
        return sculpt;
    }

    // A floor of slabs and a wall all around, open above.
    public static Sculpt Place()
    {
        const float wide = 4.2f;
        const int stones = 18;
        var sculpt = new Sculpt();
        for (int x = -5; x <= 5; x++)
            for (int z = -5; z <= 5; z++)
            {
                Vector3 at = V(x * 0.85f + z % 2 * 0.42f, 0f, z * 0.85f);
                if (at.magnitude > wide) continue;
                float own = Flesh.Noise(at, 3.1f);
                sculpt.Box(Stone.Times(0.6f + 0.6f * own), at + V(0f, -0.06f - 0.012f * own, 0f), V(0.417f, 0.06f, 0.417f), 0.008f, Quaternion.Euler(own * 1.2f - 0.6f, 0f, 0.8f * own - 0.4f), 1);
            }
        for (int row = 0; row < 7; row++)
            for (int i = 0; i < stones; i++)
            {
                float turn = (i + 0.5f * (row % 2)) * 360f / stones, own = Flesh.Noise(V(i, row, 2f), 1.7f), far = wide + 0.1f - 0.05f * own;
                sculpt.Box(Wall.Times(0.5f + 0.8f * own), Quaternion.Euler(0f, turn, 0f) * V(0f, 0.23f + row * 0.48f, far), V(0.725f, 0.23f, 0.12f), 0.02f, Quaternion.Euler(0f, turn, 0f), 1);
            }
        return sculpt;
    }
}
