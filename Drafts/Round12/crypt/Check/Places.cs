using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Does everything fit, and does everybody get everywhere: on the solid boxes of the plan and the cords.
public static partial class Tool
{
    const float Step = 0.05f;

    static bool IsIn(RoomPlan.Box b, Vector3 at, Vector3 more)
    {
        Vector3 p = Quaternion.Inverse(Quaternion.Euler(b.Turn)) * (at - b.Middle);
        return Mathf.Abs(p.x) < b.Size.x / 2f + more.x && Mathf.Abs(p.y) < b.Size.y / 2f + more.y && Mathf.Abs(p.z) < b.Size.z / 2f + more.z;
    }

    // Does an upright cylinder touch it.
    static bool Stands(Vector3 feet, float radius, float low, float tall) => !Plan.Solid.Any(b =>
    {
        float half = Mathf.Abs((Quaternion.Euler(b.Turn) * V(b.Size.x, 0f, 0f)).y) / 2f + b.Size.y / 2f;
        if (b.Middle.y - half > tall || b.Middle.y + half < low) return false;
        Vector3 p = Quaternion.Euler(0f, -b.Turn.y, 0f) * (feet - b.Middle);
        return new Vector2(Mathf.Max(0f, Mathf.Abs(p.x) - b.Size.x / 2f), Mathf.Max(0f, Mathf.Abs(p.z) - b.Size.z / 2f)).magnitude < radius;
    });

    static HashSet<(int, int)> Reach(Func<Vector3, bool> isFree, Vector3 from)
    {
        var done = new HashSet<(int, int)>();
        var line = new Queue<(int, int)>();
        void Try(int x, int z)
        {
            if (done.Contains((x, z)) || Mathf.Abs(x * Step) > Plan.Size.x / 2f || Mathf.Abs(z * Step) > Plan.Size.z / 2f || !isFree(V(x * Step, 0f, z * Step))) return;
            done.Add((x, z));
            line.Enqueue((x, z));
        }
        Try(Mathf.RoundToInt(from.x / Step), Mathf.RoundToInt(from.z / Step));
        while (line.Count > 0)
        {
            (int x, int z) = line.Dequeue();
            Try(x + 1, z); Try(x - 1, z); Try(x, z + 1); Try(x, z - 1);
        }
        return done;
    }

