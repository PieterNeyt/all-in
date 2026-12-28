using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Bark that grows over a part of a body, made on the skin of that part itself so that it fits everybody: a crust, creeping roots before it, and twigs through it.
// Every point also knows where it comes out of the skin and how far the woods have to be with somebody (0 to 1) before it is there: WoodsBark.shader does the rest.
public class WoodsBarkShapes
{
    public enum Place { Face, Chest, Arm, Hand, Dead }

    // Further than anybody ever gets: never there.
    const float Never = 1.2f;

    // Thick: how far the crust stands off. The rest is how many.
    static (float thick, int twigs, int roots, float longest) Of(Place place) => place switch
    {
        Place.Face => (0.0085f, 34, 26, 0.13f), Place.Chest => (0.011f, 16, 10, 0.17f), Place.Arm => (0.009f, 12, 10, 0.1f), Place.Hand => (0.0046f, 8, 10, 0.045f), _ => (0.014f, 110, 60, 0.2f),
    };

    static readonly Paint Bark = Paint.Of("#77705f", 0.3f), Root = Paint.Of("#3a2a24", 0.55f), Twig = Paint.Of("#4c453a", 0.3f);

    public readonly Sculpt Shape = new Sculpt();
    // For every point: where it grows from, and when.
    public readonly List<Vector4> Own = new List<Vector4>();

    // Up to here it is crust, after it wood.
    public readonly int CrustEnd;

    readonly Vector3[] points, normals;
    readonly float[] when;
    readonly Place place;
    readonly System.Random random;
    readonly float top;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    // Grows: whether something can grow on this point, so not on glasses or a camera. EyeAt: the right eye of this face, in the measure of its head.
    public WoodsBarkShapes(Vector3[] points, Vector3[] normals, int[] corners, Func<int, bool> grows, Place place, Vector3 eyeAt, int seed)
    {
        (this.points, this.normals, this.place, random) = (points, normals, place, new System.Random(seed));
        top = points.Max(p => p.y);
        when = points.Select((p, i) => !grows(i) ? 9f : When(p, eyeAt) + 0.55f * (Flesh.Noise(p + Vector3.one * seed, 17f) - 0.42f)).ToArray();
        Crust(corners);
        CrustEnd = Shape.Count;
        (_, int twigs, int roots, float longest) = Of(place);
        int[] there = Enumerable.Range(0, points.Length).Where(i => when[i] < 0.95f).ToArray();
        for (int i = 0; i < roots; i++) Creep(there[random.Next(there.Length)]);
        for (int i = 0; i < twigs; i++)
        {
            int at = there[random.Next(there.Length)];
            // A few large ones, most of them small, and those out of the crown of the head like horns.
            float length = longest * Mathf.Lerp(0.22f, 1f, Mathf.Pow(R(0f, 1f), 2.4f));
            if (place == Place.Face && points[at].y < 0.24f && points[at].z > 0.04f) length *= 0.45f;
            Vector3 way = (normals[at] + V(R(-0.5f, 0.5f), place == Place.Dead ? 0.35f : R(-0.2f, 0.6f), R(-0.5f, 0.5f))).normalized;
            Branch(points[at] - normals[at] * 0.003f, way, length, 0.0012f + length * 0.034f, when[at] + 0.05f, length > 0.05f ? 2 : 1);
        }
    }

    float When(Vector3 p, Vector3 eye)
    {
        switch (place)
        {
            case Place.Hand:
                return 0.12f + 0.4f * Mathf.InverseLerp(-0.03f, -0.17f, p.y);
            case Place.Arm:
                return 0.2f + 0.45f * Mathf.InverseLerp(-0.24f, 0f, p.y);
            case Place.Chest:
                return p.y < top - 0.17f ? 9f : 0.3f + 0.55f * Mathf.InverseLerp(top - 0.02f, top - 0.15f, p.y);
            case Place.Face:
                // Up from the neck, and last of all what makes a face of it. His eyes and his lips stay.
                float toEye = V((Mathf.Abs(p.x) - eye.x) / 1.25f, p.y - eye.y, 0.6f * Mathf.Min(0f, p.z - eye.z)).magnitude, toMouth = V(p.x / 1.7f, p.y - 0.089f, 0f).magnitude;
                if (p.z > 0.03f && (toEye < 0.026f || toMouth < 0.019f)) return 9f;
                return 0.22f + 0.42f * Mathf.InverseLerp(-0.03f, 0.3f, p.y) + 0.3f * Flesh.Step(0f, 0.09f, p.z) - 0.12f * Flesh.Step(0.05f, 0.08f, Mathf.Abs(p.x));
            default:
                return 0.45f;
        }
    }

