using System.Linq;
using UnityEngine;
using static LootModels;

// The square ones, and the trolley where they wait.
public static partial class LuggageModels
{
    public const string Trolley = "Porter trolley";

    // ---- For six weeks at sea

    static GameObject CabinTrunk()
    {
        Model m = New(4);
        const float x = 0.325f, z = 0.185f, seam = 0.24f, top = 0.33f;
        // Slats round it, and studs in them.
        void Slats(Sculpt s, float low, float high)
        {
            float middle = (low + high) / 2f, half = (high - low) / 2f;
            foreach (float at in new[] { -0.17f, 0.17f })
                foreach (float face in Sides)
                {
                    s.Box(Slat, V(at, middle, face * (z + 0.006f)), V(0.026f, half - 0.003f, 0.008f), 0.004f, null, 1);
                    foreach (float y in new[] { low + 0.025f, high - 0.025f }) s.Lathe(Brass, V(at, y, face * (z + 0.014f)), V(0f, 0f, face), 5, P(0.008f, 0f), P(0f, 0.005f));
                }
            foreach (float face in Sides) s.Box(Slat, V(face * (x + 0.006f), middle, 0f), V(0.008f, half - 0.003f, 0.024f), 0.004f, null, 1);
        }
        var body = new Sculpt();
        body.Box(Canvas, V(0f, seam / 2f, 0f), V(x, seam / 2f, z), 0.012f, null, 1);
        Flake(body, 0, "#8a7a55", 0.3f, 7f);
        Slats(body, 0.002f, seam - 0.004f);
        Patch(body, Hollow, V(0f, seam + 0.0006f, 0f), Vector3.right, Vector3.back, Vector3.up, Square(x - 0.012f, z - 0.012f));
        foreach (float a in Sides) foreach (float b in Sides) Corner(body, V(a * x, 0f, b * z), V(a, -1f, b), 0.05f);
        foreach (float side in Sides) Handle(body, Strap, V(side * (x + 0.013f), 0.15f, 0f), Vector3.forward, V(side, 0f, 0f), 0.07f, 0.026f, 0.01f);
        Sticker(body, V(-0.05f, 0.14f, z + 0.001f), Vector3.left, Vector3.up, Vector3.forward, 0.05f, Blue, 0, -8f);
        Sticker(body, V(0.08f, 0.09f, z + 0.001f), Vector3.left, Vector3.up, Vector3.forward, 0.042f, Red, 1, 14f);
        Sticker(body, V(0.255f, 0.16f, z + 0.001f), Vector3.left, Vector3.up, Vector3.forward, 0.036f, Green, 2, -20f);
        Sticker(body, V(-0.26f, 0.09f, z + 0.001f), Vector3.left, Vector3.up, Vector3.forward, 0.035f, Red, 2, 5f);
        // Four nails went down the canvas, out of the seam.
        for (int i = 0; i < 4; i++) Stroke(body, Scratch, V(0.07f + i * 0.017f, seam - 0.008f, z + 0.0008f), V(0.066f + i * 0.019f, seam - 0.075f - 0.012f * (i % 3), z + 0.0008f), Vector3.forward, 0.003f);

        var lid = new Sculpt();
        lid.Box(Canvas, V(0f, (seam + top) / 2f + 0.002f, 0f), V(x + 0.002f, (top - seam) / 2f - 0.002f, z + 0.002f), 0.014f, null, 1);
        Flake(lid, 0, "#8a7a55", 0.3f, 7f);
        Slats(lid, seam + 0.004f, top);
        foreach (float at in new[] { -0.17f, 0.17f }) lid.Box(Slat, V(at, top + 0.006f, 0f), V(0.026f, 0.008f, z + 0.01f), 0.004f, null, 1);
        lid.Box(Slat, V(0f, top + 0.005f, 0f), V(x + 0.01f, 0.007f, 0.024f), 0.004f, null, 1);
        foreach (float a in Sides) foreach (float b in Sides) Corner(lid, V(a * (x + 0.002f), top, b * (z + 0.002f)), V(a, 1f, b), 0.045f);
        Handle(lid, Strap, V(0f, top + 0.012f, 0f), Vector3.right, Vector3.up, 0.08f, 0.036f, 0.011f);
        Lock(lid, V(0f, seam + 0.026f, z + 0.002f), Vector3.forward, 0.034f, Brass);
        Sticker(lid, V(0.09f, top + 0.0005f, -0.09f), Vector3.left, Vector3.forward, Vector3.up, 0.045f, Blue, 1, 24f);
        // On its inside: two bolts, for whoever wanted to lock it from in there, and what nails did to the wood.
        foreach (float at in new[] { -0.2f, 0.2f }) lid.Lathe(Iron, V(at, seam - 0.004f, z - 0.085f), Vector3.forward, 6, P(0f, 0f), P(0.007f, 0f), P(0.007f, 0.07f), P(0f, 0.072f));
        for (int i = 0; i < 12; i++) Stroke(lid, Scratch, V(-0.12f + i * 0.021f, seam + 0.0014f, 0.12f - 0.02f * (i % 3)), V(-0.11f + i * 0.02f, seam + 0.0014f, -0.02f + 0.03f * (i % 4)), Vector3.down, 0.003f);
        Soil(lid, 0, 0.6f);
        Hinged(m, lid, V(0f, seam, -z), Quaternion.identity);
        return Done(m, body, 0.7f);
    }

