using System.Linq;
using UnityEngine;
using static Stonework;

// The mirror corridor: three tall dull mirrors, moonlight across them, and nobody in them but you should be there too. MirrorShade walks behind the wall, so that it is only seen through the glass.
public static class MirrorCorridor
{
    public const string Name = "Mirror corridor", ShadeName = "Shade";
    const string ScreenName = "Mirror corridor screen";
    const float Half = 1.5f, End = 7f, Spring = 3.1f, Top = 4.3f, Dado = 0.3f, GlassDeep = 0.09f, ShadeDeep = 0.045f, WindowLow = 2.15f, WindowHigh = 3f, WindowDeep = 0.3f;
    public static readonly float[] Mirrors = { -4f, 0f, 4f };
    // The one somebody broke, the one somebody covered, and where the small ones hang.
    const int Broken = 1, Covered = 2;
    const float SmallAt = -3.75f;
    static readonly float[] Windows = { -4f, 0.2f, 4f };
    static readonly StraightWay.Arm Out = new StraightWay.Arm(1f, -1.6f, 1.2f);

    static readonly Paint Wall = Paint.Of("#4a5058", 0.12f).With(Pattern.Plaster, "#2a2e34", 1f), Low = Paint.Of("#3b3f46", 0.2f).With(Pattern.Masonry, "#1f2226", 1f), Flag = Paint.Of("#3f434b", 0.45f).With(Pattern.Masonry, "#1e2126", 1.3f), Vault = Paint.Of("#363a42", 0.06f).With(Pattern.Masonry, "#1c1f24", 0.95f),
        Glass = Paint.Of("#6c7775", 0.72f, 0.15f, 0.06f), Dim = Paint.Of("#535d5b", 0.6f, 0.12f, 0.04f), Far = Paint.Of("#3d4645", 0.6f, 0.1f), Bright = Paint.Of("#8b9a9c", 0.6f, 0.1f, 0.14f), Blind = Paint.Of("#3a3026", 0.15f), Gilt = Paint.Of("#5c4524", 0.4f, 0.5f).With(Pattern.Metal, "#20170c", 2f), Moon = Paint.Of("#8fb4d0", 0.3f, 0f, 1.1f), Dark = Paint.Of("#0b0d10", 0.05f), Wood = Paint.Of("#241a14", 0.3f).With(Pattern.Wood, "#100a07", 1.2f),
        Gold = Paint.Of("#7d5c2a", 0.45f, 0.6f).With(Pattern.Metal, "#2a1d0d", 2f), Dust = Paint.Of("#7b7a74", 0.05f).With(Pattern.Cloth, "#43423e", 1f), Rope = Paint.Of("#5a4a32", 0.05f), Edge = Paint.Of("#a9bcc0", 0.8f, 0.1f, 0.1f), Blood = Paint.Of("#2a0807", 0.5f), Silver = Paint.Of("#6e6b63", 0.5f, 0.7f).With(Pattern.Metal, "#25231f", 2f), Tallow = Paint.Of("#a3967a", 0.4f);

    static WallFace Left => StraightWay.Side(-1f, Half);
    static WallFace Right => StraightWay.Side(1f, Half);
    static Rect MirrorAt(float u) => Rect.MinMaxRect(u - 0.55f, 0.55f, u + 0.55f, 2.75f);
    static Rect WindowAt(float u) => Rect.MinMaxRect(u - 0.18f, WindowLow, u + 0.18f, WindowHigh);

    public static readonly RoomPlan Plan = StraightWay.Plan(Name, Half, End, Top, Out, Windows.Select((u, i) => new RoomPlan.Lamp("Moon " + (i + 1), "#8db4dc", Right.At(u, (WindowLow + WindowHigh) / 2f + 0.1f, 0.05f), 7f, 16f, i == 1, 95f, Left.At(u, 0.4f, 0.2f))).Append(new RoomPlan.Lamp("Moon of the arm", "#8db4dc", Out.Wall(1f).At(Out.SlitAt(Half), 2.6f, 0.1f), 6f, 11f)).ToArray())
        .With(Screen(Left.At(2f, 0f), Left.Turn), Hideouts.Ledge(1, Right.At(-5.6f, 0.95f), Right.Turn), Hideouts.SideTable(2, 6, Right.At(3.4f, 0f), Right.Turn), Hideouts.Shelf(3, Right.At(1.9f, 1.2f), Right.Turn), Hideouts.WoodenBench(4, Right.At(5.5f, 0f), Right.Turn), Hideouts.Chest(5, Left.At(-5.9f, 0f), Left.Turn));

