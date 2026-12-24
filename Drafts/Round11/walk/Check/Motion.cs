// How the four move: slip, floor, legs through each other, hands in the belly, jolts, and strips of moments. motion | strips <what ...>
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

static partial class Look
{
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    static void Fear(Friend f, float much) => typeof(Gait).GetField("Fright")?.SetValue(f.Gait, much);

    // The place, turn, crouch and view at a moment, as sent 20 times a second and glided between, a tenth late.
    delegate BodyState Course(float t);
    static BodyState Sent(Course c, float t) { float k = MathF.Floor(t * 20f); BodyState s = BodyState.Between(c(k / 20f), c((k + 1f) / 20f), t * 20f - k); return s; }

    static Course Straight(float pace, float crouched = 0f) => t => new BodyState { Place = V(0f, 0f, pace * t), Crouched = crouched };
    static Course Round(float pace, float radius) => t => new BodyState { Place = V(radius - radius * MathF.Cos(pace * t / radius), 0f, radius * MathF.Sin(pace * t / radius)), Turn = pace * t / radius * Mathf.Rad2Deg };
    // Three seconds: stands, comes to speed in 0.2 s, and stops in 0.2 s.
    static float Ramp(float t) { float n = MathF.Floor(t / 3f), at = t - n * 3f, all = 0f; for (float k = 0f; k < at; k += 0.005f) all += 0.005f * Mathf.Clamp01(MathF.Min((k - 1.2f) / 0.2f, (3f - k) / 0.2f)); return n * 1.6f + all; }
    static Course Starts(float pace) => t => new BodyState { Place = V(0f, 0f, pace * Ramp(t)) };
    static Course Turns() => t => { float n = MathF.Floor(t / 1.6f); return new BodyState { Turn = 90f * n + 90f * Mathf.SmoothStep(0f, 1f, (t - n * 1.6f) / 0.45f) }; };
    static Course Sideways(float pace) => t => new BodyState { Place = V(pace * t, 0f, 0f) };
    static Course Back(float pace) => t => new BodyState { Place = V(0f, 0f, -pace * t) };
    static Course Stairs(float pace, float slope) => t => new BodyState { Place = V(0f, pace * t * slope * 0.225f / 0.396f, pace * t) };

    static readonly (string name, Course way, float slope, float fear, Good held)[] Tests =
    {
        ("stands", Straight(0f), 0f, 0f, Good.None), ("walks", Straight(2.3f), 0f, 0f, Good.None), ("runs", Straight(4.3f), 0f, 0f, Good.None), ("crouches", Straight(1.1f, 1f), 0f, 0f, Good.None), ("afraid", Straight(4.3f), 0f, 1f, Good.None), ("waits afraid", Straight(0f), 0f, 1f, Good.None),
        ("curve", Round(3f, 1.6f), 0f, 0f, Good.None), ("start stop", Starts(3f), 0f, 0f, Good.None), ("start stop run", Starts(4.3f), 0f, 0f, Good.None), ("turns", Turns(), 0f, 0f, Good.None), ("sideways", Sideways(2.3f), 0f, 0f, Good.None), ("backwards", Back(2f), 0f, 0f, Good.None), ("up", Stairs(2f, 1f), 1f, 0f, Good.None), ("down", Stairs(2f, -1f), -1f, 0f, Good.None),
        ("heavy", Straight(1.2f), 0f, 0f, Good.Bust), ("strolls", Straight(0.6f), 0f, 0f, Good.None), ("parade", Straight(0.6f), 0f, 0f, Good.Bust), ("chair", Straight(1.6f), 0f, 0f, Good.GoldChair), ("torch", Straight(3f), 0f, 0f, Good.Torch), ("case", Straight(2f), 0f, 0f, Good.Suitcase),
    };

    static void Floor(float slope) => Physics.Floor = p => (p.z * slope * 0.225f / 0.396f, slope == 0f ? Vector3.up : V(0f, 0.396f, -slope * 0.225f).normalized);

