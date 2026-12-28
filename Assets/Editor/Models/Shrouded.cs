using System.Linq;
using UnityEngine;
using static Stonework;

// What the bath house and the chair room have that looks like somebody. Nothing here moves and nothing is solid.
public static class Shrouded
{
    public const string Hanging = "BathHouse hanging sheet", Guest = "Chair room guest";

    static readonly Paint Sheet = Paint.Of("#565143", 0.03f).With(Pattern.Cloth, "#2f2b22", 1f), Dust = Paint.Of("#4a433b", 0.02f).With(Pattern.Cloth, "#241f1b", 1f), Rope = Paint.Of("#3d3222", 0.03f), Iron = Paint.Of("#191b1a", 0.2f, 0.4f),
        Dead = Paint.Of("#4d4f45", 0.08f).With(Pattern.Skin, "#23251f", 1f), Hair = Paint.Of("#070606", 0.2f), Boot = Paint.Of("#15100d", 0.1f), Dried = Paint.Of("#150605", 0.05f);

    static readonly Color Brown = new Color(0.016f, 0.004f, 0.003f);

    // A closed skin around a line of ovals. Each: middle, half as wide, and how far to the front and to the back.
    public static void Cover(Sculpt s, Paint paint, (Vector3 at, float wide, float front, float back)[] rings, int around, float seed, float fold)
    {
        int last = rings.Length - 1;
        HallFurniture.Soft(s, paint, rings.Length, around, (r, c) =>
        {
            float t = Mathf.Clamp(r * last, 0f, last), a = (1f - c) * 2f * Mathf.PI, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            int i = Mathf.Min((int)t, last - 1);
            (Vector3 at, float wide, float front, float back) p = rings[i], q = rings[i + 1];
            t -= i;
            float wide = Mathf.Lerp(p.wide, q.wide, t), deep = sin > 0f ? Mathf.Lerp(p.front, q.front, t) : Mathf.Lerp(p.back, q.back, t), ply = 1f + fold * r * (Mathf.Sin(a * 5f + seed) + 0.6f * Mathf.Sin(a * 9f + 2f * seed + 3f * r));
            return Vector3.Lerp(p.at, q.at, t) + V(cos * wide * ply, 0f, sin * deep * ply);
        }, (r, c) => (0.86f + 0.24f * Mathf.Sin((1f - c) * 10f * Mathf.PI + seed)) * Mathf.Lerp(1.05f, 0.7f, r));
    }

    // Tied in a sheet, by the feet, above the deepest part of the bath. One arm came out. Origin on the rim of the bath, below it.
    public static GameObject HangingModel()
    {
        var model = new Model(Hanging);
        var s = new Sculpt();
        Cover(s, Sheet, new[]
        {
            (V(0f, 2.98f, 0f), 0.13f, 0.1f, 0.1f), (V(0f, 2.8f, 0f), 0.055f, 0.055f, 0.055f), (V(0f, 2.66f, 0.01f), 0.1f, 0.08f, 0.09f), (V(0f, 2.36f, 0f), 0.12f, 0.09f, 0.11f), (V(0f, 2.16f, 0.02f), 0.1f, 0.1f, 0.08f),
            (V(0f, 1.95f, 0.01f), 0.17f, 0.12f, 0.12f), (V(0f, 1.72f, 0f), 0.2f, 0.12f, 0.16f), (V(0f, 1.52f, 0f), 0.15f, 0.1f, 0.11f), (V(0f, 1.3f, 0.01f), 0.21f, 0.14f, 0.13f), (V(0.01f, 1.12f, 0f), 0.23f, 0.12f, 0.12f),
            (V(0.01f, 1.0f, 0f), 0.12f, 0.08f, 0.09f), (V(0.015f, 0.93f, 0.02f), 0.08f, 0.08f, 0.08f), (V(0.02f, 0.82f, 0.04f), 0.1f, 0.12f, 0.1f), (V(0.02f, 0.72f, 0.04f), 0.075f, 0.09f, 0.075f), (V(0.02f, 0.68f, 0.04f), 0.002f, 0.002f, 0.002f),
        }, 15, 1f, 0.09f);
        // What it held has come through at the head.
        s.Shade(0, (at, way, color) => Color.Lerp(color, Brown, 0.9f * Mathf.SmoothStep(0f, 1f, (1.12f - at.y + 0.25f * (Field(at, 0.17f, 161) - 0.5f)) / 0.3f) + 0.35f * Mathf.Clamp01(Field(at, 0.4f, 162) - 0.45f)));
        void Bound(float y, float wide, float deep) => s.Tube(Rope, Enumerable.Range(0, 11).Select(i => i * 0.2f * Mathf.PI).Select(a => V(Mathf.Cos(a) * wide, y + 0.02f * Mathf.Sin(a + y), Mathf.Sin(a) * deep)).ToArray(), _ => 0.011f, 4);
        foreach ((float y, float wide, float deep) in new[] { (2.8f, 0.066f, 0.066f), (2.16f, 0.112f, 0.105f), (1.52f, 0.165f, 0.12f), (0.95f, 0.098f, 0.092f) }) Bound(y, wide, deep);
        s.Tube(Dead, new[] { V(-0.19f, 1.14f, 0.03f), V(-0.27f, 0.98f, 0.07f), V(-0.26f, 0.74f, 0.05f), V(-0.245f, 0.5f, 0.1f) }, t => Mathf.Lerp(0.045f, 0.024f, t), 6);
        Hand(s, V(-0.245f, 0.5f, 0.1f), Quaternion.Euler(8f, 70f, 4f));
        // A hook, and a chain of long links up to the ridge of the skylight.
        s.Tube(Iron, new[] { V(0f, 2.79f, 0.07f), V(0f, 2.74f, 0f), V(0f, 2.79f, -0.07f), V(0f, 2.95f, -0.06f), V(0f, 3.1f, 0f) }, _ => 0.012f, 5);
        const float link = 0.21f;
        for (int i = 0; 3.08f + i * link < 7.28f; i++)
        {
            Vector3 way = i % 2 == 0 ? Vector3.right : Vector3.forward, low = V(0f, 3.08f + i * link, 0f), high = low + Vector3.up * (link + 0.02f);
            foreach (float side in Sides) s.Beam(Iron, low + way * side * 0.022f, high + way * side * 0.022f, 0.007f, 0.007f);
        }
        model.Part("Body", null, Vector3.zero, s);
        return model.Save();
    }

