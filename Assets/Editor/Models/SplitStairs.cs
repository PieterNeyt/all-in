using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// A corridor that splits: left goes up, right goes down, and both go around a corner before you see where they end.
// You come in at Previous, walking towards +z. The origin lies between the two mouths, on the floor of the landing.
public static partial class SplitStairs
{
    public const string Name = "Split stairs";

    const float Start = -6.5f, Narrow = 2.2f, Wide = 3.7f, Half = RoomPlan.HoleWide / 2f, Pier = Wide - 2f * Half;
    const float Spring = 3.85f, Top = 4.75f, NarrowTop = 4.9f, WideTop = 5.9f;
    const float Radius = 5f, Arc = Radius * Mathf.PI / 2f, End = Arc + 1.6f;
    const int Steps = 22;
    const float First = 0.25f, Going = 0.33f, Rise = 0.165f;

    static readonly Paint Rock = Weathered("#77716c", "#4c4742"), Pale = Weathered("#938b82", "#665f57"), Slab = Weathered("#645e58", "#403b37", 0.3f), Joint = Paint.Of("#1b191c", 0.05f),
        Statue = Weathered("#5f5a54", "#37332f"), Black = Paint.Of("#040304", 0.02f), Bone = Paint.Of("#a59a80", 0.3f), Iron = Castle.Iron, Rope = Paint.Of("#4a3d2c", 0.05f), Dried = Paint.Of("#3a0707", 0.3f), Tallow = Paint.Of("#a3967a", 0.4f), Flame = Paint.Of("#ffb35c", 0.3f, 0f, 3f);

    static readonly Arch Section = new Arch(0f, Half, 0f, Spring, Top);

    // ---- One way: the left one has side -1 and goes up, the right one 1 and goes down. Along is measured on the middle line, aside away from the bend.

    static Vector3 On(float side, float along, float aside, float up = 0f)
    {
        float far = Radius + aside, middle = Pier + Half + Radius, y = Level(side, along) + up;
        if (along > Arc) return V(side * (middle + along - Arc), y, far);
        float a = along / Radius;
        return V(side * (middle - far * Mathf.Cos(a)), y, far * Mathf.Sin(a));
    }

    // The slope that the steps follow.
    static float Level(float side, float along) => -side * Rise * Mathf.Clamp((along - First) / Going, 0f, Steps);

    static readonly RoomPlan.Port[] Ports =
    {
        new RoomPlan.Port("Previous", V(0f, 0f, Start - RoomPlan.WallThick), 180f),
        new RoomPlan.Port("Next", On(-1f, End + RoomPlan.WallThick, 0f), -90f),
        new RoomPlan.Port("Hall", On(1f, End + RoomPlan.WallThick, 0f), 90f),
    };

    static readonly (float side, float along)[] Torches = { (-1f, 2.6f), (-1f, 6.6f), (1f, 2.6f) };
    static WallFace Flare(float side) => new WallFace(V(side * Narrow, 0f, Start), V(side * (Wide - Narrow), 0f, -Start), V(-side, 0f, 0f));
    static float FlareLong => H(Wide - Narrow, Start).magnitude;

    static IEnumerable<RoomPlan.Spot> Lit()
    {
        foreach ((float side, float along) in Torches)
        {
            Vector3 at = On(side, along, Half, 2f), away = On(side, along, 0f, 2f) - at;
            yield return new RoomPlan.Spot(RitualThings.TorchName, at, Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg);
        }
    }

    static IEnumerable<RoomPlan.Lamp> Lamps()
    {
        foreach ((float side, float along) in Torches) yield return new RoomPlan.Lamp("Torch light", "#ff8f3c", On(side, along, Half - 0.3f, 2.45f), 7f, side < 0f ? 10f : 6f);
        yield return new RoomPlan.Lamp("Candle light", "#ffa552", V(0f, 0.9f, -2.4f), 6.5f, 6f, true);
        // What waits below is not warm.
        yield return new RoomPlan.Lamp("Cold light", "#6f93a8", On(1f, End - 0.7f, 0f, 2.6f), 6f, 4f);
    }