    // ---- Small, and tied up very well

    static GameObject ChildsCase()
    {
        Model m = New(5);
        var s = new Sculpt();
        const float x = 0.245f, high = 0.3f, z = 0.08f, over = 0.0075f;
        s.Box(Fibre, V(0f, high / 2f, -0.022f), V(x, high / 2f, z - 0.024f), 0.018f, null, 1);
        s.Box(Fibre.Times(1.15f), V(0f, high / 2f, 0.059f), V(x + 0.003f, high / 2f, 0.022f), 0.014f, null, 1);
        Flake(s, 0, "#8a6246", 0.32f, 12f);
        foreach (float a in Sides) foreach (float b in Sides) s.Box(Strap, V(a * (x - 0.016f), high / 2f + b * (high / 2f - 0.018f), 0.0605f), V(0.022f, 0.02f, 0.0225f), 0.012f, null, 1);
        // Stars of paper, stuck on by whoever it belonged to.
        for (int i = 0; i < 6; i++)
        {
            Vector2[] star = Enumerable.Range(0, 10).Select(k => P(Mathf.Sin(k * 36f * Mathf.Deg2Rad), Mathf.Cos(k * 36f * Mathf.Deg2Rad)) * (k % 2 == 0 ? 0.026f : 0.0115f)).ToArray();
            Patch(s, i % 2 == 0 ? Label : Red, V(new[] { -0.19f, -0.15f, -0.03f, 0.035f, 0.17f, 0.19f }[i], new[] { 0.08f, 0.21f, 0.07f, 0.215f, 0.075f, 0.2f }[i], 0.0816f), Vector3.right, Vector3.up, Vector3.forward, star);
        }
        foreach (float side in Sides) Lock(s, V(side * 0.165f, high - 0.025f, 0.081f), Vector3.forward, 0.016f, Brass);
        Handle(s, Strap, V(0f, high, 0f), Vector3.right, Vector3.up, 0.055f, 0.045f, 0.009f);
        // The rope: twice over, twice round, much too tight, with the knot of a grown man.
        void Rope(float thick, params Vector3[] path)
        {
            int from = s.Count;
            Rod(s, Cord.Times(1.35f), path, _ => thick, 6);
            s.Shade(from, (p, n, c) => c * (0.75f + 0.35f * Mathf.Abs(Mathf.Sin((p.x + p.y + p.z) * 160f))));
        }
        foreach (float at in new[] { -0.105f, -0.088f, 0.1f }) Rope(over, V(at, over, -z), V(at, high * 0.5f, -z - over), V(at, high + 0.004f, -z + 0.02f), V(at + 0.004f, high + 0.006f, 0.07f), V(at + 0.004f, high - 0.012f, z + 0.006f), V(at + 0.002f, high * 0.5f, z + 0.006f), V(at, 0.02f, z + 0.006f), V(at, over, 0.066f), V(at, over, -z));
        foreach (float at in new[] { 0.135f, 0.152f }) Rope(over, V(-x - 0.005f, at, -z + 0.03f), V(-x - 0.007f, at, 0.07f), V(-x + 0.012f, at, z + 0.008f), V(-0.1f, at + 0.003f, z + 0.017f), V(0.1f, at - 0.002f, z + 0.017f), V(x - 0.012f, at, z + 0.008f), V(x + 0.007f, at, 0.07f), V(x + 0.005f, at, -z + 0.03f), V(0f, at, -z - 0.012f), V(-x - 0.005f, at, -z + 0.03f));
        Egg(s, Cord.Times(1.1f), V(0.1f, 0.143f, z + 0.024f), V(0.023f, 0.02f, 0.013f), Quaternion.Euler(0f, 0f, 30f), 6, 8);
        foreach (float side in Sides) Rope(0.006f, V(0.1f, 0.143f, z + 0.026f), V(0.1f + side * 0.03f, 0.115f, z + 0.024f), V(0.1f + side * 0.04f, 0.06f, z + 0.009f));
        // A sleeve in the seam, with a cuff, no wider than two fingers.
        Vector3[] sleeve = { V(-0.185f, high - 0.012f, 0.034f), V(-0.2f, high + 0.014f, 0.036f), V(-0.228f, high + 0.02f, 0.04f), V(-0.266f, high - 0.01f, 0.044f), V(-0.274f, high - 0.07f, 0.046f), V(-0.272f, high - 0.115f, 0.047f) };
        Rod(s, Linen, sleeve, t => 0.013f + 0.008f * t, 8);
        Rod(s, Blue, new[] { sleeve[5] + V(0f, 0.012f, 0f), sleeve[5] + V(0f, 0.002f, 0f) }, _ => 0.0235f, 8);
        return Done(m, s, 0.7f);
    }