    // A folding mirror to stand behind, as large as Hideouts.Curtain.
    static RoomPlan.Piece Screen(Vector3 at, float turn) => Hideouts.Curtain(at, turn, ScreenName);

    public static GameObject Build()
    {
        Seed(55);
        var model = new Model(Name);
        var s = new Sculpt();
        StraightWay.Shell(s, Half, End, Spring, Top, Flag, Low, Vault);
        StraightWay.Wall(s, Left, End, Dado, Spring, Low, Wall, Low, Mirrors.Select(MirrorAt).ToArray());
        StraightWay.Wall(s, Right, End, Dado, Spring, Low, Wall, Low, Windows.Select(WindowAt).Append(Out.Mouth.Around).ToArray());
        StraightWay.Branch(s, Out, Half, Dado, Spring, Top, Flag, Low, Wall, Low, Vault, Low.Times(1.4f));
        StraightWay.Slit(s, Out, Half, Moon, Low);
        foreach (float u in Mirrors)
        {
            Rect hole = MirrorAt(u);
            Inside(s, Left, hole, Dark, GlassDeep);
            Mirror(s, hole, u == Mirrors[Broken]);
        }
        foreach (float u in Windows)
        {
            Rect hole = WindowAt(u);
            Inside(s, Right, hole, Low, WindowDeep);
            Flat(s, Moon, Right, hole.xMin, hole.xMax, hole.yMin, hole.yMax, -WindowDeep);
            s.Prism(Ironwork.Iron, Right.At(u, hole.yMin, -WindowDeep + 0.03f), H(0.012f, 0.012f), Right.At(u, hole.yMax, -WindowDeep + 0.03f), H(0.012f, 0.012f));
        }
        model.Part("Corridor", null, Vector3.zero, s);
        void Group(string name, WallFace f, float at, System.Action<Sculpt> what)
        {
            var part = new Sculpt();
            what(part);
            model.Part(name, null, f.At(at, 0f), part, Quaternion.Euler(0f, f.Turn, 0f));
        }
        for (int i = 0; i < Mirrors.Length; i++) Group("Frame", Left, Mirrors[i], i == Covered ? Plain : (System.Action<Sculpt>)Frame);
        Group("Shards", Left, Mirrors[Broken], Shards);
        foreach ((float from, float to) in new[] { (0f, 0.32f), (0.32f, 0.56f), (0.56f, 1f) }) Group("Cloth", Left, Mirrors[Covered], p => Cloth(p, from, to));
        Group("Ropes", Left, Mirrors[Covered], Ropes);
        Group("Small mirrors", Right, SmallAt, Small);
        model.Part(ShadeName, null, Left.At(0f, 0f, -ShadeDeep), Shade(), Quaternion.Euler(0f, Left.Turn, 0f)).gameObject.SetActive(false);
        return model.Save();
    }

    // ---- What hangs on the wall: origin on the wall, on the floor, +z goes into the corridor.

    static readonly Rect Hole = MirrorAt(0f);

