using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Two things Gerald lost, as they would really look after some weeks: the leg in its boot, and what he sat on.
public static class PartsOuter
{
    static readonly float[] Sides = { -1f, 1f };
    static readonly Paint Dead = Paint.Of("#7c7d64", 0.42f).Worn(Pattern.Skin, 0.8f, 13f), Wet = Paint.Of("#4a0f0d", 0.95f), Fatty = Paint.Of("#a8935c", 0.75f), Bone = Paint.Of("#a39468", 0.4f), Twine = Paint.Of("#1b1410", 0.15f), Hair = Paint.Of("#2a2119", 0.3f),
        Rubber = Paint.Of("#5f4c22", 0.55f), Sole = Paint.Of("#1d1712", 0.25f), Velvet = Paint.Of("#3f0b13", 0.05f).With(Pattern.Cloth, "#1a0407", 2.6f), Gilt = Paint.Of("#8f6c2c", 0.6f, 0.75f).Worn(Pattern.Metal, 0.4f, 6f),
        Brass = Paint.Of("#8a6a30", 0.62f, 0.85f).Worn(Pattern.Metal, 0.35f, 8f), Steel = Paint.Of("#6d6a62", 0.6f, 0.8f).Worn(Pattern.Metal, 0.4f, 8f), Hide = Paint.Of("#35182c", 0.45f).Worn(Pattern.Leather, 0.4f, 7f), Black = Paint.Of("#060304", 0.1f);

    static readonly Color Pale = C("#8b8a70"), Moss = C("#626b4c"), Bruise = C("#3b2636"), Yellow = C("#857838"), Vein = C("#3f4a4c"), Blood = C("#30090a"), Crust = C("#1a0606"), Mud = C("#2a2016"), Livid = C("#5c3f45"), Fascia = C("#9a7d62");

    static System.Random dice;

    public static string All() => string.Join("\n", new[] { Leg(), Behind() }.Select(m => Model.Report(m, 60000)));

