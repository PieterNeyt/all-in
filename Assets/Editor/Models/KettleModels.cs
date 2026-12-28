using System;
using System.Linq;
using UnityEngine;
using static LootModels;
using Real = ShopReal;

// What the brewing needs: the Soul wick that Gerald sells, the bowl with the Brew, and the kettle of the witch room.
// The kettle stands on its origin with its front to +z; Kettle.cs moves the ladle and the flames, and makes what is in it.
public static class KettleModels
{
    public const string PotName = "Witch kettle", LadleName = "Ladle", FlameName = "Ghost flame", SootName = "Fresh soot";
    // Metres. Low enough for the smallest eyes, at 1.25.
    public const float RimHigh = 0.775f;
    const float RimMiddle = 0.41f;

    static readonly Paint
        Iron = Paint.Of("#1b191a", 0.32f, 0.5f).With(Pattern.Metal, "#26140d", 5f), Worn = Paint.Of("#2c292a", 0.42f, 0.55f).With(Pattern.Metal, "#1a1110", 7f), Wax = Paint.Of("#8f8168", 0.4f), Dried = Paint.Of("#2a0a08", 0.3f), Soot = Paint.Of("#070606", 0.05f), Ash = Paint.Of("#4b4744", 0.03f),
        Charred = Paint.Of("#14100e", 0.08f).Worn(Pattern.Wood, 0.4f, 9f), Coal = Paint.Of("#ff4a12", 0.1f, 0f, 1.5f), Dim = Paint.Of("#8a1c08", 0.1f, 0f, 0.8f), Wood = Paint.Of("#3a2a1b", 0.22f).Worn(Pattern.Wood, 0.4f, 8f), Leather = Paint.Of("#2c1d14", 0.2f).Worn(Pattern.Leather, 0.5f, 9f),
        Tallow = Paint.Of("#b3a480", 0.45f), Hair = Paint.Of("#2b1a10", 0.4f), Cork = Paint.Of("#8a6a45", 0.08f), Smoke = Paint.Of("#5f7f78", 0.9f, 0f, 0.35f), Seal = Paint.Of("#4c0f0c", 0.5f), Flesh = Paint.Of("#6d5033", 0.14f).Worn(Pattern.Wood, 0.5f, 16f), Cord = Paint.Of("#7d6a48", 0.05f),
        Brewed = Paint.Of("#a9d8b0", 0.85f, 0f, 1.3f), Ghost = Paint.Of("#4fd8b4", 0.2f, 0f, 1.5f);

    static readonly Color Black = Paint.Of("#060505").Color, Rust = Paint.Of("#3f2012").Color, Grey = Paint.Of("#59544f").Color, Dirt = Paint.Of("#1d140c").Color, Pale = Paint.Of("#cfe6d8").Color, Deep = Paint.Of("#10201f").Color;

    static readonly Vector2[] Outside = { P(0f, 0.22f), P(0.16f, 0.23f), P(0.3f, 0.28f), P(0.4f, 0.37f), P(0.445f, 0.48f), P(0.44f, 0.59f), P(0.395f, 0.68f), P(0.385f, 0.715f), P(0.43f, 0.745f), P(0.436f, 0.765f), P(0.428f, RimHigh) };
    static readonly Vector2[] Inside = { P(0.388f, RimHigh - 0.002f), P(0.366f, 0.71f), P(0.4f, 0.6f), P(0.41f, 0.49f), P(0.36f, 0.385f), P(0.2f, 0.3f), P(0f, 0.285f) };

    public static GameObject[] All() => new[] { Real.One("Soul wick", SoulWick()), Real.One("Brew", Brew()), Pot() };

    static Vector3 Around(float degrees, float far, float high) => V(Mathf.Sin(degrees * Mathf.Deg2Rad) * far, high, Mathf.Cos(degrees * Mathf.Deg2Rad) * far);

    // ---- What is tied together in the Soul wick, each along z with its middle in the origin

