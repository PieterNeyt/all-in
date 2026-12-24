using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static partial class Look
{
    static BodyState St((Vector3 p, float turn) x, float low) => new BodyState { Place = x.p, Turn = x.turn, Crouched = low };
    static BodyState Now(Func<float, (Vector3, float)> w, float low, float t) { float k = MathF.Floor(t * 20f); return BodyState.Between(St(w(k / 20f), low), St(w((k + 1f) / 20f), low), t * 20f - k); }

    public static void Judge(string[] a)
    {
        people = People.Friends.Select(People.Build).ToArray();
        things = LootModels.All().Concat(ShopTools.All()).ToDictionary(o => o.name);
        Player.IsFixed = Way.IsFixed;
        var cases = new (string name, Func<float, (Vector3, float)> way, float low, Good held)[] {
            ("stroll 1.2", Line(1.2f), 0, Good.None), ("walk 2.3", Line(2.3f), 0, Good.None), ("run 4.3", Line(4.3f), 0, Good.None), ("crouch 1.1", Line(1.1f), 1, Good.None), ("start-stop 2.3", Dashes(2.3f), 0, Good.None), ("start-stop 4.3", Dashes(4.3f), 0, Good.None), ("spin 90", Spin(90, 0.45f), 0, Good.None), ("spin 180", Spin(180, 0.6f), 0, Good.None), ("curve 2.3 r1.5", Ring(2.3f, 1.5f), 0, Good.None), ("curve 4.3 r2", Ring(4.3f, 2f), 0, Good.None), ("sideways 2.3", SideWay(2.3f), 0, Good.None), ("backwards 2.3", BackWay(2.3f), 0, Good.None),
            ("big walk 1.2", Line(1.2f), 0, Good.Bust), ("big walk 2.3", Line(2.3f), 0, Good.Bust), ("big crouch 1", Line(1f), 1, Good.Bust), ("big start-stop", Dashes(1.2f), 0, Good.Bust), ("big spin 90", Spin(90, 0.45f), 0, Good.Bust), ("big curve 1.2", Ring(1.2f, 1.2f), 0, Good.Bust), ("big sideways", SideWay(1.2f), 0, Good.Bust), ("big backwards", BackWay(1.2f), 0, Good.Bust) };
        string[] who = { "Big", "Nerd", "Tiny", "Bro" };
        if (a[1] == "measure" || a[1] == "own")
        {
            Console.WriteLine(Gauge.Head);
            foreach (var c in cases) for (int b = 0; b < 4; b++)
            {
                var f = new Friend(b) { IsMine = a[1] == "own" }; f.Take(c.held); f.Gait.IsOwn = f.IsMine;
                var g = new Gauge(f.Walker, f.Walker.Legs.Select(l => l.End.GetComponent<MeshFilter>()).ToArray());
                for (int i = 0; i < 780; i++) { BodyState now = Now(c.way, c.low, i * DT); f.Step(now); g.See(now.Place, now.Turn, i >= 120); }
                Console.WriteLine($"{c.name,-16}{who[b],-5} {g.Row()}");
            }
            return;
        }
        foreach (var c in cases.Where(q => a.Length < 3 || a.Skip(2).Contains(q.name.Replace(' ', '-'))))
            Sheet($"{a[0]}/{c.name}.png", 10, 200, 260, new[] { 0, 1, 2, 3 }.SelectMany(b =>
            {
                var f = new Friend(b); f.Take(c.held); var g = new Gauge(f.Walker, f.Walker.Legs.Select(l => l.End.GetComponent<MeshFilter>()).ToArray());
                var seen = new List<byte[]>(); int from = -1; bool slow = c.name.Contains("spin") || c.name.Contains("stop"); int every = c.name.Contains("spin") ? 4 : c.name.Contains("stop") ? 5 : c.name.Contains("4.3") ? 4 : c.name.Contains("2.3") ? 5 : 7;
                for (int i = 0; seen.Count < 10; i++)
                {
                    BodyState now = Now(c.way, c.low, i * DT); f.Step(now); g.See(now.Place, now.Turn, false); bool lift = g.Lifted();
                    if (from < 0 && (slow ? i == (c.name.Contains("spin") ? 192 : 200) : i > 150 && lift)) from = i;
                    if (from < 0 || (i - from) % every != 0) continue;
                    Vector3 at = now.Place; float view = c.name.Contains("curve") ? now.Turn : 0f;
                    Vector3 eye = c.name.Contains("sideways") ? V(0, 1f, 4f) : c.name.Contains("spin") ? V(2.6f, 1.2f, 2.6f) : V(4f, 0.9f, 0f);
                    seen.Add(Shot(at + Quaternion.Euler(0f, view, 0f) * eye, at + V(0f, 0.85f, 0f), 30f, 200, 260, Even(at), f.All));
                }
                return seen;
            }));
    }
}
public static class Bags { public static bool Hits(UnityEngine.Vector3 a, UnityEngine.Vector3 b, float f, out UnityEngine.RaycastHit n) { n = default; return false; } }
