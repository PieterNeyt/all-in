using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class Shots
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static Walker Host(float open)
    {
        (Model.Open, Model.Raised) = (open, 1f);
        GameObject made = global::Host.Build();
        var walker = made.AddComponent<Walker>();
        walker.Find(Speaker.Host, Walker.Hold.Side);
        foreach (Transform lid in made.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Lid"))) lid.localRotation = lid.localRotation * Quaternion.Euler(-16f, 0f, 0f);
        foreach (Transform eye in made.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Eye"))) eye.localRotation = Quaternion.identity;
        return walker;
    }

    static Mesh Box(Vector3 low, Vector3 high, Color color, bool isInside = false)
    {
        var (p, n, c, s, t) = (new List<Vector3>(), new List<Vector3>(), new List<Color>(), new List<Vector4>(), new List<int>());
        for (int axis = 0; axis < 3; axis++)
            foreach (float side in new[] { 0f, 1f })
            {
                Vector3 normal = default, a = default, b = default;
                normal[axis] = side * 2f - 1f; a[(axis + 1) % 3] = 1f; b[(axis + 2) % 3] = 1f;
                const int cut = 14;
                Vector3 size = high - low;
                for (int i = 0; i < cut; i++)
                    for (int k = 0; k < cut; k++)
                    {
                        int first = p.Count;
                        foreach ((int x, int y) in new[] { (0, 0), (1, 0), (1, 1), (0, 1) })
                        {
                            Vector3 at = a * ((i + x) / (float)cut) + b * ((k + y) / (float)cut); at[axis] = side;
                            p.Add(low + V(at.x * size.x, at.y * size.y, at.z * size.z)); n.Add(isInside ? -normal : normal);
                            c.Add(color * (axis == 1 ? 0.7f : 1f) * ((i + k) % 2 == 0 ? 1f : 0.82f)); s.Add(new Vector4(0.15f, 0f, 0f, 0f));
                        }
                        bool flip = side > 0f != isInside;
                        t.AddRange(flip ? new[] { first, first + 1, first + 2, first, first + 2, first + 3 } : new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                    }
            }
        var mesh = new Mesh(); mesh.SetVertices(p); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, s); mesh.SetTriangles(t, 0);
        return mesh;
    }

    static readonly Mesh Corridor = Box(V(-1.5f, 0f, -6f), V(1.5f, 3.6f, 16f), new Color(0.34f, 0.29f, 0.27f), true);
    static readonly Matrix4x4 Here = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one);
    static readonly Vector3 Warm = V(1f, 0.62f, 0.32f);

    static void Lamp(Vector3 at, float power, params (Vector3, Vector3, float)[] more) => Picture.Lamps = new[] { (at, Warm * power, 7f) }.Concat(more).ToArray();

    static Picture See(Walker host, Vector3 eye, Vector3 at, float lens, int wide = 640, int high = 360, params Mesh[] things)
    {
        var picture = new Picture(wide, high);
        picture.Draw(Corridor, Here, eye, at, lens);
        foreach (Mesh thing in things) picture.Draw(thing, Here, eye, at, lens);
        if (host != null) picture.Draw(host.transform, eye, at, lens);
        return picture;
    }

    // Where his light hangs: in front of the breast, a little aside.
    public static Vector3 LampOf(Vector3 face, Vector3 to) => face + (to - face).normalized * 0.24f + V(0.16f, -0.24f, 0f);

    public static void Main(string[] args)
    {
        string into = args[0]; Directory.CreateDirectory(into);
        Vector3 eye = V(0f, 1.76f, 0f);
        Walker calm = Host(0f), wide = Host(1f), some = Host(0.35f);
        foreach (string what in args.Skip(1))
        {
            if (what == "stand")
            {
                var parts = new List<Picture>();
                foreach (float far in new[] { 12f, 8f, 5f })
                {
                    Vector3 candle = CatchPose.Stand(calm, V(0.2f, 0f, far), Quaternion.Euler(0f, 180f, 0f), eye);
                    Lamp(candle + V(0f, 0.16f, -0.1f), 1.5f, (V(1f, 2.6f, -1f), Warm * 1.5f, 6f));
                    parts.Add(See(calm, eye, eye + V(0f, 0f, 1f), 68f));
                }
                Picture.Join(parts.ToArray(), 3).Save($"{into}/1-stands.png");
            }
            if (what == "run")
            {
                var (side, front) = (new List<Picture>(), new List<Picture>());
                for (int i = 0; i < 8; i++)
                {
                    float gone = i * CatchPose.Stride / 8f, z = 9f - gone;
                    CatchPose.Run(wide, V(0f, 0f, z), Quaternion.Euler(0f, 180f, 0f), gone, eye);
                    Picture.Lamps = new[] { (V(1.3f, 2.4f, z), V(1f, 0.9f, 0.8f) * 6f, 9f), (V(1f, 1f, z - 2f), V(1f, 0.9f, 0.8f) * 4f, 9f) };
                    side.Add(See(wide, V(1.45f, 1f, z), V(0f, 0.9f, z), 82f, 320, 300));
                    float far = 8f * (1f - i / 8f) + 0.7f;
                    CatchPose.Run(wide, V(0f, 0f, far), Quaternion.Euler(0f, 180f, 0f), 9f - far, eye);
                    Lamp(LampOf(wide.Head.TransformPoint(CatchPose.Face), eye), 1.1f, (V(1f, 2.6f, -1f), Warm * 1.5f, 6f));
                    front.Add(See(wide, eye, eye + V(0f, -0.08f, 1f), 68f, 480, 270));
                }
                Picture.Join(side.ToArray(), 4).Save($"{into}/2-sprint-side.png");
                Picture.Join(front.ToArray(), 4).Save($"{into}/3-sprint-seen.png");
            }
            if (what == "hold")
            {
                foreach ((string name, float high) in new[] { ("nerd", 1.76f), ("big", 1.4f) })
                {
                    var parts = new List<Picture>();
                    foreach ((Walker who, float near, float tilt) in new[] { (wide, 0.34f, 4f), (some, 0.32f, 7f), (calm, 0.3f, 10f), (calm, 0.27f, 15f) })
                    {
                        Vector3 me = V(0f, high, 0f), face = me + V(0.02f, 0.03f, near);
                        CatchPose.Bend(who, face, me, 0f, tilt, new[] { me + V(0.24f, -0.3f, 0.06f), me + V(-0.24f, -0.27f, 0.06f) });
                        Lamp(LampOf(face, me), 0.3f, (V(1f, 2.6f, -1f), Warm * 1.5f, 6f));
                        parts.Add(See(who, me, me + V(0f, 0f, 1f), 68f));
                    }
                    Picture.Join(parts.ToArray(), 2).Save($"{into}/4-holds-{name}.png");
                }
                Vector3 you = V(0f, 1.4f, 0f), at = you + V(0f, 0.03f, 0.4f);
                CatchPose.Bend(calm, at, you, 0f, 10f, new[] { you + V(0.24f, -0.3f, 0.06f), you + V(-0.24f, -0.27f, 0.06f) });
                Picture.Lamps = new[] { (V(1.3f, 2.4f, 0f), V(1f, 0.9f, 0.8f) * 6f, 9f) };
                Picture.Join(new[] { See(calm, V(1.45f, 1.1f, -0.6f), V(0f, 0.95f, 0.4f), 70f, 400, 400) }, 1).Save($"{into}/4-holds-side.png");
            }
            if (what == "under")
            {
                Mesh top = Box(V(-0.9f, 0.76f, -0.6f), V(0.9f, 0.82f, 0.45f), new Color(0.3f, 0.2f, 0.13f));
                Vector3 me = V(0f, 0.62f, -0.1f), face = V(0f, 0.6f, 0.56f);
                CatchPose.Hang(wide, face, me, 6f, new[] { V(0.35f, 0.84f, 0.45f), V(-0.35f, 0.84f, 0.45f) });
                Lamp(face + V(0.1f, -0.25f, -0.22f), 0.35f, (V(1f, 2.6f, 3f), Warm * 2f, 7f));
                var a = See(wide, me, me + V(0f, 0f, 1f), 68f, 640, 360, top);
                Picture.Lamps = new[] { (V(1.3f, 2.4f, 1f), V(1f, 0.9f, 0.8f) * 8f, 9f) };
                Picture.Join(new[] { a, See(wide, V(1.4f, 1.2f, 1.6f), V(0f, 0.9f, 0.2f), 68f, 640, 360, top) }, 2).Save($"{into}/5-under-table.png");
            }
            if (what == "carry")
            {
                var parts = new List<Picture>();
                for (int i = 0; i < 4; i++)
                {
                    float gone = i * 0.7f; Vector3 me = V(0f, 1.72f, -1f - gone), face = me + V(0.03f, 0.03f, 0.36f);
                    CatchPose.Bend(calm, face, me, 0f, 9f, new[] { me + V(0.22f, -0.3f, 0.06f), me + V(-0.22f, -0.28f, 0.06f) }, gone, 1f);
                    Lamp(LampOf(face, me), 0.3f, (V(1f, 2.6f, 3f), Warm * 2f, 7f));
                    parts.Add(See(calm, me, me + V(0.35f, -0.12f, 1f), 68f, 480, 270));
                }
                Picture.Join(parts.ToArray(), 4).Save($"{into}/6-carries.png");
            }
        }
        // Feet on the floor must not slide, and no foot may go through it.
        float slide = 0f, deep = 0f, headMoves = 0f; Vector3 was = default; Walker w = calm;
        for (int k = 0; k < 400; k++)
        {
            float gone = k * 0.0155f, phase = gone / CatchPose.Stride;
            CatchPose.Run(w, V(0f, 0f, gone), Quaternion.identity, gone, V(0f, 1.6f, 100f));
            Vector3 ball = w.Legs[0].End.TransformPoint(V(0f, -0.085f, 0.1f));
            deep = MathF.Max(deep, -ball.y);
            if (Mathf.Repeat(phase, 1f) < 0.25f && Mathf.Repeat(phase, 1f) > 0.01f) slide = MathF.Max(slide, MathF.Abs(ball.z - was.z));
            headMoves = MathF.Max(headMoves, MathF.Abs(w.Head.position.y - 1.42f));
            was = ball;
        }
        Console.WriteLine($"sprint, a frame of 1.5 cm: foot slides at most {slide * 1000f:0.0} mm, goes {deep * 1000f:0.0} mm into the floor, head goes up and down {headMoves * 1000f:0.0} mm");
    }
}
