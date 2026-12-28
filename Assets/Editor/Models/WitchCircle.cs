using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Stonework;

// The round platform in the middle of the witch room with its stair, the circle cut into it, and the runes in the floor from the six corners to it. RitualPlatform moves the part "Platform".
// Origin on the floor in the middle, the stair at +z. What stands and lies on it is of CircleModel.
public static class WitchCircle
{
    public const string Name = "Ritual platform";
    const string CircleLight = "Circle light", RuneLight = "Rune light";
    // In metres: how wide it is from the middle, how high its top is at rest and how deep it goes on below the floor, because it goes up.
    public const float Radius = 1.75f, Top = 0.42f, Deep = 0.8f;
    // The two lines of the circle and the one around the heart, and half the width of what is cut out there.
    const float Line = 1.3f, Inner = 1.1f, Heart = 0.34f, Cut = 0.013f;
    // The kerb that sticks out, the drum below it and the slope along the edge of a stone.
    const float Kerb = 0.28f, Drum = 1.7f, Slope = 0.012f;
    // The flames of RitualSceneLight stand between these two.
    const float From = 4.7f, To = 1.9f, Corner = 30f;
    const float StairHalf = 0.65f, Tread = 0.3f, Rise = Top / 3f, Behind = 1.6f;
    const int Circle = 6;

    static readonly Paint Slab = Weathered("#2b292e", "#111014", 0.42f), Block = Weathered("#242328", "#0e0d11", 0.35f), Joint = Paint.Of("#060608", 0.1f), Worn = Weathered("#46434a", "#232127", 0.3f), Old = Paint.Of("#1d0706", 0.2f), Iron = Paint.Of("#1b191a", 0.3f, 0.5f).With(Pattern.Metal, "#26140d", 4f);

