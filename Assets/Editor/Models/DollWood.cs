using System.Linq;
using UnityEngine;
using static Stonework;

// What the carpenter made of the castle: sawn edges, painted walls with lit windows, roofs with tiles, turrets and the yard.
public static partial class DollCastle
{
    static readonly Paint Sawn = Paint.Of("#a5987a", 0.12f).With(Pattern.Plaster, "#4a3220", 0.5f), Filling = Flatly("#4a3526"), Bare = Paint.Of("#7a5a3a", 0.1f).With(Pattern.Wood, "#3e2a1a", 0.4f),
        Facade = Paint.Of("#8b8378", 0.12f).With(Pattern.Masonry, "#4e483f", 0.8f), Trim = Paint.Of("#a59b88", 0.12f), Lit = Paint.Of("#ffae52", 0.2f, 0f, 2.2f), Lead = Paint.Of("#1f1a18", 0.3f), Stone = Paint.Of("#5b544c", 0.1f), Turf = Flatly("#3a4a29"),
        Gravel = Flatly("#857862"), Gilt = Paint.Of("#b98a3a", 0.45f, 0.6f), Oak = Paint.Of("#3a2416", 0.2f).With(Pattern.Wood, "#1a0f08", 0.7f), Hedge = Paint.Of("#2a3a20", 0.03f), Underside = Paint.Of("#5e452d", 0.08f).With(Pattern.Wood, "#2c1d11", -0.3f), Pot = Paint.Of("#7a4a33", 0.1f);

    // Without the dirt that everything else gets: it is made for close by and becomes squares when it is seen from far away.
    static Paint Flatly(string hex) => Paint.Of(hex, 0.05f).With(Pattern.Flowers, hex, 1f);

    static Vector2[] Square(Rect r) => new[] { H(r.xMin, r.yMin), H(r.xMax, r.yMin), H(r.xMax, r.yMax), H(r.xMin, r.yMax) };

    static Rect Less(Rect r, float by) => Rect.MinMaxRect(r.xMin + by, r.yMin + by, r.xMax - by, r.yMax - by);

    // Between the inner faces and the outline of a room, at one height: a sawn board on both sides, and dark in between.
    static void Ledge(Sculpt s, Part part, float y, Vector3 facing)
    {
        const float board = 0.32f;
        Vector2[] square = Square(part.Foot);
        Vector2 middle = part.Corners.Aggregate((a, b) => a + b) / part.Corners.Length;
        float Angle(Vector2 p) => Mathf.Atan2(p.y - middle.y, p.x - middle.x);
        float[] angles = part.Corners.Concat(square).Select(Angle).OrderBy(a => a).ToArray();
        void Strip(Paint paint, float high, Vector2 a, Vector2 b, Vector2 c, Vector2 d) => Flat(s, paint, facing, V(a.x, high, a.y), V(b.x, high, b.y), V(c.x, high, c.y), V(d.x, high, d.y));
        for (int i = 0; i < angles.Length; i++)
        {
            float a = angles[i], b = i + 1 < angles.Length ? angles[i + 1] : angles[0] + 2f * Mathf.PI;
            if (b - a < 1e-4f) continue;
            Vector2 a0 = Hit(part.Corners, middle, a), a1 = Hit(square, middle, a), b0 = Hit(part.Corners, middle, b), b1 = Hit(square, middle, b);
            float wideA = Mathf.Min(board, (a1 - a0).magnitude / 2f), wideB = Mathf.Min(board, (b1 - b0).magnitude / 2f);
            Vector2 a2 = Vector2.MoveTowards(a0, a1, wideA), a3 = Vector2.MoveTowards(a1, a0, wideA), b2 = Vector2.MoveTowards(b0, b1, wideB), b3 = Vector2.MoveTowards(b1, b0, wideB);
            // Strokes of the brush, and places where the paint is off.
            int strokes = Mathf.Max(1, Mathf.RoundToInt((b1 - a1).magnitude / 0.8f));
            for (int k = 0; k < strokes; k++)
            {
                float from = k / (float)strokes, to = (k + 1f) / strokes;
                Vector2 Inner(float t) => Vector2.Lerp(a0, b0, t);
                Vector2 InnerEnd(float t) => Vector2.Lerp(a2, b2, t);
                Vector2 Outer(float t) => Vector2.Lerp(a1, b1, t);
                Vector2 OuterEnd(float t) => Vector2.Lerp(a3, b3, t);
                Vector3 at = V(Outer(from).x, y, Outer(from).y);
                Strip(Sawn.Times(0.78f + 0.4f * Own(at, 1)), y, Inner(from), InnerEnd(from), InnerEnd(to), Inner(to));
                Strip(Sawn.Times(0.78f + 0.4f * Own(at, 2)), y, OuterEnd(from), Outer(from), Outer(to), OuterEnd(to));
                if (Own(at, 3) > 0.35f) continue;
                float deep = 0.25f + 0.5f * Own(at, 4), middleOf = Mathf.Lerp(from, to, 0.45f);
                Strip(Bare.Times(0.7f), y + facing.y * 0.006f, Inner(from), Inner(to), Vector2.Lerp(Inner(to), InnerEnd(to), deep * 0.3f), Vector2.Lerp(Inner(middleOf), InnerEnd(middleOf), deep));
            }
            Strip(Filling, y - facing.y * 0.02f, a2, a3, b3, b2);
        }
    }

