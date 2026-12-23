using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The bath house in boxes (numbers of BathHouse.cs): who counts as hidden in the last cubicle, and whether every way of the host ends in front of its door.
public static class Test
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static void Box(float x0, float y0, float z0, float x1, float y1, float z1) => Physics.All.Add(new Collider { Low = V(x0, y0, z0), High = V(x1, y1, z1) });

    // As LateCatch.IsHidden.
    static bool IsHidden(Vector3 eye)
    {
        int shut = 0;
        for (int i = 0; i < 12; i++) if (CatchNet.IsBetween(eye, eye + V(MathF.Sin(i * MathF.PI / 6f), 0f, MathF.Cos(i * MathF.PI / 6f)) * 1.4f)) shut++;
        return shut >= 9;
    }

    public static void Main()
    {
        Vector3 hinge = V(2.465f, 0f, 4f), stop = hinge + V(0.585f, 0f, -0.42f);
        // The floor with the bath left out, walls, partitions, the shut doors, and the last one open at 158 degrees in small pieces.
        Box(-8, -1, -6, 8, 0, -2.45f); Box(-8, -1, 2.15f, 8, 0, 6); Box(-8, -1, -2.45f, -4.2f, 0, 2.15f); Box(4.2f, -1, -2.45f, 8, 0, 2.15f);
        Box(-8, 0, -6, -7.5f, 4, 6); Box(7.5f, 0, -6, 8, 4, 6); Box(-8, 0, -6, 8, 4, -5.5f); Box(-8, 0, 5.5f, 8, 4, 6);
        for (int i = 0; i <= 6; i++) Box(-4.1f + i * 1.3f - 0.04f, 0.38f, 3.95f, -4.1f + i * 1.3f + 0.04f, 2.15f, 5.5f);
        for (int i = 0; i < 5; i++) Box(-4.035f + i * 1.3f, 0.38f, 3.97f, -2.865f + i * 1.3f, 2.32f, 4.03f);
        for (int i = 0; i < 12; i++) { float u = (i + 0.5f) * 1.17f / 12f, a = 158f * MathF.PI / 180f; Vector3 p = hinge + V(MathF.Cos(a) * u, 0f, -MathF.Sin(a) * u); Box(p.x - 0.05f, 0.38f, p.z - 0.05f, p.x + 0.05f, 2.32f, p.z + 0.05f); }
        Box(2.85f, 0, 4.8f, 3.25f, 0.42f, 5.5f); Box(4.85f, 0, 4.65f, 5.55f, 0.7f, 5.35f); Box(6.95f, 0, 3.4f, 7.5f, 0.5f, 5.3f);
        foreach ((string who, float eye, float radius) in new[] { ("thin", 1.76f, 0.22f), ("big", 1.4f, 0.34f) })
        {
            string at = string.Join(" ", new[] { 4.0f, 4.2f, 4.3f, 4.4f, 4.6f, 4.8f, 5.1f }.Select(z => $"z {z:0.0}: {(IsHidden(V(3.05f, eye, z)) ? "hidden" : "open")}{(z - 4f > 0.3f && z - 4f < 1.5f ? "+inside" : "")};"));
            Console.WriteLine($"{who}, room {1.22f - 2f * radius:0.00} m to spare across: {at}");
            // Moved to an edge of the cubicle the answer may not be different.
            int same = 0, all = 0;
            for (float x = 2.5f + radius; x <= 3.6f - radius; x += 0.05f) for (float z = 4.35f; z < 5.5f - radius; z += 0.05f) { all++; if (IsHidden(V(x, eye, z))) same++; }
            Console.WriteLine($"  hidden at {same} of {all} places inside");
        }
        foreach (float deep in new[] { 4.35f, 4.7f })
        {
            var net = new CatchNet(V(3.05f, 0f, deep));
            while (!net.IsDone) net.Grow(100f);
            int[] from = Enumerable.Range(0, net.At.Count).Where(i => net.Far[i] > 3f && net.Far[i] < 9f).ToArray();
            int wrong = 0, inside = 0; float longest = 0f;
            foreach (int i in from)
            {
                var along = new CatchWay(net.WayFrom(i));
                var before = new List<Vector3> { along.At(0f) };
                float far = 0.25f;
                for (; far < along.Length && (along.At(far) - stop).magnitude > 0.8f; far += 0.25f) before.Add(along.At(far));
                if (far >= along.Length) wrong++;
                if (before.Any(p => p.z > 3.95f && p.x > 2.4f && p.x < 3.7f)) inside++;
                before.Add(stop);
                longest = MathF.Max(longest, new CatchWay(before).Length);
            }
            Console.WriteLine($"player at z {deep}: {from.Length} places to come from, {wrong} ways miss the door, {inside} go into the cubicle, longest {longest:0.0} m = {longest / 1.25f + 0.5f:0.0} s");
        }
    }
}
