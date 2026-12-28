using System.Collections.Generic;
using UnityEngine;
using static WoodsLandBark;

// Guests that became trees: loose faces for on a stem, arms across the path, and what lies, reaches and stands at the tree that comes back.
public static class WoodsLandGuests
{
    public static readonly string[] Faces = { "Woods face 1", "Woods face 2", "Woods face 3" }, Arms = { "Woods guest arm 1", "Woods guest arm 2" };
    public const string RingTree = "Woods ring tree", Shoe = "Woods ring shoe", Hand = "Woods ring hand", Standing = "Woods ring guest", Drop = "Woods drop";
    // Metres from the shoulder where an arm breaks.
    public const float Breaks = 0.75f;

    static readonly Color Dried = Flesh.Of("#160605"), Bruise = Flesh.Of("#24100f"), Raw = Flesh.Of("#3c0a07"), Wood = Flesh.Of("#231914");
    static readonly Paint Leather = Paint.Of("#2c1a12", 0.6f).With(Pattern.Leather, "#0c0605", 1f), Sole = Paint.Of("#15100d", 0.3f), Lace = Paint.Of("#4a3f30", 0.1f), Hair = Paint.Of("#0b0807", 0.7f), Nail = Paint.Of("#2b2017", 0.6f),
        Shirt = Paint.Of("#4a443a", 0.45f).With(Pattern.Cloth, "#14100d", 1f), Trousers = Paint.Of("#201c1a", 0.45f).With(Pattern.Cloth, "#0a0807", 1f);

    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static void All()
    {
        for (int i = 0; i < Faces.Length; i++)
        {
            var model = new Model(Faces[i]);
            WoodsLandFace.Put(model, null, Vector3.zero, Quaternion.identity, i, false, 1.9f);
            model.Save();
        }
        for (int i = 0; i < Arms.Length; i++) ArmModel(Arms[i], 71 + i);
        RingTreeModel();
        ShoeModel();
        HandModel();
        StandingModel();
        DropModel();
    }

    // ---- An arm across the path

    // From the shoulder along z, 3.2 metres. Up to the elbow it is wood, and at the end it is a hand with skin.
    static void ArmModel(string name, int seed)
    {
        float sag = seed % 2 == 0 ? 0.22f : -0.1f;
        var path = new[] { V(0f, -0.12f, -0.7f), V(0f, 0.02f, 0.25f), V(0.05f, sag * 0.6f + 0.12f, 0.95f), V(0.12f, sag + 0.16f, 1.45f), V(0.06f, sag * 0.6f + 0.02f, 2.05f), V(-0.04f, -0.12f, 2.6f) };
        float length = 0f;
        for (int i = 1; i < path.Length; i++) length += (path[i] - path[i - 1]).magnitude;
        float cut = (Breaks + 0.7f) / length;
        float Wide(float t) => Mathf.Lerp(0.105f, 0.036f, Mathf.Pow(t, 0.8f)) + 0.11f * Mathf.Exp(-t * 7f) + 0.03f * Flesh.Bell(t - 0.6f, 0.05f) + 0.014f * Flesh.Bell(t - 0.75f, 0.1f);
        var model = new Model(name);
        var stump = new Sculpt();
        Stem(stump, Bark, t => Flesh.Bent(path, t * cut), t => Wide(t * cut), 20, 22, seed, 0.024f, 0f);
        Vector3 at = Flesh.Bent(path, cut), way = Flesh.Bent(path, cut + 0.02f) - Flesh.Bent(path, cut - 0.02f);
        Torn(stump, at, way, Wide(cut) * 0.97f, seed);
        model.Part("Stump", null, Vector3.zero, stump);

        Transform joint = model.Joint("Outer", null, at);
        var outer = new Sculpt();
        Stem(outer, Bark, t => Flesh.Bent(path, Mathf.Lerp(cut, 1f, t)) - at, t => Wide(Mathf.Lerp(cut, 1f, t)), 56, 22, seed, 0.018f, cut * length);
        // The nearer to the hand, the more of the skin is left.
        outer.Shade(0, (p, n, c) => Color.Lerp(c, Pale.Color * (0.7f + 0.5f * Flesh.Noise(p, 30f)), 0.9f * Flesh.Step(1.15f, 1.75f, p.z + 0.5f * (Flesh.Noise(V(p.x, p.y, p.z * 0.4f), 22f) - 0.5f))));
        // Smaller fingers along it, that catch on clothes.
        var random = new System.Random(seed);
        for (int i = 0; i < 6; i++)
        {
            float t = Mathf.Lerp(cut, 0.85f, (i + 0.5f) / 6f), turn = i * 2.4f;
            Vector3 from = Flesh.Bent(path, t) - at, out1 = V(Mathf.Cos(turn), Mathf.Sin(turn), 0.5f).normalized;
            Stick(outer, Twig, new[] { from, from + out1 * 0.16f, from + out1 * 0.3f + V(0f, -0.03f, 0.05f) }, 0.016f, 5, 0.5f);
            Claw(outer, Twig, from + out1 * 0.3f + V(0f, -0.03f, 0.05f), out1, 0.24f, 0.008f, random, 3, 4);
        }
        Torn(outer, Vector3.zero, -way, Wide(cut) * 0.97f, seed + 5);
        model.Part("Arm", joint, Vector3.zero, outer);
        model.Part("Hand", joint, path[path.Length - 1] - at, LongHand(seed), Quaternion.LookRotation(path[path.Length - 1] - path[path.Length - 2], Vector3.up));
        model.Save();
    }