    static Vector2 Hit(Vector2[] shape, Vector2 middle, float angle)
    {
        Vector2 way = H(Mathf.Cos(angle), Mathf.Sin(angle));
        float most = 0f;
        for (int i = 0; i < shape.Length; i++)
        {
            Vector2 a = shape[i] - middle, edge = shape[(i + 1) % shape.Length] - shape[i];
            float down = way.x * edge.y - way.y * edge.x;
            if (Mathf.Abs(down) < 1e-7f) continue;
            float t = (a.x * edge.y - a.y * edge.x) / down, u = (a.x * way.y - a.y * way.x) / down;
            if (u > -1e-3f && u < 1.001f) most = Mathf.Max(most, t);
        }
        return middle + way * most;
    }

    static void Fence(Sculpt s, Paint paint, Vector2[] shape, float low, float high, bool isInward)
    {
        Vector2 middle = shape.Aggregate((a, b) => a + b) / shape.Length;
        for (int i = 0; i < shape.Length; i++)
        {
            Vector2 a = shape[i], b = shape[(i + 1) % shape.Length], across = H(b.y - a.y, a.x - b.x).normalized;
            if (Vector2.Dot(across, (a + b) / 2f - middle) < 0f != isInward) across = -across;
            Flat(s, paint, V(across.x, 0f, across.y), V(a.x, low, a.y), V(b.x, low, b.y), V(b.x, high, b.y), V(a.x, high, a.y));
        }
    }

    static Sculpt Wood(Part part, Part[] all, Paint behind)
    {
        var s = new Sculpt();
        Ledge(s, part, part.Rim, Vector3.up);
        // Boards from where the wall of the room ends up to the rim.
        int boards = Mathf.CeilToInt((part.Rim - part.Open) / 0.4f);
        for (int i = 0; i < boards; i++) Fence(s, Flatly("#6b4e33").Times(0.75f + 0.5f * Own(part.At, i)), part.Corners, Mathf.Lerp(part.Open - 0.02f, part.Rim, i / (float)boards), Mathf.Lerp(part.Open - 0.02f, part.Rim, (i + 1f) / boards), true);
        Fence(s, behind, Square(Less(part.Foot, 0.1f)), Board, part.Rim, true);
        Fence(s, Facade, Square(part.Foot), Board, part.Rim, false);
        Windows(s, part, all, 0f, part.Rim);
        if (part.Room == null) return s;
        // Doors that do not open.
        foreach (Room.Port port in part.Source.GetComponent<Room>() is Room room ? room.Ports : new Room.Port[0])
        {
            Vector3 outward = port.At.forward, right = Vector3.Cross(Vector3.up, outward), at = port.At.position - outward * 0.3f;
            Quaternion turn = Quaternion.LookRotation(-outward);
            float high = Mathf.Min(2.9f, part.Open - 0.15f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 plank = at + right * (-0.8f + 0.32f * i);
                s.Prism(Oak.Times(0.8f + 0.4f * Own(at, i)), plank, H(0.15f, 0.05f), plank + Vector3.up * high, H(0.15f, 0.05f), turn);
            }
            foreach (float y in new[] { 0.5f, high - 0.5f }) s.Prism(Lead, at - outward * 0.07f + Vector3.up * y, H(0.9f, 0.03f), at - outward * 0.07f + Vector3.up * (y + 0.12f), H(0.9f, 0.03f), turn);
        }
        return s;
    }

