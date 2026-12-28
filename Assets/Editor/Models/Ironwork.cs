using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What the two rooms below stairs share: chains, wheels, levers, neat letters, and what the host could not scrub away.
public static class Ironwork
{
    public static readonly Paint Iron = Paint.Of("#24232a", 0.5f, 0.65f).With(Pattern.Metal, "#120f12", 3f), Steel = Paint.Of("#8c9098", 0.7f, 0.8f).With(Pattern.Metal, "#4a4d55", 2f), Edge = Paint.Of("#d5d8dc", 0.85f, 0.7f), Brass = Paint.Of("#a8823f", 0.6f, 0.8f).With(Pattern.Metal, "#5a451f", 2.4f),
        Copper = Paint.Of("#b0623a", 0.65f, 0.85f).With(Pattern.Metal, "#5c2f1e", 2f), Enamel = Paint.Of("#d9d2c4", 0.75f), Letter = Paint.Of("#2a2226", 0.4f), Oak = Paint.Of("#4a3324", 0.28f).With(Pattern.Wood, "#1b110b", 1f), Hide = Paint.Of("#54301f", 0.35f).With(Pattern.Leather, "#2a150d", 3f),
        Blood = Paint.Of("#6b0610", 0.92f), Dried = Paint.Of("#350a0c", 0.3f), Linen = Paint.Of("#d8d0bf", 0.05f).With(Pattern.Cloth, "#aca28e", 1f), Bone = Paint.Of("#cfc3a4", 0.3f), Black = Paint.Of("#040305", 0f);

    // ---- Round things

    // A ring around an axis, or an oval one: long goes along the given side.
    public static void Ring(Sculpt s, Paint paint, Vector3 middle, Vector3 axis, Vector3 side, float along, float across, float thick, int points = 24, int sides = 7)
    {
        axis = axis.normalized;
        side = (side - axis * Vector3.Dot(side, axis)).normalized;
        Vector3 other = Vector3.Cross(axis, side);
        s.Sheet(paint, (r, c) =>
        {
            float around = r * 2f * Mathf.PI, own = c * 2f * Mathf.PI;
            Vector3 way = (side * (Mathf.Cos(around) / along) + other * (Mathf.Sin(around) / across)).normalized, normal = way * Mathf.Cos(own) + axis * Mathf.Sin(own);
            return (middle + side * (Mathf.Cos(around) * along) + other * (Mathf.Sin(around) * across) + normal * thick, normal);
        }, points + 1, sides + 1);
    }

    public static void Hoop(Sculpt s, Paint paint, Vector3 middle, Vector3 axis, float size, float thick, int points = 24, int sides = 7) =>
        Ring(s, paint, middle, axis, Mathf.Abs(axis.normalized.y) > 0.9f ? Vector3.right : Vector3.up, size, size, thick, points, sides);

