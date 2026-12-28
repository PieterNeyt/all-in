using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Only so that Goods compiles without the trips.
public enum TripKind : byte { Green, Blue, Red }

// A ring of rooms: tables, shelves, wardrobes, slanted boards, thin screens, a gallery with a stair and a pit. Half of the doors are open.
class Castle : IThrowWorld
{
    public const int Rooms = 6;
    readonly NpcGround[] grounds = new NpcGround[Rooms];
    readonly List<NpcBox>[] boxes = new List<NpcBox>[Rooms];
    readonly Vector3[] sizes = new Vector3[Rooms];
    readonly bool[] isOpen = new bool[Rooms];

    public Castle(Random chance)
    {
        float Of(float a, float b) => a + (b - a) * (float)chance.NextDouble();
        for (int r = 0; r < Rooms; r++)
        {
            isOpen[r] = chance.Next(2) == 0;
            float x = Of(3f, 9f), z = Of(3.5f, 11f), high = Of(4.2f, 8f);
            sizes[r] = new Vector3(x, high, z);
            List<NpcBox> all = boxes[r] = new List<NpcBox>();
            void Box(float px, float py, float pz, float sx, float sy, float sz, float ax = 0f, float ay = 0f) => all.Add(NpcBox.Of(new Vector3(px, py, pz), new Vector3(sx, sy, sz), new Vector3(ax, ay, 0f)));
            Box(0f, -0.1f, 0f, x * 2f + 1f, 0.2f, z * 2f + 1f);
            Box(0f, high + 0.1f, 0f, x * 2f + 1f, 0.2f, z * 2f + 1f);
            // Walls half a metre thick, with a hole of 3 m in those of the doors; the port is on the outer face.
            foreach (int side in new[] { -1, 1 })
            {
                Box(side * (x + 0.25f), high / 2f, 0f, 0.5f, high, z * 2f + 1f);
                float wide = (x * 2f - 3f) / 2f;
                foreach (int half in new[] { -1, 1 }) Box(half * (1.5f + wide / 2f), high / 2f, side * (z + 0.25f), wide, high, 0.5f);
                Box(0f, (3.8f + high) / 2f, side * (z + 0.25f), 3f, high - 3.8f, 0.5f);
            }
            bool hasGallery = r % 3 == 0 && x > 5f;
            if (hasGallery)
            {
                // Along the left wall, 1.8 to 2.7 m high, with a rail and a stair.
                float up = Of(1.9f, 2.7f), run = up / 0.25f * 0.3f;
                Box(-x + 1f, up - 0.1f, 1.5f, 2f, 0.2f, z * 2f - 3f);
                Box(-x + 1.95f, up + 0.5f, 1.5f, 0.1f, 1f, z * 2f - 3f);
                for (float d = 0f, h = up; h > 0.2f; d += 0.3f, h -= 0.25f) Box(-x + 1f, h / 2f, -z + 3f - d, 1.6f, h, 0.31f);
            }
            int many = chance.Next(4, 16);
            for (int i = 0; i < many; i++)
            {
                float px = Of(-x + 0.6f, x - 0.6f), pz = Of(-z + 0.6f, z - 0.6f);
                if (Mathf.Abs(px) < 1.6f && Mathf.Abs(pz) > z - 2.4f || hasGallery && px < -x + 3.4f) continue;
                switch (chance.Next(7))
                {
                    case 0: Box(px, 0.4f, pz, Of(0.6f, 2f), 0.8f, Of(0.6f, 1.4f), 0f, Of(0f, 90f)); break;
                    case 1: Box(px, 1.2f, pz, Of(0.6f, 1.6f), 2.4f, Of(0.5f, 0.8f), 0f, Of(0f, 90f)); break;
                    // A table one can look under, a shelf on a wall, a screen of 3 cm, a board against something, a low step.
                    case 2: Box(px, 0.78f, pz, Of(1f, 2.4f), 0.05f, Of(0.7f, 1.2f), 0f, Of(0f, 90f)); break;
                    case 3: Box(x - 0.2f, Of(1f, 2.6f), pz, 0.4f, 0.04f, 1.2f); break;
                    case 4: Box(px, 1f, pz, Of(1f, 2.5f), 2f, 0.03f, 0f, Of(0f, 90f)); break;
                    case 5: Box(px, 0.8f, pz, 0.8f, 0.05f, 1.8f, Of(25f, 70f), Of(0f, 90f)); break;
                    default: Box(px, 0.12f, pz, 1.5f, 0.24f, 1.5f); break;
                }
            }
            grounds[r] = new NpcRoomGround($"room {r}", all, new[] { new Vector3(0f, 0f, -z - 0.5f), new Vector3(0f, 0f, z + 0.5f) }, new[] { Vector3.back, Vector3.forward });
        }
    }