    // Mouldings with mitred corners: from the glass outwards a bead, a hollow, a high round and an edge.
    static void Plain(Sculpt s)
    {
        Vector2[] profile = { H(-0.012f, -0.03f), H(-0.012f, 0.012f), H(0.004f, 0.026f), H(0.018f, 0.014f), H(0.04f, 0.018f), H(0.07f, 0.05f), H(0.095f, 0.064f), H(0.115f, 0.05f), H(0.122f, 0.03f), H(0.142f, 0.03f), H(0.146f, 0f) };
        Vector2[] corner = { H(Hole.xMin, Hole.yMin), H(Hole.xMax, Hole.yMin), H(Hole.xMax, Hole.yMax), H(Hole.xMin, Hole.yMax) }, away = { H(-1f, -1f), H(1f, -1f), H(1f, 1f), H(-1f, 1f) };
        for (int i = 0; i < 4; i++)
        {
            int next = (i + 1) % 4;
            Vector2 out_ = (away[i] + away[next]) / 2f;
            Vector3 Normal(int k)
            {
                Vector2 slope = profile[Mathf.Min(k + 1, profile.Length - 1)] - profile[Mathf.Max(k - 1, 0)];
                return V(-out_.x * slope.y * -1f, -out_.y * slope.y * -1f, 0f).normalized * -Mathf.Abs(slope.y) * Mathf.Sign(slope.y) / slope.magnitude + Vector3.forward * (slope.x / slope.magnitude);
            }
            s.Sheet(Gold, (r, c) =>
            {
                int k = Mathf.RoundToInt(r * (profile.Length - 1));
                Vector2 p = Vector2.Lerp(corner[i] + away[i] * profile[k].x, corner[next] + away[next] * profile[k].x, c);
                return (V(p.x, p.y, profile[k].y), Normal(k).normalized);
            }, profile.Length, 2);
            // Egg after egg in the hollow, and a few are missing.
            float along = (corner[next] - corner[i]).magnitude;
            int eggs = Mathf.RoundToInt(along / 0.062f);
            for (int k = 0; k < eggs; k++)
            {
                Vector2 p = Vector2.Lerp(corner[i] + away[i] * 0.029f, corner[next] + away[next] * 0.029f, (k + 0.5f) / eggs);
                if (Own(V(p.x, p.y, 0f), 241) < 0.07f) continue;
                s.Lathe(Gold.Times(1.15f), V(p.x, p.y, 0.014f), Vector3.forward, 6, H(0.0135f, 0f), H(0.0095f, 0.009f), H(0f, 0.013f));
            }
        }
        s.Shade(0, Tarnish);
    }

    static Color Tarnish(Vector3 p, Vector3 n, Color now) => now * Mathf.Lerp(0.35f, 1.25f, Flesh.Step(0.25f, 0.75f, Flesh.Noise(p, 9f))) * Mathf.Lerp(0.5f, 1.05f, Mathf.Clamp01(n.z + 0.1f));