    // Every other link stands upright.
    public static void Chain(Sculpt s, Paint paint, Vector3 from, Vector3 to, float link = 0.07f, float thick = 0.011f)
    {
        Vector3 along = (to - from).normalized, side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, other = Vector3.Cross(along, side);
        int count = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / (link * 1.45f)));
        for (int i = 0; i < count; i++) Ring(s, paint, Vector3.Lerp(from, to, (i + 0.5f) / count), i % 2 == 0 ? side : other, along, link, link * 0.58f, thick, 10, 4);
    }

    public static void Rivet(Sculpt s, Paint paint, Vector3 at, Vector3 outward, float size) => s.Lathe(paint, at, outward, 8, H(size, 0f), H(size * 0.8f, size * 0.55f), H(size * 0.35f, size * 0.9f), H(0f, size));

    // Around its middle, the axis along z. The handles stick out beyond the rim, like on a ship.
    public static Sculpt Wheel(Paint rim, Paint spoke, float size, int spokes, float thick, float handle)
    {
        var s = new Sculpt();
        Hoop(s, rim, Vector3.zero, Vector3.forward, size, thick, 48, 10);
        Hoop(s, rim, Vector3.zero, Vector3.forward, size * 0.55f, thick * 0.45f, 36, 7);
        s.Lathe(rim, V(0f, 0f, -thick * 1.9f), Vector3.forward, 24, H(0f, 0f), H(size * 0.1f, 0f), H(size * 0.17f, thick * 0.8f), H(size * 0.17f, thick * 3f), H(size * 0.1f, thick * 3.8f), H(0f, thick * 3.8f));
        for (int i = 0; i < spokes; i++)
        {
            float angle = i * 2f * Mathf.PI / spokes;
            Vector3 way = V(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            s.Lathe(spoke, Vector3.zero, way, 10, H(thick * 0.62f, size * 0.12f), H(thick * 0.5f, size * 0.3f), H(thick * 0.85f, size * 0.45f), H(thick * 0.5f, size * 0.62f), H(thick * 0.62f, size));
            if (handle > 0f) s.Lathe(spoke, way * size, way, 10, H(thick * 0.5f, thick * 0.8f), H(thick * 0.5f, handle * 0.25f), H(thick * 0.95f, handle * 0.5f), H(thick * 0.75f, handle * 0.85f), H(thick * 0.8f, handle * 0.95f), H(0f, handle));
            Rivet(s, Iron, way * size + Vector3.forward * thick * 0.92f, Vector3.forward, thick * 0.35f);
            Rivet(s, Iron, way * size - Vector3.forward * thick * 0.92f, Vector3.back, thick * 0.35f);
        }
        return s;
    }

    // A square drain in the floor with a round grate, polished every morning. Below it, it never dries.
    public static void Grate(Sculpt s, Vector3 middle, float half, Paint shaft)
    {
        const float deep = 0.42f, rim = -0.03f;
        Vector3 At(float x, float y, float z) => middle + V(x * half, y, z * half);
        Flat(s, Blood, Vector3.up, At(-1f, 0.08f - deep, -1f), At(1f, 0.08f - deep, -1f), At(1f, 0.08f - deep, 1f), At(-1f, 0.08f - deep, 1f));
        foreach (float side in Sides)
        {
            Flat(s, shaft, Vector3.right * -side, At(side, rim, -1f), At(side, rim, 1f), At(side, -deep, 1f), At(side, -deep, -1f));
            Flat(s, shaft, Vector3.forward * -side, At(-1f, rim, side), At(1f, rim, side), At(1f, -deep, side), At(-1f, -deep, side));
        }
        foreach (float size in new[] { 0.94f, 0.66f, 0.38f }) Hoop(s, Brass, At(0f, -0.012f, 0f), Vector3.up, size * half, 0.014f, 40, 7);
        s.Lathe(Brass, At(0f, -0.024f, 0f), Vector3.up, 20, H(half * 0.15f, 0f), H(half * 0.15f, 0.018f), H(half * 0.1f, 0.026f), H(0f, 0.026f));
        for (int i = 0; i < 12; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward;
            s.Tube(Brass, 0.01f, 6, At(way.x * 0.14f, -0.012f, way.z * 0.14f), At(way.x * 0.94f, -0.012f, way.z * 0.94f));
        }
        foreach (float x in Sides) foreach (float z in Sides) s.Box(Brass, At(x * 0.88f, -0.016f, z * 0.88f), V(half * 0.12f, 0.012f, half * 0.12f), 0.008f, null, 1);
    }

    // Origin in the vault. The light hangs 0.3 m below the drop.
    public static GameObject HangingLamp(string name, float drop)
    {
        var model = new Model(name);
        var s = new Sculpt();
        s.Lathe(Iron, Vector3.zero, Vector3.down, 18, H(0.12f, 0f), H(0.11f, 0.04f), H(0.03f, 0.08f), H(0f, 0.08f));
        Chain(s, Iron, V(0f, -0.06f, 0f), V(0f, -drop + 0.1f, 0f), 0.06f, 0.009f);
        s.Lathe(Brass, V(0f, -drop + 0.12f, 0f), Vector3.down, 20, H(0f, 0f), H(0.05f, 0.01f), H(0.06f, 0.08f), H(0.09f, 0.12f));
        s.Lathe(Enamel, V(0f, -drop, 0f), Vector3.down, 40, H(0.09f, 0f), H(0.2f, 0.05f), H(0.42f, 0.2f), H(0.46f, 0.27f));
        s.Lathe(Enamel.Times(1.1f), V(0f, -drop - 0.27f, 0f), Vector3.up, 40, H(0f, 0.24f), H(0.18f, 0.22f), H(0.4f, 0.075f), H(0.45f, 0f));
        Hoop(s, Brass, V(0f, -drop - 0.27f, 0f), Vector3.up, 0.45f, 0.013f, 48, 7);
        s.Lathe(Paint.Of("#f4f6ff", 0.3f, 0f, 3.2f), V(0f, -drop - 0.06f, 0f), Vector3.down, 20, H(0.03f, 0f), H(0.05f, 0.04f), H(0.085f, 0.11f), H(0.075f, 0.17f), H(0f, 0.2f));
        model.Part("Lamp", null, Vector3.zero, s);
        return model.Save();
    }

    // The lower part of a wall that is washed every day: glazed tiles between a plinth and a coloured band.
    public static void Washed(Sculpt s, WallFace f, float u0, float u1, float high, Paint tile, Paint grout, Paint plinth, Paint band, params Rect[] holes)
    {
        const float foot = 0.18f, trim = 0.16f;
        Wall(s, f, u0, u1, foot, high, tile, grout, 0.24f, holes);
        // Only what stands on the floor interrupts the plinth, and only what is high enough the band.
        void Strip(Paint paint, float low, float top, float stands, float bevel)
        {
            float left = u0;
            foreach (Rect hole in holes.Where(h => h.yMin < top - 0.01f && h.yMax > low + 0.01f).OrderBy(h => h.xMin).Append(Rect.MinMaxRect(u1, 0f, u1, 1f)))
            {
                if (hole.xMin - left > 0.02f)
                {
                    Flat(s, grout, f, left, hole.xMin, low, top, -0.03f);
                    int count = Mathf.Max(1, Mathf.RoundToInt((hole.xMin - left) / 0.75f));
                    for (int i = 0; i < count; i++) Block(s, paint.Times(R(0.9f, 1.05f)), f, Mathf.Lerp(left, hole.xMin, i / (float)count) + 0.003f, Mathf.Lerp(left, hole.xMin, (i + 1f) / count) - 0.003f, low, top, -0.03f, stands, bevel);
                }
                left = hole.xMax;
            }
        }
        Strip(plinth, 0f, foot, 0.045f, 0.025f);
        Strip(band, high, high + trim, 0.05f, 0.03f);
    }

    // A lever on a wall plate. Origin on the wall, front along +z. "Lever" stands up; turned 100 degrees around x it is pulled.
    public static GameObject Lever(string name, string word)
    {
        var model = new Model(name);
        var s = new Sculpt();
        var f = new WallFace(Vector3.zero, Vector3.left, Vector3.forward);
        Block(s, Enamel, f, -0.17f, 0.17f, -0.3f, 0.3f, 0f, 0.03f, 0.012f);
        Block(s, Iron, f, -0.055f, 0.055f, -0.2f, 0.2f, 0.028f, 0.075f, 0.012f);
        Block(s, Black, f, -0.018f, 0.018f, -0.17f, 0.17f, 0.07f, 0.079f, 0.002f);
        foreach (float u in Sides) foreach (float v in Sides) Rivet(s, Brass, f.At(u * 0.14f, v * 0.265f, 0.03f), Vector3.forward, 0.013f);
        s.Tube(Iron, 0.03f, 12, V(-0.06f, 0f, 0.09f), V(0.06f, 0f, 0.09f));
        Write(s, Letter, word, V(0f, -0.262f, 0.031f), Vector3.forward, Vector3.up, 0.036f, 0.0032f);
        model.Part("Plate", null, Vector3.zero, s);
        var arm = new Sculpt();
        arm.Lathe(Steel, Vector3.zero, Vector3.up, 12, H(0.017f, 0.02f), H(0.014f, 0.34f), H(0.02f, 0.35f));
        arm.Lathe(Paint.Of("#7c1822", 0.6f), Vector3.up * 0.35f, Vector3.up, 14, H(0.018f, 0f), H(0.027f, 0.015f), H(0.023f, 0.07f), H(0.028f, 0.125f), H(0.018f, 0.145f), H(0f, 0.15f));
        model.Part("Lever", null, V(0f, 0f, 0.09f), arm, Quaternion.Euler(-12f, 0f, 0f));
        return model.Save();
    }

    // ---- Letters

    // Strokes on a field 6 high. A dot is a very short stroke.
    static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
    {
        ['A'] = "0 0,2 6,4 0|0.75 2.2,3.25 2.2", ['B'] = "0 0,0 6,2.6 6,3.5 5.3,3.5 3.9,2.6 3.2,0 3.2|2.6 3.2,3.9 2.4,3.9 0.9,2.8 0,0 0", ['C'] = "3.8 5,2.9 6,1.2 6,0 4.7,0 1.3,1.2 0,2.9 0,3.8 1", ['D'] = "0 0,0 6,2.3 6,3.9 4.5,3.9 1.5,2.3 0,0 0",
        ['E'] = "3.4 6,0 6,0 0,3.4 0|0 3.1,2.8 3.1", ['F'] = "3.4 6,0 6,0 0|0 3.1,2.8 3.1", ['G'] = "3.8 5,2.9 6,1.2 6,0 4.7,0 1.3,1.2 0,2.9 0,3.9 1,3.9 2.7,2.4 2.7", ['H'] = "0 0,0 6|4 0,4 6|0 3.1,4 3.1", ['I'] = "0 0,0 6", ['J'] = "2.4 6,2.4 1.2,1.5 0,0.6 0,0 0.9",
        ['K'] = "0 0,0 6|3.7 6,0 2.5|1.4 3.5,3.9 0", ['L'] = "0 6,0 0,3.2 0", ['M'] = "0 0,0.3 6,2.5 1.6,4.7 6,5 0", ['N'] = "0 0,0 6,4 0,4 6", ['O'] = "1.3 0,0 1.4,0 4.6,1.3 6,2.9 6,4.2 4.6,4.2 1.4,2.9 0,1.3 0", ['P'] = "0 0,0 6,2.7 6,3.7 5.2,3.7 3.6,2.7 2.8,0 2.8",
        ['Q'] = "1.3 0,0 1.4,0 4.6,1.3 6,2.9 6,4.2 4.6,4.2 1.4,2.9 0,1.3 0|2.6 1.6,4.4 -0.5", ['R'] = "0 0,0 6,2.7 6,3.7 5.2,3.7 3.6,2.7 2.8,0 2.8|1.9 2.8,3.9 0", ['S'] = "3.6 5.1,2.7 6,1 6,0.1 5.2,0.1 4,1 3.3,2.8 2.8,3.7 2,3.7 0.9,2.8 0,0.9 0,0 0.9",
        ['T'] = "0 6,4 6|2 6,2 0", ['U'] = "0 6,0 1.4,1.2 0,2.8 0,4 1.4,4 6", ['V'] = "0 6,2 0,4 6", ['W'] = "0 6,1.2 0,2.7 4.6,4.2 0,5.4 6", ['X'] = "0 0,3.9 6|0 6,3.9 0", ['Y'] = "0 6,2 2.9,4 6|2 2.9,2 0", ['Z'] = "0 6,3.8 6,0 0,3.8 0",
        ['0'] = "1.3 0,0 1.4,0 4.6,1.3 6,2.5 6,3.8 4.6,3.8 1.4,2.5 0,1.3 0", ['1'] = "0 4.8,1.3 6,1.3 0", ['2'] = "0 4.8,1 6,2.6 6,3.6 5,3.5 3.8,0 0,3.7 0", ['3'] = "0 5.4,1.1 6,2.6 6,3.5 5.1,3.4 3.9,2.4 3.2,1.3 3.2|2.4 3.2,3.6 2.4,3.6 0.9,2.5 0,1 0,0 0.7", ['4'] = "2.9 0,2.9 6,0 1.9,4 1.9", ['5'] = "3.4 6,0.4 6,0.2 3.3,2.2 3.7,3.6 2.7,3.6 1.1,2.4 0,0 0.4", ['6'] = "3.4 5.5,2.2 6,0.9 5.2,0 3.4,0 1.2,1 0,2.6 0,3.6 1,3.6 2.4,2.6 3.4,1 3.4,0 2.4", ['7'] = "0 6,3.7 6,1.3 0", ['8'] = "1.2 3.2,0.2 4,0.2 5.2,1.1 6,2.5 6,3.4 5.2,3.4 4,2.4 3.2,1.2 3.2,0 2.2,0 0.9,1 0,2.6 0,3.6 0.9,3.6 2.2,2.4 3.2", ['9'] = "3.6 3.6,2.6 2.6,1 2.6,0 3.6,0 5,1 6,2.6 6,3.6 5,3.6 2.4,2 0", [':'] = "0 1,0 1.1|0 4,0 4.1", ['.'] = "0 0,0 0.1", ['-'] = "0 2.9,2 2.9",
    };

    static Vector2[][] Strokes(char letter) => Glyphs[letter].Split('|').Select(stroke => stroke.Split(',').Select(p => p.Split(' ')).Select(p => H(Number(p[0]), Number(p[1]))).ToArray()).ToArray();

    static float Number(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    // Raised letters around their middle, to be read by who looks at the surface.
    public static void Write(Sculpt s, Paint paint, string text, Vector3 middle, Vector3 outward, Vector3 up, float high, float thick, float shaky = 0f)
    {
        const float gap = 1.7f, space = 2.6f;
        Vector3 right = Vector3.Cross(up, -outward).normalized;
        float Wide(char c) => c == ' ' ? space - gap : Strokes(c).Max(stroke => stroke.Max(p => p.x));
        float x = -(text.Sum(c => Wide(c) + gap) - gap) / 2f, scale = high / 6f;
        foreach (char letter in text)
        {
            if (letter != ' ')
                foreach (Vector2[] stroke in Strokes(letter))
                    s.Tube(paint, thick, 5, stroke.Select(p => middle + right * ((x + p.x + Shake()) * scale) + up * ((p.y - 3f + Shake()) * scale)).ToArray());
            x += Wide(letter) + gap;
        }
        float Shake() => shaky > 0f ? R(-shaky, shaky) : 0f;
    }

    // An enamel plate as in a good bath house. Origin in the middle of its back, front along +z.
    public static GameObject Sign(string name, string word, float halfWide, Paint rim)
    {
        var model = new Model(name);
        var s = new Sculpt();
        var f = new WallFace(Vector3.zero, Vector3.left, Vector3.forward);
        const float half = 0.2f, cut = 0.07f;
        Vector2[] Shape(float less) => new[] { H(-halfWide + cut, -half + less), H(halfWide - cut, -half + less), H(halfWide - less, -half + cut), H(halfWide - less, half - cut), H(halfWide - cut, half - less), H(-halfWide + cut, half - less), H(-halfWide + less, half - cut), H(-halfWide + less, -half + cut) };
        Stone(s, rim, f, 0f, 0.025f, 0.008f, Shape(0f));
        Flat(s, rim, Vector3.back, Shape(0f).Select(p => f.At(p.x, p.y)).ToArray());
        Stone(s, Enamel, f, 0.02f, 0.036f, 0.006f, Shape(0.022f));
        Write(s, Letter, word, V(0f, 0f, 0.037f), Vector3.forward, Vector3.up, 0.15f, 0.0095f);
        foreach (float side in Sides) Rivet(s, Brass, V(side * (halfWide - 0.06f), 0f, 0.036f), Vector3.forward, 0.014f);
        model.Part("Sign", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- What does not come off

    // A smear along a line on the floor, broad where it was pulled slowly and torn at both ends.
    public static void Smear(Sculpt s, Paint paint, IReadOnlyList<Vector3> path, float half)
    {
        int count = path.Count;
        const int across = 6;
        float shift = R(0f, 9f);
        s.Sheet(paint, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (count - 1));
            Vector3 along = (path[Mathf.Min(i + 1, count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, side = V(along.z, 0f, -along.x);
            float wide = half * Mathf.Pow(Mathf.Sin(Mathf.Lerp(0.06f, 0.96f, r) * Mathf.PI), 0.5f) * (0.82f + 0.16f * Mathf.Sin(i * 1.7f + shift) + 0.1f * Mathf.Sin(i * 0.6f + shift * 2f)), at = c * 2f - 1f;
            return (path[i] + side * (at * wide) - Vector3.up * (Mathf.Abs(at) > 0.99f ? 0.005f : 0f), Vector3.up);
        }, count, across + 1);
    }

    public static Vector3[] Curve(int pieces, Func<float, Vector3> at) => Enumerable.Range(0, pieces + 1).Select(i => at(i / (float)pieces)).ToArray();

    // Drops that ran down a surface and stopped.
    public static void Drips(Sculpt s, Paint paint, Vector3 from, Vector3 to, Vector3 outward, int count, float longest)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 top = Vector3.Lerp(from, to, (i + R(0.2f, 0.8f)) / count);
            float far = R(0.2f, 1f) * longest;
            s.Tube(paint, new[] { top, top + Vector3.down * (far * 0.6f), top + Vector3.down * far + outward * 0.002f }, t => Mathf.Lerp(0.006f, 0.011f, t), 6);
        }
    }

    // Folded over and over: every towel with its round front.
    public static void Towels(Sculpt s, Vector3 foot, float turn, int count, Paint paint, float wide = 0.21f, float deep = 0.15f)
    {
        Quaternion q = Quaternion.Euler(0f, turn, 0f);
        for (int i = 0; i < count; i++)
        {
            Vector3 at = foot + Vector3.up * (0.036f + i * 0.069f) + q * V(R(-0.006f, 0.006f), 0f, R(-0.006f, 0.006f));
            s.Box(paint.Times(R(0.92f, 1.05f)), at, V(wide, 0.034f, deep), 0.032f, q, 3);
            s.Box(paint.Times(0.7f), at + q * V(0f, 0f, 0.012f), V(wide + 0.002f, 0.003f, deep - 0.01f), 0.002f, q, 1);
        }
    }
}