    static void Motion(params string[] only)
    {
        Console.WriteLine($"{"",-14}{"",-5} slip cm avg/worst  floor cm  legs cross %  arm in body %  jolt hips/hand/head cm");
        foreach (var test in Tests.Where(t => only.Length == 0 || only.Contains(t.name)))
            for (int body = 0; body < 4; body++)
            {
                var f = new Friend(body);
                f.Take(test.held);
                Floor(test.slope);
                float High(Vector3 p) => test.slope == 0f ? 0f : test.slope > 0f ? (MathF.Floor(p.z / 0.396f) + 1f) * 0.225f : -MathF.Floor(p.z / 0.396f) * 0.225f;
                var feet = (Array)typeof(Gait).GetField("feet", Hidden).GetValue(f.Gait);
                FieldInfo through = feet.GetValue(0).GetType().GetField("Through");
                var from = new Vector3?[2]; var slips = new List<float>(); float slip0 = 0f, slip1 = 0f, deep = 0f; float furthest = 0f; int back = 0, sunk = 0, cross = 0, inside = 0, looks = 0;
                var was = new Vector3[3]; var before = new Vector3[3]; var jolt = new float[3];
                Transform[] watched = { f.Walker.Body, f.Walker.Arms[0].End, f.Walker.Head };
                float[] slip = { 0f, 0f };
                for (int i = 0; i < 720; i++)
                {
                    BodyState now = Sent(test.way, i * Tick);
                    Fear(f, test.fear);
                    f.Step(now);
                    if (i < 90) { for (int k = 0; k < 3; k++) (before[k], was[k]) = (was[k], watched[k].position); continue; }
                    for (int k = 0; k < 2; k++)
                    {
                        Transform shoe = f.Walker.Legs[k].End;
                        // The toes, or the heel when that carries.
                        Vector3 toe = shoe.position + shoe.rotation * V(0f, -0.085f, 0.1f), heel = shoe.position + shoe.rotation * V(0f, -0.085f, -0.05f);
                        bool isUp = (float)through.GetValue(feet.GetValue(k)) < 1f;
                        if (!isUp) { if (from[k] is Vector3 a) { Vector3 d = toe - a; d.y = 0f; slip[k] = MathF.Max(slip[k], d.magnitude); } else from[k] = toe; }
                        else if (from[k] != null) { slips.Add(slip[k]); (slip[k], from[k]) = (0f, null); }
                    }
                    if (Environment.GetEnvironmentVariable("JOLT") != null) for (int k = 0; k < 2; k++) { float j = (watched[k].position - was[k] * 2f + before[k]).magnitude; if (j > 0.045f) Console.WriteLine($"  {i} {k} {j * 100f:0.0} at {watched[k].position - now.Place} was {was[k] - now.Place} clock {typeof(Gait).GetField("clock", Hidden).GetValue(f.Gait)} wave {typeof(Gait).GetField("wave", Hidden)?.GetValue(f.Gait)} body {f.Walker.Body.localPosition}"); }
                    for (int k = 0; k < 3; k++) { Vector3 at = watched[k].position; jolt[k] = MathF.Max(jolt[k], (at - was[k] * 2f + before[k]).magnitude); (before[k], was[k]) = (was[k], at); }
                    Vector3 looksTo = Quaternion.Inverse(f.Gait.transform.rotation) * f.Walker.Head.rotation * Vector3.forward;
                    float aside = MathF.Abs(MathF.Atan2(looksTo.x, looksTo.z)) * Mathf.Rad2Deg;
                    (furthest, back) = (MathF.Max(furthest, aside), back + (aside > 60f ? 1 : 0));
                    if (i % 6 != 0) continue;
                    looks++;
                    float one = 0f;
                    foreach (Walker.Limb leg in f.Walker.Legs) foreach (Vector3 p in leg.End.GetComponent<MeshFilter>().sharedMesh.points.Where((_, n) => n % 9 == 0)) { Vector3 at = leg.End.TransformPoint(p); one = MathF.Max(one, High(at) - at.y); }
                    deep = MathF.Max(deep, one);
                    if (one > 0.04f) sunk++;
                    if (i % 12 != 0) continue;
                    Solid left = SolidOf(new[] { f.Walker.Legs[0].Lower, f.Walker.Legs[0].End }, 0.05f), right = SolidOf(new[] { f.Walker.Legs[1].Lower, f.Walker.Legs[1].End }, 0.05f), belly = SolidOf(new[] { f.Walker.Body }, 0.06f);
                    if (right.Points.Any(left.IsIn)) cross++;
                    if (f.Walker.Arms.Any(arm => SolidOf(new[] { arm.Lower, arm.End }, 0.035f).Points.Count(belly.IsIn) > 1)) inside++;
                }
                int half = Math.Max(1, looks / 2);
                Console.WriteLine($"{test.name,-14}{new[] { "Big", "Nerd", "Tiny", "Bro" }[body],-5} {(slips.Count == 0 ? 0f : slips.Average() * 100f),5:0.0} {(slips.Count == 0 ? 0f : slips.Max() * 100f),5:0.0}  {deep * 100f,8:0.0} {100 * sunk / looks,3}%  {100 * cross / half,8}  {100 * inside / half,10}        {jolt[0] * 100f:0.0} / {jolt[1] * 100f:0.0} / {jolt[2] * 100f:0.0}{(test.fear > 0f ? $"  looks {furthest:0} degrees aside, past 60 in {back * 100 / 630}% of the time" : "")}");
            }
        Floor(0f);
    }