    // A carved leaf that lifts off at its tip.
    static void Leaf(Sculpt s, Vector2 foot, float degrees, float length, float wide, float bend)
    {
        Vector2 way = H(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)), aside = H(-way.y, way.x);
        int first = s.Count;
        HallFurniture.Soft(s, Gold, 11, 9, (r, c) =>
        {
            float t = Mathf.Clamp01(r), x = (c - 0.5f) * 2f, lobes = 1f + 0.22f * Mathf.Sin(t * 19f) * Mathf.Abs(x);
            Vector2 p = foot + way * (length * t) + aside * (x * wide * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(0.12f + 0.88f * t) * Mathf.PI)), 0.7f) * lobes + bend * t * t);
            return V(p.x, p.y, 0.045f + 0.045f * Mathf.Sin(t * 2.6f) + 0.016f * (1f - x * x) - 0.012f * Mathf.Abs(Mathf.Cos(x * 4.7f)) + 0.02f * t * t);
        }, (r, c) => 0.7f + 0.45f * Mathf.Abs(Mathf.Cos((c - 0.5f) * 9.4f)));
        // Whichever way it was turned, it is seen from the front.
        if (s.Normals[first + 49].z < 0f) s.Reshape(first, s.Count, (p, n) => (p, -n));
    }

    static void Scroll(Sculpt s, Vector2 heart, float size, float way, float start)
    {
        s.Tube(Gold, Enumerable.Range(0, 23).Select(i => i / 22f).Select(t => { float a = start + way * t * 9.4f, r = size * Mathf.Lerp(0.12f, 1f, t); return V(heart.x + Mathf.Cos(a) * r, heart.y + Mathf.Sin(a) * r, 0.055f + 0.03f * (1f - t)); }).ToArray(), t => Mathf.Lerp(0.007f, 0.015f, t), 6);
        s.Lathe(Gold, V(heart.x, heart.y, 0.06f), Vector3.forward, 8, H(0.016f, 0f), H(0.013f, 0.03f), H(0f, 0.038f));
    }

    static void Frame(Sculpt s)
    {
        Plain(s);
        int first = s.Count;
        foreach (float x in Sides) foreach (float y in Sides)
        {
            Vector2 at = H(x * (Hole.width / 2f + 0.06f), y > 0f ? Hole.yMax + 0.06f : Hole.yMin - 0.06f);
            float mid = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            Leaf(s, at - H(x, y) * 0.05f, mid, 0.19f, 0.055f, 0f);
            foreach (float side in Sides) Leaf(s, at - H(x, y) * 0.04f, mid + side * 118f, 0.23f, 0.042f, side * -0.03f);
            s.Lathe(Gold, V(at.x, at.y, 0.06f), Vector3.forward, 10, H(0.034f, 0f), H(0.036f, 0.02f), H(0.02f, 0.034f), H(0f, 0.038f));
        }
        // The crest: a shell between two scrolls, and leaves that fall down from it.
        Vector2 top = H(0f, Hole.yMax + 0.1f);
        for (int i = 0; i < 7; i++) Leaf(s, top, 90f + (i - 3) * 23f, 0.21f - 0.012f * Mathf.Abs(i - 3), 0.03f, 0f);
        foreach (float side in Sides)
        {
            Scroll(s, top + H(side * 0.27f, 0.045f), 0.075f, -side, side > 0f ? 0.3f : Mathf.PI - 0.3f);
            Leaf(s, top + H(side * 0.3f, -0.01f), side > 0f ? -8f : 188f, 0.2f, 0.035f, side * -0.035f);
        }
        s.Lathe(Gold, V(top.x, top.y, 0.06f), Vector3.forward, 12, H(0.045f, 0f), H(0.047f, 0.025f), H(0.028f, 0.045f), H(0f, 0.05f));
        // Below it something was carved that nobody kept clean.
        for (int i = 0; i < 3; i++) Leaf(s, H(0f, Hole.yMin - 0.05f), -90f + (i - 1) * 62f, 0.13f, 0.034f, 0f);
        s.Shade(first, Tarnish);
    }

    // What fell out of it, and what it was thrown with.
    static void Shards(Sculpt s)
    {
        for (int i = 0; i < 22; i++)
        {
            Vector3 seed = V(i, 0f, 0f);
            float far = 0.12f + 0.62f * Own(seed, 251) * Own(seed, 252), x = (Own(seed, 253) - 0.5f) * 1.3f, size = Mathf.Lerp(0.03f, 0.13f, Mathf.Pow(Own(seed, 254), 2f)), turn = Own(seed, 255) * 360f;
            Vector2[] shape = Enumerable.Range(0, 3 + i % 2).Select(k => { float a = (k + 0.5f * Own(seed, 256 + k)) * 2f * Mathf.PI / (3 + i % 2); return H(Mathf.Cos(a) * size * (k == 0 ? 1.5f : 0.75f), Mathf.Sin(a) * size); }).ToArray();
            int first = s.Count;
            var flat = new WallFace(Vector3.zero, Vector3.right, Vector3.back, Vector3.up);
            Stone(s, i % 3 == 0 ? Edge : Bright, flat, 0f, 0.004f, 0.0012f, shape);
            // The large ones stand against the wall.
            bool isUp = i < 3;
            s.Move(first, isUp ? V(x * 0.7f, 0.1f, 0.05f) : V(x, 0.006f + 0.001f * (i % 3), far), isUp ? Quaternion.Euler(78f, 0f, 0f) * Quaternion.Euler(0f, turn, 0f) : Quaternion.Euler(0f, turn, 0f), isUp ? 1.8f : 1f);
        }
        // A candlestick, bent.
        int stick = s.Count;
        s.Lathe(Silver, Vector3.zero, Vector3.up, 16, H(0f, 0f), H(0.075f, 0f), H(0.078f, 0.01f), H(0.05f, 0.025f), H(0.022f, 0.045f), H(0.016f, 0.09f), H(0.026f, 0.11f), H(0.017f, 0.13f), H(0.015f, 0.21f), H(0.034f, 0.235f), H(0.036f, 0.245f), H(0.018f, 0.247f), H(0.018f, 0.28f), H(0.012f, 0.28f));
        s.Lathe(Tallow, V(0f, 0.27f, 0f), Vector3.up, 9, H(0.012f, 0f), H(0.0125f, 0.05f), H(0.007f, 0.058f), H(0f, 0.052f));
        s.Move(stick, V(0.42f, 0.076f, 0.42f), Quaternion.Euler(0f, 38f, 0f) * Quaternion.Euler(90f, 0f, 0f), 1f);
        var floor = new WallFace(Vector3.zero, Vector3.right, Vector3.back, Vector3.up);
        StraightWay.Blot(s, Blood, floor, -0.12f, -0.36f, 0.005f, 0.07f, 0.05f, 2f);
        // Away from the mirror, always less.
        for (int i = 0; i < 6; i++) StraightWay.Blot(s, Blood, floor, -0.2f - 0.1f * i, -0.5f - 0.1f * i, 0.0045f, 0.022f - 0.0025f * i, 0.03f - 0.003f * i, i);
    }

    // Hung over it so that nobody looks in. Now somebody in there wants to look out. From and to: which part of its height.
    static void Cloth(Sculpt s, float from, float to)
    {
        var body = new PressedCloth();
        const float high = 2.7f, half = 0.78f, top = 2.98f;
        Vector3 At(float r, float c)
        {
            float x = (c - 0.5f) * 2f * half * (1f + 0.05f * r), y = top - high * r - 0.05f * Mathf.Sin(c * 5f + 1f) * r, out_ = body.At(-x, y - 2.42f), edge = Mathf.Clamp01((Mathf.Abs(x) - 0.62f) / 0.12f);
            float fold = (0.012f + 0.03f * r) * Mathf.Sin(c * 27f + 1.5f * r) * Mathf.Clamp01(1f - out_ * 9f) + 0.02f * Mathf.Sin(c * 11f);
            return V(x, y, Mathf.Lerp(0.03f, 0.1f, Mathf.Clamp01(r * 14f)) - 0.045f * edge + Mathf.Max(fold, -0.02f) + out_ * 1.35f);
        }
        HallFurniture.Soft(s, Dust, Mathf.CeilToInt(200f * (to - from)), 150, (r, c) => At(Mathf.Lerp(from, to, r), c), (r, c) => 0.85f + 0.16f * Mathf.Sin(c * 27f + 1.5f * Mathf.Lerp(from, to, r)) + 0.05f * Mathf.Sin(c * 60f));
        s.Shade(0, (p, n, now) => Color.Lerp(now * (0.75f + 0.4f * Flesh.Noise(p, 3f)), Blind.Color * 0.6f, 0.7f * Flesh.Bell(p.x + 0.02f, 0.05f) * Flesh.Bell(p.y - 1.52f, 0.04f)));
    }

    // It was tied up twice. One of the two gave way.
    static void Ropes(Sculpt s)
    {
        foreach ((float y, bool isTorn) in new[] { (0.72f, false), (2.62f, false), (1.2f, true) })
        {
            if (!isTorn) s.Tube(Rope, Enumerable.Range(0, 15).Select(i => i / 14f).Select(t => V(Mathf.Lerp(-0.84f, 0.84f, t), y - 0.03f * Mathf.Sin(t * Mathf.PI) + 0.004f * Mathf.Sin(t * 40f), 0.02f + 0.15f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 0.3f))).ToArray(), _ => 0.011f, 6);
            foreach (float side in Sides)
            {
                Vector3 nail = V(side * 0.85f, y, 0f);
                s.Tube(Ironwork.Iron, 0.006f, 5, nail, nail + V(0f, 0.004f, 0.045f));
                Ironwork.Hoop(s, Rope, nail + V(0f, 0f, 0.024f), Vector3.forward, 0.016f, 0.009f, 10, 5);
                if (isTorn) s.Tube(Rope, new[] { nail + V(0f, -0.014f, 0.024f), nail + V(-side * 0.02f, -0.2f, 0.03f), nail + V(side * 0.015f, -0.42f - 0.1f * side, 0.035f), nail + V(-side * 0.01f, -0.5f - 0.1f * side, 0.04f) }, t => t < 0.9f ? 0.011f : 0.016f, 6);
            }
        }
        s.Tube(Rope, Enumerable.Range(0, 26).Select(i => i / 25f).Select(t => V(-0.3f + 0.75f * t + 0.09f * Mathf.Cos(t * 17f), 0.012f, 0.36f + 0.09f * Mathf.Sin(t * 17f))).ToArray(), _ => 0.011f, 6);
    }

    // Somebody brought his own, because the large ones lie. In one of them somebody stands.
    static void Small(Sculpt s)
    {
        (float u, float v, float a, float b, bool isRound, bool isGold)[] all = { (-0.34f, 1.62f, 0.12f, 0.165f, true, true), (-0.02f, 1.42f, 0.14f, 0.19f, false, false), (0.27f, 1.68f, 0.09f, 0.09f, true, false), (0.33f, 1.32f, 0.115f, 0.15f, true, true), (-0.33f, 1.2f, 0.1f, 0.13f, false, true), (-0.03f, 1.8f, 0.08f, 0.1f, true, false), (0.02f, 1.03f, 0.085f, 0.085f, true, true) };
        for (int n = 0; n < all.Length; n++)
        {
            (float u, float v, float a, float b, bool isRound, bool isGold) = all[n];
            int first = s.Count;
            Paint metal = isGold ? Gold : Silver;
            const int points = 26;
            Vector2 Rim(int i, float grow)
            {
                float w = i * 2f * Mathf.PI / points, x = Mathf.Cos(w), y = Mathf.Sin(w);
                float square = isRound ? 1f : 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 7f) + Mathf.Pow(Mathf.Abs(y), 7f), 1f / 7f);
                return H(x * square * (a + grow), y * square * (b + grow));
            }
            // A dull glass: paler where it catches the window.
            int heart = s.Add(V(-a * 0.25f, b * 0.3f, 0.012f), Vector3.forward, Bright);
            for (int i = 0; i < points; i++) { Vector2 p = Rim(i, 0f); s.Add(V(p.x, p.y, 0.012f), Vector3.forward, p.y > 0f ? Glass : Dim); }
            for (int i = 0; i < points; i++) s.Triangle(heart, heart + 1 + i, heart + 1 + (i + 1) % points);
            Vector2[] profile = { H(-0.003f, 0.01f), H(0.004f, 0.022f), H(0.014f, 0.026f), H(0.024f, 0.018f), H(0.028f, 0f) };
            HallFurniture.Soft(s, metal, 9, points + 1, (r, c) =>
            {
                float t = Mathf.Clamp01(r) * 4f, i = c * points;
                int k = Mathf.Min(3, (int)t), low = Mathf.FloorToInt(i);
                Vector2 q = Vector2.Lerp(profile[k], profile[k + 1], t - k), p = Vector2.Lerp(Rim(low, q.x), Rim(low + 1, q.x), i - low);
                return V(p.x, p.y, q.y + 0.003f * Mathf.Sin(i * 2.4f));
            }, (r, c) => 0.8f + 0.4f * Mathf.Abs(Mathf.Sin(c * points * 1.57f)));
            Ironwork.Hoop(s, metal, V(0f, b + 0.036f, 0.01f), Vector3.forward, 0.013f, 0.0035f, 10, 4);
            // In every one of them a corridor without anybody. Except in this one.
            if (n == 1)
            {
                Flat(s, Dark, Vector3.forward, Enumerable.Range(0, 14).Select(i => i * Mathf.PI / 7f).Select(w => V(0.012f + 0.027f * Mathf.Cos(w), 0.035f + 0.036f * Mathf.Sin(w), 0.0135f)).ToArray());
                Flat(s, Dark, Vector3.forward, V(0f, 0.008f, 0.0135f), V(0.024f, 0.008f, 0.0135f), V(0.03f, -0.012f, 0.0135f), V(0.068f, -0.032f, 0.0135f), V(0.084f, -0.184f, 0.0135f), V(-0.062f, -0.184f, 0.0135f), V(-0.05f, -0.032f, 0.0135f), V(-0.008f, -0.012f, 0.0135f));
            }
            // Cracked right across.
            if (n == 3) foreach ((Vector2 p, Vector2 q) in new[] { (H(-0.1f, 0.05f), H(0.02f, 0.01f)), (H(0.02f, 0.01f), H(0.09f, 0.07f)), (H(0.02f, 0.01f), H(0.03f, -0.13f)) }) s.Beam(Edge, V(p.x, p.y, 0.0125f), V(q.x, q.y, 0.0125f), 0.0012f, 0.0012f);
            s.Move(first, V(u, v, 0.006f), Quaternion.Euler(-5f, 0f, (n * 37 % 11 - 5) * 1.6f), 1f);
        }
    }

    static void Inside(Sculpt s, WallFace f, Rect hole, Paint paint, float deep)
    {
        foreach (float u in new[] { hole.xMin, hole.xMax }) Flat(s, paint, f.Right * (hole.center.x - u), f.At(u, hole.yMin), f.At(u, hole.yMax), f.At(u, hole.yMax, -deep), f.At(u, hole.yMin, -deep));
        foreach (float v in new[] { hole.yMin, hole.yMax }) Flat(s, paint, f.Up * (hole.center.y - v), f.At(hole.xMin, v), f.At(hole.xMax, v), f.At(hole.xMax, v, -deep), f.At(hole.xMin, v, -deep));
    }

    // Painted: the corridor as it lies in there, grey and a little askew, and the blind spots of a glass that is as old as the house. From 0 to 1 across and up.
    static void Mirror(Sculpt s, Rect hole, bool isBroken)
    {
        float layer = -GlassDeep, turn = 0.05f * Mathf.Sin(hole.center.x * 5f);
        int drawn = 0;
        float Next() => Own(V(hole.center.x, drawn++ / 97f, 0f), 7);
        void Shape(Paint paint, params Vector2[] corners)
        {
            Flat(s, paint, Left.Out, corners.Select(c => Left.At(Mathf.Lerp(hole.xMin, hole.xMax, c.x), Mathf.Lerp(hole.yMin, hole.yMax, c.y), layer)).ToArray());
            layer += 0.0015f;
        }
        Vector2 a = H(0.36f + turn, 0.36f), b = H(0.6f + turn, 0.36f), c = H(0.6f + turn, 0.66f), d = H(0.36f + turn, 0.66f);
        Shape(Glass, H(0f, 0f), H(1f, 0f), H(1f, 1f), H(0f, 1f));
        Shape(Dim, H(0f, 0f), H(1f, 0f), b, a);
        Shape(Dim.Times(0.85f), H(0f, 1f), d, c, H(1f, 1f));
        Shape(Far, a, b, H(b.x, 0.55f), H((a.x + b.x) / 2f, 0.62f), H(a.x, 0.55f));
        Shape(Bright, H(0.78f + turn, 0.55f), H(0.86f + turn, 0.53f), H(0.86f + turn, 0.82f), H(0.78f + turn, 0.77f));
        Shape(Bright.Times(0.8f), H(0.68f + turn, 0.54f), H(0.71f + turn, 0.535f), H(0.71f + turn, 0.71f), H(0.68f + turn, 0.69f));
        // From the edges in, and a few in the middle.
        for (int i = 0; i < 16; i++)
        {
            float t = i / 16f * 4f, along = t % 1f, size = Mathf.Lerp(0.07f, 0.2f, Next());
            bool isEdge = i % 4 != 3;
            Vector2 at = !isEdge ? H(Mathf.Lerp(0.15f, 0.85f, Next()), Mathf.Lerp(0.1f, 0.9f, Next())) : t < 1f ? H(along, 0f) : t < 2f ? H(1f, along) : t < 3f ? H(1f - along, 1f) : H(0f, 1f - along);
            if (!isEdge) size *= 0.35f;
            Shape(Blind, Enumerable.Range(0, 7).Select(k => k * 2f * Mathf.PI / 7f).Select(w => { float r = size * Mathf.Lerp(0.6f, 1.2f, Next()); return H(Mathf.Clamp01(at.x + r * Mathf.Cos(w)), Mathf.Clamp01(at.y + 0.6f * r * Mathf.Sin(w))); }).ToArray());
        }
        if (!isBroken) return;
        // Hit once, at the height of a face: black where it fell out, and cracks to every side.
        const int rays = 13;
        Vector2 hit = H(0.55f, 0.6f);
        Vector2 On(int ray, float far)
        {
            float a = (ray % rays + 0.55f * Own(V(ray % rays, 0f, 0f), 261)) * 2f * Mathf.PI / rays;
            // To the edge of the glass at most.
            Vector2 way = H(Mathf.Cos(a), Mathf.Sin(a) * 0.46f);
            float most = Mathf.Min(way.x > 0f ? (1f - hit.x) / way.x : -hit.x / way.x, way.y > 0f ? (1f - hit.y) / way.y : -hit.y / way.y);
            return hit + way * Mathf.Min(far * (0.75f + 0.5f * Own(V(ray % rays, far, 0f), 262)), most);
        }
        Vector3 Place(Vector2 p) => Left.At(Mathf.Lerp(hole.xMin, hole.xMax, p.x), Mathf.Lerp(hole.yMin, hole.yMax, p.y), layer);
        float[] rings = { 0f, 0.13f, 0.3f, 0.52f, 2f };
        for (int ray = 0; ray < rays; ray++) for (int ring = 0; ring < 3; ring++)
            if (ring == 0 || Own(V(ray, ring, 0f), 263) < 0.62f - 0.24f * ring) Flat(s, Dark, Left.Out, Place(On(ray, rings[ring])), Place(On(ray + 1, rings[ring])), Place(On(ray + 1, rings[ring + 1])), Place(On(ray, rings[ring + 1])));
        layer += 0.002f;
        void Crack(Vector2 p, Vector2 q)
        {
            Vector3 one = Place(p), two = Place(q), aside = Vector3.Cross(two - one, Left.Out).normalized * 0.0028f;
            if ((two - one).magnitude > 0.01f) Flat(s, Edge, Left.Out, one - aside, one + aside, two + aside * 0.4f, two - aside * 0.4f);
        }
        for (int ray = 0; ray < rays; ray++) for (int ring = 0; ring < 4; ring++)
        {
            if (ring > 0) Crack(On(ray, rings[ring]), On(ray, rings[ring + 1]));
            if (ring < 3 && ring > 0) Crack(On(ray, rings[ring]), On(ray + 1, rings[ring]));
        }
    }

    // Flat, as somebody a dull mirror hardly shows: a head that hangs a little, shoulders, and a long dress. No face.
    static Sculpt Shade()
    {
        var s = new Sculpt();
        Flat(s, Dark, Vector3.forward, Enumerable.Range(0, 8).Select(i => i * Mathf.PI / 4f).Select(a => V(0.03f + 0.09f * Mathf.Cos(a), 1.6f + 0.125f * Mathf.Sin(a), 0f)).ToArray());
        var half = new[] { H(0.045f, 1.52f), H(0.055f, 1.43f), H(0.19f, 1.36f), H(0.2f, 0.95f), H(0.17f, 0.9f), H(0.27f, 0.1f) };
        for (int i = 1; i < half.Length; i++) Flat(s, Dark, Vector3.forward, V(-half[i - 1].x, half[i - 1].y, 0f), V(half[i - 1].x, half[i - 1].y, 0f), V(half[i].x, half[i].y, 0f), V(-half[i].x, half[i].y, 0f));
        return s;
    }

    static GameObject ScreenModel()
    {
        const float half = 0.6f, deep = 0.76f, high = 2.15f, gap = 0.03f;
        var model = new Model(ScreenName);
        void Panel(Sculpt s, Vector3 from, Vector3 to)
        {
            Vector3 along = to - from, away = Vector3.Cross(Vector3.up, along).normalized;
            float wide = along.magnitude;
            // The glass looks away from whoever stands behind it.
            var f = new WallFace(from, along, away);
            var hole = Rect.MinMaxRect(0.05f, 0.16f, wide - 0.05f, high - 0.08f);
            Flat(s, Glass, f, hole.xMin, hole.xMax, hole.yMin, hole.yMax, 0.004f);
            Flat(s, Wood.Times(0.5f), away * -1f, f.At(0f, 0.1f, -0.008f), f.At(wide, 0.1f, -0.008f), f.At(wide, high, -0.008f), f.At(0f, high, -0.008f));
            foreach (float u in new[] { 0.025f, wide - 0.025f }) s.Beam(Wood, f.At(u, 0f), f.At(u, high), 0.05f, 0.04f);
            foreach (float v in new[] { 0.12f, high - 0.04f }) s.Beam(Wood, f.At(0f, v), f.At(wide, v), 0.08f, 0.035f);
        }
        var still = new Sculpt();
        Panel(still, V(half, 0f, deep), V(half, 0f, 0f));
        Panel(still, V(-half, 0f, 0f), V(-half, 0f, deep));
        Panel(still, V(-half, 0f, deep), V(-gap, 0f, deep));
        model.Part("Screen", null, Vector3.zero, still);
        var leaf = new Sculpt();
        Panel(leaf, V(gap - half, 0f, 0f), Vector3.zero);
        model.Part("Leaf", null, V(half, 0f, deep), leaf);
        return model.Save();
    }

    public static GameObject[] Things() => new[] { ScreenModel() };
}
