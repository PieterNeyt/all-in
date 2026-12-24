// Can both bodies walk in and out, is there room for two with the door shut, and does nothing come where another room can stand.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using UnityEngine;

static class Fit
{
    const float Cell = 0.05f, Step = 0.3f;
    static readonly (string name, float radius, float tall)[] Bodies = { ("thin", 0.22f, 1.95f), ("wide", 0.34f, 1.6f) };

    class Block { public Matrix4x4 To; public Vector3 Half, Middle; public string Name; public float Scale; }

    static List<Block> Blocks(Transform room) => room.GetComponentsInChildren<BoxCollider>().Where(b => !b.isTrigger && !(b is null)).Select(b =>
    {
        Matrix4x4 to = b.transform.worldToLocalMatrix;
        return new Block { To = to, Half = b.size / 2f, Middle = b.center, Name = b.name };
    }).ToList();

    // Upright and round: what of it is within a box. The box may lean.
    static bool Hits(Block b, Vector3 feet, float radius, float low, float high)
    {
        for (float y = low + radius; ; y += 0.12f)
        {
            y = Mathf.Min(y, high - radius);
            Vector3 p = b.To.MultiplyPoint3x4(feet + Vector3.up * y) - b.Middle, q = new Vector3(Mathf.Max(0f, Mathf.Abs(p.x) - b.Half.x), Mathf.Max(0f, Mathf.Abs(p.y) - b.Half.y), Mathf.Max(0f, Mathf.Abs(p.z) - b.Half.z));
            if (q.magnitude < radius) return true;
            if (y >= high - radius) return false;
        }
    }

