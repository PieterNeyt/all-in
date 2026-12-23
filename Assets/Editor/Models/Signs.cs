using System;
using System.Linq;
using UnityEngine;

// Eight signs that you can name in one word. The outline alone tells them apart, so they also work in the dark.
// Wood: origin in the middle of the back, 0.02 thick, looks along +z. Iron: hangs from its origin, the middle 0.21 below it, the same on both sides.
public static class Signs
{
    public static readonly string[] Names = { "Moon", "Crown", "Fish", "Eye", "Hand", "Boot", "Ladder", "Snake" };

    static readonly Paint Wood = Paint.Of("#3a261b", 0.25f).With(Pattern.Wood, "#1d120c", 1f), Cut = Paint.Of("#d0ae7c", 0.1f), Iron = Paint.Of("#1c1b20", 0.5f, 0.6f), Gilt = Paint.Of("#c99a45", 0.45f, 0.5f);

    const float Drop = 0.21f;

    // One pull of the chisel: a line with a thickness from start to end.
    readonly struct Stroke
    {
        public readonly Vector3[] Path;
        public readonly Func<float, float> Thick;
        public Stroke(Func<float, float> thick, params Vector3[] path) => (Path, Thick) = (path, thick);
    }

    static Vector3 P(float x, float y) => new Vector3(x, y, 0f);

    static Stroke Line(float thick, params Vector3[] path) => new Stroke(_ => thick, path);

    static Stroke Dot(float x, float y, float thick) => new Stroke(_ => thick, P(x, y), P(x, y + 0.0001f));

    static Vector3[] Bow(int steps, Func<float, Vector3> at) => Enumerable.Range(0, steps + 1).Select(i => at(i / (float)steps)).ToArray();

    // The strokes, and where the iron one hangs.
    static (Stroke[] strokes, Vector3 hang) Drawing(string name)
    {
        switch (name)
        {
            case "Moon":
                return (new[] { new Stroke(t => Mathf.Lerp(0.011f, 0.04f, Mathf.Sin(t * Mathf.PI)), Bow(32, t =>
                {
                    float angle = Mathf.Lerp(35f, 325f, t) * Mathf.Deg2Rad;
                    return P(0.02f + Mathf.Cos(angle) * 0.1f, Mathf.Sin(angle) * 0.1f);
                })) }, P(0f, 0.1f));
            case "Crown":
                return (new[]
                {
                    Line(0.014f, P(-0.1f, -0.055f), P(-0.13f, 0.065f), P(-0.06f, -0.01f), P(0f, 0.1f), P(0.06f, -0.01f), P(0.13f, 0.065f), P(0.1f, -0.055f)),
                    Line(0.019f, P(-0.1f, -0.095f), P(0.1f, -0.095f)), Line(0.013f, P(-0.1f, -0.055f), P(0.1f, -0.055f)), Dot(-0.13f, 0.075f, 0.022f), Dot(0f, 0.11f, 0.025f), Dot(0.13f, 0.075f, 0.022f),
                }, P(0f, 0.11f));
            case "Fish":
                return (new[]
                {
                    new Stroke(t => Mathf.Lerp(0.014f, 0.062f, Mathf.Pow(Mathf.Sin(Mathf.Lerp(0.1f, 0.97f, t) * Mathf.PI), 0.8f)), Bow(10, t => P(Mathf.Lerp(-0.125f, 0.075f, t), 0f))),
                    new Stroke(t => Mathf.Lerp(0.013f, 0.022f, t), P(0.07f, 0f), P(0.135f, 0.065f)), new Stroke(t => Mathf.Lerp(0.013f, 0.022f, t), P(0.07f, 0f), P(0.135f, -0.065f)),
                    new Stroke(t => Mathf.Lerp(0.02f, 0.011f, t), P(-0.04f, 0.05f), P(0.02f, 0.095f)),
                }, P(-0.02f, 0.06f));
            case "Eye":
                Vector3 Lid(float t, float way) => P(Mathf.Lerp(-0.14f, 0.14f, t), way * 0.075f * Mathf.Sin(t * Mathf.PI));
                return (new[]
                {
                    Line(0.013f, Bow(10, t => Lid(t, 1f))), Line(0.013f, Bow(10, t => Lid(t, -1f))), Dot(0f, 0f, 0.036f), Line(0.0145f, P(0f, -0.075f), P(0f, 0f)),
                    Line(0.0145f, P(-0.07f, 0.055f), P(-0.095f, 0.115f)), Line(0.0145f, P(0f, 0.075f), P(0f, 0.14f)), Line(0.0145f, P(0.07f, 0.055f), P(0.095f, 0.115f)),
                }, P(0f, 0.14f));
            case "Hand":
                return (new[]
                {
                    Line(0.047f, P(-0.012f, -0.075f), P(0.012f, -0.06f)), Line(0.0135f, P(-0.035f, -0.04f), P(-0.068f, 0.065f)), Line(0.0145f, P(-0.012f, -0.04f), P(-0.024f, 0.115f)),
                    Line(0.0145f, P(0.014f, -0.04f), P(0.022f, 0.12f)), Line(0.0135f, P(0.035f, -0.045f), P(0.067f, 0.08f)), Line(0.0155f, P(0.03f, -0.08f), P(0.115f, -0.01f)),
                }, P(0.022f, 0.12f));
            case "Boot":
                return (new[]
                {
                    Line(0.038f, P(-0.045f, 0.1f), P(-0.04f, -0.06f)), new Stroke(t => Mathf.Lerp(0.04f, 0.011f, t * t), P(-0.04f, -0.075f), P(0.03f, -0.085f), P(0.085f, -0.085f), P(0.125f, -0.06f), P(0.13f, -0.025f)),
                    Line(0.014f, P(-0.1f, 0.12f), P(0.01f, 0.12f)), Line(0.014f, P(-0.066f, -0.1f), P(-0.066f, -0.13f)),
                }, P(-0.045f, 0.125f));
            case "Ladder":
                return (new[] { Line(0.0135f, P(-0.075f, -0.145f), P(-0.06f, 0.145f)), Line(0.0135f, P(0.075f, -0.145f), P(0.06f, 0.145f)) }
                    .Concat(new[] { -0.105f, -0.035f, 0.035f, 0.105f }.Select(y => Line(0.0135f, P(-0.065f, y), P(0.065f, y)))).ToArray(), P(0f, 0.105f));
            case "Snake":
                return (new[]
                {
                    new Stroke(t => Mathf.Lerp(0.011f, 0.021f, Mathf.Min(t * 2.5f, 1f)), Bow(22, t => P(Mathf.Sin(t * 2.5f * Mathf.PI) * -0.075f * Mathf.Lerp(1.15f, 0.8f, t), Mathf.Lerp(-0.135f, 0.095f, t)))),
                    Line(0.028f, P(-0.058f, 0.098f), P(-0.035f, 0.112f)), Line(0.013f, P(-0.02f, 0.112f), P(0.03f, 0.115f), P(0.055f, 0.138f)), Line(0.013f, P(0.03f, 0.115f), P(0.058f, 0.096f)),
                }, P(-0.045f, 0.115f));
            default:
                throw new ArgumentException("No such sign: " + name);
        }
    }