    // Hangs down from the wrist, palm to +z.
    public static void Hand(Sculpt s, Vector3 wrist, Quaternion turn)
    {
        Vector3 At(float x, float y, float z) => wrist + turn * V(x, y, z);
        s.Prism(Dead, At(0f, -0.1f, 0.004f), H(0.042f, 0.013f), At(0f, 0.01f, 0f), H(0.026f, 0.017f), turn);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.032f + i * 0.0215f, far = i == 0 || i == 3 ? 0.07f : 0.09f;
            s.Tube(Dead, new[] { At(x, -0.095f, 0.004f), At(x * 1.15f, -0.1f - far * 0.5f, 0.016f), At(x * 1.1f, -0.1f - far, 0.04f) }, t => Mathf.Lerp(0.011f, 0.006f, t), 4);
        }
        s.Tube(Dead, new[] { At(0.03f, -0.02f, 0.004f), At(0.058f, -0.06f, 0.02f), At(0.058f, -0.095f, 0.034f) }, t => Mathf.Lerp(0.013f, 0.007f, t), 4);
    }

    // Lies on the floor and reaches out from under a cloth; stays when that is lifted. Away: where the fingers point.
    public static void Reaching(Sculpt s, Vector3 at, float away)
    {
        Quaternion turn = Quaternion.Euler(0f, away, 0f) * Quaternion.Euler(-90f, 0f, 0f);
        s.Tube(Dead, new[] { at - turn * V(0f, -0.2f, 0f), at + turn * V(0f, 0f, 0f) }, t => Mathf.Lerp(0.034f, 0.025f, t), 6);
        Hand(s, at, turn);
    }

    // Came up out of the drain, and goes on towards the steps.
    public static void FromDrain(Sculpt s, Vector3 drain)
    {
        const int pieces = 7;
        for (int i = 0; i < 24; i++)
        {
            float own = Own(V(i, 0f, 0f), 171), other = Own(V(i, 1f, 0f), 172), length = Mathf.Lerp(0.5f, 1.45f, own), half = i < 8 ? 0.013f : 0.005f, lie = 0.0002f * i;
            Vector3 On(float t, float aside)
            {
                float turn = Mathf.Lerp(-58f, -42f, other) + 26f * Mathf.Sin(t * 5f + 1.6f * other) * t, far = 0.03f + length * t;
                Vector3 way = V(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));
                // Over the edge of the grating, down to the tiles.
                return drain + way * far + V(way.z, 0f, -way.x) * (aside + 0.24f * (other - 0.5f) * (1f - 0.5f * t) + 0.03f * Mathf.Sin(t * 9f + i)) + Vector3.up * (Mathf.Lerp(0.032f, 0.008f, Mathf.Clamp01((far - 0.17f) / 0.08f)) + lie);
            }
            for (int k = 0; k < pieces; k++)
            {
                float a = k / (float)pieces, b = (k + 1f) / pieces, wideA = half * (1f - a * a * a), wideB = half * (1f - b * b * b);
                Flat(s, Hair.Times(0.8f + 0.5f * own), Vector3.up, On(a, -wideA), On(b, -wideB), On(b, wideB), On(a, wideA));
            }
        }
    }

    // Under a dust sheet somebody waits for the show. Origin on the floor below the seat, which is 0.53 high; looks along +z.
    public static GameObject GuestModel()
    {
        var model = new Model(Guest);
        var s = new Sculpt();
        const float seat = 0.53f;
        foreach (float side in Sides) s.Box(Boot, V(side * 0.085f, 0.036f, 0.5f), V(0.042f, 0.035f, 0.11f), 0.025f, Quaternion.Euler(0f, side * 9f, 0f), 1);
        Cover(s, Dust, new[]
        {
            (V(0.05f, seat + 0.82f, 0.09f), 0.002f, 0.002f, 0.002f), (V(0.048f, seat + 0.8f, 0.085f), 0.06f, 0.07f, 0.07f), (V(0.04f, seat + 0.72f, 0.075f), 0.092f, 0.112f, 0.105f), (V(0.03f, seat + 0.62f, 0.05f), 0.084f, 0.1f, 0.1f), (V(0.015f, seat + 0.57f, 0.01f), 0.11f, 0.1f, 0.12f),
            (V(0f, seat + 0.52f, -0.03f), 0.215f, 0.12f, 0.12f), (V(0f, seat + 0.36f, -0.04f), 0.235f, 0.15f, 0.13f), (V(0f, seat + 0.2f, -0.04f), 0.235f, 0.27f, 0.13f), (V(0f, seat + 0.15f, -0.03f), 0.235f, 0.46f, 0.14f), (V(0f, seat + 0.09f, 0f), 0.235f, 0.5f, 0.16f),
            (V(0f, seat - 0.02f, 0.25f), 0.23f, 0.26f, 0.015f), (V(0f, seat - 0.22f, 0.25f), 0.22f, 0.25f, 0.012f), (V(0f, 0.09f, 0.25f), 0.235f, 0.29f, 0.01f),
        }, 17, 4f, 0.1f);
        // Where the mouth and the eyes would be the cloth lies in, and it is damp there.
        s.Shade(0, (at, way, color) =>
        {
            float near(float x, float y, float size) => 1f - Mathf.SmoothStep(0f, 1f, (V(at.x - x, at.y - seat - y, 0f).magnitude - size * 0.4f) / size);
            float deep = way.z < 0.2f || at.y < seat + 0.55f ? 0f : Mathf.Max(near(0.03f, 0.64f, 0.05f), 0.5f * near(0.04f, 0.73f, 0.09f));
            return Color.Lerp(color, Brown, 0.75f * deep) * Mathf.Lerp(0.55f, 1.15f, Field(at, 0.3f, 163)) * Mathf.Lerp(0.55f, 1f, at.y / 0.7f);
        });
        model.Part("Sheet", null, Vector3.zero, s);
        return model.Save();
    }

    // From the seat of a chair up to one knot, and from there to the vault.
    public static void Ropes(Sculpt s, Vector3 seat, float turn, float top)
    {
        Vector3 knot = seat + Vector3.up * 1.75f;
        foreach (float side in Sides) s.Tube(Rope, new[] { seat + Quaternion.Euler(0f, turn, 0f) * V(side * 0.2f, -0.05f, -0.02f), knot }, _ => 0.012f, 4);
        s.Tube(Rope, new[] { knot + Vector3.down * 0.06f, knot + Vector3.up * 0.02f, V(knot.x, top, knot.z) }, t => t == 0f ? 0.03f : 0.016f, 5);
    }

    // On a floor that climbs: dark below the chair, a smear to the carpet, and what somebody was tied with. High: the floor at a z.
    public static void Dragged(Sculpt s, Vector3 from, Vector3 to, System.Func<float, float> high)
    {
        const int pieces = 9, points = 15;
        Vector3 On(float x, float z, float up) => V(x, high(z) + up, z);
        Vector3 along = V(to.x - from.x, 0f, to.z - from.z), aside = V(along.z, 0f, -along.x).normalized;
        Vector3[] rim = Enumerable.Range(0, points).Select(i => i * 2f * Mathf.PI / points).Select(a => (a, far: Mathf.Lerp(0.34f, 0.52f, Own(V(a, 0f, 0f), 173)))).Select(p => On(from.x + Mathf.Cos(p.a) * p.far, from.z + Mathf.Sin(p.a) * p.far, 0.0125f)).ToArray();
        Flat(s, Dried, Vector3.up, rim);
        foreach (float lane in new[] { -0.12f, 0.02f, 0.13f })
            for (int i = 0; i < pieces; i++)
            {
                Vector3 At(float t, float side)
                {
                    float wide = 0.055f * (1.15f - t) * (0.6f + 0.5f * Own(V(lane, t, 0f), 174));
                    Vector3 p = from + along * t + aside * (lane + 0.07f * Mathf.Sin(t * 4f) + side * wide);
                    return On(p.x, p.z, 0.0135f + 0.0005f * lane);
                }
                float a = i / (float)pieces, b = (i + 1f) / pieces;
                Flat(s, Dried.Times(1f + 0.8f * a), Vector3.up, At(a, -1f), At(a, 1f), At(b, 1f), At(b, -1f));
            }
        // Two loops that were cut through.
        foreach ((float x, float z, float size) in new[] { (from.x - 0.24f, from.z - 0.27f, 0.1f), (from.x + 0.3f, from.z - 0.2f, 0.085f) })
            s.Tube(Rope, Enumerable.Range(0, 13).Select(i => i * 0.52f + x).Select(a => On(x + Mathf.Cos(a) * size * (1f + 0.05f * a), z + Mathf.Sin(a) * size, 0.022f + 0.006f * Mathf.Sin(a * 2f))).ToArray(), _ => 0.011f, 4);
    }
}