    static Sculpt Cap(Part part, Part[] all, float open)
    {
        var s = new Sculpt();
        Ledge(s, part, open, Vector3.up);
        Fence(s, Facade, Square(part.Foot), Board, open, false);
        Windows(s, part, all, 0f, open);
        return s;
    }

    // What a lid is from below. The real room brings its own ceiling.
    static Sculpt Inside(Part part)
    {
        var s = new Sculpt();
        Flat(s, Underside, Vector3.down, System.Array.ConvertAll(Square(part.Foot), p => V(p.x, part.Rim + 0.05f, p.y)));
        return s;
    }

    // Everything you walk on in the hall, once more of plain stones: the real ones are all chips and hollows.
    static Sculpt Floors()
    {
        const float start = 12.5f, going = 9.5f / 24f, rise = 5.4f / 24f, carpet = 1.6f;
        var s = new Sculpt();
        Paint red = Flatly("#430a0e"), gold = Flatly("#7d5d1e"), stone = Flatly("#58534b"), slate = Flatly("#34363c");
        void Carpet(Vector3 a, Vector3 b, Vector3 facing)
        {
            foreach ((Paint paint, float x0, float x1) in new[] { (red, -carpet, -1.5f), (gold, -1.5f, -1.36f), (red, -1.36f, 1.36f), (gold, 1.36f, 1.5f), (red, 1.5f, carpet) })
                Flat(s, paint, facing, a + V(x0, 0f, 0f), a + V(x1, 0f, 0f), b + V(x1, 0f, 0f), b + V(x0, 0f, 0f));
        }
        void Tile(Paint paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Flat(s, paint.Times(0.82f + 0.36f * Own(a + c, 3)), Vector3.up, a, b, c, d);
        for (int i = 0; i < 18; i++)
            for (int k = 0; k < 18; k++) Tile(stone, V(-13f + i * 13f / 9f, 0f, k * 1.5f), V(-13f + (i + 1) * 13f / 9f, 0f, k * 1.5f), V(-13f + (i + 1) * 13f / 9f, 0f, k * 1.5f + 1.5f), V(-13f + i * 13f / 9f, 0f, k * 1.5f + 1.5f));
        // The dial of midnight.
        Vector3 Dial(float radius, int minute) => V(Mathf.Sin(minute * Mathf.PI / 30f) * radius, 0.02f, 9f - Mathf.Cos(minute * Mathf.PI / 30f) * radius);
        for (int i = 0; i < 60; i++)
            foreach ((Paint paint, float r0, float r1) in new[] { (slate, 0f, 2.1f), (gold, 2.1f, 2.3f), (i / 5 % 2 == 0 ? stone.Times(1.3f) : slate, 2.3f, 5.7f), (gold, 5.7f, 5.92f), (i % 2 == 0 ? stone.Times(1.4f) : slate, 5.92f, 6.75f), (gold, 6.75f, 7f) })
                Flat(s, paint, Vector3.up, Dial(r0, i), Dial(r1, i), Dial(r1, i + 1), Dial(r0, i + 1));
        // The gallery along both sides and the landing.
        void Deck(Vector3 wall0, Vector3 wall1, Vector3 edge0, Vector3 edge1, int bays)
        {
            foreach (float side in Sides)
                for (int i = 0; i < bays; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 At(int along, int across)
                        {
                            Vector3 p = Vector3.Lerp(Vector3.Lerp(wall0, wall1, along / (float)bays), Vector3.Lerp(edge0, edge1, along / (float)bays), across / 2f);
                            return V(p.x * side, 5.43f, p.z);
                        }
                        Tile(stone, At(i, k), At(i + 1, k), At(i + 1, k + 1), At(i, k + 1));
                    }
        }
        Deck(Hall.GalleryRail[0], V(13f, 0f, 19f), Hall.GalleryRail[1], Hall.GalleryRail[2], 13);
        Deck(V(13f, 0f, 19f), V(8f, 0f, 27f), Hall.GalleryRail[2], Hall.GalleryRail[3], 6);
        Deck(V(0f, 0f, 27f), V(8f, 0f, 27f), V(0f, 0f, 22f), Hall.GalleryRail[3], 6);
        Carpet(V(0f, 0.04f, 1f), V(0f, 0.04f, start - 0.03f), Vector3.up);
        Carpet(V(0f, 5.46f, 22f), V(0f, 5.46f, 26.7f), Vector3.up);
        for (int i = 0; i < 24; i++)
        {
            float z = start + i * going, wide = Hall.HalfWidth(z) + 0.02f, low = i * rise, high = low + rise;
            Paint own = stone.Times(i % 2 == 0 ? 0.92f : 1.08f);
            Flat(s, own, Vector3.up, V(-wide, high, z), V(wide, high, z), V(wide, high, z + going), V(-wide, high, z + going));
            Flat(s, own.Times(0.6f), Vector3.back, V(-wide, low, z), V(wide, low, z), V(wide, high, z), V(-wide, high, z));
            foreach (float x in Sides) Flat(s, own.Times(0.8f), V(x, 0f, 0f), V(x * wide, 0f, z), V(x * wide, 0f, z + going), V(x * wide, high, z + going), V(x * wide, high, z));
            Carpet(V(0f, low + 0.03f, z - 0.03f), V(0f, high + 0.03f, z - 0.03f), Vector3.back);
            Carpet(V(0f, high + 0.03f, z - 0.03f), V(0f, high + 0.03f, z + going - 0.03f), Vector3.up);
        }
        return s;
    }

    // Only where the wall can be seen past the rooms beside it.
    static void Windows(Sculpt s, Part part, Part[] all, float low, float high)
    {
        Quaternion turn = Quaternion.Euler(0f, part.Turn, 0f);
        Vector2[] square = Square(part.Foot);
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = square[i], b = square[(i + 1) % 4], along = (b - a).normalized, outward = H(along.y, -along.x);
            Vector3 way = V(outward.x, 0f, outward.y);
            Quaternion facing = Quaternion.LookRotation(way);
            float length = (b - a).magnitude;
            int count = Mathf.Max(1, Mathf.FloorToInt(length / 3.6f));
            for (int k = 0; k < count; k++)
            {
                Vector2 p = a + along * (length * (k + 0.5f) / count);
                Vector3 there = part.At + turn * (V(p.x, 0f, p.y) + way * 0.5f);
                Part beside = all.FirstOrDefault(o => o != part && o.Stands.Contains(H(there.x, there.z)));
                float from = Mathf.Max(low, beside == null ? 0f : beside.Eaves + 0.2f);
                if (high - from < 2.4f) continue;
                const float half = 0.42f;
                float foot = Mathf.Lerp(from, high, 0.32f), top = Mathf.Min(foot + 1.9f, high - 0.6f);
                Vector3 On(float x, float y, float d) => V(p.x + along.x * x, y, p.y + along.y * x) + way * d;
                Flat(s, Own(there, 7) > 0.25f ? Lit.Times(0.6f + 0.6f * Own(there, 8)) : Lead, way, On(-half, foot, 0.02f), On(half, foot, 0.02f), On(half, top - 0.5f, 0.02f), On(0f, top, 0.02f), On(-half, top - 0.5f, 0.02f));
                s.Prism(Trim, On(0f, foot - 0.18f, 0.08f), H(half + 0.2f, 0.16f), On(0f, foot, 0.08f), H(half + 0.2f, 0.12f), facing);
                foreach (float x in Sides)
                {
                    s.Prism(Trim, On(x * (half + 0.08f), foot, 0.04f), H(0.08f, 0.08f), On(x * (half + 0.08f), top - 0.5f, 0.04f), H(0.08f, 0.08f), facing);
                    s.Beam(Trim, On(x * (half + 0.08f), top - 0.5f, 0.04f), On(0f, top + 0.08f, 0.04f), 0.08f, 0.08f);
                }
                Flat(s, Lead, way, On(-0.03f, foot, 0.05f), On(0.03f, foot, 0.05f), On(0.03f, top, 0.05f), On(-0.03f, top, 0.05f));
                Flat(s, Lead, way, On(-half, foot + 0.7f, 0.05f), On(half, foot + 0.7f, 0.05f), On(half, foot + 0.76f, 0.05f), On(-half, foot + 0.76f, 0.05f));
            }
        }
    }