    public NpcGround Ground(int room) => grounds[room];
    public IReadOnlyList<NpcBox> Solids(int room) => boxes[room];
    public void Size(int room, out Vector3 low, out Vector3 high) => (low, high) = (new Vector3(-sizes[room].x - 0.5f, -0.3f, -sizes[room].z - 0.5f), new Vector3(sizes[room].x + 0.5f, sizes[room].y + 0.3f, sizes[room].z + 0.5f));
    // Door 1 leads to door 0 of the next room.
    public int Behind(int room, int port, out int other) { other = 1 - port; return port == 1 ? (room + 1) % Rooms : (room + Rooms - 1) % Rooms; }
    public bool IsDoorOpen(int room, int port) => isOpen[port == 1 ? room : (room + Rooms - 1) % Rooms];
    public bool IsForbidden(RoomSpot at) => at.Room == 0 && (at.At - new Vector3(2f, at.At.y, 0f)).magnitude < 0.5f;

    // How deep a place is in something solid.
    public float Deep(int room, Vector3 at)
    {
        float most = 0f;
        foreach (NpcBox box in boxes[room])
        {
            Vector3 off = at - box.Middle;
            most = Mathf.Max(most, Mathf.Min(box.Half.x - Mathf.Abs(Vector3.Dot(off, box.X)), Mathf.Min(box.Half.y - Mathf.Abs(Vector3.Dot(off, box.Y)), box.Half.z - Mathf.Abs(Vector3.Dot(off, box.Z)))));
        }
        return most;
    }
    public bool IsInside(int room, Vector3 at) => Mathf.Abs(at.x) < sizes[room].x + 0.51f && Mathf.Abs(at.z) < sizes[room].z + 0.51f && at.y > -0.05f && at.y < sizes[room].y;
}

// One floor without anything.
class Field : IThrowWorld
{
    readonly List<NpcBox> boxes = new List<NpcBox> { NpcBox.Of(new Vector3(0f, -0.1f, 0f), new Vector3(40f, 0.2f, 40f), Vector3.zero) };
    readonly NpcGround ground;
    public Field() => ground = new NpcRoomGround("field", boxes, new[] { new Vector3(0f, 0f, -19f) }, new[] { Vector3.back });
    public NpcGround Ground(int room) => ground;
    public IReadOnlyList<NpcBox> Solids(int room) => boxes;
    public void Size(int room, out Vector3 low, out Vector3 high) => (low, high) = (new Vector3(-20f, -1f, -20f), new Vector3(20f, 30f, 20f));
    public int Behind(int room, int port, out int other) { other = -1; return -1; }
    public bool IsDoorOpen(int room, int port) => false;
    public bool IsForbidden(RoomSpot at) => false;
}