    static void Draw(Volume shape, Stroke[] strokes, Vector3 middle, float more, bool isCarved)
    {
        foreach (Stroke stroke in strokes)
            for (int i = 0; i < stroke.Path.Length - 1; i++)
            {
                float last = stroke.Path.Length - 1f, from = stroke.Thick(i / last) + more, to = stroke.Thick((i + 1) / last) + more;
                Vector3 a = middle + stroke.Path[i], b = middle + stroke.Path[i + 1];
                if (isCarved) shape.CarveLimb(a, b, from, to, 0.002f);
                else shape.Limb(a, b, from, to, 0.004f);
            }
    }

    // Everything thicker than the plate is sawn off flat.
    static Volume Flat(Stroke[] strokes, Vector3 middle, float more, float half, float worn)
    {
        var shape = new Volume();
        Draw(shape, strokes, middle, more, false);
        return shape.Cut(middle + Vector3.forward * half, Vector3.forward, worn).Cut(middle + Vector3.back * half, Vector3.back, worn);
    }

    public static GameObject InWood(string name)
    {
        Stroke[] strokes = Drawing(name).strokes;
        var model = new Model($"Sign {name} wood");
        var s = new Sculpt();
        Vector3 middle = Vector3.forward * 0.013f;
        // Cut right through a dark board, with pale wood behind it.
        Volume board = Flat(strokes, middle, 0.031f, 0.007f, 0.005f);
        Draw(board, strokes, middle, 0f, true);
        board.Skin(s, Wood, 0.0085f);
        Flat(strokes, Vector3.forward * 0.0045f, 0.018f, 0.0045f, 0.001f).Skin(s, Cut, 0.012f);
        model.Part("Sign", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject InIron(string name)
    {
        (Stroke[] strokes, Vector3 hang) = Drawing(name);
        var model = new Model($"Sign {name} iron");
        var s = new Sculpt();
        Vector3 middle = Vector3.down * Drop;
        Flat(strokes, middle, 0.003f, 0.0065f, 0.004f).Skin(s, Iron, 0.0085f);
        // Gilded on both faces, worn off along the edge.
        Flat(strokes, middle, -0.0035f, 0.0085f, 0.002f).Skin(s, Gilt, 0.0085f);
        s.Tube(Iron, 0.0045f, 10, middle + hang, P(hang.x * 0.4f, -0.035f), P(0f, -0.02f));
        s.Tube(Iron, 0.0045f, 10, Bow(20, t => P(Mathf.Sin(t * 2f * Mathf.PI) * 0.014f, -0.007f - Mathf.Cos(t * 2f * Mathf.PI) * 0.014f)));
        model.Part("Sign", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject[] All() => Names.SelectMany(n => new[] { InWood(n), InIron(n) }).ToArray();
}