    static Color C(string hex) => Paint.Of(hex).Color;
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)dice.NextDouble());
    static float S(float t) => Mathf.SmoothStep(0f, 1f, t);
    static float Bell(float x, float wide) => Mathf.Exp(-x * x / (wide * wide));
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    static float Hash(int x, int y, int z)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
        }
    }

    static float Noise(Vector3 p)
    {
        int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
        float u = S(p.x - x), v = S(p.y - y), w = S(p.z - z);
        float Row(int b, int c) => Mathf.Lerp(Hash(x, y + b, z + c), Hash(x + 1, y + b, z + c), u);
        return Mathf.Lerp(Mathf.Lerp(Row(0, 0), Row(1, 0), v), Mathf.Lerp(Row(0, 1), Row(1, 1), v), w);
    }

    static float Rough(Vector3 p, float size) => 0.6f * Noise(p * size) + 0.28f * Noise(p * size * 2.1f + Vector3.one * 7f) + 0.12f * Noise(p * size * 4.3f + Vector3.one * 19f);

    static float ToPath(Vector3 p, Vector3[] path)
    {
        float best = 9f;
        for (int i = 1; i < path.Length; i++)
        {
            Vector3 a = path[i - 1], along = path[i] - a;
            best = Mathf.Min(best, (p - a - along * Mathf.Clamp01(Vector3.Dot(p - a, along) / along.sqrMagnitude)).sqrMagnitude);
        }
        return Mathf.Sqrt(best);
    }

    // Dead for some weeks: blotches, blood that sank and a net of old veins.
    static Color Skin(Vector3 p, float sunk)
    {
        float large = Rough(p, 16f), small = Rough(p + Vector3.one * 3f, 48f), net = 1f - Mathf.Abs(2f * Rough(p + Vector3.one * 5f, 26f) - 1f);
        Color c = Color.Lerp(Moss, Pale, S(large * 2f - 0.5f));
        c = Color.Lerp(c, Livid, 0.62f * sunk * S(small * 1.7f - 0.2f));
        c = Color.Lerp(c, Vein, 0.55f * S((net - 0.93f) * 16f) * S(large * 2.4f - 0.8f));
        return c * (0.78f + 0.44f * small);
    }

    static Color Bruised(Color c, Vector3 p, Vector3 at, float wide)
    {
        float far = (p - at).magnitude / wide + 0.5f * (Rough(p, 45f) - 0.5f);
        c = Color.Lerp(c, Yellow, 0.55f * S((1.25f - far) * 2.5f));
        return Color.Lerp(c, Bruise, 0.75f * S((0.85f - far) * 2f));
    }

    // A net of points with one colour each. Look: the way its middle faces.
    static void Net(Sculpt s, Func<int, Paint> paint, Vector3[,] at, Color[,] color, Vector3 look)
    {
        int rows = at.GetLength(0), columns = at.GetLength(1), first = s.Count;
        var normal = new Vector3[rows, columns];
        Vector3 sum = Vector3.zero;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int before = c == 0 ? columns - 2 : c - 1, after = c == columns - 1 ? 1 : c + 1;
                normal[r, c] = Vector3.Cross(at[Mathf.Min(r + 1, rows - 1), c] - at[Mathf.Max(r - 1, 0), c], at[r, after] - at[r, before]).normalized;
                sum += normal[r, c];
            }
        float way = Vector3.Dot(sum, look) < 0f ? -1f : 1f;
        for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++) s.Add(at[r, c], normal[r, c] == Vector3.zero ? look : normal[r, c] * way, paint(r));
        for (int r = 0; r < rows - 1; r++)
            for (int c = 0; c < columns - 1; c++)
            {
                int a = first + r * columns + c, b = a + columns;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
        int i = 0;
        s.Shade(first, (p, n, c) => { Color own = color[i / columns, i % columns]; i++; return own; });
    }

    // What a saw leaves: the skin curls a little, below it yellow fat, then bundles of muscle in their pale sleeves.
    static void Wound(Sculpt s, Volume body, Vector3 middle, Vector3 axis, Vector3 shift, float fat, float bundle, Vector3[] bones, float hole, Func<Vector3, bool> isOpen)
    {
        const int around = 100, inner = 24, fats = 6;
        (float off, float high)[] lip = { (-0.0004f, -0.0075f), (0.0008f, -0.0035f), (0.0016f, 0.0005f), (0.0008f, 0.0036f), (-0.0012f, 0.0052f), (-0.0032f, 0.004f), (-0.0042f, 0.0018f) };
        int rows = lip.Length + fats + inner;
        Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.7f ? Vector3.forward : Vector3.up).normalized, y = Vector3.Cross(axis, x);
        var seeds = new List<Vector3>();
        for (int tries = 0; tries < 4000 && seeds.Count < 90; tries++)
        {
            Vector3 one = x * R(-0.2f, 0.2f) + y * R(-0.2f, 0.2f);
            if (seeds.All(o => (o - one).magnitude > bundle)) seeds.Add(one);
        }
        var at = new Vector3[rows, around + 1];
        var color = new Color[rows, around + 1];
        Color dermis = C("#a98f72"), lard = C("#b39c5e"), old = C("#7d6236"), red = C("#4f100e"), dark = C("#260708");
        for (int c = 0; c <= around; c++)
        {
            float a = (c % around) * 2f * Mathf.PI / around;
            Vector3 way = x * Mathf.Cos(a) + y * Mathf.Sin(a), touch = body.Touch(middle - axis * 0.007f + way * 0.45f, -way);
            float far = Vector3.Dot(touch - middle, way), ragged = (0.004f * (Noise(way * 9f + axis * 4f) - 0.4f) + 0.003f * (Noise(way * 26f) - 0.5f)), layer = fat * (0.65f + 0.8f * Noise(way * 2.6f + axis * 9f));
            bool open = isOpen != null && isOpen(touch);
            for (int r = 0; r < rows; r++)
            {
                float reach, high;
                Color own;
                if (r < lip.Length)
                {
                    (float off, float up) = lip[r];
                    if (open) (off, up) = (Mathf.Min(off, 0.0008f), Mathf.Min(up, 0.001f));
                    (reach, high) = (far + off, up + (r > 1 ? ragged : 0f));
                    own = r < 4 ? Color.Lerp(Skin(touch, 0.4f), Blood, 0.72f + 0.06f * r) : r == 4 ? dermis * 0.8f : dermis;
                    if (open) own = dark;
                }
                else if (r < lip.Length + fats)
                {
                    float t = (r - lip.Length + 1f) / fats;
                    reach = far - 0.0045f - layer * t;
                    Vector3 spot = way * reach;
                    float lump = Noise(spot * 170f + axis * 3f);
                    high = 0.0012f + ragged + 0.0042f * lump * S(t * 3f);
                    own = Color.Lerp(Color.Lerp(old, lard, lump), Blood, 0.55f * S(Rough(spot, 60f) * 2.4f - 0.9f));
                    if (open) own = Color.Lerp(own, dark, 0.7f);
                }
                else
                {
                    float t = (r - lip.Length - fats + 1f) / inner;
                    reach = (far - 0.0045f - layer) * (1f - t);
                    Vector3 spot = way * reach, bent = spot + (x * (Noise(spot * 60f) - 0.5f) + y * (Noise(spot * 60f + Vector3.one * 9f) - 0.5f)) * 0.012f;
                    float one = 9f, two = 9f, mine = 0f;
                    for (int k = 0; k < seeds.Count; k++)
                    {
                        float d = (seeds[k] - bent).magnitude;
                        if (d < one) (two, one, mine) = (one, d, Hash(k, 3, 8));
                        else if (d < two) two = d;
                    }
                    float inside = Mathf.Clamp01((two - one) / (bundle * 0.55f)), grain = Noise(spot * 420f);
                    high = 0.0005f + ragged * (1f - t) + bundle * 0.24f * Mathf.Sqrt(inside) + 0.003f * mine + 0.0009f * grain;
                    own = Color.Lerp(dark, red, 0.25f + 0.5f * mine + 0.35f * grain);
                    own = Color.Lerp(Color.Lerp(Fascia, red, 0.3f), own, S(inside * 4.5f));
                    own = Color.Lerp(own, Crust, 0.7f * S(Rough(spot, 34f) * 2.6f - 1.15f));
                    foreach (Vector3 bone in bones)
                    {
                        float near = Mathf.Max((spot - x * bone.x - y * bone.y).magnitude - bone.z, 0f);
                        own = Color.Lerp(own, dark, 0.8f * Bell(near, 0.009f));
                        high -= 0.003f * Bell(near, 0.009f);
                    }
                }
                at[r, c] = middle + axis * high + way * reach + shift;
                color[r, c] = own;
            }
        }
        Net(s, r => r < 5 ? Dead : r < lip.Length + fats ? Fatty : Wet, at, color, axis);
        foreach (Vector3 bone in bones) Stump(s, middle + shift + x * bone.x + y * bone.y, axis, bone.z, hole);
    }

    // Broken off, not sawn: a hard rim with splinters around the marrow.
    static void Stump(Sculpt s, Vector3 foot, Vector3 axis, float wide, float high)
    {
        const int around = 32;
        (float off, float up)[] line = { (1.12f, -0.2f), (1.02f, 0.35f), (1f, 0.75f), (0.97f, 1f), (0.86f, 1.04f), (0.7f, 1f), (0.6f, 0.9f), (0.52f, 0.72f), (0.3f, 0.68f), (0.001f, 0.7f) };
        Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.7f ? Vector3.forward : Vector3.up).normalized, y = Vector3.Cross(axis, x);
        var at = new Vector3[line.Length, around + 1];
        var color = new Color[line.Length, around + 1];
        for (int c = 0; c <= around; c++)
        {
            float a = (c % around) * 2f * Mathf.PI / around;
            Vector3 way = x * Mathf.Cos(a) + y * Mathf.Sin(a);
            float chip = Noise(way * 3.5f + foot * 30f) - 0.55f + 0.5f * (Noise(way * 9f) - 0.5f), oval = 1f + 0.1f * Mathf.Cos(a * 2f + 0.6f) + 0.05f * Mathf.Cos(a * 3f);
            for (int r = 0; r < line.Length; r++)
            {
                float rim = r > 1 && r < 7 ? S((r - 1f) / 2f) : 0f;
                at[r, c] = foot + axis * (high * (line[r].up + 0.42f * chip * rim)) + way * (wide * oval * line[r].off);
                float dirt = Noise(at[r, c] * 160f);
                color[r, c] = r > 6 ? Color.Lerp(Blood, C("#5b2a1a"), dirt) : Color.Lerp(Color.Lerp(Bone.Color, C("#6b5432"), dirt), Blood, r == 0 ? 0.9f : r == 1 ? 0.55f * dirt + 0.25f : 0.35f * S(dirt * 2f - 0.8f));
            }
        }
        Net(s, r => r > 6 ? Wet : Bone, at, color, axis);
    }

    // Waxed twine through two holes, and it pulls the skin up a little.
    static void Stitch(Sculpt s, Volume body, Vector3 a, Vector3 b, Vector3 shift, float thick)
    {
        Vector3 na = body.Normal(a), nb = body.Normal(b), n = (na + nb).normalized;
        Lean.Cord(s, Twine, new[] { a - na * thick * 2f, a + na * thick * 0.4f, Vector3.Lerp(a, b, 0.25f) + n * thick * 1.7f, Vector3.Lerp(a, b, 0.5f) + n * thick * 2f, Vector3.Lerp(a, b, 0.75f) + n * thick * 1.7f, b + nb * thick * 0.4f, b - nb * thick * 2f }.Select(p => p + shift).ToArray(), _ => thick, 6);
        foreach ((Vector3 at, Vector3 out_) in new[] { (a, na), (b, nb) }) s.Lathe(Wet.Times(0.35f), at + shift - out_ * 0.0006f, out_, 9, H(thick * 2.1f, 0f), H(thick * 1.5f, thick * 0.55f), H(0f, thick * 0.35f));
    }

    // Fine and flat on the skin, as on every old leg.
    static void Hairs(Sculpt s, Volume body, int many, Func<(Vector3 from, Vector3 way)> root, Vector3 flow, float length, float wide, Vector3 shift)
    {
        for (int i = 0; i < many; i++)
        {
            (Vector3 from, Vector3 way) = root();
            Vector3 at = body.Touch(from, way), n = body.Normal(at), down = Vector3.ProjectOnPlane(flow + V(R(-0.55f, 0.55f), R(-0.3f, 0.3f), R(-0.55f, 0.55f)), n).normalized, aside = Vector3.Cross(n, down), curl = aside * R(-0.3f, 0.3f);
            float far = length * R(0.55f, 1.25f), half = wide * R(0.7f, 1.2f);
            Vector3 On(float t) => at + shift + down * (far * t) + curl * (far * t * t) + n * (0.0002f + far * 0.16f * Mathf.Sin(t * 2.4f));
            Paint own = Hair.Times(R(0.6f, 1.9f));
            int a = s.Add(On(0f) - aside * half, n, own), b = s.Add(On(0f) + aside * half, n, own), c = s.Add(On(0.5f) - aside * half * 0.75f, n, own), d = s.Add(On(0.5f) + aside * half * 0.75f, n, own), e = s.Add(On(1f), n, own);
            s.Triangle(a, b, d);
            s.Triangle(a, d, c);
            s.Triangle(c, d, e);
        }
    }

    // Model.Part would take out every hair and vein: this one is lightened before the hair goes on.
    static Transform Whole(Model model, string name, Transform parent, Vector3 place, Sculpt s, Quaternion? turn = null)
    {
        Transform part = model.Living(name, parent, s, s);
        part.localPosition = place;
        part.localRotation = turn ?? Quaternion.identity;
        Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
        Slim.Levels(mesh);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        return part;
    }

    // ---- It was in the bath with its boot on. 27 x 89 x 39 cm. Thigh turns on the hip, Shin on the knee.

    static readonly Vector3 Hip = new Vector3(0f, 0.8f, -0.05f), Knee = new Vector3(0f, 0.47f, 0.035f);
    static readonly Vector3[][] Veins =
    {
        new[] { V(-0.09f, 0.74f, 0.03f), V(-0.09f, 0.69f, 0.045f), V(-0.075f, 0.65f, 0.065f), V(-0.082f, 0.61f, 0.055f), V(-0.07f, 0.57f, 0.06f), V(-0.066f, 0.53f, 0.05f), V(-0.066f, 0.49f, 0.04f), V(-0.058f, 0.44f, 0.05f), V(-0.05f, 0.4f, 0.04f), V(-0.055f, 0.36f, 0.02f), V(-0.05f, 0.3f, 0.02f) },
        new[] { V(-0.075f, 0.65f, 0.065f), V(-0.045f, 0.625f, 0.09f), V(-0.03f, 0.59f, 0.09f), V(-0.01f, 0.575f, 0.088f) },
        new[] { V(0.1f, 0.7f, 0.02f), V(0.105f, 0.66f, 0f), V(0.09f, 0.62f, 0.02f), V(0.09f, 0.58f, 0.005f), V(0.07f, 0.55f, 0.02f) },
        new[] { V(0.066f, 0.43f, 0.01f), V(0.062f, 0.4f, 0.03f), V(0.068f, 0.37f, 0.01f), V(0.06f, 0.33f, 0.02f) },
    };
    static readonly Vector3[] Gash = { V(0.035f, 0.73f, 0.07f), V(0.05f, 0.69f, 0.085f), V(0.048f, 0.65f, 0.09f), V(0.058f, 0.605f, 0.08f) };

    static Volume Flesh()
    {
        Vector3 up = (Hip - Knee).normalized;
        var body = new Volume().Limb(Hip + up * 0.02f, Knee + up * 0.05f, 0.114f, 0.068f).Ball(V(0.022f, 0.665f, 0.02f), V(0.088f, 0.14f, 0.08f), 0.04f).Ball(V(-0.012f, 0.67f, -0.05f), V(0.088f, 0.14f, 0.072f), 0.04f).Ball(V(-0.043f, 0.55f, 0.042f), V(0.03f, 0.046f, 0.032f), 0.022f)
            .Ball(V(0f, 0.47f, 0.028f), V(0.063f, 0.07f, 0.06f), 0.03f).Ball(V(0f, 0.483f, 0.08f), V(0.031f, 0.037f, 0.019f), 0.011f).Limb(V(0f, 0.45f, 0.082f), V(0f, 0.4f, 0.062f), 0.012f, 0.012f, 0.014f);
        foreach (float side in Sides) body.Ball(V(side * 0.027f, 0.445f, 0.068f), V(0.017f, 0.02f, 0.016f), 0.012f).Ball(V(side * 0.048f, 0.462f, 0.02f), V(0.022f, 0.034f, 0.034f), 0.014f).Limb(V(side * 0.04f, 0.54f, -0.03f), V(side * 0.035f, 0.42f, -0.03f), 0.014f, 0.011f, 0.014f);
        body.Limb(Knee, V(0f, 0.25f, -0.004f), 0.056f, 0.046f, 0.03f).Ball(V(-0.022f, 0.35f, -0.024f), V(0.043f, 0.095f, 0.043f), 0.02f).Ball(V(0.026f, 0.365f, -0.02f), V(0.039f, 0.085f, 0.04f), 0.012f).Limb(V(-0.006f, 0.4f, 0.05f), V(-0.003f, 0.25f, 0.03f), 0.019f, 0.018f, 0.012f);
        return body.Fold(p =>
        {
            float vein = Veins.Min(v => ToPath(p, v)), cut = ToPath(p, Gash), front = S((p.z - 0.03f) / 0.04f);
            // Skin that has become too wide hangs in folds over the kneecap.
            float loose = 0.0017f * Mathf.Sin(p.y * 430f + 5f * Noise(p * 24f)) * front * Bell(p.y - 0.538f, 0.024f), creased = 0.001f * Mathf.Sin(p.y * 520f + 6f * Noise(p * 30f)) * front * Bell(p.y - 0.478f, 0.03f), behind = 0.0022f * (1f - S((p.z + 0.02f) / 0.03f)) * (Bell(p.y - 0.468f, 0.005f) + Bell(p.y - 0.452f, 0.004f));
            return loose + creased + behind - 0.0018f * Bell(vein, 0.0042f) - 0.0028f * Bell(cut - 0.006f, 0.0045f) + 0.0035f * Bell(cut, 0.0032f) - 0.0022f * (Noise(p * 34f) - 0.5f);
        });
    }

    static Color LegSkin(Vector3 p)
    {
        Color c = Skin(p, S((0.62f - p.y) / 0.3f) * 0.8f + 0.25f * S(-p.z / 0.05f));
        c = Bruised(c, p, V(-0.05f, 0.66f, 0.075f), 0.036f);
        c = Bruised(c, p, V(0.09f, 0.58f, -0.01f), 0.03f);
        c = Bruised(c, p, V(0.03f, 0.385f, 0.05f), 0.024f);
        c = Color.Lerp(c, Vein, 0.62f * Bell(Veins.Min(v => ToPath(p, v)), 0.0045f));
        // The knee he fell on, scabbed over.
        float knee = (p - V(0.004f, 0.488f, 0.1f)).magnitude / 0.03f, scab = Rough(p, 75f);
        c = Color.Lerp(c, C("#6b2a22"), 0.6f * S((1.15f - knee) * 2f));
        c = Color.Lerp(c, C("#2c100b"), 0.9f * S((0.95f - knee) * 2.5f) * S(scab * 6f - 2.6f));
        float cut = ToPath(p, Gash);
        c = Color.Lerp(c, C("#6e2b2a"), 0.65f * Bell(cut, 0.013f));
        c = Color.Lerp(c, Crust, Bell(cut, 0.0032f));
        // It ran down in thin lines and dried.
        float below = Hip.y + 0.03f - p.y + (p.z - Hip.z) * 0.25f, turn = Mathf.Atan2(p.x, p.z - Hip.z), line = Noise(V(turn * 7f, 3f, p.y * 5f)), length = 0.03f + 0.3f * Mathf.Pow(Noise(V(turn * 7f, 8f, 1f)), 2.2f);
        c = Color.Lerp(c, Blood, 0.88f * S((line - 0.46f) * 9f) * S((length - below) / 0.03f + 0.5f));
        return Color.Lerp(c, Blood, 0.75f * S((0.028f - below + 0.02f * Noise(p * 60f)) / 0.016f));
    }

    public static GameObject Leg()
    {
        dice = new System.Random(42);
        var model = new Model("Gerald leg");
        Vector3 up = (Hip - Knee).normalized;
        const float joint = 0.428f;
        // Both halves dive under each other at the joint, so it stays closed when it kicks.
        Volume thigh = Flesh().Fold(p => 0.007f * S((joint - p.y) / 0.022f)).Cut(Hip + up * 0.03f, up).Cut(V(0f, joint - 0.03f, 0f), Vector3.down);
        var s = new Sculpt();
        thigh.Skin(s, Dead, 0.0062f, -Hip);
        s.Shade(0, (p, n, c) => LegSkin(p + Hip));
        Wound(s, thigh, Hip + up * 0.03f, up, -Hip, 0.013f, 0.021f, new[] { V(0.012f, 0.004f, 0.0185f) }, 0.036f, null);
        for (int i = 0; i < 9; i++)
        {
            Vector3 at = Between(Gash, 0.04f + i * 0.115f), aside = V(0.0125f, R(-0.004f, 0.004f), 0f);
            Stitch(s, thigh, Down(thigh, at - aside), Down(thigh, at + aside), -Hip, 0.0017f);
        }
        // What held it to him has been torn out: loops over the edge, some with a loose end.
        for (int i = 0; i < 13; i++)
        {
            Vector3 way = Vector3.ProjectOnPlane(Quaternion.Euler(0f, i * 27.7f + R(-5f, 5f), 0f) * Vector3.forward, up).normalized, foot = thigh.Touch(Hip + up * R(0.008f, 0.014f) + way * 0.4f, -way), edge = thigh.Touch(Hip + up * 0.022f + way * 0.4f, -way) + up * 0.014f;
            Vector3 n = thigh.Normal(foot), end = i % 3 == 0 ? edge + way * R(0.004f, 0.012f) + up * R(0.006f, 0.014f) : edge - way * R(0.014f, 0.02f) - up * 0.004f;
            Lean.Cord(s, Twine, new[] { foot - n * 0.004f, foot + n * 0.0012f, foot + n * 0.0034f + up * 0.006f, edge + way * 0.002f, Vector3.Lerp(edge, end, 0.5f) + up * 0.002f, end }.Select(p => p - Hip).ToArray(), _ => 0.0018f, 6);
            s.Lathe(Wet.Times(0.35f), foot - Hip - n * 0.0006f, n, 9, H(0.0042f, 0f), H(0.0028f, 0.001f), H(0f, 0.0005f));
        }
        Sculpt.Lighten(1.8f, s);
        Hairs(s, thigh, 620, () => { Vector3 way = Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward; float t = 1f - Mathf.Sqrt(R(0f, 1f)); return (V(0f, Mathf.Lerp(0.445f, 0.8f, t), Mathf.Lerp(0.02f, -0.05f, t)) + way * 0.3f, -way); }, V(0f, -1f, 0f), 0.017f, 0.00042f, -Hip);
        Transform upper = Whole(model, "Thigh", null, Hip, s);

        var low = new Sculpt();
        Volume calf = Flesh().Fold(p => 0.007f * S((p.y - joint) / 0.022f)).Cut(V(0f, joint + 0.075f, 0f), Vector3.up).Cut(V(0f, 0.262f, 0f), Vector3.down);
        calf.Skin(low, Dead, 0.0062f, -Knee);
        low.Shade(0, (p, n, c) => Color.Lerp(LegSkin(p + Knee), Mud * 0.5f, 0.75f * S((0.315f - p.y - Knee.y) / 0.03f)));
        Boot(low, -Knee);
        Sculpt.Lighten(1.8f, low);
        Hairs(low, calf, 420, () => { Vector3 way = Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward; return (V(0f, R(0.31f, 0.44f), 0.01f) + way * 0.3f, -way); }, V(0f, -1f, 0f), 0.019f, 0.00042f, -Knee);
        Whole(model, "Shin", upper, Knee - Hip, low);
        return model.Save();
    }

    static Vector3 Between(Vector3[] path, float t)
    {
        float f = Mathf.Clamp01(t) * (path.Length - 1);
        int i = Mathf.Min((int)f, path.Length - 2);
        return Vector3.Lerp(path[i], path[i + 1], f - i);
    }

    static Vector3 Down(Volume body, Vector3 near) => body.Touch(V(near.x, near.y, 0.4f), Vector3.back);

    // A rubber boot of twenty winters: folds at the ankle, a seam behind, a strip around the foot and bars below.
    static void Boot(Sculpt s, Vector3 shift)
    {
        Vector3 rim = V(0f, 0.3f, -0.008f), ankle = V(0f, 0.115f, -0.028f);
        var boot = new Volume().Limb(rim, ankle, 0.0825f, 0.06f).Ball(V(0f, 0.07f, -0.038f), V(0.062f, 0.07f, 0.064f), 0.03f).Limb(V(0f, 0.1f, 0.01f), V(0.002f, 0.062f, 0.12f), 0.055f, 0.05f, 0.04f).Ball(V(0.004f, 0.056f, 0.155f), V(0.069f, 0.05f, 0.077f), 0.03f)
            .CarveLimb(rim + V(0f, 0.02f, 0f), V(0f, 0.255f, -0.014f), 0.071f, 0.068f, 0.004f).Cut(rim - V(0f, 0.012f, 0f), Vector3.up).Cut(V(0f, 0.028f, 0f), Vector3.down);
        float Creased(Vector3 p)
        {
            // They run around the ankle, deepest in front where the foot bends and behind above the heel.
            float turn = Mathf.Atan2(p.x, p.z + 0.03f), along = p.y - 0.35f * Mathf.Max(0f, 0.03f - Mathf.Abs(p.x)) + 0.01f * Mathf.Sin(turn * 2f + 1f) + 0.012f * Noise(p * 18f);
            float depth = Bell(p.y - 0.135f, 0.045f) * (0.35f + 0.65f * Mathf.Abs(Mathf.Cos(turn))) * S((0.075f - p.z) / 0.03f + 0.5f), wave = Mathf.Sin(along * 235f);
            float toes = Bell(p.z - 0.1f, 0.022f) * S((p.y - 0.05f) / 0.03f) * Mathf.Sin(p.z * 330f + p.x * 25f + 3f * Noise(p * 20f));
            return depth * wave * (wave > 0f ? 1.5f : 0.8f) + 0.4f * toes;
        }
        boot.Fold(p => 0.0036f * Creased(p) - 0.0016f * Bell(p.x, 0.005f) * S((-p.z - 0.05f) / 0.02f) - 0.0014f * S((p.z - 0.142f - 4f * p.x * p.x) / 0.004f) - 0.0013f * S((0.105f - p.y - 0.25f * (p.z + 0.09f)) / 0.004f) * S((-0.02f - p.z) / 0.01f) - 0.0025f * (Noise(p * 15f) - 0.5f));
        int from = s.Count;
        boot.Skin(s, Rubber, 0.0062f, shift);
        Color Worn(Vector3 p, Color c)
        {
            float patch = Rough(p, 22f), small = Rough(p, 90f), bend = Creased(p);
            c = Color.Lerp(c, C("#37301a"), 0.7f * S(patch * 2.4f - 0.7f)) * (0.75f + 0.45f * small);
            c = Color.Lerp(c, C("#1b150c"), 0.7f * S(bend * 1.3f - 0.1f));
            c = Color.Lerp(c, C("#83703f"), 0.45f * S(-bend * 1.6f - 0.2f) * small * 1.5f);
            // The toe is scuffed grey, and mud never comes off entirely.
            c = Color.Lerp(c, C("#978866"), 0.6f * S((p.z - 0.175f) / 0.03f) * S(small * 5f - 2.2f) * S((p.y - 0.04f) / 0.02f));
            c = Color.Lerp(c, Mud, 0.92f * S((0.045f + 0.085f * Rough(p + Vector3.one, 24f) - p.y) / 0.02f));
            c = Color.Lerp(c, Mud, 0.6f * S(Rough(p + Vector3.one * 4f, 40f) * 5f - 3.1f));
            float turn = Mathf.Atan2(p.x, p.z), run = Noise(V(turn * 6f, 3f, p.y * 4f)), length = 0.02f + 0.2f * Noise(V(turn * 6f, 9f, 1f));
            c = Color.Lerp(c, Blood, 0.85f * S((run - 0.6f) * 9f) * S((p.y - rim.y + length) / 0.02f));
            return p.y > 0.2f && new Vector2(p.x, p.z - rim.z + (rim.y - p.y) * 0.1f).magnitude < 0.0745f - (rim.y - p.y) * 0.03f ? C("#1c1812") * (0.4f + 0.6f * small) : c;
        }
        s.Shade(from, (p, n, c) => Worn(p - shift, c));

        // The edge: thin rubber with a thick band around it, a little out of round.
        from = s.Count;
        (float off, float y)[] band = { (-0.001f, -0.034f), (0.0035f, -0.032f), (0.0042f, -0.027f), (0.0042f, -0.012f), (0.0036f, -0.0095f), (0.0018f, -0.008f), (0.0018f, -0.003f), (0.0044f, -0.001f), (0.0056f, 0.0025f), (0.0044f, 0.0062f), (0.001f, 0.0075f), (-0.0018f, 0.006f), (-0.0026f, 0.002f), (-0.003f, -0.012f), (-0.0125f, -0.016f) };
        s.Sheet(Rubber.Times(0.9f), (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = 0.0825f + 0.0018f * Mathf.Sin(a * 2f + 0.7f), sag = 0.0035f * Mathf.Sin(a + 0.5f) + 0.002f * Mathf.Sin(a * 3f);
            int i = Mathf.RoundToInt(r * (band.Length - 1));
            Vector2 slope = Slope(band, i);
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            return (rim + way * (wide + band[i].off) + V(0f, band[i].y + sag, 0f) + shift, (way * slope.x + Vector3.up * slope.y).normalized);
        }, band.Length, 49);
        s.Shade(from, (p, n, c) => Worn(p - shift, c));

        // Around the sole.
        Volume print = new Volume().Limb(V(0f, 0f, -0.037f), V(0.001f, 0f, 0.05f), 0.068f, 0.056f, 0.02f).Limb(V(0.001f, 0f, 0.05f), V(0.004f, 0f, 0.16f), 0.056f, 0.0745f, 0.03f);
        Vector3 heart = V(0f, 0f, 0.06f);
        const int around = 72;
        var edge = new (Vector3 at, Vector3 n)[around + 1];
        for (int i = 0; i <= around; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 360f / around, 0f) * Vector3.forward, on = print.Touch(heart + way * 0.4f, -way);
            edge[i] = (on, print.Normal(on));
        }
        // The toe curls up.
        float Lift(float z) => 0.012f * Mathf.Pow(Mathf.Clamp01((z - 0.15f) / 0.09f), 2f);
        (float off, float y)[] foot = { (-0.002f, 0.009f), (0.0005f, 0.0095f), (0.0015f, 0.011f), (0.0015f, 0.0165f), (-0.0012f, 0.0175f), (-0.0012f, 0.0195f), (0.0008f, 0.0205f), (0.0012f, 0.033f), (0.0002f, 0.0355f), (-0.004f, 0.037f), (-0.014f, 0.039f) };
        from = s.Count;
        s.Sheet(Sole, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (foot.Length - 1));
            (Vector3 on, Vector3 n) = edge[Mathf.RoundToInt(c * around)];
            Vector2 slope = Slope(foot, i);
            return (on + n * foot[i].off + V(0f, foot[i].y + Lift(on.z), 0f) + shift, (n * slope.x + Vector3.up * slope.y).normalized);
        }, foot.Length, around + 1);
        s.Sheet(Sole.Times(0.6f), (r, c) => { Vector3 on = Vector3.Lerp(heart, edge[Mathf.RoundToInt(c * around)].at, r * 0.985f); return (on + V(0f, 0.009f + Lift(on.z), 0f) + shift, Vector3.down); }, 5, around + 1);
        for (int i = 0; i < 15; i++)
        {
            float z = -0.092f + i * 0.0215f;
            if (i == 5 || i == 6) continue;
            float l = print.Touch(V(-0.2f, 0f, z), Vector3.right).x, r = print.Touch(V(0.2f, 0f, z), Vector3.left).x;
            s.Box(Sole, V((l + r) / 2f, 0.0062f + Lift(z), z) + shift, V((r - l) / 2f - 0.001f, 0.0062f, 0.0066f), 0.0018f, null, 1);
        }
        s.Shade(from, (p, n, c) => Color.Lerp(c * (0.7f + 0.6f * Rough(p, 70f)), Mud * 1.5f, 0.75f * S(Rough(p - shift, 34f) * 3.4f - 1.3f)));
    }

    // Which way the outside of a profile looks at one of its points.
    static Vector2 Slope((float off, float y)[] line, int i)
    {
        (float off, float y) a = line[Mathf.Max(i - 1, 0)], b = line[Mathf.Min(i + 1, line.Length - 1)];
        return H(b.y - a.y, a.off - b.off).normalized;
    }

    // ---- It takes the throne. 58 x 40 x 38 cm.

    // Drawn at the size of a grown man and made smaller at the end: it has to fit through every door.
    const float Small = 0.65f, SeatX = -0.13f, Top = 0.225f;

    static readonly Vector3[] Split = Enumerable.Range(0, 9).Select(i => V(0.004f * Mathf.Sin(i * 1.7f), 0.345f - i * 0.017f, 0.06f)).ToArray();

    public static GameObject Behind()
    {
        dice = new System.Random(44);
        var model = new Model("Gerald behind");
        Sculpt s = Cushion();
        s.Move(0, Vector3.zero, Quaternion.identity, Small);
        Sculpt.Lighten(1.1f, s);
        Whole(model, "Cushion", null, Vector3.zero, s);
        Whole(model, "Buttocks", null, V(SeatX, Top - 0.022f, 0f) * Small, Buttocks());
        Sculpt box = Chest();
        box.Move(0, Vector3.zero, Quaternion.identity, Small);
        Sculpt.Lighten(1.7f, box);
        Whole(model, "Jewels", null, V(0.29f, Top - 0.013f, 0.01f) * Small, box, Quaternion.Euler(0f, -12f, 0f));
        return model.Save();
    }

    static Sculpt Buttocks()
    {
        var shape = new Volume();
        // Old and heavy: the weight hangs low and spreads on the cushion.
        foreach (float side in Sides) shape.Ball(V(side * 0.095f, 0.112f, 0.036f), V(0.118f, 0.122f, 0.15f), 0.012f, Quaternion.Euler(0f, 0f, side * 12f));
        foreach (float side in Sides) shape.Ball(V(side * 0.085f, 0.19f, -0.005f), V(0.09f, 0.09f, 0.095f), 0.04f);
        shape.Limb(V(-0.06f, 0.27f, -0.035f), V(0.06f, 0.27f, -0.035f), 0.09f, 0.09f, 0.05f).Limb(V(-0.065f, 0.4f, -0.036f), V(0.065f, 0.4f, -0.036f), 0.09f, 0.09f, 0.05f);
        // The fat above the hips.
        foreach (float side in Sides) shape.Ball(V(side * 0.12f, 0.31f, -0.025f), V(0.05f, 0.03f, 0.066f), 0.03f);
        foreach (float side in Sides) shape.CarveBall(V(side * 0.042f, 0.262f, 0.079f), V(0.013f, 0.013f, 0.012f), 0.022f);
        shape.CarveLimb(V(0f, 0.23f, 0.098f), V(0f, 0.4f, 0.072f), 0.012f, 0.012f, 0.025f);
        shape.Fold(p =>
        {
            float back = S((p.z - 0.01f) / 0.05f), low = S((0.2f - p.y) / 0.08f), dent = Noise(p * 42f) - 0.5f, cut = ToPath(V(p.x, p.y, 0.06f), Split), x = Mathf.Abs(p.x);
            float cleft = Bell(p.x, 0.0075f) * back * S((0.235f - p.y) / 0.05f);
            return 0.004f * dent * low * back + 0.0025f * (Noise(p * 90f) - 0.5f) * low + 0.007f * cleft + 0.0016f * Mathf.Sin(p.y * 300f + 4f * Noise(p * 14f)) * S((x - 0.09f) / 0.05f) * Bell(p.y - 0.265f, 0.03f)
                + back * (0.006f * Bell(cut, 0.004f) - 0.004f * Bell(cut - 0.009f, 0.006f));
        });
        shape.Cut(V(0f, 0.355f, 0f), V(0f, 1f, 0.1f)).Cut(V(0f, 0f, -0.08f), Vector3.back).Cut(V(0f, -0.005f, 0f), Vector3.down);
        var skin = new Sculpt();
        shape.Skin(skin, Dead, 0.0085f);
        skin.Shade(0, (p, n, c) =>
        {
            float x = Mathf.Abs(p.x);
            Color own = Skin(p * 0.7f, S((0.13f - p.y) / 0.12f) * 0.95f);
            // Two men, once.
            own = p.x < 0.002f ? own * new Color(0.86f, 1f, 0.84f) : own * new Color(1.16f, 0.98f, 0.86f);
            own = Color.Lerp(own, C("#7d4038"), 0.5f * Bell(x - 0.1f, 0.05f) * Bell(p.y - 0.09f, 0.05f) * S(n.z * 1.5f) * (0.4f + Rough(p, 50f)));
            own = Bruised(own, p, V(0.14f, 0.18f, 0.12f), 0.042f);
            own = Bruised(own, p, V(-0.07f, 0.22f, 0.11f), 0.032f);
            // Stretched once, and never again as it was.
            float mark = Mathf.Sin(p.y * 210f + 160f * x + 5f * Noise(p * 20f));
            own = Color.Lerp(own, C("#a39a86"), 0.4f * S(mark * 4f - 2.7f) * Bell(x - 0.165f, 0.035f) * Bell(p.y - 0.17f, 0.07f));
            own = Color.Lerp(own, C("#1a0d12"), 0.9f * Bell(p.x, 0.013f) * S((0.235f - p.y) / 0.04f) * S(p.z / 0.05f));
            float cut = ToPath(V(p.x, p.y, 0.06f), Split);
            if (p.z > 0f) own = Color.Lerp(Color.Lerp(own, C("#6b2826"), 0.7f * Bell(cut, 0.019f)), Crust, Bell(cut, 0.0045f));
            float below = 0.355f - p.y - 0.1f * p.z, turn = Mathf.Atan2(p.x, p.z + 0.04f), line = Noise(V(turn * 9f, 3f, p.y * 5f)), length = 0.03f + 0.34f * Mathf.Pow(Noise(V(turn * 9f, 8f, 1f)), 2.4f);
            own = Color.Lerp(own, Blood, 0.88f * S((line - 0.47f) * 9f) * S((length - below) / 0.03f + 0.5f));
            own = Color.Lerp(own, Blood, 0.75f * S((0.03f - below + 0.025f * Noise(p * 50f)) / 0.018f));
            own = Color.Lerp(own, Blood, 0.8f * S((-0.06f - p.z + 0.02f * Noise(p * 45f)) / 0.012f));
            return Color.Lerp(own, Blood, 0.6f * S((0.02f + 0.02f * Noise(p * 30f) - p.y) / 0.02f));
        });
        // The spine stands in the middle of the back, between its two long muscles.
        Wound(skin, shape, V(0f, 0.355f, -0.012f), V(0f, 1f, 0.1f).normalized, Vector3.zero, 0.02f, 0.03f, new[] { V(0f, 0.008f, 0.024f) }, 0.032f, p => p.z < -0.07f);
        Wound(skin, shape, V(0f, 0.17f, -0.08f), Vector3.back, Vector3.zero, 0.024f, 0.034f, new[] { V(0.092f, 0.02f, 0.021f), V(-0.092f, 0.02f, 0.021f) }, 0.014f, p => p.y > 0.335f || p.y < 0.006f);
        for (int i = 0; i < 8; i++)
        {
            float y = Mathf.Lerp(0.338f, 0.216f, i / 7f), lean = R(-0.005f, 0.005f), x = 0.004f * Mathf.Sin((0.345f - y) * 100f);
            Stitch(skin, shape, Down(shape, V(x - 0.019f, y + lean, 0f)), Down(shape, V(x + 0.019f, y - lean, 0f)), Vector3.zero, 0.0026f);
        }
        // Moles and sores, small ones.
        foreach ((float x, float y, float size, string hex) in new[] { (-0.135f, 0.15f, 0.004f, "#3a2119"), (-0.16f, 0.21f, 0.0035f, "#2c1a14"), (0.045f, 0.3f, 0.004f, "#2c1a14") })
        {
            Vector3 on = Down(shape, V(x, y, 0f)), n = shape.Normal(on);
            skin.Lathe(Paint.Of(hex, 0.4f), on - n * 0.0008f, n, 10, H(size * 1.3f, 0f), H(size, size * 0.25f), H(size * 0.5f, size * 0.45f), H(0f, size * 0.5f));
        }
        skin.Move(0, Vector3.zero, Quaternion.identity, Small);
        Sculpt.Lighten(2.1f, skin);
        int hair = skin.Count;
        Hairs(skin, shape, 380, () => (V(R(-0.135f, 0.135f), R(0.05f, 0.32f), 0.5f), Vector3.back), V(0f, -1f, 0f), 0.014f, 0.0004f, Vector3.zero);
        // More of it low on the back, as with every old man.
        Hairs(skin, shape, 170, () => (V(R(-0.05f, 0.05f), R(0.2f, 0.33f), 0.5f), Vector3.back), V(0f, -0.8f, 0f), 0.017f, 0.0004f, Vector3.zero);
        skin.Move(hair, Vector3.zero, Quaternion.identity, Small);
        return skin;
    }

    static Sculpt Cushion()
    {
        var s = new Sculpt();
        // A gilded stool of which the gold is going.
        s.Box(Gilt, V(0f, 0.068f, 0f), V(0.392f, 0.019f, 0.242f), 0.007f, null, 3);
        s.Box(Gilt, V(0f, 0.084f, 0f), V(0.402f, 0.006f, 0.252f), 0.006f, null, 3);
        s.Box(Gilt, V(0f, 0.052f, 0f), V(0.399f, 0.005f, 0.249f), 0.005f, null, 3);
        Vector2[] bead = { H(0.0095f, 0f), H(0.0085f, 0.004f), H(0.005f, 0.0072f), H(0f, 0.0085f) };
        for (int i = 0; i < 27; i++) foreach (float z in Sides) s.Lathe(Gilt, V(-0.364f + i * 0.028f, 0.068f, z * 0.2415f), V(0f, 0f, z), 10, bead);
        for (int i = 0; i < 16; i++) foreach (float x in Sides) s.Lathe(Gilt, V(x * 0.3915f, 0.068f, -0.21f + i * 0.028f), V(x, 0f, 0f), 10, bead);
        foreach (float x in Sides) foreach (float z in Sides) s.Lathe(Gilt, V(x * 0.34f, 0f, z * 0.19f), Vector3.up, 24, H(0f, 0f), H(0.02f, 0f), H(0.03f, 0.006f), H(0.036f, 0.016f), H(0.034f, 0.027f), H(0.022f, 0.034f), H(0.019f, 0.038f), H(0.03f, 0.043f), H(0.032f, 0.05f));
        s.Shade(0, (p, n, c) =>
        {
            c = Color.Lerp(c, C("#4a1c12"), 0.75f * S(Rough(p, 26f) * 5f - 3f));
            return Color.Lerp(c, C("#1c130a"), 0.75f * S(1.3f * Rough(p, 80f) - 0.35f + (n.y < -0.2f ? 0.5f : 0f))) * (n.y > 0.5f ? 1.1f : 1f);
        });

        float Dent(float x, float z) => 0.026f * Mathf.Exp(-(Mathf.Pow((x - SeatX) / 1.25f, 2f) + z * z) / 0.022f) + 0.013f * Mathf.Exp(-(Mathf.Pow(x - 0.29f, 2f) + z * z) / 0.0085f);
        Vector3 Cloth(float way, float r, float c)
        {
            float x = c * 2f - 1f, z = r * 2f - 1f, high = Mathf.Pow(Mathf.Max(0f, (1f - Mathf.Pow(Mathf.Abs(x), 4f)) * (1f - Mathf.Pow(Mathf.Abs(z), 4f))), 0.44f);
            float px = x * 0.42f * (1f - 0.06f * (1f - z * z)), pz = z * 0.265f * (1f - 0.075f * (1f - x * x));
            // Folds run from the corners, and to where the weight is.
            float corner = 0f;
            foreach (float a in Sides) foreach (float b in Sides) { float dx = px - a * 0.42f, dz = pz - b * 0.265f, far = Mathf.Sqrt(dx * dx + dz * dz); corner += Mathf.Sin(Mathf.Atan2(-dz * b, -dx * a) * 17f + a * 2f + b) * Bell(far - 0.05f, 0.075f); }
            float fx = (px - SeatX) / 1.2f, seat = Mathf.Sqrt(fx * fx + pz * pz), pull = Mathf.Sin(Mathf.Atan2(pz, fx) * 13f + 2f * Mathf.Sin(seat * 20f)) * Bell(seat - 0.215f, 0.045f);
            return V(px, 0.15f + way * high * 0.077f + high * (0.0035f * corner + 0.003f * pull + 0.004f * (Noise(V(px, way, pz) * 22f) - 0.5f)) - (way > 0f ? Dent(px, pz) * high : 0f), pz);
        }
        // More points where it turns over.
        float Even(float t) => Mathf.Lerp(t, 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI), 0.7f);
        foreach (float way in Sides)
        {
            int from = s.Count;
            s.Sheet(Velvet, (r, c) =>
            {
                float a = Even(r), b = Even(c);
                Vector3 n = Vector3.Cross(Cloth(way, Mathf.Min(1f, a + 0.006f), b) - Cloth(way, Mathf.Max(0f, a - 0.006f), b), Cloth(way, a, Mathf.Min(1f, b + 0.006f)) - Cloth(way, a, Mathf.Max(0f, b - 0.006f))).normalized;
                return (Cloth(way, a, b), n.y * way < 0f ? -n : n);
            }, way > 0f ? 58 : 20, way > 0f ? 84 : 28);
            s.Shade(from, (p, n, c) =>
            {
                float seat = Mathf.Sqrt(Mathf.Pow((p.x - SeatX) / 1.3f, 2f) + Mathf.Pow(p.z - 0.02f, 2f)), stain = 0.17f + 0.18f * (Rough(p, 19f) - 0.5f);
                c = c * (0.65f + 0.7f * Rough(p, 30f));
                c = Color.Lerp(c, C("#5a4238"), 0.5f * S(Rough(p + Vector3.one, 17f) * 5f - 3f));
                c = Color.Lerp(c, C("#120304"), 0.88f * S((stain - seat) / 0.012f));
                return Color.Lerp(c, C("#120304"), 0.6f * S((0.142f - p.y) / 0.03f));
            });
        }
        // A twisted cord around it, a little loose by now.
        Vector3 Edge(float x, float z) => V(x * 0.424f * (1f - 0.06f * (1f - z * z)), 0.15f, z * 0.269f * (1f - 0.075f * (1f - x * x)));
        Vector3 Around(float t)
        {
            t = Mathf.Repeat(t, 1f) * 4f;
            float f = (t % 1f) * 2f - 1f;
            return t < 1f ? Edge(f, 1f) : t < 2f ? Edge(1f, -f) : t < 3f ? Edge(-f, -1f) : Edge(-1f, f);
        }
        int cord = s.Count;
        s.Sheet(Gilt, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, turn = 2f * a - r * 2f * Mathf.PI * 75f;
            Vector3 at = Around(r), along = (Around(r + 0.002f) - Around(r - 0.002f)).normalized, side = Vector3.Cross(along, Vector3.up), outward = side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
            return (at + outward * (0.0095f + 0.0022f * Mathf.Cos(turn)), (outward + along * 0.5f * Mathf.Sin(turn)).normalized);
        }, 301, 9);
        // Tassels, the threads apart.
        foreach (float x in Sides) foreach (float z in Sides)
        {
            Vector3 at = V(x * 0.425f, 0.145f, z * 0.268f);
            s.Lathe(Gilt, at - V(0f, 0.03f, 0f), Vector3.up, 18, H(0.0075f, -0.006f), H(0.0085f, 0f), H(0.016f, 0.008f), H(0.0185f, 0.019f), H(0.016f, 0.03f), H(0.009f, 0.038f), H(0f, 0.041f));
            s.Lathe(Gilt, at - V(0f, 0.04f, 0f), Vector3.up, 16, H(0.0095f, -0.004f), H(0.0125f, 0f), H(0.0095f, 0.004f));
            s.Sheet(Gilt, (r, c) =>
            {
                float a = c * 2f * Mathf.PI, wide = Mathf.Lerp(0.0095f, 0.0205f, Mathf.Pow(r, 0.6f)) * (1f + 0.13f * Mathf.Cos(a * 11f));
                Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
                return (at + way * wide + V(x * 0.004f * r, -0.043f - (0.055f + 0.005f * Mathf.Sin(a * 3f + x)) * r, 0f), (way + V(-way.z, 0f, way.x) * 0.6f * Mathf.Sin(a * 11f)).normalized);
            }, 5, 45);
        }
        s.Shade(cord, (p, n, c) => Color.Lerp(c * 0.85f, C("#22160b"), 0.8f * S(Rough(p, 38f) * 2.4f - 0.7f)));
        return s;
    }

    // Shut, and it stays shut.
    static Sculpt Chest()
    {
        var box = new Sculpt();
        const float wide = 0.1f, deep = 0.069f, seam = 0.098f, high = 0.046f;
        box.Box(Hide, V(0f, 0.054f, 0f), V(wide, 0.044f, deep), 0.004f, null, 3);
        Vector3 Vault(float x, float a, float far) => V(x, seam + 0.004f + Mathf.Sin(a) * high * far, Mathf.Cos(a) * deep * far);
        Vector3 Out(float a) => V(0f, Mathf.Sin(a) * deep, Mathf.Cos(a) * high).normalized;
        box.Sheet(Hide, (r, c) => { float x = r * 2f - 1f, edge = Mathf.Clamp01((Mathf.Abs(x) - 0.94f) / 0.06f); return (Vault(x * (wide + 0.001f), c * Mathf.PI, 1f - 0.045f * edge * edge), (Out(c * Mathf.PI) + V(Mathf.Sign(x) * edge, 0f, 0f)).normalized); }, 33, 25);
        foreach (float side in Sides) box.Sheet(Hide, (r, c) => (Vault(side * (wide + 0.001f), c * Mathf.PI, r * 0.955f), V(side, 0f, 0f)), 4, 25);
        box.Shade(0, (p, n, c) =>
        {
            c = c * (0.6f + 0.75f * Rough(p, 90f));
            c = Color.Lerp(c, C("#6e4a35"), 0.6f * S(Rough(p, 45f) * 4f - 2.4f + 0.8f * S((Mathf.Abs(p.x) - 0.09f) / 0.01f)));
            return Color.Lerp(c, C("#0c0508"), 0.7f * S((0.03f - p.y) / 0.02f) + 0.6f * Bell(p.y - seam, 0.006f));
        });
        int metal = box.Count;
        // A dark gap between two thin edges.
        box.Box(Black, V(0f, seam, 0f), V(wide + 0.0008f, 0.0022f, deep + 0.0008f), 0.001f, null, 1);
        foreach (float side in Sides) box.Box(Brass, V(0f, seam + side * 0.0036f, 0f), V(wide + 0.0025f, 0.0019f, deep + 0.0025f), 0.0012f, null, 2);
        Vector2[] nail = { H(0.0026f, 0f), H(0.002f, 0.0014f), H(0f, 0.002f) };
        foreach (float side in Sides)
        {
            foreach (float x in new[] { 0.056f, 0.0955f })
            {
                Vector3[] strap = new[] { V(side * x, 0.012f, deep), V(side * x, 0.05f, deep), V(side * x, seam - 0.004f, deep) }.Concat(Enumerable.Range(0, 21).Select(i => Vault(side * x, i / 20f * Mathf.PI, 1f))).Concat(new[] { V(side * x, seam - 0.004f, -deep), V(side * x, 0.05f, -deep), V(side * x, 0.012f, -deep) }).ToArray();
                Band(box, strap, 0.0052f, 0.0016f);
                for (int i = 1; i < 8; i++) if (i != 4) { float a = i / 8f * Mathf.PI; box.Lathe(Brass, Vault(side * x, a, 1.02f), Out(a), 8, nail); }
                foreach (float y in new[] { 0.028f, 0.05f, 0.072f }) foreach (float z in Sides) box.Lathe(Brass, V(side * x, y, z * (deep + 0.0014f)), V(0f, 0f, z), 8, nail);
            }
            foreach (float z in Sides)
            {
                box.Lathe(Brass, V(side * 0.084f, -0.004f, z * 0.054f), Vector3.up, 16, H(0f, 0f), H(0.006f, 0.0005f), H(0.0105f, 0.005f), H(0.011f, 0.009f), H(0.007f, 0.0145f), H(0.009f, 0.0165f));
                box.Box(Brass, V(side * (wide - 0.0105f), 0.0215f, z * (deep - 0.0105f)), V(0.0122f, 0.0125f, 0.0122f), 0.003f, null, 2);
            }
            // Hinges behind, a ring to carry it by at the side.
            box.Tube(Brass, 0.0032f, 10, V(side * 0.056f - 0.014f, seam, -deep - 0.004f), V(side * 0.056f + 0.014f, seam, -deep - 0.004f));
            box.Lathe(Brass, V(side * (wide + 0.0005f), 0.066f, 0f), V(side, 0f, 0f), 18, H(0.0135f, 0f), H(0.0128f, 0.0014f), H(0.005f, 0.0018f), H(0.0045f, 0.0025f));
            box.Tube(Brass, Enumerable.Range(0, 15).Select(i => Mathf.Lerp(-0.35f, Mathf.PI + 0.35f, i / 14f)).Select(a => V(side * (wide + 0.0035f), 0.066f - Mathf.Sin(a) * 0.0155f, Mathf.Cos(a) * 0.0155f)).ToArray(), _ => 0.0019f, 7);
        }
        // The hasp, and a lock that means it.
        box.Box(Brass, V(0f, 0.1f, deep + 0.0035f), V(0.0115f, 0.019f, 0.0018f), 0.0016f, null, 2);
        box.Box(Brass, V(0f, 0.062f, deep + 0.0015f), V(0.0185f, 0.0175f, 0.0014f), 0.0012f, null, 2);
        box.Lathe(Steel, V(0f, 0.0605f, deep + 0.004f), Vector3.forward, 30, H(0.0195f, 0f), H(0.0207f, 0.0014f), H(0.0207f, 0.0085f), H(0.0195f, 0.0102f), H(0.0165f, 0.0104f), H(0.0158f, 0.0096f), H(0f, 0.0098f));
        box.Tube(Steel, new[] { V(-0.0125f, 0.074f, deep + 0.009f), V(-0.0125f, 0.09f, deep + 0.009f) }.Concat(Enumerable.Range(0, 11).Select(i => Mathf.PI - i / 10f * Mathf.PI).Select(a => V(Mathf.Cos(a) * 0.0125f, 0.094f + Mathf.Sin(a) * 0.0125f, deep + 0.009f))).Concat(new[] { V(0.0125f, 0.09f, deep + 0.009f), V(0.0125f, 0.074f, deep + 0.009f) }).ToArray(), _ => 0.003f, 10);
        box.Lathe(Brass, V(0f, 0.0595f, deep + 0.0136f), Vector3.forward, 20, H(0.0075f, 0f), H(0.007f, 0.0011f), H(0f, 0.0012f));
        Vector3 key = V(0f, 0.0612f, deep + 0.0152f);
        box.Lathe(Black, key, Vector3.forward, 12, H(0.0021f, 0f), H(0f, 0.0001f));
        Lean.Stroke(box, Black, key, key - V(0f, 0.006f, 0f), Vector3.forward, 0.0009f);
        // It was made for a king: a small worn crown on the lid.
        Vector3 crown = V(0f, seam + high + 0.0035f, 0f);
        box.Lathe(Brass, crown, Vector3.up, 28, H(0.026f, -0.002f), H(0.0265f, 0.002f), H(0.0225f, 0.0035f), H(0.0215f, 0.0065f), H(0.0232f, 0.0075f), H(0.0232f, 0.0105f), H(0.0215f, 0.0115f), H(0.0195f, 0.0115f), H(0.0195f, 0.004f), H(0f, 0.0045f));
        foreach (bool isOut in new[] { true, false })
            box.Sheet(Brass, (r, c) =>
            {
                float a = c * 2f * Mathf.PI, y = Mathf.Lerp(0.008f, 0.014f + 0.017f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4f)), 1.6f), r);
                Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
                return (crown + way * ((isOut ? 0.0218f : 0.0203f) + 0.1f * (y - 0.008f)) + V(0f, y, 0f), isOut ? way : -way);
            }, 4, 65);
        for (int i = 0; i < 8; i++) { Vector3 way = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward; box.Lathe(Brass, crown + way * 0.0234f + V(0f, 0.0295f, 0f), Vector3.up, 10, H(0f, 0f), H(0.0022f, 0.001f), H(0.003f, 0.003f), H(0.0022f, 0.005f), H(0f, 0.006f)); }
        box.Shade(metal, (p, n, c) =>
        {
            c = Color.Lerp(c * (0.75f + 0.5f * Rough(p, 160f)), C("#2a1f10"), 0.7f * S(Rough(p, 60f) * 3f - 1.1f));
            return Color.Lerp(c, C("#2d4a3a"), 0.5f * S(Rough(p + Vector3.one * 2f, 75f) * 6f - 3.9f));
        });
        return box;
    }

    // A flat strip of brass along a path that lies in the plane of y and z.
    static void Band(Sculpt s, Vector3[] path, float half, float thick)
    {
        int last = path.Length - 1;
        (float x, float up, float lean)[] line = { (-1f, 0f, -1f), (-1f, 0.7f, -0.8f), (-0.8f, 1f, -0.2f), (0.8f, 1f, 0.2f), (1f, 0.7f, 0.8f), (1f, 0f, 1f) };
        s.Sheet(Brass, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * last), k = Mathf.RoundToInt(c * (line.Length - 1));
            Vector3 out_ = Vector3.Cross(Vector3.right, path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized;
            if (Vector3.Dot(out_, path[i] - V(path[i].x, 0.07f, 0f)) < 0f) out_ = -out_;
            return (path[i] + V(half * line[k].x, 0f, 0f) + out_ * (thick * line[k].up), (V(line[k].lean, 0f, 0f) + out_ * (1f - Mathf.Abs(line[k].lean) * 0.7f)).normalized);
        }, path.Length, line.Length);
    }
}