    // Tallow, with a wick of plaited hair that is longer than anybody would leave it.
    static void Candle(Sculpt s)
    {
        int first = s.Count;
        Real.Turn(s, Tallow, V(0f, 0f, -0.07f), Vector3.forward, 26, new[] { P(0f, 0f), P(0.0102f, 0.0004f), P(0.0112f, 0.004f), P(0.0104f, 0.05f), P(0.0109f, 0.09f), P(0.0096f, 0.12f), P(0.006f, 0.1255f), P(0.0012f, 0.1235f) }, 0.0009f, 0.006f, (along, a) => 0.0008f * Mathf.Sin(a * 3f + along * 55f) * Mathf.Sin(a * 2f - along * 90f));
        // What ran down while it burned upright.
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.05f + 0.4f * Mathf.Sin(i * 5f), ends = 0.03f - 0.05f * Mathf.Repeat(i * 0.618f, 1f);
            Rod(s, Tallow, Real.Along(6, t => V(Mathf.Cos(a + 0.12f * Mathf.Sin(t * 5f)) * 0.0104f, Mathf.Sin(a + 0.12f * Mathf.Sin(t * 5f)) * 0.0104f, Mathf.Lerp(0.05f, ends, t))), t => Mathf.Lerp(0.0012f, 0.0023f, t * t), 6);
        }
        s.Shade(first, (p, n, c) => Real.Mix(c, Dirt, 0.55f * Real.Step(0.5f, 0.75f, Patches(p, 70f)) + 0.35f * Real.Step(-0.045f, -0.07f, p.z)));
        Vector3[] line = Real.Curve(40, V(0f, 0f, 0.05f), V(0f, 0.0005f, 0.063f), V(0.003f, 0.0025f, 0.074f), V(0.0085f, 0.002f, 0.081f));
        for (int k = 0; k < 3; k++)
        {
            float own = k * 2f * Mathf.PI / 3f;
            Rod(s, Hair.Times(1f + 0.35f * k), line.Select((p, i) => p + V(Mathf.Sin(i * 0.62f + own) * 0.0016f, Mathf.Sin(2f * (i * 0.62f + own)) * 0.0008f, 0f)).ToArray(), _ => 0.0011f, 6);
        }
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f;
            Vector3 from = line[14 + i * 3];
            Rod(s, Hair, 0.00025f, 3, from, from + V(Mathf.Cos(a) * 0.003f, Mathf.Sin(a) * 0.003f, 0.004f), from + V(Mathf.Cos(a + 0.6f) * 0.006f, Mathf.Sin(a + 0.6f) * 0.005f, 0.01f));
        }
    }

    // Old glass. What is in it hangs in wisps and never comes to rest.
    static void Vial(Sculpt s)
    {
        int first = s.Count;
        Real.Turn(s, Smoke, V(0f, 0f, -0.031f), Vector3.forward, 30, new[] { P(0f, 0.0015f), P(0.0095f, 0f), P(0.012f, 0.003f), P(0.0122f, 0.034f), P(0.0105f, 0.04f), P(0.0062f, 0.044f), P(0.006f, 0.051f), P(0.0078f, 0.0525f), P(0.0076f, 0.0555f), P(0.0055f, 0.056f) }, 0.0012f, 0.0025f);
        s.Shade(first, (p, n, c) =>
        {
            float swirl = Mathf.Sin(Mathf.Atan2(p.y, p.x) * 2f + p.z * 210f + 5f * Patches(p, 110f)), wisp = Real.Step(0.25f, 0.95f, swirl * 0.5f + 0.5f * Patches(p, 190f) + 0.25f);
            return Real.Mix(Deep, Pale, wisp * Real.Step(0.012f, 0f, p.z));
        });
        int cork = s.Count;
        Real.Turn(s, Cork, V(0f, 0f, 0.021f), Vector3.forward, 18, new[] { P(0.0052f, 0f), P(0.0056f, 0.006f), P(0.006f, 0.0125f), P(0.0055f, 0.0135f), P(0f, 0.0138f) }, 0.0007f, 0.003f);
        s.Shade(cork, (p, n, c) => c * (0.5f + 0.8f * Patches(p, 420f)));
        // Sealed once, and the seal ran.
        Real.Turn(s, Seal, V(0f, 0f, 0.0245f), Vector3.forward, 18, new[] { P(0.0068f, 0f), P(0.0081f, 0.001f), P(0.0072f, 0.0034f), P(0.0058f, 0.004f) }, 0.0006f, 0.002f, (along, a) => 0.0007f * Mathf.Sin(a * 3f + 1f));
        Rod(s, Seal, 0.0011f, 6, V(0.003f, 0.0075f, 0.025f), V(0.0032f, 0.0066f, 0.017f), V(0.0045f, 0.0085f, 0.011f), V(0.0055f, 0.0108f, 0.007f));
    }

    // A dried root that grew as a small hand.
    static void Root(Sculpt s)
    {
        int first = s.Count;
        Rod(s, Flesh, Real.Curve(16, V(-0.002f, 0f, -0.074f), V(0.002f, 0.001f, -0.05f), V(-0.001f, 0f, -0.025f), V(0f, 0f, 0f), V(0f, 0.0005f, 0.012f)), t => (0.0035f + 0.0062f * Real.Step(0f, 0.55f, t)) * (1f + 0.09f * Mathf.Sin(t * 46f)), 12);
        Egg(s, Flesh, V(0f, 0f, 0.013f), V(0.0135f, 0.0075f, 0.014f), null, 8, 12);
        // Four fingers and a thumb, bent as when something dries.
        (float turn, float length, float from)[] fingers = { (-24f, 0.036f, -0.0095f), (-7f, 0.046f, -0.0035f), (8f, 0.044f, 0.003f), (25f, 0.033f, 0.009f), (62f, 0.028f, 0.01f) };
        for (int i = 0; i < fingers.Length; i++)
        {
            (float turn, float length, float from) = fingers[i];
            Vector3 way = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, start = V(from, 0f, i == 4 ? 0.006f : 0.018f);
            Rod(s, Flesh, Real.Curve(14, start, start + way * (length * 0.36f) + Vector3.up * 0.0035f, start + way * (length * 0.7f) + Vector3.up * 0.003f, start + way * (length * 0.95f) - Vector3.up * 0.0035f), t => Mathf.Lerp(0.0042f, 0.001f, t * t) * (1f + 0.22f * Mathf.Cos(t * 18f)), 8);
        }
        for (int i = 0; i < 11; i++)
        {
            float a = i * 2.4f, z = -0.068f + 0.006f * i;
            Vector3 from = V(Mathf.Cos(a) * 0.004f, Mathf.Sin(a) * 0.004f, z), outward = V(Mathf.Cos(a), Mathf.Sin(a) * 0.4f, -0.5f);
            Rod(s, Flesh, new[] { from, from + outward * 0.006f, from + outward * 0.01f + V(0.001f, -0.001f, -0.004f) }, t => Mathf.Lerp(0.0008f, 0.0002f, t), 4);
        }
        // Earth in every fold.
        s.Shade(first, (p, n, c) => Real.Mix(c * (0.65f + 0.7f * Patches(p, 160f)), Dirt, 0.8f * Real.Step(0.35f, 0.95f, Mathf.Sin(p.z * 620f + 3f * Patches(p, 90f)) * 0.5f + 0.5f * Patches(p, 60f))));
    }

    static readonly Action<Sculpt>[] Makes = { Candle, Vial, Root };

    // ---- What goes into a hand

    // Tied together with a cord: the candle and the root beside each other, the vial on top. Lies along z.
    static Sculpt SoulWick()
    {
        var s = new Sculpt();
        // Where the middle of each is, and how thick it is there.
        (Vector2 at, float round, float along)[] lies = { (P(-0.017f, 0.0115f), 0.0112f, -0.005f), (P(-0.001f, 0.0315f), 0.0122f, -0.012f), (P(0.0165f, 0.0105f), 0.0098f, -0.002f) };
        for (int i = 0; i < Makes.Length; i++)
        {
            int from = s.Count;
            Makes[i](s);
            s.Move(from, V(lies[i].at.x, lies[i].at.y, lies[i].along), Quaternion.Euler(0f, i == 2 ? 3f : 0f, i == 1 ? 40f : 0f), 1f);
        }
        const float Thick = 0.0014f;
        // Tight around all three.
        Vector3 Tight(float a, float z)
        {
            Vector2 out_ = P(Mathf.Cos(a), Mathf.Sin(a));
            var most = lies.OrderByDescending(l => Vector2.Dot(l.at, out_) + l.round).First();
            Vector2 at = most.at + out_ * (most.round + Thick * 0.8f);
            return V(at.x, at.y, z);
        }
        foreach ((float z, int turns) in new[] { (-0.028f, 3), (0.006f, 2) })
        {
            Real.Rope(s, Cord, Real.Along(turns * 30, t => Tight(t * turns * 2f * Mathf.PI + 1.2f, z + (t - 0.5f) * turns * Thick * 2f + 0.0006f * Mathf.Sin(t * 31f))), Thick, turns * 14f, 8);
            Vector3 knot = Tight(1.2f, z) + Vector3.up * 0.001f;
            Egg(s, Cord, knot, V(0.0034f, 0.0024f, 0.003f));
            foreach (float side in Sides) Real.Rope(s, Cord, Real.Curve(12, knot, knot + V(side * 0.007f, 0.003f, 0.003f), knot + V(side * 0.013f, -0.003f, 0.006f), knot + V(side * 0.016f, -0.011f, 0.004f)), Thick * 0.8f, 5f, 8);
        }
        return s;
    }

    // An iron bowl, full to just below the edge.
    static Sculpt Brew()
    {
        var s = new Sculpt();
        Real.Turn(s, Iron, Vector3.zero, Vector3.up, 44, new[] { P(0f, 0.002f), P(0.026f, 0f), P(0.032f, 0.002f), P(0.034f, 0.008f), P(0.051f, 0.015f), P(0.067f, 0.033f), P(0.0745f, 0.053f), P(0.0755f, 0.057f), P(0.0715f, 0.0575f), P(0.0655f, 0.037f), P(0.045f, 0.018f), P(0f, 0.013f) }, 0.0012f, 0.006f, (y, a) => 0.0007f * Mathf.Sin(a * 5f + y * 90f) * Mathf.Sin(a * 3f));
        // Two ears with a ring.
        foreach (float side in Sides)
        {
            Rod(s, Worn, Real.Curve(12, V(side * 0.071f, 0.046f, -0.012f), V(side * 0.083f, 0.049f, -0.009f), V(side * 0.086f, 0.05f, 0f), V(side * 0.083f, 0.049f, 0.009f), V(side * 0.071f, 0.046f, 0.012f)), _ => 0.0024f, 8);
            Ironwork.Hoop(s, Worn, V(side * 0.0865f, 0.0385f, 0f), Vector3.forward, 0.0115f, 0.0014f, 18, 6);
        }
        s.Shade(0, (p, n, c) => Real.Mix(Real.Mix(c, Rust, 0.6f * Real.Step(0.5f, 0.7f, Patches(p, 60f))), Black, Real.Step(0.02f, 0.002f, p.y) * 0.7f));
        int brew = s.Count;
        s.Sheet(Brewed, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = r * 0.0695f;
            return (V(Mathf.Sin(a) * far, 0.0475f + 0.0012f * Mathf.Pow(r, 6f), Mathf.Cos(a) * far), Vector3.up);
        }, 14, 37);
        foreach ((float x, float z, float size) in new[] { (0.031f, 0.02f, 0.007f), (0.04f, 0.009f, 0.004f), (-0.036f, 0.028f, 0.0055f), (-0.02f, -0.042f, 0.008f), (-0.009f, -0.05f, 0.0045f), (0.048f, -0.022f, 0.005f) }) Egg(s, Brewed, V(x, 0.0475f, z), V(size, size * 0.7f, size), null, 7, 10);
        s.Shade(brew, (p, n, c) =>
        {
            float far = P(p.x, p.z).magnitude / 0.0695f, swirl = Mathf.Sin(Mathf.Atan2(p.x, p.z) * 2f + far * 8f + 2f * Patches(p, 45f));
            return c * Mathf.Lerp(0.35f, 1f, 0.5f + 0.5f * swirl) * Mathf.Lerp(1f, 0.35f, Real.Step(0.86f, 1f, far));
        });
        // Spilled when it was filled.
        for (int i = 0; i < 3; i++)
        {
            float turn = 40f + i * 117f;
            Rod(s, Brewed.Times(0.5f), Real.Curve(8, Around(turn, 0.0735f, 0.0575f), Around(turn + 1f, 0.0762f, 0.054f), Around(turn + 3f, 0.072f, 0.043f - i * 0.002f), Around(turn + 4f, 0.064f, 0.028f + i * 0.003f)), t => 0.0013f + 0.001f * t * t, 6);
        }
        return s;
    }

    // ---- The kettle

    // How far from the middle the outside is at this height, above the belly.
    static float Side(float y)
    {
        int i = Array.FindLastIndex(Outside, Outside.Length - 2, p => p.y <= y);
        return Mathf.Lerp(Outside[i].x, Outside[i + 1].x, Mathf.InverseLerp(Outside[i].y, Outside[i + 1].y, y));
    }

    // Something that ran over the rim and down, and got stuck.
    static void Ran(Sculpt s, Paint paint, float turn, float low, float thick)
    {
        Rod(s, paint, Real.Along(18, t =>
        {
            if (t < 0.1f) return Around(turn, Mathf.Lerp(0.39f, 0.43f, t * 10f), RimHigh);
            float y = Mathf.Lerp(RimHigh - 0.006f, low, (t - 0.1f) / 0.9f);
            return Around(turn + 1.6f * Mathf.Sin(t * 6f + turn), Side(y), y);
        }), t => thick * (t < 0.85f ? 0.65f + 0.2f * Mathf.Sin(t * 15f + turn) : 1.15f), 6);
    }

    static GameObject Pot()
    {
        Stonework.Seed(1713);
        var model = new Model(PotName);
        var pot = new Sculpt();
        // Cast and beaten, so nowhere really round.
        float Dents(float y, float a) => 0.004f * Mathf.Sin(a * 3f + y * 9f) * Mathf.Sin(a * 5f - y * 14f);
        Real.Turn(pot, Iron, Vector3.zero, Vector3.up, 48, Outside.Concat(Inside).ToArray(), 0.006f, 0.05f, Dents);
        pot.Shade(0, (p, n, c) =>
        {
            float spots = Patches(p, 7f) * 0.6f + Patches(p, 31f) * 0.4f, far = P(p.x, p.z).magnitude;
            bool isInside = Vector3.Dot(n, V(p.x, 0f, p.z)) < 0f && p.y > 0.28f;
            if (isInside) return Real.Mix(c, Black, 0.75f);
            c = Real.Mix(c, Rust, 0.75f * Real.Step(0.5f, 0.66f, spots) * Real.Step(0.35f, 0.55f, p.y));
            c = Real.Mix(c, Grey, 0.5f * Real.Step(0.5f, 0.72f, Patches(p + V(3f, 1f, 8f), 13f)) * Real.Step(0.42f, 0.3f, p.y));
            // The fire licks up to here.
            c = Real.Mix(c, Black, 0.85f * Real.Step(0.62f, 0.3f, p.y + 0.16f * (Patches(p, 9f) - 0.5f)));
            return c * (1f + 1.1f * Real.Step(0.415f, 0.43f, far) * Real.Step(0.735f, 0.76f, p.y));
        });
        model.Part("Pot", null, Vector3.zero, pot);

        var trim = new Sculpt();
        foreach (float y in new[] { 0.42f, 0.625f }) Ironwork.Hoop(trim, Worn, Vector3.up * y, Vector3.up, Side(y) + 0.002f, 0.008f, 48, 7);
        for (int i = 0; i < 12; i++) Ironwork.Rivet(trim, Worn, Around(i * 30f + 15f, Side(0.655f) - 0.002f, 0.655f), Around(i * 30f + 15f, 1f, 0.35f), 0.012f);
        for (int i = 0; i < 3; i++)
        {
            float turn = 60f + i * 120f;
            Rod(trim, Iron, Real.Curve(8, Around(turn, 0.33f, 0.36f), Around(turn, 0.4f, 0.24f), Around(turn, 0.385f, 0.1f), Around(turn, 0.42f, 0.015f)), t => Mathf.Lerp(0.034f, 0.021f, t), 9);
            Egg(trim, Iron, Around(turn, 0.425f, 0.016f), V(0.04f, 0.017f, 0.04f), null, 6, 10);
        }
        // The chain it once hung from still lies around it.
        foreach (float side in Sides)
        {
            Rod(trim, Worn, Real.Curve(12, V(side * 0.425f, 0.66f, -0.055f), V(side * 0.475f, 0.685f, -0.045f), V(side * 0.49f, 0.695f, 0f), V(side * 0.475f, 0.685f, 0.045f), V(side * 0.425f, 0.66f, 0.055f)), _ => 0.012f, 8);
            Vector3 last = V(side * 0.49f, 0.675f, 0f);
            foreach (Vector3 next in new[] { V(side * 0.485f, 0.36f, 0.02f), V(side * 0.52f, 0.02f, 0.05f), V(side * 0.6f, 0.013f, 0.17f), V(side * 0.55f, 0.013f, 0.3f) })
            {
                Ironwork.Chain(trim, Worn, last, next, 0.06f, 0.007f);
                last = next;
            }
        }
        trim.Shade(0, (p, n, c) => Real.Mix(Real.Mix(c, Rust, 0.7f * Real.Step(0.45f, 0.65f, Patches(p, 24f))), Black, 0.8f * Real.Step(0.4f, 0.15f, p.y) * Real.Step(0.46f, 0.4f, P(p.x, p.z).magnitude)));
        model.Part("Iron", null, Vector3.zero, trim);

        // Blood that dried long ago, and two candles that burned down on the rim.
        var dirt = new Sculpt();
        foreach ((float turn, float low, float thick) in new[] { (-32f, 0.45f, 0.0055f), (-27f, 0.56f, 0.004f), (14f, 0.38f, 0.006f), (19f, 0.52f, 0.0045f), (23f, 0.6f, 0.0035f), (72f, 0.5f, 0.005f), (118f, 0.44f, 0.005f), (-104f, 0.55f, 0.0045f) }) Ran(dirt, Dried, turn, low, thick);
        foreach (float stub in new[] { 203f, 228f })
        {
            Vector3 foot = Around(stub, RimMiddle, RimHigh - 0.002f);
            float high = stub < 210f ? 0.045f : 0.026f;
            Real.Turn(dirt, Wax, foot, Vector3.up, 18, new[] { P(0.025f, 0f), P(0.021f, 0.006f), P(0.0165f, 0.013f), P(0.0155f, high), P(0.012f, high + 0.002f), P(0.004f, high - 0.004f), P(0f, high - 0.005f) }, 0.002f, 0.01f, (y, a) => 0.002f * Mathf.Sin(a * 4f + y * 40f));
            Rod(dirt, Soot, 0.0012f, 5, foot + Vector3.up * (high - 0.005f), foot + V(0.001f, high + 0.004f, 0f), foot + V(0.004f, high + 0.009f, 0.001f));
            for (int i = 0; i < 4; i++) Ran(dirt, Wax, stub - 5f + i * 3.3f, 0.7f - 0.05f * Mathf.Repeat(i * 0.618f + stub, 1f) * 3f, 0.0075f);
        }
        model.Part("Old wax", null, Vector3.zero, dirt);

        var fire = new Sculpt();
        for (int i = 0; i < 7; i++)
        {
            float turn = i * 360f / 7f + 9f * Mathf.Sin(i * 3f), far = 0.36f + 0.05f * Mathf.Sin(i * 5f);
            Rod(fire, Charred, Real.Along(5, t => Around(turn + 6f * t, Mathf.Lerp(far, 0.06f, t), Mathf.Lerp(0.035f, 0.075f, t))), t => 0.036f * (1f - 0.35f * t) * (1f + 0.08f * Mathf.Sin(t * 20f + i)), 8);
        }
        for (int i = 0; i < 46; i++)
        {
            float own = Mathf.Repeat(i * 0.618f, 1f), size = Mathf.Lerp(0.014f, 0.032f, Mathf.Repeat(i * 0.377f, 1f)), far = 0.31f * Mathf.Sqrt(own);
            Egg(fire, i % 3 == 0 ? Coal : i % 3 == 1 ? Dim : Charred, Around(i * 137.5f, far, 0.02f + 0.055f * (1f - far / 0.31f)), V(size, size * 0.7f, size * 0.85f), Quaternion.Euler(own * 90f, i * 71f, 0f), 5, 6);
        }
        model.Part("Embers", null, Vector3.zero, fire);

        var floor = new Sculpt();
        Stonework.Puddle(floor, Soot, V(0f, 0.004f, 0f), 0.62f, 1.1f);
        Stonework.Puddle(floor, Ash, V(0f, 0.007f, 0f), 0.4f, 1.05f);
        model.Part("Flat ash", null, Vector3.zero, floor);

        AddLadle(model);

        // The fire of the Soul wick: around under the belly, and in the middle where only its light is seen.
        for (int i = 0; i < Flames; i++) WitchParts.Quiet(model.Part(FlameName, null, Around(i * 137.5f + 20f, 0.13f + 0.19f * Mathf.Sqrt(i / (Flames - 1f)), 0.055f), Flame()));

        // What a bang leaves: over the rim, and in tongues over the floor.
        var soot = new Sculpt();
        for (int i = 0; i < 15; i++)
        {
            float turn = i * 24f + 7f * Mathf.Sin(i * 3f), far = 0.86f + 0.24f * Mathf.Sin(i * 2.3f);
            Vector3 way = Around(turn, 1f, 0f), aside = V(way.z, 0f, -way.x), high = Vector3.up * (0.0085f + 0.0002f * i);
            Stonework.Flat(soot, Soot, Vector3.up, high + way * 0.5f - aside * 0.07f, high + way * 0.72f - aside * 0.055f, high + way * far, high + way * 0.72f + aside * 0.055f, high + way * 0.5f + aside * 0.07f);
            Ran(soot, Soot, turn, 0.52f + 0.1f * Mathf.Sin(i * 5f), 0.012f);
        }
        WitchParts.Quiet(model.Part(SootName, null, Vector3.zero, soot));
        return model.Save();
    }

    const int Flames = 9;

    // Thin, with a waist, and it goes out in a thread.
    static Sculpt Flame()
    {
        var s = new Sculpt();
        Real.Turn(s, Ghost, Vector3.zero, Vector3.up, 12, new[] { P(0f, -0.004f), P(0.019f, 0.012f), P(0.026f, 0.04f), P(0.021f, 0.085f), P(0.012f, 0.13f), P(0.005f, 0.175f), P(0f, 0.215f) }, 0.004f, 0.012f, (y, a) => 0.004f * Mathf.Sin(a * 2f + y * 30f));
        s.Shade(0, (p, n, c) => c * Mathf.Lerp(1.15f, 0.3f, Real.Step(0.02f, 0.2f, p.y)));
        return s;
    }

    // Turns around the middle of the kettle. It rests on the bottom and against the rim, clear of whoever stands there.
    static void AddLadle(Model model)
    {
        Transform joint = model.Joint(LadleName, null, Vector3.zero, Quaternion.Euler(0f, 150f, 0f));
        var s = new Sculpt();
        Vector3 low = V(0f, 0.36f, 0.2f), high = V(0f, 1.15f, 0.475f);
        Rod(s, Wood, Real.Along(18, t => Vector3.Lerp(low, high, t) + V(0.006f * Mathf.Sin(t * 5f), 0f, 0f)), t => Mathf.Lerp(0.0155f, 0.012f, t) * (1f + 0.05f * Mathf.Sin(t * 31f)) + (t > 0.96f ? 0.004f : 0f), 10);
        Egg(s, Wood, V(0f, 0.355f, 0.17f), V(0.058f, 0.026f, 0.066f), Quaternion.Euler(-14f, 0f, 0f), 8, 12);
        // Dark from what it has stirred, and smooth from the hands.
        s.Shade(0, (p, n, c) => Real.Mix(c * (0.7f + 0.6f * Patches(p, 30f)), Black, 0.85f * Real.Step(0.86f, 0.68f, p.y)) * (1f + 0.35f * Real.Step(0.95f, 1.05f, p.y)));
        Real.Rope(s, Leather, Real.Along(26, t => { float a = t * 2f * Mathf.PI; return V(Mathf.Sin(a) * 0.02f, 1.125f - 0.032f * (1f - Mathf.Cos(a)), 0.483f + 0.006f * (1f - Mathf.Cos(a))); }), 0.0028f, 8f, 8);
        model.Part("Wood", joint, Vector3.zero, s);
    }
}
