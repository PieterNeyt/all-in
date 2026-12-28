using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static LootModels;

// What should not be for sale: an eye that was kept, and a woman whom somebody could not stand.
public static class LootRare
{
    public static string All() => string.Join("\n", new[] { EyeJar(), GoldFrame() }.Select(m => Model.Report(m, 60000)));

    static Color C(string hex) => Paint.Of(hex).Color;
    static float Soft(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
    static float Rough(float x, float y, float size) => Mathf.PerlinNoise(x * size + 53.1f, y * size + 27.7f);

    // A sheet of which every point has a paint and a colour of its own.
    static void Net(Sculpt s, int rows, int columns, Func<int, int, (Vector3 point, Vector3 normal, Paint paint, Color color)> at)
    {
        int first = s.Count, next = 0;
        var colors = new List<Color>();
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                var one = at(r, c);
                s.Add(one.point, one.normal, one.paint);
                colors.Add(one.color);
            }
        s.Shade(first, (p, n, c) => colors[next++]);
        for (int r = 0; r < rows - 1; r++)
            for (int c = 0; c < columns - 1; c++)
            {
                int a = first + r * columns + c, b = a + columns;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
    }

    // A line that lies on something, two triangles for each step.
    static void Line(Sculpt s, Paint paint, Vector3[] path, Func<float, Vector3> out_, Func<float, float> wide)
    {
        int first = s.Count, last = path.Length - 1;
        for (int i = 0; i <= last; i++)
        {
            float t = i / (float)last;
            Vector3 aside = Vector3.Cross(path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)], out_(t)).normalized * wide(t);
            s.Add(path[i] - aside, out_(t), paint);
            s.Add(path[i] + aside, out_(t), paint);
        }
        for (int i = 0; i < last; i++)
        {
            s.Triangle(first + i * 2, first + i * 2 + 1, first + i * 2 + 2);
            s.Triangle(first + i * 2 + 1, first + i * 2 + 2, first + i * 2 + 3);
        }
    }

    // A path with soft corners.
    static Vector3[] Bend(Vector3[] path, int steps)
    {
        var all = new List<Vector3>();
        for (int i = 0; i < path.Length - 1; i++)
        {
            Vector3 a = path[Mathf.Max(i - 1, 0)], b = path[i], c = path[i + 1], d = path[Mathf.Min(i + 2, path.Length - 1)];
            for (int k = 0; k < steps; k++)
            {
                float t = k / (float)steps;
                all.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t)));
            }
        }
        all.Add(path[path.Length - 1]);
        return all.ToArray();
    }

    static void Lighter(Sculpt s, float worth) => Sculpt.Lighten(worth, s);

    // Slim allows a thing of this size a thousand triangles and would melt what is painted: it goes in as it is, and still gets its simpler shapes for far away.
    static void Part(Model model, string name, Sculpt s, Material other = null)
    {
        Transform part;
        Model.ForFilm = true;
        try { part = model.Part(name, null, Vector3.zero, s); }
        finally { Model.ForFilm = false; }
        _ = model.Root;
        Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
        Slim.Levels(mesh, 2f);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        if (other == null) return;
        (part.GetComponent<MeshRenderer>().sharedMaterial, part.GetComponent<MeshRenderer>().shadowCastingMode) = (other, ShadowCastingMode.Off);
    }

    static Material Clear(string name, Color color, float gloss, int queue)
    {
        string path = Model.Folder + "/" + name + ".mat";
        var clear = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (clear == null)
        {
            clear = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(clear, path);
        }
        clear.color = color;
        clear.renderQueue = (int)RenderQueue.Transparent + queue;
        clear.SetOverrideTag("RenderType", "Transparent");
        clear.SetFloat("_Surface", 1f);
        clear.SetFloat("_SrcBlend", (float)BlendMode.One);
        clear.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        clear.SetFloat("_ZWrite", 0f);
        clear.SetFloat("_Smoothness", gloss);
        clear.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        clear.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        EditorUtility.SetDirty(clear);
        AssetDatabase.SaveAssetIfDirty(clear);
        return clear;
    }

    // ---- It turned towards you when you were not looking. 16 x 25 x 16 cm.

    static readonly Paint Seal = Paint.Of("#4a100c", 0.36f), Glassy = Paint.Of("#39443a", 0.85f), Wet = Paint.Of("#b9ad86", 0.82f), Murk = Paint.Of("#77672a", 0.3f), Label = Paint.Of("#a8946a", 0.08f), Ink = Paint.Of("#1d120b", 0.1f), Nerve = Paint.Of("#a98a66", 0.6f), Muscle = Paint.Of("#6b2a1e", 0.6f);

    public static GameObject EyeJar()
    {
        const float Fill = 0.166f, In = 0.0715f;
        var s = new Sculpt();
        // The far side of the fluid, seen from inside: nobody looks through it.
        Net(s, 24, 49, (r, c) =>
        {
            float y = Mathf.Lerp(0.017f, Fill, r / 23f), a = c / 48f * 2f * Mathf.PI;
            Vector3 n = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
            float cloud = Patches(n * 0.07f + V(0f, y, 0f), 34f), low = 1f - Soft(0.018f, 0.075f, y + 0.02f * cloud);
            Color color = Color.Lerp(C("#8d7a30"), C("#4c4016"), Mathf.Clamp01(cloud * 1.3f - 0.2f));
            return (n * In + V(0f, y, 0f), -n, Murk, Color.Lerp(color, C("#1f180b"), low * 0.85f));
        });
        // What sank to the bottom in all those years.
        Net(s, 9, 41, (r, c) =>
        {
            float a = c / 40f * 2f * Mathf.PI, far = r / 8f;
            Vector3 p = V(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (far * In);
            float up = 0.019f + 0.007f * Patches(p, 55f) + 0.003f * Rough(p.x, p.z, 160f);
            return (p + V(0f, up, 0f), V(Rough(p.x, p.z, 90f) - 0.5f, 1.4f, Rough(p.z, p.x, 90f) - 0.5f).normalized, Murk, Color.Lerp(C("#5b4a22"), C("#241a0c"), Patches(p, 140f)));
        });
        // The foot is so thick that no light gets through.
        s.Lathe(Glassy, Vector3.zero, Vector3.up, 40, P(0f, 0.004f), P(0.055f, 0.0035f), P(0.062f, 0f), P(0.07f, 0f), P(0.0755f, 0.002f), P(0.0782f, 0.0065f), P(0.0785f, 0.012f), P(0.0775f, 0.017f), P(0.0755f, 0.0195f), P(In, 0.02f));

        Eye(s, V(0.007f, 0.117f, 0.03f), 0.0262f);
        Tag(s);
        Cap(s);

        var fluid = new Sculpt();
        fluid.Lathe(Murk, Vector3.zero, Vector3.up, 40, P(In, 0.02f), P(In, 0.06f), P(In, 0.11f), P(In, Fill + 0.0012f), P(In - 0.0015f, Fill), P(In * 0.6f, Fill - 0.0004f), P(0f, Fill - 0.0004f));
        var glass = new Sculpt();
        glass.Lathe(Glassy, Vector3.zero, Vector3.up, 48, P(0.0755f, 0.0195f), P(0.0765f, 0.03f), P(0.077f, 0.08f), P(0.077f, 0.14f), P(0.0765f, 0.166f), P(0.0745f, 0.178f), P(0.0695f, 0.1885f), P(0.0625f, 0.1965f), P(0.0575f, 0.203f), P(0.056f, 0.209f), P(0.057f, 0.2135f));
        // The inside of the wall behind it, above the fluid.
        Vector2[] inside = { P(In, Fill), P(0.0705f, 0.174f), P(0.068f, 0.181f), P(0.063f, 0.188f), P(0.057f, 0.194f), P(0.053f, 0.2f), P(0.051f, 0.205f), P(0.051f, 0.21f), P(0.051f, 0.214f) };
        Net(glass, 9, 41, (r, c) =>
        {
            Vector3 n = Quaternion.Euler(0f, c * 9f, 0f) * Vector3.forward;
            return (n * inside[r].x + V(0f, inside[r].y, 0f), (-n + V(0f, r > 0 && r < 6 ? -0.7f : 0f, 0f)).normalized, Glassy, Glassy.Color);
        });
        var model = new Model(Goods.Of(Good.EyeJar).Name);
        Soil(s, 0, 0.12f);
        Lighter(s, 2.6f);
        Part(model, "Body", s);
        Part(model, "Fluid", fluid, Clear("Jar fluid", new Color(0.52f, 0.4f, 0.05f, 0.34f), 0.6f, -1));
        Part(model, "Glass", glass, Clear("Jar glass", new Color(0.62f, 0.7f, 0.58f, 0.09f), 0.95f, 0));
        return model.Save();
    }

    // As it came out: with its nerve, what is left of the muscles, and gone cloudy.
    static void Eye(Sculpt s, Vector3 middle, float size)
    {
        int from = s.Count;
        float Vein(float a, float up)
        {
            float best = 0f;
            for (int i = 0; i < 13; i++)
            {
                float way = i * 27.7f + 16f * Mathf.Sin(up * 5f + i * 2.1f) + 6f * Mathf.Sin(up * 13f + i), wide = Mathf.Lerp(1.1f, 4.2f, Mathf.Clamp01((up - 0.55f) / 1.6f));
                float reach = Soft(0.62f + 0.22f * Rough(i, 3f, 0.77f), 1.25f, up);
                best = Mathf.Max(best, reach * Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a, way) * Mathf.Sin(up) / wide, 2f)));
            }
            return best;
        }
        // Made along z with a radius of one, the iris at the front.
        Net(s, 46, 73, (r, c) =>
        {
            float angle = Mathf.Lerp(0.46f, Mathf.PI, r / 45f), a = c * 5f;
            Vector3 n = V(Mathf.Sin(angle) * Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(angle) * Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(angle));
            float cloud = Patches(n, 2.2f), back = Soft(1.1f, 2.5f, angle), vein = Vein(a, angle);
            Color color = Color.Lerp(C("#cdc19a"), C("#9c8550"), cloud * 0.75f);
            color = Color.Lerp(color, C("#8a4a34"), back * 0.55f + 0.25f * Soft(0.5f, 0.75f, Patches(n + V(2f, 1f, 0f), 3.7f)));
            color = Color.Lerp(color, C("#6e6a55"), Soft(0.62f, 0.47f, angle) * 0.8f);
            return (n * (1f - 0.02f * Rough(n.x + n.z, n.y, 4f)), n, Wet, Color.Lerp(color, C("#6a0f0b"), vein * 0.85f));
        });
        // The iris lies a little deeper than the edge of the white, in fibres.
        Net(s, 15, 97, (r, c) =>
        {
            float far = r / 14f, a = c / 96f * 2f * Mathf.PI, fibre = Mathf.PerlinNoise(Mathf.Cos(a) * 9f + 20f, Mathf.Sin(a) * 9f + 20f + far * 0.7f);
            Color iris = Color.Lerp(C("#36474a"), C("#93a199"), Soft(0.25f, 0.75f, fibre));
            iris = Color.Lerp(iris, C("#6f5a2c"), 0.65f * Soft(0.62f, 0.42f, far + 0.12f * fibre));
            iris = Color.Lerp(iris, C("#141b1b"), Soft(0.82f, 1f, far) * 0.85f);
            iris = Color.Lerp(C("#07080a"), iris, Soft(0.36f, 0.43f, far + 0.03f * Mathf.Sin(a * 3f)));
            // Milk over it, as in everything that is dead.
            iris = Color.Lerp(iris, C("#a9ae9c"), 0.1f + 0.35f * Soft(0.45f, 0.7f, Patches(V(Mathf.Cos(a) * far, Mathf.Sin(a) * far, 0f), 1.4f)));
            return (V(Mathf.Cos(a) * far * 0.46f, Mathf.Sin(a) * far * 0.46f, Mathf.Lerp(0.95f, 0.888f, far * far)), V(Mathf.Cos(a) * 0.3f * far, Mathf.Sin(a) * 0.3f * far, 1f).normalized, Wet, iris);
        });
        // Vessels that lie on top.
        for (int i = 0; i < 9; i++)
        {
            float a = 20f + i * 41f;
            Vector3[] path = Enumerable.Range(0, 9).Select(k =>
            {
                float t = k / 8f, up = Mathf.Lerp(2.1f, 0.72f + 0.05f * (i % 4), t), b = (a + 15f * Mathf.Sin(t * 7f + i) + 7f * Mathf.Sin(t * 17f + i * 3f)) * Mathf.Deg2Rad;
                return V(Mathf.Sin(up) * Mathf.Cos(b), Mathf.Sin(up) * Mathf.Sin(b), Mathf.Cos(up)) * 0.992f;
            }).ToArray();
            Rod(s, Paint.Of("#74150f", 0.75f), path, t => 0.021f * (1f - 0.8f * t), 5);
        }
        Quaternion turn = Quaternion.LookRotation(V(0.42f, 0.06f, 1f)) * Quaternion.Euler(0f, 0f, 24f);
        s.Move(from, middle, turn, size);

        Vector3 Out(float x, float y, float z) => middle + turn * (V(x, y, z) * size);
        from = s.Count;
        Vector3[] smooth = Bend(new[] { Out(0f, 0f, -0.86f), Out(-0.1f, -0.05f, -1.15f), middle + V(-0.031f, -0.01f, -0.021f), middle + V(-0.043f, -0.026f, -0.012f), middle + V(-0.0465f, -0.045f, 0.004f), middle + V(-0.038f, -0.061f, 0.014f), middle + V(-0.026f, -0.069f, 0.014f) }, 6);
        var nerve = new Volume();
        float Thick(int i) => Mathf.Lerp(0.0066f, 0.0046f, i / (float)smooth.Length);
        for (int i = 0; i < smooth.Length - 1; i++) nerve.Limb(smooth[i], smooth[i + 1], Thick(i), Thick(i + 1), 0.002f);
        // Its sheath is wrinkled and full of small vessels.
        nerve.Fold(p => 0.0011f * (Patches(p, 210f) - 0.5f) + 0.0005f * Mathf.Sin((p.x + p.y * 1.4f) * 900f));
        nerve.Skin(s, Nerve, 0.0022f);
        s.Shade(from, (p, n, c) => Color.Lerp(Color.Lerp(c, C("#5b2a1c"), Soft(0.4f, 0.75f, Patches(p, 120f))), C("#3b150f"), Soft(middle.y - 0.058f, middle.y - 0.07f, p.y)));
        // The cut end came apart in threads.
        for (int i = 0; i < 9; i++)
        {
            float a = i * 40f * Mathf.Deg2Rad;
            Vector3 start = smooth[smooth.Length - 1] + V(0f, Mathf.Cos(a), Mathf.Sin(a)) * 0.0028f;
            Rod(s, Nerve.Stained("#5b2a1c", 0.4f), new[] { start, start + V(0.006f, 0.0014f * Mathf.Cos(a) - 0.001f, 0.002f * Mathf.Sin(a)), start + V(0.011f + 0.004f * Mathf.Sin(i * 5f), 0.004f * Mathf.Cos(a) - 0.004f, 0.005f * Mathf.Sin(a)) }, t => 0.0011f * (1f - 0.75f * t), 5);
        }
        // Four straight muscles, cut short, that float in rags.
        foreach ((float a, float length, float hang) in new[] { (20f, 0.017f, 0.004f), (105f, 0.012f, 0.002f), (195f, 0.022f, 0.011f), (285f, 0.018f, 0.009f) })
        {
            float b = a * Mathf.Deg2Rad;
            Vector3 radial = turn * V(Mathf.Cos(b), Mathf.Sin(b), 0f), aside = turn * V(-Mathf.Sin(b), Mathf.Cos(b), 0f), back = turn * Vector3.back;
            foreach (float side in Sides)
                Net(s, 13, 11, (r, c) =>
                {
                    float t = r / 12f, w = c / 10f * 2f - 1f, up = Mathf.Lerp(1.25f, 2.05f, Mathf.Min(t * 1.7f, 1f)), free = Mathf.Max(0f, t * 1.7f - 1f) / 0.7f;
                    Vector3 on = middle + (radial * Mathf.Sin(up) - back * Mathf.Cos(up)) * (size * 1.012f);
                    float rag = 1f - 0.35f * Mathf.Abs(Mathf.Sin(w * 7f + a)), wide = size * Mathf.Lerp(0.3f, 0.21f, t);
                    Vector3 p = on + aside * (w * wide * (1f - 0.12f * free)) + (back * 0.8f + radial * 0.35f) * (free * length * rag) + V(0f, -hang * free * free, 0f) - radial * (w * w * 0.0016f);
                    p += radial * (side * 0.0008f * (1f - w * w) + 0.0007f * Mathf.Sin(w * 9f));
                    float fibre = 0.5f + 0.5f * Mathf.Sin(w * 21f + 2f * t);
                    return (p, (radial * side + aside * (w * 0.5f + 0.35f * Mathf.Cos(w * 9f))).normalized, Muscle, Color.Lerp(Color.Lerp(C("#7b3627"), C("#3c120d"), fibre), C("#b39b6c"), Soft(0.3f, 0f, t) * 0.8f + 0.25f * free));
                });
        }
    }

    // Paper on the glass, written with a pen, and one corner has let go.
    static void Tag(Sculpt s)
    {
        const float Wide = 0.034f, High = 0.0185f, Y = 0.053f, R = 0.0774f;
        Vector3 On(float x, float y, float off)
        {
            (x, y) = (x * 0.998f - y * 0.06f, y * 0.998f + x * 0.06f);
            float a = (0.006f - x) / R;
            return V(Mathf.Sin(a) * (R + off), Y + y, Mathf.Cos(a) * (R + off));
        }
        float Loose(float x, float y) => Mathf.Pow(Mathf.Max(0f, x / Wide + y / High - 1.15f), 1.6f) * 0.011f;
        Net(s, 25, 41, (r, c) =>
        {
            float u = c / 20f - 1f, v = r / 12f - 1f, x = u * Wide, y = v * High;
            if (r == 0 || c == 0 || r == 24 || c == 40) (x, y) = (x * (1f - 0.05f * Rough(x, y, 420f)), y * (1f - 0.08f * Rough(y, x, 420f)));
            float stain = Rough(x, y, 70f) * 0.6f + Rough(x, y, 210f) * 0.4f, edge = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
            Color color = Color.Lerp(C("#b8a57a"), C("#7a5c31"), Soft(0.4f, 0.72f, stain));
            color = Color.Lerp(color, C("#3f2b16"), Soft(0.8f, 1.02f, edge) * 0.65f);
            // A ring where something wet stood against it.
            color = Color.Lerp(color, C("#5b3a1c"), 0.55f * Mathf.Exp(-Mathf.Pow((new Vector2(x + 0.018f, y + 0.012f).magnitude - 0.014f) / 0.0011f, 2f)));
            Vector3 n = On(x, y, 1f) - On(x, y, 0f);
            return (On(x, y, 0.0003f + Loose(x, y)), (n + V(1f, -1f, 0f) * (Loose(x, y) * 60f)).normalized, Label, color);
        });
        void Pen(float wide, params Vector2[] points)
        {
            Vector3[] path = Bend(points.Select(p => V(p.x, p.y, 0f)).ToArray(), points.Length > 2 ? 4 : 2).Select(p => On(p.x, p.y, 0.0005f + Loose(p.x, p.y))).ToArray();
            Line(s, Ink, path, t => Vector3.ProjectOnPlane(path[Mathf.RoundToInt(t * (path.Length - 1))], Vector3.up).normalized, t => wide * (0.65f + 0.35f * Mathf.Sin(t * 5f + points[0].x * 900f)));
        }
        // A printed border of two lines.
        foreach ((float k, float w) in new[] { (0.86f, 0.0004f), (0.8f, 0.00018f) })
        {
            float x = Wide * k, y = High - Wide * (1f - k);
            foreach (float side in Sides)
            {
                Pen(w, Enumerable.Range(0, 9).Select(i => P(Mathf.Lerp(-x, x, i / 8f), side * y)).ToArray());
                Pen(w, P(side * x, -y), P(side * x, y));
            }
        }
        Word(Pen, "Oculus", -0.0225f, 0.0015f, 0.0052f, 0.00042f);
        Word(Pen, "No 13", -0.0215f, -0.0085f, 0.004f, 0.00034f);
        Word(Pen, "1871", 0.0075f, -0.0085f, 0.0038f, 0.00034f);
    }

    // The few letters that are needed, leaning, in a hand from before the typewriter. The height of a small letter is 1.
    static void Word(Action<float, Vector2[]> pen, string word, float x, float y, float size, float wide)
    {
        foreach (char letter in word)
        {
            (float step, Vector2[][] lines) = letter switch
            {
                'O' => (1.75f, new[] { new[] { P(0.9f, 1.75f), P(0.25f, 1.45f), P(0.1f, 0.6f), P(0.6f, 0f), P(1.25f, 0.4f), P(1.35f, 1.2f), P(0.9f, 1.75f), P(0.6f, 1.5f) } }),
                'N' => (1.75f, new[] { new[] { P(0f, 0f), P(0.2f, 1.7f) }, new[] { P(0.2f, 1.7f), P(1.1f, 0f) }, new[] { P(1.1f, 0f), P(1.3f, 1.8f) } }),
                'o' => (1.15f, new[] { new[] { P(0.5f, 1f), P(0.1f, 0.6f), P(0.3f, 0f), P(0.8f, 0.4f), P(0.5f, 1f), P(0.95f, 0.85f) } }),
                'c' => (0.95f, new[] { new[] { P(0.75f, 0.85f), P(0.4f, 1f), P(0.1f, 0.5f), P(0.35f, 0f), P(0.95f, 0.25f) } }),
                'u' => (1.2f, new[] { new[] { P(0f, 0.95f), P(0.05f, 0.2f), P(0.4f, 0f), P(0.8f, 0.4f), P(0.85f, 1f), P(0.85f, 0.2f), P(1.15f, 0.15f) } }),
                'l' => (0.7f, new[] { new[] { P(0f, 0.3f), P(0.5f, 1.6f), P(0.3f, 1.95f), P(0.1f, 1.4f), P(0.2f, 0.1f), P(0.65f, 0.15f) } }),
                's' => (0.95f, new[] { new[] { P(0.05f, 0.15f), P(0.5f, 1.05f), P(0.75f, 0.35f), P(0.4f, 0f), P(0.1f, 0.15f) } }),
                '1' => (0.8f, new[] { new[] { P(0.1f, 1.3f), P(0.4f, 1.75f) }, new[] { P(0.4f, 1.75f), P(0.35f, 0f) } }),
                '3' => (1.2f, new[] { new[] { P(0.1f, 1.5f), P(0.6f, 1.75f), P(0.75f, 1.3f), P(0.35f, 0.95f), P(0.85f, 0.6f), P(0.55f, 0f), P(0f, 0.2f) } }),
                '8' => (1.2f, new[] { new[] { P(0.45f, 0.95f), P(0.05f, 1.4f), P(0.45f, 1.75f), P(0.8f, 1.4f), P(0.45f, 0.95f), P(0.05f, 0.45f), P(0.45f, 0f), P(0.85f, 0.45f), P(0.45f, 0.95f) } }),
                '7' => (1.1f, new[] { new[] { P(0f, 1.7f), P(0.85f, 1.7f) }, new[] { P(0.85f, 1.7f), P(0.25f, 0f) } }),
                _ => (0.8f, new Vector2[0][]),
            };
            foreach (Vector2[] line in lines)
            {
                float left = x;
                pen(wide, line.Select(p => P(left + (p.x + p.y * 0.28f) * size, y + p.y * size)).ToArray());
            }
            x += step * size;
        }
    }

    // Cork, cord, and wax poured over it by the spoon.
    static void Cap(Sculpt s)
    {
        for (int k = 0; k < 3; k++) s.Tube(Cord, Circle(V(0f, 0.2045f + k * 0.0026f, 0f), V(0.0577f, 0.0006f, 0f), V(0f, -0.0005f, 0.0577f), 40), _ => 0.0015f, 6);
        int from = s.Count;
        Volume wax = new Volume().Ball(V(0f, 0.2275f, 0f), V(0.061f, 0.0165f, 0.061f), 0.006f).Ring(V(0f, 0.219f, 0f), 0.0565f, 0.0565f, 0.0062f, 0.006f);
        foreach ((float a, float down, float thick) in new[] { (8f, 0.026f, 0.0042f), (41f, 0.05f, 0.0046f), (58f, 0.012f, 0.004f), (96f, 0.033f, 0.0038f), (131f, 0.069f, 0.005f), (150f, 0.02f, 0.0045f), (187f, 0.042f, 0.004f), (222f, 0.016f, 0.0046f), (251f, 0.058f, 0.0043f), (290f, 0.028f, 0.0048f), (325f, 0.079f, 0.0045f), (343f, 0.014f, 0.004f) })
        {
            // Down along the neck, over the shoulder, and it stops in a drop.
            Vector3[] path = Enumerable.Range(0, 12).Select(i =>
            {
                float y = 0.219f - down * i / 11f, r = y > 0.2085f ? Mathf.Lerp(0.0575f, 0.0605f, Mathf.InverseLerp(0.2085f, 0.219f, y)) : Mathf.Lerp(0.0775f, 0.0575f, Mathf.Pow(Mathf.InverseLerp(0.176f, 0.207f, y), 0.75f));
                return Quaternion.Euler(0f, a + 2.5f * Mathf.Sin(i * 0.55f + a), 0f) * V(0f, y, r);
            }).ToArray();
            for (int i = 0; i < 11; i++) wax.Limb(path[i], path[i + 1], thick * Mathf.Lerp(1f, 0.62f, i / 11f), thick * Mathf.Lerp(1f, 0.62f, (i + 1) / 11f), 0.004f);
            wax.Ball(path[11], V(thick, thick * 1.35f, thick) * 0.88f, 0.003f);
        }
        // Pressed in with a ring: a cross in a circle.
        wax.Fold(p =>
        {
            if (p.y < 0.236f) return 0.0005f * (Patches(p, 95f) - 0.5f);
            float far = new Vector2(p.x, p.z).magnitude, cross = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.z + 0.004f));
            return 0.0018f * Soft(0.023f, 0.0215f, far) - 0.0022f * Soft(0.0026f, 0.0014f, cross) * Soft(0.0185f, 0.017f, far) - 0.0018f * Mathf.Exp(-Mathf.Pow((far - 0.026f) / 0.003f, 2f)) + 0.001f * (Patches(p, 60f) - 0.5f);
        });
        wax.Skin(s, Seal, 0.0034f);
        s.Shade(from, (p, n, c) =>
        {
            Color color = Color.Lerp(C("#5e1510"), C("#2c0807"), Soft(0.35f, 0.7f, Patches(p, 48f)));
            // Dust lies on top and stays in the seal.
            color = Color.Lerp(color, C("#6b5a4a"), 0.42f * Soft(0.6f, 1f, n.y) * Soft(0.3f, 0.65f, Patches(p, 85f)));
            return Color.Lerp(color, C("#140504"), Soft(0.1f, -0.7f, n.y) * 0.6f);
        });
    }

    // ---- Somebody could not stand being looked at. 30 x 40 x 5 cm.

    const float HalfWide = 0.15f, HalfHigh = 0.2f, Bar = 0.045f, Bed = -0.001f, Rear = -0.015f;
    static readonly Paint Gilt = Paint.Of("#a5782f", 0.52f, 0.42f), Bole = Paint.Of("#5e2216", 0.25f), Gesso = Paint.Of("#a99c80", 0.06f), Oil = Paint.Of("#241a10", 0.42f), Bare = Paint.Of("#8d7c5a", 0.04f), Deal = Paint.Of("#54402a", 0.1f).Worn(Pattern.Wood, 0.45f, 5f);

    readonly struct Leaf
    {
        readonly Vector2[] spine;
        readonly float wide, high, lobes;

        public Leaf(float wide, float high, float lobes, params Vector2[] path)
        {
            (this.wide, this.high, this.lobes) = (wide, high, lobes);
            spine = Bend(path.Select(p => (Vector3)p).ToArray(), 5).Select(p => (Vector2)p).ToArray();
        }

        // In millimetres. A ridge with a vein in it, lobes that turn away from it, and the tip curls up.
        public float At(Vector2 p)
        {
            float best = 1e9f, along = 0f, side = 0f;
            for (int i = 0; i < spine.Length - 1; i++)
            {
                Vector2 way = spine[i + 1] - spine[i], off = p - spine[i];
                float t = Mathf.Clamp01(Vector2.Dot(off, way) / way.sqrMagnitude);
                Vector2 rest = off - way * t;
                if (rest.sqrMagnitude >= best) continue;
                (best, along, side) = (rest.sqrMagnitude, (i + t) / (spine.Length - 1), Mathf.Sign(way.x * off.y - way.y * off.x));
            }
            float far = Mathf.Sqrt(best), skew = along - far / wide * 0.16f;
            float lobe = Mathf.Abs(Mathf.Sin((skew * lobes + (side > 0f ? 0.18f : 0f)) * Mathf.PI));
            float body = wide * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(along * 0.93f + 0.07f), 0.72f))), 0.7f) * (0.62f + 0.38f * Mathf.Pow(lobe, 0.6f));
            if (body < 0.05f || far > body) return 0f;
            float q = far / body, dome = Mathf.Sqrt(1f - q * q * q);
            float groove = (1f - lobe) * Soft(0.1f, 0.55f, q) * 0.42f + 0.3f * Mathf.Exp(-far * far / 0.9f) * (1f - along);
            return high * dome * (0.55f + 0.45f * Soft(0f, 0.35f, along) + 0.22f * Soft(0.7f, 0.95f, along)) * (1f - groove);
        }
    }

    // From the outer corner, along the longer way and across the bar. Both sides of a corner are the same.
    static readonly Leaf[] Corner =
    {
        new Leaf(12.5f, 10f, 6f, P(20f, 22f), P(40f, 18f), P(64f, 25f), P(86f, 24f), P(98f, 15f)),
        new Leaf(7.5f, 8f, 4f, P(28f, 15f), P(44f, 8f), P(58f, 7f), P(67f, 11f)),
        new Leaf(6.5f, 7f, 4f, P(38f, 28f), P(52f, 36f), P(66f, 38f), P(74f, 34f)),
        new Leaf(12f, 11f, 5f, P(27f, 27f), P(15f, 15f), P(2f, 2f)),
        new Leaf(8f, 8f, 4f, P(26f, 26f), P(35f, 35f), P(44f, 44f)),
    };
    // The same from the middle of a side.
    static readonly Leaf[] Middle =
    {
        new Leaf(9.5f, 8.5f, 5f, P(3f, 21f), P(18f, 16f), P(32f, 22f), P(44f, 20f)),
        new Leaf(6f, 7f, 3f, P(5f, 17f), P(14f, 7f), P(26f, 6f)),
        new Leaf(5.5f, 6.5f, 3f, P(5f, 27f), P(15f, 34f), P(26f, 33f)),
    };

    // The wood of the frame above its back, in metres. Broken goes to 1 where the corner is gone.
    static float Carved(float x, float y, out float broken)
    {
        float a = (HalfWide - Mathf.Abs(x)) * 1000f, b = (HalfHigh - Mathf.Abs(y)) * 1000f;
        bool isSide = a < b;
        float across = Mathf.Min(a, b), along = Mathf.Max(a, b), mid = Mathf.Max(0f, (isSide ? HalfHigh : HalfWide) * 1000f - along);
        float v = across - Inset(along, mid);
        // Pearls on the inside, a hollow, the big round, and a rope along the outside.
        float round = 9f + 11.5f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((across - 21f) / 12.5f, 2f)));
        float twist = 0.5f + 0.5f * Mathf.Sin((along + across * 1.1f) * 0.62f);
        round -= 1.3f * Mathf.Pow(twist, 3f) * Soft(12.5f, 4f, Mathf.Abs(across - 21f));
        float rope = 9f + 4.2f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((across - 7.2f) / 3.3f, 2f))) * (0.72f + 0.28f * Mathf.Abs(Mathf.Sin((along - across * 1.2f) * 0.5f)));
        float bead = Mathf.Repeat(along, 5.2f) - 2.6f, pearl = 7f + 3.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - (bead * bead + Mathf.Pow(across - 40.3f, 2f)) / 5.6f));
        float high = Mathf.Max(Mathf.Max(round, rope), Mathf.Max(across > 43f ? 8.6f : 6.8f, pearl)), leaf = 0f;
        Vector2 p = P(along, across);
        if (along < 112f) foreach (Leaf one in Corner) leaf = Mathf.Max(leaf, one.At(p));
        if (mid < 52f) foreach (Leaf one in Middle) leaf = Mathf.Max(leaf, one.At(P(mid, across)));
        // A flower on the corner, a shell in the middle.
        Vector2 flower = p - P(26f, 26f);
        float petals = 8.2f * (0.8f + 0.2f * Mathf.Abs(Mathf.Cos(Mathf.Atan2(flower.y, flower.x) * 2.5f)));
        if (flower.magnitude < petals) leaf = Mathf.Max(leaf, 7f + 5.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(flower.magnitude / petals * 0.9f + 0.05f)) + 3.5f * Mathf.Exp(-flower.sqrMagnitude / 4f));
        Vector2 shell = P(mid, across - 31f);
        float ray = Mathf.Atan2(shell.x, -shell.y), edge = 24f * Mathf.Clamp01(Mathf.Cos(ray * 0.75f)) * (0.93f + 0.07f * Mathf.Abs(Mathf.Cos(ray * 7f)));
        if (shell.magnitude < edge && Mathf.Abs(ray) < 1.9f) leaf = Mathf.Max(leaf, (4f + 8f * Mathf.Sqrt(shell.magnitude / edge)) * (0.74f + 0.26f * Mathf.Abs(Mathf.Cos(ray * 7f))) * Mathf.Sqrt(Mathf.Clamp01((1f - shell.magnitude / edge) * 7f)));
        broken = x > 0f && y > 0f ? Soft(0.6f, -0.6f, new Vector2(along - 12f, across - 12f).magnitude - 27f - 9f * (Rough(x, y, 75f) - 0.5f)) : 0f;
        if (leaf > 0f) high = Mathf.Max(high, 9.5f + leaf + 0.15f * (high - 9.5f));
        high = Mathf.Lerp(high, 7.5f + 3.5f * Rough(x, y, 120f) + 2f * Rough(x * 0.3f, y, 420f), broken);
        return Mathf.Min(high, 24.8f) * 0.001f * Mathf.Lerp(0.45f, 1f, Mathf.Sqrt(Mathf.Clamp01(v / 2.6f)));
    }

    static float Height(float x, float y) => Carved(x, y, out _);

    // Between the leaves the outline steps back.
    static float Inset(float along, float mid) => 5.5f * Soft(66f, 78f, along) * Soft(24f, 34f, mid);

    public static GameObject GoldFrame()
    {
        var s = new Sculpt();
        Vector3 middle = V(0f, HalfHigh, 0f);
        const int Across = 31;
        foreach (bool isSide in new[] { false, true })
            foreach (float side in Sides)
            {
                float half = isSide ? HalfHigh : HalfWide;
                int columns = isSide ? 201 : 151;
                Vector3 Place(int r, int c)
                {
                    float t = c / (columns - 1f) * 2f - 1f, outer = (1f - Mathf.Abs(t)) * half * 1000f;
                    float across = Mathf.Lerp(Inset(outer, half * 1000f - outer) * 0.001f, Bar, r / (Across - 1f)), along = t * (half - across), far = (isSide ? HalfWide : HalfHigh) - across;
                    return isSide ? V(side * far, along, 0f) : V(along, side * far, 0f);
                }
                Net(s, Across, columns, (r, c) =>
                {
                    const float E = 0.0008f, Wide = 0.0024f;
                    Vector3 p = Place(r, c);
                    float high = Carved(p.x, p.y, out float broken);
                    Vector3 n = V(Height(p.x - E, p.y) - Height(p.x + E, p.y), Height(p.x, p.y - E) - Height(p.x, p.y + E), 2f * E).normalized;
                    float proud = (high - (Height(p.x - Wide, p.y) + Height(p.x + Wide, p.y) + Height(p.x, p.y - Wide) + Height(p.x, p.y + Wide)) * 0.25f) * 1000f;
                    float patch = Patches(p, 21f), fine = Rough(p.x, p.y, 230f), worn = Soft(0.1f, 1.2f, proud + (patch - 0.5f) * 2.2f + (fine - 0.5f) * 0.9f), deep = Soft(0.1f, -1.1f, proud);
                    Color color = Color.Lerp(C("#a88240"), C("#64451f"), Soft(0.3f, 0.7f, patch));
                    color = Color.Lerp(color, C("#d0ae66"), Soft(0.1f, 0.6f, proud) * 0.5f);
                    // The gold leaf was thin: red clay on every edge that was dusted, and under that the chalk.
                    color = Color.Lerp(color, C("#6b2415"), worn * 0.8f);
                    color = Color.Lerp(color, C("#b5a88a"), Soft(0.62f, 0.72f, patch * 0.7f + fine * 0.3f + proud * 0.05f) * 0.8f);
                    color = Color.Lerp(color, C("#150d07"), deep * 0.94f);
                    color = Color.Lerp(color, C("#5d5344"), Soft(0.35f, 0.9f, n.y) * Soft(0.3f, 0.7f, Rough(p.x, p.y, 60f)) * 0.45f);
                    Color wood = Color.Lerp(C("#6a4a2b"), C("#b3a689"), Soft(0.55f, 0.68f, Rough(p.x, p.y, 110f)));
                    color = Color.Lerp(color, wood * (0.6f + 0.6f * Rough(p.x * 0.25f, p.y, 500f)), broken);
                    return (V(p.x, HalfHigh + p.y, high - 0.0015f), n, broken > 0.5f ? Gesso : worn > 0.55f || deep > 0.6f ? Bole : Gilt, color);
                });
                // The outside down to the back, and the inside down to the canvas.
                foreach (bool isOut in new[] { true, false })
                    Net(s, 3, columns, (r, c) =>
                    {
                        Vector3 p = Place(isOut ? 0 : Across - 1, c), n = (isSide ? V(side, 0f, 0f) : V(0f, side, 0f)) * (isOut ? 1f : -1f);
                        return (V(p.x, HalfHigh + p.y, Mathf.Lerp(Height(p.x, p.y) - 0.0015f, isOut ? Rear : Bed - 0.001f, r / 2f)), n, Bole, Color.Lerp(isOut ? C("#4d3016") : C("#54370f"), C("#150d08"), Rough(p.x + r * 0.01f, p.y, 60f)));
                    });
            }

        // The back: boards, a stretcher, nails, a wire, and the prop that lets it stand.
        Block(s, Deal, middle + V(0f, 0f, Rear + 0.0045f), V(HalfWide - 0.008f, HalfHigh - 0.008f, 0.004f));
        foreach (float side in Sides)
        {
            s.Box(Deal, middle + V(side * 0.114f, 0f, Rear - 0.001f), V(0.017f, 0.17f, 0.003f), 0.001f);
            s.Box(Deal.With(Pattern.Wood, "#1d130b", -5f), middle + V(0f, side * 0.153f, Rear - 0.0014f), V(0.131f, 0.017f, 0.003f), 0.001f);
            for (int i = 0; i < 3; i++) s.Lathe(Iron, middle + V(side * 0.114f, (i - 1) * 0.105f, Rear - 0.004f), Vector3.back, 8, P(0.0026f, 0f), P(0.002f, 0.0008f), P(0f, 0.001f));
        }
        s.Tube(Iron, Bend(new[] { middle + V(-0.108f, 0.1f, Rear - 0.005f), middle + V(-0.04f, 0.088f, Rear - 0.0055f), middle + V(0.045f, 0.087f, Rear - 0.0055f), middle + V(0.108f, 0.1f, Rear - 0.005f) }, 5), _ => 0.0008f, 5);
        s.Beam(Deal, V(0f, 0.25f, Rear - 0.005f), V(0f, 0.004f, Rear - 0.0085f), 0.013f, 0.0024f);

        var model = new Model(Goods.Of(Good.GoldFrame).Name);
        Lighter(s, 3.2f);
        Portrait(s, middle);
        Soil(s, 0, 0.1f);
        Part(model, "Body", s);
        return model.Save();
    }

    static Color Ramp(float light, params string[] tones)
    {
        float at = Mathf.Clamp01(light) * (tones.Length - 1.001f);
        return Color.Lerp(C(tones[(int)at]), C(tones[(int)at + 1]), at % 1f);
    }

    // How the painter saw her: a head in the round with one window beside it. Life size, between the eyes is the middle.
    static void Portrait(Sculpt s, Vector3 middle)
    {
        const float Life = 1.9f, EyesAt = 0.04f, X = HalfWide - Bar + 0.001f, Y = HalfHigh - Bar + 0.001f;
        Volume face = new Volume().Ball(V(0f, 0.045f, -0.045f), V(0.073f, 0.09f, 0.095f), 0.03f).Ball(V(0f, -0.028f, 0.006f), V(0.056f, 0.082f, 0.064f), 0.03f).Ball(V(0f, -0.1f, 0.042f), V(0.02f, 0.015f, 0.018f), 0.03f)
            .Limb(V(-0.036f, 0.017f, 0.052f), V(0.036f, 0.017f, 0.052f), 0.011f, 0.011f, 0.026f);
        foreach (float side in Sides) face.Ball(V(side * 0.041f, -0.026f, 0.038f), V(0.019f, 0.016f, 0.02f), 0.03f).CarveBall(V(side * 0.031f, -0.001f, 0.079f), V(0.02f, 0.0125f, 0.019f), 0.016f).Ball(V(side * 0.031f, -0.002f, 0.0475f), V(0.0148f, 0.0135f, 0.0145f), 0.004f);
        face.Limb(V(0f, 0.008f, 0.062f), V(0f, -0.036f, 0.081f), 0.0065f, 0.0085f, 0.016f).Ball(V(0f, -0.04f, 0.084f), V(0.0095f, 0.008f, 0.009f), 0.008f);
        foreach (float side in Sides) face.Ball(V(side * 0.0105f, -0.0425f, 0.074f), V(0.0055f, 0.0058f, 0.008f), 0.005f);
        face.Ball(V(0f, -0.0655f, 0.066f), V(0.019f, 0.0042f, 0.009f), 0.007f).Ball(V(0f, -0.0745f, 0.0655f), V(0.016f, 0.0052f, 0.009f), 0.007f).Limb(V(0f, -0.08f, -0.025f), V(0f, -0.2f, -0.035f), 0.043f, 0.047f, 0.02f);
        Volume hair = new Volume().Ball(V(0f, 0.058f, -0.052f), V(0.083f, 0.094f, 0.1f), 0.02f).Ball(V(0f, 0.12f, -0.09f), V(0.05f, 0.04f, 0.045f), 0.015f);
        foreach (float side in Sides) hair.Ball(V(side * 0.064f, 0.002f, -0.012f), V(0.018f, 0.05f, 0.04f), 0.02f).Ball(V(side * 0.036f, 0.066f, 0.018f), V(0.04f, 0.028f, 0.036f), 0.012f, Quaternion.Euler(0f, 0f, side * -28f));
        Volume dress = new Volume().Ball(V(0f, -0.31f, -0.06f), V(0.185f, 0.12f, 0.1f), 0.03f).Limb(V(0f, -0.21f, -0.035f), V(0f, -0.155f, -0.032f), 0.066f, 0.051f, 0.02f).Ring(V(0f, -0.148f, -0.03f), 0.05f, 0.05f, 0.006f, 0.004f);
        Quaternion pose = Quaternion.Euler(4f, -24f, 3f), back = Quaternion.Inverse(pose);
        Vector3 sun = V(-0.62f, 0.58f, 0.55f).normalized;
        float Hit(Volume what, Vector3 from, Vector3 way)
        {
            float gone = 0f;
            for (int i = 0; i < 90 && gone < 0.5f; i++)
            {
                float far = what.At(from + way * gone);
                if (far < 0.0007f) return gone;
                gone += Mathf.Max(far * 0.75f, 0.0006f);
            }
            return 9f;
        }
        Color See(float x, float y)
        {
            // The hand of the painter: strokes that lie a little across. She is painted from her other side, so x turns around.
            float stroke = Rough(x * 0.45f + y * 0.35f, y - x * 0.4f, 260f) - 0.5f;
            Vector3 eye = V(x * Life, (y - EyesAt) * Life, 0.3f), from = back * eye, way = back * Vector3.back;
            float skin = Hit(face, from, way), locks = Hit(hair, from, way), cloth = Hit(dress, eye, Vector3.back), near = Mathf.Min(skin, Mathf.Min(locks, cloth));
            float glow = Mathf.Exp(-(Mathf.Pow((x - 0.04f) / 0.085f, 2f) + Mathf.Pow((y - 0.01f) / 0.1f, 2f)));
            if (near > 5f) return Ramp(0.14f + 0.66f * glow + 0.25f * (Rough(x, y, 28f) - 0.5f), "#0c0906", "#1d150c", "#3a2c18", "#55432a");
            if (near == skin)
            {
                Vector3 p = from + way * near, n = pose * face.Normal(p);
                float light = Mathf.Clamp01(Vector3.Dot(n, sun) * 0.8f + 0.2f) * 0.92f + 0.05f * Mathf.Max(0f, n.x);
                // What sticks out keeps the light from what lies behind it.
                float shut = 0f;
                for (int i = 1; i <= 7; i++) shut = Mathf.Max(shut, Mathf.Clamp01(-Mathf.Min(face.At(p + back * sun * (0.006f * i) + back * n * 0.003f), 0f) / 0.004f));
                light *= 1f - 0.6f * shut;
                light = light * light * 0.55f + light * 0.72f + stroke * 0.07f;
                Color color = Ramp(light, "#140b06", "#3a2012", "#74492b", "#a87b50", "#cba878", "#e2caa0");
                foreach (float side in Sides)
                {
                    float red = Mathf.Exp(-(p - V(side * 0.04f, -0.035f, 0.05f)).sqrMagnitude / 0.0004f);
                    color = Color.Lerp(color, color * new Color(1.05f, 0.72f, 0.62f), red * 0.7f);
                    // The eye: a lid with a dark edge, wet white, and brown that hardly differs from the pupil.
                    float ex = (p.x - side * 0.0305f) / 0.0135f, ey = p.y + 0.0025f;
                    if (Mathf.Abs(ex) < 1.25f && p.z > 0.03f)
                    {
                        float lid = 0.0058f * (1f - ex * ex) + 0.0006f, low = -0.0042f * (1f - ex * ex), open = Soft(-0.0004f, 0.0006f, lid - ey) * Soft(-0.0004f, 0.0006f, ey - low) * Soft(1.05f, 0.9f, Mathf.Abs(ex));
                        Color white = Color.Lerp(C("#2a1a10"), C("#ad9a78"), Mathf.Clamp01(light * 1.25f));
                        float iris = new Vector2(p.x - side * 0.0305f + 0.0006f, ey - 0.0009f).magnitude;
                        white = Color.Lerp(white, C("#2b190d"), Soft(0.0062f, 0.0052f, iris));
                        white = Color.Lerp(white, C("#050302"), Soft(0.0032f, 0.0024f, iris));
                        color = Color.Lerp(color, white, open);
                        color = Color.Lerp(color, C("#150a05"), 0.9f * Mathf.Exp(-Mathf.Pow((ey - lid) / 0.0014f, 2f)) * Soft(1.2f, 0.95f, Mathf.Abs(ex)));
                        color = Color.Lerp(color, C("#4a2416"), 0.5f * Mathf.Exp(-Mathf.Pow((ey - low) / 0.0011f, 2f)) * Soft(1.1f, 0.9f, Mathf.Abs(ex)));
                    }
                    float bx = (p.x * side - 0.031f) / 0.021f, brow = 0.0195f - 0.005f * bx * bx + 0.0015f * bx;
                    color = Color.Lerp(color, C("#1d1008"), 0.75f * Mathf.Exp(-Mathf.Pow((p.y - brow) / 0.0026f, 2f)) * Soft(1.15f, 0.6f, Mathf.Abs(bx)));
                    color = Color.Lerp(color, C("#170a05"), 0.85f * Mathf.Exp(-(Mathf.Pow((p.x - side * 0.0055f) / 0.003f, 2f) + Mathf.Pow((p.y + 0.0485f) / 0.0016f, 2f))));
                }
                if (p.z > 0.03f)
                {
                    float mx = p.x / 0.0215f, lips = Soft(1.05f, 0.75f, Mathf.Abs(mx)) * Soft(0.0095f, 0.0068f, Mathf.Abs(p.y + 0.0702f) + 0.0045f * mx * mx);
                    color = Color.Lerp(color, Ramp(light * 1.1f, "#1c0705", "#5b1f18", "#8e4537", "#b0705a"), lips * 0.8f);
                    color = Color.Lerp(color, C("#1a0604"), 0.9f * Mathf.Exp(-Mathf.Pow((p.y + 0.0703f + 0.0012f * mx * mx) / 0.0011f, 2f)) * Soft(1.1f, 0.85f, Mathf.Abs(mx)));
                }
                return color;
            }
            if (near == locks)
            {
                Vector3 p = from + way * near, n = pose * hair.Normal(p);
                float strand = Mathf.PerlinNoise(p.x * 190f + p.y * 60f + 40f, p.z * 60f + 40f) - 0.5f, light = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, V(-0.4f, 0.8f, 0.45f).normalized)), 3f);
                float part = Mathf.Exp(-Mathf.Pow(p.x / 0.0025f, 2f)) * Soft(0.05f, 0.09f, p.y) * Soft(-0.03f, 0.02f, p.z);
                return Color.Lerp(Ramp(0.1f + 0.75f * light * (0.75f + 0.9f * strand) + 0.1f * strand, "#070403", "#1b0f08", "#3f2613", "#6b4826"), C("#7a5636"), part * 0.6f);
            }
            Vector3 q = eye + Vector3.back * near;
            float lit = Mathf.Clamp01(Vector3.Dot(dress.Normal(q), sun));
            if (q.y > -0.156f) return Ramp(lit * 0.95f + 0.12f * Mathf.Sin(q.x * 620f) + stroke * 0.2f, "#1a120b", "#5b4a33", "#a08c69", "#cdbb95");
            float fold = Mathf.Sin(q.x * 85f + 14f * q.y) * 0.5f + 0.5f;
            return Ramp(0.1f + lit * (0.4f + 0.5f * fold), "#080605", "#15100c", "#2c231a", "#4b3e2d");
        }

        // Finest where she looks, coarse where it is only dark.
        float[] Steps(float half, Func<float, float> step)
        {
            var all = new List<float> { -half };
            while (all[all.Count - 1] < half - 0.0008f) all.Add(Mathf.Min(half, all[all.Count - 1] + step(all[all.Count - 1])));
            return all.ToArray();
        }
        float[] xs = Steps(X, x => x > -0.034f && x < 0.037f ? 0.0014f : 0.0055f), ys = Steps(Y, y => y > 0.028f && y < 0.051f ? 0.001f : y > -0.043f && y < 0.08f ? 0.0017f : 0.0055f);
        Vector2 cutA = P(0.038f, 0.09f), cutB = P(0.013f, -0.05f), cut = cutB - cutA;
        // Where it was scraped away with something blunt: most of all where she looked.
        float Gone(float x, float y)
        {
            float at = Mathf.Exp(-(Mathf.Pow((x - 0.014f) / 0.013f, 2f) + Mathf.Pow((y - 0.039f) / 0.009f, 2f))), ragged = Rough(x + y * 0.5f, y * 1.6f - x * 0.3f, 130f) * 0.6f + Rough(x, y, 330f) * 0.4f;
            return Soft(0.57f, 0.64f, ragged * 0.75f + 0.55f * at - 0.02f);
        }
        Vector3 On(float x, float y, float off) => middle + V(x, y, Bed + off + 0.0011f * Mathf.Sin(x * 21f + 1f) * Mathf.Sin(y * 17f));
        Net(s, ys.Length, xs.Length, (r, c) =>
        {
            float x = xs[c], y = ys[r], gone = Gone(x, y), rim = Mathf.Clamp01(4f * gone * (1f - gone));
            // Along the cut the canvas has curled out.
            float t = Mathf.Clamp01(Vector2.Dot(P(x, y) - cutA, cut) / cut.sqrMagnitude);
            Vector2 away = P(x, y) - cutA - cut * t;
            float curl = Mathf.Exp(-away.magnitude / 0.0028f) * Mathf.Sin(t * Mathf.PI), border = Mathf.Max(Mathf.Abs(x) / X, Mathf.Abs(y) / Y);
            Color color = See(x, y);
            // Brown varnish, thicker towards the edges, and soot.
            color = Color.Lerp(color, color * new Color(0.62f, 0.5f, 0.3f), 0.2f + 0.6f * Soft(0.7f, 1f, border));
            color = Color.Lerp(color, C("#6d6047"), 0.1f * Soft(0.5f, 0.75f, Rough(x, y, 34f)));
            Color bare = Color.Lerp(C("#9c8a66"), C("#5f4e33"), Rough(x, y, 480f));
            color = Color.Lerp(Color.Lerp(color, bare, gone), C("#1a110a"), rim * 0.35f);
            Vector3 n = (Vector3.forward + (Vector3)away.normalized * (-0.45f * curl) + V(Rough(x, y, 160f) - 0.5f, Rough(y, x, 160f) - 0.5f, 0f) * 0.22f).normalized;
            return (On(x, y, 0.002f * curl - 0.0003f * gone), n, gone > 0.5f ? Bare : Oil, color);
        });
        // The cut itself.
        Vector3[] slit = Enumerable.Range(0, 13).Select(i => On(Mathf.Lerp(cutA.x, cutB.x, i / 12f) + 0.0006f * Mathf.Sin(i * 2.3f), Mathf.Lerp(cutA.y, cutB.y, i / 12f), 0.0022f * Mathf.Sin(i / 12f * Mathf.PI) + 0.0003f)).ToArray();
        Line(s, Hollow, slit, _ => Vector3.forward, t => 0.001f * Mathf.Sqrt(Mathf.Sin(Mathf.Clamp(t, 0.01f, 0.99f) * Mathf.PI)));
        // Scratches by a nail over the eyes.
        for (int i = 0; i < 11; i++)
        {
            float a = Rough(i, 1f, 0.71f), b = Rough(i, 5f, 0.93f), x = -0.012f + 0.02f * a, y = 0.05f - i * 0.0022f + 0.006f * (b - 0.5f), length = 0.02f + 0.022f * b;
            Vector3[] path = Enumerable.Range(0, 6).Select(k => On(x + length * k / 5f, y + (0.004f - 0.013f * a) * k / 5f + 0.0012f * Mathf.Sin(k * 1.1f + i), 0.0004f)).ToArray();
            Line(s, Bare.Stained("#4e3f2a", 0.3f * a), path, _ => Vector3.forward, t => 0.00042f * Mathf.Sin(Mathf.Clamp(t, 0.06f, 0.94f) * Mathf.PI));
        }
        // Old oil paint breaks into cells.
        const float Cell = 0.0125f;
        int wide = Mathf.FloorToInt(X * 2f / Cell), high = Mathf.FloorToInt(Y * 2f / Cell);
        Vector2 Knot(int i, int k) => P(Mathf.Clamp(-X + (i + 0.5f + 1.1f * (Rough(i * 3.1f, k * 1.7f, 0.61f) - 0.5f)) * Cell, -X, X), Mathf.Clamp(-Y + (k + 0.5f + 1.1f * (Rough(i * 1.9f, k * 2.7f, 0.83f) - 0.5f)) * Cell, -Y, Y));
        Paint crack = Paint.Of("#0a0604", 0.05f);
        for (int i = 0; i <= wide; i++)
            for (int k = 0; k <= high; k++)
                foreach ((int di, int dk) in new[] { (1, 0), (0, 1) })
                {
                    if (i + di > wide || k + dk > high || Rough(i * 5.3f + di * 9f, k * 4.1f, 0.77f) < 0.36f) continue;
                    Vector2 a = Knot(i, k), b = Knot(i + di, k + dk), m = (a + b) / 2f + P(b.y - a.y, a.x - b.x) * (0.5f * (Rough(i * 2.3f + di, k * 3.3f, 0.9f) - 0.5f));
                    float thin = 0.00011f + 0.00016f * Rough(i * 1.3f, k * 1.1f, 0.67f);
                    Line(s, crack, new[] { On(a.x, a.y, 0.00025f), On(m.x, m.y, 0.00025f), On(b.x, b.y, 0.00025f) }, _ => Vector3.forward, _ => thin);
                }
    }
}
