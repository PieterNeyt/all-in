using System;
using System.Linq;
using UnityEngine;
using static RoomPlan;

// The bedroom, 12 x 10 x 6 m: far too high, and with one enormous bed. The pillow is still warm.
// Origin on the floor in the middle. The bed stands against the wall at +z, the way to the hall is opposite.
public static class Bedroom
{
    const float HalfX = 5.5f, HalfZ = 4.5f, Spring = 4.2f, High = 6f, Cut = 0.9f, PortZ = -0.55f, HallX = 0.5f;
    const float CasesTurn = 9f, ChairTurn = 114f, RugTurn = -7f, Ajar = 34f;
    const float BathRight = -2.6f, BathEnd = -2.5f, HalfWall = 1.2f, BathDoor = -3.6f, TileTop = 1.52f;
    static readonly Vector3 BedPlace = new Vector3(0f, 0f, 4.41f), WardrobePlace = new Vector3(4.15f, 0f, -4.4f), ChairPlace = new Vector3(-3.95f, 0f, 2.35f), TablePlace = new Vector3(-2f, 0f, 4.1f), FirePlace = new Vector3(HalfX, 0f, 2.55f),
        RugPlace = new Vector3(2.85f, 0f, 1.5f), ToiletPlace = new Vector3(-5.11f, 0f, -3.45f), BasinPlace = new Vector3(-3.9f, 0f, -4.48f), CasesPlace = new Vector3(2.65f, 0f, -4.1f), BooksPlace = new Vector3(-2.75f, 0f, 4.15f), LanternHook = new Vector3(2.4f, 5.5f, -1.3f), ShoePlace = new Vector3(0.55f, 0.03f, 1.72f);