    // The solids of the stair; those of the platform go along with it, see RitualSetup.
    public static IEnumerable<RoomPlan.Piece> Pieces()
    {
        yield return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(Name, RitualRoom.Middle) },
            Solid = Enumerable.Range(1, 2).Select(i => new RoomPlan.Box("Platform stair", RitualRoom.Middle + V(0f, i * Rise / 2f, (Behind + Front(i)) / 2f), V(2f * StairHalf, i * Rise, Front(i) - Behind))).ToArray(),
        };
    }

    public static GameObject[] All() => new[] { Build() };

    // Lamp: the one over the circle, which breathes together with the lines.
    public static void Add(Room room, Transform platform, Light lamp)
    {
        Transform thing = CastleSetup.Named(room.transform.Find("Things"), Name);
        var glow = thing.gameObject.AddComponent<WitchGlow>();
        (glow.Lines, glow.Dust, glow.Lamp) = (new Renderer[] { CastleSetup.Named(platform, CircleLight).GetComponent<MeshRenderer>(), CastleSetup.Named(thing, RuneLight).GetComponent<MeshRenderer>() }, Shine("Witch dust"), lamp);
    }

    static float Front(int step) => Radius + Tread * (3 - step);

    [MenuItem("Hotel/Models/Ritual platform")]
    static void Make() => Debug.Log(Model.Report(Build(), 25000));

    public static GameObject Build()
    {
        Seed(71);
        var model = new Model(Name);
        Transform platform = model.Part("Platform", null, Vector3.zero, Stones());
        Sculpt carving = new Sculpt(), glow = new Sculpt(), runes = new Sculpt(), fuses = new Sculpt();
        Draw(carving, glow);
        for (int i = 0; i < Circle; i++) Rune(runes, fuses, i);
        model.Part("Carving", platform, Vector3.zero, carving);
        model.Part("Shaft", platform, Vector3.zero, Shaft());
        for (int i = 0; i < Circle; i++) model.Part("Iron ring", platform, On(Corner + i * 60f, Radius, (Kerb + Top) / 2f), Ring(i % 2 == 0), Quaternion.Euler(0f, Corner + i * 60f, 0f));
        model.Part("Stair", null, Vector3.zero, Stair());
        model.Part("Runes", null, Vector3.zero, runes);
        Lit(model.Part(CircleLight, platform, Vector3.zero, glow));
        Lit(model.Part(RuneLight, null, Vector3.zero, fuses));
        return model.Save();
    }

    static void Lit(Transform part)
    {
        var look = part.GetComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode, look.receiveShadows) = (Shine("Witch lines"), ShadowCastingMode.Off, false);
    }

    static Material Shine(string name)
    {
        string path = $"{Model.Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("All In/" + name)), path);
        return material;
    }

    static Vector3 On(float angle, float far, float high = 0f) => Quaternion.Euler(0f, angle, 0f) * V(0f, high, far);

    // ---- Stone

    static Sculpt Stones()
    {
        var s = new Sculpt();
        // What is seen between the stones. The lines of the circle are cut as deep as this lies.
        s.Lathe(Joint, Vector3.zero, Vector3.up, 48, H(Radius - 0.02f, Top - 0.008f), H(0f, Top - 0.008f));
        Around(16, 11.25f, (a, b, paint) =>
        {
            Slice(s, paint, Line + Cut, Radius, a, b);
            Face(s, paint.Times(0.9f), Radius, a, b, Kerb, Top - 0.002f);
        }, Slab);
        Around(12, 0f, (a, b, paint) => Slice(s, paint, Inner + Cut * 0.7f, Line - Cut, a, b), Slab.Times(0.85f));
        Around(12, 15f, (a, b, paint) => Slice(s, paint, Heart + Cut * 0.7f, Inner - Cut * 0.7f, a, b), Slab);
        // Worn hollow by whoever lay there.
        s.Lathe(Slab.Times(0.8f), Vector3.zero, Vector3.up, 32, H(Heart - Cut * 0.7f, Top - Slope), H(Heart - 0.03f, Top), H(Heart * 0.6f, Top - 0.002f), H(0f, Top - 0.004f));
        s.Shade(0, (p, n, color) => Aged(p, color));
        return s;
    }

    // What the platform stands on, and what comes up out of the floor with it.
    static Sculpt Shaft()
    {
        var s = new Sculpt();
        s.Lathe(Joint, Vector3.zero, Vector3.up, 48, H(Drum - Slope, -Deep), H(Drum - Slope, Kerb + 0.003f));
        s.Lathe(Slab.Times(0.5f), Vector3.zero, Vector3.up, 48, H(Drum - 0.02f, Kerb + 0.003f), H(Radius, Kerb + 0.003f));
        const int courses = 4;
        for (int c = 0; c < courses; c++)
        {
            float low = Mathf.Lerp(-Deep, Kerb, c / (float)courses), high = Mathf.Lerp(-Deep, Kerb, (c + 1f) / courses);
            Around(18, c % 2 * 10f, (a, b, paint) => Face(s, paint, Drum, a, b, low, high), Block);
        }
        // Black where it always was below the floor.
        s.Shade(0, (p, n, color) => Aged(p, color) * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(p.y / 0.2f)));
        return s;
    }

    static Color Aged(Vector3 at, Color color) => color * Mathf.Lerp(0.6f, 1.1f, Field(at, 0.45f, 411));

    // A ring of stones, from one angle to the next.
    static void Around(int count, float shift, Action<float, float, Paint> stone, Paint paint)
    {
        float even = 360f / count;
        for (int i = 0; i < count; i++) stone(shift + i * even, shift + (i + 1) * even, paint.Times(R(0.78f, 1.12f)));
    }

    // One stone of the top between two rings, in degrees around the middle, with a slope along all its edges.
    static void Slice(Sculpt s, Paint paint, float near, float far, float from, float to) => Bevelled(s, paint, near, far, from, to, far, (across, angle, less) => On(angle, across, Top - less), Vector3.forward, Vector3.up);

    // One stone of the side, seen from without.
    static void Face(Sculpt s, Paint paint, float radius, float from, float to, float low, float high) => Bevelled(s, paint, low, high, from, to, radius, (across, angle, less) => On(angle, radius - less, across), Vector3.up, Vector3.forward);

    // Across goes from near to far, and both ways are those of a stone at 0 degrees.
    static void Bevelled(Sculpt s, Paint paint, float near, float far, float from, float to, float radius, Func<float, float, float, Vector3> at, Vector3 across, Vector3 outward)
    {
        float slope = Slope / radius * Mathf.Rad2Deg;
        int pieces = Mathf.Max(1, Mathf.CeilToInt((to - from) / 6f));
        float[] rows = { near, near + Slope, far - Slope, far }, columns = Enumerable.Range(0, pieces + 1).Select(i => Mathf.Lerp(from + slope, to - slope, i / (float)pieces)).Prepend(from).Append(to).ToArray();
        int last = columns.Length - 1;
        s.Sheet(paint, (r, c) =>
        {
            int row = Mathf.RoundToInt(r * 3f), column = Mathf.RoundToInt(c * last);
            int up = row == 0 ? -1 : row == 3 ? 1 : 0, side = column == 0 ? -1 : column == last ? 1 : 0;
            Vector3 normal = Quaternion.Euler(0f, columns[column], 0f) * (outward + across * up + Vector3.right * side).normalized;
            return (at(rows[row], columns[column], up == 0 && side == 0 ? 0f : Slope), normal);
        }, 4, columns.Length);
    }

    // The third step is the platform itself. They go on into it, so no slit opens when it moves.
    static Sculpt Stair()
    {
        var s = new Sculpt();
        for (int step = 1; step <= 2; step++)
        {
            float seam = step == 1 ? 0.12f : -0.17f, front = Front(step);
            foreach (float side in Sides)
            {
                float from = side < 0f ? -StairHalf : seam + 0.003f, to = side < 0f ? seam - 0.003f : StairHalf;
                s.Box(Slab.Times(R(0.8f, 1.05f)), V((from + to) / 2f, step * Rise / 2f - 0.02f, (Behind + front) / 2f), V((to - from) / 2f, step * Rise / 2f + 0.02f, (front - Behind) / 2f), 0.014f);
            }
        }
        s.Shade(0, (p, n, color) => Aged(p, color) * (Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(p.y / 0.1f)) * (n.y > 0.7f ? 1f + 0.35f * Mathf.Exp(-Mathf.Pow(p.x / 0.3f, 2f)) : 1f)));
        return s;
    }

    // Iron in the kerb at the end of a rune, with a ring that hangs and sometimes what is left of a chain. Origin on the stone, z away from it.
    static Sculpt Ring(bool hasChain)
    {
        var s = new Sculpt();
        s.Box(Iron, Vector3.zero, V(0.05f, 0.045f, 0.008f), 0.004f, null, 1);
        foreach (float side in Sides) Ironwork.Rivet(s, Iron, V(side * 0.036f, 0f, 0.007f), Vector3.forward, 0.008f);
        Ironwork.Hoop(s, Iron, V(0f, 0f, 0.022f), Vector3.right, 0.022f, 0.007f, 14, 6);
        Vector3 ring = V(0f, -0.062f, 0.036f), low = ring + Vector3.down * 0.055f;
        Ironwork.Hoop(s, Iron, ring, V(R(-0.25f, 0.25f), 0f, 1f).normalized, 0.055f, 0.0075f, 20, 6);
        if (hasChain) Ironwork.Chain(s, Iron, low, low + Vector3.down * R(0.09f, 0.15f), 0.02f, 0.004f);
        return s;
    }

    // ---- What is cut into it

    // A strip along a path that lies flat, with a paint for every line of corners across it.
    static void Strip(Sculpt s, IReadOnlyList<Vector3> path, float high, float[] across, Func<Vector3, int, Paint> paint)
    {
        int first = s.Count, last = path.Count - 1, wide = across.Length;
        for (int i = 0; i <= last; i++)
        {
            Vector3 aside = Vector3.Cross(Vector3.up, path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized;
            for (int k = 0; k < wide; k++) s.Add(path[i] + aside * across[k] + Vector3.up * high, Vector3.up, paint(path[i], k));
        }
        for (int i = 0; i < last; i++)
            for (int k = 0; k < wide - 1; k++)
            {
                int a = first + i * wide + k;
                s.Triangle(a, a + 1, a + wide + 1);
                s.Triangle(a, a + wide + 1, a + wide);
            }
    }

    // The three numbers of WitchLines.shader. Black, so that the bounced light of the room does not count it.
    static Paint Light(float near, Vector3 at, int which)
    {
        float far = H(at.x, at.z).magnitude;
        return Paint.Of("#000000", near, which == Circle ? Mathf.Clamp01(1f - far / Radius) : Mathf.InverseLerp(From, To, far)).With(Pattern.Plain, "#000000", which);
    }

    static void Shining(Sculpt glow, IReadOnlyList<Vector3> path, float half, int which)
    {
        float wide = Mathf.Max(0.02f, half * 3.5f);
        Strip(glow, path, 0.0045f, new[] { -wide, 0f, wide }, (at, k) => Light(k == 1 ? 1f : 0f, at, which));
    }

    // A line with worn edges, dark inside.
    static void Carve(Sculpt s, Sculpt glow, Paint inside, float half, int which, params Vector3[] path)
    {
        Strip(s, path, 0.0015f, new[] { -half * 1.6f, half * 1.6f }, (_, _) => Worn);
        Strip(s, path, 0.0028f, new[] { -half, half }, (_, _) => inside);
        Shining(glow, path, half, which);
    }

    // One of the signs of the shop, upright for whoever stands in the middle.
    static void Sign(Sculpt s, Sculpt glow, Paint inside, float half, int which, Vector3 middle, float angle, float size, int sign)
    {
        Quaternion way = Quaternion.Euler(0f, angle, 0f);
        foreach (Vector2[] line in ShopTools.Signs[sign % ShopTools.Signs.Length])
            for (int k = 1; k < line.Length; k++) Carve(s, glow, inside, half, which, middle + way * V(line[k - 1].x, 0f, line[k - 1].y) * size, middle + way * V(line[k].x, 0f, line[k].y) * size);
    }

    // Two lines with signs between them, a flower of six leaves that all come from one side of the ring to the other through the heart, and a sign between every two leaves.
    static void Draw(Sculpt s, Sculpt glow)
    {
        foreach ((float far, float half) in new[] { (Line, Cut), (Inner, Cut * 0.7f), (Heart, Cut * 0.7f) }) Shining(glow, Ironwork.Curve(72, t => On(t * 360f, far, Top)), half, Circle);
        for (int i = 0; i < 24; i++) Sign(s, glow, Joint, 0.004f, Circle, On(i * 15f + 7.5f, 1.2f, Top), i * 15f + 7.5f, 0.1f, i * 5 + i / 8);
        // Where a leaf leaves the ring around the heart, in degrees along its own circle.
        float begins = 2f * Mathf.Asin((Heart + 0.03f) / (2f * Inner)) * Mathf.Rad2Deg;
        for (int i = 0; i < 6; i++)
        {
            float angle = Corner + i * 60f;
            Vector3 middle = On(angle, Inner, Top);
            foreach (float side in Sides) Carve(s, glow, Joint, 0.007f, Circle, Ironwork.Curve(12, t => middle + On(angle + 180f + side * Mathf.Lerp(begins, 59f, t), Inner)));
            // On to the rune in the floor.
            Carve(s, glow, Joint, 0.007f, Circle, On(angle, Inner + 0.02f, Top), On(angle, Line - 0.025f, Top));
            Carve(s, glow, Joint, 0.007f, Circle, On(angle, Line + 0.025f, Top), On(angle, Radius - 0.02f, Top));
            Sign(s, glow, Joint, 0.006f, Circle, On(i * 60f, 0.88f, Top), i * 60f, 0.19f, i * 3 + 1);
        }
    }

    // From a corner of the room to the platform: a line that is broken by seven signs, where the flames stand.
    static void Rune(Sculpt s, Sculpt glow, int corner)
    {
        const int signs = 7;
        const float half = 0.011f, free = 0.16f, start = 5.45f, end = Radius + 0.05f;
        float angle = Corner + corner * 60f, from = start;
        // Most of what ran through it has dried.
        Paint Inside(float far) => Field(On(angle, far), 0.5f, 413) > 0.45f ? Old : Joint;
        Carve(s, glow, Joint, half, corner, Ironwork.Curve(20, t => On(angle, start + 0.12f) + On(t * 360f, 0.12f)));
        for (int i = 0; i < signs; i++)
        {
            float far = Mathf.Lerp(From, To + 0.12f, i / (signs - 1f));
            Carve(s, glow, Inside(far), half, corner, On(angle, from), On(angle, far + free));
            Sign(s, glow, Inside(far), half * 0.8f, corner, On(angle, far), angle, 0.25f, corner * 3 + i);
            from = far - free;
        }
        if (from > end) Carve(s, glow, Joint, half, corner, On(angle, from), On(angle, end));
    }
}