    // Walls from the rim to the eaves, and rows of tiles that each lie a little over the one below.
    static Sculpt Roof(Part part, Part[] all)
    {
        var s = new Sculpt();
        Ledge(s, part, part.Rim + 0.005f, Vector3.down);
        Fence(s, Facade, Square(part.Foot), part.Rim, part.Eaves, false);
        Windows(s, part, all, part.Rim, part.Eaves);

        Rect eaves = Less(part.Foot, -0.45f);
        s.Prism(Bare, V(eaves.center.x, part.Eaves - 0.12f, eaves.center.y), eaves.size / 2f, V(eaves.center.x, part.Eaves + 0.1f, eaves.center.y), eaves.size / 2f);
        float half = Mathf.Min(eaves.width, eaves.height) / 2f - 0.15f, foot = part.Eaves + 0.1f;
        int rows = Mathf.Max(5, Mathf.RoundToInt(part.Roof / 0.9f));
        for (int r = 0; r < rows; r++)
        {
            float t0 = r / (float)rows, t1 = (r + 1f) / rows, y0 = foot + part.Roof * t0, y1 = foot + part.Roof * t1;
            Vector2[] low = Square(Less(eaves, half * t0 - 0.12f)), high = Square(Less(eaves, half * t1));
            for (int i = 0; i < 4; i++)
            {
                int k = (i + 1) % 4;
                Vector2 along = (low[k] - low[i]).normalized, outward = H(along.y, -along.x);
                int count = Mathf.Max(1, Mathf.RoundToInt((low[k] - low[i]).magnitude / 2.1f));
                Vector3 normal = V(outward.x * part.Roof, half, outward.y * part.Roof).normalized;
                for (int c = 0; c < count; c++)
                {
                    float u0 = c / (float)count, u1 = (c + 1f) / count;
                    Vector2 a = Vector2.Lerp(low[i], low[k], u0), b = Vector2.Lerp(low[i], low[k], u1), d = Vector2.Lerp(high[i], high[k], u0), e = Vector2.Lerp(high[i], high[k], u1);
                    Vector3 own = V(a.x, y0, a.y);
                    // Paint has worn off to the wood here and there.
                    Paint tile = (Own(own, 2) > 0.94f ? Bare : Paint.Of(part.Slate, 0.22f)).Times(Mathf.Lerp(0.65f, 1.35f, Own(own, 1)));
                    float lip = 0.1f + 0.09f * Own(own, 3);
                    Flat(s, tile, normal, V(a.x, y0 + lip, a.y), V(b.x, y0 + lip, b.y), V(e.x, y1 + 0.03f, e.y), V(d.x, y1 + 0.03f, d.y));
                    Flat(s, tile.Times(0.55f), V(outward.x, 0f, outward.y), V(a.x, y0 - 0.03f, a.y), V(b.x, y0 - 0.03f, b.y), V(b.x, y0 + lip, b.y), V(a.x, y0 + lip, a.y));
                }
            }
        }
        Rect ridge = Less(eaves, half);
        float up = foot + part.Roof;
        s.Prism(Lead, V(ridge.center.x, up - 0.1f, ridge.center.y), ridge.size / 2f + Vector2.one * 0.18f, V(ridge.center.x, up + 0.16f, ridge.center.y), ridge.size / 2f + Vector2.one * 0.06f);
        // Chimneys, none quite straight.
        for (int i = 0; i < 2; i++)
        {
            Vector2 at = ridge.center + (ridge.width > ridge.height ? H(ridge.width * (i - 0.5f) * 0.7f, half * 0.42f) : H(half * 0.42f, ridge.height * (i - 0.5f) * 0.7f));
            Vector3 from = V(at.x, part.Eaves + part.Roof * 0.4f, at.y);
            Quaternion lean = Quaternion.Euler(6f * (Own(from, 4) - 0.5f), 0f, 9f * (Own(from, 5) - 0.5f));
            float tall = part.Roof * 0.85f + 0.8f;
            s.Prism(Facade.Times(0.8f), from, H(0.55f, 0.45f), from + Vector3.up * tall, H(0.5f, 0.4f), lean);
            s.Prism(Trim.Times(0.8f), from + lean * V(0f, tall, 0f), H(0.65f, 0.55f), from + lean * V(0f, tall, 0f) + Vector3.up * 0.2f, H(0.65f, 0.55f), lean);
            foreach (float x in Sides) s.Lathe(Pot, from + lean * V(x * 0.24f, tall + 0.2f, 0f), lean * Vector3.up, 7, H(0.17f, 0f), H(0.13f, 0.5f), H(0.17f, 0.55f), H(0.1f, 0.56f), H(0.08f, 0.2f));
        }
        return s;
    }