    int Add(Vector3 point, Vector3 normal, Paint paint, Vector3 from, float at)
    {
        Own.Add(new Vector4(from.x, from.y, from.z, at));
        return Shape.Add(point, normal, paint);
    }

    void Crust(int[] corners)
    {
        float thick = Of(place).thick;
        var number = new Dictionary<int, int>();
        int Point(int i)
        {
            if (number.TryGetValue(i, out int known)) return known;
            Vector3 p = points[i], n = normals[i];
            // Ridges along the limb, as on a trunk.
            float ridge = Mathf.Abs(Flesh.Noise(V(p.x * 85f, p.y * 22f, p.z * 85f), 1f) - 0.5f) * 2f;
            return number[i] = Add(p + n * (thick * (0.35f + 1.1f * ridge)), n, Bark, p - n * 0.0015f, when[i]);
        }
        for (int t = 0; t < corners.Length; t += 3)
            if (when[corners[t]] < Never && when[corners[t + 1]] < Never && when[corners[t + 2]] < Never) Shape.Exactly(Point(corners[t]), Point(corners[t + 1]), Point(corners[t + 2]));
    }

    int Nearest(Vector3 p)
    {
        int best = 0;
        float least = float.MaxValue;
        for (int i = 0; i < points.Length; i++)
        {
            float far = (points[i] - p).sqrMagnitude;
            if (far < least) (least, best) = (far, i);
        }
        return best;
    }

    // Thin roots under the skin, a little ahead of the bark.
    void Creep(int from)
    {
        const float step = 0.0085f;
        var path = new List<Vector3>();
        var times = new List<float>();
        Vector3 at = points[from], way = Vector3.Cross(normals[from], V(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f))).normalized;
        float begins = when[from] - 0.16f;
        int steps = random.Next(9, 17);
        for (int k = 0; k < steps; k++)
        {
            int near = Nearest(at);
            Vector3 n = normals[near];
            at -= n * Vector3.Dot(at - points[near], n);
            if ((at - points[near]).magnitude > 0.03f || when[near] > Never) break;
            path.Add(at + n * 0.0006f);
            times.Add(begins + 0.2f * k / steps);
            way = Vector3.ProjectOnPlane(way + 0.75f * V(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)), n).normalized;
            at += way * step;
        }
        if (path.Count < 4) return;
        float thick = R(0.0011f, 0.0024f);
        int first = Shape.Count;
        Cord(Root, path, t => thick * (1f - t), 4);
        for (int i = first; i < Shape.Count; i++)
        {
            int k = (i - first) / 5;
            Own.Add(new Vector4(path[k].x, path[k].y, path[k].z, times[k]));
        }
    }

    // Open where it comes out of the skin, and it ends in a point.
    void Cord(Paint paint, IReadOnlyList<Vector3> path, Func<float, float> radius, int sides) => Shape.Sheet(paint, (r, c) =>
    {
        int k = Mathf.RoundToInt(r * (path.Count - 1));
        Vector3 along = (path[Mathf.Min(k + 1, path.Count - 1)] - path[Mathf.Max(k - 1, 0)]).normalized, x = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(along, x);
        float angle = c * 2f * Mathf.PI;
        Vector3 outward = x * Mathf.Cos(angle) + y * Mathf.Sin(angle);
        return (path[k] + outward * radius(r), outward);
    }, path.Count, sides + 1);

    void Branch(Vector3 from, Vector3 way, float length, float thick, float at, int deeper)
    {
        var path = new Vector3[length < 0.05f ? 4 : 6];
        Vector3 p = from, aim = way;
        for (int k = 0; k < path.Length; k++)
        {
            path[k] = p;
            // It breaks off to another side at every knot.
            aim = (aim + 0.55f * V(R(-1f, 1f), R(-0.8f, 1f), R(-1f, 1f))).normalized;
            p += aim * (length / (path.Length - 1));
        }
        int first = Shape.Count;
        Cord(Twig, path, t => thick * (1f - t * t) * (1f + 0.25f * Mathf.Abs(Mathf.Sin(t * 13f))), length < 0.05f ? 3 : 5);
        // All of it out of the same knot, the end last.
        for (int i = first; i < Shape.Count; i++) Own.Add(new Vector4(from.x, from.y, from.z, at + 0.12f * (Shape.Points[i] - from).magnitude / length));
        if (deeper == 0 || length < 0.018f) return;
        for (int i = 0; i < 2; i++)
        {
            int knot = random.Next(1, path.Length - 1);
            Branch(path[knot], (path[knot + 1] - path[knot]).normalized + 0.9f * V(R(-1f, 1f), R(-0.4f, 1f), R(-1f, 1f)), length * R(0.35f, 0.6f), thick * 0.6f, at + 0.1f, deeper - 1);
        }
    }
}
