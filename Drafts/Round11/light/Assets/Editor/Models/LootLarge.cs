using System.Linq;
using UnityEngine;

// What takes both arms.
public static partial class LootModels
{
    // Sits with its knees drawn up, as it was found. Wire holds it together, with a loop to hang it on. 50 x 120 x 40 cm.
    public static GameObject Skeleton()
    {
        var s = new Sculpt();
        Paint wire = Iron;
        // The pelvis on the floor, the back a little bent, the head on one side.
        Vector3 hips = V(0f, 0.1f, -0.09f), neck = V(0.012f, 0.79f, -0.06f), head = V(0.035f, 0.925f, -0.03f);
        foreach (float side in Sides)
        {
            Egg(s, Bone, hips + V(side * 0.075f, 0.025f, 0.005f), V(0.062f, 0.078f, 0.026f), Quaternion.Euler(14f, side * 32f, side * -24f), 5, 7);
            Lean.Cord(s, Bone, 0.013f, 4, hips + V(side * 0.07f, -0.03f, 0.02f), hips + V(side * 0.045f, -0.086f, 0.035f), hips + V(side * 0.02f, -0.045f, 0.075f), hips + V(0f, -0.03f, 0.08f));
        }
        Egg(s, Bone, hips + V(0f, 0.02f, -0.022f), V(0.042f, 0.06f, 0.02f), null, 4, 6);
        Vector3 Spine(float t) => Vector3.Lerp(hips + V(0f, 0.04f, -0.01f), neck, t) + V(0f, 0f, -0.062f * Mathf.Sin(t * Mathf.PI));
        // Thirteen bones in one cord: thick, thin, thick.
        Lean.Cord(s, Bone, Enumerable.Range(0, 27).Select(i => Spine(i / 26f)).ToArray(), t => (Mathf.RoundToInt(t * 26f) % 2 == 0 ? 0.0215f : 0.0125f) * (1.15f - 0.4f * t), 4);
        for (int i = 0; i < 8; i++)
        {
            float t = 0.93f - i * 0.075f, wide = new[] { 0.07f, 0.1f, 0.12f, 0.132f, 0.138f, 0.138f, 0.13f, 0.115f }[i], end = i < 6 ? 0.95f : 0.6f;
            foreach (float side in Sides)
            {
                // One is broken off short.
                float stops = i == 4 && side > 0f ? 0.42f : end;
                Lean.Cord(s, Bone, Enumerable.Range(0, i < 6 ? 6 : 4).Select(k =>
                {
                    float a = k / (i < 6 ? 5f : 3f) * stops * Mathf.PI;
                    return Spine(t) + V(side * Mathf.Sin(a) * wide, -0.055f * (1f - Mathf.Cos(a)) + 0.015f * Mathf.Sin(a), (1f - Mathf.Cos(a)) * (0.062f + wide * 0.28f));
                }).ToArray(), u => 0.0086f - 0.002f * u, 3);
            }
        }
        Vector3 Breast(float t) => Vector3.Lerp(V(0.01f, 0.69f, 0.055f), V(0.004f, 0.5f, 0.085f), t);
        Block(s, Bone, Breast(0.12f), V(0.024f, 0.026f, 0.006f), Quaternion.Euler(-8f, 0f, 0f));
        Block(s, Bone, Breast(0.6f), V(0.015f, 0.062f, 0.005f), Quaternion.Euler(-8f, 0f, 0f));
        foreach (float side in Sides)
        {
            bool isLeft = side < 0f;
            Vector3 shoulder = V(0.01f + side * 0.172f, isLeft ? 0.735f : 0.705f, -0.055f), elbow = V(side * 0.222f, isLeft ? 0.455f : 0.43f, isLeft ? -0.02f : 0.01f), wrist = isLeft ? V(-0.1f, 0.44f, 0.185f) : V(0.215f, 0.185f, 0.09f);
            Lean.Cord(s, Bone, 0.0085f, 4, Breast(0f) + V(side * 0.016f, 0.018f, 0f), V(side * 0.1f, 0.74f, 0.012f), shoulder + V(0f, 0.018f, 0f));
            Egg(s, Bone, Spine(0.82f) + V(side * 0.088f, -0.02f, -0.022f), V(0.046f, 0.075f, 0.007f), Quaternion.Euler(8f, side * 18f, side * 12f), 4, 6);
            Long(s, shoulder, elbow, 0.0125f);
            Vector3 apart = Vector3.Cross(wrist - elbow, Vector3.up).normalized * 0.012f;
            Long(s, elbow + apart, wrist + apart * 0.7f, 0.0085f, 3);
            Long(s, elbow - apart, wrist - apart * 0.7f, 0.0075f, 3);
            // One hand holds on to the knee, the other one lies open.
            Vector3 along = isLeft ? V(0.55f, 0.12f, 0.35f).normalized : V(-0.1f, -0.75f, 0.6f).normalized, across = Vector3.Cross(along, isLeft ? Vector3.up : Vector3.right).normalized, curl = Vector3.Cross(across, along);
            Egg(s, Bone, wrist + along * 0.012f, V(0.021f, 0.013f, 0.017f), null, 4, 6);
            for (int f = 0; f < 5; f++)
            {
                float spread = (f - 2f) * 0.011f, length = new[] { 0.058f, 0.082f, 0.09f, 0.084f, 0.066f }[f];
                Vector3 root = wrist + along * 0.016f + across * spread * 0.6f, knuckle = root + along * length + across * spread;
                Lean.Cord(s, Bone, new[] { root, knuckle, knuckle + (along * 0.8f - curl * 0.6f * (isLeft ? 1f : -1f)).normalized * length * 0.5f, knuckle + (along * 0.3f - curl * (isLeft ? 1f : -1f)).normalized * length * 0.75f }, u => u > 0.99f ? 0f : 0.0058f, 3);
            }
            Vector3 hip = hips + V(side * 0.098f, 0f, 0.01f), knee = V(side * 0.135f, 0.46f, isLeft ? 0.145f : 0.125f), ankle = V(side * (isLeft ? 0.115f : 0.15f), 0.055f, 0.105f);
            Long(s, hip, knee, 0.0165f);
            Egg(s, Bone, knee + V(0f, 0.008f, 0.022f), V(0.021f, 0.024f, 0.011f), null, 4, 6);
            Long(s, knee + V(0f, -0.012f, 0f), ankle, 0.0145f);
            Long(s, knee + V(side * 0.02f, -0.045f, -0.008f), ankle + V(side * 0.022f, 0f, -0.004f), 0.0062f, 3);
            Egg(s, Bone, ankle + V(0f, -0.03f, -0.028f), V(0.019f, 0.022f, 0.03f), null, 4, 6);
            for (int f = 0; f < 5; f++) Lean.Cord(s, Bone, new[] { ankle + V(0f, -0.012f, 0.01f), ankle + V(side * (f - 1.5f) * 0.0085f, -0.03f, 0.055f), ankle + V(side * (f - 1.5f) * 0.0125f, -0.046f, 0.1f - f * 0.006f) }, u => 0.0085f - 0.0045f * u, 3);
            foreach (Vector3 joint in new[] { elbow, knee, shoulder }) Lean.Cord(s, wire, Circle(joint, V(0.021f, 0.004f, 0f), V(0f, 0.006f, 0.021f), 5), _ => 0.0018f, 3);
        }

        Quaternion look = Quaternion.Euler(10f, -8f, -15f);
        Vector3 At(float x, float y, float z) => head + look * V(x, y, z);
        Egg(s, Bone, At(0f, 0.035f, -0.014f), V(0.074f, 0.077f, 0.092f), look, 8, 12);
        Egg(s, Bone, At(0f, -0.018f, 0.036f), V(0.05f, 0.052f, 0.042f), look, 6, 10);
        foreach (float side in Sides)
        {
            Egg(s, Hollow, At(side * 0.0265f, 0.004f, 0.066f), V(0.0185f, 0.0175f, 0.015f), look, 4, 9);
            Lean.Cord(s, Bone, 0.0068f, 4, At(side * 0.049f, -0.01f, 0.056f), At(side * 0.063f, -0.014f, 0.03f), At(side * 0.068f, -0.008f, 0f));
            Lean.Cord(s, Bone, 0.008f, 4, At(side * 0.008f, 0.021f, 0.079f), At(side * 0.03f, 0.0245f, 0.076f), At(side * 0.05f, 0.013f, 0.058f));
        }
        s.Prism(Hollow, At(0f, -0.032f, 0.0745f), P(0.0105f, 0.004f), At(0f, -0.032f, 0.0745f) + V(0f, 0.022f, 0f), P(0.003f, 0.004f), look);
        // The jaw hangs open, a little askew.
        Quaternion jaw = look * Quaternion.Euler(21f, 0f, 5f);
        Vector3 hinge = At(0f, -0.028f, 0.006f);
        Lean.Cord(s, Bone, new[] { hinge + jaw * V(-0.056f, 0f, 0f), hinge + jaw * V(-0.05f, -0.042f, 0.012f), hinge + jaw * V(-0.028f, -0.056f, 0.052f), hinge + jaw * V(0f, -0.058f, 0.066f), hinge + jaw * V(0.028f, -0.056f, 0.052f), hinge + jaw * V(0.05f, -0.042f, 0.012f), hinge + jaw * V(0.056f, 0f, 0f) }, t => 0.0095f, 4);
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.Lerp(-62f, 62f, i / 8f) * Mathf.Deg2Rad;
            Tooth(s, Bone.Times(0.8f), At(Mathf.Sin(a) * 0.036f, -0.067f, 0.034f + Mathf.Cos(a) * 0.041f), V(0.0038f, 0.0075f, 0.0028f), look * Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f));
            if (i != 3 && i != 6) Tooth(s, Bone.Times(0.75f), hinge + jaw * V(Mathf.Sin(a) * 0.034f, -0.045f, 0.024f + Mathf.Cos(a) * 0.041f), V(0.0033f, 0.0068f, 0.0028f), jaw * Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f));
        }
        // The wire out of the top of the skull, bent into a loop.
        Lean.Cord(s, wire, new[] { At(0f, 0.1f, -0.014f), At(0f, 0.15f, -0.01f), V(0.055f, 1.105f, -0.03f), V(0.075f, 1.135f, -0.03f), V(0.06f, 1.165f, -0.03f), V(0.035f, 1.155f, -0.03f), V(0.036f, 1.12f, -0.03f), V(0.052f, 1.1f, -0.03f) }, _ => 0.0028f, 3);
        Flake(s, 0, "#4b3a22", 0.42f, 13f);
        return Save(Good.Skeleton, s, 0.55f);
    }

    // Two sides and an edge in front, all that anybody sees of it.
    static void Tooth(Sculpt s, Paint paint, Vector3 middle, Vector3 half, Quaternion turn)
    {
        foreach (float side in Sides)
        {
            Vector3 normal = turn * V(side * 0.5f, 0f, 1f).normalized;
            int a = s.Add(middle + turn * V(0f, -half.y, half.z), normal, paint), b = s.Add(middle + turn * V(0f, half.y, half.z), normal, paint), c = s.Add(middle + turn * V(side * half.x, half.y, -half.z * 0.5f), normal, paint), d = s.Add(middle + turn * V(side * half.x, -half.y, -half.z * 0.5f), normal, paint);
            s.Triangle(a, b, c);
            s.Triangle(a, c, d);
        }
    }

    // For somebody who was important for one evening. 55 x 110 x 55 cm.
    public static GameObject GoldChair()
    {
        var s = new Sculpt();
        Paint velvet = Paint.Of("#3d0f10", 0.04f).Worn(Pattern.Cloth, 0.45f, 3f), stuffing = Paint.Of("#6d5f42", 0.04f);
        const float Seat = 0.43f, Back = -0.225f;
        int gilt = s.Count;
        foreach (float side in Sides)
        {
            // Bent legs in front, straight ones behind that go on into the back.
            Rod(s, Gold, new[] { V(side * 0.222f, Seat - 0.03f, 0.215f), V(side * 0.243f, 0.3f, 0.238f), V(side * 0.222f, 0.14f, 0.218f), V(side * 0.232f, 0.035f, 0.232f), V(side * 0.24f, 0.012f, 0.248f) }, t => new[] { 0.031f, 0.033f, 0.019f, 0.016f, 0.021f }[Mathf.RoundToInt(t * 4f)], 8);
            Rod(s, Gold, new[] { V(side * 0.205f, 0.014f, Back - 0.03f), V(side * 0.21f, 0.2f, Back - 0.008f), V(side * 0.215f, Seat, Back), V(side * 0.222f, 0.62f, Back - 0.008f), V(side * 0.226f, 0.82f, Back - 0.024f), V(side * 0.2f, 0.95f, Back - 0.035f), V(side * 0.13f, 1.01f, Back - 0.04f), V(side * 0.05f, 1.035f, Back - 0.042f), V(0f, 1.03f, Back - 0.042f) }, t => 0.021f + 0.004f * Mathf.Sin(t * 9f), 8);
            Block(s, Gold, V(side * 0.232f, Seat - 0.028f, 0f), V(0.02f, 0.032f, 0.2f));
            // A leaf on each knee, and a shoulder that curls.
            for (int i = -1; i < 2; i++) Egg(s, Gold, V(side * 0.262f, 0.325f - Mathf.Abs(i) * 0.012f, 0.262f) + V(i * 0.013f, 0f, i * -side * 0.013f), V(0.0095f, 0.036f, 0.0095f), Quaternion.Euler(14f, 0f, i * 20f), 5, 6);
            Rod(s, Gold, new[] { V(side * 0.205f, 0.93f, Back - 0.032f), V(side * 0.247f, 0.965f, Back - 0.032f), V(side * 0.25f, 1.005f, Back - 0.032f), V(side * 0.222f, 1.012f, Back - 0.032f), V(side * 0.218f, 0.985f, Back - 0.03f) }, t => 0.016f - 0.008f * t, 6);
        }
        foreach (float z in Sides) Block(s, Gold, V(0f, Seat - 0.028f, z * 0.215f), V(0.215f, 0.032f, 0.02f));
        s.Prism(Gold, V(0f, 0.52f, Back + 0.002f), P(0.2f, 0.014f), V(0f, 0.56f, Back), P(0.2f, 0.014f));
        // The crown on top, with one point gone.
        for (int i = -2; i < 3; i++) if (i != 1) Egg(s, Gold, V(i * 0.027f, 1.05f - Mathf.Abs(i) * 0.009f, Back - 0.04f), V(0.0125f, 0.044f - Mathf.Abs(i) * 0.007f, 0.012f), Quaternion.Euler(0f, 0f, i * -19f), 6, 7);
        Egg(s, Gold, V(0f, 1.018f, Back - 0.024f), V(0.034f, 0.022f, 0.016f), null, 6, 9);
        // Chipped down to the wood, most of all where hands and shoes were.
        Flake(s, gilt, "#241610", 0.5f, 14f);

        // The seat has sunk in under somebody.
        s.Sheet(velvet, (r, c) =>
        {
            float x = c * 2f - 1f, z = r * 2f - 1f, edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)), dent = Mathf.Exp(-(x * x + (z + 0.15f) * (z + 0.15f)) * 2.2f);
            return (V(x * 0.216f, Seat + 0.05f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(edge, 5f))) - 0.034f * dent, z * 0.216f), V(x * 0.5f * edge, 1f, z * 0.5f * edge).normalized);
        }, 11, 11);
        s.Sheet(velvet, (r, c) =>
        {
            float x = c * 2f - 1f, top = Mathf.Lerp(0.935f, 1.0f, Mathf.Sqrt(Mathf.Max(0f, 1f - x * x))), y = Mathf.Lerp(0.555f, top, r), round = (1f - Mathf.Pow(Mathf.Abs(x), 4f)) * (1f - Mathf.Pow(Mathf.Abs(r * 2f - 1f), 4f));
            return (V(x * 0.205f, y, Back - 0.02f * r + 0.034f * round - 0.008f), V(x * 0.45f, (r - 0.5f) * 0.5f, 1f).normalized);
        }, 9, 9);
        s.Prism(velvet.Times(0.6f), V(0f, 0.55f, Back - 0.02f), P(0.2f, 0.004f), V(0f, 0.95f, Back - 0.04f), P(0.185f, 0.004f));
        // Torn open: what comes out of it is not only horsehair.
        Vector3 On(float x, float y) => V(x, y, Back + 0.034f - 0.02f * (y - 0.555f) / 0.42f);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.09f + i * 0.036f;
            Stroke(s, Hollow, On(x, 0.9f - i % 2 * 0.03f), On(x - 0.035f, 0.63f + i * 0.02f), Vector3.forward, 0.0065f);
            Stroke(s, stuffing, On(x - 0.008f, 0.85f - i % 2 * 0.03f) + V(0f, 0f, 0.0015f), On(x - 0.026f, 0.69f + i * 0.02f) + V(0f, 0f, 0.0015f), Vector3.forward, 0.0032f);
        }
        Egg(s, stuffing, V(0.13f, Seat + 0.03f, 0.2f), V(0.034f, 0.017f, 0.024f), Quaternion.Euler(20f, 15f, 0f), 5, 8);
        return Save(Good.GoldChair, s, 0.42f);
    }

    // Its hands go the wrong way. 40 x 130 x 30 cm.
    public static GameObject GoldClock()
    {
        var model = new Model(Goods.Of(Good.GoldClock).Name);
        var s = new Sculpt();
        Paint dial = Paint.Of("#8d8263", 0.15f);
        void Step(float low, float high, float wide, float deep, float topWide, float topDeep) => s.Prism(Gold, V(0f, low, 0f), P(wide, deep), V(0f, high, 0f), P(topWide, topDeep));
        foreach (float x in Sides) foreach (float z in Sides) Egg(s, Gold, V(x * 0.16f, 0.022f, z * 0.112f), V(0.026f, 0.022f, 0.026f), null, 5, 8);
        Step(0.036f, 0.07f, 0.198f, 0.147f, 0.198f, 0.147f);
        Step(0.07f, 0.09f, 0.19f, 0.14f, 0.165f, 0.118f);
        Step(0.09f, 0.29f, 0.165f, 0.118f, 0.165f, 0.118f);
        Step(0.29f, 0.32f, 0.178f, 0.13f, 0.13f, 0.09f);
        Step(0.32f, 0.79f, 0.122f, 0.085f, 0.122f, 0.085f);
        Step(0.79f, 0.83f, 0.13f, 0.09f, 0.182f, 0.132f);
        Step(0.83f, 1.12f, 0.17f, 0.115f, 0.17f, 0.115f);
        Step(1.12f, 1.145f, 0.19f, 0.135f, 0.19f, 0.135f);
        Step(1.145f, 1.19f, 0.165f, 0.115f, 0.085f, 0.07f);
        // The door with the weights behind it. It is dark in there, and something hangs in front of them.
        Block(s, Hollow, V(0f, 0.555f, 0.0855f), V(0.082f, 0.185f, 0.0012f));
        foreach (float x in Sides) Block(s, Gold, V(x * 0.09f, 0.555f, 0.089f), V(0.009f, 0.2f, 0.006f));
        foreach (float y in Sides) Block(s, Gold, V(0f, 0.555f + y * 0.193f, 0.089f), V(0.09f, 0.009f, 0.006f));
        Rod(s, Brass, 0.0035f, 5, V(0.004f, 0.735f, 0.0885f), V(0.021f, 0.49f, 0.0885f));
        s.Lathe(Brass, V(0.024f, 0.46f, 0.0875f), Vector3.forward, 14, P(0.036f, 0f), P(0.034f, 0.004f), P(0f, 0.006f));
        foreach (float x in new[] { -0.045f, 0.058f }) Rod(s, Iron, 0.011f, 6, V(x, 0.43f + x, 0.084f), V(x, 0.52f + x, 0.084f));
        // Columns, one of them gone below the middle.
        foreach (float side in Sides)
        {
            Vector3 foot = V(side * 0.152f, side < 0f ? 0.832f : 0.95f, 0.128f), top = V(side * 0.152f, 1.12f, 0.128f);
            Rod(s, Gold, new[] { foot, Vector3.Lerp(foot, top, 0.2f), Vector3.Lerp(foot, top, 0.8f), top }, t => 0.0125f + (t < 0.1f || t > 0.9f ? 0.004f : 0f), 7);
            for (int i = 0; i < 4; i++) Egg(s, Gold, V(side * (0.03f + i * 0.026f), 0.19f + 0.022f * Mathf.Sin(i * 1.3f), 0.12f), V(0.02f, 0.009f, 0.0075f), Quaternion.Euler(0f, 0f, side * (30f - i * 26f)), 4, 6);
            Egg(s, Gold, V(side * 0.155f, 1.168f, 0.1f), V(0.018f, 0.026f, 0.018f), null, 6, 8);
        }
        Egg(s, Gold, V(0f, 0.19f, 0.12f), V(0.024f, 0.03f, 0.011f), null, 6, 9);
        // On top something with wings that has lost its head.
        Egg(s, Gold, V(0f, 1.225f, 0f), V(0.03f, 0.046f, 0.026f), null, 6, 9);
        s.Lathe(Gold, V(0.002f, 1.262f, 0f), V(0.14f, 1f, 0.1f), 8, P(0.013f, 0f), P(0.012f, 0.014f), P(0f, 0.011f));
        foreach (float side in Sides) for (int i = 0; i < 4; i++) Egg(s, Gold, V(side * (0.045f + i * 0.017f), 1.232f + i * 0.007f, -0.008f), V(0.012f, 0.042f - i * 0.005f, 0.006f), Quaternion.Euler(0f, 0f, side * (-38f - i * 11f)), 5, 6);
        Flake(s, 0, "#22150f", 0.46f, 12f);

        Vector3 middle = V(0f, 0.975f, 0.115f);
        s.Lathe(dial, middle, Vector3.forward, 26, P(0.122f, 0.001f), P(0.05f, 0.003f), P(0f, 0.004f));
        Rod(s, Gold, Circle(middle + V(0f, 0f, 0.004f), V(0.124f, 0f, 0f), V(0f, 0.124f, 0f), 24), _ => 0.0085f, 5);
        for (int i = 0; i < 12; i++)
        {
            // As many strokes as the hour, up to four.
            Quaternion way = Quaternion.Euler(0f, 0f, i * 30f);
            int strokes = i == 0 ? 4 : (i - 1) % 4 + 1;
            for (int k = 0; k < strokes; k++) Stroke(s, Hollow, middle + way * V((k - (strokes - 1) / 2f) * 0.0075f, 0.112f, 0.0045f), middle + way * V((k - (strokes - 1) / 2f) * 0.0065f, 0.085f, 0.0045f), Vector3.forward, 0.0021f);
        }
        // Cracks from where a fist landed.
        for (int i = 0; i < 6; i++) Stroke(s, Hollow, middle + V(0.045f, -0.04f, 0.005f), middle + V(0.045f, -0.04f, 0.005f) + Quaternion.Euler(0f, 0f, i * 61f + 13f) * V(0.034f + i % 3 * 0.013f, 0f, 0f), Vector3.forward, 0.0011f);
        Soil(s, 0, 0.42f);
        model.Part("Body", null, Vector3.zero, s);

        Transform Hand(string name, float length, float wide, float z)
        {
            var hand = new Sculpt();
            hand.Prism(Black, V(0f, -length * 0.18f, 0f), P(wide * 0.6f, 0.0012f), V(0f, length * 0.8f, 0f), P(wide, 0.0012f));
            hand.Prism(Black, V(0f, length * 0.78f, 0f), P(wide * 1.9f, 0.0012f), V(0f, length, 0f), P(0.0006f, 0.0012f));
            hand.Lathe(Brass, V(0f, 0f, -0.002f), Vector3.forward, 8, P(0.009f, 0f), P(0.008f, 0.004f), P(0f, 0.005f));
            return model.Part(name, null, middle + V(0f, 0f, z), hand);
        }
        var back = model.Root.AddComponent<BackwardHands>();
        (back.Hours, back.Minutes) = (Hand("Hours", 0.062f, 0.0042f, 0.007f), Hand("Minutes", 0.1f, 0.003f, 0.0115f));
        return model.Save();
    }

    // He had it made himself, and it is not finished: every year the smile is a little wider. 35 x 60 x 30 cm.
    public static GameObject Bust()
    {
        var s = new Sculpt();
        Paint stone = Paint.Of("#1d1b1c", 0.2f).Worn(Pattern.Stone, 0.55f, 5f), tooth = Paint.Of("#55504a", 0.2f), scar = Paint.Of("#6a625a", 0.05f);
        s.Lathe(stone, Vector3.zero, Vector3.up, 16, P(0f, 0f), P(0.105f, 0f), P(0.105f, 0.022f), P(0.085f, 0.032f), P(0.06f, 0.05f), P(0.056f, 0.074f), P(0.075f, 0.09f), P(0.075f, 0.105f), P(0f, 0.106f));
        // The chest is cut off below, and the coat has a collar.
        s.Sheet(stone, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = new[] { 0.055f, 0.125f, 0.168f, 0.17f, 0.145f, 0.08f, 0.05f, 0.046f }[Mathf.RoundToInt(r * 7f)], deep = new[] { 0.05f, 0.085f, 0.105f, 0.108f, 0.095f, 0.07f, 0.05f, 0.048f }[Mathf.RoundToInt(r * 7f)], y = new[] { 0.095f, 0.115f, 0.165f, 0.215f, 0.25f, 0.278f, 0.305f, 0.37f }[Mathf.RoundToInt(r * 7f)];
            return (V(Mathf.Cos(a) * wide, y, Mathf.Sin(a) * deep - 0.005f), V(Mathf.Cos(a), r < 0.3f ? -0.6f : r < 0.8f ? 0.75f : 0.1f, Mathf.Sin(a)).normalized);
        }, 8, 19);
        foreach (float side in Sides)
        {
            Rod(s, stone, new[] { V(side * 0.012f, 0.145f, 0.098f), V(side * 0.052f, 0.225f, 0.103f), V(side * 0.078f, 0.285f, 0.062f), V(side * 0.066f, 0.318f, 0f), V(0f, 0.325f, -0.055f) }, t => 0.0165f, 5);
            Egg(s, stone, V(side * 0.026f, 0.294f, 0.074f), V(0.026f, 0.014f, 0.012f), Quaternion.Euler(0f, 0f, side * -14f), 5, 7);
        }
        Vector3 head = V(0f, 0.462f, 0.008f);
        Quaternion look = Quaternion.Euler(7f, 0f, 9f);
        Vector3 At(float x, float y, float z) => head + look * V(x, y, z);
        // Of a long egg: narrow below, and the cheeks pushed up by the mouth.
        Vector3 Face(float x, float y, float lift)
        {
            float w = Mathf.Lerp(0.062f, 0.079f, Mathf.Clamp01((y + 0.1f) / 0.12f)), z = 0.09f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (w * w) - y * y / 0.0154f));
            return At(x, y, z + lift);
        }
        s.Sheet(stone, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI, a = c * 2f * Mathf.PI, y = Mathf.Sin(up) * 0.124f, w = Mathf.Lerp(0.062f, 0.079f, Mathf.Clamp01((y + 0.1f) / 0.12f));
            Vector3 n = V(Mathf.Cos(up) * Mathf.Cos(a), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(a));
            return (At(n.x * w, y, n.z * 0.09f), look * V(n.x / w, n.y / 0.124f, n.z / 0.09f).normalized);
        }, 12, 21);
        // Combed flat, with a line that is high in front and low in the neck.
        s.Sheet(stone.Times(0.55f), (r, c) =>
        {
            float a = c * 2f * Mathf.PI, front = Mathf.Sin(a), up = Mathf.Lerp(Mathf.Lerp(-0.25f, 0.72f, Mathf.Clamp01(front * 1.6f + 0.55f)), Mathf.PI / 2f, r);
            Vector3 n = V(Mathf.Cos(up) * Mathf.Cos(a), Mathf.Sin(up), Mathf.Cos(up) * front);
            return (At(n.x * 0.085f, n.y * 0.13f, n.z * 0.0965f), look * n);
        }, 5, 17);
        foreach (float side in Sides)
        {
            Egg(s, stone, At(side * 0.079f, -0.002f, -0.006f), V(0.0085f, 0.025f, 0.015f), look, 5, 7);
            // Deep holes for eyes, with a point of stone left in them that looks at you.
            Egg(s, Hollow, Face(side * 0.029f, 0.022f, -0.003f), V(0.0165f, 0.0105f, 0.0068f), look * Quaternion.Euler(0f, side * 20f, side * 9f), 6, 9);
            Egg(s, tooth, Face(side * 0.0275f, 0.0215f, 0.0035f), V(0.0036f, 0.0036f, 0.0022f), look, 4, 6);
            Rod(s, stone, new[] { Face(side * 0.011f, 0.036f, 0.003f), Face(side * 0.031f, 0.043f, 0.004f), Face(side * 0.052f, 0.034f, 0.001f) }, t => 0.0062f - 0.002f * t, 5);
            // The smile was cut further than the face goes.
            Rod(s, Hollow, new[] { Face(side * 0.045f, -0.029f, 0.001f), Face(side * 0.053f, -0.012f, 0.001f), Face(side * 0.056f, 0.004f, 0.0005f) }, t => 0.0024f - 0.0015f * t, 4);
        }
        s.Prism(stone, At(0f, -0.022f, 0.093f), P(0.0135f, 0.0145f), At(0f, -0.022f, 0.093f) + V(0f, 0.058f, 0f), P(0.0055f, 0.005f), look * Quaternion.Euler(-7f, 0f, 0f));
        float Low(float u) => -0.064f + 0.036f * u * u;
        float High(float u) => Low(u) + 0.0245f * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.55f);
        s.Sheet(Hollow, (r, c) => (Face((c * 2f - 1f) * 0.05f, Mathf.Lerp(Low(c * 2f - 1f), High(c * 2f - 1f), r), 0.002f), look * Vector3.forward), 3, 13);
        for (int i = 0; i < 12; i++)
        {
            float u = (i + 0.5f) / 6f - 1f, half = (High(u) - Low(u)) * 0.225f;
            foreach (float row in Sides) Block(s, tooth, Face(u * 0.05f, (High(u) + Low(u)) / 2f + row * half * 1.04f, 0.0022f), V(0.0034f, half * 0.9f, 0.002f), look * Quaternion.Euler(0f, u * 38f, 0f));
        }
        // The chisel slipped, or it was somebody else's.
        Stroke(s, scar, Face(-0.05f, 0.062f, 0.0015f), Face(-0.012f, -0.02f, 0.003f), look * V(-0.3f, 0f, 1f), 0.0017f);
        for (int i = 0; i < 3; i++) Stroke(s, scar, V(0.05f + i * 0.02f, 0.236f - i * 0.004f, 0.107f - i * 0.009f), V(0.034f + i * 0.024f, 0.16f + i * 0.006f, 0.114f - i * 0.01f), Vector3.forward, 0.0018f);
        Block(s, Brass, V(0f, 0.012f, 0.1045f), V(0.04f, 0.0075f, 0.002f));
        return Save(Good.Bust, s, 0.3f);
    }
}
