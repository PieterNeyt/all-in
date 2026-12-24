using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static partial class Look
{
    static float Damp(float now, float to, ref float speed, float time, float most, float dt) { float o = 2f / time, x = o * dt, e = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x), c = now - to, k = (speed + o * c) * dt; speed = (speed - o * k) * e; return to + (c + k) * e; }
    class Glider { Vector3 at, sent, speed; float untilSend, turn, sentTurn; readonly System.Random r = new System.Random(3); public Vector3 Place => at; public Vector3 Speed => speed; public float Turn => turn;
        public void Step(float t, Func<float, (Vector3, float)> way) { untilSend -= DT; if (untilSend <= 0f) { untilSend = (0.8f + 0.4f * (float)r.NextDouble()) / 15f; (sent, sentTurn) = way(t); } at.x = Damp(at.x, sent.x, ref speed.x, 0.1f, 1000f, DT); at.z = Damp(at.z, sent.z, ref speed.z, 0.1f, 1000f, DT); turn += (sentTurn - turn) * (1f - MathF.Exp(-DT / 0.1f)); } }

    static IEnumerable<(float t, Glider g)> Play(Func<float, (Vector3, float)> way, float danger, HunterMood mood, float secs)
    {
        Shape(danger, 0.3f * danger);
        var gait = new DemonGait(demon.Walker, 4); var g = new Glider();
        for (float t = 0f; t < secs; t += DT)
        {
            Joints(danger); g.Step(t, way);
            demon.transform.SetPositionAndRotation(g.Place, Quaternion.Euler(0f, g.Turn, 0f));
            if (mood == HunterMood.Drags) gait.Held = g.Place + Quaternion.Euler(0f, g.Turn, 0f) * V(0.2f, 0.62f, -0.6f);
            gait.Show(DT, danger, g.Speed, g.Place + Quaternion.Euler(0f, g.Turn, 0f) * V(0f, 1.7f, 5f), mood);
            yield return (t, g);
        }
    }

    public static void Judge(string[] a)
    {
        demon = Demon.Build().GetComponent<DemonLook>();
        foreach (Transform t in demon.GetComponentsInChildren<Transform>().ToArray()) if (t.name == "Dark place" || t.name == "Gash" || t.name == "Splinter" || t.name == "Shade" || t.name == "Splash" || t.name == "Slime" || t.name.StartsWith("Flying") || t.name.StartsWith("Rib ") || t.name == "Blood drop") t.gameObject.SetActive(false);
        var cases = new List<(string name, Func<float, (Vector3, float)> way, float danger, HunterMood mood)>();
        foreach (float d in new[] { 0f, 0.4f, 0.8f, 1f })
        {
            float walk = d == 1f ? 2.6f : 1.6f, hunt = d == 0f ? 3f : d == 0.4f ? 3.7f : d == 0.8f ? 4.3f : 2.6f; HunterMood run = d == 1f ? Wan : Hun;
            cases.Add(($"d{d} walk {walk}", Line(walk), d, Wan)); if (d < 1f) cases.Add(($"d{d} hunt {hunt}", Line(hunt), d, Hun)); else cases.Add(($"d1 wander 4.5", Line(4.5f), d, Wan));
            cases.Add(($"d{d} drags 1.5", Line(1.5f), d, HunterMood.Drags)); cases.Add(($"d{d} start-stop {walk}", Dashes(walk), d, Wan)); cases.Add(($"d{d} start-stop {hunt}", Dashes(hunt), d, run)); cases.Add(($"d{d} spin 90", Spin(90, 0.4f), d, Wan)); cases.Add(($"d{d} spin 180", Spin(180, 0.6f), d, Wan)); cases.Add(($"d{d} curve {hunt} r2", Ring(hunt, 2f), d, run)); cases.Add(($"d{d} sideways 1.6", SideWay(1.6f), d, Wan)); cases.Add(($"d{d} backwards 1.6", BackWay(1.6f), d, Wan));
        }
        if (a[1] == "stairs") { foreach (Trial q in Trials().Where(q => q.Name.Contains("stairs"))) { Shape(q.Danger(0f), 0f); Measure(q); } return; }
        MeshFilter[] shoes = new[] { "Shoe L", "Shoe R" }.Select(n => demon.GetComponentsInChildren<MeshFilter>().First(f => f.name == n)).ToArray();
        if (a[1] == "measure")
        {
            Console.WriteLine(Gauge.Head);
            foreach (var c in cases) { Shape(c.danger, 0f); var g = new Gauge(demon.Walker, shoes); foreach (var (t, k) in Play(c.way, c.danger, c.mood, 14f)) g.See(k.Place, k.Turn, t >= 2f); Console.WriteLine($"{c.name,-22} {g.Row()}"); }
            return;
        }
        foreach (string kind in a.Skip(2))
            Sheet($"{a[0]}/demon {kind}.png", 10, 220, 260, cases.Where(c => c.name.Contains(kind)).SelectMany(c =>
            {
                var g = new Gauge(demon.Walker, shoes); var seen = new List<byte[]>(); int from = -1, i = 0; bool slow = kind == "spin 90" || kind.Contains("stop"); int every = kind == "spin 90" ? 4 : kind == "hunt" ? 5 : 7;
                foreach (var (t, k) in Play(c.way, c.danger, c.mood, 9f))
                {
                    g.See(k.Place, k.Turn, false); bool lift = g.Lifted(); i++;
                    if (from < 0 && (slow ? i == (kind == "spin 90" ? 196 : 205) : i > 150 && lift)) from = i;
                    if (from < 0 || (i - from) % every != 0) continue;
                    if (seen.Count == 10) break;
                    corners = new List<Corner>(); Gather(demon.transform, false); Vector3 at = k.Place + V(0f, 0.95f, 0f);
                    seen.Add(Draw(at + (kind == "sideways" ? V(0f, 0.2f, 5f) : kind == "spin 90" ? V(3.4f, 0.3f, 3.4f) : V(5f, 0.1f, 0f)), at, 30f, 220, 260, new Mood { Fixed = true, Sky = V(0.8f, 0.8f, 0.85f), Ground = V(0.4f, 0.4f, 0.4f), Back = V(0.3f, 0.3f, 0.32f), Bare = true, Lamps = Even(at).Lamps }));
                }
                while (seen.Count < 10) seen.Add(new byte[220 * 260 * 3]);
                return seen;
            }));
    }
}