    static void Places()
    {
        Console.WriteLine($"{Plan.Loots.Length} places: " + string.Join(", ", Plan.Loots.GroupBy(l => (l.Kind, l.Most)).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key.Kind} {g.Key.Most}")) + $"; {Plan.Hides.Length} to hide: " + string.Join(", ", Plan.Hides.Select(h => h.Kind)));
        if (Plan.Loots.Select(l => l.Number).Distinct().Count() != Plan.Loots.Length) Console.WriteLine("BAD: a number twice");
        // A drawer brings it out.
        foreach (RoomPlan.Loot l in Plan.Loots.Where(l => !l.IsDrawer))
        {
            // As wide and high as the largest of that size.
            Vector3 half = l.Most == Size.Small ? V(0.07f, 0.05f, 0.07f) : l.Most == Size.Medium ? V(0.2f, 0.17f, 0.15f) : V(0.24f, 0.55f, 0.2f);
            foreach (RoomPlan.Box b in Plan.Solid)
                for (int i = 0; i < 27; i++)
                    if (IsIn(b, l.At + Quaternion.Euler(0f, l.Turn, 0f) * V((i % 3 - 1) * half.x, half.y + 0.015f + (i / 3 % 3 - 1) * half.y * 0.98f, (i / 9 - 1) * half.z), Vector3.zero)) { Console.WriteLine($"BAD: loot {l.Number} ({l.Most} {l.Kind}) is in {b.Name}"); break; }
        }

        Vector3[] doors = Plan.Ports.Select(p => p.At - Quaternion.Euler(0f, p.Turn, 0f) * Vector3.forward * 1.2f).ToArray();
        foreach ((string who, float eye, float tall, float low, float radius) in new[] { ("nerd", 1.76f, 1.95f, 1.15f, 0.22f), ("driver", 1.4f, 1.6f, 0.8f, 0.34f), ("tourist", 1.25f, 1.45f, 0.95f, 0.22f), ("bro", 1.57f, 1.75f, 1.05f, 0.32f) })
        {
            bool IsFree(Vector3 at, float high) => Stands(at, radius, 0.3f, high) && !Crypt.Sleepers.Any(s => CryptCords.Touches(s.From, s.To, at, high, radius));
            var up = Reach(at => IsFree(at, tall), doors[0]);
            var bent = Reach(at => IsFree(at, low), doors[0]);
            var any = Reach(at => Stands(at, radius, 0.3f, tall), doors[0]);
            bool At(HashSet<(int, int)> all, Vector3 to) => all.Contains((Mathf.RoundToInt(to.x / Step), Mathf.RoundToInt(to.z / Step)));
            const float arm = 1.9f;
            // On the ground first, and then nothing solid between the eyes and the top of the thing.
            bool Takes(HashSet<(int x, int z)> all, float high, RoomPlan.Loot l) => all.Any(c =>
            {
                Vector3 from = V(c.x * Step, high, c.z * Step), to = l.At + Vector3.up * (l.Most == Size.Small ? 0.05f : l.Most == Size.Medium ? 0.15f : 0.5f);
                if ((to - from).magnitude > arm) return false;
                for (float t = 0.05f; t < 0.93f; t += 0.03f) { Vector3 p = Vector3.Lerp(from, to, t); foreach (RoomPlan.Box b in Plan.Solid) if (IsIn(b, p, Vector3.zero)) return false; }
                return true;
            });
            int[] not = Plan.Loots.Where(l => !Takes(up, eye, l) && !(l.Kind == StashKind.Below && Takes(up, eye - tall + low, l))).Select(l => l.Number).ToArray();
            Console.WriteLine($"{who,-8} upright without a bell {100f * up.Count / any.Count:0}% of the floor, other door {At(up, doors[1])}; crouched {100f * bent.Count / any.Count:0}%, other door {At(bent, doors[1])}; cannot take without a bell: {(not.Length == 0 ? "nothing" : string.Join(" ", not))}");
        }
        foreach (float wide in new[] { 1.2f, 1.5f, 1.7f, 1.9f })
            Console.WriteLine($"{wide} m wide from door to door: {Reach(at => Stands(at, wide / 2f, 0.3f, 1.6f), doors[0]).Contains((Mathf.RoundToInt(doors[1].x / Step), Mathf.RoundToInt(doors[1].z / Step)))}, without a bell (1.8 m high): {Reach(at => Stands(at, wide / 2f, 0.3f, 1.8f) && !Crypt.Sleepers.Any(s => CryptCords.Touches(s.From, s.To, at, 1.8f, wide / 2f)), doors[0]).Contains((Mathf.RoundToInt(doors[1].x / Step), Mathf.RoundToInt(doors[1].z / Step)))}");
        foreach (RoomPlan.Hide h in Plan.Hides)
        {
            Vector3 front = h.At + Quaternion.Euler(0f, h.Turn, 0f) * Vector3.forward * 0.95f;
            Console.WriteLine($"hide {h.Kind} at {h.At}: before it {(Stands(front, 0.34f, 0.3f, 1.9f) ? "free" : "NOT FREE")}");
        }
        // The demon himself.
        var boxes = Plan.Solid.Select(b => { Quaternion q = Quaternion.Euler(b.Turn); return new NpcBox { Middle = b.Middle, Half = b.Size / 2f, X = q * Vector3.right, Y = q * Vector3.up, Z = q * Vector3.forward }; }).ToArray();
        var ground = new NpcRoomGround("Crypt", boxes, Plan.Ports.Select(p => p.At).ToArray(), Plan.Ports.Select(p => Quaternion.Euler(0f, p.Turn, 0f) * Vector3.forward).ToArray());
        foreach ((Vector3 from, Vector3 to, string what) in new[] { (doors[0], doors[1], "door to door") }.Concat(Plan.Hides.Select(h => (doors[0], h.At + Quaternion.Euler(0f, h.Turn, 0f) * Vector3.forward * 0.95f, "to " + h.Kind))))
        {
            var way = new List<Vector3>();
            bool isThere = ground.Route(from, to, way);
            float far = 0f;
            Vector3 at = from;
            foreach (Vector3 next in way) { far += (next - at).magnitude; at = next; }
            Console.WriteLine($"he walks {what}: {(isThere ? $"{far:0.0} m" : "NO WAY")}");
        }
        foreach (var g in Root.GetComponentsInChildren<MeshFilter>(true).GroupBy(m => { Transform t = m.transform; while (t.parent.parent != Root && t.parent != Root) t = t.parent; return t.parent == Root ? "Shell " + m.name : t.name; }).OrderByDescending(g => g.Sum(m => m.sharedMesh.GetIndexCount(0, 0)))) Console.Write($"{g.Key} {g.Sum(m => m.sharedMesh.GetIndexCount(0, 0) / 3)}; ");
        Console.WriteLine();
    }
}
