using System;
using System.Threading.Tasks;
using UnityEngine;

// Works out the light that comes back from walls, floor and things: on the processor only, in a grid that belongs to the room.
// Every point of the grid holds how much light arrives, and from which side (spherical harmonics, two bands).
public class RoomBounce
{
    const int Rays = 256, Rounds = 4, WantedCells = 6000;
    const float Smallest = 0.6f, Largest = 1.2f, Boost = 1.3f, BrightestGlow = 1.5f, LampSize = 0.35f;
    // Points inside a wall borrow from their neighbours, but count for next to nothing.
    const float Borrowed = 0.02f;

    struct Point
    {
        public Vector3 Even, Red, Green, Blue;
        public float Weight;
    }

    struct Seen
    {
        public Vector3 Direction, At, Normal, Color, Light;
        public bool IsWall;
    }

    public readonly Vector3 Middle, Size;
    public readonly float Cell;
    public readonly Vector3Int Count;
    public int Good { get; private set; }
    readonly RoomRays room;
    readonly (Vector3 at, Vector3 color, float range)[] lamps;
    Point[] points;

    public RoomBounce(RoomRays room, Vector3 middle, Vector3 size, (Vector3 at, Vector3 color, float range)[] lamps)
    {
        (this.room, this.lamps, Middle, Size) = (room, lamps, middle, size);
        Cell = Mathf.Clamp(Mathf.Pow(size.x * size.y * size.z / WantedCells, 1f / 3f), Smallest, Largest);
        Count = new Vector3Int((int)Math.Ceiling(size.x / Cell), (int)Math.Ceiling(size.y / Cell), (int)Math.Ceiling(size.z / Cell));
        points = new Point[Count.x * Count.y * Count.z];
    }

    int Index(int x, int y, int z) => (z * Count.y + y) * Count.x + x;

    Vector3 Place(int x, int y, int z) => Middle + new Vector3(x + 0.5f - Count.x / 2f, y + 0.5f - Count.y / 2f, z + 0.5f - Count.z / 2f) * Cell;

    public void Solve()
    {
        var seen = new Seen[points.Length][];
        Parallel.For(0, points.Length, i =>
        {
            Seen[] around = Look(Place(i % Count.x, i / Count.x % Count.y, i / (Count.x * Count.y)), i);
            seen[i] = around;
        });
        Good = 0;
        foreach (Seen[] around in seen) if (around != null) Good++;
        if (Good == 0) throw new InvalidOperationException("No point of the grid lies inside the room.");

        // The first round is light of the lamps thrown back once; every next one adds a bounce by reading the grid itself.
        for (int round = 0; round < Rounds; round++)
        {
            var next = new Point[points.Length];
            Parallel.For(0, points.Length, i => { if (seen[i] != null) next[i] = Gather(seen[i]); });
            points = next;
        }
        Borrow();
    }

    // Null for a point inside a wall or outside the room.
    Seen[] Look(Vector3 from, int seed)
    {
        var around = new Seen[Rays];
        int backs = 0, nothing = 0;
        var random = new System.Random(seed);
        float turn = (float)random.NextDouble() * 6.2831853f, shift = (float)random.NextDouble();
        for (int i = 0; i < Rays; i++)
        {
            // Evenly over a sphere, turned differently at every point.
            float up = 1f - 2f * (i + shift) / Rays, flat = (float)Math.Sqrt(Math.Max(0f, 1f - up * up)), angle = turn + i * 2.3999632f;
            var direction = new Vector3(flat * (float)Math.Cos(angle), up, flat * (float)Math.Sin(angle));
            around[i].Direction = direction;
            if (!room.Shoot(from, direction, 200f, out RoomRays.Hit hit)) nothing++;
            else if (hit.IsBack) backs++;
            else
            {
                Color color = room.Color[hit.Side];
                Vector3 normal = room.Normal[hit.Side], at = from + direction * hit.Far + normal * 0.01f;
                around[i].IsWall = true;
                (around[i].At, around[i].Normal, around[i].Color) = (at, normal, new Vector3(color.r, color.g, color.b));
                around[i].Light = Vector3.Scale(around[i].Color, FromLamps(at, normal)) + around[i].Color * Math.Min(room.Glow[hit.Side], BrightestGlow);
            }
        }
        return backs > Rays / 4 || nothing > Rays * 2 / 5 ? null : around;
    }

    // The same falling off as the lamps of URP.
    Vector3 FromLamps(Vector3 at, Vector3 normal)
    {
        Vector3 sum = Vector3.zero;
        foreach ((Vector3 lamp, Vector3 color, float range) in lamps)
        {
            Vector3 way = lamp - at;
            float square = way.sqrMagnitude, far = (float)Math.Sqrt(square);
            if (far >= range || far < 1e-3f) continue;
            way /= far;
            float facing = Vector3.Dot(way, normal);
            if (facing <= 0f) continue;
            float share = square / (range * range), window = 1f - share * share;
            // The lamp itself hangs in a lantern or on a candle, which does not stand in its way.
            if (far > LampSize && room.IsBlocked(at, lamp - way * LampSize)) continue;
            sum += color * (facing * window * window / Math.Max(square, 0.25f));
        }
        return sum;
    }