static class Throws
{
    // Metres for every weight over a flat floor: looking straight ahead with a short and a full wind-up, and the furthest of all looks.
    static void Flat()
    {
        var field = new Field();
        Console.WriteLine("\nflat floor        kg  ahead, short  ahead, full  furthest  strong, furthest  wind-up s  in air s  heard m  stuns s");
        foreach (Good what in new[] { Good.Signet, Good.PocketWatch, Good.Egg, Good.Broom, Good.Crow, Good.EyeJar, Good.Helmet, Good.Suitcase, Good.Skeleton, Good.Proof, Good.Bust, Good.BombPart, Good.GoldClock }.OrderBy(g => Goods.Of(g).Kilos))
        {
            float air = 0f;
            float Far(bool isStrong, float up, float power)
            {
                Size size = Goods.Of(what).Size;
                float round = size == Size.Small ? 0.05f : size == Size.Medium ? 0.14f : 0.25f;
                Flight way = ThrowRules.Plan(field, what, new RoomSpot(0, new Vector3(0f, 1.45f, 0f)), ThrowRules.Speed(what, isStrong, 0f, up, power), round, round, new RoomSpot(0, Vector3.zero), out RoomSpot lands);
                air = way.Lasts;
                return lands.At.z;
            }
            float Most(bool isStrong) => Enumerable.Range(-10, 90).Max(up => Far(isStrong, up, 1f));
            float most = Most(false), strong = Most(true), little = Far(false, 0f, 0.1f), full = Far(false, 0f, 1f);
            Console.WriteLine($"{Goods.Of(what).Name,-15} {Goods.Of(what).Kilos,4:0.0}  {little,12:0.0}  {full,11:0.0}  {most,8:0.0}  {strong,16:0.0}  {ThrowRules.Full(what),9:0.0}  {air,8:0.0}  {ThrowRules.Heard(what),7:0}  {ThrowRules.Dazes(what),7:0.0}");
        }
        Console.WriteLine();
    }

    static readonly Good[] things = { Good.PocketWatch, Good.RedShroom, Good.Salt, Good.Egg, Good.EyeJar, Good.Urn, Good.IronMask, Good.Suitcase, Good.Bust, Good.GoldClock, Good.BombPart, Good.Proof };

    class Sum { public int Count, Doors, Tables, Shut; public float Far, Most, Takes; }

