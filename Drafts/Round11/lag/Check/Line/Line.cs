using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public struct Moved { public float At; public int Scene, Room; public BodyState Body; }
public static class Tune { public static void Slider(string n, Func<float> g, Action<float> s, float a, float b) { } }
public enum Speaker { Driver, Nerd, Tourist, Bro, Host, Guest, Gerald }
public class House
{
    public static House Now = new House();
    public Vector3 World(RoomSpot s) => s.At;
    public bool IsPlaced(int room) => true;
    public RoomSpot SpotOf(Vector3 place, float turn = 0f) => new RoomSpot(0, place, turn);
}

// One way of the line in milliseconds. Now and then a wireless line stands still for a moment and then gives everything at once.
class Link
{
    readonly System.Random chance; readonly float delay, jitter, loss; readonly bool stands; float stillUntil, next;
    public Link(int seed, float delay, float jitter, float loss, bool stands) => (chance, this.delay, this.jitter, this.loss, this.stands, next) = (new System.Random(seed), delay, jitter, loss, stands, 4000f);
    public float? Arrives(float now)
    {
        if (stands && now > next) (stillUntil, next) = (now + 80f + 120f * (float)chance.NextDouble(), now + 3000f + 6000f * (float)chance.NextDouble());
        if (chance.NextDouble() < loss) return null;
        return Mathf.Max(now + delay + jitter * (float)chance.NextDouble(), stillUntil + delay);
    }
}

// The reliable pipeline of Unity Transport 6.7 as ReliableUtility has it: 64 packets in the window, sent again after srtt + 4 var, between 64 and 500 ms, given in order.
class Reliable<T>
{
    class Packet { public long Number; public T What; public bool IsLast; public float Sent, First; public bool IsAcked; }
    readonly Link there, back; readonly Queue<(T what, bool isLast)> waiting = new(); readonly List<Packet> window = new();
    readonly List<(float at, Packet packet)> flying = new(); readonly List<(float at, Packet packet)> acks = new(); readonly SortedDictionary<long, Packet> early = new();
    long number, wanted; float rtt = 50f, vary = 5f; public int Again;
    public Reliable(Link there, Link back) => (this.there, this.back) = (there, back);
    public void Send(T what, int packets) { for (int i = 0; i < packets; i++) waiting.Enqueue((what, i == packets - 1)); }
    public float Timeout => Mathf.Clamp(rtt + 4f * vary, 64f, 500f);
    public void Step(float now, Action<T> hear)
    {
        foreach (var (at, p) in acks.Where(a => a.at <= now).ToArray())
        {
            acks.Remove((at, p));
            if (p.IsAcked) continue;
            p.IsAcked = true;
            float last = now - p.Sent, off = last - rtt;
            rtt += off / 8f; vary += (Mathf.Abs(off) - vary) / 4f;
        }
        window.RemoveAll(p => p.IsAcked);
        foreach (Packet p in window) if (now > p.Sent + Timeout) { Fly(p, now); Again++; }
        while (waiting.Count > 0 && (window.Count == 0 || number - window[0].Number < 64)) { var (what, isLast) = waiting.Dequeue(); var p = new Packet { Number = number++, What = what, IsLast = isLast, First = now }; window.Add(p); Fly(p, now); }
        foreach (var (at, p) in flying.Where(f => f.at <= now).OrderBy(f => f.at).ToArray())
        {
            flying.Remove((at, p));
            if (back.Arrives(now) is float home) acks.Add((home, p));
            if (p.Number >= wanted) early[p.Number] = p;
        }
        while (early.Remove(wanted, out Packet next)) { wanted++; if (next.IsLast) hear(next.What); }
    }
    void Fly(Packet p, float now) { p.Sent = now; if (there.Arrives(now) is float at) flying.Add((at, p)); }
}

static class Program
{
    const float Frame = 1000f / 60f;

    // Corners like those of somebody who walks through rooms.
    static Vector3 Path(float metres)
    {
        Vector3 at = Vector3.zero; bool isAside = false;
        for (int i = 0; ; i++) { float leg = 2.5f + i * 7 % 5; Vector3 way = isAside ? Vector3.right * (i % 4 < 2 ? 1f : -1f) : Vector3.forward; if (metres <= leg) return at + way * metres; at += way * leg; metres -= leg; isAside = !isAside; }
    }

    class Seen
    {
        Vector3 before; bool has; public int Frames, Stands, Fast, Jumps; public float Longest, most, Behind; float still; public List<float> Offs = new();
        public void Look(Vector3 at, Vector3 real, float speed)
        {
            if (has)
            {
                float step = (at - before).magnitude, share = step / (speed * Frame / 1000f);
                Frames++;
                if (share < 0.25f) { Stands++; still += Frame; Longest = Mathf.Max(Longest, still); } else still = 0f;
                if (share > 1.8f) Fast++;
                if (step > 0.35f) Jumps++;
                most = Mathf.Max(most, share);
                Offs.Add((at - real).magnitude);
            }
            (before, has) = (at, true);
        }
        public void Rest() => has = false;
        public string Say(float seconds) { Offs.Sort(); return $"stands still {100f * Stands / Frames,5:0.0}% (longest {Longest,4:0} ms)  too fast {100f * Fast / Frames,5:0.0}% (most {most,4:0.0}x)  jumps {Jumps / seconds * 60f,5:0.0}/min  behind {Offs[Offs.Count / 2]:0.00} m, worst {Offs[^1]:0.00}"; }
    }