    static Vector3 Beside(Vector3 place, float turn, Vector3 way) => place + Quaternion.Euler(0f, turn, 0f) * way;

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Bedroom",
        Size = new Vector3(12f, 6f, 10f),
        Ports = new[] { new Port("Previous", new Vector3(-6f, 0f, PortZ), -90f), new Port("Next", new Vector3(6f, 0f, PortZ), 90f), new Port("Hall", new Vector3(HallX, 0f, -5f), 180f) },
        Solid = new[]
        {
            new Box("Floor", new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 10f)),
            new Box("Back", new Vector3(0f, 3f, 4.73f), new Vector3(12f, 6f, 0.54f)),
            new Box("Back corner left", new Vector3(-5.23f, 3f, 4.23f), new Vector3(1.6f, 6f, 0.5f), new Vector3(0f, -45f, 0f)),
            new Box("Back corner right", new Vector3(5.23f, 3f, 4.23f), new Vector3(1.6f, 6f, 0.5f), new Vector3(0f, 45f, 0f)),
            new Box("Left, before the port", new Vector3(-5.73f, 3f, -3.525f), new Vector3(0.54f, 6f, 2.95f)),
            new Box("Left, past the port", new Vector3(-5.73f, 3f, 2.975f), new Vector3(0.54f, 6f, 4.05f)),
            new Box("Left, above the port", new Vector3(-5.73f, 4.9f, PortZ), new Vector3(0.54f, 2.2f, 3f)),
            new Box("Right, before the port", new Vector3(5.73f, 3f, -3.525f), new Vector3(0.54f, 6f, 2.95f)),
            new Box("Right, past the port", new Vector3(5.73f, 3f, 2.975f), new Vector3(0.54f, 6f, 4.05f)),
            new Box("Right, above the port", new Vector3(5.73f, 4.9f, PortZ), new Vector3(0.54f, 2.2f, 3f)),
            new Box("Front left", new Vector3(-3.5f, 3f, -4.73f), new Vector3(5f, 6f, 0.54f)),
            new Box("Front right", new Vector3(4f, 3f, -4.73f), new Vector3(4f, 6f, 0.54f)),
            new Box("Front, above the port", new Vector3(HallX, 4.9f, -4.73f), new Vector3(3f, 2.2f, 0.54f)),
            new Box("Pillar left", new Vector3(-5.42f, 2.1f, 1.4f), new Vector3(0.26f, 4.2f, 0.3f)),
            new Box("Pillar right", new Vector3(5.42f, 2.1f, 1.4f), new Vector3(0.26f, 4.2f, 0.3f)),
            new Box("Pillar right front", new Vector3(5.42f, 2.1f, BathEnd), new Vector3(0.26f, 4.2f, 0.3f)),
            new Box("Half wall", new Vector3(BathRight, 0.65f, -3.45f), new Vector3(0.24f, 1.3f, 2.1f)),
            new Box("Half wall end", new Vector3(-4.55f, 0.65f, BathEnd), new Vector3(1.9f, 1.3f, 0.24f)),
            new Box("Toilet", new Vector3(-5.1f, 0.42f, -3.45f), new Vector3(0.7f, 0.84f, 0.44f)),
            new Box("Basin", new Vector3(-3.9f, 0.45f, -4.2f), new Vector3(0.52f, 0.9f, 0.52f)),
            // Free below 0.45: here somebody lies, or looks underneath.
            new Box("Bed", new Vector3(0f, 0.66f, 2.91f), new Vector3(2.92f, 0.42f, 2.96f)),
            new Box("Bed head", new Vector3(0f, 1.2f, 4.32f), new Vector3(2.8f, 1.1f, 0.2f)),
            new Box("Post 1", new Vector3(-1.4f, 1.7f, 1.51f), new Vector3(0.18f, 3.4f, 0.18f)),
            new Box("Post 2", new Vector3(1.4f, 1.7f, 1.51f), new Vector3(0.18f, 3.4f, 0.18f)),
            new Box("Post 3", new Vector3(-1.4f, 1.7f, 4.31f), new Vector3(0.18f, 3.4f, 0.18f)),
            new Box("Post 4", new Vector3(1.4f, 1.7f, 4.31f), new Vector3(0.18f, 3.4f, 0.18f)),
            new Box("Wardrobe", new Vector3(4.15f, 1.45f, -4.12f), new Vector3(1.3f, 2.9f, 0.62f)),
            new Box("Wardrobe door", Beside(new Vector3(3.635f, 1.35f, -3.844f), -Ajar, new Vector3(0.256f, 0f, 0f)), new Vector3(0.54f, 2.3f, 0.06f), new Vector3(0f, -Ajar, 0f)),
            new Box("Chimney", new Vector3(5.18f, 2.1f, 2.55f), new Vector3(0.7f, 4.2f, 2f)),
            new Box("Hearth", new Vector3(4.6f, 0.02f, 2.55f), new Vector3(0.66f, 0.06f, 1.95f)),
            new Box("Table", new Vector3(-2f, 0.33f, 4.1f), new Vector3(0.46f, 0.66f, 0.46f)),
            new Box("Chair", ChairPlace + new Vector3(0f, 0.28f, 0f), new Vector3(0.48f, 0.56f, 0.48f), new Vector3(0f, ChairTurn, 0f)),
            new Box("Chair back", Beside(ChairPlace, ChairTurn, new Vector3(0f, 0.85f, -0.24f)), new Vector3(0.48f, 1.2f, 0.09f), new Vector3(0f, ChairTurn, 0f)),
            new Box("Old suitcases", CasesPlace + new Vector3(0f, 0.24f, 0f), new Vector3(0.78f, 0.48f, 0.5f), new Vector3(0f, CasesTurn, 0f)),
            new Box("Old books", BooksPlace + new Vector3(0f, 0.13f, 0f), new Vector3(0.28f, 0.26f, 0.32f)),
        },
        Lamps = new[]
        {
            // Stands in the window, so the bars and the branches fall across the floor and the bed.
            new Lamp("Moon", "#a9c4ff", new Vector3(-6.2f, 2.9f, 2.55f), 13f, 22f, true),
            new Lamp("Fire", "#ff8a3c", new Vector3(4.6f, 0.6f, 2.55f), 8f, 14f, true),
            new Lamp("Lantern", "#ffb27a", new Vector3(2.4f, 2f, -1.3f), 11f, 22f),
            new Lamp("Candle", "#ffb45e", new Vector3(-2f, 1.05f, 4.1f), 3f, 4f),
            new Lamp("Washing", "#d8e6b0", new Vector3(-3.9f, 2.1f, -4.1f), 6f, 9f),
            new Lamp("Fill", "#5a6a9c", new Vector3(0f, 4.6f, 0f), 11f, 0.8f),
        },
        // Turn: which way somebody looks there, or where the head points of somebody who lies down.
        Spots = new[]
        {
            new Spot("Warm pillow", new Vector3(-0.68f, 1f, 3.95f)),
            new Spot("Bed left", new Vector3(-0.68f, 0.9f, 3.1f)), new Spot("Bed right", new Vector3(0.68f, 0.9f, 3.1f)),
            new Spot("Under the bed", new Vector3(0f, 0.02f, 2.9f), 180f), new Spot("On the rug", new Vector3(2.85f, 0.04f, 1.6f)), new Spot("In the bathroom", new Vector3(-3.6f, 0.01f, -3.3f), -90f),
            new Spot("Rug corner", new Vector3(1.9f, 0f, 0.1f), 45f), new Spot("Toilet", new Vector3(-4.35f, 0f, -3.45f), -90f), new Spot("Wardrobe", new Vector3(3.9f, 0f, -2.95f), 180f), new Spot("Window", new Vector3(-4.9f, 0f, 2.1f), -90f),
            new Spot("Watch", new Vector3(-1.87f, 0.68f, 4.01f)), new Spot("Host", new Vector3(0.5f, 0f, -3f)),
        },
        Things = new[]
        {
            new Spot("Bedroom bed", BedPlace, 180f), new Spot("Bedroom wardrobe", WardrobePlace), new Spot("Bedroom chair", ChairPlace, ChairTurn), new Spot("Bedroom table", TablePlace), new Spot("Bedroom rug", RugPlace, RugTurn), new Spot("Bedroom shoe", ShoePlace, 215f), new Spot("Bedroom litter", Vector3.zero),
            new Spot("Toilet", ToiletPlace, 90f), 
            // Above the way out, so whoever lies in bed sees what time it is.
            new Spot("Clock", new Vector3(HallX, 4.95f, -4.485f)),
        },
    };

    // Turn the part "Corner" of the rug this far around its own x to look below it.
    public const float RugLift = 150f;

    // The first three are the colours of the castle outside, for stones that are really there.
    static readonly Paint Stone = Paint.Of("#7d7580", 0.12f), Pale = Paint.Of("#9a9196", 0.14f), Dark = Paint.Of("#544e5a", 0.12f), Mortar = Paint.Of("#38333d", 0.05f), Flag = Paint.Of("#625b5c", 0.25f), Glaze = Paint.Of("#aca48f", 0.65f), Slate = Paint.Of("#373d3c", 0.6f),
        Wood = Paint.Of("#432d20", 0.28f).With(Pattern.Wood, "#1d120c", 1f), Lying = Paint.Of("#432d20", 0.28f).With(Pattern.Wood, "#1d120c", -1f), Plank = Paint.Of("#4a3424", 0.12f).With(Pattern.Wood, "#24170f", -1f), Raw = Paint.Of("#a5855f", 0.1f),
        Hollow = Paint.Of("#0b0706", 0.1f), Soot = Paint.Of("#120f10", 0.05f), Red = Paint.Of("#7d1f2c", 0.2f).With(Pattern.Cloth, "#3a0c14", 1f), Faded = Paint.Of("#8a3a3c", 0.15f).With(Pattern.Cloth, "#4a1a20", 1f), Linen = Paint.Of("#c9c0ab", 0.1f).With(Pattern.Cloth, "#8d846f", 1f),
        Brass = Paint.Of("#87703f", 0.5f, 0.8f), OldGold = Paint.Of("#8a7040", 0.1f).With(Pattern.Cloth, "#4d3c20", 1f), Flame = Paint.Of("#ffb347", 0.3f, 0f, 4f), Dust = Paint.Of("#726b69", 0.02f), Night = Paint.Of("#1a2947", 0f, 0f, 0.8f), Stain = Paint.Of("#2e100c", 0.55f);

    static readonly float[] Sides = { -1f, 1f }, Ribs = { -4.36f, BathEnd, PortZ, 1.4f, 2.95f, 4.36f };
    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    public static GameObject[] Things() => new[]
    {
        Single("Bedroom bed", AddBed), Single("Bedroom wardrobe", m => AddWardrobe(m, m.Joint("Leaning", null, V(0f, -0.004f, 0f), Quaternion.Euler(0f, 0f, -1f)))), Single("Bedroom chair", m => m.Part("Chair", null, Vector3.zero, Chair())),
        Single("Bedroom table", m => m.Part("Table", null, Vector3.zero, Table())), Single("Bedroom rug", AddRug), Single("Bedroom shoe", m => m.Part("Shoe", null, Vector3.zero, Shoe())), Single("Bedroom litter", AddLitter),
    };

    static GameObject Single(string name, Action<Model> add)
    {
        random = new System.Random(3);
        var model = new Model(name);
        add(model);
        return model.Save();
    }

    public static GameObject Build() => Single(Plan.Name, model =>
    {
        model.Part("Floor", null, Vector3.zero, Floor());
        Dry(model, "Wall left", WallLeft());
        Dry(model, "Wall right", WallRight());
        Dry(model, "Wall front", WallFront());
        Dry(model, "Wall back", WallBack());
        Dry(model, "Vault", Vault());
        model.Part("Window", null, Vector3.zero, Window());
        model.Part("Window curtains", null, Vector3.zero, WindowCurtains());
        model.Part("Night", null, Vector3.zero, NightSky());
        model.Part("Fireplace", null, FirePlace, Fireplace(), Quaternion.Euler(0f, -90f, 0f));
        model.Part("Flames", null, FirePlace + V(-0.3f, 0.2f, 0f), Flames(), Quaternion.Euler(0f, -90f, 0f));
        model.Part("Lantern", null, LanternHook, HangingLantern(), Quaternion.Euler(0f, 20f, 0f));
        model.Part("Bathroom", null, Vector3.zero, Bathroom());
        model.Part("Dust", null, Vector3.zero, UnderTheBed());
        model.Part("Cobwebs", null, Vector3.zero, Cobwebs());
    });

    // ---- Tools

    // The shader lets moss grow on drawn masonry below 3.2 m of its own mesh. In here it is dry, so the mesh sits higher and its joint lower.
    static void Dry(Model model, string name, Sculpt s)
    {
        const float up = 3.3f;
        for (int i = 0; i < s.Count; i++) s.Points[i] += Vector3.up * up;
        model.Part(name, null, Vector3.down * up, s);
    }

    // A flat place to build on: u to the side, v up, d out of the surface.
    readonly struct Face
    {
        public readonly Vector3 Origin, Right, Up, Out;

        public Face(Vector3 origin, Vector3 right, Vector3 up, Vector3 outward)
        {
            (Origin, Right, Up, Out) = (origin, right, up, outward);
        }

        public Vector3 At(float u, float v, float d = 0f) => Origin + Right * u + Up * v + Out * d;
    }

    static readonly Face Front = new Face(new Vector3(0f, 0f, -HalfZ), Vector3.right, Vector3.up, Vector3.forward), Back = new Face(new Vector3(0f, 0f, HalfZ), Vector3.right, Vector3.up, Vector3.back),
        Left = new Face(new Vector3(-HalfX, 0f, 0f), Vector3.forward, Vector3.up, Vector3.right), Right = new Face(new Vector3(HalfX, 0f, 0f), Vector3.forward, Vector3.up, Vector3.left),
        Ground = new Face(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);

    // A pointed opening: straight up from low to the spring, then to the top. It leans a little to one side.
    readonly struct Arch
    {
        const float Bend = 1.9f;
        const int Fine = 14;
        public readonly float U, Half, Low, Spring, Top, Lean;

        public Arch(float u, float half, float low, float spring, float top, float lean = 0f)
        {
            (U, Half, Low, Spring, Top, Lean) = (u, half, low, spring, top, lean);
        }

        public float Reach => Half + Mathf.Abs(Lean) * (Spring - Low) + 0.01f;
        public float MiddleAt(float v) => U + Lean * (Mathf.Max(v, Low) - Low);
        public float HalfAt(float v) => Half * (1f - Mathf.Pow(Mathf.Clamp01((v - Spring) / (Top - Spring)), Bend));
        public float HeightAt(float across) => Mathf.Lerp(Spring, Top, Mathf.Pow(1f - Mathf.Clamp01(Mathf.Abs(across) / Half), 1f / Bend));
        public Arch Wider(float by) => new Arch(U, Half + by, Low, Spring, Top + by * 1.5f, Lean);

        // From 0 to 1 the straight side, from 1 to 2 the curve to the top.
        public Vector2 At(float side, float t)
        {
            float v = t < 1f ? Mathf.Lerp(Low, Spring, t) : Mathf.Lerp(Spring, Top, 1f - Mathf.Pow(2f - Mathf.Min(t, 2f), 1.4f));
            return new Vector2(MiddleAt(v) + side * HalfAt(v), v);
        }

        // One side, from the foot to the top.
        public Vector2[] Side(float side)
        {
            var points = new Vector2[Fine + 2];
            points[0] = At(side, 0f);
            for (int i = 0; i <= Fine; i++) points[i + 1] = At(side, 1f + i / (float)Fine);
            return points;
        }

        public Vector2[] Around() => Side(-1f).Concat(Side(1f).Reverse().Skip(1)).ToArray();
    }

    const float WindowStones = 0.16f;
    static readonly Arch WindowArch = new Arch(2.55f, 0.45f, 1f, 2.75f, 3.6f, 0.03f), FireArch = new Arch(0f, 0.55f, 0.08f, 0.56f, 1.02f), VaultArch = new Arch(0f, HalfX, 0f, Spring, High);

    static Arch Hole(float u) => new Arch(u, HoleWide / 2f, 0f, HoleHigh, HoleHigh + 0.0005f);

    static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross((corners[i] - corners[0]) * 100f, (corners[i + 1] - corners[0]) * 100f);
        if (normal.sqrMagnitude < 1e-8f) return;
        normal.Normalize();
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint);
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }

    static void Flat(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float d = 0f)
    {
        if (u1 - u0 > 0.0001f && v1 - v0 > 0.0001f) Flat(s, paint, f.Out, f.At(u0, v0, d), f.At(u1, v0, d), f.At(u1, v1, d), f.At(u0, v1, d));
    }

    // One hewn block with four corners, round edges and no back. Fine is how many times its front is divided, rough how far that front goes in and out.
    static void Hewn(Sculpt s, Paint paint, Face f, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float back, float front, float round, int fine, float rough)
    {
        Vector2[] outer = { a, b, c, d }, inner = new Vector2[4], away = new Vector2[4];
        Vector2 middle = (a + b + c + d) * 0.25f;
        for (int i = 0; i < 4; i++)
        {
            Vector2 before = outer[(i + 3) % 4] - outer[i], after = outer[(i + 1) % 4] - outer[i];
            inner[i] = outer[i] + (before.normalized + after.normalized) * Mathf.Min(round, 0.45f * Mathf.Min(before.magnitude, after.magnitude));
            away[i] = H(after.y, -after.x).normalized;
        }
        for (int i = 0; i < 4; i++)
        {
            int next = (i + 1) % 4;
            Vector3 side = f.Right * away[i].x + f.Up * away[i].y;
            if (side.sqrMagnitude < 0.5f) continue;
            int first = s.Count;
            foreach ((float deep, float slope) in new[] { (back, 0f), (front - round, 0f), (front - round * 0.62f, 0.383f), (front - round * 0.293f, 0.707f), (front - round * 0.076f, 0.924f), (front, 1f) })
            {
                float into = 1f - Mathf.Sqrt(1f - slope * slope);
                Vector2 from = Vector2.Lerp(outer[i], inner[i], into), to = Vector2.Lerp(outer[next], inner[next], into);
                Vector3 normal = (side * Mathf.Sqrt(1f - slope * slope) + f.Out * slope).normalized;
                s.Add(f.At(from.x, from.y, deep), normal, paint);
                s.Add(f.At(to.x, to.y, deep), normal, paint);
            }
            for (int k = 0; k < 5; k++)
            {
                s.Triangle(first + k * 2, first + k * 2 + 1, first + k * 2 + 3);
                s.Triangle(first + k * 2, first + k * 2 + 3, first + k * 2 + 2);
            }
        }
        float phase = middle.x * 17.3f + middle.y * 9.1f;
        Vector3 Point(float u, float v)
        {
            Vector2 p = Vector2.Lerp(Vector2.Lerp(inner[0], inner[1], u), Vector2.Lerp(inner[3], inner[2], u), v);
            float rim = Mathf.Clamp01(8f * Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)));
            return f.At(p.x, p.y, front + rough * rim * (Mathf.Sin(p.x * 19f + phase) * Mathf.Cos(p.y * 23f - phase) + 0.5f * Mathf.Sin(p.x * 41f - p.y * 37f + phase)));
        }
        int start = s.Count;
        for (int i = 0; i <= fine; i++)
            for (int k = 0; k <= fine; k++)
            {
                float u = i / (float)fine, v = k / (float)fine;
                Vector3 normal = f.Out;
                if (rough > 0f)
                {
                    normal = Vector3.Cross((Point(Mathf.Min(u + 0.04f, 1f), v) - Point(Mathf.Max(u - 0.04f, 0f), v)) * 100f, (Point(u, Mathf.Min(v + 0.04f, 1f)) - Point(u, Mathf.Max(v - 0.04f, 0f))) * 100f).normalized;
                    if (normal.sqrMagnitude < 0.5f) normal = f.Out;
                    if (Vector3.Dot(normal, f.Out) < 0f) normal = -normal;
                }
                s.Add(Point(u, v), normal, paint);
            }
        for (int i = 0; i < fine; i++)
            for (int k = 0; k < fine; k++)
            {
                int p = start + i * (fine + 1) + k, q = p + fine + 1;
                s.Triangle(p, q, q + 1);
                s.Triangle(p, q + 1, p + 1);
            }
    }

    // The corners of a stone in its cell, some further from the next one than others. Where the wall was kept, mortar fills the joints up to filled.
    static Vector2[] Settled(Sculpt s, Paint paint, Face f, float back, float filled, params Vector2[] cell)
    {
        Vector2 middle = (cell[0] + cell[1] + cell[2] + cell[3]) * 0.25f;
        Vector3 at = f.At(middle.x, middle.y);
        float worn = Stonework.Wear(at);
        if (worn < 0.72f) Flat(s, paint.Times(Mathf.Lerp(0.82f, 0.45f, worn / 0.72f)), f.Out, cell.Select(p => f.At(p.x, p.y, Mathf.Lerp(filled, back, worn * 0.6f))).ToArray());
        return cell.Select((p, i) =>
        {
            float away = 0.005f + 0.012f * worn * Stonework.Own(at, i) + (Stonework.Own(at, 4 + i) < 0.12f * worn ? 0.03f : 0f);
            return p + H(p.x < middle.x ? away : -away, p.y < middle.y ? away : -away);
        }).ToArray();
    }

    static void Hewn(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float back, float front, float round, int fine = 1, float rough = 0f) =>
        Hewn(s, paint, f, H(u0, v0), H(u1, v0), H(u1, v1), H(u0, v1), back, front, round, fine, rough);

    // Rows of real stones, each its own size and tint, that step aside for whatever is open. The openings go from left to right.
    static void Courses(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, int rows, int loose, params Arch[] open)
    {
        for (int r = 0; r < rows; r++)
        {
            // No two courses are equally high.
            float Level(int i) => Mathf.Lerp(v0, v1, i / (float)rows) + (i == 0 || i == rows ? 0f : (v1 - v0) / rows * 0.3f * (Stonework.Own(f.At(0f, i), 9) - 0.5f));
            float low = Level(r), high = Level(r + 1);
            void Row(Vector2 from, Vector2 to)
            {
                // From and to hold the ends at the bottom and at the top of the row.
                float wide = (to.x + to.y - from.x - from.y) / 2f;
                if (wide < 0.06f) return;
                int count = Mathf.Max(1, Mathf.RoundToInt(wide / 0.68f));
                float[] cuts = Enumerable.Range(0, count + 1).Select(i => i == 0 ? 0f : i == count ? 1f : (i + R(-0.25f, 0.25f) + (r % 2 == 0 ? 0.12f : -0.12f)) / count).ToArray();
                for (int i = 0; i < count; i++)
                {
                    float a = cuts[i], b = cuts[i + 1], front = R(0.026f, 0.044f);
                    if (random.Next(1000) < loose) front += R(0.03f, 0.05f);
                    Vector3 at = f.At(Mathf.Lerp(from.x, to.x, (a + b) / 2f), low);
                    Paint own = paint.Times(R(0.78f, 1.2f) * Mathf.Lerp(0.88f, 1.1f, Stonework.Field(at, 3f, 2)) * Mathf.Lerp(0.72f, 1f, low / (0.2f + Stonework.Field(at, 1.7f, 6))));
                    Vector2[] c = Settled(s, own, f, 0.006f, 0.022f, H(Mathf.Lerp(from.x, to.x, a), low), H(Mathf.Lerp(from.x, to.x, b), low), H(Mathf.Lerp(from.y, to.y, b), high), H(Mathf.Lerp(from.y, to.y, a), high));
                    Hewn(s, own, f, c[0], c[1], c[2], c[3], -0.005f, front, Mathf.Lerp(0.016f, 0.036f, Stonework.Own(at, 18) * Stonework.Wear(at)), 4, 0.0045f);
                }
            }
            Vector2 start = H(u0, u0);
            foreach (Arch arch in open)
            {
                if (high < arch.Low + 0.05f || low > arch.Top - 0.05f) continue;
                Row(start, H(arch.MiddleAt(low) - arch.HalfAt(low), arch.MiddleAt(high) - arch.HalfAt(high)));
                start = H(arch.MiddleAt(low) + arch.HalfAt(low), arch.MiddleAt(high) + arch.HalfAt(high));
            }
            Row(start, H(u1, u1));
        }
    }

    // The wall behind the stones with one arch in it, and the depth of the arch.
    static void Pierced(Sculpt s, Paint paint, Paint inside, Face f, float u0, float u1, float v1, Arch arch, float deep)
    {
        float left = arch.U - arch.Reach, right = arch.U + arch.Reach;
        Flat(s, paint, f, u0, left, 0f, v1);
        Flat(s, paint, f, right, u1, 0f, v1);
        Flat(s, paint, f, left, right, arch.Top, v1);
        Flat(s, paint, f, left, right, 0f, arch.Low);
        foreach (float side in Sides)
        {
            Vector2[] curve = arch.Side(side);
            float edge = side < 0f ? left : right;
            for (int i = 0; i < curve.Length - 1; i++)
            {
                Vector2 a = curve[i], b = curve[i + 1];
                Flat(s, paint, f.Out, f.At(edge, a.y), f.At(a.x, a.y), f.At(b.x, b.y), f.At(edge, b.y));
                Flat(s, inside, f.Right * -side - f.Up * (i == 0 ? 0f : 0.3f), f.At(a.x, a.y), f.At(b.x, b.y), f.At(b.x, b.y, -deep), f.At(a.x, a.y, -deep));
            }
        }
        if (arch.Low > 0f) Flat(s, inside, f.Up, f.At(arch.U - arch.Half, arch.Low), f.At(arch.U + arch.Half, arch.Low), f.At(arch.U + arch.Half, arch.Low, -deep), f.At(arch.U - arch.Half, arch.Low, -deep));
    }

    // The stones of the arch itself, with a round moulding along their outside.
    static void Voussoirs(Sculpt s, Paint paint, Face f, Arch arch, float wide, float front)
    {
        Arch outer = arch.Wider(wide);
        int straight = Mathf.Max(1, Mathf.RoundToInt((arch.Spring - arch.Low) / 0.3f)), curved = Mathf.RoundToInt((arch.Half + arch.Top - arch.Spring) / 0.2f);
        foreach (float side in Sides)
            for (int i = 0; i < straight + curved; i++)
            {
                float From(int k) => k <= straight ? k / (float)straight : 1f + (k - straight) / (float)curved;
                Vector2 a = arch.At(side, From(i)), b = outer.At(side, From(i)), c = outer.At(side, From(i + 1)), d = arch.At(side, From(i + 1));
                Vector2 gap = (d - a).normalized * 0.005f;
                (a, b, c, d) = (a + gap, b + gap, c - gap, d - gap);
                if (side < 0f) (a, b, c, d) = (b, a, d, c);
                Hewn(s, paint.Times(R(0.85f, 1.12f)), f, a, b, c, d, -0.02f, front + R(-0.008f, 0.008f), 0.02f, 3, 0.003f);
            }
        s.Tube(paint.Times(0.92f), outer.Wider(0.015f).Around().Select(p => f.At(p.x, p.y, front * 0.55f)).ToArray(), _ => 0.035f, 14);
    }

    // Turned on a lathe with a smooth curve through the given radius and height. Shape bends the radius: angle and height in, factor out.
    static void Turned(Sculpt s, Paint paint, Vector3 foot, Vector3 lean, int rows, int sides, Func<float, float, float> shape, params Vector2[] profile)
    {
        HallFurniture.Soft(s, paint, rows, sides + 1, (r, c) =>
        {
            float t = Mathf.Clamp01(r) * (profile.Length - 1), angle = c * 2f * Mathf.PI;
            int i = Mathf.Min((int)t, profile.Length - 2);
            t -= i;
            Vector2 before = profile[Mathf.Max(i - 1, 0)], from = profile[i], to = profile[i + 1], after = profile[Mathf.Min(i + 2, profile.Length - 1)];
            Vector2 p = (from * 2f + (to - before) * t + (before * 2f - from * 5f + to * 4f - after) * (t * t) + (from * 3f - before - to * 3f + after) * (t * t * t)) * 0.5f;
            float radius = Mathf.Max(p.x, 0.0004f) * shape(angle, p.y);
            return foot + lean * p.y + V(Mathf.Cos(angle) * radius, p.y, Mathf.Sin(angle) * radius);
        }, (r, c) => 1f);
    }

    static void Turned(Sculpt s, Paint paint, Vector3 foot, int rows, int sides, params Vector2[] profile) => Turned(s, paint, foot, Vector3.zero, rows, sides, (angle, y) => 1f, profile);

    // A dark zigzag, just off the surface.
    static void Crack(Sculpt s, Face f, Vector2 from, Vector2 to, float wide)
    {
        const int pieces = 11;
        Vector2 along = to - from, across = H(-along.y, along.x).normalized, last = from;
        for (int i = 1; i <= pieces; i++)
        {
            Vector2 next = from + along * (i / (float)pieces) + across * (i < pieces ? R(-0.07f, 0.07f) * along.magnitude : 0f);
            Vector2 a = across * (wide * (1f - (i - 1f) / pieces)), b = across * (wide * (1f - i / (float)pieces));
            Flat(s, Castle.Shadow, f.Out, f.At(last.x - a.x, last.y - a.y, 0.0115f), f.At(last.x + a.x, last.y + a.y, 0.0115f), f.At(next.x + b.x, next.y + b.y, 0.0115f), f.At(next.x - b.x, next.y - b.y, 0.0115f));
            last = next;
        }
    }

    // Burnt down on one side, with what ran over the edge.
    static void CandleOn(Sculpt s, Vector3 at, float high, float thick)
    {
        Turned(s, Castle.Wax, at, Vector3.zero, 22, 24, (angle, y) => 1f + 0.06f * Mathf.Sin(angle * 3f + high * 40f) * (1f - y / high), H(thick * 1.8f, 0f), H(thick * 1.25f, 0.014f), H(thick * 1.02f, high * 0.3f), H(thick, high * 0.8f), H(thick * 0.94f, high), H(thick * 0.6f, high - 0.006f), H(0f, high - 0.008f));
        for (int i = 0; i < 3; i++)
        {
            float angle = i * 2.3f + high * 30f, end = high * (0.35f + 0.17f * i);
            Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * thick;
            s.Tube(Castle.Wax, new[] { at + way * 0.94f + Vector3.up * (high - 0.004f), at + way * 1.02f + Vector3.up * ((high + end) / 2f), at + way * 1.05f + Vector3.up * end }, t => 0.003f + 0.004f * t, 8);
        }
        s.Tube(Soot, 0.0018f, 6, at + Vector3.up * (high - 0.012f), at + V(0.002f, high + 0.012f, 0f));
        Turned(s, Flame, at + Vector3.up * (high + 0.005f), 12, 14, H(0f, 0f), H(0.009f, 0.012f), H(0.0115f, 0.026f), H(0.006f, 0.05f), H(0f, 0.074f));
    }

    // Spokes from the hub to the anchors with rings between them, here and there torn.
    static void Web(Sculpt s, Vector3 hub, int rings, float thick, params Vector3[] anchors)
    {
        foreach (Vector3 anchor in anchors) HallFurniture.Thread(s, hub, anchor, 0.008f, thick * 1.2f, 4);
        for (int i = 0; i < anchors.Length; i++)
            for (int ring = 1; ring <= rings; ring++)
                if ((i * 5 + ring * 3) % 11 != 0) HallFurniture.Thread(s, Vector3.Lerp(hub, anchors[i], ring / (rings + 1.4f)), Vector3.Lerp(hub, anchors[(i + 1) % anchors.Length], ring / (rings + 1.4f)), 0.004f * ring, thick, 4);
    }

    // ---- The room

    static Sculpt Floor()
    {
        var s = new Sculpt();
        Flat(s, Mortar.Times(0.6f), Ground, -HalfX - WallThick, HalfX + WallThick, -HalfZ - WallThick, HalfZ, -0.02f);
        void Flags(float x0, float x1, float z0, float z1, int rows)
        {
            for (int r = 0; r < rows; r++)
                for (float x = x0, next; x < x1 - 0.01f; x = next)
                {
                    next = x + R(0.8f, 1.3f);
                    if (next > x1 - 0.5f) next = x1;
                    float low = Mathf.Lerp(z0, z1, r / (float)rows), high = Mathf.Lerp(z0, z1, (r + 1f) / rows);
                    Vector3 at = V((x + next) / 2f, 0f, low);
                    // Dirty along the walls, paler where they walk.
                    float inside = Mathf.Min(HalfX - Mathf.Abs(at.x), HalfZ - Mathf.Abs(at.z));
                    Paint own = Flag.Times(R(0.78f, 1.12f) * Mathf.Lerp(0.9f, 1.1f, Stonework.Field(at, 2.6f, 2)) * Mathf.Lerp(0.72f, 1f, inside / 1.1f));
                    Vector2[] c = Settled(s, own, Ground, -0.016f, -0.007f, H(x, low), H(next, low), H(next, high), H(x, high));
                    Hewn(s, own, Ground, c[0], c[1], c[2], c[3], -0.025f, R(-0.002f, 0.003f), Mathf.Lerp(0.012f, 0.026f, Stonework.Wear(at)), 6, 0.002f);
                }
        }
        Flags(BathRight, HalfX, -HalfZ, BathEnd, 3);
        Flags(-HalfX, HalfX, BathEnd, HalfZ, 10);
        // Up to the outer face where the ways through are.
        foreach (float side in Sides) Flags(Mathf.Min(side * HalfX, side * (HalfX + WallThick)), Mathf.Max(side * HalfX, side * (HalfX + WallThick)), PortZ - HoleWide / 2f, PortZ + HoleWide / 2f, 3);
        Flags(HallX - HoleWide / 2f, HallX + HoleWide / 2f, -HalfZ - WallThick, -HalfZ, 1);

        const int across = 13, along = 9;
        float wide = (BathRight + HalfX) / across, deep = (BathEnd + HalfZ) / along;
        for (int i = 0; i < across; i++)
            for (int k = 0; k < along; k++) Hewn(s, ((i + k) % 2 == 0 ? Glaze : Slate).Times(R(0.75f, 1.05f)), Ground, -HalfX + i * wide + 0.002f, -HalfX + (i + 1) * wide - 0.002f, -HalfZ + k * deep + 0.002f, -HalfZ + (k + 1) * deep - 0.002f, -0.025f, R(-0.003f, 0.003f), 0.007f);
        Hewn(s, Pale, Ground, BathDoor, BathRight, BathEnd - 0.09f, BathEnd + 0.09f, -0.01f, 0.018f, 0.012f, 8, 0.002f);
        return s;
    }

    static void Foot(Sculpt s, Face f, float from, float to)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt((to - from) / 0.95f));
        for (int i = 0; i < count; i++) Hewn(s, Dark.Times(R(0.88f, 1.12f)), f, Mathf.Lerp(from, to, i / (float)count) + 0.004f, Mathf.Lerp(from, to, (i + 1f) / count) - 0.004f, -0.01f, 0.24f, 0f, R(0.075f, 0.085f), 0.03f, 5, 0.003f);
    }

    // The edge on which the vault rests, never quite straight.
    static void Edge(Sculpt s, Face f, float from, float to)
    {
        int pieces = Mathf.CeilToInt((to - from) / 0.25f);
        foreach ((float v, float d, float thick) in new[] { (0f, 0.03f, 0.085f), (-0.11f, 0.025f, 0.04f), (0.09f, 0.01f, 0.04f) })
            s.Tube(Pale.Times(0.95f), Enumerable.Range(0, pieces + 1).Select(i => f.At(Mathf.Lerp(from, to, i / (float)pieces), Spring + v + 0.014f * Mathf.Sin(i * 0.65f + from), d)).ToArray(), _ => thick, 14);
    }

    // Three steps and a drop, below a rib.
    static void Bracket(Sculpt s, Face f, float u)
    {
        for (int i = 0; i < 3; i++) s.Box(Pale.Times(R(0.9f, 1.05f)), f.At(u, Spring - 0.42f + i * 0.15f, 0.05f + i * 0.026f), V(0.07f + i * 0.035f, 0.072f, 0.1f + i * 0.036f), 0.024f, null, 3);
    }

    static void Pillar(Sculpt s, Face f, float u)
    {
        const int stones = 7;
        s.Box(Dark, f.At(u, 0.14f, 0.06f), V(0.13f, 0.14f, 0.18f), 0.03f, null, 3);
        for (int i = 0; i < stones; i++) s.Box(Pale.Times(R(0.82f, 1.08f)), f.At(u + R(-0.006f, 0.006f), Mathf.Lerp(0.28f, Spring - 0.5f, (i + 0.5f) / stones), 0.045f + R(-0.004f, 0.004f)), V(0.09f, (Spring - 0.78f) / stones / 2f - 0.004f, 0.13f), 0.022f, null, 2);
        s.Tube(Pale, 0.025f, 12, f.At(u - 0.13f, 0.31f, 0.12f), f.At(u + 0.13f, 0.31f, 0.12f));
        Bracket(s, f, u);
    }

    // What stands above the edge at the ends of the vault. Here the shader draws the stones.
    static void Gable(Sculpt s, Face f, float u0, float u1)
    {
        const int strips = 48;
        for (int i = 0; i < strips; i++)
        {
            float a = Mathf.Lerp(u0, u1, i / (float)strips), b = Mathf.Lerp(u0, u1, (i + 1f) / strips);
            Flat(s, Castle.Stone, f.Out, f.At(a, Spring), f.At(b, Spring), f.At(b, VaultArch.HeightAt(f.At(b, 0f).x) + 0.03f), f.At(a, VaultArch.HeightAt(f.At(a, 0f).x) + 0.03f));
        }
    }

    static Arch Tiled(float u0, float u1) => new Arch((u0 + u1) / 2f, (u1 - u0) / 2f, 0f, TileTop, TileTop + 0.0005f);

    static Sculpt WallLeft()
    {
        var s = new Sculpt();
        Pierced(s, Mortar, Castle.Dark, Left, -HalfZ, 1.4f, Spring, Hole(PortZ), WallThick);
        Pierced(s, Mortar, Castle.Dark, Left, 1.4f, HalfZ - Cut, Spring, WindowArch, WallThick);
        Courses(s, Stone, Left, -HalfZ, HalfZ - Cut, 0f, HoleHigh, 10, 50, Tiled(-HalfZ, BathEnd - 0.09f), Hole(PortZ), WindowArch.Wider(WindowStones));
        Courses(s, Stone, Left, -HalfZ, HalfZ - Cut, HoleHigh, Spring, 1, 0);
        Edge(s, Left, -HalfZ, HalfZ - Cut);
        Pillar(s, Left, 1.4f);
        Bracket(s, Left, -4.3f);
        Bracket(s, Left, BathEnd);
        Foot(s, Left, BathEnd + 0.1f, PortZ - HoleWide / 2f);
        Foot(s, Left, PortZ + HoleWide / 2f, 1.26f);
        Foot(s, Left, 1.54f, HalfZ - Cut);
        return s;
    }

    static Sculpt WallRight()
    {
        var s = new Sculpt();
        Pierced(s, Mortar, Castle.Dark, Right, -HalfZ, HalfZ - Cut, Spring, Hole(PortZ), WallThick);
        Courses(s, Stone, Right, -HalfZ, HalfZ - Cut, 0f, HoleHigh, 10, 50, Hole(PortZ));
        Courses(s, Stone, Right, -HalfZ, HalfZ - Cut, HoleHigh, Spring, 1, 0);
        Edge(s, Right, -HalfZ, HalfZ - Cut);
        Pillar(s, Right, 1.4f);
        Pillar(s, Right, BathEnd);
        Bracket(s, Right, -4.3f);
        Foot(s, Right, -HalfZ, BathEnd - 0.14f);
        Foot(s, Right, BathEnd + 0.14f, PortZ - HoleWide / 2f);
        Foot(s, Right, PortZ + HoleWide / 2f, 1.26f);
        return s;
    }

    static Sculpt WallFront()
    {
        var s = new Sculpt();
        Pierced(s, Mortar, Castle.Dark, Front, -HalfX, HalfX, Spring, Hole(HallX), WallThick);
        Courses(s, Stone, Front, -HalfX, HalfX, 0f, HoleHigh, 10, 40, Tiled(-HalfX, BathRight - 0.09f), Hole(HallX));
        Courses(s, Stone, Front, -HalfX, HalfX, HoleHigh, Spring, 1, 0);
        Gable(s, Front, -HalfX, HalfX);
        Edge(s, Front, -HalfX, HalfX);
        Foot(s, Front, BathRight + 0.1f, HallX - HoleWide / 2f);
        Foot(s, Front, HallX + HoleWide / 2f, HalfX - 0.08f);
        return s;
    }

    // With its two corners cut off.
    static Sculpt WallBack()
    {
        var s = new Sculpt();
        float half = HalfX - Cut, slant = Cut * Mathf.Sqrt(2f), d = Mathf.Sqrt(0.5f);
        Face left = new Face(V(-HalfX, 0f, HalfZ - Cut), V(d, 0f, d), Vector3.up, V(d, 0f, -d)), right = new Face(V(half, 0f, HalfZ), V(d, 0f, -d), Vector3.up, V(-d, 0f, -d));
        foreach ((Face f, float from, float to) in new[] { (Back, -half, half), (left, 0f, slant), (right, 0f, slant) })
        {
            Flat(s, Mortar, f, from, to, 0f, Spring);
            Courses(s, Stone, f, from, to, 0f, HoleHigh, 10, 40);
            Courses(s, Stone, f, from, to, HoleHigh, Spring, 1, 0);
            Gable(s, f, from, to);
            Edge(s, f, from, to);
            Foot(s, f, from, to);
        }
        Crack(s, Back, H(1.5f, 5.3f), H(2.35f, 4.31f), 0.018f);
        return s;
    }

    static Vector3 OnVault(float t, float z)
    {
        float x = -HalfX * Mathf.Cos(t * Mathf.PI);
        return V(x, VaultArch.HeightAt(x), z);
    }

    static Sculpt Vault()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
            HallFurniture.Soft(s, Castle.Dark.Times(1.2f), 9, 49, (r, c) =>
            {
                Vector3 p = OnVault(Mathf.Lerp(0.003f, 0.5f, side > 0f ? c : 1f - c), (2f * Mathf.Clamp01(r) - 1f) * HalfZ);
                return V(side < 0f ? p.x : -p.x, p.y, p.z);
            }, (r, c) => 1f);
        foreach (float z in Ribs)
        {
            // None of them stands quite straight.
            float bend = Mathf.Abs(z) > 4f ? 0f : R(-0.09f, 0.09f);
            foreach ((float away, float down, float thick) in new[] { (0f, 0.04f, 0.095f), (-0.105f, 0f, 0.05f), (0.105f, 0f, 0.05f) })
                s.Tube(Pale, Enumerable.Range(0, 57).Select(i => OnVault(i / 56f, z + away + bend * Mathf.Sin(i * Mathf.PI / 28f)) + V(0f, -down, 0f)).ToArray(), _ => thick, away == 0f ? 16 : 10);
        }
        foreach ((float away, float down, float thick) in new[] { (0f, 0.1f, 0.085f), (-0.1f, 0.09f, 0.045f), (0.1f, 0.09f, 0.045f) })
            s.Tube(Pale, Enumerable.Range(0, 37).Select(i => V(away + 0.03f * Mathf.Sin(i * 0.9f), High - down, -HalfZ + i * 0.25f)).ToArray(), _ => thick, 14);
        // Where they meet hangs a carved stone, a flower of twelve leaves.
        for (int i = 1; i < Ribs.Length - 1; i++) Turned(s, Pale.Times(1.05f), V(0f, High - 0.42f, Ribs[i]), Vector3.zero, 18, 60, (angle, y) => 1f + 0.09f * Mathf.Cos(angle * 12f) * Mathf.Clamp01(y * 14f), H(0f, 0f), H(0.04f, 0.01f), H(0.06f, 0.05f), H(0.11f, 0.08f), H(0.19f, 0.14f), H(0.215f, 0.2f), H(0.2f, 0.28f), H(0.19f, 0.36f));
        return s;
    }

    static Sculpt Window()
    {
        const float deep = -0.25f;
        var s = new Sculpt();
        Vector3 At(float across, float v, float d) => Left.At(WindowArch.MiddleAt(v) + across * WindowArch.HalfAt(v), v, d);
        Voussoirs(s, Pale, Left, WindowArch, WindowStones, 0.09f);
        Hewn(s, Pale, Left, WindowArch.U - 0.66f, WindowArch.U + 0.66f, WindowArch.Low - 0.15f, WindowArch.Low + 0.012f, -0.02f, 0.2f, 0.03f, 8, 0.003f);
        Hewn(s, Pale.Times(0.9f), Left, WindowArch.U - 0.56f, WindowArch.U + 0.56f, WindowArch.Low - 0.25f, WindowArch.Low - 0.14f, -0.02f, 0.12f, 0.03f, 6, 0.002f);
        // No glass: the moon needs to get in, and the bars draw on the floor.
        foreach (float across in new[] { -0.4f, 0f, 0.4f }) s.Tube(Castle.Iron, 0.015f, 12, At(across, WindowArch.Low, deep), At(across, 2f, deep), At(across, WindowArch.Spring, deep), At(across * 0.9f, WindowArch.Top - 0.02f - Mathf.Abs(across) * 0.35f, deep));
        for (int i = 1; i < 7; i++)
        {
            float v = Mathf.Lerp(WindowArch.Low, WindowArch.Top, i / 7.2f), bent = i == 3 ? 0.05f : 0f;
            s.Tube(Castle.Iron, 0.011f, 12, At(-1f, v, deep), At(0f, v + bent * 0.3f, deep), At(1f, v + bent, deep));
            s.Lathe(Castle.Iron, At(0f, v + bent * 0.3f - 0.02f, deep), Vector3.up, 16, H(0.015f, 0f), H(0.026f, 0.01f), H(0.026f, 0.03f), H(0.015f, 0.04f));
        }
        return s;
    }

    // Folds that are narrow above, swing below, and gather where the cord holds them.
    static Sculpt WindowCurtains()
    {
        const float top = 3.8f, tie = 1.45f, wide = 0.98f;
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float Fold(float q, float y) => 0.7f * Mathf.Sin(q * 38f + 0.7f * Mathf.Sin(y * 1.7f)) + 0.35f * Mathf.Sin(q * 61f + y * 1.1f) + 0.12f * Mathf.Sin(q * 97f - y * 3f);
            HallFurniture.Soft(s, Red, 97, 57, (r, c) =>
            {
                float q = side > 0f ? r : 1f - r, y = Mathf.Lerp(0.03f, top, c), waist = Mathf.Exp(-Mathf.Pow((y - tie) / 0.42f, 2f));
                float sag = 0.04f * Mathf.Sin(q * 3.1f) * Mathf.Exp(-Mathf.Pow((y - tie - 0.4f) / 0.25f, 2f));
                return Left.At(WindowArch.U + side * (wide - 0.04f * waist - q * Mathf.Lerp(0.52f, 0.15f, waist)), y, 0.24f + (0.045f - 0.018f * waist) * Fold(q, y) + 0.02f * waist + sag);
            }, (r, c) => 0.84f + 0.24f * Fold(side > 0f ? r : 1f - r, Mathf.Lerp(0.03f, top, c)));
            s.Tube(OldGold, new[] { (0.01f, 0.06f, 0.05f), (0f, 0.02f, 0.22f), (-0.06f, 0f, 0.31f), (-0.13f, 0f, 0.32f), (-0.2f, 0.01f, 0.28f), (-0.22f, 0.03f, 0.18f) }.Select(p => Left.At(WindowArch.U + side * (wide + p.Item1), tie + p.Item2, p.Item3)).ToArray(), _ => 0.015f, 12);
            for (int i = 0; i < 7; i++)
            {
                Vector3 middle = Left.At(WindowArch.U + side * (0.5f + i * 0.075f), top + 0.01f, 0.24f);
                s.Tube(Castle.Iron, Enumerable.Range(0, 15).Select(k => middle + V(Mathf.Cos(k * Mathf.PI / 7f), Mathf.Sin(k * Mathf.PI / 7f), 0f) * 0.03f).ToArray(), _ => 0.005f, 8);
            }
            s.Lathe(Castle.Iron, Left.At(WindowArch.U + side * 1.04f, top + 0.012f, 0.24f), Vector3.forward * side, 24, H(0.018f, 0f), H(0.029f, 0.008f), H(0.022f, 0.018f), H(0.037f, 0.035f), H(0.039f, 0.05f), H(0.028f, 0.075f), H(0.011f, 0.1f), H(0f, 0.12f));
            s.Tube(Castle.Iron, 0.012f, 12, Left.At(WindowArch.U + side * 1.01f, top - 0.05f, 0.03f), Left.At(WindowArch.U + side * 1.01f, top - 0.04f, 0.17f), Left.At(WindowArch.U + side * 1.01f, top + 0.01f, 0.24f));
        }
        s.Tube(Castle.Iron, 0.018f, 16, Left.At(WindowArch.U - 1.05f, top + 0.02f, 0.24f), Left.At(WindowArch.U + 1.05f, top, 0.24f));
        return s;
    }

    // The room wanders through the castle, so it brings its own piece of night, right outside the window.
    static Sculpt NightSky()
    {
        var s = new Sculpt();
        var sky = new Face(V(-HalfX - 0.95f, 0f, 0f), Vector3.forward, Vector3.up, Vector3.right);
        Flat(s, Night, sky, 1.5f, 3.9f, -0.2f, 5.6f);
        s.Lathe(Paint.Of("#dfe8ff", 0f, 0f, 1.7f), sky.At(2.72f, 2.95f, 0.02f), Vector3.right, 48, H(0.17f, 0f), H(0f, 0.01f));
        void Branch(Vector3 from, Vector3 way, float thick, int more)
        {
            Vector3 to = from + way;
            s.Tube(Castle.Shadow, new[] { from, (from + to) / 2f + V(0f, 0.015f, 0.015f), to }, t => thick * (1f - 0.35f * t), 7);
            if (more == 0) return;
            foreach (float turn in new[] { -34f, 24f }) Branch(to, Quaternion.Euler(turn + more * 5f, 0f, 0f) * way * 0.74f, thick * 0.6f, more - 1);
        }
        Branch(sky.At(2.3f, 0.5f, 0.3f), V(0f, 0.75f, 0.06f), 0.04f, 4);
        return s;
    }

    // Looks along +z with its back against the wall.
    static Sculpt Fireplace()
    {
        const float half = 0.95f, front = 0.55f, mantel = 1.55f, stones = 0.17f;
        var s = new Sculpt();
        var f = new Face(V(0f, 0f, front), Vector3.right, Vector3.up, Vector3.forward);
        Pierced(s, Mortar, Soot.Times(1.6f), f, -half, half, mantel, FireArch, 0.45f);
        Flat(s, Soot, f, -0.6f, 0.6f, 0.05f, 1.3f, -0.45f);
        Courses(s, Stone, f, -half - 0.03f, half + 0.03f, 0f, mantel, 5, 0, FireArch.Wider(stones));
        Voussoirs(s, Pale, f, FireArch, stones, 0.08f);
        foreach (float side in Sides)
        {
            var flank = new Face(V(side * half, 0f, 0f), Vector3.forward, Vector3.up, Vector3.right * side);
            Flat(s, Mortar, flank, 0f, front, 0f, mantel);
            Courses(s, Stone, flank, 0f, front + 0.02f, 0f, mantel, 5, 0);
        }
        s.Box(Pale.Times(0.9f), V(0f, mantel + 0.025f, 0.35f), V(1.04f, 0.04f, 0.33f), 0.03f, null, 4);
        s.Box(Pale, V(0.01f, mantel + 0.1f, 0.37f), V(1.12f, 0.045f, 0.37f), 0.025f, Quaternion.Euler(0f, 0f, 0.5f), 4);

        // The hood: rows of stone that get narrower, up to the edge of the vault.
        const int rows = 8;
        float low = mantel + 0.14f, top = Spring + 0.05f;
        Vector2 Size(float t) => Vector2.Lerp(H(0.86f, 0.5f), H(0.5f, 0.4f), t);
        for (int i = 0; i < rows; i++)
        {
            float a = i / (float)rows, b = (i + 1f) / rows, y0 = Mathf.Lerp(low, top, a), y1 = Mathf.Lerp(low, top, b), lean0 = 0.08f * a, lean1 = 0.08f * b;
            Vector2 p = Size(a), q = Size(b);
            // The front leans back a little: every row starts where the last one ended.
            var row = new Face(V(0f, y0, p.y), Vector3.right, V(0f, y1 - y0, q.y - p.y).normalized, V(0f, p.y - q.y, y1 - y0).normalized);
            float high = V(0f, y1 - y0, q.y - p.y).magnitude;
            Flat(s, Mortar, row.Out, row.At(lean0 - p.x, 0f), row.At(lean0 + p.x, 0f), row.At(lean1 + q.x, high), row.At(lean1 - q.x, high));
            int count = i < 4 ? 3 - i % 2 : 2 - i % 2;
            float[] cuts = Enumerable.Range(0, count + 1).Select(k => k == 0 ? 0f : k == count ? 1f : (k + R(-0.15f, 0.15f)) / count).ToArray();
            for (int k = 0; k < count; k++)
                Hewn(s, Stone.Times(R(0.78f, 1.2f)), row, H(lean0 + Mathf.Lerp(-p.x, p.x, cuts[k]) + 0.006f, 0.006f), H(lean0 + Mathf.Lerp(-p.x, p.x, cuts[k + 1]) - 0.006f, 0.006f), H(lean1 + Mathf.Lerp(-q.x, q.x, cuts[k + 1]) - 0.006f, high - 0.006f), H(lean1 + Mathf.Lerp(-q.x, q.x, cuts[k]) + 0.006f, high - 0.006f), -0.005f, R(0.026f, 0.04f), 0.022f, 5, 0.0045f);
            foreach (float side in Sides)
            {
                Vector3 up = V(lean1 - lean0 + side * (q.x - p.x), y1 - y0, 0f);
                var flank = new Face(V(lean0 + side * p.x, y0, 0f), Vector3.forward, up.normalized, V(side * up.y, -side * up.x, 0f).normalized);
                Flat(s, Mortar, flank.Out, flank.At(0f, 0f), flank.At(p.y, 0f), flank.At(q.y, up.magnitude), flank.At(0f, up.magnitude));
                Hewn(s, Stone.Times(R(0.78f, 1.2f)), flank, H(0f, 0.006f), H(p.y - 0.004f, 0.006f), H(q.y - 0.004f, up.magnitude - 0.006f), H(0f, up.magnitude - 0.006f), -0.005f, R(0.026f, 0.04f), 0.022f, 4, 0.0045f);
            }
        }
        s.Box(Pale, V(0.08f, top + 0.03f, 0.2f), V(0.6f, 0.05f, 0.27f), 0.025f, null, 3);
        for (int i = 0; i < 3; i++) Hewn(s, Dark.Times(R(0.9f, 1.1f)), Ground, -0.98f + i * 0.655f, -0.98f + (i + 1) * 0.65f, 0.51f, 1.2f, -0.02f, 0.05f + R(-0.003f, 0.004f), 0.022f, 6, 0.003f);

        foreach (float y in new[] { 0.17f, 0.27f }) s.Tube(Castle.Iron, 0.013f, 12, V(-0.4f, y, 0.44f), V(0f, y - 0.006f, 0.442f), V(0.4f, y, 0.44f));
        for (int i = 0; i < 7; i++)
        {
            float x = -0.36f + i * 0.12f;
            s.Tube(Castle.Iron, 0.009f, 10, V(x, 0.075f, 0.44f), V(x, 0.3f, 0.445f), V(x + (i == 4 ? 0.03f : 0f), 0.34f, 0.46f));
        }
        Paint bark = Paint.Of("#2b1c14", 0.1f), cut = Paint.Of("#6d4d33", 0.1f), ember = Paint.Of("#ff5a1c", 0.1f, 0f, 2.6f);
        foreach ((Vector3 from, Vector3 to, float thick) in new[] { (V(-0.31f, 0.14f, 0.21f), V(0.28f, 0.15f, 0.24f), 0.055f), (V(-0.26f, 0.14f, 0.34f), V(0.32f, 0.15f, 0.33f), 0.05f), (V(-0.24f, 0.25f, 0.26f), V(0.22f, 0.2f, 0.31f), 0.045f) })
        {
            s.Tube(bark, Enumerable.Range(0, 13).Select(i => Vector3.Lerp(from, to, i / 12f) + V(0f, 0.006f * Mathf.Sin(i * 1.3f), 0.006f * Mathf.Sin(i * 0.8f))).ToArray(), t => thick * (1f + 0.07f * Mathf.Sin(t * 19f)), 18);
            foreach (Vector3 end in new[] { from, to }) s.Lathe(cut, end + (end - (from + to) / 2f).normalized * (thick * 0.96f), end - (from + to) / 2f, 20, H(thick * 0.6f, -0.004f), H(thick * 0.55f, 0.009f), H(0f, 0.01f));
        }
        for (int i = 0; i < 26; i++) s.Box(ember.Times(R(0.4f, 1f)), V(R(-0.36f, 0.36f), 0.09f, R(0.16f, 0.4f)), V(R(0.012f, 0.028f), R(0.01f, 0.018f), R(0.012f, 0.024f)), 0.008f, Quaternion.Euler(R(-20f, 20f), R(0f, 90f), 0f), 2);
        foreach ((float x, float high) in new[] { (-0.85f, 0.24f), (-0.72f, 0.13f), (0.88f, 0.17f) }) CandleOn(s, V(x, mantel + 0.143f + x * 0.009f, 0.6f), high, 0.028f);
        return s;
    }

    static Sculpt Flames()
    {
        var s = new Sculpt();
        for (int i = 0; i < 9; i++)
        {
            float x = -0.26f + i * 0.065f, high = 0.5f - Mathf.Abs(x) * 0.95f + R(-0.07f, 0.07f), lean = R(-0.15f, 0.15f), phase = i * 1.7f;
            Paint paint = i % 3 == 1 ? Paint.Of("#ffc861", 0.2f, 0f, 4f) : Paint.Of("#ff7a22", 0.2f, 0f, 3.2f);
            s.Tube(paint, Enumerable.Range(0, 15).Select(k => V(x + lean * k / 14f * high + 0.018f * Mathf.Sin(k * 0.5f + phase), high * k / 14f, 0.03f * Mathf.Sin(i * 2.1f) + 0.012f * Mathf.Sin(k * 0.6f + phase))).ToArray(), t => 0.002f + 0.055f * Mathf.Pow(1f - t, 0.8f) * Mathf.Sqrt(t * 1.6f + 0.15f), 14);
        }
        return s;
    }

    // The lantern from the front door. Hangs from its hook, so it can swing.
    static Sculpt HangingLantern()
    {
        const float foot = -3.4f, neck = -2.88f;
        var s = new Sculpt();
        for (int i = 0; i < 14; i++)
        {
            Vector3 middle = V(0f, -0.09f - i * 0.176f, 0f), wide = i % 2 == 0 ? V(0.034f, 0f, 0f) : V(0f, 0f, 0.034f);
            s.Tube(Castle.Iron, Enumerable.Range(0, 17).Select(k => middle + wide * Mathf.Cos(k * Mathf.PI / 8f) + Vector3.up * (0.1f * Mathf.Sin(k * Mathf.PI / 8f))).ToArray(), _ => 0.01f, 10);
        }
        s.Prism(Castle.Light.Times(0.75f), V(0f, foot, 0f), H(0.13f, 0.13f), V(0f, neck, 0f), H(0.2f, 0.2f));
        // A roof that curves in, as on the towers.
        Turned(s, Castle.Iron, V(0f, neck - 0.018f, 0f), Vector3.zero, 24, 64, (angle, y) => 1f / Mathf.Max(Mathf.Abs(Mathf.Cos(angle)), Mathf.Abs(Mathf.Sin(angle))), H(0f, 0.006f), H(0.23f, 0f), H(0.275f, 0.009f), H(0.272f, 0.03f), H(0.18f, 0.085f), H(0.105f, 0.17f), H(0.053f, 0.28f), H(0.021f, 0.345f), H(0f, 0.35f));
        s.Box(Castle.Iron, V(0f, foot - 0.03f, 0f), V(0.17f, 0.033f, 0.17f), 0.015f, null, 3);
        s.Lathe(Castle.Iron, V(0f, foot - 0.054f, 0f), Vector3.down, 24, H(0.077f, 0f), H(0.046f, 0.03f), H(0.034f, 0.046f), H(0.04f, 0.07f), H(0.025f, 0.093f), H(0f, 0.102f));
        foreach (float x in Sides)
            foreach (float z in Sides) s.Tube(Castle.Iron, 0.015f, 12, V(x * 0.135f, foot - 0.008f, z * 0.135f), V(x * 0.206f, neck + 0.008f, z * 0.206f));
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 90f, 0f);
            s.Tube(Castle.Iron, 0.009f, 10, turn * V(0f, foot, 0.138f), turn * V(0f, neck, 0.208f));
            s.Tube(Castle.Iron, 0.009f, 10, turn * V(-0.166f, (foot + neck) / 2f, 0.172f), turn * V(0.166f, (foot + neck) / 2f, 0.172f));
        }
        return s;
    }

    static Sculpt Bathroom()
    {
        var s = new Sculpt();
        // The half wall in real stones on every side that shows.
        const float thick = 0.07f;
        void Low(Vector3 origin, Vector3 along, Vector3 outward, float length)
        {
            var f = new Face(origin + outward * thick, along, Vector3.up, outward);
            Flat(s, Mortar, f, 0f, length, 0f, HalfWall);
            Courses(s, Stone, f, 0f, length, 0f, HalfWall, 4, 0);
        }
        foreach (Vector3 way in new[] { Vector3.right, Vector3.left }) Low(V(BathRight, 0f, -HalfZ), Vector3.forward, way, BathEnd + HalfZ + 0.07f);
        foreach (Vector3 way in new[] { Vector3.forward, Vector3.back }) Low(V(-HalfX, 0f, BathEnd), Vector3.right, way, BathDoor + HalfX);
        Low(V(BathRight - 0.09f, 0f, BathEnd), Vector3.right, Vector3.forward, 0.18f);
        Low(V(BathDoor - 0.06f, 0f, BathEnd - 0.09f), Vector3.forward, Vector3.right, 0.18f);
        // Capping stones. One of them has shifted.
        for (int i = 0; i < 3; i++)
        {
            s.Box(Pale.Times(R(0.85f, 1.05f)), V(BathRight + (i == 1 ? 0.025f : 0f), HalfWall + 0.036f, -HalfZ + 0.37f + i * 0.71f), V(0.145f, 0.045f, 0.35f), 0.028f, Quaternion.Euler(0f, i == 1 ? 5f : 0f, 0f), 4);
            s.Box(Pale.Times(R(0.85f, 1.05f)), V(-HalfX + 0.36f + i * 0.65f, HalfWall + 0.036f, BathEnd), V(0.32f, 0.045f, 0.145f), 0.028f, null, 4);
        }

        void Tiles(Face f, float from, float to, int columns)
        {
            const int rows = 6;
            float high = (TileTop - 0.05f) / rows, wide = (to - from) / columns;
            Flat(s, Mortar, f, from, to, 0f, TileTop - 0.02f, 0.012f);
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                {
                    if ((c * 7 + r * 3) % 29 == 11) continue;
                    float u = from + c * wide, v = r * high;
                    Hewn(s, (r == rows - 1 ? Slate : Glaze).Times(R(0.82f, 1.08f)), f, u + 0.003f, u + wide - 0.003f, v + 0.003f, v + high - 0.003f, 0.005f, 0.03f + R(0f, 0.005f), 0.008f);
                }
            s.Tube(Slate, 0.02f, 14, f.At(from, TileTop - 0.035f, 0.022f), f.At(to, TileTop - 0.035f, 0.022f));
        }
        Tiles(Left, -HalfZ + 0.03f, BathEnd - 0.1f, 8);
        Tiles(Front, -HalfX + 0.03f, BathRight - 0.1f, 12);

        Vector3 bowl = BasinPlace + V(0f, 0f, 0.3f);
        Turned(s, Glaze, bowl + V(0f, 0f, -0.05f), 34, 40, H(0.145f, 0f), H(0.14f, 0.03f), H(0.115f, 0.05f), H(0.075f, 0.12f), H(0.062f, 0.3f), H(0.066f, 0.55f), H(0.1f, 0.68f));
        Turned(s, Glaze, bowl, 44, 48, H(0.06f, 0.64f), H(0.17f, 0.69f), H(0.235f, 0.78f), H(0.25f, 0.84f), H(0.252f, 0.862f), H(0.236f, 0.87f), H(0.216f, 0.85f), H(0.17f, 0.77f), H(0.09f, 0.725f), H(0.03f, 0.72f));
        s.Lathe(Soot, bowl, Vector3.up, 24, H(0.034f, 0.722f), H(0f, 0.724f));
        s.Tube(Brass, Enumerable.Range(0, 19).Select(i => bowl + V(0f, 1f + 0.06f * Mathf.Sin(i * Mathf.PI / 18f) - (i > 12 ? (i - 12) * 0.006f : 0f), -0.16f - 0.075f * Mathf.Cos(i * Mathf.PI / 18f))).ToArray(), _ => 0.012f, 16);
        s.Lathe(Brass, bowl + V(0f, 0.855f, -0.235f), Vector3.up, 24, H(0.026f, 0f), H(0.024f, 0.012f), H(0.014f, 0.02f), H(0.013f, 0.15f));
        foreach (float side in Sides)
        {
            Vector3 tap = bowl + V(side * 0.1f, 0.85f, -0.205f);
            s.Lathe(Brass, tap, Vector3.up, 24, H(0.02f, 0f), H(0.018f, 0.012f), H(0.009f, 0.02f), H(0.009f, 0.045f), H(0.013f, 0.05f), H(0f, 0.058f));
            for (int i = 0; i < 2; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 90f + side * 20f, 0f) * V(0.032f, 0f, 0f);
                s.Tube(Brass, 0.0055f, 10, tap + V(0f, 0.05f, 0f) - way, tap + V(0f, 0.05f, 0f) + way);
            }
        }
        // A mirror that has been blind for years.
        Vector3 mirror = V(BasinPlace.x + 0.01f, 1.8f, -HalfZ + 0.035f);
        s.Lathe(Brass, mirror, Vector3.forward, 56, H(0.225f, 0f), H(0.232f, 0.012f), H(0.23f, 0.024f), H(0.216f, 0.034f), H(0.2f, 0.03f), H(0.192f, 0.02f));
        s.Lathe(Paint.Of("#56615f", 0.85f, 0.7f), mirror, Vector3.forward, 56, H(0.196f, 0.02f), H(0f, 0.021f));
        for (int i = 0; i < 28; i++) s.Lathe(Brass, mirror + Quaternion.Euler(0f, 0f, i * 360f / 28f) * V(0.23f, 0f, 0.02f), Vector3.forward, 12, H(0.014f, 0f), H(0.011f, 0.01f), H(0f, 0.015f));
        Vector3 lamp = V(BasinPlace.x, 2.16f, -HalfZ + 0.035f);
        s.Lathe(Brass, lamp, Vector3.forward, 28, H(0.05f, 0f), H(0.05f, 0.008f), H(0.042f, 0.016f), H(0.014f, 0.026f), H(0.013f, 0.085f), H(0.03f, 0.1f));
        s.Lathe(Paint.Of("#e9f0c4", 0.5f, 0f, 2.4f), lamp, Vector3.forward, 32, H(0.03f, 0.095f), H(0.05f, 0.11f), H(0.064f, 0.135f), H(0.068f, 0.16f), H(0.062f, 0.185f), H(0.045f, 0.207f), H(0.022f, 0.219f), H(0f, 0.222f));
        return s;
    }

    static Sculpt UnderTheBed()
    {
        var s = new Sculpt();
        // Where nobody sweeps. The dust ends where the broom stops.
        const int around = 72;
        const float high = 0.0155f;
        Vector3 middle = V(0.02f, high, 2.95f);
        Vector3 Rim(int i)
        {
            float angle = i % around * 2f * Mathf.PI / around, cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            float far = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(cos) / 1.27f, 4f) + Mathf.Pow(Mathf.Abs(sin) / 1.3f, 4f), 0.25f) * (1f + 0.05f * Mathf.Sin(angle * 5f + 1f) + 0.03f * Mathf.Sin(angle * 11f) + 0.015f * Mathf.Sin(angle * 23f));
            return middle + V(cos * far, 0f, sin * far);
        }
        for (int i = 0; i < around; i++)
        {
            Vector3 a = Rim(i), b = Rim(i + 1), low = Vector3.down * 0.02f;
            Flat(s, Dust, Vector3.up, middle, Vector3.Lerp(middle, a, 0.94f), Vector3.Lerp(middle, b, 0.94f));
            Flat(s, Dust.Times(0.9f), (a - middle).normalized + Vector3.up * 2f, Vector3.Lerp(middle, a, 0.94f), a + low, b + low, Vector3.Lerp(middle, b, 0.94f));
        }
        // Somebody was pulled out from under here.
        for (int i = 0; i < 5; i++)
        {
            const int steps = 20;
            float x = -0.5f + i * 0.036f, start = 1.78f + Mathf.Abs(i - 2f) * 0.02f;
            Vector3[] path = Enumerable.Range(0, steps + 1).Select(k => V(x + 0.022f * Mathf.Sin(k * 0.34f), high + 0.0105f, Mathf.Lerp(start, 2.6f - i * 0.02f, k / (float)steps))).ToArray();
            for (int k = 0; k < steps; k++)
            {
                Vector3 wide = Vector3.right * (0.009f * (1f - k / (steps + 1f))), next = Vector3.right * (0.009f * (1f - (k + 1f) / (steps + 1f)));
                Flat(s, Flag.Times(0.45f), Vector3.up, path[k] - wide, path[k] + wide, path[k + 1] + next, path[k + 1] - next);
            }
        }
        foreach ((float x, float z, float size) in new[] { (-1f, 1.85f, 0.05f), (1.05f, 2.3f, 0.06f), (0.15f, 1.78f, 0.03f), (0.3f, 3.9f, 0.055f), (-0.9f, 3.6f, 0.045f), (-1.2f, 2.7f, 0.035f) })
            for (int i = 0; i < 30; i++)
            {
                Vector3 way = Quaternion.Euler(R(0f, 360f), R(0f, 360f), 0f) * Vector3.forward * (size * R(0.7f, 1f)), at = V(x, high + size * 0.7f, z);
                way.y *= 0.65f;
                HallFurniture.Thread(s, at - way + V(0f, 0f, R(-0.3f, 0.3f) * size), at + way + V(R(-0.3f, 0.3f) * size, 0f, 0f), size * R(-0.5f, 0.5f), 0.0009f + size * 0.012f, 6);
            }
        return s;
    }

    // Only where the duster does not reach.
    static Sculpt Cobwebs()
    {
        var s = new Sculpt();
        // From the wardrobe to the wall.
        Web(s, V(5.1f, 2.6f, -4.15f), 6, 0.0018f, V(4.76f, 2.68f, -4.15f), V(5.05f, 3.1f, -4.44f), V(5.44f, 3f, -4.15f), V(5.44f, 2.2f, -4.1f), V(4.72f, 2.1f, -4.15f));
        // From the canopy to the wall behind it.
        Web(s, V(1.95f, 3.4f, 4.2f), 7, 0.002f, V(1.52f, 3.28f, 4.1f), V(1.2f, 3.62f, 4.2f), V(1.7f, 3.95f, 4.44f), V(2.4f, 3.9f, 4.44f), V(2.7f, 3.3f, 4.44f), V(2.3f, 2.8f, 4.44f), V(1.7f, 2.8f, 4.44f));
        // Between a leg of the bed and its rail: seen by whoever lies underneath.
        Web(s, V(-1.2f, 0.39f, 1.62f), 5, 0.0009f, V(-1.33f, 0.49f, 1.58f), V(-1f, 0.5f, 1.58f), V(-1.08f, 0.36f, 1.62f), V(-1.32f, 0.18f, 1.56f), V(-1.33f, 0.33f, 1.57f));
        // High up in the cut corner beside the window.
        Web(s, V(-4.85f, 3.65f, 3.75f), 6, 0.002f, V(-5.44f, 3.95f, 3.5f), V(-5.44f, 3.2f, 3.55f), V(-5.03f, 3.05f, 4.02f), V(-4.6f, 3.4f, 4.4f), V(-4.45f, 3.95f, 4.44f), V(-5f, 4.05f, 4.05f));
        return s;
    }

    // ---- The bed. Head at z = 0, the foot looks along +z. 0.5 m free underneath.

    const float BedHalf = 1.4f, BedHead = 0.1f, BedFoot = 2.9f, Slats = 0.5f, CanopyLow = 3.3f, CanopyHigh = 3.95f, CanopyHalf = 1.53f, CanopyBack = 0.03f, CanopyFront = 3.05f;

    static void AddBed(Model model)
    {
        model.Part("Frame", null, Vector3.zero, BedFrame());
        model.Part("Mattress", null, Vector3.zero, Bedding());
        model.Part("Blanket", null, Vector3.zero, Blanket());
        // In the room the bed is turned around: this is the left pillow for somebody who looks at it.
        model.Part("Warm pillow", null, V(0.68f, 0.955f, 0.5f), Pillow(true), Quaternion.Euler(-15f, 9f, 0f));
        model.Part("Pillow", null, V(-0.68f, 0.955f, 0.5f), Pillow(false), Quaternion.Euler(-11f, -17f, 3f));
        model.Part("Canopy", null, Vector3.zero, Canopy());
        model.Part("Bed curtains", null, Vector3.zero, BedCurtains());
    }

    static Sculpt Pillow(bool isWarm)
    {
        var s = new Sculpt();
        var shape = new Volume().Ball(Vector3.zero, V(0.52f, 0.13f, 0.29f)).Block(Vector3.zero, V(0.54f, 0.045f, 0.3f), 0.04f, 0.08f);
        foreach (float x in Sides)
            foreach (float z in Sides)
            {
                shape.Limb(V(x * 0.47f, 0f, z * 0.25f), V(x * 0.57f, 0f, z * 0.32f), 0.035f, 0.008f, 0.035f);
                shape.CarveLimb(V(x * 0.47f, 0.06f, z * 0.22f), V(x * 0.29f, 0.128f, z * 0.13f), 0.005f, 0.014f, 0.025f);
            }
        // Whoever lay here has only just got up: the back of a head, two ears and a neck.
        if (isWarm)
        {
            shape.CarveBall(V(0f, 0.13f, -0.02f), V(0.125f, 0.07f, 0.155f), 0.03f).CarveLimb(V(0f, 0.145f, 0.1f), V(0f, 0.115f, 0.33f), 0.055f, 0.065f, 0.04f);
            foreach (float x in Sides) shape.CarveBall(V(x * 0.137f, 0.125f, 0f), V(0.026f, 0.03f, 0.042f), 0.014f);
        }
        shape.Skin(s, Linen, isWarm ? 0.026f : 0.034f);
        return s;
    }

    static Sculpt BedFrame()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            foreach (float z in new[] { BedHead, BedFoot })
                Turned(s, Wood, V(side * BedHalf, 0f, z), V(side * 0.012f, 0f, z == BedFoot ? 0.014f : 0f), 84, 20, (angle, y) =>
                {
                    // Carved: grooves in the leg, a rope between the bed and the canopy.
                    float leg = Mathf.Clamp01((y - 0.2f) * 14f) * Mathf.Clamp01((0.45f - y) * 14f), rope = Mathf.Clamp01((y - 1.12f) * 8f) * Mathf.Clamp01((3.08f - y) * 8f);
                    return 1f - 0.12f * leg * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(angle * 8f), 2f) + 0.2f * rope * Mathf.Cos(angle * 3f + side * y * 13f);
                }, H(0.045f, 0f), H(0.085f, 0.018f), H(0.095f, 0.06f), H(0.08f, 0.1f), H(0.045f, 0.125f), H(0.062f, 0.148f), H(0.045f, 0.17f), H(0.05f, 0.21f), H(0.074f, 0.33f), H(0.084f, 0.44f), H(0.088f, 0.5f), H(0.088f, 0.6f), H(0.088f, 0.74f), H(0.075f, 0.8f), H(0.05f, 0.84f), H(0.074f, 0.89f), H(0.077f, 0.94f), H(0.05f, 1f), H(0.058f, 1.08f),
                    H(0.06f, 1.6f), H(0.057f, 2.3f), H(0.054f, 3.08f), H(0.047f, 3.12f), H(0.074f, 3.18f), H(0.074f, 3.23f), H(0.042f, 3.29f), H(0.047f, 3.37f), H(0.074f, 3.43f), H(0.077f, 3.49f), H(0.045f, 3.56f), H(0.02f, 3.66f), H(0f, 3.76f));
            s.Box(Lying, V(side * BedHalf, 0.6f, (BedHead + BedFoot) / 2f), V(0.034f, 0.1f, (BedFoot - BedHead) / 2f - 0.02f), 0.014f, null, 4);
            foreach (float y in new[] { 0.53f, 0.67f }) s.Tube(Lying, 0.012f, 12, V(side * (BedHalf + 0.033f), y, BedHead + 0.05f), V(side * (BedHalf + 0.033f), y, BedFoot - 0.05f));
        }
        foreach (float z in new[] { BedHead, BedFoot }) s.Box(Lying, V(0f, 0.6f, z), V(BedHalf - 0.03f, 0.1f, 0.034f), 0.014f, null, 4);
        // Pointed arches in the foot board, like that of the window.
        var board = new Face(V(0f, 0f, BedFoot + 0.034f), Vector3.right, Vector3.up, Vector3.forward);
        for (int i = 0; i < 11; i++) s.Tube(Wood.Times(1.2f), new Arch(-1.15f + i * 0.23f, 0.095f, 0.53f, 0.57f, 0.665f).Around().Select(p => board.At(p.x, p.y, 0.002f)).ToArray(), _ => 0.007f, 8);
        foreach (float y in new[] { 0.518f, 0.68f }) s.Tube(Lying, 0.01f, 12, board.At(0.08f - BedHalf, y), board.At(BedHalf - 0.08f, y));

        // Padded, and pointed like everything here.
        for (int i = -3; i <= 3; i++)
        {
            float high = 1.6f - 0.16f * Mathf.Abs(i);
            s.Box(Red, V(i * 0.376f, 0.68f + high / 2f, 0.1f), V(0.19f, high / 2f, 0.075f), 0.07f, null, 4);
            for (int k = 0; k < 4; k++) s.Lathe(OldGold, V(i * 0.376f, 1.12f + k * 0.21f, 0.171f), Vector3.forward, 20, H(0.019f, 0f), H(0.018f, 0.007f), H(0.011f, 0.014f), H(0f, 0.016f));
        }

        const int planks = 12;
        float step = (BedFoot - BedHead - 0.08f) / planks;
        var below = new Face(V(0f, Slats + 0.022f, 0f), Vector3.right, Vector3.forward, Vector3.down);
        for (int i = 0; i < planks; i++)
        {
            float from = BedHead + 0.04f + i * step;
            Hewn(s, Plank.Times(R(0.8f, 1.15f)), below, 0.04f - BedHalf, BedHalf - 0.04f, from + 0.006f, from + step - 0.006f, 0f, 0.022f, 0.005f);
        }
        void Scratch(Vector2 from, Vector2 to, float wide)
        {
            Vector2 across = H(to.y - from.y, from.x - to.x).normalized * wide;
            const float y = Slats - 0.0105f;
            Flat(s, Raw, Vector3.down, V(from.x, y, from.y), V(Mathf.Lerp(from.x, to.x, 0.12f) + across.x, y, Mathf.Lerp(from.y, to.y, 0.12f) + across.y), V(to.x, y, to.y), V(Mathf.Lerp(from.x, to.x, 0.12f) - across.x, y, Mathf.Lerp(from.y, to.y, 0.12f) - across.y));
        }
        // Somebody lay here and counted the strokes of the clock, night after night. Always twelve, but not the last time.
        for (int plank = 4; plank < 9; plank++)
            for (int stroke = 0; stroke < (plank == 8 ? 11 : 12); stroke++)
            {
                Vector2 at = H(-0.42f + stroke * 0.062f + stroke / 3 * 0.03f + R(-0.005f, 0.005f), BedHead + 0.04f + (plank + 0.5f) * step);
                Scratch(at + H(R(-0.006f, 0.006f), R(0.05f, 0.075f)), at + H(R(-0.006f, 0.006f), -R(0.05f, 0.075f)), 0.0045f);
            }
        for (int i = 0; i < 4; i++) Scratch(H(0.62f + i * 0.03f, 2.3f + Mathf.Abs(i - 1.4f) * 0.025f), H(0.5f + i * 0.034f, 2.84f - i * 0.02f), 0.005f);
        return s;
    }

    static Sculpt Bedding()
    {
        var s = new Sculpt();
        s.Box(Linen, V(0f, 0.68f, (BedHead + BedFoot) / 2f + 0.02f), V(BedHalf - 0.055f, 0.145f, (BedFoot - BedHead) / 2f - 0.07f), 0.07f, null, 5);
        // The sheet, folded back over the quilt.
        HallFurniture.Soft(s, Linen, 17, 81, (r, c) =>
        {
            float x = (2f * c - 1f) * (BedHalf + 0.05f), flat = BedHalf - 0.04f, angle = Mathf.Lerp(-0.6f, Mathf.PI + 0.3f, r), side = Mathf.Max(0f, Mathf.Abs(x) - flat);
            float crease = 0.006f * Mathf.Sin(x * 23f + r * 4f) + 0.004f * Mathf.Sin(x * 41f - r * 6f);
            return V(Mathf.Sign(x) * Mathf.Min(Mathf.Abs(x), flat + side * 0.9f), 0.862f + (0.045f + crease) * Mathf.Sin(angle) - side * side * 5f, 1.03f + (0.17f + crease) * Mathf.Cos(angle));
        }, (r, c) => 0.95f + 0.07f * Mathf.Sin(c * 64f + r * 4f));
        return s;
    }

    // One heavy quilt that hangs over three sides, stitched in squares.
    static Sculpt Blanket()
    {
        const float top = 0.845f, round = 0.22f, start = 0.95f, end = BedFoot + 0.055f, half = BedHalf + 0.055f, turn = 0.07f, flat = 0.74f, stitch = 8.4f, seam = 0.00002f;
        float side = end - round - start, arc = round * Mathf.PI / 2f, foot = (half - round) * 2f, all = side * 2f + arc * 2f + foot;
        // Around the edge: up the right side, over the foot, back along the left side.
        (Vector2 at, Vector2 outward) Hem(float r)
        {
            float walk = r * all, mirror = walk > all / 2f ? -1f : 1f;
            if (mirror < 0f) walk = all - walk;
            if (walk < side) return (H(mirror * half, start + walk), H(mirror, 0f));
            if (walk < side + arc)
            {
                float angle = (walk - side) / round;
                return (H(mirror * (half - round + round * Mathf.Cos(angle)), end - round + round * Mathf.Sin(angle)), H(mirror * Mathf.Cos(angle), Mathf.Sin(angle)));
            }
            return (H(mirror * (half - round - (walk - side - arc)), end), H(0f, 1f));
        }
        float Puff(Vector2 p) => Mathf.Pow(Mathf.Abs(Mathf.Sin(p.x * stitch) * Mathf.Sin((p.y - start) * stitch)), 0.45f);
        Vector2 Lies(float r, float c)
        {
            (Vector2 edge, Vector2 outward) = Hem(r);
            return Vector2.Lerp(H(0f, Mathf.Min(edge.y, end - 1.1f)) + edge * seam, edge - outward * turn, c / flat);
        }
        // Somebody pulled it to one side in the night.
        float Hang(float r) => 0.19f + 0.1f * Mathf.Sin(r * 5.5f);
        // And kicked a long fold into the middle, between the two who lie here.
        float Fold(Vector2 p) => 0.05f * Mathf.Exp(-Mathf.Pow((p.x - 0.06f - 0.16f * Mathf.Sin(p.y * 2.6f)) / 0.09f, 2f)) * Mathf.Clamp01((p.y - start) * 3f);
        float Wave(float r) => 0.7f * Mathf.Sin(r * all * 15f) + 0.4f * Mathf.Sin(r * all * 26f + 1f);
        Vector3 Cloth(float r, float c)
        {
            if (c <= flat)
            {
                Vector2 p = Lies(r, c);
                float inside = Mathf.Clamp01((1f - c / flat) * 8f), rumple = 0.011f * Mathf.Sin(p.x * 6f + p.y * 9f + 1.5f * Mathf.Sin(p.y * 4f)) + 0.004f * Mathf.Sin(p.x * 17f - p.y * 13f);
                return V(p.x, top + inside * (0.026f + 0.03f * Puff(p) + rumple + Fold(p)), p.y);
            }
            (Vector2 edge, Vector2 outward) = Hem(r);
            float down = (c - flat) / (1f - flat) * (turn * 1.57f + Hang(r)), bend = Mathf.Min(down / turn, 1.57f), fall = Mathf.Max(0f, down - turn * 1.57f);
            Vector2 at = edge - outward * turn + outward * (turn * Mathf.Sin(bend) + fall * (0.12f + 0.14f * Wave(r)));
            return V(at.x, top - turn * (1f - Mathf.Cos(bend)) - fall * (1f + 0.05f * Mathf.Sin(r * all * 15f + 1f)), at.y);
        }
        var s = new Sculpt();
        HallFurniture.Soft(s, Faded, 161, 53, Cloth, (r, c) => c < flat ? 0.68f + 0.34f * Puff(Lies(r, c)) : 0.95f + 0.12f * Wave(r));
        s.Tube(OldGold, Enumerable.Range(0, 241).Select(i => Cloth(i / 240f, 0.95f) + V(Hem(i / 240f).outward.x, 0f, Hem(i / 240f).outward.y) * 0.006f).ToArray(), _ => 0.009f, 8);
        return s;
    }

    static float CanopyAt(float x) => Mathf.Lerp(CanopyLow, CanopyHigh, Mathf.Pow(1f - Mathf.Clamp01(Mathf.Abs(x) / CanopyHalf), 0.7f));

    // A tent of heavy cloth with a pointed front. Bows below, and a gold tassel where two of them meet.
    static Sculpt Canopy()
    {
        const float cloth = 0.05f, valance = 0.2f;
        var s = new Sculpt();
        foreach (float layer in Sides)
            HallFurniture.Soft(s, Red, 49, 33, (r, c) =>
            {
                float x = layer * (2f * c - 1f) * CanopyHalf, z = Mathf.Lerp(CanopyBack, CanopyFront, r), loose = 1f - Mathf.Abs(x) / CanopyHalf;
                float sag = 0.05f * Mathf.Sin(Mathf.Clamp01(r) * Mathf.PI) * loose, pleat = 0.01f * Mathf.Sin(z * 20f + Mathf.Abs(x) * 2f) * Mathf.Clamp01((1f - loose) * 4f) * Mathf.Clamp01(loose * 6f);
                return V(x, CanopyAt(x) - sag + pleat + (layer > 0f ? cloth : 0f), z);
            }, (r, c) => (layer > 0f ? 0.85f : 0.7f) + 0.12f * Mathf.Sin(Mathf.Lerp(CanopyBack, CanopyFront, r) * 20f + Mathf.Abs(2f * c - 1f) * 2f * CanopyHalf));

        Vector3 Along(float side, float t) => side == 0f ? V((2f * t - 1f) * CanopyHalf, CanopyAt((2f * t - 1f) * CanopyHalf), CanopyFront) : V(side * CanopyHalf, CanopyLow, Mathf.Lerp(CanopyBack, CanopyFront, side > 0f ? 1f - t : t));
        foreach (float side in new[] { 0f, -1f, 1f })
        {
            int bows = side == 0f ? 8 : 7, fine = bows * 12;
            Vector3 outward = side == 0f ? Vector3.forward : Vector3.right * side;
            float Drop(float t) => valance * (0.75f + 0.45f * Mathf.Abs(Mathf.Sin(t * bows * Mathf.PI)));
            // Every bow has its own folds, that hang from its two ends.
            float Fold(float t, float up)
            {
                float own = (t * bows % 1f + 1f) % 1f;
                return Mathf.Sin(up * 13f + 4f * Mathf.Pow(2f * own - 1f, 2f)) * 4f * own * (1f - own);
            }
            Vector3 Sheet(float t, float up, float layer) => Along(side, t) + Vector3.up * Mathf.Lerp(-Drop(t), cloth + 0.012f, up) + outward * (layer + 0.014f * Fold(t, up) * Mathf.Clamp01((1f - up) * 3f));
            HallFurniture.Soft(s, Red, fine + 1, 13, (r, c) => Sheet(r, c, 0.018f), (r, c) => 0.95f + 0.2f * Fold(r, c));
            HallFurniture.Soft(s, Red, fine + 1, 7, (r, c) => Sheet(1f - r, c, 0.004f), (r, c) => 0.6f);
            s.Tube(OldGold, Enumerable.Range(0, fine + 1).Select(i => Sheet(i / (float)fine, 0f, 0.011f)).ToArray(), _ => 0.013f, 8);
            s.Tube(OldGold, Enumerable.Range(0, fine / 2 + 1).Select(i => Along(side, i / (fine / 2f)) + Vector3.up * (cloth + 0.006f) + outward * 0.014f).ToArray(), _ => 0.018f, 12);
            for (int i = 1; i < bows; i++)
            {
                // One has come off.
                if (side == 0f && i == 5) continue;
                Vector3 knot = Sheet(i / (float)bows, 0f, 0.014f);
                Turned(s, OldGold, knot + Vector3.down * 0.13f, Vector3.zero, 14, 24, (angle, y) => 1f + (y < 0.08f ? 0.09f * Mathf.Sin(angle * 6f) : 0f), H(0f, 0.005f), H(0.029f, 0f), H(0.026f, 0.042f), H(0.018f, 0.078f), H(0.012f, 0.088f), H(0.021f, 0.1f), H(0.023f, 0.117f), H(0.012f, 0.136f), H(0f, 0.142f));
            }
        }
        return s;
    }

    // Gathered around the posts, and short enough to leave the floor in sight.
    static Sculpt BedCurtains()
    {
        const float low = 0.6f, tie = 1.6f;
        var s = new Sculpt();
        foreach (float side in Sides)
            foreach (float z in new[] { BedHead + 0.08f, BedFoot })
            {
                float phase = side + z * 3f;
                Vector3 post = V(side * (BedHalf + 0.005f), 0f, z);
                float Fold(float angle, float y) => 0.65f * Mathf.Sin(angle * 9f + phase + 0.9f * Mathf.Sin(y * 2.2f)) + 0.35f * Mathf.Sin(angle * 14f - phase + y * 1.4f);
                HallFurniture.Soft(s, Red, 37, 65, (r, c) =>
                {
                    float y = Mathf.Lerp(low, CanopyLow + 0.02f, r), angle = c * 2f * Mathf.PI, waist = Mathf.Exp(-Mathf.Pow((y - tie) / 0.32f, 2f)), over = Mathf.Exp(-Mathf.Pow((y - tie - 0.25f) / 0.15f, 2f));
                    float radius = (Mathf.Lerp(0.17f + 0.045f * Mathf.Clamp01(tie - y), 0.105f, waist) + 0.025f * over) * (1f + 0.22f * Fold(angle, y));
                    return post + V(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                }, (r, c) => 0.88f + 0.28f * Fold(c * 2f * Mathf.PI, Mathf.Lerp(low, CanopyLow + 0.02f, r)));
                foreach (float up in new[] { -0.014f, 0.014f })
                    s.Tube(OldGold, Enumerable.Range(0, 25).Select(i => post + V(Mathf.Cos(i * Mathf.PI / 12f) * 0.125f, tie + up + 0.015f * Mathf.Sin(i * Mathf.PI / 12f + phase), Mathf.Sin(i * Mathf.PI / 12f) * 0.125f)).ToArray(), _ => 0.013f, 8);
            }
        return s;
    }

    // ---- What stands around it

    // Too tall, and it does not shut. Inside hangs the uniform of somebody you have met.
    static void AddWardrobe(Model model, Transform wardrobe)
    {
        const float half = 0.55f, deep = 0.54f, low = 0.16f, high = 2.52f, thick = 0.03f, hinge = half - 0.035f;
        const float tall = high - low - 0.08f, wide = hinge - 0.004f;
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            s.Box(Wood, V(side * (half - thick / 2f), (low + high) / 2f, deep / 2f), V(thick / 2f, (high - low) / 2f, deep / 2f), 0.008f, null, 3);
            var flank = new Face(V(side * half, 0f, 0f), Vector3.forward, Vector3.up, Vector3.right * side);
            foreach ((float from, float to) in new[] { (0.3f, 1.15f), (1.25f, 2.4f) }) Hewn(s, Wood.Times(1.15f), flank, 0.08f, deep - 0.08f, from, to, -0.005f, 0.016f, 0.014f);
            foreach (float z in new[] { 0.08f, deep - 0.06f }) Turned(s, Wood, V(side * (half - 0.05f), 0f, z), 26, 32, H(0.026f, 0f), H(0.055f, 0.014f), H(0.062f, 0.045f), H(0.05f, 0.075f), H(0.032f, 0.09f), H(0.044f, 0.103f), H(0.048f, 0.12f));
        }
        s.Prism(Hollow, V(0f, low, 0.015f), H(half - thick, 0.01f), V(0f, high, 0.015f), H(half - thick, 0.01f));
        // Mouldings below and above.
        foreach ((float y, float tallness, float more) in new[] { (0.125f, 0.02f, 0.045f), (0.16f, 0.018f, 0.03f), (2.5f, 0.018f, 0.025f), (2.535f, 0.022f, 0.045f), (2.585f, 0.03f, 0.07f), (2.635f, 0.022f, 0.095f) })
            s.Box(Lying, V(0f, y, deep / 2f), V(half + more, tallness, deep / 2f + more * 0.75f), Mathf.Min(tallness, 0.018f), null, 3);
        // A pointed crown with a rose in it.
        var crown = new Face(V(0f, 0f, 0.44f), Vector3.right, Vector3.up, Vector3.forward);
        var point = new Arch(0f, 0.5f, 2.64f, 2.66f, 2.98f);
        for (int i = 0; i < 24; i++)
        {
            float a = -0.5f + i / 24f, b = -0.5f + (i + 1f) / 24f;
            foreach (float way in Sides) Flat(s, Lying, Vector3.forward * way, crown.At(a, 2.64f, way * 0.018f), crown.At(b, 2.64f, way * 0.018f), crown.At(b, point.HeightAt(b), way * 0.018f), crown.At(a, point.HeightAt(a), way * 0.018f));
        }
        s.Tube(Lying, point.Around().Select(p => crown.At(p.x, p.y)).ToArray(), _ => 0.026f, 14);
        for (int i = 0; i < 8; i++)
        {
            Vector3 way = V(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f), 0f), rose = crown.At(0f, 2.78f, 0.018f);
            s.Tube(Wood.Times(1.3f), new[] { rose, rose + way * 0.045f + Vector3.forward * 0.008f, rose + way * 0.075f }, t => 0.006f + 0.014f * Mathf.Sin(t * Mathf.PI), 12);
        }
        s.Lathe(Brass, crown.At(0f, 2.78f, 0.022f), Vector3.forward, 24, H(0.024f, 0f), H(0.022f, 0.01f), H(0.012f, 0.018f), H(0f, 0.02f));
        s.Tube(Castle.Iron, 0.012f, 14, V(-half + thick, 2.26f, 0.27f), V(half - thick, 2.26f, 0.27f));
        model.Part("Case", wardrobe, Vector3.zero, s);

        var coat = new Sculpt();
        var cut = new Volume().Limb(V(-0.17f, 1.98f, 0.27f), V(0.17f, 1.98f, 0.27f), 0.055f, 0.055f, 0.03f).Limb(V(0f, 1.93f, 0.27f), V(0f, 1.42f, 0.27f), 0.13f, 0.15f, 0.06f);
        foreach (float side in Sides) cut.Limb(V(side * 0.2f, 1.95f, 0.27f), V(side * 0.24f, 1.4f, 0.29f), 0.055f, 0.045f, 0.02f);
        cut.Cut(V(0f, 1.36f, 0f), Vector3.down).Skin(coat, Red, 0.028f);
        coat.Tube(Castle.Iron, 0.006f, 10, V(0f, 2.02f, 0.27f), V(0f, 2.2f, 0.27f), V(0f, 2.25f, 0.29f), V(0f, 2.283f, 0.27f), V(0f, 2.25f, 0.248f));
        foreach (float side in Sides)
        {
            for (int i = 0; i < 4; i++) coat.Lathe(Castle.Gold, cut.Touch(V(side * 0.055f, 1.88f - i * 0.11f, 0.7f), Vector3.back), Vector3.forward, 20, H(0.016f, -0.004f), H(0.0155f, 0.006f), H(0.009f, 0.012f), H(0f, 0.014f));
            // The shoes below it are clean.
            new Volume().Limb(V(side * 0.085f, low + 0.075f, 0.2f), V(side * 0.1f, low + 0.062f, 0.38f), 0.043f, 0.036f).Limb(V(side * 0.085f, low + 0.07f, 0.19f), V(side * 0.085f, low + 0.14f, 0.18f), 0.04f, 0.042f).Cut(V(0f, low + 0.034f, 0f), Vector3.down).Skin(coat, Paint.Of("#0f0d0e", 0.8f), 0.018f);
        }
        model.Part("Uniform", wardrobe, Vector3.zero, coat);

        foreach (float side in Sides)
        {
            var door = new Sculpt();
            var f = new Face(V(0f, 0f, 0.014f), Vector3.right, Vector3.up, Vector3.forward);
            float middle = -side * wide / 2f;
            door.Box(Wood, V(middle, tall / 2f, 0f), V(wide / 2f, tall / 2f, 0.014f), 0.006f, null, 3);
            Hewn(door, Wood.Times(1.25f), f, middle - 0.16f, middle + 0.16f, 0.13f, 0.78f, -0.004f, 0.017f, 0.015f);
            foreach (float u in new[] { -0.19f, 0.19f }) door.Tube(Wood, 0.009f, 12, f.At(middle + u, 0.1f), f.At(middle + u, 0.81f));
            foreach (float v in new[] { 0.1f, 0.81f, 0.91f }) door.Tube(Lying, 0.009f, 12, f.At(middle - 0.19f, v), f.At(middle + 0.19f, v));
            foreach ((float size, float thickness) in new[] { (0.19f, 0.011f), (0.15f, 0.007f) }) door.Tube(Wood.Times(1.2f), new Arch(middle, size, 1.1f - size, 1.72f, 1.98f + size).Around().Select(p => f.At(p.x, p.y)).ToArray(), _ => thickness, 12);
            foreach (float way in Sides) door.Tube(Wood.Times(1.3f), new Arch(middle + way * 0.075f, 0.066f, 0.98f, 1.6f, 1.8f).Around().Select(p => f.At(p.x, p.y)).ToArray(), _ => 0.006f, 10);
            door.Lathe(Wood.Times(1.3f), f.At(middle, 1.9f, -0.002f), Vector3.forward, 28, H(0.05f, 0f), H(0.05f, 0.006f), H(0.042f, 0.01f), H(0.036f, 0.004f));
            door.Lathe(Brass, f.At(-side * (wide - 0.035f), 0.86f), Vector3.forward, 24, H(0.018f, 0f), H(0.016f, 0.004f), H(0.008f, 0.008f), H(0.008f, 0.02f), H(0.02f, 0.03f), H(0.022f, 0.038f), H(0.014f, 0.048f), H(0f, 0.051f));
            model.Part(side < 0f ? "Wardrobe door L" : "Wardrobe door R", wardrobe, V(side * hinge, low + 0.04f, deep + 0.016f), door, Quaternion.Euler(0f, side < 0f ? -Ajar : 0f, 0f));
        }
    }

    // Looks along +z, with a back that is much too long.
    static Sculpt Chair()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Turned(s, Wood, V(side * 0.19f, 0f, 0.19f), 48, 20, H(0.014f, 0f), H(0.024f, 0.012f), H(0.024f, 0.035f), H(0.014f, 0.055f), H(0.018f, 0.1f), H(0.026f, 0.19f), H(0.03f, 0.24f), H(0.018f, 0.265f), H(0.03f, 0.29f), H(0.018f, 0.315f), H(0.026f, 0.35f), H(0.03f, 0.44f));
            s.Tube(Wood, Enumerable.Range(0, 25).Select(i => V(side * (0.2f - 0.03f * i / 24f), 0.027f + 1.28f * i / 24f, -0.2f - 0.05f * Mathf.Pow(Mathf.Abs(i / 24f - 0.36f) / 0.5f, 1.6f))).ToArray(), t => 0.026f - 0.006f * t, 18);
            Turned(s, Wood, V(side * 0.17f, 1.3f, -0.272f), 22, 28, H(0.02f, 0f), H(0.03f, 0.012f), H(0.018f, 0.026f), H(0.03f, 0.05f), H(0.022f, 0.08f), H(0.008f, 0.105f), H(0f, 0.12f));
            s.Tube(Wood, Enumerable.Range(0, 13).Select(i => V(side * 0.192f, 0.2f, 0.18f - i * 0.032f)).ToArray(), t => 0.01f + 0.006f * Mathf.Sin(t * Mathf.PI), 14);
        }
        s.Tube(Wood, Enumerable.Range(0, 13).Select(i => V(-0.19f + i * 0.0317f, 0.2f, 0f)).ToArray(), t => 0.01f + 0.006f * Mathf.Sin(t * Mathf.PI), 14);
        s.Box(Wood, V(0f, 0.455f, 0f), V(0.235f, 0.03f, 0.225f), 0.014f, null, 4);
        s.Box(Red, V(0f, 0.5f, 0.005f), V(0.22f, 0.04f, 0.21f), 0.038f, null, 4);
        // The seat still hangs through.
        HallFurniture.Soft(s, Red, 17, 17, (r, c) =>
        {
            float x = (2f * c - 1f) * 0.195f, z = (2f * r - 1f) * 0.185f, dome = (1f - Mathf.Pow(2f * c - 1f, 4f)) * (1f - Mathf.Pow(2f * r - 1f, 4f));
            return V(x, 0.534f + dome * (0.034f - 0.018f * Mathf.Exp(-(x * x + z * z) / 0.006f)) + 0.002f * dome * Mathf.Sin(x * 60f + z * 25f), z + 0.005f);
        }, (r, c) => 1f);
        s.Box(Red, V(0f, 0.9f, -0.21f), V(0.145f, 0.25f, 0.032f), 0.03f, Quaternion.Euler(-4f, 0f, 0f), 4);
        for (int i = 0; i < 9; i++)
            foreach (float side in Sides) s.Lathe(Brass, V(side * 0.112f, 0.69f + i * 0.052f, -0.163f - i * 0.0036f), Vector3.forward, 14, H(0.007f, -0.002f), H(0.006f, 0.004f), H(0f, 0.007f));
        s.Tube(Wood, new Arch(0f, 0.17f, 1.16f, 1.2f, 1.42f).Around().Select(p => V(p.x, p.y, -0.26f)).ToArray(), _ => 0.018f, 16);
        s.Tube(Wood, 0.015f, 14, V(-0.18f, 1.19f, -0.255f), V(0.18f, 1.19f, -0.255f));
        return s;
    }

    static Sculpt Table()
    {
        const float top = 0.66f;
        var s = new Sculpt();
        Turned(s, Wood, Vector3.zero, 24, 48, H(0f, top - 0.038f), H(0.17f, top - 0.038f), H(0.205f, top - 0.034f), H(0.21f, top - 0.026f), H(0.228f, top - 0.02f), H(0.233f, top - 0.01f), H(0.226f, top - 0.002f), H(0.21f, top));
        s.Lathe(Wood, Vector3.zero, Vector3.up, 64, H(0.211f, top), H(0f, top + 0.0002f));
        Turned(s, Wood, Vector3.zero, 60, 24, H(0f, 0.13f), H(0.018f, 0.135f), H(0.026f, 0.155f), H(0.018f, 0.17f), H(0.04f, 0.2f), H(0.046f, 0.24f), H(0.036f, 0.29f), H(0.02f, 0.32f), H(0.03f, 0.34f), H(0.02f, 0.36f), H(0.019f, 0.45f), H(0.026f, 0.52f), H(0.018f, 0.545f), H(0.034f, 0.565f), H(0.05f, 0.6f), H(0.075f, top - 0.036f));
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 40f + i * 120f, 0f) * Vector3.forward;
            s.Tube(Wood, Enumerable.Range(0, 17).Select(k => way * (0.02f + 0.2f * k / 16f) + Vector3.up * (0.024f + 0.2f * Mathf.Pow(Mathf.Clamp01(Mathf.Cos(k / 16f * Mathf.PI / 2f)), 1.3f))).ToArray(), t => 0.023f - 0.01f * t + 0.01f * Mathf.Exp(-Mathf.Pow((t - 0.95f) / 0.08f, 2f)), 16);
        }
        Vector3 candle = V(0f, top, 0f);
        Turned(s, Brass, candle, 26, 40, H(0.07f, 0f), H(0.082f, 0.008f), H(0.088f, 0.02f), H(0.084f, 0.023f), H(0.074f, 0.014f), H(0.05f, 0.0125f), H(0f, 0.0125f));
        s.Tube(Brass, Enumerable.Range(0, 17).Select(k => candle + V(-0.105f - 0.024f * Mathf.Cos(k * Mathf.PI / 8f), 0.027f + 0.022f * Mathf.Sin(k * Mathf.PI / 8f), 0f)).ToArray(), _ => 0.0045f, 10);
        CandleOn(s, candle + Vector3.up * 0.012f, 0.27f, 0.026f);
        // A watch that somebody left behind. It stopped at midnight.
        Vector3 watch = V(0.13f, top, -0.09f);
        Quaternion lying = Quaternion.Euler(0f, 150f, 0f);
        Turned(s, Brass, watch, 20, 40, H(0.03f, 0f), H(0.037f, 0.003f), H(0.039f, 0.008f), H(0.036f, 0.014f), H(0.033f, 0.0145f), H(0.031f, 0.012f));
        s.Lathe(Paint.Of("#c9c0ab", 0.4f), watch, Vector3.up, 40, H(0.032f, 0.012f), H(0f, 0.0125f));
        for (int i = 0; i < 12; i++) s.Box(Soot, watch + lying * Quaternion.Euler(0f, i * 30f, 0f) * V(0f, 0.0126f, 0.026f), V(0.0008f, 0.0008f, i % 3 == 0 ? 0.003f : 0.0016f), 0.0004f, lying * Quaternion.Euler(0f, i * 30f, 0f), 1);
        s.Tube(Soot, new[] { watch + lying * V(0f, 0.014f, -0.004f), watch + lying * V(0f, 0.014f, 0.022f) }, t => 0.0014f - 0.0009f * t, 8);
        s.Lathe(Brass, watch + lying * V(0f, 0.007f, 0.038f), lying * Vector3.forward, 16, H(0.004f, 0f), H(0.004f, 0.005f), H(0.0065f, 0.006f), H(0.0065f, 0.012f), H(0f, 0.013f));
        s.Tube(Brass, Enumerable.Range(0, 17).Select(k => watch + lying * V(Mathf.Cos(k * Mathf.PI / 8f) * 0.01f, 0.007f, 0.057f + Mathf.Sin(k * Mathf.PI / 8f) * 0.01f)).ToArray(), _ => 0.0018f, 8);
        return s;
    }

    const float RugX = 0.95f, RugZ = 1.4f, RugCorner = 0.8f;

    // One corner is a loose part on the line where it folds over. Below it lies what the rug is there for.
    static void AddRug(Model model)
    {
        Vector3 fold = V(-RugX + RugCorner / 2f, 0.0185f, -RugZ + RugCorner / 2f);
        Quaternion turn = Quaternion.Euler(0f, 45f, 0f), back = Quaternion.Euler(0f, -45f, 0f);
        model.Part("Rug", null, Vector3.zero, RugPart(false, p => p));
        model.Part("Corner", null, fold, RugPart(true, p => back * (p - fold)), turn);
        model.Part("Stains", null, Vector3.zero, Stains());
    }

    static Sculpt RugPart(bool isCorner, Func<Vector3, Vector3> to)
    {
        const float thick = 0.022f, low = 0.0185f;
        var s = new Sculpt();
        bool Mine(Vector3 p) => p.x + RugX + p.z + RugZ < RugCorner == isCorner;
        // Somebody caught a foot on it, and nobody has put it straight.
        float Top(float x, float z) => low + thick + 0.035f * Mathf.Exp(-Mathf.Pow((z - 0.85f - x * 0.35f) / 0.05f, 2f)) * Mathf.Clamp01((RugX - Mathf.Abs(x)) / 0.12f);
        Vector3 On(float r, float c, float up)
        {
            float z = isCorner ? -RugZ + r * RugCorner : (2f * r - 1f) * RugZ, line = -RugX + Mathf.Clamp(RugCorner - (z + RugZ), 0f, RugCorner);
            float x = isCorner ? Mathf.Lerp(-RugX, line, c) : Mathf.Lerp(line, RugX, c);
            return to(V(x, up < 0f ? low : Top(x, z) + up, z));
        }
        int rows = isCorner ? 15 : 113, columns = isCorner ? 15 : 25;
        // The point of the corner has no width, so the rows stop just before it.
        float Until(float r) => isCorner ? r * 0.985f : r;
        HallFurniture.Soft(s, Red, rows, columns, (r, c) => On(Until(r), c, 0f), (r, c) => 0.92f + 0.08f * Mathf.Sin(r * 17f) * Mathf.Sin(c * 7f));
        if (isCorner) HallFurniture.Soft(s, OldGold.Times(0.6f), rows, columns, (r, c) => On(Until(r), 1f - c, -1f), (r, c) => 0.9f);

        // The hem, a woven border, and a rose of twelve leaves like the hours, all where this part has them.
        Vector3[] Around(float inside)
        {
            float x = RugX - inside, z = RugZ - inside;
            Vector3[] corners = { V(x, 0f, -z), V(x, 0f, z), V(-x, 0f, z), V(-x, 0f, -z) };
            return Enumerable.Range(0, 4).SelectMany(i => Enumerable.Range(0, 70).Select(k => Vector3.Lerp(corners[i], corners[(i + 1) % 4], k / 70f))).ToArray();
        }
        foreach ((float inside, float half) in new[] { (0.035f, 0.022f), (0.12f, 0.012f), (0.16f, 0.005f) })
        {
            Vector3[] around = Around(inside);
            for (int i = 0; i < around.Length; i++)
            {
                Vector3 from = around[i], next = around[(i + 1) % around.Length];
                if (!Mine((from + next) / 2f)) continue;
                Vector3 across = Vector3.Cross(Vector3.up, (next - from).normalized) * half;
                (from.y, next.y) = (Top(from.x, from.z) + 0.0105f, Top(next.x, next.z) + 0.0105f);
                Flat(s, OldGold, Vector3.up, to(from - across), to(from + across), to(next + across), to(next - across));
            }
        }
        // Starts where this part begins, so that it gets its hem in one piece.
        Vector3[] hem = Around(0f);
        int start = Enumerable.Range(0, hem.Length).First(i => Mine(hem[i]) && !Mine(hem[(i + hem.Length - 1) % hem.Length]));
        Vector3[] own = Enumerable.Range(0, hem.Length).Select(i => hem[(i + start) % hem.Length]).Where(Mine).ToArray();
        s.Tube(OldGold, own.Select(p => to(p + Vector3.up * (low + thick / 2f))).ToArray(), _ => 0.0125f, 10);
        for (int i = 0; i < 12 && !isCorner; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 30f, 0f);
            float size = i == 0 ? 0.6f : 0.47f;
            Flat(s, i == 0 ? OldGold.Times(1.4f) : OldGold, Vector3.up, new[] { (0f, 0.16f), (0.055f, 0.31f), (0.045f, 0.39f), (0f, size), (-0.045f, 0.39f), (-0.055f, 0.31f) }.Select(p => turn * V(p.Item1, 0f, p.Item2)).Select(p => V(p.x, Top(p.x, p.z) + 0.0105f, p.z)).ToArray());
        }
        foreach (float side in Sides)
            for (int i = 0; i < 50; i++)
            {
                float x = -RugX + 0.013f + i * 0.038f, sway = R(-0.012f, 0.012f), length = R(0.045f, 0.075f);
                if (Mine(V(x, 0f, side * RugZ))) s.Tube(OldGold.Times(1.2f), new[] { V(x, 0.018f, side * (RugZ + 0.004f)), V(x + sway * 0.3f, 0.012f, side * (RugZ + length * 0.5f)), V(x + sway, 0.0085f, side * (RugZ + length)) }.Select(to).ToArray(), t => 0.004f + 0.002f * t, 5);
            }
        return s;
    }

    // Nobody can tell what it was. The guests will have ideas about it.
    static Sculpt Stains()
    {
        var s = new Sculpt();
        Blots(s, 0.0125f, (-0.6f, -1.02f, 0.17f, 0f), (-0.8f, -1.26f, 0.06f, 2f), (-0.3f, -1.27f, 0.045f, 4f), (-0.83f, -0.78f, 0.035f, 1f), (-0.46f, -1.29f, 0.022f, 3f));
        // Four fingers wide, and away from the bed.
        for (int i = 0; i < 4; i++) Flat(s, Stain.Times(0.8f), Vector3.up, V(-0.42f + i * 0.004f, 0.0125f, -1.1f + i * 0.036f), V(-0.42f + i * 0.004f, 0.0125f, -1.08f + i * 0.036f), V(-0.16f - i * 0.03f, 0.0125f, -1.13f + i * 0.04f));
        return s;
    }

    static void Blots(Sculpt s, float high, params (float x, float z, float size, float phase)[] blots)
    {
        foreach ((float x, float z, float size, float phase) in blots)
        {
            const int around = 48;
            Vector3 middle = V(x, high, z);
            Vector3 Rim(int i)
            {
                float angle = i % around * 2f * Mathf.PI / around;
                return middle + V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (size * (1f + 0.16f * Mathf.Sin(angle * 3f + phase) + 0.1f * Mathf.Sin(angle * 7f + phase * 2f) + 0.05f * Mathf.Sin(angle * 12f)));
            }
            for (int i = 0; i < around; i++)
            {
                Vector3 a = Rim(i), b = Rim(i + 1);
                Flat(s, Stain, Vector3.up, middle, Vector3.Lerp(middle, a, 0.8f), Vector3.Lerp(middle, b, 0.8f));
                // Darker where it dried last.
                Flat(s, Stain.Times(0.55f), Vector3.up, Vector3.Lerp(middle, a, 0.8f), a, b, Vector3.Lerp(middle, b, 0.8f));
            }
        }
    }

    // ---- What earlier guests left behind. By the walls, so nobody walks through it. Without a solid it is flat.

    static readonly Paint Hide = Paint.Of("#5c3a22", 0.35f).With(Pattern.Leather, "#2c1a10", 1f), Green = Paint.Of("#3d4a35", 0.3f).With(Pattern.Leather, "#1e261b", 1f), Sheet = Paint.Of("#c4b794", 0.05f), Ink = Paint.Of("#2a2430", 0.1f),
        Shirt = Paint.Of("#8f8a72", 0.1f).With(Pattern.Cloth, "#5b5746", 1f), Jumper = Paint.Of("#3f5560", 0.08f).With(Pattern.Cloth, "#24333b", 1f), Bottle = Paint.Of("#26402c", 0.8f);

    static void AddLitter(Model model)
    {
        var cases = new Sculpt();
        Case(cases, Hide, Vector3.zero, 0f, V(0.37f, 0.12f, 0.24f));
        Case(cases, Green, V(0.03f, 0.24f, 0.01f), -14f, V(0.31f, 0.1f, 0.2f));
        model.Part("Old suitcases", null, CasesPlace, cases, Quaternion.Euler(0f, CasesTurn, 0f));

        var books = new Sculpt();
        float high = 0f;
        foreach ((Paint cover, float thick, float turn) in new[] { (Hide, 0.028f, 8f), (Red, 0.02f, -14f), (Green, 0.034f, 21f), (Jumper, 0.017f, -5f), (Hide.Times(0.7f), 0.024f, 33f) })
        {
            Book(books, cover, V(R(-0.02f, 0.02f), high, R(-0.02f, 0.02f)), turn, thick);
            high += thick * 2f;
        }
        model.Part("Old books", null, BooksPlace, books);

        var floor = new Sculpt();
        Heap(floor, Shirt, V(-3.3f, 0f, 3.35f), 35f, 0.36f, 0.24f, 0.09f);
        Heap(floor, Jumper, V(2.05f, 0f, -3.45f), -50f, 0.3f, 0.22f, 0.08f);
        Heap(floor, Linen, V(-4.6f, 0f, 1.95f), 10f, 0.1f, 0.17f, 0.045f);
        Book(floor, Red, V(-2.35f, 0.012f, 3.45f), 62f, 0.016f);
        // It rolled until the wall.
        Quaternion lying = Quaternion.Euler(0f, 4f, 0f);
        floor.Lathe(Bottle, V(-3.45f, 0.052f, 4.39f), lying * Vector3.right, 24, H(0f, 0f), H(0.036f, 0.002f), H(0.04f, 0.01f), H(0.04f, 0.17f), H(0.034f, 0.2f), H(0.015f, 0.23f), H(0.014f, 0.29f), H(0.018f, 0.292f), H(0.018f, 0.305f), H(0f, 0.305f));
        // Letters that were never sent, up to the fire.
        foreach ((float x, float y, float z, float turn) in new[] { (3.95f, 0.013f, 3.25f, 20f), (4.1f, 0.017f, 3.6f, -35f), (3.6f, 0.013f, 3.75f, 71f), (3.75f, 0.021f, 3.45f, 110f), (4.35f, 0.013f, 3.85f, 5f) }) Letter(floor, V(x, y, z), turn);
        Blots(floor, 0.0125f, (-3.05f, 3.95f, 0.13f, 1f), (-2.85f, 3.8f, 0.04f, 3f), (3.55f, -1.95f, 0.11f, 5f), (3.75f, -1.8f, 0.03f, 2f), (-4.75f, 0.95f, 0.16f, 4f), (-4.5f, 1.12f, 0.05f, 0f), (1.95f, -2.7f, 0.07f, 6f));
        model.Part("Litter", null, Vector3.zero, floor);
    }

    // Lies flat, with its handle to the front.
    static void Case(Sculpt s, Paint paint, Vector3 place, float turn, Vector3 half)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        Vector3 At(float x, float y, float z) => place + way * V(x, y, z);
        s.Box(paint, At(0f, half.y, 0f), half - Vector3.one * 0.006f, 0.025f, way, 4);
        s.Box(paint.Times(0.45f), At(0f, half.y * 1.25f, 0f), V(half.x - 0.003f, 0.005f, half.z - 0.003f), 0.003f, way, 2);
        foreach (float side in Sides)
        {
            s.Box(paint.Times(0.6f), At(side * half.x * 0.55f, half.y, 0f), V(0.018f, half.y, half.z), 0.006f, way, 2);
            s.Box(Brass, At(side * half.x * 0.55f, half.y * 1.2f, half.z + 0.002f), V(0.022f, 0.016f, 0.005f), 0.003f, way, 2);
            foreach (float z in Sides) s.Box(paint.Times(1.3f), At(side * (half.x - 0.03f), half.y, z * (half.z - 0.03f)), V(0.033f, half.y - 0.002f, 0.033f), 0.012f, way, 2);
        }
        s.Tube(paint.Times(0.6f), 0.009f, 10, At(-0.07f, half.y, half.z - 0.01f), At(-0.06f, half.y, half.z + 0.022f), At(0.06f, half.y, half.z + 0.022f), At(0.07f, half.y, half.z - 0.01f));
    }

    // Thick is half of it.
    static void Book(Sculpt s, Paint cover, Vector3 place, float turn, float thick)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        s.Box(Sheet, place + way * V(0.004f, thick, 0f), V(0.078f, thick - 0.004f, 0.111f), 0.002f, way, 1);
        foreach (float y in new[] { 0.003f, thick * 2f - 0.003f }) s.Box(cover, place + way * V(0f, y, 0f), V(0.085f, 0.003f, 0.118f), 0.002f, way, 1);
        s.Box(cover, place + way * V(-0.083f, thick, 0f), V(0.004f, thick, 0.118f), 0.003f, way, 2);
    }

    // Clothes where somebody stepped out of them.
    static void Heap(Sculpt s, Paint paint, Vector3 place, float turn, float halfX, float halfZ, float high)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        HallFurniture.Soft(s, paint, 33, 33, (r, c) =>
        {
            float x = 2f * c - 1f, z = 2f * r - 1f, far = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)), angle = Mathf.Atan2(z, x);
            // From a square to a shape without corners.
            Vector2 p = H(x, z).normalized * far * (1f + 0.13f * Mathf.Sin(angle * 3f + turn) + 0.07f * Mathf.Sin(angle * 5f));
            float crease = 0.5f + 0.5f * Mathf.Sin(p.x * 6f + 2.5f * Mathf.Sin(p.y * 4f + turn));
            return place + way * V(p.x * halfX, 0.008f + high * Mathf.Pow(1f - Mathf.Pow(far, 4f), 0.6f) * (0.35f + 0.65f * crease), p.y * halfZ);
        }, (r, c) => 0.9f + 0.1f * Mathf.Sin(r * 14f + c * 9f));
    }

    static void Letter(Sculpt s, Vector3 place, float turn)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        void Sheeted(Paint paint, float x0, float x1, float z0, float z1, float y) => Flat(s, paint, Vector3.up, place + way * V(x0, y, z0), place + way * V(x1, y, z0), place + way * V(x1, y, z1), place + way * V(x0, y, z1));
        Sheeted(Sheet, -0.075f, 0.075f, -0.105f, 0.105f, 0f);
        for (int i = 0; i < 8; i++) Sheeted(Ink, -0.06f, R(0.01f, 0.06f), 0.078f - i * 0.02f, 0.081f - i * 0.02f, 0.0015f);
    }

    // One. Points along +z.
    static Sculpt Shoe()
    {
        var s = new Sculpt();
        Paint canvas = Paint.Of("#3f8287", 0.15f).With(Pattern.Cloth, "#234b50", 1f), rubber = Paint.Of("#b9b09a", 0.3f);
        var upper = new Volume().Limb(V(0f, 0.05f, -0.085f), V(0.004f, 0.04f, 0.075f), 0.04f, 0.036f, 0.03f).Limb(V(0f, 0.055f, -0.09f), V(0f, 0.085f, -0.088f), 0.038f, 0.036f, 0.03f).Ball(V(0.006f, 0.036f, 0.08f), V(0.044f, 0.032f, 0.055f), 0.03f)
            .CarveLimb(V(0f, 0.15f, -0.08f), V(0f, 0.085f, -0.07f), 0.034f, 0.026f, 0.008f).CarveLimb(V(0f, 0.09f, -0.06f), V(0f, 0.1f, 0.01f), 0.024f, 0.018f, 0.01f).Cut(V(0f, 0.02f, 0f), Vector3.down);
        upper.Skin(s, canvas, 0.011f);
        new Volume().Limb(V(0f, 0.012f, -0.085f), V(0.005f, 0.012f, 0.085f), 0.045f, 0.05f).Cut(V(0f, 0.001f, 0f), Vector3.down).Cut(V(0f, 0.023f, 0f), Vector3.up).Skin(s, rubber, 0.012f);
        for (int i = 0; i < 4; i++) s.Tube(Linen, Enumerable.Range(0, 9).Select(k => upper.Touch(V(-0.024f + k * 0.006f, 0.2f, 0.024f + i * 0.014f + 0.003f * Mathf.Sin(k * 0.8f)), Vector3.down) + Vector3.up * 0.002f).ToArray(), _ => 0.0032f, 8);
        Vector3 knot = upper.Touch(V(0.024f, 0.2f, 0.024f), Vector3.down);
        s.Tube(Linen, new[] { knot + Vector3.up * 0.002f, V(0.045f, 0.055f, 0.016f), V(0.056f, 0.025f, 0.012f), V(0.066f, 0.006f, 0.022f), V(0.082f, 0.005f, 0.03f), V(0.1f, 0.005f, 0.022f), V(0.117f, 0.005f, 0.028f), V(0.13f, 0.005f, 0.05f) }, _ => 0.003f, 8);
        return s;
    }
}