    // The same number before and after: the view from inside is as it was.
    static void Own()
    {
        for (int body = 0; body < 4; body++)
        {
            double all = 0;
            foreach (var test in Tests)
            {
                var f = new Friend(body) { IsMine = true };
                f.Take(test.held);
                Floor(test.slope);
                for (int i = 0; i < 400; i++)
                {
                    Fear(f, test.fear);
                    f.Step(Sent(test.way, i * Tick));
                    foreach (Transform t in f.Walker.GetComponentsInChildren<Transform>()) all += t.position.x * 1.1 + t.position.y * 1.7 + t.position.z * 0.3 + t.rotation.x + t.rotation.y * 2 + t.rotation.z * 3;
                }
            }
            Floor(0f);
            Console.WriteLine($"own view {body}: {all:R}");
        }
    }

    // Eight moments of one and a half cycle for each of the four.
    static void Strips(string to, string[] what)
    {
        foreach (var test in Tests.Where(t => what.Length == 0 || what.Contains(t.name.Replace(' ', '-'))))
            Sheet($"{to}/{test.name}.png", 10, 190, 300, Enumerable.Range(0, 4).SelectMany(body =>
            {
                var f = new Friend(body);
                f.Take(test.held);
                Floor(test.slope);
                var seen = new List<byte[]>();
                bool isSlow = test.name.Contains("stands") || test.name.Contains("waits") || test.name == "turns" || test.name == "start stop";
                for (int i = 0; seen.Count < 10; i++)
                {
                    BodyState now = Sent(test.way, i * Tick);
                    Fear(f, test.fear);
                    f.Step(now);
                    int every = isSlow ? 24 : test.fear > 0f ? 9 : 5;
                    if (i < 178 || (i - 178) % every != 0) continue;
                    Vector3 at = now.Place;
                    var all = f.All.ToList();
                    if (test.slope != 0f) all.Add(Steps(at.z, test.slope));
                    seen.Add(Shot(at + V(2.6f, 1.25f, 1.1f), at + V(0f, 0.85f, 0f), 42f, 190, 300, Even(at), all.ToArray()));
                }
                return seen;
            }));
        Floor(0f);
    }
}