    static void Main(string[] args)
    {
        int many = args.Length > 0 ? int.Parse(args[0]) : 200000, castles = Math.Max(1, many / 500), done = 0;
        var bad = new Dictionary<string, int>(); var examples = new List<string>(); var sums = things.ToDictionary(t => t, _ => new Sum());
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int c = 0; c < castles; c++)
        {
            var chance = new Random(c * 7919 + 3);
            Castle castle;
            try { castle = new Castle(chance); } catch (InvalidOperationException) { continue; }
            for (int n = 0; n < 500; n++)
            {
                int room = chance.Next(Castle.Rooms);
                castle.Size(room, out Vector3 low, out Vector3 high);
                Vector3 feet = default; bool stands = false;
                for (int i = 0; i < 200 && !stands; i++) stands = castle.Ground(room).Stands(new Vector3(low.x + (high.x - low.x) * (float)chance.NextDouble(), chance.Next(2) * 2.3f, low.z + (high.z - low.z) * (float)chance.NextDouble()), 0.3f, out feet);
                if (!stands) continue;

                Good what = things[chance.Next(things.Length)];
                Goods good = Goods.Of(what);
                float round = good.Size == Size.Small ? 0.05f : good.Size == Size.Medium ? 0.14f : 0.25f, wide = good.Size == Size.Large ? 0.35f : round;
                float eye = 1.25f + 0.5f * (float)chance.NextDouble(), power = chance.Next(3) == 0 ? 1f : (float)chance.NextDouble();
                var home = new RoomSpot(room, feet);
                bool isStrong = chance.Next(4) == 0;
                // Nobody stands with his head in a board.
                if (castle.Deep(room, feet + Vector3.up * (eye - ThrowRules.BelowEyes)) > 0f) continue;
                Flight flight = ThrowRules.Plan(castle, what, new RoomSpot(room, feet + Vector3.up * (eye - ThrowRules.BelowEyes)), ThrowRules.Speed(what, isStrong, (float)chance.NextDouble() * 360f, (float)chance.NextDouble() * 150f - 75f, power), round, wide, home, out RoomSpot lands);
                Check(flight, lands, "");
                Sum sum = sums[what];
                sum.Count++; sum.Takes += flight.Lasts;
                if (lands.Room != room) sum.Doors++;
                else { float far = new Vector2(lands.At.x - feet.x, lands.At.z - feet.z).magnitude; sum.Far += far; sum.Most = Math.Max(sum.Most, far); }
                if (!castle.Ground(lands.Room).Stands(lands.At, 0.12f, out Vector3 floor) || Mathf.Abs(floor.y - lands.At.y) > 0.35f) sum.Tables++;
                // It hits somebody half of the way.
                if (n % 4 == 0 && flight.Parts.Count > 1)
                {
                    ThrowRules.Stop(castle, flight, flight.Parts[flight.Parts.Count - 1].Begins * (float)chance.NextDouble(), wide, home, out lands);
                    Check(flight, lands, "after a hit: ");
                }
                done++;

                void Wrong(string why, RoomSpot at)
                {
                    bad[why] = bad.TryGetValue(why, out int times) ? times + 1 : 1;
                    if (examples.Count < 14 && (bad[why] <= 5)) examples.Add($"{why}: castle {c}, throw {n}, {what} from {room} {feet} to {at.Room} {at.At}, {flight.Parts.Count} parts, {flight.Lasts:0.00} s");
                }

                void Check(Flight one, RoomSpot end, string when)
                {
                    if (!castle.IsInside(end.Room, end.At + Vector3.up * 0.02f)) Wrong(when + "ends outside", end);
                    if (castle.Deep(end.Room, end.At + Vector3.up * (round + 0.02f)) > 0.01f) Wrong(when + "ends in something", end);
                    if (castle.IsForbidden(end)) Wrong(when + "ends in the basket", end);
                    bool isFloor = castle.Ground(end.Room).Stands(end.At, 0.12f, out Vector3 under) && Mathf.Abs(under.y - end.At.y) < 0.35f;
                    if (!isFloor && !ThrowRules.IsAtHand(castle, end.Room, end.At, round)) Wrong(when + "nobody gets to it", end);
                    // Nothing below it.
                    if (castle.Deep(end.Room, end.At + Vector3.down * 0.01f) <= 0f) Wrong(when + "floats", end);
                    if (one.Lasts > 7f || float.IsNaN(one.Lasts)) Wrong(when + "never ends", end);
                    RoomSpot last = ThrowRules.At(one, one.Lasts);
                    if (last.Room != end.Room || (last.At - end.At - Vector3.up * round).magnitude > 0.02f) Wrong(when + "the way does not end where it lies", end);
                    // The last hop rolls off something, the rest goes through nothing.
                    RoomSpot before = ThrowRules.At(one, 0f);
                    float rolls = one.Parts[one.Parts.Count - 1].Begins;
                    for (float t = 0f; t < rolls; t += 0.01f)
                    {
                        RoomSpot now = ThrowRules.At(one, t);
                        if (castle.Deep(now.Room, now.At) > 0.01f) { Wrong(when + "goes through something", now); break; }
                        if (now.Room == before.Room && (now.At - before.At).magnitude > 0.35f) { Wrong(when + "jumps", now); break; }
                        before = now;
                    }
                }
            }
        }
        Console.WriteLine($"{done} throws in {castles} castles, {clock.Elapsed.TotalMilliseconds * 1000 / done:0} us each with all checks");
        Console.WriteLine("thing            kg  metres/s  mean m  most m  seconds  other room  on furniture");
        foreach ((Good what, Sum s) in sums) Console.WriteLine($"{what,-14} {Goods.Of(what).Kilos,5:0.0}  {ThrowRules.Fast(what, false),8:0.0}  {s.Far / Math.Max(1, s.Count - s.Doors),6:0.0}  {s.Most,6:0.0}  {s.Takes / Math.Max(1, s.Count),7:0.0}  {100f * s.Doors / Math.Max(1, s.Count),9:0.0}%  {100f * s.Tables / Math.Max(1, s.Count),11:0.0}%");
        Flat();
        Console.WriteLine(bad.Count == 0 ? "NOTHING in an impossible place" : string.Join("\n", bad.OrderByDescending(b => b.Value).Select(b => $"WRONG {b.Value} x {b.Key}")));
        foreach (string one in examples) Console.WriteLine("  " + one);
    }
}
