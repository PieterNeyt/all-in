using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// What stayed behind of earlier guests. Blood is a film with its own material (Blood.shader), so the setting "Gore" can turn all of it into wine;
// everything solid is clay. On a floor the film looks up, on a wall along +z, under a ceiling down.
public static class Gore
{
    const string MaterialPath = Model.Folder + "/Blood.mat";
    // A cell further outside than this has nothing in it, also not after the shader made the edge ragged.
    const float Outside = -0.014f;

    static readonly Paint Bone = Paint.Of("#c4b48c", 0.32f).With(Pattern.Metal, "#86734c", 3f), OldBone = Paint.Of("#a08c64", 0.28f).With(Pattern.Metal, "#5f4d30", 3f), Hollow = Paint.Of("#0d0908", 0.1f), Tooth = Paint.Of("#d8cda6", 0.6f), YellowTooth = Paint.Of("#b99a56", 0.55f),
        Hide = Paint.Of("#6b5138", 0.3f).With(Pattern.Leather, "#37271a", 3f), Wood = Paint.Of("#432d20", 0.3f).With(Pattern.Wood, "#2c1d14", 1f), Lying = Paint.Of("#432d20", 0.3f).With(Pattern.Wood, "#2c1d14", -1f),
        Iron = Paint.Of("#2b2a2e", 0.45f, 0.7f).With(Pattern.Metal, "#3d2a20", 3f), Gold = Paint.Of("#8c723b", 0.5f, 0.75f).With(Pattern.Metal, "#5c4a28", 3f), Silver = Paint.Of("#b4b1a8", 0.72f, 0.9f).With(Pattern.Metal, "#5c574c", 2f),
        Sacking = Paint.Of("#84704c", 0.08f).With(Pattern.Cloth, "#4d3f29", 1.1f), Rope = Paint.Of("#9a8358", 0.1f).With(Pattern.Cloth, "#5d4c2f", 4f), Paper = Paint.Of("#e4dcc4", 0.1f), Card = Paint.Of("#cfc09a", 0.12f), Ink = Paint.Of("#17110f", 0.4f),
        Black = Paint.Of("#0c0a0a", 0.85f), Velvet = Paint.Of("#3c1220", 0.1f).With(Pattern.Cloth, "#210811", 3f), Straw = Paint.Of("#b8995a", 0.12f).With(Pattern.Cloth, "#7f6636", 1.5f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, y, z);

    public static GameObject[] All() => new[]
    {
        Pool(), PoolSmall(), PoolDoor(), Smear(), HandPrint(), HandsSliding(), TrailStraight(), TrailCorner(), TrailUp(), Ceiling(), WallWeeping(), BareFeet(), Soles(), TapStream(),
        Sack(), Skull(), Femur(), BonePile(), BirdCage(), ToothCollection(), Roast(), GuestOnBeach(), GuestOnSkis(), GuestInWater(), BroChair(), BroFound(), TouristFound(),
    };