    // ---- This side up

    static GameObject LongBox()
    {
        Model m = New(6);
        const float x = 0.15f, high = 1f, z = 0.135f;
        var s = new Sculpt();
        // Planks: the sides, the back and the two ends.
        foreach (float side in Sides) for (int i = 0; i < 2; i++) s.Box(Pine.Times(0.88f + 0.12f * i), V(side * (x - 0.01f), high / 2f, -0.0745f + i * 0.123f), V(0.01f, high / 2f, 0.0605f), 0.004f, null, 1);
        for (int i = 0; i < 2; i++) s.Box(Pine.Times(0.95f + 0.08f * i), V(-0.065f + i * 0.13f, high / 2f, -z + 0.009f), V(0.0645f, high / 2f - 0.002f, 0.009f), 0.004f, null, 1);
        foreach (float y in new[] { 0.011f, high - 0.011f }) s.Box(Pine.Times(0.8f), V(0f, y, -0.012f), V(x - 0.021f, 0.01f, z - 0.028f), 0.003f, null, 1);
        Patch(s, Hollow, V(0f, high / 2f, 0.09f), Vector3.right, Vector3.up, Vector3.forward, Square(x - 0.02f, high / 2f - 0.02f));
        foreach (float y in new[] { 0.13f, 0.87f })
        {
            foreach (float side in Sides) s.Box(Iron, V(side * (x + 0.0015f), y, -0.012f), V(0.0025f, 0.018f, z - 0.013f), 0.001f, null, 1);
            s.Box(Iron, V(0f, y, -z - 0.0015f), V(x + 0.003f, 0.018f, 0.0025f), 0.001f, null, 1);
        }
        // Holes to breathe through. The wood is dark around them.
        void Hole(Sculpt to, Vector3 at, Vector3 right, Vector3 out_)
        {
            Patch(to, Pine.Times(0.3f), at + out_ * 0.0006f, right, Vector3.up, out_, Round(0.021f, 0.026f, 9, 0.12f));
            Patch(to, Hollow, at + out_ * 0.0014f, right, Vector3.up, out_, Round(0.0105f, 0.0105f, 8));
        }
        foreach (float side in Sides) for (int i = 0; i < 6; i++) Hole(s, V(side * x, 0.66f + 0.06f * (i / 2), -0.055f + 0.09f * (i % 2)), Vector3.forward, V(side, 0f, 0f));
        Vector3 top = V(0f, high, -0.01f);
        Rod(s, Cord.Times(1.2f), new[] { top + V(-0.075f, -0.004f, 0f), top + V(-0.07f, 0.032f, 0f), top + V(-0.03f, 0.05f, 0f), top + V(0.03f, 0.05f, 0f), top + V(0.07f, 0.032f, 0f), top + V(0.075f, -0.004f, 0f) }, _ => 0.011f, 6);
        foreach (float side in Sides) Egg(s, Cord, top + V(side * 0.075f, 0.006f, 0f), V(0.017f, 0.011f, 0.017f), null, 4, 6);

        var lid = new Sculpt();
        for (int i = 0; i < 2; i++) lid.Box(Pine.Times(1.05f - 0.1f * i), V(-0.0755f + i * 0.151f, high / 2f, z - 0.009f), V(0.0745f, high / 2f, 0.01f), 0.004f, null, 1);
        foreach (float y in new[] { 0.13f, 0.87f }) lid.Box(Iron, V(0f, y, z + 0.0025f), V(x + 0.003f, 0.018f, 0.0025f), 0.001f, null, 1);
        for (int i = 0; i < 9; i++) Hole(lid, V(-0.052f + 0.052f * (i % 3) + (i % 3 == 1 ? 0.018f : 0f), 0.62f + 0.062f * (i / 3), z + 0.001f), Vector3.left, Vector3.forward);
        // An arrow for the porters. It points down.
        Vector3 arrow = V(0.004f, 0.36f, z + 0.0018f);
        Patch(lid, Black, arrow, Vector3.left, Vector3.up, Vector3.forward, P(-0.013f, 0f), P(0.013f, 0f), P(0.013f, 0.12f), P(-0.013f, 0.12f));
        Patch(lid, Black, arrow, Vector3.left, Vector3.up, Vector3.forward, P(0f, -0.065f), P(0.045f, 0.006f), P(-0.045f, 0.006f));
        foreach (float y in new[] { 0.265f, 0.25f }) Patch(lid, Black, V(0.004f, y, z + 0.0018f), Vector3.left, Vector3.up, Vector3.forward, Square(0.05f, 0.004f));
        // Nailed shut, pulled open, and nailed again.
        for (int i = 0; i < 10; i++)
        {
            Vector3 at = V((i % 2 * 2 - 1) * (x - 0.012f), 0.04f + i / 2 * 0.23f, z + 0.001f);
            if (i % 3 == 1) Rod(lid, Iron, new[] { at, at + V(0.002f, 0.004f, 0.012f), at + V(0.012f, 0.012f, 0.016f) }, _ => 0.003f, 4);
            else lid.Lathe(Iron, at, Vector3.forward, 5, P(0.0065f, 0f), P(0f, 0.003f));
        }
        Soil(lid, 0, 0.5f);
        Hinged(m, lid, V(-x, 0f, z - 0.019f), Quaternion.Euler(0f, 0f, 90f));
        return Done(m, s, 0.55f);
    }