    // A box for every step, and walls that go round in Bends pieces. Everything reaches a little into the next piece.
    static IEnumerable<RoomPlan.Box> Solid()
    {
        const int bends = 8;
        const float past = End + RoomPlan.WallThick, thick = 0.4f, tall = 6f;
        RoomPlan.Box Along(string name, float side, float a, float b, float aside, float wide, float low, float high)
        {
            Vector3 from = On(side, a, aside), to = On(side, b, aside);
            (from.y, to.y) = (0f, 0f);
            return new RoomPlan.Box(name, (from + to) / 2f + Vector3.up * ((low + high) / 2f), V(wide, high - low, (to - from).magnitude + 0.06f), V(0f, Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg, 0f));
        }
        yield return new RoomPlan.Box("Floor", V(0f, -0.1f, (Start - RoomPlan.WallThick + First) / 2f), V(2f * (Wide + thick), 0.2f, First - Start + RoomPlan.WallThick));
        yield return new RoomPlan.Box("Ceiling", V(0f, tall + 0.1f, Start / 2f), V(2f * (Wide + thick), 0.2f, -Start));
        yield return new RoomPlan.Box("Pier", V(0f, tall / 2f, 0.25f), V(2f * Pier, tall, 0.5f));
        yield return new RoomPlan.Box("Above the mouths", V(0f, (Top + tall) / 2f, 0.25f), V(2f * Wide, tall - Top, 0.5f));
        yield return new RoomPlan.Box("Guide", V(0f, 1.1f, -0.4f), V(1f, 2.2f, 0.84f));
        foreach (RoomPlan.Box box in SolidWall("Wall right", V(Narrow, 0f, Start), V(Wide, 0f, 0f), tall).Concat(SolidWall("Wall left", V(-Wide, 0f, 0f), V(-Narrow, 0f, Start), tall)).Concat(SolidWall("Back", V(-Narrow, 0f, Start), V(Narrow, 0f, Start), tall, Narrow))) yield return box;
        foreach (float side in Sides)
        {
            for (int i = 0; i < Steps; i++)
            {
                float top = -side * (i + 1) * Rise, a = First + i * Going;
                yield return Along("Step", side, a, a + Going, 0f, 2f * Half + 0.1f, top - 0.4f, top);
            }
            float last = -side * Steps * Rise;
            yield return Along("Landing", side, First + Steps * Going, past, 0f, 2f * Half + 0.1f, last - 0.4f, last);
            for (int i = 0; i < bends; i++)
            {
                float a = past * i / bends, b = past * (i + 1f) / bends, one = Level(side, a), other = Level(side, b), low = Mathf.Min(one, other), high = Mathf.Max(one, other);
                foreach (float wall in Sides) yield return Along("Wall of the stair", side, a, b, wall * (Half + thick / 2f), thick, low - 0.4f, high + Top);
                yield return Along("Ceiling of the stair", side, a, b, 0f, 2f * Half, high + Top, high + Top + 0.2f);
            }
        }
    }

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (Pier + Half + Radius + End - Arc + RoomPlan.WallThick), Steps * Rise + Top + 0.3f, 2f * (Radius + Half + RoomPlan.WallThick)),
        Ports = Ports,
        Solid = Solid().Concat(SolidThings()).ToArray(),
        Lamps = Lamps().ToArray(),
        Things = Lit().ToArray(),
    }.With(Hideouts.Cupboard(Flare(-1f).At(2.3f, 0f), Flare(-1f).Turn), Hideouts.StoneBench(Flare(1f).At(2.4f, 0f), Flare(1f).Turn), Hideouts.WoodenBench(1, Flare(-1f).At(0.8f, 0f), Flare(-1f).Turn), Hideouts.Shelf(2, Flare(-1f).At(3.8f, 1.2f), Flare(-1f).Turn),
        Hideouts.SideTable(3, 6, Flare(1f).At(4.6f, 0f), Flare(1f).Turn), Hideouts.Ledge(4, Flare(1f).At(0.9f, 0.95f), Flare(1f).Turn), Hideouts.Bin(5, Flare(-1f).At(5.2f, 0f), Flare(-1f).Turn));

    public static GameObject[] Things() => Array.Empty<GameObject>();

    // ---- What is seen

    public static GameObject Build()
    {
        Seed(1666);
        var model = new Model(Name);
        var floor = new Sculpt();
        Floor(floor, Slab, Start, 0f, 0.65f, z => (-Broad(z) - 0.1f, Broad(z) + 0.1f));
        Flat(floor, Slab.Times(0.7f), Vector3.up, V(-Wide, -0.004f, -0.02f), V(Wide, -0.004f, -0.02f), V(Wide, -0.004f, 0.3f), V(-Wide, -0.004f, 0.3f));
        model.Part("Floor", null, Vector3.zero, floor);
        var walls = new Sculpt();
        Landing(walls);
        model.Part("Walls", null, Vector3.zero, walls);
        foreach (float side in Sides)
        {
            var s = new Sculpt();
            Stair(s, side);
            Sidewall(s, side, Half, 0.7f);
            Sidewall(s, side, -Half, 0.9f);
            Ceiling(s, side);
            Handrail(s, side);
            if (side > 0f) Trail(s);
            // Down it gets wet, dark and green. Up it stays dry.
            if (side > 0f) s.Shade(0, (p, n, now) =>
            {
                float deep = Flesh.Step(0f, 4.2f, On(1f, 0f, 0f).y + 3.2f - p.y + 1f), damp = Flesh.Step(0.45f, 0.7f, Field(V(p.x * 2f, p.y * 0.5f, p.z * 2f), 0.9f, 77));
                Color cold = Color.Lerp(Color.white, new Color(0.45f, 0.56f, 0.52f), deep) * (1f - 0.4f * deep * damp);
                return new Color(now.r * cold.r, now.g * cold.g, now.b * cold.b, now.a);
            });
            model.Part(side < 0f ? "Way up" : "Way down", null, Vector3.zero, s);
        }
        var guide = new Sculpt();
        Guide(guide);
        model.Part("Guide", null, Vector3.zero, guide);
        Luggage(model);
        return model.Save();
    }

    static float Broad(float z) => Mathf.Lerp(Narrow, Wide, Mathf.InverseLerp(Start, 0f, z));
    static Arch Big(float z) => new Arch(0f, Broad(z), 0f, Spring, Mathf.Lerp(NarrowTop, WideTop, Mathf.InverseLerp(Start, 0f, z)));

    static float High(Arch arch, float x)
    {
        Vector2[] curve = arch.Curve(40);
        for (int i = 1; i < curve.Length; i++) if (x <= curve[i].x) return Mathf.Lerp(curve[i - 1].y, curve[i].y, Mathf.InverseLerp(curve[i - 1].x, curve[i].x, x));
        return arch.Spring;
    }

    static void Landing(Sculpt s)
    {
        foreach (float side in Sides)
        {
            Wall(s, Flare(side), 0f, FlareLong, 0f, Spring, Rock, Joint, 0.42f);
            Seam(s, Joint, V(side * Narrow, 0f, Start), V(side, 0f, -1f), Spring);
        }
        var back = new WallFace(V(0f, 0f, Start), Vector3.right, Vector3.forward);
        Wall(s, back, -Narrow, Narrow, 0f, Spring, Rock, Joint, 0.42f, Hole(0f));
        Passage(s, back, 0f, Rock, Slab);
        const int pieces = 10, cuts = 4;
        Vector2[] end = Big(Start).Curve(pieces);
        for (int i = 0; i < pieces; i++) Flat(s, Rock.Times(0.8f), Vector3.forward, V(end[i].x, Spring, Start), V(end[i + 1].x, Spring, Start), V(end[i + 1].x, end[i + 1].y, Start), V(end[i].x, end[i].y, Start));
        for (int k = 0; k < cuts; k++)
        {
            float z0 = Start * (1f - k / (float)cuts), z1 = Start * (1f - (k + 1f) / cuts);
            Vector2[] a = Big(z0).Curve(pieces), b = Big(z1).Curve(pieces);
            for (int i = 0; i < pieces; i++) Flat(s, Rock.Times(R(0.62f, 0.78f)), V(-a[i].x - a[i + 1].x, -2f, 0f), V(a[i].x, a[i].y, z0), V(a[i + 1].x, a[i + 1].y, z0), V(b[i + 1].x, b[i + 1].y, z1), V(b[i].x, b[i].y, z1));
            if (k > 0) Rib(s, Pale, a.Select(p => V(p.x, p.y - 0.05f, z0)).ToArray(), i => V(-a[i].x - a[i + 1].x, -2f, 0f), 0.13f, 0.12f);
        }
        // Between the two mouths and above them.
        var front = new WallFace(Vector3.zero, Vector3.right, Vector3.back);
        Wall(s, front, -Pier, Pier, 0f, Spring, Rock, Joint, 0.42f);
        Arch big = Big(0f);
        void Above(float x0, float y0, float x1, float y1) => Flat(s, Rock.Times(R(0.72f, 0.82f)), Vector3.back, V(x0, y0, 0f), V(x1, y1, 0f), V(x1, High(big, x1), 0f), V(x0, High(big, x0), 0f));
        Above(-Pier, Spring, 0f, Spring);
        Above(0f, Spring, Pier, Spring);
        foreach (float side in Sides)
        {
            var mouth = new Arch(side * (Pier + Half), Half, 0f, Spring, Top);
            Vector2[] curve = mouth.Curve(10);
            for (int i = 0; i < 10; i++) Above(curve[i].x, curve[i].y, curve[i + 1].x, curve[i + 1].y);
            ArchStones(s, front, mouth, Pale, 0.24f, -0.02f, 0.08f, 12);
        }
    }

    // Two slabs to a step, and the joint never above the one below.
    static void Stair(Sculpt s, float side)
    {
        void Slabs(float from, float to, float level, float thick, float split)
        {
            var ground = new WallFace(V(0f, level, 0f), Vector3.right, Vector3.forward, Vector3.up);
            Vector2 At(float along, float aside) { Vector3 p = On(side, along, aside); return H(p.x, p.z); }
            foreach ((float a, float b) in new[] { (-Half - 0.03f, split - 0.004f), (split + 0.004f, Half + 0.03f) })
                Stone(s, Slab.Times(R(0.85f, 1.1f)), ground, -thick, R(-0.006f, 0f), 0.018f, At(from, a), At(to, a), At(to, b), At(from, b));
        }
        Slabs(0f, First + 0.01f, 0f, 0.03f, 0.2f);
        for (int i = 0; i < Steps; i++) Slabs(First + i * Going, First + (i + 1) * Going + 0.02f, -side * (i + 1) * Rise, Rise + 0.03f, (i % 2 == 0 ? 1f : -1f) * R(0.15f, 0.6f));
        float top = First + Steps * Going, last = -side * Steps * Rise;
        const int rows = 3;
        for (int i = 0; i < rows; i++) Slabs(Mathf.Lerp(top, End, i / (float)rows) + 0.004f, Mathf.Lerp(top, End, (i + 1f) / rows), last, 0.04f, i % 2 == 0 ? 0.5f : -0.4f);
        var end = new WallFace(On(side, End, 0f), Vector3.forward, V(-side, 0f, 0f));
        Passage(s, end, 0f, Rock, Slab);
        Vector2[] curve = Section.Curve(8);
        for (int i = 0; i < 8; i++) Flat(s, Rock.Times(0.75f), end.Out, end.At(curve[i].x, RoomPlan.HoleHigh), end.At(curve[i + 1].x, RoomPlan.HoleHigh), end.At(curve[i + 1].x, curve[i + 1].y), end.At(curve[i].x, curve[i].y));
    }

    // Courses that climb with the steps. Every course breaks at other places, so that the bend shows no seams.
    static void Sidewall(Sculpt s, float side, float aside, float size)
    {
        const int rows = 9;
        const float foot = -0.42f;
        float out_ = Mathf.Sign(aside);
        int backs = Mathf.CeilToInt(End / size);
        for (int i = 0; i < backs; i++)
        {
            float a = End * i / backs, b = End * (i + 1f) / backs, far = aside + out_ * 0.05f;
            Flat(s, Joint, On(side, a, 0f) - On(side, a, aside), On(side, a, far, foot), On(side, b, far, foot), On(side, b, far, Spring + 0.05f), On(side, a, far, Spring + 0.05f));
        }
        for (int r = 0; r < rows; r++)
        {
            float low = Mathf.Lerp(foot, Spring, r / (float)rows) + 0.005f, high = Mathf.Lerp(foot, Spring, (r + 1f) / rows) - 0.005f;
            for (float a = 0f, b; a < End - 0.001f; a = b)
            {
                b = a + size * (a == 0f && r % 2 == 1 ? 0.5f : R(0.85f, 1.15f));
                // No stone lies across the place where the slope begins or ends.
                foreach (float bend in new[] { First, First + Steps * Going, End }) if (a < bend - 0.001f && b > bend - size * 0.4f) { b = bend; break; }
                Vector3 from = On(side, a, aside), to = On(side, b, aside), flat = V(to.x - from.x, 0f, to.z - from.z);
                var f = new WallFace(V(from.x, 0f, from.z), flat, On(side, a, 0f) - On(side, a, aside));
                Paint own = Rock.Times(R(0.8f, 1.1f) * (r < 2 ? 0.75f : 1f));
                float d = R(-0.004f, 0.016f), wide = flat.magnitude - 0.004f;
                // Up there nobody sees a rounded edge.
                if (r < 5) Stone(s, own, f, -0.05f, d, 0.02f, H(0.004f, from.y + low), H(wide, to.y + low), H(wide, to.y + high), H(0.004f, from.y + high));
                else Flat(s, own, f.Out, f.At(0.004f, from.y + low, d), f.At(wide, to.y + low, d), f.At(wide, to.y + high, d), f.At(0.004f, from.y + high, d));
            }
        }
    }

    static void Ceiling(Sculpt s, float side)
    {
        const int pieces = 8, cuts = 11;
        Vector2[] curve = Section.Curve(pieces);
        for (int k = 0; k < cuts; k++)
        {
            float a = End * k / cuts, b = End * (k + 1f) / cuts;
            Vector3 heart = On(side, (a + b) / 2f, 0f, 3f);
            for (int i = 0; i < pieces; i++)
            {
                Vector3 at = On(side, a, curve[i].x, curve[i].y);
                Flat(s, Rock.Times(R(0.6f, 0.78f)), heart - at, at, On(side, a, curve[i + 1].x, curve[i + 1].y), On(side, b, curve[i + 1].x, curve[i + 1].y), On(side, b, curve[i].x, curve[i].y));
            }
            if (k % 3 != 2) continue;
            Vector3 hub = On(side, a, 0f, 3f);
            Rib(s, Pale, curve.Select(p => On(side, a, p.x, p.y - 0.04f)).ToArray(), i => hub - On(side, a, curve[i].x, curve[i].y), 0.12f, 0.1f);
            Quaternion turn = Quaternion.LookRotation(On(side, a, 1f) - On(side, a, 0f));
            foreach (float wall in Sides) s.Prism(Pale.Times(0.9f), On(side, a, wall * (Half - 0.02f), Spring - 0.34f), H(0.07f, 0.04f), On(side, a, wall * (Half - 0.09f), Spring - 0.02f), H(0.15f, 0.12f), turn);
        }
    }

    // A rope through rings, along the wall away from the bend, worn thin and hanging through.
    static void Handrail(Sculpt s, float side)
    {
        const float space = 1.5f, away = Half - 0.1f;
        const int spans = 5;
        for (int i = 0; i <= spans; i++)
        {
            Vector3 at = On(side, 0.5f + i * space, Half, 1.05f), ring = On(side, 0.5f + i * space, away, 1.05f);
            s.Tube(Iron, 0.018f, 5, at, ring);
            Vector3 up = V(0f, 0.045f, 0f), way = (ring - at).normalized * 0.045f;
            s.Tube(Iron, Enumerable.Range(0, 9).Select(k => ring + up * Mathf.Cos(k * Mathf.PI / 4f) + way * Mathf.Sin(k * Mathf.PI / 4f)).ToArray(), _ => 0.011f, 4);
            // Torn off where somebody held on.
            if (i == spans || i == (side > 0f ? 3 : 2)) continue;
            s.Tube(Rope, Enumerable.Range(0, 7).Select(k => On(side, 0.5f + (i + k / 6f) * space, away, 1.03f - 0.14f * Mathf.Sin(k * Mathf.PI / 6f))).ToArray(), _ => 0.022f, 5);
        }
        if (side < 0f) return;
        foreach ((float along, float way) in new[] { (0.5f + 3f * space, 1f), (0.5f + 4f * space, -1f) })
            s.Tube(Rope, new[] { On(side, along, away, 1.03f), On(side, along + way * 0.06f, away, 0.75f), On(side, along + way * 0.05f, away + 0.02f, 0.45f) }, t => 0.022f + 0.012f * t, 5);
    }

    // Somebody was taken down here by the feet. Four fingers of each hand tried to stay.
    static void Trail(Sculpt s)
    {
        float Middle(float along) => 0.25f + 0.22f * Mathf.Sin(along * 1.1f);
        for (int i = 0; i < Steps; i++)
        {
            float a = First + i * Going, b = a + Going, y = -(i + 1) * Rise + 0.004f;
            Vector3 At(float along, float aside, float height) { Vector3 p = On(1f, along, aside); return V(p.x, height, p.z); }
            // Smeared in streaks. Some of them skip a step.
            for (int k = 0; k < 6; k++)
            {
                float at = -0.2f + 0.075f * k, wide = 0.012f + 0.035f * Own(i, k + 10), from = a + 0.015f + 0.08f * Own(i, k + 20), to = b - 0.14f * Own(i, k + 30) * (k % 3);
                if (Own(i, k + 40) < 0.2f) continue;
                Flat(s, Dried.Times(0.6f + 0.6f * Own(i, k + 50)), Vector3.up, At(from, Middle(from) + at - wide, y), At(to, Middle(to) + at - wide * 0.5f, y), At(to, Middle(to) + at + wide * 0.5f, y), At(from, Middle(from) + at + wide, y));
            }
            if (i > 5) continue;
            foreach (float hand in Sides) for (int k = 0; k < 4; k++)
            {
                float at = Middle(a) + hand * (0.42f + 0.035f * k);
                Flat(s, Dried, Vector3.up, At(a + 0.02f, at - 0.007f, y), At(b - 0.03f * k, at - 0.005f, y), At(b - 0.03f * k, at + 0.005f, y), At(a + 0.02f, at + 0.007f, y));
            }
        }
    }

    static float Own(int i, int what) => Stonework.Own(V(i * 0.37f, what, i * 0.11f), what);

    // Between the two ways stands somebody in a hood with nothing in it, and points at both.
    static void Guide(Sculpt s)
    {
        const float z = -0.42f;
        s.Box(Pale.Times(0.8f), V(0f, 0.11f, z + 0.02f), V(0.52f, 0.11f, 0.42f), 0.03f, null, 1);
        s.Box(Pale, V(0f, 0.36f, z + 0.04f), V(0.42f, 0.14f, 0.34f), 0.03f, null, 1);
        int first = s.Count;
        // The robe, in folds.
        const int folds = 9;
        s.Sheet(Statue, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, t = r, wide = Mathf.Lerp(0.34f, 0.21f, Mathf.SmoothStep(0f, 1f, t * 1.4f)) + 0.05f * Flesh.Bell(t - 0.86f, 0.16f), close = Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow(Mathf.InverseLerp(0.86f, 1.02f, t), 2f)));
            float fold = 0.03f * Mathf.Sin(a * folds + 1.5f * t) * (1f - 0.7f * t);
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.72f);
            float slope = 0.35f * folds * 0.03f * Mathf.Cos(a * folds + 1.5f * t) / wide * (1f - 0.7f * t);
            return (V(0f, 0.5f + 1.32f * t, z) + way * ((wide + fold) * close), (way - V(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * slope * 2.5f + V(0f, t > 0.9f ? 1f : 0.1f, 0f)).normalized);
        }, 11, 46);
        // Bent forward, and hollow.
        new Volume().Ball(V(0f, 1.98f, z - 0.05f), V(0.19f, 0.24f, 0.21f)).Limb(V(0f, 1.72f, z), V(0f, 1.9f, z - 0.02f), 0.2f, 0.16f, 0.06f).Limb(V(0f, 2.16f, z - 0.04f), V(0f, 2.24f, z + 0.1f), 0.07f, 0.03f, 0.06f)
            .CarveBall(V(0f, 1.94f, z - 0.21f), V(0.125f, 0.19f, 0.16f), 0.015f).Skin(s, Statue, 0.055f);
        s.Shade(first, (p, n, now) => now * (0.75f + 0.45f * Field(p, 0.25f, 31)));
        s.Sheet(Black, (r, c) => (V(0.128f * r * Mathf.Cos(c * 2f * Mathf.PI), 1.94f + 0.19f * r * Mathf.Sin(c * 2f * Mathf.PI), z - 0.13f), Vector3.back), 2, 17);
        foreach (float side in Sides)
        {
            // Left up, right down. The sleeve hangs open around an arm of bone.
            Vector3 shoulder = V(side * 0.19f, 1.66f, z), elbow = V(side * 0.42f, side < 0f ? 1.7f : 1.45f, z - 0.1f), wrist = V(side * 0.66f, side < 0f ? 2.0f : 1.2f, z - 0.12f), way = (wrist - elbow).normalized;
            s.Tube(Statue, new[] { shoulder, elbow, Vector3.Lerp(elbow, wrist, 0.65f) }, t => 0.075f + 0.03f * t, 9);
            Vector3 mouth = Vector3.Lerp(elbow, wrist, 0.65f);
            s.Lathe(Black, mouth, way, 9, H(0.1f, 0.002f), H(0f, 0.003f));
            s.Tube(Statue, new[] { mouth + V(0f, -0.06f, 0f), mouth + V(-side * 0.03f, -0.28f, 0f), mouth + V(-side * 0.02f, -0.5f, 0f) }, t => 0.075f * (1f - 0.85f * t), 6);
            foreach (float bone in Sides) s.Tube(Bone, 0.014f, 5, mouth + V(0f, bone * 0.02f, 0f), wrist + V(0f, bone * 0.018f, 0f));
            s.Box(Bone, wrist + way * 0.045f, V(0.032f, 0.014f, 0.045f), 0.01f, Quaternion.LookRotation(way), 1);
            for (int i = 0; i < 4; i++)
            {
                // One finger points, three are bent.
                Vector3 root = wrist + way * 0.09f + V(0f, 0f, -0.03f + 0.02f * i), knuckle = root + way * (i == 0 ? 0.09f : 0.05f), tip = i == 0 ? root + way * 0.19f : knuckle + V(-side * 0.015f, -0.055f, 0f);
                s.Tube(Bone, new[] { root, knuckle, tip }, t => 0.014f - 0.005f * t, 5);
            }
        }
        // Whoever asks the way leaves a candle.
        foreach ((float x, float deep, float high) in new[] { (-0.42f, -0.28f, 0.16f), (-0.3f, -0.36f, 0.09f), (0.36f, -0.33f, 0.2f), (0.22f, -0.37f, 0.06f), (0.46f, -0.2f, 0.1f) })
        {
            Vector3 at = V(x, 0.22f, z + deep);
            s.Lathe(Tallow, at, Vector3.up, 7, H(0.06f, 0f), H(0.034f, 0.015f), H(0.03f, high), H(0f, high - 0.008f));
            s.Lathe(Flame, at + V(0f, high, 0f), Vector3.up, 5, H(0f, 0f), H(0.011f, 0.02f), H(0f, 0.065f));
        }
    }
}
