using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

// Walks from every door of every room to every other door, on the solid boxes that House.Ground takes.
static class Walk
{
    static (Vector3, float) P(float x, float y, float z, float turn) => (new Vector3(x, y, z), turn);
    static readonly Dictionary<string, (Vector3 at, float turn)[]> ports = new()
    {
        ["Hall"] = new[] { P(-13.5f, 0, 8, -90), P(13.5f, 0, 8, 90), P(-5.5f, 5.4f, 27.5f, 0), P(5.5f, 5.4f, 27.5f, 0) },
        ["Bedroom"] = new[] { P(-6, 0, -.55f, -90), P(6, 0, -.55f, 90), P(.5f, 0, -5, 180) },
        ["Arched corridor"] = new[] { P(0, 0, -10, 180), P(0, 0, 10, 0), P(-2.5f, 0, 0, -90) },
        ["Library"] = new[] { P(-9, 0, 0, 270), P(9, 0, 0, 90), P(0, 0, -9, 180) },
        ["BathHouse"] = new[] { P(-8, 0, -1.5f, 270), P(8, 0, 1.5f, 90), P(-1.875f, 0, -6, 180) },
        ["Chair room"] = new[] { P(-7, 0, -4.6f, 270), P(7, 0, -4.6f, 90), P(-1.5f, 0, -8, 180) },
        ["Portrait gallery"] = new[] { P(0, 0, -12, 180), P(0, 0, 12, 0), P(-4, 0, 0, -90) },
        ["Dining hall"] = new[] { P(-9, 0, -7.8f, -90), P(9, 0, 5.4f, 90), P(0, 0, -16, 180) },
    };

    static int Main(string[] args)
    {
        int bad = 0;
        foreach (string part in File.ReadAllText(args[0]).Split("room ").Skip(1))
        {
            string[] lines = part.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            string name = lines[0].Trim();
            NpcBox[] boxes = lines.Skip(1).Select(l => l.Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray()).Select(n => new NpcBox { Middle = new(n[0], n[1], n[2]), Half = new(n[3], n[4], n[5]), X = new(n[6], n[7], n[8]), Y = new(n[9], n[10], n[11]), Z = new(n[12], n[13], n[14]) }).ToArray();
            (Vector3 at, float turn)[] own = ports[name];
            Vector3 Out(float t) => new Vector3(Mathf.Sin(t * Mathf.Deg2Rad), 0f, Mathf.Cos(t * Mathf.Deg2Rad));
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var ground = new NpcRoomGround(name, boxes, own.Select(p => p.at).ToArray(), own.Select(p => Out(p.turn)).ToArray());
                long made = watch.ElapsedMilliseconds;
                var words = new List<string>();
                for (int a = 0; a < own.Length; a++)
                    for (int b = 0; b < own.Length; b++)
                    {
                        if (a == b) continue;
                        var way = new List<Vector3>();
                        Vector3 from = own[a].at - Out(own[a].turn) * 0.9f, to = own[b].at - Out(own[b].turn) * 0.9f;
                        bool isThere = ground.Route(from, to, way);
                        float far = 0f;
                        foreach (Vector3 next in way) { far += (next - from).magnitude; from = next; }
                        if (!isThere) bad++;
                        if (a < b || !isThere) words.Add(isThere ? $"{a}-{b} {far:0} m" : $"{a}-{b} NO WAY");
                    }
                if (name == "Chair room")
                {
                    // Before every hiding place and at both ends of the bare ways, as the hunter asks it.
                    foreach ((float x, float z) in new[] { (-5f, -1.5f), (5f, 2.4f), (-5f, 2.3f), (4.9f, 1.8f), (2f, -6.1f), (-1.5f, 6f), (-3.7f, 4.7f), (3.8f, 4.6f), (3.4f, -4.6f) })
                    {
                        var p = new Vector3(x, 0.8f * Math.Clamp((z + 2.6f) / 9.6f, 0f, 1f), z);
                        var way = new List<Vector3>();
                        bool isThere = ground.Stands(p, 0.3f, out _) && ground.Route(own[2].at - Out(own[2].turn) * 0.9f, p, way);
                        if (!isThere) { bad++; Console.WriteLine($"BAD  he does not come to {x} {z}"); }
                    }
                    for (float z = 7.4f; z > -7.5f; z -= 0.25f) Console.WriteLine($"     {z,5:0.00} " + string.Concat(Enumerable.Range(0, 53).Select(i => { var p = new Vector3(-6.5f + i * 0.25f, 0.8f * Math.Clamp((z + 2.6f) / 9.6f, 0f, 1f), z); return ground.Stands(p, 0.35f, out _) ? '#' : ground.Stands(p, 0.3f, out _) ? '+' : '.'; })));
                }
                if (name == "Bedroom")
                {
                    Console.WriteLine("     clear floor of the bedroom: # 0.5 m free, + 0.35 m, z from +4 down to -4, x from -5.5");
                    for (float z = 4.25f; z > -4.6f; z -= 0.5f) Console.WriteLine($"     {z,5:0.00} " + string.Concat(Enumerable.Range(0, 23).Select(i => { var p = new Vector3(-5.5f + i * 0.5f, 0f, z); return ground.Stands(p, 0.5f, out Vector3 floor) && Mathf.Abs(floor.y) < 0.1f ? '#' : ground.Stands(p, 0.35f, out floor) && Mathf.Abs(floor.y) < 0.1f ? '+' : '.'; })));
                }
                Console.WriteLine($"ok   {name}: made in {made} ms; {string.Join(", ", words)}");
            }
            catch (InvalidOperationException e) { bad++; Console.WriteLine("BAD  " + e.Message); }
        }
        return bad;
    }
}