    // Where the feet come to stand, from a bit above the last floor. Below 0: nowhere.
    static float Floor(List<Block> near, float x, float z, float from)
    {
        float best = -9f;
        foreach (Block b in near)
        {
            Vector3 o = b.To.MultiplyPoint3x4(new Vector3(x, from + Step, z)) - b.Middle, d = b.To.MultiplyVector(Vector3.down);
            float enter = 0f, leave = 9f;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-6f) { if (Mathf.Abs(o[i]) > b.Half[i]) leave = -1f; continue; }
                float a = (-b.Half[i] - o[i]) / d[i], c = (b.Half[i] - o[i]) / d[i];
                enter = Mathf.Max(enter, Mathf.Min(a, c));
                leave = Mathf.Min(leave, Mathf.Max(a, c));
            }
            if (leave >= enter && enter > 0f) best = Mathf.Max(best, from + Step - enter);
        }
        return best;
    }

    static Dictionary<(int, int), float> Walk(List<Block> blocks, Vector3 start, float radius, float tall, float far)
    {
        var near = blocks.Where(b => { Vector3 p = b.To.MultiplyPoint3x4(start) - b.Middle; return new Vector3(Mathf.Max(0f, Mathf.Abs(p.x) - b.Half.x), Mathf.Max(0f, Mathf.Abs(p.y) - b.Half.y), Mathf.Max(0f, Mathf.Abs(p.z) - b.Half.z)).magnitude < far + 2f; }).ToList();
        var been = new Dictionary<(int, int), float>();
        bool Fits(float x, float y, float z) => !near.Any(b => Hits(b, new Vector3(x, y, z), radius, 0.12f, tall));
        float first = Floor(near, start.x, start.z, start.y);
        if (first < -1f || !Fits(start.x, first, start.z)) return been;
        var todo = new Queue<(int, int)>();
        been[(0, 0)] = first;
        todo.Enqueue((0, 0));
        while (todo.Count > 0)
        {
            (int i, int k) = todo.Dequeue();
            foreach ((int a, int b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var next = (i + a, k + b);
                if (been.ContainsKey(next) || Mathf.Sqrt(next.Item1 * next.Item1 + next.Item2 * next.Item2) * Cell > far) continue;
                float x = start.x + next.Item1 * Cell, z = start.z + next.Item2 * Cell, y = Floor(near, x, z, been[(i, k)]);
                // Nobody falls: what goes down further than a step does not count as a way.
                if (y < been[(i, k)] - Step || !Fits(x, y, z)) continue;
                been[next] = y;
                todo.Enqueue(next);
            }
        }
        return been;
    }

    public static void Check(List<Room> rooms, SmallRooms small, JsonElement plans, Action<bool, string> say)
    {
        Console.WriteLine("FITS IN THE CASTLE");
        foreach (SmallDoor door in small.Doors)
        {
            Transform root = door.Way;
            while (root.parent != null) root = root.parent;
            JsonElement plan = plans.GetProperty(root.name);
            float least = 99f;
            string which = "";
            // Every corner of what is solid, seen from every port: its z points out of the room.
            var solids = door.Way.parent.children.Where(c => c.name == "Solid" && door.Way.parent.name == "Small room").SelectMany(c => c.GetComponentsInChildren<BoxCollider>()).ToArray();
            foreach (JsonProperty port in plan.GetProperty("ports").EnumerateObject())
            {
                float[] m = port.Value.EnumerateArray().Select(v => (float)v.GetDouble()).ToArray();
                foreach (BoxCollider b in solids)
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 p = b.transform.TransformPoint(b.center + Vector3.Scale(b.size / 2f, new Vector3(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1))), d = p - new Vector3(m[9], m[10], m[11]);
                        float behind = -Vector3.Dot(d, new Vector3(m[6], m[7], m[8]));
                        if (behind < least) (least, which) = (behind, port.Name);
                    }
            }
            if (solids.Length > 0) say(least >= 0f, $"{door.Name}: {least:0.00} m behind the plane of the nearest port ({which}), so no neighbour can stand there");
        }

        Console.WriteLine("WALKING IN AND OUT");
        foreach (SmallDoor door in small.Doors)
        {
            Transform root = door.Way;
            while (root.parent != null) root = root.parent;
            // The leaf pushes nobody; shut it is a wall.
            foreach (bool isShut in new[] { false, true })
            {
                List<Block> blocks = Blocks(root);
                blocks.RemoveAll(b => b.Name == door.Solid.name && !isShut);
                if (!isShut) door.Solid.gameObject.activeSelf = true;
                var been = Bodies.Select(b => Walk(blocks, door.Way.TransformPoint(door.Name == "Library nook" ? -0.4f : 0f, 0f, -1.35f - (door.Name == "Library nook" ? 0.6f : 0f)), b.radius, b.tall, 8f)).ToArray();
                Vector3 start = door.Way.TransformPoint(door.Name == "Library nook" ? -0.4f : 0f, 0f, -1.35f - (door.Name == "Library nook" ? 0.6f : 0f));
                Vector3 At((int, int) c, float y) => door.Of(new Vector3(start.x + c.Item1 * Cell, y, start.z + c.Item2 * Cell));
                var inside = been.Select(w => w.Where(c => door.IsInside(At(c.Key, c.Value)) && At(c.Key, c.Value).z > 0.45f).Select(c => At(c.Key, c.Value)).ToArray()).ToArray();
                if (isShut) say(been.All(b => b.Count > 0) && inside.All(i => i.Length == 0), $"{door.Name}: shut, nobody gets through");
                else
                {
                    say(inside.All(i => i.Length > 0), $"{door.Name}: thin stands on {inside[0].Length * Cell * Cell:0.0} m2, wide on {inside[1].Length * Cell * Cell:0.0} m2 (middles)" + (inside.All(i => i.Length > 0) ? $", deepest {inside.Max(i => i.Max(p => p.z)):0.0} m, highest {inside.Max(i => i.Max(p => p.y)):0.0} m" : ""));
                    // Both in, out of the way of the leaf, not in each other, and within the chain.
                    float close = Bodies[0].radius + Bodies[1].radius + 0.03f;
                    bool Clear(Vector3 p, float r) => !door.IsInTheWay(p, r + 0.06f);
                    var thin = inside[0].Where(p => Clear(p, Bodies[0].radius)).ToArray();
                    int pairs = inside[1].Where(p => Clear(p, Bodies[1].radius)).Count(w => thin.Any(t => { float d = (t - w).magnitude; return d > close && d < 1.55f; }));
                    say(pairs > 0, $"{door.Name}: both inside with the door shut, in {pairs} places for the wide one");
                }
            }
        }
    }
}
