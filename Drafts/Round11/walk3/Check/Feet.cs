// When the feet land, when it sounds, and what the eye does then. Old is the ruler that was in Player.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

static partial class Look
{
    static readonly Course Diagonal = t => new BodyState { Place = V(1.6f * t, 0f, 1.6f * t) };
    static readonly Course LooksAround = t => new BodyState { Place = V(0f, 0f, 2.3f * t), Turn = 40f * MathF.Sin(t * 5f) };

    static void Feet()
    {
        (string name, Course way, bool isLow, bool isFast)[] ways = { ("walks", Straight(2.3f), false, false), ("runs", Straight(4.3f), false, true), ("crouches", Straight(1.1f, 1f), true, false), ("start stop", Starts(2.3f), false, false), ("curve", Round(2.3f, 1.6f), false, false), ("looks around", LooksAround, false, false), ("backwards", Back(2.3f), false, false), ("sideways", Sideways(2.3f), false, false), ("diagonal", Diagonal, false, false), ("up", Stairs(2f, 1f), false, false), ("down", Stairs(2f, -1f), false, false), ("turns", Turns(), false, false), ("stands", Straight(0f), false, false) };
        Console.WriteLine("way           who  own  lands missed extra  gap new ms avg/worst  old avg/worst  eye low at landing new/old (1 = lowest)  worst jolt mm new/old");
        foreach (float tick in new[] { 1f / 60f, 1f / 144f })
        foreach (bool isMine in new[] { true, false })
        foreach (var way in ways)
            for (int b = 0; b < 4; b++)
            {
                if (tick < 0.01f && (b > 1 || !isMine)) continue;
                var f = new Friend(b) { IsMine = isMine };
                var ears = f.Own.gameObject.AddComponent<Footfalls>(); ears.Begin(f.Own);
                Physics.Floor = way.name == "up" ? p => (p.z * 0.225f / 0.396f, V(0f, 0.396f, -0.225f).normalized) : way.name == "down" ? p => (-p.z * 0.225f / 0.396f, V(0f, 0.396f, 0.225f).normalized) : _ => (0f, Vector3.up);
                var feet = (Array)typeof(Gait).GetField("feet", Hidden).GetValue(f.Gait);
                Type kind = feet.GetValue(0).GetType(); FieldInfo through = kind.GetField("Through"), spot = kind.GetField("Spot"), from = kind.GetField("From");
                var stride = new Stride(); float now = 0f, old = 0.5f, bob = 0f;
                var lands = new List<(float t, int foot)>(); var heard = new List<(float t, int foot)>(); var ruler = new List<float>(); var lowNew = new List<float>(); var lowOld = new List<float>();
                Player.OnLanded = (p, k) => { heard.Add((now, k)); stride.Landed(k); };
                bool[] up = new bool[2]; Vector2 a = default, a1 = default, o = default, o1 = default; float jn = 0f, jo = 0f; Vector3 last = way.way(0f).Place;
                int all = (int)(12f / tick);
                for (int i = 0; i < all; i++)
                {
                    now = i * tick;
                    BodyState s = isMine ? way.way(now) : Sent(way.way, now);
                    Vector3 step = s.Place - last; step.y = 0f; last = s.Place; float moved = step.magnitude;
                    bool walks = moved > 0.2f * tick;
                    bob = Mathf.Lerp(bob, !walks ? 0f : way.isLow ? 0.012f : way.isFast ? 0.04f : 0.02f, 1f - MathF.Exp(-8f * tick));
                    if (bob < 0.0005f) { stride.Stand(); old = 0.5f; }
                    stride.Walk(moved, way.isLow ? 0.6f : way.isFast ? 1.2f : 0.8f, tick);
                    float next = old + moved / (way.isLow ? 0.6f : way.isFast ? 1.2f : 0.8f);
                    if (MathF.Floor(next) > MathF.Floor(old)) ruler.Add(now);
                    old = next % 2f;
                    f.Who.Show(s, tick);
                    if (isMine) f.Own.View.transform.position = f.Who.Eye.position; f.Own.Follow(tick); if (f.Gait.IsOwn != isMine) throw new Exception("own"); f.Gait.Show(tick); ears.Listen(tick); Time.time += tick;
                    Vector2 n = stride.Sway * bob, w = new Vector2(MathF.Sin(old * MathF.PI) * 0.6f, -MathF.Cos(old * MathF.PI * 2f)) * bob;
                    if (i > 2) { jn = MathF.Max(jn, (n - a * 2f + a1).magnitude); jo = MathF.Max(jo, (w - o * 2f + o1).magnitude); }
                    (a1, a, o1, o) = (a, n, o, w);
                    for (int k = 0; k < 2; k++)
                    {
                        object foot = feet.GetValue(k); bool isUp = (float)through.GetValue(foot) < 1f;
                        if (up[k] && !isUp && ((Vector3)spot.GetValue(foot) - (Vector3)from.GetValue(foot)).magnitude > 0.2f) { lands.Add((now, k)); if (now > 2f && bob > 0.005f) { lowNew.Add(-stride.Sway.normalized.y); lowOld.Add(MathF.Cos(old * MathF.PI * 2f)); } }
                        up[k] = isUp;
                    }
                }
                if (tick > 0.01f && way.name is "walks" or "up" or "curve") Console.WriteLine("  " + string.Join(" ", lands.Take(24).Select((l, n) => $"{"LR"[l.foot]}{(n > 0 ? (l.t - lands[n - 1].t) * 1000f : 0f):0}")));
                float Gap((float t, int foot) l) => heard.Where(h => h.foot == l.foot).Select(h => MathF.Abs(h.t - l.t)).DefaultIfEmpty(9f).Min();
                float[] gaps = lands.Select(Gap).ToArray(), good = gaps.Where(g => g < 0.12f).ToArray(), olds = ruler.Select(r => lands.Select(l => MathF.Abs(l.t - r)).DefaultIfEmpty(9f).Min()).ToArray();
                int extra = heard.Count(h => !lands.Any(l => l.foot == h.foot && MathF.Abs(l.t - h.t) < 0.12f));
                string Of(float[] x) => x.Length == 0 ? "  -/-  " : $"{x.Average() * 1000f,3:0}/{x.Max() * 1000f,3:0}";
                string Low(List<float> x) => x.Count == 0 ? "-" : $"{x.Average(),5:0.00}";
                Console.WriteLine($"{way.name,-13} {b}    {(isMine ? "own " : "far ")} {lands.Count,4} {gaps.Length - good.Length,5} {extra,5}      {Of(good)}          {Of(olds)} ({ruler.Count})   {Low(lowNew)} / {Low(lowOld)}     {jn * 1000f:0.0} / {jo * 1000f:0.0}{(tick < 0.01f ? "  144" : "")}");
            }
        Physics.Floor = _ => (0f, Vector3.up);
        // Eye after a jump, and the knees at 30, 60 and 144 frames.
        foreach (int fps in new[] { 30, 60, 144 })
        {
            float dip = 0f, v = 0.149f * 2f * 2.718f / 0.19f, most = 0f, fastest = 0f, at = 0f;
            for (int i = 0; i < fps; i++) { float was = dip; dip = Mathf.SmoothDamp(dip, 0f, ref v, 0.19f, 100f, 1f / fps); fastest = MathF.Max(fastest, dip - was); if (dip > most) (most, at) = (dip, (i + 1f) / fps); }
            Console.WriteLine($"knees {fps} fps: {most * 100f:0.0} cm deep after {at * 1000f:0} ms, at most {fastest * 100f:0.0} cm in a frame, {dip * 1000f:0.0} mm left after 1 s (was 14.9 cm in one frame)");
        }
        // The hand while the view turns.
        foreach (float fast in new[] { 30f, 90f, 300f })
        {
            var f = new Friend(1) { IsMine = true }; var lag = new HandLag(); float most = 0f; int still = -1;
            for (int i = 0; i < 90; i++) { float t = MathF.Min(i, 30) * fast / 60f; f.Who.Show(new BodyState { Turn = t }, Tick); float off = MathF.Abs(Mathf.DeltaAngle(lag.Follow(f.Who, Tick).eulerAngles.y, t)); most = MathF.Max(most, off); if (i > 30 && still < 0 && off < 0.2f) still = i - 30; }
            Settings.CalmCamera.IsOn = true; f.Who.Show(new BodyState { Turn = 200f, Up = 30f }, Tick); Quaternion calm = lag.Follow(f.Who, Tick); Settings.CalmCamera.IsOn = false;
            Console.WriteLine($"hand at {fast} degrees/s: {most:0.0} degrees late, there {still * 1000 / 60} ms after the view stops; calm camera: {Quaternion.Angle(calm, Quaternion.Euler(-30f, 200f, 0f)):0.00}");
        }
    }
}