    // Four turrets on the corners of the great hall, over the roofs around it.
    static Sculpt Towers()
    {
        var s = new Sculpt();
        foreach (float x in Sides)
            foreach (float z in Sides)
            {
                Vector3 at = V(x * 12.9f, 0f, z * 13.3f);
                float high = z > 0f ? 20f : 17.5f;
                s.Lathe(Facade, at, Vector3.up, 10, H(0.2f, 10.2f), H(1.7f, 12.6f), H(1.7f, high), H(1.95f, high + 0.2f), H(1.95f, high + 0.5f));
                s.Lathe(Paint.Of("#4b2f2b", 0.2f), at, Vector3.up, 10, H(2.3f, high + 0.35f), H(1.55f, high + 2.2f), H(1.6f, high + 2.25f), H(0.85f, high + 4.4f), H(0.9f, high + 4.45f), H(0f, high + 7f));
                s.Lathe(Gilt, at, Vector3.up, 6, H(0.05f, high + 6.6f), H(0.05f, high + 7.5f), H(0.22f, high + 7.75f), H(0f, high + 8f));
                for (int i = 0; i < 5; i++)
                {
                    float a = (i + 0.5f) * 72f * Mathf.Deg2Rad;
                    Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), side = Vector3.Cross(Vector3.up, way) * 0.28f, foot = at + way * 1.74f + Vector3.up * (high - 2.4f);
                    Flat(s, Lit, way, foot - side, foot + side, foot + side + Vector3.up, foot + Vector3.up * 1.5f, foot - side + Vector3.up);
                }
            }
        return s;
    }

    // The board it stands on, and the yard before the front door.
    static Sculpt Ground()
    {
        var s = new Sculpt();
        void Block(Paint paint, float x, float z, float halfX, float halfZ, float low, float high, float less = 0f) => s.Prism(paint, V(x, low, z), H(halfX, halfZ), V(x, high, z), H(halfX - less, halfZ - less));
        for (int i = 0; i < 17; i++) Block(Flatly("#7d6a4c").Times(0.6f + 0.4f * Own(V(i, 2f, 0f), 1)), 0f, -33.4f + i * 4.19f, 33.5f, 2.06f, Board, Board + 0.08f, 0.04f);
        // Mown in strips, with bald spots.
        void Lawn(float x, float z, float halfX, float halfZ)
        {
            Block(Turf.Times(0.8f), x, z, halfX, halfZ, Board, -0.05f);
            int wide = Mathf.RoundToInt(halfX * 2f / 1.5f), deep = Mathf.RoundToInt(halfZ * 2f / 2.6f);
            for (int i = 0; i < wide; i++)
                for (int k = 0; k < deep; k++)
                {
                    float x0 = x - halfX + 2f * halfX * i / wide, x1 = x0 + 2f * halfX / wide, z0 = z - halfZ + 2f * halfZ * k / deep, z1 = z0 + 2f * halfZ / deep;
                    float own = Own(V(x0, 0f, z0), 6);
                    Flat(s, (own > 0.95f ? Gravel.Times(0.6f) : Turf).Times((i % 2 == 0 ? 0.85f : 1.1f) + 0.25f * (own - 0.5f)), Vector3.up, V(x0, -0.04f, z0), V(x1, -0.04f, z0), V(x1, -0.04f, z1), V(x0, -0.04f, z1));
                }
        }
        Lawn(0f, -23.95f, 13.4f, 9.9f);
        // Gravel up to the door, as round as somebody could paint it.
        Block(Gravel, 0f, -24f, 1.8f, 9.8f, -0.1f, 0f, 0.1f);
        s.Lathe(Gravel, V(0f, -0.1f, -22f), Vector3.up, 20, H(5.2f, 0f), H(5.1f, 0.09f), H(0f, 0.09f));
        s.Lathe(Stone.Times(1.3f), V(0f, 0f, -22f), Vector3.up, 12, H(1.7f, 0f), H(1.7f, 0.5f), H(1.4f, 0.5f), H(1.35f, 0.3f), H(0.3f, 0.3f), H(0.22f, 1.5f), H(0.8f, 1.7f), H(0.8f, 1.8f), H(0f, 1.75f));
        for (int i = 0; i < 4; i++) Block(Trim.Times(0.9f), 0f, -14.2f - (3 - i) * 0.45f, 3f - i * 0.25f, 0.45f, -0.05f + i * 0.16f, 0.11f + i * 0.16f);
        for (int i = 0; i < 8; i++) Block(Oak.Times(0.8f + 0.4f * Own(V(i, 1f, 1f), 1)), -1.75f + i * 0.5f, -14.06f, 0.24f, 0.08f, 0.6f, 4.2f - 0.12f * (i - 3.5f) * (i - 3.5f));
        foreach (float x in Sides)
        {
            Block(Trim, x * 2.35f, -14.2f, 0.3f, 0.25f, 0.5f, 4.6f, 0.05f);
            s.Beam(Trim, V(x * 2.35f, 4.4f, -14.2f), V(0f, 5.8f, -14.2f), 0.24f, 0.2f);
            s.Lathe(Lit, V(x * 3.2f, 2.4f, -14.5f), Vector3.up, 6, H(0.1f, 0f), H(0.2f, 0.15f), H(0.16f, 0.5f), H(0f, 0.6f));
            // Clipped balls in tubs, and a wall with teeth.
            foreach (float z in new[] { -17.5f, -27f })
            {
                Block(Trim.Times(0.7f), x * 7.6f, z, 0.6f, 0.6f, -0.05f, 0.7f, 0.05f);
                s.Lathe(Hedge, V(x * 7.6f, 0.6f, z), Vector3.up, 9, H(0.15f, 0f), H(0.95f, 0.7f), H(1.1f, 1.3f), H(0.75f, 2f), H(0f, 2.3f));
            }
            Block(Hedge, x * 10.9f, -23.5f, 0.6f, 8.8f, -0.05f, 1.3f, 0.1f);
            Block(Facade, x * 7.9f, -33.6f, 5.5f, 0.35f, Board, 1.8f, 0.03f);
            for (int i = 0; i < 6; i++) Block(Facade, x * (3f + i * 1.95f), -33.6f, 0.55f, 0.3f, 1.8f, 2.5f, 0.03f);
            Block(Facade.Times(1.15f), x * 2.4f, -33.6f, 0.75f, 0.75f, Board, 4f, 0.1f);
            Block(Paint.Of("#4b2f2b", 0.2f), x * 2.4f, -33.6f, 0.95f, 0.95f, 4f, 5.6f, 0.93f);
        }
        return s;
    }
}