    static void Main()
    {
        foreach (var (name, delay, jitter, loss, stands) in new[] { ("same house 5 ms", 4f, 2f, 0f, false), ("30 ms, 10, 1%", 30f, 10f, 0.01f, false), ("80 ms, 25, 2%", 80f, 25f, 0.02f, false), ("150 ms, 40, 3%", 150f, 40f, 0.03f, false), ("40 ms, 15, 1%, Wi-Fi that stands still", 40f, 15f, 0.01f, true) })
        {
            Console.WriteLine($"\n== {name}");
            foreach (int packets in new[] { 19, 10 }) Walk($"demon now, 6.6 m/s, bags of {packets} packets every 3 s", 6.6f, delay, jitter, loss, stands, false, packets, 0);
            Walk("demon now, 6.6 m/s, no bags", 6.6f, delay, jitter, loss, stands, false, 0, 0);
            Walk("demon now, 4.3 m/s, bags 19", 4.3f, delay, jitter, loss, stands, false, 19, 0);
            Walk("demon with the body of the host, 6.6", 6.6f, delay, jitter, loss, stands, true, 0, 0);
            Walk("demon, newest from the body of the host, gliding", 6.6f, delay, jitter, loss, stands, true, 0, 2);
            Walk("friend, 4.3 m/s (FarBody as it is)", 4.3f, delay, jitter, loss, stands, true, 0, 0);
            Walk("friend of a friend, two ways", 4.3f, delay, jitter, loss, stands, true, 0, 1);
            Hold(delay, jitter, loss, stands);
        }
    }

    static void Walk(string name, float speed, float delay, float jitter, float loss, bool stands, bool isBuffered, int packets, int over)
    {
        const float Seconds = 600f;
        Link there = new(1, delay, jitter, loss, stands), back = new(2, delay, jitter, loss, stands), on = new(3, delay, jitter, loss, stands);
        var pipe = new Reliable<Vector3>(there, back);
        var body = new FarBody();
        var flying = new List<(float at, Moved what)>();
        Vector3 drawn = default, to = default, glide = default; bool isDrawn = false, hasHeard = false;
        var seen = new Seen();
        float untilSend = 0f, untilBags = 3000f;
        // The tick of 20 a second falls on the first frame after it.
        for (float now = 0f; now < Seconds * 1000f; now += Frame)
        {
            float real = speed * now / 1000f;
            Vector3 at = Path(real % 400f);
            // Back at the beginning of the way he is somewhere else at once.
            bool IsWalking = real % 400f > 15f;
            if (!IsWalking) seen.Rest();
            if ((untilSend -= Frame) <= 0f)
            {
                untilSend = 50f;
                if (isBuffered)
                {
                    float? comes = there.Arrives(now);
                    if (comes != null && over == 1) comes = on.Arrives(comes.Value + Frame);
                    if (comes != null) flying.Add((comes.Value, new Moved { At = now / 1000f, Body = new BodyState { Place = at } }));
                }
                else pipe.Send(at, 1);
            }
            if (!isBuffered && packets > 0 && (untilBags -= Frame) <= 0f) { untilBags = 3000f; pipe.Send(default, packets); }
            if (isBuffered)
            {
                foreach (var f in flying.Where(f => f.at <= now).OrderBy(f => f.at).ToArray())
                {
                    flying.Remove(f);
                    body.Hear(1, f.what, now / 1000f);
                    if (over == 2) (to, hasHeard) = (body.Last.Body.Place, true);
                }
                if (over == 2) Draw();
                else if (body.Look(now / 1000f, out BodyState state) && IsWalking) seen.Look(state.Place, at, speed);
                continue;
            }
            pipe.Step(now, v => { if (v != default) (to, hasHeard) = (v, true); });
            Draw();
            void Draw()
            {
                if (!hasHeard) return;
                if (!isDrawn || (drawn - to).magnitude > 2.5f) (drawn, glide) = (to, Vector3.zero);
            isDrawn = true;
            drawn = Vector3.SmoothDamp(drawn, to, ref glide, 0.1f, float.PositiveInfinity, Frame / 1000f);
                if (IsWalking) seen.Look(drawn, at, speed);
            }
        }
        Console.WriteLine($"{name,-52} {seen.Say(Seconds)}");
    }

    // The key of the welder stays down for 4 s: an ask every 0.4 s, and 0.9 s without one starts all over.
    static void Hold(float delay, float jitter, float loss, bool stands)
    {
      foreach (float letsGo in new[] { 900f, 1400f })
      {
        Link there = new(5, delay, jitter, loss, stands), back = new(6, delay, jitter, loss, stands);
        var pipe = new Reliable<int>(there, back);
        int tries = 4000, broken = 0; float now = 0f;
        for (int i = 0; i < tries; i++)
        {
            float last = -1f, until = 0f, begin = now, longest = 0f;
            while (now - begin < 5000f)
            {
                if ((until -= Frame) <= 0f && now - begin < 4400f) { until = 400f; pipe.Send(1, 1); }
                pipe.Step(now, _ => { if (last >= 0f) longest = Mathf.Max(longest, now - last); last = now; });
                now += Frame;
            }
            if (longest > letsGo) broken++;
        }
        Console.WriteLine($"welder let go after {letsGo} ms although the key was down: {100f * broken / tries:0.00}% of the times");
      }
    }
}
