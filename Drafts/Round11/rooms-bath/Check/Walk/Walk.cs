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
                // Before the hiding places, into the bath, around the boiler and to the wash corner.
                foreach ((string what, Vector3 at) in new[] { ("cubicle 2", new Vector3(-2.15f, 0f, 3.4f)), ("cubicle 4", new Vector3(0.45f, 0f, 3.4f)), ("cubicle 6", new Vector3(3.05f, 0f, 3.4f)), ("cupboard", new Vector3(-5.9f, 0f, -3.3f)), ("stone bench", new Vector3(6.4f, 0f, 4.35f)), ("boiler", new Vector3(-5.2f, 0f, 3.9f)), ("bath", new Vector3(0f, -1.5f, 0f)), ("basins", new Vector3(3f, 0f, -4.2f)) })
                {
                    var way = new List<Vector3>();
                    bool isThere = ground.Route(own[0].at - Out(own[0].turn) * 0.9f, at, way) && (way[^1] - at).magnitude < 0.6f;
                    if (!isThere) bad++;
                    words.Add(what + (isThere ? " ok" : $" NOT REACHED, ends at {(way.Count > 0 ? way[^1] : Vector3.zero)}"));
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
