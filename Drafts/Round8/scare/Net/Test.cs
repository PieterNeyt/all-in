using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Test
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static void Box(float x0, float y0, float z0, float x1, float y1, float z1, bool isDoor = false) => Physics.All.Add(new Collider { Low = V(x0, y0, z0), High = V(x1, y1, z1), IsDoor = isDoor });

    // Runs from every point to a player who runs away along "flees"; tells the worst.
    static void Try(string name, Vector3 feet, Func<float, Vector3> flees)
    {
        var net = new CatchNet(feet);
        int frames = 0; for (; !net.IsDone; frames++) net.Grow(2.5f);
        float longest = 0f; int through = 0, never = 0, from = 0;
        for (int i = 0; i < net.At.Count; i++)
        {
            if (net.Far[i] < 4f || net.Far[i] > 14f) continue;
            from++;
            var way = new CatchWay(net.WayFrom(i));
            float gone = 0f, t = 0f; Vector3 was = way.At(0f); bool isThere = false;
            for (; t < 5f && !isThere; t += 1f / 60f)
            {
                gone += 9f * (t > 2.5f ? 1.25f : 1f) * Math.Clamp(t / 0.12f + 0.3f, 0f, 1f) / 60f;
                Vector3 goal = flees(t); if ((goal - way.End).magnitude > 0.3f) way.Add(goal);
                Vector3 now = way.At(gone);
                if ((now - was).magnitude > 1e-4f && (now - feet).magnitude > 1.6f && CatchNet.IsBetween(was + Vector3.up, now + Vector3.up)) through++;
                was = now; Vector3 rest = goal - now;
                isThere = new Vector2(rest.x, rest.z).magnitude < 0.95f && MathF.Abs(rest.y) < 1.2f;
            }
            if (!isThere) never++;
            longest = MathF.Max(longest, t);
        }
        Console.WriteLine($"{name}: {net.At.Count} points in {frames} frames, highest {net.At.Max(p => p.y):0.0} m; from {from} places: reached within {longest:0.00} s, never {never}, steps through something solid {through}");
    }

    public static void Main()
    {
        // Two rooms, a door leaf in between, a table, a cupboard, and stairs of 18 cm to a landing.
        Box(-10, -1, -10, 10, 0, 10); Box(-10, 0, -10, -9.8f, 3, 10); Box(9.8f, 0, -10, 10, 3, 10); Box(-10, 0, -10, 10, 3, -9.8f); Box(-10, 0, 9.8f, 10, 3, 10);
        Box(-10, 0, -0.1f, -1, 3, 0.1f); Box(1, 0, -0.1f, 10, 3, 0.1f); Box(-1, 0, -0.05f, 1, 3, 0.05f, true);
        Box(-3, 0.74f, 3, 1, 0.8f, 5); foreach (float x in new[] { -3f, 0.9f }) foreach (float z in new[] { 3f, 4.9f }) Box(x, 0, z, x + 0.1f, 0.74f, z + 0.1f);
        Box(3, 0, 2, 4, 2, 6);
        for (int i = 0; i < 8; i++) Box(6, 0, -2 - 0.4f * i - 0.4f, 8, 0.18f * (i + 1), -2 - 0.4f * i); Box(6, 0, -9, 8, 1.44f, -5.2f);
        Try("open floor, stands still", V(-6, 0, 7), _ => V(-6, 0, 7));
        Try("runs away at 4.3 m/s", V(-6, 0, 7), t => V(-6 + 4.3f * MathF.Min(t, 3f), 0, 7));
        Try("under the table", V(-1, 0, 4), _ => V(-1, 0, 4));
        Try("behind the door", V(0, 0, -6), _ => V(0, 0, -6));
        Try("up on the landing", V(7, 1.44f, -7), _ => V(7, 1.44f, -7));
    }
}