    // ---- Where they wait

    // A baggage cart of brass: shelves on its left, room to stand on its right, and a hook below the beam. The places are in LuggageKinds.
    static GameObject Cart()
    {
        const float half = 0.82f, deep = 0.36f, deck = LuggageKinds.Deck, beam = LuggageKinds.Beam, ends = 0.005f;
        var m = new Model(Trolley);
        var s = new Sculpt();
        s.Box(Wood, V(0f, deck - 0.045f, 0f), V(half, 0.034f, deep), 0.012f, null, 1);
        s.Box(Carpet, V(0f, deck - 0.0065f, 0f), V(half - 0.035f, 0.0065f, deep - 0.035f), 0.004f, null, 1);
        foreach (float side in Sides) s.Box(Brass, V(0f, deck - 0.045f, side * (deep + 0.004f)), V(half + 0.004f, 0.016f, 0.006f), 0.003f, null, 1);
        foreach (float x in Sides)
        {
            foreach (float z in Sides)
            {
                Vector3 wheel = V(x * (half - 0.14f), 0.085f, z * (deep - 0.06f));
                s.Lathe(Black, wheel - V(0f, 0f, 0.016f), Vector3.forward, 14, P(0f, 0f), P(0.085f, 0f), P(0.085f, 0.032f), P(0f, 0.032f));
                s.Lathe(Brass, wheel + V(0f, 0f, z * 0.017f), V(0f, 0f, z), 9, P(0.045f, 0f), P(0.038f, 0.01f), P(0f, 0.015f));
                Rod(s, Brass, 0.014f, 6, wheel - V(0f, 0f, z * 0.03f), V(wheel.x, deck - 0.075f, wheel.z - z * 0.03f));
                // Bowed together to one beam.
                Rod(s, Brass, new[] { V(x * (half - 0.02f), deck - 0.02f, z * (deep - 0.03f)), V(x * (half - 0.02f), beam - 0.47f, z * (deep - 0.03f)), V(x * (half - 0.03f), beam - 0.24f, z * (deep - 0.06f)), V(x * (half - 0.09f), beam - 0.07f, z * 0.18f), V(x * (half - 0.16f), beam, 0f) }, _ => 0.016f, 7);
            }
            Rod(s, Brass, 0.011f, 6, V(x * (half - 0.02f), 0.92f, 0.03f - deep), V(x * (half - 0.02f), 0.92f, deep - 0.03f));
        }
        Rod(s, Brass, 0.016f, 7, V(0.16f - half, beam, 0f), V(half - 0.16f, beam, 0f));
        foreach (float x in Sides) Egg(s, Brass, V(x * (half - 0.16f), beam, 0f), V(0.03f, 0.03f, 0.03f), null, 5, 8);
        // Two shelves of slats on the left, on two posts.
        foreach (float z in Sides) Rod(s, Brass, 0.012f, 6, V(ends, deck - 0.01f, z * (deep - 0.03f)), V(ends, LuggageKinds.High - 0.01f, z * (deep - 0.03f)));
        foreach (float y in new[] { LuggageKinds.Low, LuggageKinds.High })
        {
            foreach (float z in Sides) Rod(s, Brass, 0.011f, 6, V(0.02f - half, y - 0.024f, z * (deep - 0.03f)), V(ends, y - 0.024f, z * (deep - 0.03f)));
            for (int i = 0; i < 6; i++) s.Box(Slat.Times(0.9f + 0.05f * (i % 3)), V((0.03f - half + ends) / 2f, y - 0.007f, -0.27f + i * 0.108f), V((half - 0.03f + ends) / 2f, 0.007f, 0.045f), 0.003f, null, 1);
        }
        // The hook for a cage.
        Vector3 hook = V(LuggageKinds.HookX, beam, 0f);
        Rod(s, Iron, new[] { hook + V(0f, 0.018f, 0f), hook + V(0f, -0.03f, 0f), hook + V(0f, -0.045f, 0.018f), hook + V(0f, -0.07f, 0.014f), hook + V(0f, -0.071f, -0.012f), hook + V(0f, -0.054f, -0.018f) }, _ => 0.005f, 5);
        Soil(s, 0, 0.35f);
        m.Part("Cart", null, Vector3.zero, s);
        return m.Save();
    }
}