    public static Material Blood()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null) return material;
        Shader shader = Shader.Find("All In/Blood");
        if (shader == null) throw new InvalidOperationException("The blood shader is missing.");
        material = new Material(shader) { enableInstancing = true };
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }

    // ---- Blood

    // A sheet that knows at every point how far the edge is and when the blood gets there. Reach: metres from the first drop to the last.
    static void Film(Sculpt s, Rect area, Vector2 cell, float reach, Func<Vector2, (float inside, float late)> shape, Func<Vector2, (Vector3 point, Vector3 normal)> on, float stream = 0f)
    {
        int columns = Mathf.CeilToInt(area.width / cell.x) + 1, rows = Mathf.CeilToInt(area.height / cell.y) + 1;
        var known = new (float inside, float late)[columns, rows];
        var index = new int[columns, rows];
        Vector2 Place(int c, int r) => area.min + H(area.width * c / (columns - 1f), area.height * r / (rows - 1f));
        for (int c = 0; c < columns; c++)
            for (int r = 0; r < rows; r++) (known[c, r], index[c, r]) = (shape(Place(c, r)), -1);
        int Corner(int c, int r)
        {
            if (index[c, r] >= 0) return index[c, r];
            (Vector3 point, Vector3 normal) = on(Place(c, r));
            return index[c, r] = s.Add(point, normal, Paint.Of("#000000", known[c, r].inside, Mathf.Clamp01(known[c, r].late), stream).With(Pattern.Plain, "#000000", reach));
        }
        for (int c = 0; c < columns - 1; c++)
            for (int r = 0; r < rows - 1; r++)
            {
                if (Mathf.Max(Mathf.Max(known[c, r].inside, known[c + 1, r].inside), Mathf.Max(known[c, r + 1].inside, known[c + 1, r + 1].inside)) < Outside) continue;
                int a = Corner(c, r), b = Corner(c + 1, r), d = Corner(c, r + 1), e = Corner(c + 1, r + 1);
                s.Triangle(a, b, e);
                s.Triangle(a, e, d);
            }
    }

    static (Vector3, Vector3) OnFloor(Vector2 p) => (V(p.x, 0f, p.y), Vector3.up);
    static (Vector3, Vector3) OnWall(Vector2 p) => (V(p.x, p.y, 0f), Vector3.forward);
    static (Vector3, Vector3) OnCeiling(Vector2 p) => (V(p.x, 0f, p.y), Vector3.down);

    static Transform AddFilm(Model model, string name, Transform parent, Vector3 place, Sculpt film, Quaternion? turn = null)
    {
        Transform part = model.Part(name, parent, place, film, turn);
        var renderer = part.GetComponent<MeshRenderer>();
        (renderer.sharedMaterial, renderer.shadowCastingMode) = (Blood(), ShadowCastingMode.Off);
        // Fewer points further away would move the edge.
        renderer.forceMeshLod = 0;
        return part;
    }

    static GameObject Stain(string name, Rect area, Vector2 cell, float reach, Func<Vector2, (float, float)> shape, Func<Vector2, (Vector3, Vector3)> on)
    {
        var model = new Model(name);
        var s = new Sculpt();
        Film(s, area, cell, reach, shape, on);
        AddFilm(model, "Film", null, Vector3.zero, s);
        return model.Save();
    }

    static float Ball(Vector2 p, Vector2 middle, float radius) => radius - (p - middle).magnitude;

    static float Limb(Vector2 p, Vector2 a, Vector2 b, float ra, float rb)
    {
        Vector2 along = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, along) / Mathf.Max(along.sqrMagnitude, 1e-9f));
        return Mathf.Lerp(ra, rb, t) - (p - a - along * t).magnitude;
    }

    static float Join(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (a - b) / k);
        return Mathf.Lerp(b, a, h) + k * h * (1f - h);
    }

    static float Lobes(float angle, float seed) => 1f + 0.17f * Mathf.Sin(angle * 2f + seed) + 0.1f * Mathf.Sin(angle * 3f + seed * 2.1f) + 0.05f * Mathf.Sin(angle * 5f + seed * 3.7f);

    static (float, float) Spill(Vector2 p, float radius, float seed, int drops)
    {
        float edge = radius * Lobes(Mathf.Atan2(p.y, p.x), seed), inside = edge - p.magnitude, late = p.magnitude / edge * 0.96f;
        for (int i = 0; i < drops; i++)
        {
            float angle = i * 2.4f + seed, size = radius * (0.02f + 0.05f * Mathf.Abs(Mathf.Sin(i * 1.7f + seed)));
            inside = Mathf.Max(inside, Ball(p, H(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * (Lobes(angle, seed) + 0.14f + 0.07f * (i * 3 % 4)), size));
        }
        return (inside, late);
    }

    // 1.2 m across.
    public static GameObject Pool() => Stain("Blood pool", Rect.MinMaxRect(-0.92f, -0.92f, 0.92f, 0.92f), H(0.02f, 0.02f), 0.6f, p => Spill(p, 0.55f, 1.3f, 11), OnFloor);

    public static GameObject PoolSmall() => Stain("Blood pool small", Rect.MinMaxRect(-0.35f, -0.35f, 0.35f, 0.35f), H(0.01f, 0.01f), 0.22f, p => Spill(p, 0.2f, 4.1f, 8), OnFloor);

    // Origin in the middle of the sill; comes towards +z. The first centimetres lie below the door.
    public static GameObject PoolDoor() => Stain("Blood pool door", Rect.MinMaxRect(-0.95f, -0.08f, 0.95f, 1.25f), H(0.02f, 0.02f), 1f, p =>
    {
        float edge = 0.74f * Lobes(Mathf.Atan2(p.y * 0.85f, p.x), 5.2f), far = H(p.x, p.y * 0.85f).magnitude;
        return (edge - far, far / edge * 0.96f);
    }, OnFloor);

    // A comb across the way, the same at both ends of a piece.
    static float Streaks(float v) => 0.5f + 0.32f * Mathf.Sin(v * 118f + 2f * Mathf.Sin(v * 37f)) + 0.18f * Mathf.Sin(v * 263f);

    // A sleeve that wiped once, from left to right. For floors, tables and walls.
    public static GameObject Smear() => Stain("Blood smear", Rect.MinMaxRect(-0.52f, -0.24f, 0.56f, 0.24f), H(0.02f, 0.006f), 1f, p =>
    {
        float u = (p.x + 0.45f) / 0.95f, v = p.y - 0.07f * Mathf.Sin(Mathf.Clamp01(u) * 2.4f);
        float body = 0.115f * Mathf.Sqrt(Mathf.Clamp01(1.05f - u)) - Mathf.Abs(v), start = Ball(p, H(-0.4f, 0f), 0.1f);
        return (Join(Mathf.Min(body, u * 0.95f + 0.03f) - 0.085f * Mathf.Max(0f, u) * Streaks(v), start, 0.03f), u);
    }, OnWall);

    // The right hand of an adult against the wall; for a left one, scale x is -1.
    static float Hand(Vector2 p)
    {
        float palm = Join(Join(Limb(p, H(-0.022f, -0.045f), H(-0.032f, 0.006f), 0.022f, 0.016f), Limb(p, H(0.02f, -0.046f), H(0.029f, 0.01f), 0.02f, 0.016f), 0.008f), Limb(p, H(-0.027f, 0.036f), H(0.031f, 0.032f), 0.0135f, 0.0125f), 0.006f);
        float print = Mathf.Max(palm, Mathf.Max(Limb(p, H(-0.056f, 0.004f), H(-0.066f, 0.022f), 0.0105f, 0.0095f), Limb(p, H(-0.074f, 0.038f), H(-0.081f, 0.052f), 0.0098f, 0.0085f)));
        (float x, float length, float lean)[] fingers = { (-0.03f, 0.074f, -11f), (-0.0095f, 0.083f, -3f), (0.0115f, 0.077f, 5f), (0.031f, 0.06f, 15f) };
        foreach ((float x, float length, float lean) in fingers)
        {
            Vector2 root = H(x, 0.058f), way = H(Mathf.Sin(lean * Mathf.Deg2Rad), Mathf.Cos(lean * Mathf.Deg2Rad)) * length;
            // Three pads; the joints between them do not touch the wall.
            foreach ((float from, float to) in new[] { (0.02f, 0.24f), (0.45f, 0.62f), (0.84f, 1f) }) print = Mathf.Max(print, Limb(p, root + way * from, root + way * to, 0.0088f, 0.0082f));
        }
        return print;
    }

    public static GameObject HandPrint() => Stain("Blood hand print", Rect.MinMaxRect(-0.11f, -0.09f, 0.1f, 0.17f), H(0.0045f, 0.0045f), 0.2f, p => (Hand(p), 0f), OnWall);

    // Two hands that did not want to go down.
    public static GameObject HandsSliding() => Stain("Blood hands sliding", Rect.MinMaxRect(-0.36f, -0.98f, 0.36f, 0.2f), H(0.0055f, 0.0075f), 1.1f, p =>
    {
        float inside = -1f;
        foreach (float side in Sides)
        {
            float drop = side < 0f ? 0f : -0.07f, length = side < 0f ? 0.72f : 0.55f;
            Vector2 q = H((p.x - side * 0.2f) * side, p.y - drop);
            inside = Mathf.Max(inside, Hand(H(q.x, q.y)));
            float[] lanes = { -0.079f, -0.041f, -0.0135f, 0.0155f, 0.044f };
            for (int i = 0; i < lanes.Length; i++)
            {
                float own = length * (0.72f + 0.28f * Mathf.Sin(i * 2.3f + side)), top = i == 0 ? 0.04f : 0.1f, u = Mathf.InverseLerp(top, top - own, q.y);
                if (q.y > top) continue;
                float bend = 0.012f * Mathf.Sin(q.y * 9f + side) * u;
                inside = Mathf.Max(inside, Mathf.Min(Mathf.Lerp(0.0082f, 0.0015f, u) - Mathf.Abs(q.x - lanes[i] - bend) - 0.003f * Streaks(q.y * 0.6f + i), (top - own - q.y) * -1f));
            }
        }
        return (inside, (0.18f - p.y) / 1.1f);
    }, OnWall);

    // Somebody was pulled along by the arms: a wide back, and two heels that go their own way. Along from 0 to 1; both ends fit on every other piece.
    static float Dragged(float along, float v)
    {
        float turn = along * 2f * Mathf.PI, body = 0.16f + 0.014f * Mathf.Sin(turn) - Mathf.Abs(v - 0.02f * Mathf.Sin(turn)) - 0.075f * Streaks(v) * (0.75f + 0.35f * Mathf.Sin(turn * 2f + v * 20f));
        float left = 0.019f - Mathf.Abs(v + 0.215f + 0.02f * Mathf.Sin(turn * 2f)), right = 0.016f - Mathf.Abs(v - 0.2f + 0.026f * Mathf.Sin(turn)) - 0.02f * Mathf.Max(0f, Mathf.Sin(turn * 3f));
        return Mathf.Max(body, Mathf.Max(left, right));
    }

    static readonly Rect Track = Rect.MinMaxRect(-0.27f, 0f, 0.27f, 1f);

    // From the origin 2 m along +z.
    public static GameObject TrailStraight() => Stain("Blood trail straight", Track, H(0.0065f, 0.0125f), 2f, p => (Dragged(p.y, p.x), p.y), p => (V(p.x, 0f, p.y * 2f), Vector3.up));

    // From the origin along +z, and a metre further along +x; ends at (1, 0, 1). Scale x -1 goes left.
    public static GameObject TrailCorner() => Stain("Blood trail corner", Track, H(0.0065f, 0.016f), 1.57f, p => (Dragged(p.y, p.x), p.y), p =>
    {
        float angle = p.y * Mathf.PI / 2f, far = 1f - p.x;
        return (V(1f - Mathf.Cos(angle) * far, 0f, Mathf.Sin(angle) * far), Vector3.up);
    });

    // Origin at the foot of the wall: comes over the floor from +z, goes up the wall and thins out at 2.1 m. There is nothing up there.
    public static GameObject TrailUp()
    {
        const float floor = 1f, high = 2.1f, bend = 0.03f, all = floor + high;
        return Stain("Blood trail up", Rect.MinMaxRect(-0.27f, 0f, 0.27f, 1f), H(0.0065f, 0.006f), all, p =>
        {
            float up = Mathf.Clamp01((p.y * all - floor) / high);
            return (Dragged(p.y * all / 2f, p.x) - 0.1f * up * up * (0.45f + Streaks(p.x)) - 0.4f * Mathf.Max(0f, up - 0.86f), p.y);
        }, p =>
        {
            float at = p.y * all - floor, x = -p.x;
            if (at < -bend) return (V(x, 0f, -at), Vector3.up);
            if (at > bend) return (V(x, at, 0f), Vector3.forward);
            float angle = (at + bend) / (2f * bend) * Mathf.PI / 2f;
            return (V(x, bend * (1f - Mathf.Cos(angle)), bend * (1f - Mathf.Sin(angle))), V(0f, Mathf.Cos(angle), Mathf.Sin(angle)));
        });
    }

    // Origin on the ceiling. "Drop" is a loose drop at its place, that Bleeding lets fall.
    public static GameObject Ceiling()
    {
        var model = new Model("Blood ceiling");
        var film = new Sculpt();
        Film(film, Rect.MinMaxRect(-0.62f, -0.62f, 0.62f, 0.62f), H(0.018f, 0.018f), 0.42f, p => Spill(p, 0.36f, 2.7f, 7), OnCeiling);
        Transform stain = AddFilm(model, "Film", null, Vector3.zero, film);
        var hanging = new Sculpt();
        for (int i = 0; i < 9; i++)
        {
            float angle = i * 2.4f, far = 0.045f + 0.022f * i, long1 = 0.02f + 0.014f * (i * 5 % 4);
            Drop(hanging, V(Mathf.Cos(angle) * far, 0f, Mathf.Sin(angle) * far), long1, 0.0055f + 0.0012f * (i * 7 % 4), 0.3f + far);
        }
        AddFilm(model, "Hanging", stain, Vector3.zero, hanging);
        var drop = new Sculpt();
        Drop(drop, Vector3.up * 0.02f, 0.026f, 0.0085f, 0f);
        AddFilm(model, "Drop", null, V(0.04f, -0.03f, 0.02f), drop);
        return model.Save();
    }

    // Hangs from its top; round below, a thread above.
    static void Drop(Sculpt s, Vector3 top, float length, float radius, float late)
    {
        Paint red = Paint.Of("#000000", 0.03f, late, 0f).With(Pattern.Plain, "#000000", 0.42f);
        s.Lathe(red, top + Vector3.down * length, Vector3.up, 12, H(0f, -radius), H(radius * 0.7f, -radius * 0.72f), H(radius, 0f), H(radius * 0.72f, radius * 0.9f), H(radius * 0.3f, Mathf.Min(radius * 2.2f, length * 0.8f)), H(radius * 0.18f, length));
    }

    // Origin at the top, in the middle of the crack it comes from; runs down 2 m.
    public static GameObject WallWeeping()
    {
        const float high = 2f, wide = 0.6f;
        var chance = new System.Random(12);
        float Any(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        (float x, float size, float length, float start, float sway)[] runs = Enumerable.Range(0, 17).Select(i => (Mathf.Lerp(-wide, wide, (i + 0.5f) / 17f) + Any(-0.02f, 0.02f), Any(0.006f, 0.013f), 0f, Any(0.02f, 0.45f), Any(0f, 6f))).ToArray();
        for (int i = 0; i < runs.Length; i++) runs[i].length = high * (1f - runs[i].start) * Any(0.55f, 0.97f);
        return Stain("Blood wall weeping", Rect.MinMaxRect(-0.68f, -high, 0.68f, 0.05f), H(0.006f, 0.02f), high, p =>
        {
            float down = -p.y, crack = 0.017f + 0.007f * Mathf.Sin(p.x * 31f) - Mathf.Abs(p.y + 0.012f * Mathf.Sin(p.x * 9f)) - 0.02f * Mathf.Max(0f, Mathf.Abs(p.x) - 0.55f) * 20f, late = 0f;
            float inside = crack;
            foreach ((float x, float size, float length, float start, float sway) in runs)
            {
                float middle = x + 0.008f * Mathf.Sin(down * 5f + sway) + 0.003f * Mathf.Sin(down * 17f + sway * 2f), aside = p.x - middle;
                // A bead at the end, and a wide foot where it leaves the crack.
                float half = size * (0.72f + 0.5f * Mathf.Exp(-Mathf.Pow((down - length) / 0.03f, 2f)) + 1.3f * Mathf.Exp(-Mathf.Max(0f, down) / 0.035f));
                float own = Mathf.Min(half - Mathf.Abs(aside), length + size - down);
                if (own <= inside || down < 0f) continue;
                // The middle runs ahead of its edges, so the front is round.
                (inside, late) = (own, start + (down + aside * aside / size * 1.2f) / high);
            }
            return (inside, late);
        }, OnWall);
    }

    // The right one, seen from above, toes along +y.
    static float BareFoot(Vector2 p)
    {
        float sole = Join(Join(Ball(p, H(0.004f, -0.088f), 0.027f), Limb(p, H(0.014f, -0.07f), H(0.024f, 0.02f), 0.013f, 0.016f), 0.02f), Limb(p, H(-0.021f, 0.054f), H(0.024f, 0.042f), 0.0245f, 0.021f), 0.02f);
        foreach ((float x, float y, float size) in new[] { (-0.027f, 0.104f, 0.0135f), (-0.0045f, 0.111f, 0.0098f), (0.0115f, 0.106f, 0.0088f), (0.0245f, 0.097f, 0.008f), (0.036f, 0.084f, 0.0074f) }) sole = Mathf.Max(sole, Ball(p, H(x, y), size));
        return sole;
    }

    // Seven steps along +z, fainter every time. The last two stand side by side. After that there is nothing.
    public static GameObject BareFeet()
    {
        (float z, float side)[] steps = { (0f, 1f), (0.56f, -1f), (1.13f, 1f), (1.67f, -1f), (2.16f, 1f), (2.52f, -1f), (2.53f, 1f) };
        var model = new Model("Blood bare feet");
        for (int i = 0; i < steps.Length; i++)
        {
            var s = new Sculpt();
            float faint = 0.0045f * i / (steps.Length - 1f);
            Film(s, Rect.MinMaxRect(-0.065f, -0.125f, 0.065f, 0.13f), H(0.005f, 0.005f), 4f, p => (BareFoot(p) - faint, i / (float)steps.Length), OnFloor);
            Transform print = AddFilm(model, "Step " + (i + 1), null, V(steps[i].side * 0.085f, 0f, steps[i].z), s, Turn(0f, steps[i].side * 7f, 0f));
            print.localScale = V(steps[i].side, 1f, 1f);
        }
        return model.Save();
    }

    // What a player leaves: BloodSteps draws the mesh of this many times, so it has few points.
    public static GameObject Soles() => Stain("Blood sole", Rect.MinMaxRect(-0.06f, -0.15f, 0.06f, 0.16f), H(0.0075f, 0.0055f), 0.3f, p =>
    {
        float outline = Mathf.Max(Limb(p, H(0.004f, -0.105f), H(0.004f, -0.07f), 0.036f, 0.034f), Limb(p, H(0.004f, 0.015f), H(-0.002f, 0.1f), 0.038f, 0.046f));
        return (Mathf.Min(outline, 0.0085f - Mathf.Abs(Mathf.Repeat(p.y, 0.024f) - 0.012f)), 0f);
    }, OnFloor);

    // From the mouth of a tap, 0.5 m down, and the splash in the basin. "Grown" turns it on, "Bloody" turns it red.
    public static GameObject TapStream()
    {
        const float length = 0.5f;
        var model = new Model("Blood tap");
        var stream = new Sculpt();
        Film(stream, Rect.MinMaxRect(0f, 0f, 1f, 1f), H(1f / 14f, 0.05f), length, p => (0.03f, p.y), p =>
        {
            float angle = p.x * 2f * Mathf.PI, thick = Mathf.Lerp(0.0105f, 0.0065f, Mathf.Sqrt(p.y)) * (1f + 0.14f * Mathf.Sin(angle * 2f + p.y * 11f));
            Vector3 out1 = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            return (out1 * thick + Vector3.down * (p.y * length), out1);
        }, 0.9f);
        AddFilm(model, "Stream", null, Vector3.zero, stream);
        var basin = new Sculpt();
        Film(basin, Rect.MinMaxRect(-0.2f, -0.2f, 0.2f, 0.2f), H(0.01f, 0.01f), 0.14f, p => Spill(p, 0.13f, 0.6f, 6), OnFloor);
        AddFilm(model, "Basin", null, Vector3.down * length, basin);
        return model.Save();
    }

    // ---- Bones and other souvenirs

    // Origin where the neck begins, 0.21 m high, looks along +z. The jaw is its own part, on its hinge.
    static void SkullOf(Sculpt s, Paint paint, Vector3 at, Quaternion turn, bool hasSkin = false)
    {
        var head = new Volume().Ball(V(0f, 0.135f, -0.018f), V(0.077f, 0.076f, 0.093f)).Ball(V(0f, 0.105f, 0.038f), V(0.057f, 0.056f, 0.046f), 0.03f).Block(V(0f, 0.06f, 0.056f), V(0.029f, 0.02f, 0.02f), 0.014f, 0.022f);
        foreach (float side in Sides)
        {
            head.Limb(V(side * 0.05f, 0.083f, 0.052f), V(side * 0.073f, 0.095f, 0.0f), 0.0125f, 0.0085f, 0.014f);
            head.Limb(V(side * 0.018f, 0.142f, 0.072f), V(side * 0.056f, 0.138f, 0.054f), 0.0125f, 0.011f, 0.016f);
            if (hasSkin) head.CarveBall(V(side * 0.03f, 0.113f, 0.088f), V(0.019f, 0.014f, 0.016f), 0.014f);
            else head.CarveBall(V(side * 0.031f, 0.112f, 0.083f), V(0.0205f, 0.02f, 0.036f), 0.007f, Turn(0f, 0f, side * 14f)).CarveBall(V(side * 0.0065f, 0.081f, 0.086f), V(0.0062f, 0.0125f, 0.022f), 0.004f, Turn(0f, 0f, side * 14f));
        }
        if (hasSkin) head.Limb(V(0f, 0.115f, 0.082f), V(0f, 0.088f, 0.097f), 0.007f, 0.0105f, 0.01f);
        head.CarveBall(V(0f, 0.02f, 0.0f), V(0.05f, 0.03f, 0.05f), 0.02f);
        head.Skin(s, paint, 0.0095f, at, turn);
        for (int i = 0; i < 8; i++) if (i != 5) ToothAt(s, i % 3 == 0 ? YellowTooth : Tooth, at, turn, (i - 3.5f) / 3.5f, 0.0405f, -1f);
    }

    // Along the bow of the mouth, from -1 to 1.
    static void ToothAt(Sculpt s, Paint paint, Vector3 at, Quaternion turn, float along, float y, float way)
    {
        float angle = along * 62f;
        Vector3 place = V(Mathf.Sin(angle * Mathf.Deg2Rad) * 0.029f, y, 0.042f + Mathf.Cos(angle * Mathf.Deg2Rad) * 0.032f);
        s.Box(paint, at + turn * place, V(0.0042f, 0.0085f, 0.0035f), 0.0028f, turn * Turn(way * 5f, angle, 3f * Mathf.Sin(along * 17f)), 1);
    }

    static readonly Vector3 JawHinge = new Vector3(0f, 0.07f, 0.004f);

    // Around its hinge; turned forward it falls open.
    static void JawOf(Sculpt s, Paint paint)
    {
        var jaw = new Volume();
        foreach (float side in Sides) jaw.Limb(V(side * 0.057f, 0f, 0f), V(side * 0.05f, -0.045f, 0.004f), 0.0095f, 0.0115f).Limb(V(side * 0.05f, -0.045f, 0.004f), V(side * 0.02f, -0.056f, 0.066f), 0.0115f, 0.012f, 0.012f);
        jaw.Limb(V(-0.02f, -0.056f, 0.066f), V(0.02f, -0.056f, 0.066f), 0.0125f, 0.0125f, 0.012f).Skin(s, paint, 0.0095f);
        for (int i = 0; i < 7; i++) if (i != 1) ToothAt(s, i % 4 == 2 ? YellowTooth : Tooth, -JawHinge, Quaternion.identity, (i - 3f) / 3.5f, 0.027f, 1f);
    }

    static void AddSkull(Model model, Transform parent, Vector3 place, Quaternion turn, float open)
    {
        var s = new Sculpt();
        SkullOf(s, Bone, Vector3.zero, Quaternion.identity);
        Transform skull = model.Part("Skull", parent, place, s, turn);
        var jaw = new Sculpt();
        JawOf(jaw, Bone);
        model.Part("Jaw", skull, JawHinge, jaw, Turn(open, 0f, 0f));
    }

    public static GameObject Skull()
    {
        var model = new Model("Skull");
        AddSkull(model, null, V(0f, -0.004f, 0f), Quaternion.identity, 2f);
        return model.Save();
    }

    static void Long(Sculpt s, Paint paint, Vector3 a, Vector3 b, float thick, float cell = 0.016f)
    {
        Vector3 along = (b - a).normalized, aside = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized * thick * 0.85f;
        new Volume().Limb(a, b, thick * 0.72f, thick * 0.66f).Ball(a + aside, Vector3.one * thick * 1.15f, thick).Ball(a - aside, Vector3.one * thick * 1.05f, thick).Ball(b + aside, Vector3.one * thick * 1.2f, thick).Ball(b - aside, Vector3.one * thick * 1.2f, thick).Skin(s, paint, cell);
    }

    public static GameObject Femur()
    {
        var model = new Model("Bone");
        var s = new Sculpt();
        Long(s, Bone, V(-0.19f, 0.026f, 0f), V(0.19f, 0.024f, 0.02f), 0.021f);
        model.Part("Bone", null, Vector3.zero, s);
        return model.Save();
    }

    // Ribs bow forward from the spine to the breastbone. Top and foot of the spine; size 1 is an adult.
    static void Ribs(Sculpt s, Paint paint, Vector3 top, Vector3 foot, Vector3 forward, float size)
    {
        Vector3 up = (top - foot).normalized, right = Vector3.Cross(up, forward).normalized;
        forward = Vector3.Cross(right, up);
        float[] wide = { 0.062f, 0.09f, 0.108f, 0.12f, 0.127f, 0.128f, 0.122f, 0.11f };
        Vector3 Spine(float t) => Vector3.Lerp(top, foot, t) - forward * (0.022f * size * Mathf.Sin(t * Mathf.PI));
        for (int i = 0; i < 11; i++) s.Box(paint, Spine(i / 10f), V(0.019f, 0.0115f, 0.017f) * size, 0.006f * size, Quaternion.LookRotation(forward, up), 2);
        for (int i = 0; i < wide.Length; i++)
        {
            Vector3 root = Spine(0.05f + i * 0.092f);
            foreach (float side in Sides)
            {
                // The lowest ones float.
                float end = i < 6 ? 0.96f : 0.96f - 0.17f * (i - 5);
                var path = Enumerable.Range(0, 13).Select(k =>
                {
                    float angle = k / 12f * end * Mathf.PI;
                    return root + (right * (side * Mathf.Sin(angle) * wide[i]) + forward * ((1f - Mathf.Cos(angle)) * 0.082f * (0.72f + wide[i] * 2.4f)) - up * (0.052f * (1f - Mathf.Cos(angle)) - 0.018f * Mathf.Sin(angle))) * size;
                }).ToArray();
                s.Tube(paint, path, t => (0.0074f - 0.002f * t) * size, 8);
            }
        }
        Vector3 Breast(float t) => Vector3.Lerp(top, foot, 0.1f + t * 0.46f) + (forward * (0.148f + 0.018f * t) - up * 0.1f) * size;
        for (int i = 0; i < 4; i++) s.Box(paint, Breast(i / 3f), V(0.0155f, 0.031f, 0.0065f) * size, 0.006f * size, Quaternion.LookRotation(forward, up), 2);
        foreach (float side in Sides) s.Tube(paint, 0.0072f * size, 8, Breast(0f) + (up * 0.03f + right * side * 0.014f) * size, top + (forward * 0.075f + right * side * 0.085f + up * 0.006f) * size, top + (forward * 0.012f + right * side * 0.165f + up * 0.012f) * size);
    }

    // For a corner: it was swept together once.
    public static GameObject BonePile()
    {
        var model = new Model("Bone pile");
        var s = new Sculpt();
        for (int i = 0; i < 17; i++)
        {
            float angle = i * 137f, far = 0.3f * Mathf.Sqrt((i + 0.4f) / 17f), high = 0.025f + 0.2f * Mathf.Exp(-far * far * 28f) * (i * 7 % 5) / 4f, half = i % 4 == 0 ? 0.19f : 0.13f - 0.02f * (i % 3);
            Vector3 middle = Turn(0f, angle, 0f) * V(0f, high, far), way = Turn(0f, angle * 1.7f + 40f, 0f) * V(half, 0f, 0f), rise = Vector3.up * (high - 0.022f) * 0.55f * Mathf.Sin(i * 2f);
            Long(s, i % 3 == 0 ? OldBone : Bone, middle - way - rise, middle + way + rise, i % 4 == 0 ? 0.021f : 0.014f, 0.014f);
        }
        Ribs(s, OldBone, V(-0.34f, 0.06f, -0.1f), V(-0.05f, 0.055f, -0.3f), Vector3.up, 0.85f);
        model.Part("Bones", null, Vector3.zero, s);
        AddSkull(model, null, V(0.05f, 0.16f, 0.1f), Turn(-14f, 24f, 11f), 16f);
        AddSkull(model, null, V(0.36f, 0.045f, 0.12f), Turn(-82f, -30f, 0f), 6f);
        return model.Save();
    }

    // Hangs from the origin, 0.95 m long. Somebody inside is doing very well. "Door" turns on its hinge, "Bird" sits on "Swing".
    public static GameObject BirdCage()
    {
        const float size = 1.35f, top = -0.42f, foot = -0.84f;
        var model = new Model("Rib bird cage");
        Transform cage = model.Joint("Cage", null, Vector3.zero);
        var s = new Sculpt();
        Vector3 back = V(0f, 0f, -0.13f);
        Ribs(s, Bone, back + Vector3.up * top, back + Vector3.up * foot, Vector3.forward, size);
        // One bow over the shoulders, so that it hangs straight.
        s.Tube(Iron, 0.0055f, 8, Enumerable.Range(0, 15).Select(i => V(-Mathf.Cos(i * Mathf.PI / 14f) * 0.205f, top + 0.02f + Mathf.Sin(i * Mathf.PI / 14f) * 0.16f, -0.09f)).ToArray());
        for (int i = 0; i < 7; i++) Ring(s, Iron, V(0f, top + 0.196f + i * 0.034f, -0.09f), Turn(0f, i % 2 * 90f, 0f), 0.022f, 0.012f, 0.0035f);
        s.Lathe(Iron, V(0f, foot - 0.07f, 0f), Vector3.up, 40, H(0f, -0.006f), H(0.155f, -0.006f), H(0.168f, 0.002f), H(0.168f, 0.026f), H(0.16f, 0.026f), H(0.156f, 0.004f), H(0f, 0.003f));
        for (int i = 0; i < 8; i++)
        {
            Vector3 way = Turn(0f, i * 45f + 22f, 0f) * Vector3.forward;
            s.Tube(Iron, 0.0036f, 7, way * 0.164f + Vector3.up * (foot - 0.046f), way * 0.158f + Vector3.up * (foot + 0.05f), way * (0.15f + 0.02f * Mathf.Abs(way.x)) + Vector3.up * (foot + 0.13f));
        }
        // Newspaper on the floor, seed in a thimble of a bowl, and water in half a small skull cap.
        s.Box(Paper.Times(0.7f), V(0.01f, foot - 0.064f, 0.01f), V(0.1f, 0.0014f, 0.075f), 0.001f, Turn(0f, 18f, 0f), 1);
        for (int i = 0; i < 6; i++) s.Box(Ink, V(0.01f, foot - 0.0615f, 0.01f) + Turn(0f, 18f, 0f) * V(i % 2 * 0.09f - 0.045f, 0f, (i / 2 - 1) * 0.036f), V(0.034f, 0.0009f, 0.011f), 0.0005f, Turn(0f, 18f, 0f), 1);
        s.Lathe(Bone, V(0.085f, foot - 0.058f, 0.06f), Vector3.up, 20, H(0f, 0f), H(0.02f, 0.002f), H(0.032f, 0.02f), H(0.029f, 0.021f), H(0.018f, 0.007f), H(0f, 0.005f));
        for (int i = 0; i < 16; i++) s.Box(YellowTooth, V(0.085f, foot - 0.05f, 0.06f) + Turn(0f, i * 137f, 0f) * V(0f, 0.002f * (i % 3), 0.004f * Mathf.Sqrt(i * 1.4f)), V(0.003f, 0.0024f, 0.0045f), 0.002f, Turn(i * 40f, i * 77f, 0f), 1);
        model.Part("Ribs", cage, Vector3.zero, s);

        // A little gate of wire where the breastbone ends.
        var door = new Sculpt();
        door.Tube(Iron, 0.0036f, 8, V(0f, -0.055f, 0f), V(0f, 0.055f, 0f), V(0.05f, 0.072f, 0.004f), V(0.1f, 0.055f, 0f), V(0.1f, -0.055f, 0f), V(0f, -0.055f, 0f));
        for (int i = 1; i < 4; i++) door.Tube(Iron, 0.0026f, 7, V(i * 0.025f, -0.055f, 0f), V(i * 0.025f, 0.064f, 0.003f));
        Ring(door, Gold, V(0.104f, 0f, 0.006f), Turn(90f, 0f, 0f), 0.012f, 0.012f, 0.0028f);
        model.Part("Door", cage, V(-0.05f, foot + 0.035f, 0.165f), door, Turn(0f, -8f, 0f));

        var swing = new Sculpt();
        foreach (float side in Sides) swing.Tube(Rope, 0.0025f, 7, V(side * 0.004f, 0f, 0f), V(side * 0.052f, -0.19f, 0f));
        Long(swing, OldBone, V(-0.07f, -0.195f, 0f), V(0.07f, -0.195f, 0f), 0.0075f, 0.006f);
        Transform perch = model.Part("Swing", cage, V(0f, top - 0.012f, 0f), swing);

        var bird = new Sculpt();
        Paint feather = Paint.Of("#d8b13a", 0.2f), wing = Paint.Of("#a97f22", 0.2f), beak = Paint.Of("#c9632a", 0.5f);
        new Volume().Ball(V(0f, 0.044f, 0f), V(0.031f, 0.034f, 0.036f)).Ball(V(0f, 0.083f, 0.012f), V(0.024f, 0.023f, 0.024f), 0.014f).Limb(V(0f, 0.035f, -0.026f), V(0f, 0.004f, -0.075f), 0.013f, 0.006f, 0.014f).Skin(bird, feather, 0.0062f);
        foreach (float side in Sides)
        {
            new Volume().Limb(V(side * 0.029f, 0.056f, 0.004f), V(side * 0.026f, 0.026f, -0.042f), 0.0125f, 0.004f).Skin(bird, wing, 0.006f);
            // It has seen everything and slept through none of it.
            bird.Lathe(Paint.Of("#f1ede2", 0.7f), V(side * 0.0135f, 0.09f, 0.028f), V(side * 0.55f, 0.1f, 1f), 14, H(0.0085f, -0.004f), H(0.0078f, 0.002f), H(0.004f, 0.005f), H(0f, 0.0056f));
            bird.Lathe(Black, V(side * 0.0158f, 0.0905f, 0.0325f), V(side * 0.55f, 0.1f, 1f), 10, H(0.0026f, 0f), H(0.0018f, 0.0014f), H(0f, 0.0018f));
            for (int i = 0; i < 3; i++) bird.Tube(beak, 0.0019f, 6, V(side * 0.012f, 0.012f, 0.004f), V(side * 0.012f + (i - 1) * 0.004f, 0.004f, 0.01f), V(side * 0.012f + (i - 1) * 0.005f, -0.006f, 0.0095f));
        }
        bird.Lathe(beak, V(0f, 0.08f, 0.032f), V(0f, -0.12f, 1f), 10, H(0.0075f, 0f), H(0.005f, 0.008f), H(0f, 0.017f));
        model.Part("Bird", perch, V(0f, -0.19f, 0f), bird);
        return model.Save();
    }

    // Before turning it lies flat, long along z.
    static void Ring(Sculpt s, Paint paint, Vector3 center, Quaternion turn, float length, float width, float thick) => s.Sheet(paint, (r, c) =>
    {
        float around = r * 2f * Mathf.PI, own = c * 2f * Mathf.PI;
        Vector3 outward = V(Mathf.Cos(around) / width, 0f, Mathf.Sin(around) / length).normalized, normal = outward * Mathf.Cos(own) + Vector3.up * Mathf.Sin(own);
        return (center + turn * Turn(90f, 0f, 0f) * (V(Mathf.Cos(around) * width, 0f, Mathf.Sin(around) * length) + normal * thick), turn * Turn(90f, 0f, 0f) * normal);
    }, 21, 9);

    // Origin on the wall, looks along +z. 35 teeth in rows, every one with its card; one place is still free.
    public static GameObject ToothCollection()
    {
        const float wide = 0.4f, high = 0.31f;
        var model = new Model("Tooth collection");
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            s.Box(Gold, V(side * (wide + 0.03f), 0f, 0.028f), V(0.036f, high + 0.066f, 0.028f), 0.012f, null, 3);
            s.Box(Gold, V(0f, side * (high + 0.03f), 0.027f), V(wide + 0.0655f, 0.036f, 0.027f), 0.012f, null, 3);
            s.Box(Gold.Times(0.7f), V(side * (wide - 0.012f), 0f, 0.03f), V(0.006f, high - 0.006f, 0.012f), 0.004f, null, 2);
            s.Box(Gold.Times(0.7f), V(0f, side * (high - 0.012f), 0.0295f), V(wide - 0.006f, 0.006f, 0.012f), 0.004f, null, 2);
            foreach (float up in Sides) s.Lathe(Gold.Times(1.15f), V(side * (wide + 0.03f), up * (high + 0.03f), 0.052f), Vector3.forward, 20, H(0.028f, 0f), H(0.026f, 0.008f), H(0.014f, 0.012f), H(0.012f, 0.018f), H(0f, 0.021f));
        }
        s.Box(Velvet, V(0f, 0f, 0.012f), V(wide, high, 0.008f), 0.002f, null, 1);
        // The title plate, engraved with something nobody can read any more.
        s.Box(Gold.Times(1.2f), V(0f, -high + 0.048f, 0.024f), V(0.09f, 0.018f, 0.004f), 0.003f, null, 1);
        for (int i = 0; i < 9; i++) s.Box(Ink, V(-0.066f + i * 0.0165f, -high + 0.05f, 0.0282f), V(0.0045f, 0.004f + 0.0035f * (i % 3), 0.0007f), 0.0005f, null, 1);
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < 7; i++)
            {
                Vector3 at = V((i - 3) * 0.108f, 0.232f - row * 0.103f, 0.02f);
                int kind = row * 7 + i;
                s.Box(Card, at + V(0f, -0.036f, 0.003f), V(0.022f, 0.0075f, 0.0012f), 0.001f, Turn(0f, 0f, 3f * Mathf.Sin(kind * 3.1f)), 1);
                s.Box(Ink, at + V(-0.002f, -0.036f, 0.0046f), V(0.013f, 0.0014f, 0.0005f), 0.0004f, Turn(0f, 0f, 3f * Mathf.Sin(kind * 3.1f)), 1);
                // The free place: two pins and a very clean card.
                if (kind == 24)
                {
                    foreach (float side in Sides) s.Lathe(Silver, at + V(side * 0.012f, 0.006f, 0f), Vector3.forward, 10, H(0.0016f, 0f), H(0.0016f, 0.014f), H(0.004f, 0.015f), H(0f, 0.018f));
                    continue;
                }
                Paint paint = kind == 9 ? Gold.Times(1.7f) : kind % 5 == 1 ? YellowTooth : kind % 7 == 3 ? OldBone : Tooth;
                Molar(s, paint, at + V(0f, 0.004f, 0.013f), 0.8f + 0.25f * Mathf.Abs(Mathf.Sin(kind * 1.9f)), kind % 3 == 0);
                // Somebody was still paying for this one.
                if (kind == 18) s.Box(Silver, at + V(0f, 0.014f, 0.029f), V(0.006f, 0.0045f, 0.002f), 0.001f, null, 1);
            }
        model.Part("Frame", null, Vector3.zero, s);
        return model.Save();
    }

    // Crown up, roots down.
    static void Molar(Sculpt s, Paint paint, Vector3 at, float size, bool isFront)
    {
        var tooth = new Volume();
        if (isFront) tooth.Block(V(0f, 0.012f, 0f), V(0.0095f, 0.0115f, 0.006f), 0.005f).Limb(V(0f, 0f, 0f), V(0.001f, -0.022f, -0.001f), 0.0068f, 0.0022f, 0.006f);
        else
        {
            foreach (float x in Sides) tooth.Ball(V(x * 0.0062f, 0.013f, 0.001f), V(0.0075f, 0.0088f, 0.0085f), 0.004f).Limb(V(x * 0.005f, 0.004f, 0f), V(x * 0.0085f, -0.02f, -0.001f), 0.0058f, 0.002f, 0.005f);
        }
        var own = new Sculpt();
        tooth.Skin(own, paint, 0.005f / size);
        Put(s, own, paint, at, Quaternion.identity, size);
    }

    static void Put(Sculpt s, Sculpt own, Paint paint, Vector3 at, Quaternion turn, float size)
    {
        Mesh mesh = own.ToMesh("Piece");
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        int first = s.Count;
        for (int i = 0; i < points.Length; i++) s.Add(at + turn * points[i] * size, turn * normals[i], paint);
        int[] corners = mesh.triangles;
        for (int i = 0; i < corners.Length; i += 3) s.Triangle(first + corners[i], first + corners[i + 1], first + corners[i + 2]);
        UnityEngine.Object.DestroyImmediate(mesh);
    }

    // On a silver dish. Nobody asks what it was; it was on time, says its watch.
    public static GameObject Roast()
    {
        var model = new Model("Unmentionable roast");
        var s = new Sculpt();
        Paint crust = Paint.Of("#6a3418", 0.62f).With(Pattern.Leather, "#2c120a", 1.6f), burnt = Paint.Of("#34170c", 0.5f), gravy = Paint.Of("#2a1209", 0.85f), potato = Paint.Of("#b98a3c", 0.4f), green = Paint.Of("#3c5426", 0.25f);
        Vector2 half = H(0.27f, 0.17f);
        Vector3 Dish(float turn, float far, float y) => V(Mathf.Cos(turn * 2f * Mathf.PI) * half.x * far, y, Mathf.Sin(turn * 2f * Mathf.PI) * half.y * far);
        (float far, float y)[] rim = { (0.62f, 0f), (0.72f, 0.004f), (0.97f, 0.026f), (1f, 0.03f), (0.975f, 0.033f), (0.86f, 0.024f), (0.72f, 0.012f), (0.55f, 0.01f), (0.001f, 0.01f) };
        s.Sheet(Silver, (r, c) =>
        {
            float at = r * (rim.Length - 1);
            int i = Mathf.Min((int)at, rim.Length - 2);
            Vector3 On(float q, float turn) { int k = Mathf.Clamp((int)q, 0, rim.Length - 2); return Dish(turn, Mathf.Lerp(rim[k].far, rim[k + 1].far, q - k), Mathf.Lerp(rim[k].y, rim[k + 1].y, q - k)); }
            Vector3 normal = Vector3.Cross(On(Mathf.Min(at + 0.4f, 8f), c) - On(Mathf.Max(at - 0.4f, 0f), c), Dish(c + 0.01f, 1f, 0f) - Dish(c - 0.01f, 1f, 0f)).normalized;
            return (On(at, c), normal.y < -0.2f && i > 2 ? -normal : normal);
        }, 33, 65);
        s.Sheet(gravy, (r, c) => (Dish(c, r * 0.72f * (1f + 0.03f * Mathf.Sin(c * 25f)), 0.0145f), Vector3.up), 4, 49);

        // Thick at the shoulder, a bend, and thin where the frill sits.
        var meat = new Volume().Ball(V(-0.11f, 0.072f, 0.012f), V(0.088f, 0.062f, 0.075f)).Limb(V(-0.09f, 0.072f, 0.01f), V(0.03f, 0.068f, -0.03f), 0.06f, 0.05f, 0.05f).Limb(V(0.03f, 0.068f, -0.03f), V(0.19f, 0.07f, 0.03f), 0.049f, 0.026f, 0.03f);
        for (int i = 0; i < 5; i++) meat.CarveLimb(V(-0.17f + i * 0.036f, 0.135f, -0.04f), V(-0.145f + i * 0.036f, 0.13f, 0.06f), 0.0045f, 0.0045f, 0.01f);
        meat.Skin(s, crust, 0.0105f);
        // Tied up so that it stays.
        for (int i = 0; i < 4; i++)
        {
            float x = -0.15f + i * 0.045f;
            s.Tube(Rope, 0.0032f, 7, Enumerable.Range(0, 25).Select(k =>
            {
                float angle = k * Mathf.PI / 12f;
                Vector3 way = V(0f, Mathf.Sin(angle), Mathf.Cos(angle)), middle = V(x, 0.07f, 0.005f - i * 0.005f);
                return meat.Touch(middle + way * 0.3f, -way);
            }).ToArray());
        }
        // The frill, and the bone that nobody could identify.
        Vector3 end = V(0.19f, 0.07f, 0.03f), out1 = V(0.16f, 0.01f, 0.06f).normalized;
        s.Lathe(Paper, end - out1 * 0.012f, out1, 26, H(0.026f, 0f), H(0.0285f, 0.004f), H(0.0285f, 0.03f), H(0.024f, 0.033f));
        for (int i = 0; i < 26; i++)
        {
            Vector3 aside = Quaternion.AngleAxis(i * 360f / 26f, out1) * Vector3.Cross(out1, Vector3.up).normalized;
            s.Tube(i % 2 == 0 ? Paper : Paper.Times(0.86f), 0.0032f, 6, end + out1 * 0.018f + aside * 0.024f, end + out1 * 0.05f + aside * 0.034f, end + out1 * 0.066f + aside * 0.049f, end + out1 * 0.055f + aside * 0.06f);
        }
        Long(s, Bone, end + out1 * 0.01f, end + out1 * 0.088f, 0.0125f, 0.007f);
        // Still running.
        Vector3 wrist = V(0.135f, 0.0695f, 0.0095f), along = V(0.16f, 0.002f, 0.06f).normalized, above = Vector3.up;
        Vector3 across = Vector3.Cross(along, above).normalized;
        s.Tube(Paint.Of("#3a2415", 0.45f), Enumerable.Range(0, 25).Select(k => wrist + (above * Mathf.Sin(k * Mathf.PI / 12f) + across * Mathf.Cos(k * Mathf.PI / 12f)) * 0.0375f).ToArray(), t => 0.0062f, 7);
        s.Lathe(Gold, wrist + above * 0.037f, above, 24, H(0.021f, 0f), H(0.021f, 0.008f), H(0.0175f, 0.01f), H(0.0175f, 0.0085f), H(0f, 0.0085f));
        s.Lathe(Paper, wrist + above * 0.0462f, above, 24, H(0.0168f, 0f), H(0f, 0.0004f));
        s.Tube(Ink, 0.0011f, 6, wrist + above * 0.0478f, wrist + above * 0.0478f + along * 0.013f);
        s.Tube(Ink, 0.0014f, 6, wrist + above * 0.0478f, wrist + above * 0.0478f + along * 0.0085f + across * 0.002f);
        // Trimmings.
        for (int i = 0; i < 9; i++)
        {
            float turn = 0.06f + i * 0.108f;
            Vector3 at = Dish(turn, 0.63f + 0.05f * (i % 2), 0.028f);
            new Volume().Ball(Vector3.zero, V(0.024f, 0.017f, 0.019f)).Ball(V(0.012f, 0.003f, 0.002f), V(0.014f, 0.014f, 0.013f), 0.01f).Skin(s, i % 3 == 1 ? burnt : potato, 0.0085f, at, Turn(0f, i * 73f, 9f));
        }
        for (int i = 0; i < 22; i++)
        {
            Vector3 root = V(-0.2f, 0.03f, 0.075f), way = Turn(-25f - i * 31 % 40, -150f + i * 15f, 0f) * Vector3.forward;
            s.Tube(green, new[] { root, root + way * 0.03f, root + way * 0.05f + Vector3.up * 0.004f }, t => 0.0034f + 0.0026f * Mathf.Sin(t * 9f), 6);
        }
        model.Part("Roast", null, Vector3.zero, s);
        return model.Save();
    }

    // Stands against nothing, 0.95 m high. The film on the cloth and the pool below it grow by themselves; "Kick" is the bulge that may move.
    public static GameObject Sack()
    {
        var model = new Model("Leaking sack");
        var s = new Sculpt();
        var bag = new Volume().Ball(V(0f, 0.2f, 0f), V(0.29f, 0.22f, 0.25f)).Ball(V(0.03f, 0.45f, -0.01f), V(0.22f, 0.24f, 0.19f), 0.1f).Limb(V(0.03f, 0.6f, -0.01f), V(-0.01f, 0.76f, 0.02f), 0.12f, 0.045f, 0.08f).Ball(V(-0.18f, 0.33f, 0.08f), V(0.09f, 0.11f, 0.1f), 0.06f).Ball(V(0.16f, 0.14f, 0.13f), V(0.12f, 0.1f, 0.11f), 0.06f);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6f + 0.2f;
            Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            bag.CarveLimb(V(0f, 0.75f, 0.02f) + way * 0.058f, V(0.02f, 0.5f, 0f) + way * 0.245f, 0.011f, 0.004f, 0.02f);
        }
        bag.Cut(Vector3.zero, Vector3.down, 0.02f).Skin(s, Sacking, 0.022f);
        // The neck, tied twice, and an opening that has given up.
        for (int i = 0; i < 2; i++) Ring(s, Rope, V(-0.01f, 0.755f + i * 0.02f, 0.02f), Turn(90f, 0f, 0f), 0.052f, 0.052f, 0.011f);
        s.Tube(Rope, 0.0095f, 8, V(0.03f, 0.765f, 0.065f), V(0.06f, 0.72f, 0.1f), V(0.07f, 0.63f, 0.17f), V(0.05f, 0.57f, 0.2f));
        HallFurniture.Soft(s, Sacking, 10, 41, (r, c) =>
        {
            float angle = -c * 2f * Mathf.PI, far = Mathf.Lerp(0.043f, 0.115f, Mathf.Pow(Mathf.Clamp01(r), 1.4f)) * (1f + 0.22f * r * Mathf.Sin(c * 14f * Mathf.PI));
            return V(-0.01f + Mathf.Cos(angle) * far, 0.775f + r * 0.14f - 0.03f * r * r * (1f + Mathf.Sin(angle)), 0.02f + Mathf.Sin(angle) * far);
        }, (r, c) => 0.85f + 0.25f * Mathf.Sin(c * 14f * Mathf.PI));
        HallFurniture.Soft(s, Sacking, 10, 41, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, far = Mathf.Lerp(0.0425f, 0.114f, Mathf.Pow(Mathf.Clamp01(r), 1.4f)) * (1f + 0.22f * r * Mathf.Sin(-c * 14f * Mathf.PI));
            return V(-0.01f + Mathf.Cos(angle) * far, 0.776f + r * 0.14f - 0.03f * r * r * (1f + Mathf.Sin(angle)), 0.02f + Mathf.Sin(angle) * far);
        }, (r, c) => 0.45f);
        // Mended once, with care.
        for (int i = 0; i < 6; i++)
        {
            Vector3 On(float x, float y) => bag.Touch(V(x, y, 0.6f), Vector3.back) + V(0f, 0f, 0.004f);
            float y = 0.36f + i * 0.026f;
            s.Tube(Rope.Times(0.6f), 0.004f, 6, On(0.035f, y), On(0.055f, y + 0.008f), On(0.078f, y + 0.003f));
        }
        Transform sack = model.Part("Sack", null, Vector3.zero, s);
        var kick = new Sculpt();
        new Volume().Ball(Vector3.zero, V(0.07f, 0.06f, 0.06f)).Limb(Vector3.zero, V(0.01f, 0.01f, 0.05f), 0.045f, 0.03f, 0.03f).Skin(kick, Sacking, 0.02f);
        model.Part("Kick", sack, V(-0.13f, 0.21f, 0.17f), kick);

        var wet = new Sculpt();
        Film(wet, Rect.MinMaxRect(-0.2f, 0.05f, 0.19f, 0.42f), H(0.016f, 0.016f), 0.36f, p => (Join(Ball(H(p.x, p.y * 0.8f), H(0f, 0.09f), 0.16f), Limb(p, H(0.03f, 0.1f), H(0.045f, 0.33f), 0.07f, 0.03f), 0.05f), 1f - (p.y - 0.02f) / 0.42f), p =>
        {
            Vector3 at = bag.Touch(V(p.x, p.y, 0.6f), Vector3.back), normal = bag.Normal(at);
            return (at + normal * 0.004f, normal);
        });
        AddFilm(model, "Wet", sack, Vector3.zero, wet);
        var pool = new Sculpt();
        Film(pool, Rect.MinMaxRect(-0.72f, -0.72f, 0.72f, 0.72f), H(0.02f, 0.02f), 0.5f, p => Spill(p, 0.42f, 3.3f, 8), OnFloor);
        AddFilm(model, "Pool", null, V(0.03f, 0f, 0.14f), pool);
        return model.Save();
    }

    // ---- Guests who stayed longer than one night

    static Sculpt Chair(float seat)
    {
        var s = new Sculpt();
        s.Box(Lying, V(0f, seat - 0.02f, 0f), V(0.225f, 0.02f, 0.22f), 0.012f, null, 3);
        foreach (float side in Sides)
        {
            s.Lathe(Wood, V(side * 0.185f, 0f, 0.18f), Vector3.up, 16, H(0.019f, 0f), H(0.024f, 0.03f), H(0.017f, 0.06f), H(0.026f, seat * 0.45f), H(0.018f, seat * 0.62f), H(0.028f, seat * 0.8f), H(0.024f, seat - 0.03f));
            s.Tube(Wood, 0.021f, 12, V(side * 0.2f, 0.01f, -0.24f), V(side * 0.19f, seat, -0.195f), V(side * 0.19f, seat + 0.3f, -0.215f), V(side * 0.18f, seat + 0.6f, -0.28f));
            s.Tube(Lying, 0.013f, 10, V(side * 0.19f, seat * 0.42f, -0.215f), V(side * 0.185f, seat * 0.4f, 0.18f));
            s.Lathe(Wood, V(side * 0.18f, seat + 0.6f, -0.28f), V(0f, 1f, -0.2f), 14, H(0.021f, 0f), H(0.014f, 0.012f), H(0.027f, 0.03f), H(0.02f, 0.05f), H(0f, 0.062f));
        }
        s.Tube(Lying, 0.013f, 10, V(-0.185f, seat * 0.3f, 0.18f), V(0.185f, seat * 0.3f, 0.18f));
        foreach ((float y, float z, float high) in new[] { (0.2f, -0.206f, 0.024f), (0.38f, -0.23f, 0.024f), (0.555f, -0.266f, 0.04f) }) s.Box(Lying, V(0f, seat + y, z), V(0.18f, high, 0.011f), 0.008f, Turn(-9f, 0f, 0f), 2);
        return s;
    }

    // Where the joints of somebody lie who has not sat up for a long time.
    class Sitter
    {
        public Vector3 Hips = V(0f, 0.545f, -0.06f), Chest = V(0.025f, 0.93f, -0.135f), Neck = V(0.05f, 1.075f, -0.09f);
        public Vector3[] Shoulders = { V(-0.15f, 1.03f, -0.115f), V(0.19f, 0.985f, -0.1f) }, Elbows = { V(-0.245f, 0.78f, -0.13f), V(0.265f, 0.75f, -0.03f) }, Wrists = { V(-0.275f, 0.545f, -0.1f), V(0.15f, 0.625f, 0.14f) };
        public Vector3[] Thighs = { V(-0.085f, 0.53f, -0.04f), V(0.085f, 0.53f, -0.04f) }, Knees = { V(-0.14f, 0.535f, 0.35f), V(0.19f, 0.52f, 0.34f) }, Ankles = { V(-0.13f, 0.085f, 0.4f), V(0.24f, 0.085f, 0.5f) };
        // Turned out by the foot.
        public float[] Feet = { -10f, 24f };
        public Quaternion Head = Turn(24f, 12f, -22f);
        public float JawOpen = 22f;
    }

    static readonly Vector3 HandDown = V(0f, -1f, 0.12f);

    static void Skeleton(Sculpt s, Paint paint, Sitter who, bool hasRibs, bool hasFeet)
    {
        if (hasRibs) Ribs(s, paint, who.Neck + V(-0.012f, -0.035f, -0.03f), Vector3.Lerp(who.Hips, who.Chest, 0.36f) + V(0f, 0f, -0.045f), V(0f, 0.12f, 1f), 0.86f);
        for (int i = 0; i < 6; i++) s.Box(paint, Vector3.Lerp(who.Hips + V(0f, 0.03f, -0.05f), Vector3.Lerp(who.Hips, who.Chest, 0.36f) + V(0f, 0f, -0.045f), i / 6f), V(0.022f, 0.0125f, 0.02f), 0.007f, null, 2);
        for (int i = 0; i < 4; i++) s.Box(paint, Vector3.Lerp(who.Neck + V(-0.012f, -0.03f, -0.03f), who.Neck + V(0f, 0.012f, -0.004f), i / 3f), V(0.017f, 0.0095f, 0.016f), 0.006f, null, 2);
        var pelvis = new Volume();
        foreach (float side in Sides) pelvis.Limb(who.Hips + V(side * 0.03f, 0.02f, -0.05f), who.Hips + V(side * 0.105f, 0.075f, -0.01f), 0.022f, 0.02f).Limb(who.Hips + V(side * 0.105f, 0.07f, -0.01f), who.Hips + V(side * 0.04f, -0.03f, 0.045f), 0.018f, 0.016f, 0.03f);
        pelvis.Skin(s, paint, 0.011f);
        for (int i = 0; i < 2; i++)
        {
            Long(s, paint, who.Shoulders[i], who.Elbows[i], 0.0155f);
            Vector3 aside = Vector3.Cross(who.Wrists[i] - who.Elbows[i], Vector3.forward).normalized * 0.011f;
            foreach (float side in Sides) Long(s, paint, who.Elbows[i] + aside * side, who.Wrists[i] + aside * side * 0.8f, 0.0085f, 0.01f);
            Long(s, paint, who.Thighs[i], who.Knees[i], 0.022f);
            Long(s, paint, who.Knees[i] + V(0f, -0.028f, 0.002f), who.Ankles[i], 0.0185f);
            HandOf(s, paint, who.Wrists[i], i == 0 ? HandDown : V(-0.35f, -0.25f, 1f), i == 0 ? 1f : -1f);
            if (hasFeet) FootOf(s, paint, who.Ankles[i], who.Feet[i]);
        }
    }

    static void HandOf(Sculpt s, Paint paint, Vector3 wrist, Vector3 way, float side)
    {
        Quaternion turn = Quaternion.LookRotation(way, side > 0f ? Vector3.right : Vector3.up);
        new Volume().Ball(V(0f, 0f, 0.014f), V(0.019f, 0.011f, 0.017f)).Skin(s, paint, 0.0085f, wrist, turn);
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 1.8f) * 0.0125f, length = i == 4 ? 0.055f : 0.082f - 0.008f * Mathf.Abs(i - 1.5f);
            Vector3 On(float t, float bend) => wrist + turn * V(x * (1f + t * (i == 4 ? 1.6f : 0.55f)), bend, 0.02f + length * 1.25f * t);
            s.Tube(paint, new[] { On(0f, 0f), On(0.42f, 0.004f), On(0.5f, 0.003f), On(0.72f, -0.005f), On(0.78f, -0.008f), On(1f, -0.022f) }, t => 0.0046f + 0.0016f * Mathf.Cos(t * 5f * 2f * Mathf.PI) * (1f - t * 0.5f), 7);
        }
    }

    static void FootOf(Sculpt s, Paint paint, Vector3 ankle, float turned)
    {
        Quaternion turn = Turn(0f, turned, 0f);
        new Volume().Limb(V(0f, -0.045f, -0.035f), V(0f, -0.03f, 0.03f), 0.022f, 0.019f).Ball(V(0f, -0.02f, 0f), Vector3.one * 0.022f, 0.02f).Skin(s, paint, 0.01f, ankle, turn);
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * 0.013f;
            s.Tube(paint, new[] { ankle + turn * V(x * 0.7f, -0.038f, 0.035f), ankle + turn * V(x, -0.058f, 0.09f), ankle + turn * V(x * 1.15f, -0.075f, 0.125f), ankle + turn * V(x * 1.2f, -0.077f, 0.15f - Mathf.Abs(i - 1) * 0.005f) }, t => 0.0066f - 0.0012f * t + 0.001f * Mathf.Cos(t * 18f), 8);
        }
    }

    // "Chair", "Body", "Head" on the neck, "Jaw" on its hinge. Dress gets the clothes of the body, and of the head around the neck.
    static GameObject Guest(string name, Paint bones, bool hasSkin, bool hasFeet, Sitter who, Action<Sculpt> dress, Action<Sculpt> dressHead)
    {
        var model = new Model(name);
        model.Part("Chair", null, Vector3.zero, Chair(0.46f));
        var body = new Sculpt();
        Skeleton(body, bones, who, !hasSkin, hasFeet);
        Transform rest = model.Part("Body", null, Vector3.zero, body);
        var clothes = new Sculpt();
        dress(clothes);
        model.Part("Clothes", rest, Vector3.zero, clothes);
        var head = new Sculpt();
        SkullOf(head, bones, Vector3.zero, Quaternion.identity, hasSkin);
        dressHead(head);
        Transform neck = model.Part("Head", rest, who.Neck, head, who.Head);
        var jaw = new Sculpt();
        JawOf(jaw, bones);
        model.Part("Jaw", neck, JawHinge, jaw, Turn(who.JawOpen, 0f, 0f));
        return model.Save();
    }

    static Volume Trunk(Sitter who, float more) => new Volume().Limb(who.Hips + V(0f, 0.01f, -0.01f), who.Chest + V(0f, -0.1f, 0.03f), 0.125f + more, 0.13f + more).Limb(who.Shoulders[0] + V(0.03f, -0.03f, 0.01f), who.Shoulders[1] + V(-0.03f, -0.03f, 0.01f), 0.068f + more, 0.068f + more, 0.09f);

    static void Shorts(Sculpt s, Sitter who, Paint paint, float length, float wide)
    {
        var shorts = new Volume().Ball(who.Hips + V(0f, 0.01f, 0f), V(0.15f, 0.085f, 0.13f));
        for (int i = 0; i < 2; i++) shorts.Limb(who.Thighs[i], Vector3.Lerp(who.Thighs[i], who.Knees[i], length + 0.1f), wide, wide * 0.9f, 0.04f);
        for (int i = 0; i < 2; i++)
        {
            Vector3 way = who.Knees[i] - who.Thighs[i];
            // An open end: you can look in, and wish you had not.
            shorts.CarveLimb(Vector3.Lerp(who.Thighs[i], who.Knees[i], length - 0.1f), who.Knees[i] + way * 0.1f, wide * 0.7f, wide * 0.7f, 0.004f);
        }
        shorts.Cut(V(0f, 0.462f, 0f), Vector3.down).Skin(s, paint, 0.021f);
    }

    static void Glasses(Sculpt s, Paint rim, Paint glass, float y, float z, Vector2 half)
    {
        foreach (float side in Sides)
        {
            Vector3 middle = V(side * 0.034f, y, z);
            s.Lathe(glass, middle, V(side * 0.12f, 0f, 1f), 22, H(half.x, -0.003f), H(half.x, 0.002f), H(half.x * 0.6f, 0.005f), H(0f, 0.006f));
            s.Tube(rim, 0.0038f, 7, Enumerable.Range(0, 23).Select(i => middle + Turn(0f, side * 7f, 0f) * V(Mathf.Cos(i * Mathf.PI / 11f) * half.x, Mathf.Sin(i * Mathf.PI / 11f) * half.y, 0.001f)).ToArray());
            s.Tube(rim, 0.0034f, 7, middle + V(side * half.x, 0.004f, 0f), V(side * 0.082f, y + 0.004f, 0.02f), V(side * 0.082f, y, -0.05f));
        }
        s.Tube(rim, 0.0036f, 7, V(-0.012f, y + 0.004f, z + 0.004f), V(0f, y + 0.008f, z + 0.007f), V(0.012f, y + 0.004f, z + 0.004f));
    }

    // Ready for the beach. The drink has evaporated, the umbrella has not.
    public static GameObject GuestOnBeach()
    {
        var who = new Sitter();
        Paint shirt = Paint.Of("#b5532f", 0.12f).With(Pattern.Flowers, "#e3c777", 11f), shorts = Paint.Of("#3f7370", 0.12f).With(Pattern.Cloth, "#274a48", 2f), cream = Paint.Of("#ece8da", 0.45f), sandal = Paint.Of("#6b4524", 0.3f), glass = Paint.Of("#93a8a0", 0.9f), pink = Paint.Of("#c9486c", 0.3f);
        return Guest("Late guest on the beach", Bone, false, true, who, s =>
        {
            // Open to the third button.
            Volume cloth = Trunk(who, 0f);
            for (int i = 0; i < 2; i++) cloth.Limb(who.Shoulders[i], Vector3.Lerp(who.Shoulders[i], who.Elbows[i], 0.72f), 0.064f, 0.062f, 0.04f).CarveLimb(Vector3.Lerp(who.Shoulders[i], who.Elbows[i], 0.55f), who.Elbows[i], 0.042f, 0.045f, 0.004f);
            cloth.CarveBall(V(0.03f, 0.93f, 0.1f), V(0.075f, 0.2f, 0.135f), 0.02f).CarveLimb(who.Neck + V(0f, -0.11f, -0.01f), who.Neck + V(0f, 0.08f, 0f), 0.058f, 0.07f, 0.02f).Cut(V(0f, 0.475f, 0f), Vector3.down).Skin(s, shirt, 0.021f);
            Shorts(s, who, shorts, 0.62f, 0.09f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 sole = who.Ankles[i] + V(0f, -0.081f, 0f);
                Quaternion turn = Turn(0f, who.Feet[i], 0f);
                // Socks. Of course.
                new Volume().Limb(who.Ankles[i] + V(0f, 0.13f, -0.004f), who.Ankles[i] + V(0f, -0.01f, 0f), 0.034f, 0.03f).CarveLimb(who.Ankles[i] + V(0f, 0.11f, -0.004f), who.Ankles[i] + V(0f, 0.2f, -0.004f), 0.027f, 0.03f, 0.005f).Skin(s, cream, 0.0115f);
                s.Box(sandal, sole + turn * V(0f, 0f, 0.05f), V(0.042f, 0.009f, 0.115f), 0.008f, turn, 3);
                foreach (float z in new[] { 0.1f, 0.02f }) s.Tube(sandal, 0.0085f, 7, sole + turn * V(-0.042f, 0.004f, z), sole + turn * V(-0.034f, 0.045f, z), sole + turn * V(0f, 0.062f, z - 0.004f), sole + turn * V(0.034f, 0.045f, z), sole + turn * V(0.042f, 0.004f, z));
            }
            // In the hand that lies in the lap.
            Vector3 foot = V(0.105f, 0.61f, 0.215f);
            s.Lathe(glass, foot, V(0.08f, 1f, 0.05f), 24, H(0f, 0f), H(0.034f, 0.002f), H(0.034f, 0.006f), H(0.006f, 0.012f), H(0.005f, 0.06f), H(0.03f, 0.085f), H(0.043f, 0.135f), H(0.04f, 0.136f), H(0.026f, 0.09f), H(0f, 0.075f));
            Vector3 lip = foot + V(0.02f, 0.13f, 0.01f), up = V(0.5f, 1f, 0.2f).normalized;
            s.Tube(Straw, 0.0018f, 6, lip - up * 0.05f, lip + up * 0.075f);
            s.Lathe(pink, lip + up * 0.05f, up, 8, H(0.05f, 0f), H(0.026f, 0.012f), H(0f, 0.022f));
            s.Lathe(pink.Times(0.6f), lip + up * 0.0495f, -up, 8, H(0.05f, 0f), H(0f, 0.0005f));
        }, s =>
        {
            Glasses(s, Black, Paint.Of("#15120f", 0.95f), 0.113f, 0.094f, H(0.027f, 0.021f));
            // Factor fifty. It did not help.
            new Volume().Limb(V(-0.05f, 0.078f, 0.077f), V(-0.032f, 0.072f, 0.086f), 0.007f, 0.006f).Limb(V(0.032f, 0.074f, 0.086f), V(0.052f, 0.08f, 0.075f), 0.006f, 0.007f).Skin(s, cream, 0.0055f);
            Quaternion tilt = Turn(-13f, 0f, 6f);
            HallFurniture.Round(s, Straw, V(0f, 0.158f, -0.018f), tilt * Vector3.up, H(0.2f, -0.006f), H(0.202f, 0f), H(0.12f, 0.006f), H(0.094f, 0.012f), H(0.088f, 0.075f), H(0.05f, 0.092f), H(0f, 0.086f));
            s.Lathe(Straw.Times(0.6f), V(0f, 0.158f, -0.018f), tilt * Vector3.down, 40, H(0.2f, 0.006f), H(0.085f, -0.004f));
            s.Lathe(pink.Times(0.7f), V(0f, 0.158f, -0.018f), tilt * Vector3.up, 34, H(0.0965f, 0.013f), H(0.0935f, 0.034f), H(0.09f, 0.0345f));
        });
    }

    // He came for the snow. Dried rather than rotten, and still a little hopeful.
    public static GameObject GuestOnSkis()
    {
        var who = new Sitter { Head = Turn(-9f, -16f, 14f), JawOpen = 30f, Feet = new[] { -8f, 14f } };
        who.Wrists[1] = V(0.33f, 0.56f, 0.05f);
        Paint wool = Paint.Of("#8a2a2c", 0.08f).With(Pattern.Cloth, "#541517", 0.55f), white = Paint.Of("#d9d2bd", 0.08f).With(Pattern.Cloth, "#a59d86", 0.55f), pants = Paint.Of("#2f4468", 0.25f).With(Pattern.Cloth, "#1c2a43", 1.2f), boot = Paint.Of("#c9a42c", 0.55f), buckle = Silver, hair = Paint.Of("#8d8577", 0.15f);
        return Guest("Late guest on skis", Hide, true, false, who, s =>
        {
            Volume jumper = Trunk(who, 0.012f);
            for (int i = 0; i < 2; i++) jumper.Limb(who.Shoulders[i], who.Elbows[i], 0.064f, 0.052f, 0.04f).Limb(who.Elbows[i], Vector3.Lerp(who.Elbows[i], who.Wrists[i], 0.86f), 0.052f, 0.044f, 0.02f).CarveLimb(Vector3.Lerp(who.Elbows[i], who.Wrists[i], 0.8f), who.Wrists[i], 0.029f, 0.03f, 0.004f);
            jumper.Limb(who.Neck + V(-0.01f, -0.06f, -0.02f), who.Neck + V(0f, 0.012f, -0.004f), 0.066f, 0.057f, 0.03f).CarveLimb(who.Neck + V(0f, -0.005f, -0.004f), who.Neck + V(0f, 0.08f, 0f), 0.044f, 0.048f, 0.006f).Cut(V(0f, 0.475f, 0f), Vector3.down).Skin(s, wool, 0.023f);
            // Two rows of white, and a reindeer that lost its nerve.
            foreach (float y in new[] { 0.885f, 0.745f })
                for (int i = 0; i < 9; i++)
                {
                    Vector3 On(float x, float up) => jumper.Touch(V(x, up, 0.6f), Vector3.back) + V(0f, 0f, 0.002f);
                    float x = 0.02f + (i - 4) * 0.026f;
                    s.Tube(white, 0.0052f, 6, On(x - 0.013f, y - 0.007f), On(x, y + 0.009f), On(x + 0.013f, y - 0.007f));
                }
            void Line(params Vector2[] path) => s.Tube(white, 0.0062f, 6, path.Select(p => jumper.Touch(V(p.x + 0.02f, p.y + 0.8f, 0.6f), Vector3.back) + V(0f, 0f, 0.002f)).ToArray());
            Line(H(-0.045f, 0.005f), H(0f, 0.008f), H(0.035f, 0.01f), H(0.05f, 0.032f), H(0.07f, 0.03f));
            foreach (float x in new[] { -0.043f, -0.03f, 0.022f, 0.034f }) Line(H(x, 0.004f), H(x + 0.004f * Mathf.Sin(x * 300f), -0.028f));
            Line(H(0.05f, 0.034f), H(0.043f, 0.05f), H(0.03f, 0.057f));
            Line(H(0.052f, 0.034f), H(0.057f, 0.05f), H(0.069f, 0.059f));

            var trousers = new Volume().Ball(who.Hips, V(0.15f, 0.09f, 0.13f));
            for (int i = 0; i < 2; i++) trousers.Limb(who.Thighs[i], who.Knees[i], 0.082f, 0.068f, 0.04f).Limb(who.Knees[i], Vector3.Lerp(who.Knees[i], who.Ankles[i], 0.62f), 0.068f, 0.062f, 0.02f);
            trousers.Cut(V(0f, 0.462f, -0.4f), V(0f, -1f, -0.02f), 0.004f);
            // The cut under the seat would also take the shins, so those come once more.
            trousers.Skin(s, pants, 0.024f);
            var shins = new Volume();
            for (int i = 0; i < 2; i++) shins.Limb(who.Knees[i] + V(0f, 0.004f, 0f), Vector3.Lerp(who.Knees[i], who.Ankles[i], 0.62f), 0.0665f, 0.062f, 0.005f);
            shins.Skin(s, pants, 0.024f);
            for (int i = 0; i < 2; i++)
            {
                Quaternion turn = Turn(0f, who.Feet[i], 0f);
                Vector3 at = who.Ankles[i];
                new Volume().Limb(V(0f, 0.17f, -0.012f), V(0f, 0f, 0f), 0.068f, 0.06f).Limb(V(0f, -0.03f, -0.025f), V(0f, -0.038f, 0.11f), 0.052f, 0.045f, 0.03f).Cut(V(0f, -0.066f, 0f), Vector3.down).Cut(V(0f, 0.19f, 0f), Vector3.up).Skin(s, boot, 0.019f, at, turn);
                for (int k = 0; k < 3; k++) s.Box(buckle, at + turn * V(0.02f, 0.13f - k * 0.058f, 0.058f - 0.002f * k + (k == 2 ? 0.02f : 0f)), V(0.034f, 0.008f, 0.007f), 0.004f, turn * Turn(k == 2 ? -50f : -4f, 0f, 0f), 2);
                // Never taken off, for they were rented.
                s.Box(Paint.Of("#1f6f86", 0.5f), at + turn * V(0f, -0.076f, 0.05f + 0.1f * i), V(0.041f, 0.0075f, 0.46f), 0.006f, turn, 2);
                s.Tube(Paint.Of("#1f6f86", 0.5f), 0.0085f, 8, at + turn * V(0f, -0.075f, 0.49f + 0.1f * i), at + turn * V(0f, -0.055f, 0.56f + 0.1f * i), at + turn * V(0f, 0.0f, 0.6f + 0.1f * i));
                s.Box(Iron, at + turn * V(0f, -0.062f, 0.135f), V(0.045f, 0.012f, 0.014f), 0.006f, turn, 2);
            }
        }, s =>
        {
            // Hat with a bobble.
            Quaternion tilt = Turn(-10f, 0f, 0f);
            HallFurniture.Round(s, wool, V(0f, 0.146f, -0.018f), tilt * Vector3.up, H(0.094f, 0f), H(0.094f, 0.03f), H(0.084f, 0.06f), H(0.058f, 0.09f), H(0f, 0.108f));
            HallFurniture.Round(s, white, V(0f, 0.146f, -0.018f), tilt * Vector3.up, H(0.09f, -0.012f), H(0.1f, -0.01f), H(0.1035f, 0.006f), H(0.1f, 0.024f), H(0.09f, 0.026f));
            var bobble = new Volume();
            for (int i = 0; i < 14; i++) bobble.Ball(Turn(i * 77f, i * 137f, 0f) * Vector3.forward * 0.017f, Vector3.one * 0.015f, 0.005f);
            bobble.Skin(s, white, 0.0075f, V(0f, 0.262f, -0.04f));
            // Goggles pushed up; the moustache is all he kept.
            Glasses(s, Paint.Of("#d3661f", 0.4f), Paint.Of("#2a4a5c", 0.95f), 0.166f, 0.083f, H(0.03f, 0.022f));
            foreach (float side in Sides) new Volume().Limb(V(side * 0.004f, 0.063f, 0.082f), V(side * 0.032f, 0.056f, 0.076f), 0.0105f, 0.008f).Limb(V(side * 0.032f, 0.056f, 0.076f), V(side * 0.05f, 0.063f, 0.06f), 0.008f, 0.003f, 0.006f).Skin(s, hair, 0.0062f);
        });
    }

    // Asked whether there was a pool.
    public static GameObject GuestInWater()
    {
        var who = new Sitter { Head = Turn(38f, -8f, 9f), JawOpen = 12f };
        (who.Elbows[0], who.Wrists[0]) = (V(-0.36f, 0.86f, -0.04f), V(-0.31f, 0.7f, 0.15f));
        (who.Elbows[1], who.Wrists[1]) = (V(0.39f, 0.82f, -0.02f), V(0.42f, 0.6f, 0.04f));
        Paint dark = Paint.Of("#23304a", 0.12f), light = Paint.Of("#cdc4a8", 0.12f), rubber = Paint.Of("#c23b32", 0.6f), rubberLight = Paint.Of("#ddd5bf", 0.6f), fin = Paint.Of("#2c7a50", 0.5f), mask = Paint.Of("#1b1d22", 0.5f);
        return Guest("Late guest in the water", OldBone, false, false, who, s =>
        {
            // Bathing suit in bands, made of slices of the same body.
            const int bands = 9;
            const float low = 0.468f, high = 1.0f;
            for (int i = 0; i < bands; i++)
            {
                float a = Mathf.Lerp(low, high, i / (float)bands), b = Mathf.Lerp(low, high, (i + 1f) / bands);
                Volume suit = Trunk(who, -0.004f);
                if (a > 0.86f) suit.CarveLimb(who.Neck + V(0f, -0.13f, 0.02f), who.Neck + V(0f, 0.08f, 0.02f), 0.05f, 0.07f, 0.01f);
                suit.Cut(V(0f, a, 0f), Vector3.down).Cut(V(0f, b, 0f), Vector3.up).Skin(s, i % 2 == 0 ? dark : light, 0.022f);
            }
            Shorts(s, who, dark, 0.4f, 0.082f);
            // The ring still has air. More than he does.
            const int parts = 12;
            Vector3 middle = V(0.015f, 0.735f, -0.02f);
            for (int i = 0; i < parts; i++)
                s.Sheet(i % 3 == 0 ? rubberLight : rubber, (r, c) =>
                {
                    float around = (i + r) / parts * 2f * Mathf.PI, own = c * 2f * Mathf.PI;
                    Vector3 way = V(Mathf.Cos(around), 0f, Mathf.Sin(around)), normal = way * Mathf.Cos(own) + Vector3.up * Mathf.Sin(own), tilt = V(0f, 0.12f * Mathf.Sin(around) * 0.2f, 0f);
                    return (middle + tilt + way * 0.232f + normal * 0.066f, normal);
                }, 6, 21);
            // With the head of a duck, looking the other way out of tact.
            Vector3 neck = middle + V(-0.05f, 0.05f, 0.24f);
            Paint duck = Paint.Of("#d9b63c", 0.6f);
            new Volume().Limb(neck, neck + V(-0.01f, 0.09f, 0.03f), 0.042f, 0.032f).Ball(neck + V(-0.012f, 0.13f, 0.035f), V(0.048f, 0.046f, 0.05f), 0.02f).Skin(s, duck, 0.0125f);
            Vector3 face = neck + V(-0.012f, 0.13f, 0.035f), look = V(-0.85f, -0.05f, 0.5f).normalized, right = Vector3.Cross(Vector3.up, look);
            new Volume().Ball(Vector3.zero, V(0.026f, 0.009f, 0.028f)).Skin(s, Paint.Of("#c9632a", 0.6f), 0.0075f, face + look * 0.057f + Vector3.down * 0.01f, Quaternion.LookRotation(look));
            foreach (float side in Sides) s.Lathe(Black, face + look * 0.034f + right * side * 0.03f + Vector3.up * 0.015f, look + right * side * 0.9f, 12, H(0.0085f, -0.002f), H(0.007f, 0.004f), H(0f, 0.006f));

            for (int i = 0; i < 2; i++)
            {
                Quaternion turn = Turn(0f, who.Feet[i], 0f);
                Vector3 at = who.Ankles[i];
                var shoe = new Volume().Limb(V(0f, -0.035f, -0.03f), V(0f, -0.042f, 0.07f), 0.042f, 0.04f);
                for (int k = 0; k < 5; k++) shoe.Limb(V((k - 2) * 0.014f, -0.052f, 0.08f), V((k - 2) * 0.037f, -0.066f, 0.31f), 0.015f, 0.008f, 0.022f);
                shoe.CarveLimb(V(0f, 0f, 0f), V(0f, 0.05f, -0.004f), 0.03f, 0.034f, 0.006f).Cut(V(0f, -0.08f, 0f), Vector3.down).Skin(s, fin, 0.016f, at, turn);
            }
        }, s =>
        {
            var frame = new Volume().Block(V(0f, 0.108f, 0.08f), V(0.068f, 0.036f, 0.018f), 0.017f).Limb(V(0f, 0.09f, 0.09f), V(0f, 0.078f, 0.1f), 0.014f, 0.013f, 0.012f).CarveBall(V(0f, 0.112f, 0.108f), V(0.056f, 0.027f, 0.02f), 0.005f);
            frame.Skin(s, mask, 0.008f);
            s.Box(Paint.Of("#6f8f92", 0.95f), V(0f, 0.112f, 0.0905f), V(0.053f, 0.0245f, 0.002f), 0.0015f, null, 1);
            foreach (float side in Sides) s.Tube(mask, 0.0065f, 7, V(side * 0.064f, 0.112f, 0.075f), V(side * 0.084f, 0.122f, 0.01f), V(side * 0.06f, 0.128f, -0.09f), V(0f, 0.13f, -0.113f));
            // It never came near water.
            s.Tube(rubber, 0.0105f, 10, V(0f, 0.034f, 0.088f), V(0.035f, 0.026f, 0.094f), V(0.07f, 0.045f, 0.07f), V(0.089f, 0.1f, 0.03f), V(0.094f, 0.2f, 0.005f), V(0.09f, 0.31f, -0.02f), V(0.075f, 0.345f, -0.022f));
            Ring(s, rubberLight, V(0.0945f, 0.26f, -0.008f), Turn(84f, 0f, 0f), 0.012f, 0.012f, 0.006f);
        });
    }

    // ---- The two friends, as they are found

    static Person Gone(Person friend, string name, string skin, float smile) => new Person
    {
        Role = friend.Role, Name = name, Tall = friend.Tall, Wide = friend.Wide, Arms = friend.Arms, Legs = friend.Legs, Head = friend.Head, EyeSize = friend.EyeSize, Nose = friend.Nose,
        Smile = smile, LidsOpen = -58f, Skin = Paint.Of(skin, 0.22f), Shirt = friend.Shirt.Times(0.62f), Pants = friend.Pants.Times(0.8f), Shoes = friend.Shoes.Times(0.7f), Hair = friend.Hair.Times(0.75f),
    };

    // Turns the joints of a finished prefab. Unlisted joints stay as they are.
    static GameObject Pose(GameObject prefab, Vector3 body, Quaternion lean, Quaternion head, params (string joint, Vector3 turn)[] turns)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        GameObject friend = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform Named(string name) => friend.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
            Named("Body").SetLocalPositionAndRotation(body, lean);
            Named("Head").localRotation = head;
            foreach ((string joint, Vector3 turn) in turns) Named(joint).localRotation = Quaternion.Euler(turn);
            return PrefabUtility.SaveAsPrefabAsset(friend, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(friend);
        }
    }

    public static GameObject BroChair()
    {
        var model = new Model("The bro's chair");
        model.Part("Chair", null, Vector3.zero, Chair(0.42f));
        return model.Save();
    }

    // Upright on his chair, at the same place and turn; hands on his knees, chin on his chest. Nobody hurt him that you can see.
    public static GameObject BroFound() => Pose(People.Build(Gone(People.Friends[3], "The bro found", "#9a9387", -0.5f)), V(0f, 0.5f, -0.05f), Turn(5f, 0f, -2f), Turn(33f, 7f, 5f),
        ("Upper leg L", V(-88f, 0f, -9f)), ("Upper leg R", V(-88f, 0f, 11f)), ("Lower leg L", V(86f, 0f, 0f)), ("Lower leg R", V(84f, 0f, 0f)), ("Foot L", V(0f, -9f, 0f)), ("Foot R", V(2f, 12f, 0f)),
        ("Upper arm L", V(-22f, 0f, -6f)), ("Upper arm R", V(-20f, 0f, 7f)), ("Lower arm L", V(-36f, 14f, 10f)), ("Lower arm R", V(-39f, -14f, -11f)), ("Hand L", V(-12f, 20f, 0f)), ("Hand R", V(-10f, -20f, 0f)));

    // On the floor with the back against a wall (at z -0.16), legs straight out, one hand on the camera.
    public static GameObject TouristFound() => Pose(People.Build(Gone(People.Friends[2], "The tourist found", "#94887a", -0.6f)), V(0f, 0.085f, 0f), Turn(-9f, 0f, 3f), Turn(26f, -14f, -19f),
        ("Upper leg L", V(-80f, -10f, 0f)), ("Upper leg R", V(-80f, 16f, 0f)), ("Lower leg L", V(3f, 0f, 0f)), ("Lower leg R", V(5f, 0f, 0f)), ("Foot L", V(-8f, -22f, 0f)), ("Foot R", V(-4f, 28f, 0f)),
        ("Upper arm L", V(9f, 0f, -14f)), ("Upper arm R", V(-22f, 0f, 9f)), ("Lower arm L", V(-9f, 0f, 6f)), ("Lower arm R", V(-74f, -38f, 0f)), ("Hand L", V(-60f, 0f, 0f)), ("Hand R", V(-8f, -14f, 0f)));
}