    Point Gather(Seen[] around)
    {
        var sum = new Point { Weight = 1f };
        foreach (Seen seen in around)
        {
            if (!seen.IsWall) continue;
            Vector3 light = seen.Light + Vector3.Scale(seen.Color, Arriving(seen.At, seen.Normal));
            sum.Even += light;
            sum.Red += seen.Direction * light.x;
            sum.Green += seen.Direction * light.y;
            sum.Blue += seen.Direction * light.z;
        }
        sum.Even /= around.Length;
        // Never more from one side than there is in all: that would be light below zero on the other side.
        Vector3 Side(Vector3 side, float even) => Vector3.ClampMagnitude(side / around.Length, even * 0.5f);
        (sum.Red, sum.Green, sum.Blue) = (Side(sum.Red, sum.Even.x), Side(sum.Green, sum.Even.y), Side(sum.Blue, sum.Even.z));
        return sum;
    }

    // What Clay.shader does with the grid, for a surface at this place.
    public Vector3 Arriving(Vector3 at, Vector3 normal)
    {
        Vector3 q = (at + normal * (0.4f * Cell) - Middle) / Cell + new Vector3(Count.x, Count.y, Count.z) / 2f - Vector3.one * 0.5f;
        q = Vector3.Max(Vector3.zero, Vector3.Min(q, new Vector3(Count.x - 1, Count.y - 1, Count.z - 1)));
        int x = Math.Min((int)q.x, Math.Max(Count.x - 2, 0)), y = Math.Min((int)q.y, Math.Max(Count.y - 2, 0)), z = Math.Min((int)q.z, Math.Max(Count.z - 2, 0));
        float fx = q.x - x, fy = q.y - y, fz = q.z - z, total = 0f;
        Vector3 sum = Vector3.zero;
        for (int k = 0; k < 8; k++)
        {
            int cx = Math.Min(x + (k & 1), Count.x - 1), cy = Math.Min(y + (k >> 1 & 1), Count.y - 1), cz = Math.Min(z + (k >> 2), Count.z - 1);
            Point point = points[Index(cx, cy, cz)];
            float share = ((k & 1) == 1 ? fx : 1f - fx) * ((k >> 1 & 1) == 1 ? fy : 1f - fy) * ((k >> 2) == 1 ? fz : 1f - fz) * point.Weight;
            sum += share * (point.Even + 2f * new Vector3(Vector3.Dot(point.Red, normal), Vector3.Dot(point.Green, normal), Vector3.Dot(point.Blue, normal)));
            total += share;
        }
        return total > 0f ? sum / total : Vector3.zero;
    }

    void Borrow()
    {
        for (bool isDone = false; !isDone;)
        {
            isDone = true;
            var next = (Point[])points.Clone();
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i].Weight > 0f) continue;
                int x = i % Count.x, y = i / Count.x % Count.y, z = i / (Count.x * Count.y), found = 0;
                var sum = new Point { Weight = Borrowed };
                void Add(int nx, int ny, int nz)
                {
                    if (nx < 0 || ny < 0 || nz < 0 || nx >= Count.x || ny >= Count.y || nz >= Count.z) return;
                    Point near = points[Index(nx, ny, nz)];
                    if (near.Weight == 0f) return;
                    found++;
                    (sum.Even, sum.Red, sum.Green, sum.Blue) = (sum.Even + near.Even, sum.Red + near.Red, sum.Green + near.Green, sum.Blue + near.Blue);
                }
                Add(x - 1, y, z); Add(x + 1, y, z); Add(x, y - 1, z); Add(x, y + 1, z); Add(x, y, z - 1); Add(x, y, z + 1);
                if (found == 0) { isDone = false; continue; }
                (sum.Even, sum.Red, sum.Green, sum.Blue) = (sum.Even / found, sum.Red / found, sum.Green / found, sum.Blue / found);
                next[i] = sum;
            }
            points = next;
        }
    }

    // Four blocks next to each other: even light with its weight, then red, green and blue with their direction.
    public Color[] Pixels()
    {
        var pixels = new Color[points.Length * 4];
        for (int i = 0; i < points.Length; i++)
        {
            Point p = points[i];
            int row = i / Count.x * Count.x * 4, x = i % Count.x;
            float share = p.Weight * Boost;
            Color As(Vector3 v, float last) => new Color(v.x * share, v.y * share, v.z * share, last);
            pixels[row + x] = As(p.Even, p.Weight);
            pixels[row + x + Count.x] = As(p.Red, 0f);
            pixels[row + x + Count.x * 2] = As(p.Green, 0f);
            pixels[row + x + Count.x * 3] = As(p.Blue, 0f);
        }
        return pixels;
    }
}