    // Along z from the wrist, palm down: fingers that have a joint too many.
    public static Sculpt LongHand(int seed)
    {
        var random = new System.Random(seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        Volume hand = new Volume().Limb(V(0f, 0f, -0.06f), V(0f, 0f, 0.03f), 0.037f, 0.034f).Block(V(0f, 0f, 0.085f), V(0.052f, 0.02f, 0.055f), 0.018f, 0.025f);
        var nails = new List<(Vector3 at, Vector3 way)>();
        for (int i = 0; i < 5; i++)
        {
            bool isThumb = i == 4;
            Vector3 at = isThumb ? V(-0.045f, -0.005f, 0.045f) : V(-0.04f + i * 0.027f, 0.003f, 0.135f), way = (isThumb ? V(-0.8f, -0.1f, 0.6f) : V(-0.22f + 0.15f * i, 0.12f, 1f)).normalized;
            float thick = isThumb ? 0.016f : 0.0135f;
            for (int k = 0; k < (isThumb ? 3 : 4); k++)
            {
                Vector3 next = at + way * (R(0.062f, 0.085f) * (i == 1 || i == 2 ? 1.12f : 0.95f));
                hand.Ball(at, Vector3.one * thick * 1.16f, 0.006f).Limb(at, next, thick, thick * 0.84f, 0.006f);
                (at, thick) = (next, thick * 0.86f);
                way = (way + V(R(-0.12f, 0.12f), k == 0 ? -0.35f : -0.62f, 0f)).normalized;
            }
            nails.Add((at, way));
        }
        for (int i = 0; i < 4; i++) hand.Crease(0.007f, -0.004f, V(-0.012f + i * 0.008f, 0.03f, -0.02f), V(-0.04f + i * 0.027f, 0.022f, 0.12f));
        var s = new Sculpt();
        hand.Skin(s, Pale, 0.0095f);
        s.Shade(0, (p, n, c) =>
        {
            float grown = Flesh.Step(0.52f, 0.62f, Flesh.Noise(p, 21f) + 0.25f * Flesh.Step(0.05f, -0.05f, p.z));
            return Color.Lerp(Color.Lerp(c * (0.7f + 0.6f * Flesh.Noise(p, 55f)), Bruise, 0.75f * Flesh.Step(0.2f, 0.42f, p.z)), Wood, grown);
        });
        foreach ((Vector3 at, Vector3 way) in nails) Stick(s, Nail, new[] { at - way * 0.012f + V(0f, 0.004f, 0f), at + way * 0.012f, at + way * 0.03f + V(0f, -0.008f, 0f) }, 0.0075f, 6, 0.1f);
        return s;
    }

    // ---- The tree that comes back

    // Stands left of the path (the path is on +x) and leans over it, forked like somebody with both arms up, and hollow at the foot towards the path.
    static void RingTreeModel()
    {
        var random = new System.Random(5);
        var model = new Model(RingTree);
        const float Low = -0.35f, Fork = 5.2f, Middle = 0.62f;
        Vector3 At(float h) => V(0.55f * Mathf.Pow(Mathf.Max(0f, h) / Fork, 1.7f) - 0.12f * Mathf.Sin(h * 1.1f), h, 0.12f * Mathf.Sin(h * 0.9f));
        float Wide(float h) => 0.88f * (1f - 0.075f * h) + 0.62f * Mathf.Exp(-Mathf.Max(0f, h + 0.2f) * 1.7f) + 0.16f * Flesh.Bell(h - 4.6f, 0.8f);
        var foot = new Sculpt();
        Stem(foot, Bark, t => At(Mathf.Lerp(Low, Fork, t)), t => Wide(Mathf.Lerp(Low, Fork, t)), 72, 104, 3.3f, 0.07f, 0f);
        // The hollow is pushed in, with a swollen edge around it, and red inside.
        float Hollow(Vector3 p) => p.x < 0f ? 9f : new Vector2((p.z - 0.05f) / 0.3f, (p.y - Middle) / 0.52f).magnitude + 0.18f * (Flesh.Noise(p, 7f) - 0.5f);
        foot.Shade(0, (p, n, c) =>
        {
            float h = Hollow(p);
            return Color.Lerp(c, Raw * Mathf.Lerp(0.05f, 1.2f, Flesh.Step(0.55f, 1.05f, h)), Flesh.Step(1.25f, 0.95f, h));
        });
        foot.Reshape(0, foot.Count, (p, n) =>
        {
            float h = Hollow(p), deep = Flesh.Step(1.02f, 0.72f, h);
            Vector3 inward = (At(p.y) - p).normalized;
            return (p + inward * (0.8f * deep - 0.09f * Flesh.Bell(h - 1.18f, 0.2f)), Vector3.Lerp(n, V(n.x, n.y + 0.8f * (Middle - p.y), n.z).normalized, deep));
        });
        model.Part("Stem", null, Vector3.zero, foot);
        var roots = new Sculpt();
        WoodsLandTrees.Roots(roots, random, 0.95f, 9);
        // One goes over the path and into the ground on the other side: everybody remembers it.
        var bow = new[] { V(0.6f, 0.35f, -0.75f), V(1.3f, 0.12f, -1.15f), V(2.3f, 0.035f, -1.25f), V(3.6f, 0.045f, -0.95f), V(4.7f, 0.1f, -1.1f), V(5.6f, -0.12f, -0.8f) };
        Stem(roots, Root, t => Flesh.Bent(bow, t), t => Mathf.Lerp(0.17f, 0.05f, t), 44, 14, 8f, 0.014f, 0f, (0.33f, 0.2f), (0.62f, 0.25f));
        model.Part("Roots", null, Vector3.zero, roots);
        var crown = new Sculpt();
        foreach ((Vector3[] path, float thick, int seed) in new[] { (new[] { At(4.7f), V(1.5f, 6.6f, 0.3f), V(2.3f, 8.8f, 0.9f), V(1.8f, 11f, 1.3f), V(2.6f, 13f, 1.1f) }, 0.52f, 11), (new[] { At(4.7f), V(-0.6f, 6.7f, -0.2f), V(-1.5f, 8.6f, -0.5f), V(-1.2f, 10.6f, -0.9f), V(-2.1f, 12.4f, -1f) }, 0.47f, 12) })
        {
            Stem(crown, Bark, t => Flesh.Bent(path, t), t => thick * Mathf.Lerp(1f, 0.22f, t), 28, 17, seed, 0.045f, 0f, (0.5f, 0.3f));
            Claw(crown, Twig, path[4], path[4] - path[3], 2.6f, 0.09f, random, 5, 4);
            for (int i = 0; i < 5; i++) WoodsLandTrees.FarArm(crown, random, Flesh.Bent(path, 0.35f + 0.14f * i), V(Mathf.Cos(i * 2.2f + seed), 0.15f, Mathf.Sin(i * 2.2f + seed)), 2.9f - 0.3f * i, 0.13f - 0.015f * i);
        }
        model.Part("Crown", null, Vector3.zero, crown);
        // Shut in above the hollow, looking down on whoever comes.
        WoodsLandFace.Put(model, null, V(At(2.15f).x + 0.8f, 2.15f, -0.2f), Quaternion.Euler(14f, 100f, 6f), 1, false, 2.1f);
        model.Save();
    }

    // Toe along z. The roots drank from it.
    static void ShoeModel()
    {
        var model = new Model(Shoe);
        var s = new Sculpt();
        new Volume().Ball(V(0f, 0.045f, 0.085f), V(0.048f, 0.04f, 0.07f)).Limb(V(0f, 0.05f, 0.05f), V(0f, 0.07f, -0.07f), 0.042f, 0.041f, 0.03f).Limb(V(0f, 0.07f, -0.075f), V(0f, 0.125f, -0.082f), 0.041f, 0.044f, 0.02f)
            .CarveLimb(V(0f, 0.09f, -0.07f), V(0.008f, 0.2f, -0.085f), 0.034f, 0.045f, 0.008f).CarveBall(V(0f, 0.115f, -0.02f), V(0.024f, 0.03f, 0.05f), 0.008f)
            .Crease(0.007f, 0.004f, V(-0.05f, 0.05f, 0.04f), V(0f, 0.088f, 0.045f), V(0.05f, 0.05f, 0.04f)).Crease(0.006f, 0.003f, V(-0.05f, 0.05f, 0.055f), V(0f, 0.083f, 0.062f), V(0.05f, 0.05f, 0.055f))
            .Cut(V(0f, 0.012f, 0f), Vector3.down).Skin(s, Leather, 0.0095f);
        s.Shade(0, (p, n, c) => Color.Lerp(c * (0.6f + 0.8f * Flesh.Noise(p, 24f)), Dried, Flesh.Step(0.6f, 0.75f, Flesh.Noise(p, 13f))));
        new Volume().Ball(V(0f, 0.006f, 0.08f), V(0.052f, 0.011f, 0.078f)).Ball(V(0f, 0.004f, -0.07f), V(0.042f, 0.017f, 0.05f), 0.02f).Limb(V(0f, 0.006f, -0.05f), V(0f, 0.006f, 0.05f), 0.0115f, 0.0115f, 0.03f).Skin(s, Sole, 0.012f);
        for (int i = 0; i < 4; i++) s.Tube(Lace, 0.0027f, 5, V(-0.026f, 0.088f + 0.006f * i, 0.022f - i * 0.018f), V(0f, 0.098f + 0.008f * i, 0.026f - i * 0.018f), V(0.026f, 0.09f + 0.006f * i, 0.012f - i * 0.018f));
        s.Tube(Lace, 0.0027f, 5, V(0.02f, 0.11f, -0.035f), V(0.055f, 0.1f, -0.02f), V(0.075f, 0.03f, 0.02f), V(0.105f, 0.004f, 0.03f), V(0.12f, 0.003f, -0.02f));
        for (int k = 0; k < 6; k++)
        {
            int i = k;
            float x = Mathf.Cos(i * 1.05f), z = Mathf.Sin(i * 1.05f);
            var root = new[] { V(0.012f * x, 0.07f, -0.075f + 0.012f * z), V(0.034f * x, 0.128f, -0.078f + 0.034f * z), V(0.055f * x, 0.095f, -0.078f + 0.055f * z), V(0.064f * x, 0.03f, -0.076f + 0.068f * z), V(0.12f * x, 0.006f, -0.07f + 0.14f * z), V(0.22f * x + 0.03f * z, -0.012f, -0.06f + 0.25f * z) };
            Stem(s, Root, t => Flesh.Bent(root, t), t => Mathf.Lerp(0.0075f + 0.001f * (i % 3), 0.003f, t), 18, 6, i, 0.001f, 0f);
        }
        model.Part("Shoe", null, Vector3.zero, s);
        model.Save();
    }

    // Out of the hollow along x: an arm that roots wind around, palm up as if it asks for something.
    static void HandModel()
    {
        var model = new Model(Hand);
        var arm = new Sculpt();
        var path = new[] { V(-0.55f, 0.1f, 0.05f), V(-0.2f, 0.12f, 0f), V(0.12f, 0.03f, 0.02f), V(0.4f, 0.07f, 0f) };
        Stem(arm, Pale, t => Flesh.Bent(path, t), t => Mathf.Lerp(0.058f, 0.031f, t) + 0.012f * Flesh.Bell(t - 0.45f, 0.12f), 36, 24, 4f, 0.004f, 0f);
        arm.Shade(0, (p, n, c) => Color.Lerp(Pale.Color * (0.65f + 0.6f * Flesh.Noise(p, 34f)), Wood, Flesh.Step(0.45f, 0.62f, Flesh.Noise(V(p.x * 0.4f, p.y, p.z), 24f) + 0.5f * Flesh.Step(0.15f, -0.2f, p.x))));
        for (int i = 0; i < 4; i++)
        {
            float off = i * 1.6f, ends = 0.72f + 0.07f * i;
            Vector3 Wind(float t) => Flesh.Bent(path, t * ends) + V(0f, Mathf.Cos(off + t * 7f), Mathf.Sin(off + t * 7f)) * (Mathf.Lerp(0.062f, 0.036f, t) + 0.005f);
            Stem(arm, Root, Wind, t => Mathf.Lerp(0.014f, 0.004f, t), 26, 6, i, 0.002f, 0f);
        }
        model.Part("Arm", null, Vector3.zero, arm);
        Transform wrist = model.Joint("Wrist", null, path[3], Quaternion.FromToRotation(Vector3.down, V(1f, 0.22f, 0f)));
        Sculpt hand = People.Hand(Pale, 1f);
        hand.Shade(0, (p, n, c) => Color.Lerp(c * (0.7f + 0.55f * Flesh.Noise(p, 60f)), Bruise, 0.7f * Flesh.Step(-0.09f, -0.16f, p.y)));
        model.Part("Palm", wrist, Vector3.zero, hand, Quaternion.Euler(0f, 90f, 0f)).localScale = Vector3.one * 1.2f;
        model.Save();
    }

    // ---- Somebody

    // Stands with his face against the tree and his back to who comes: he looks along z. One foot is bare. His head is a joint of its own.
    static void StandingModel()
    {
        var model = new Model(Standing);
        var body = new Sculpt();
        new Volume().Limb(V(0f, 0.95f, 0f), V(0.015f, 1.2f, -0.02f), 0.13f, 0.14f).Limb(V(0.015f, 1.2f, -0.02f), V(0f, 1.42f, -0.015f), 0.145f, 0.115f, 0.06f).Limb(V(-0.135f, 1.41f, 0.01f), V(0.14f, 1.375f, 0.015f), 0.058f, 0.06f, 0.09f).Limb(V(0f, 1.42f, -0.01f), V(0f, 1.53f, 0.01f), 0.075f, 0.058f, 0.05f)
            .Drape(0.86f, 0.35f, 0.02f, 9, 2f).Rumple(1.12f, 0.12f, 0.012f, 0.045f, 1f).Rumple(1.35f, 0.08f, 0.009f, 0.05f, 4f).Fold(p => 0.012f * Flesh.Bell(p.x, 0.02f) * Flesh.Step(0f, -0.08f, p.z))
            .Cut(V(0f, 0.84f, 0f), Vector3.down).Skin(body, Shirt, 0.021f);
        body.Shade(0, (p, n, c) => Color.Lerp(c * (0.5f + 0.8f * Flesh.Noise(p, 9f)), Dried, 0.9f * Flesh.Step(0.52f, 0.66f, Flesh.Noise(p, 5f) + 0.1f * (1.2f - p.y))));
        new Volume().Limb(V(-0.075f, 0.92f, 0f), V(-0.1f, 0.48f, 0.02f), 0.088f, 0.064f).Limb(V(-0.1f, 0.48f, 0.02f), V(-0.11f, 0.09f, -0.01f), 0.062f, 0.058f, 0.02f).Limb(V(0.075f, 0.92f, 0f), V(0.09f, 0.48f, 0.03f), 0.088f, 0.064f, 0.03f).Limb(V(0.09f, 0.48f, 0.03f), V(0.1f, 0.2f, 0f), 0.062f, 0.06f, 0.02f)
            .Rumple(0.47f, 0.1f, 0.013f, 0.04f, 2f).Rumple(0.12f, 0.08f, 0.012f, 0.034f, 5f).Skin(body, Trousers, 0.021f);
        // One shoe is left. The other foot has taken root.
        new Volume().Ball(V(-0.11f, 0.05f, 0.1f), V(0.048f, 0.045f, 0.075f)).Limb(V(-0.11f, 0.06f, 0.05f), V(-0.11f, 0.08f, -0.04f), 0.045f, 0.045f, 0.03f).Cut(V(0f, 0.004f, 0f), Vector3.down).Skin(body, Leather, 0.015f);
        new Volume().Limb(V(0.1f, 0.24f, 0f), V(0.1f, 0.07f, -0.02f), 0.04f, 0.036f).Limb(V(0.1f, 0.055f, -0.02f), V(0.11f, 0.03f, 0.1f), 0.036f, 0.026f, 0.02f).Skin(body, Pale, 0.012f);
        for (int i = 0; i < 6; i++)
        {
            float a = -0.9f + i * 0.45f, x = Mathf.Sin(a), z = Mathf.Cos(a);
            Stem(body, Root, t => V(0.108f + x * (0.02f + 0.55f * t), 0.035f * (1f - t) - 0.03f * t + 0.012f * Mathf.Sin(t * 14f + i), 0.09f + z * (0.01f + 0.5f * t)), t => Mathf.Lerp(0.015f, 0.004f, t), 14, 6, i, 0.002f, 0f);
            Stem(body, Root, t => V(0.105f + 0.042f * Mathf.Cos(a * 2f + t * 5f), 0.04f + 0.36f * t, 0.045f * Mathf.Sin(a * 2f + t * 5f)), t => Mathf.Lerp(0.012f, 0.003f, t), 14, 5, i, 0.001f, 0f);
        }
        // And they climbed on, up his back.
        for (int k = 0; k < 7; k++)
        {
            int i = k;
            Vector3 Climb(float t) => V(Mathf.Lerp(0.1f, -0.12f + 0.045f * i, t) + 0.03f * Mathf.Sin(t * 9f + i * 2f), 0.12f + (1.05f + 0.06f * (i % 3)) * t, -0.075f - 0.085f * Flesh.Step(0.35f, 0.75f, t) + 0.02f * Mathf.Sin(t * 6f + i) + 1.2f * (Mathf.Lerp(0.1f, -0.12f + 0.045f * i, t)) * (Mathf.Lerp(0.1f, -0.12f + 0.045f * i, t)));
            Stem(body, Root, Climb, t => Mathf.Lerp(0.017f, 0.004f, t), 30, 6, i, 0.002f, 0f, (0.4f, 0.4f));
        }
        model.Part("Body", null, Vector3.zero, body);
        foreach (float side in new[] { -1f, 1f })
        {
            var arm = new Sculpt();
            // Too long: they reach past the knee.
            new Volume().Limb(V(side * 0.158f, 1.385f, 0.01f), V(side * 0.215f, 1.02f, -0.03f), 0.054f, 0.044f).Limb(V(side * 0.215f, 1.02f, -0.03f), V(side * 0.225f, 0.78f, 0.01f), 0.044f, 0.05f, 0.02f).Rumple(1.02f, 0.08f, 0.013f, 0.035f, side).Rumple(1.24f, 0.08f, 0.01f, 0.05f, side * 2f)
                .CarveLimb(V(side * 0.225f, 0.82f, 0.005f), V(side * 0.225f, 0.7f, 0.02f), 0.036f, 0.046f, 0.006f).Skin(arm, Shirt.Times(0.85f), 0.017f);
            new Volume().Limb(V(side * 0.23f, 0.9f, -0.01f), V(side * 0.22f, 0.56f, 0.03f), 0.031f, 0.024f).Skin(arm, Pale, 0.013f);
            model.Part("Arm", null, Vector3.zero, arm);
            Sculpt hand = People.Hand(Pale, side);
            hand.Shade(0, (p, n, c) => Color.Lerp(c * (0.6f + 0.6f * Flesh.Noise(p, 50f)), Bruise, 0.85f * Flesh.Step(-0.07f, -0.15f, p.y)));
            model.Part("Palm", null, V(side * 0.22f, 0.56f, 0.03f), hand, Quaternion.Euler(-6f, 0f, 0f)).localScale = V(1.1f, 1.3f, 1.1f);
        }
        Transform neck = model.Joint("Guest head", null, V(0f, 1.6f, 0.02f), Quaternion.Euler(24f, 0f, 4f));
        WoodsLandFace.Put(model, neck, V(0f, 0.09f, 0.06f), Quaternion.identity, 0, true, 1.12f);
        var hair = new Sculpt();
        var random = new System.Random(4);
        for (int i = 0; i < 46; i++)
        {
            // From one ear over the back to the other.
            float a = Mathf.PI + (float)random.NextDouble() * Mathf.PI, up = 0.25f + 0.7f * (float)random.NextDouble(), flat = Mathf.Sqrt(1f - up * up), x = Mathf.Cos(a), z = Mathf.Sin(a);
            Vector3 on = V(x * 0.09f * flat, 0.125f + 0.118f * up, 0.01f + z * 0.11f * flat);
            Stick(hair, Hair, new[] { on, on + V(x * 0.022f, -0.05f, z * 0.02f), on + V(x * 0.026f, -0.14f - 0.05f * (i % 3), z * 0.022f) }, 0.0085f, 3, 0.2f);
        }
        model.Part("Hair", neck, Vector3.zero, hair);
        model.Save();
    }

    // Blood that falls from a stump, one unit long, thick below.
    static void DropModel()
    {
        var model = new Model(Drop);
        var s = new Sculpt();
        s.Lathe(Paint.Of("#3a0504", 0.98f), Vector3.zero, Vector3.up, 7, H(0f, -0.3f), H(0.16f, -0.22f), H(0.2f, -0.05f), H(0.12f, 0.18f), H(0.04f, 0.5f), H(0f, 0.7f));
        model.Part("Drop", null, Vector3.zero, s);
        model.Save();
    }
}
