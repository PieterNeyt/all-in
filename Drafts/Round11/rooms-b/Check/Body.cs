// A body that walks as the CharacterController does (step up, aside, down again) against solid boxes, driven as Player.Move drives it.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Solid
{
    public string Name; public Vector3 Middle, Half; public Quaternion Turn, Back;
    public Solid(RoomPlan.Box b) { (Name, Middle, Half, Turn) = (b.Name, b.Middle, b.Size / 2f, Quaternion.Euler(b.Turn)); Back = Quaternion.Inverse(Turn); }
    // How far a place is, and the way out.
    public float Far(Vector3 p, out Vector3 way)
    {
        Vector3 q = Back * (p - Middle), c = new Vector3(Mathf.Clamp(q.x, -Half.x, Half.x), Mathf.Clamp(q.y, -Half.y, Half.y), Mathf.Clamp(q.z, -Half.z, Half.z)), d = q - c;
        float m = d.magnitude;
        if (m > 1e-6f) { way = Turn * (d / m); return m; }
        float x = Half.x - Mathf.Abs(q.x), y = Half.y - Mathf.Abs(q.y), z = Half.z - Mathf.Abs(q.z), least = Mathf.Min(x, Mathf.Min(y, z));
        way = Turn * (least == x ? new Vector3(Mathf.Sign(q.x), 0, 0) : least == y ? new Vector3(0, Mathf.Sign(q.y), 0) : new Vector3(0, 0, Mathf.Sign(q.z)));
        return -least;
    }
    // A standing capsule: the ends of its middle line and its radius.
    public float Far(Vector3 low, Vector3 high, float round, out Vector3 way)
    {
        float a = 0f, b = 1f;
        for (int i = 0; i < 26; i++) { float s = a + (b - a) * 0.382f, t = a + (b - a) * 0.618f; if (Far(Vector3.Lerp(low, high, s), out _) < Far(Vector3.Lerp(low, high, t), out _)) b = t; else a = s; }
        return Far(Vector3.Lerp(low, high, (a + b) / 2f), out way) - round;
    }
    public float Top => Middle.y + Mathf.Abs((Turn * new Vector3(Half.x, 0, 0)).y) + Mathf.Abs((Turn * new Vector3(0, Half.y, 0)).y) + Mathf.Abs((Turn * new Vector3(0, 0, Half.z)).y);
}

public class Body
{
    public readonly string Name; public readonly float Eye, Tall, Low, Round;
    public Body(string name, float eye, float tall, float low, float round) => (Name, Eye, Tall, Low, Round) = (name, eye, tall, low, round);
    // Sizes of the plan; the last two have no Physique yet, so theirs is a guess between those two.
    public static readonly Body[] All = { new Body("Driver", 1.4f, 1.6f, 0.8f, 0.34f), new Body("Nerd", 1.76f, 1.95f, 1.15f, 0.22f), new Body("Pip", 1.25f, 1.42f, 0.8f, 0.22f), new Body("Bro", 1.66f, 1.83f, 1.05f, 0.34f) };
    const float Skin = 0.03f, StepHigh = 0.3f;

    public Vector3 Feet; public float Height; public string Touched = "", On = "";
    Vector3 speed; float fall; bool isGrounded = true;
    public List<Solid> Solids;

    void Shape(out Vector3 low, out Vector3 high) => (low, high) = (Feet + Vector3.up * (Round + Skin), Feet + Vector3.up * (Mathf.Max(Height - Round - Skin, Round + Skin)));

    // Goes on until it touches something: how far it got.
    float Sweep(Vector3 way, float far, out Solid hit, out Vector3 normal)
    {
        (hit, normal) = (null, Vector3.zero);
        Shape(out Vector3 low, out Vector3 high);
        float t = 0f, reach = far + Height + Round + 0.2f;
        Solid[] close = Solids.Where(s => s.Far(Feet, out _) < reach).ToArray();
        for (int k = 0; k < 60; k++)
        {
            float least = 9f; Solid near = null; Vector3 n = Vector3.zero;
            foreach (Solid s in close)
            {
                float d = s.Far(low + way * t, high + way * t, Round, out Vector3 w) - Skin;
                if (d > 0.0005f || Vector3.Dot(w, way) < -0.03f) if (d < least) (least, near, n) = (d, s, w);
            }
            if (least <= 0.0005f) { (hit, normal) = (near, n); return t; }
            if (t + least >= far) return far;
            t += least;
        }
        return t;
    }

    void Go(Vector3 move, bool isAside)
    {
        for (int i = 0; i < 10 && move.magnitude > 1e-5f; i++)
        {
            Vector3 way = move.normalized; float far = move.magnitude, went = Sweep(way, far, out Solid hit, out Vector3 n);
            Feet += way * went;
            if (hit == null) return;
            if (isAside) Touched = hit.Name;
            if (!isAside) return;
            n.y = 0f; n = n.normalized;
            move = way * (far - went); move -= n * Mathf.Min(0f, Vector3.Dot(move, n)); move.y = 0f;
        }
    }

    public void Move(Vector3 aside, float down)
    {
        Vector3 before = Feet;
        bool steps = aside.magnitude > 1e-5f;
        float was = Feet.y;
        if (down < 0f) { Go(Vector3.up * -down, false); }
        if (steps) Go(Vector3.up * StepHigh, false);
        float up = Feet.y - was;
        Go(aside, true);
        float goes = up + Mathf.Max(0f, down);
        if (down < 0f) goes = up + down;
        if (goes <= 0f) { isGrounded = false; return; }
        float got = Sweep(Vector3.down, goes, out Solid floor, out Vector3 n);
        Feet += Vector3.down * got;
        isGrounded = floor != null; if (floor != null) On = $"{floor.Name} top {floor.Top:0.00} n {n} was {was:0.000} now {Feet.y:0.000}";
        // Too steep and too high to step on: once more without stepping up, as PhysX does.
        if (floor != null && floor.Top - was > StepHigh + 0.01f && n.y < 0.7f && Feet.y > was + 0.01f)
        {
            Feet = before;
            Go(aside, true);
            Feet += Vector3.down * Sweep(Vector3.down, Mathf.Max(0f, down), out floor, out _);
            isGrounded = floor != null;
        }
    }

    public void Walk(Vector3 wish, float delta)
    {
        Touched = "";
        speed = Vector3.MoveTowards(speed, wish, 9f * delta);
        bool grounded = isGrounded && fall >= 0f;
        fall = grounded ? 0f : fall + 9.81f * 1.5f * delta;
        Move(speed * delta, grounded ? StepHigh : fall * delta);
    }

    public bool Fits(Vector3 feet, float tall, out string why)
    {
        const float spare = 0.06f, step = 0.32f;
        float round = Round - spare, lift = Mathf.Min(step, tall - 2f * round - spare);
        Vector3 low = feet + Vector3.up * (lift + round), high = feet + Vector3.up * (tall - spare - round);
        if (high.y < low.y) high = low;
        foreach (Solid s in Solids) if (s.Far(low, high, round, out _) < 0f) { why = s.Name; return false; }
        why = ""; return true;
    }

    // Along the corners; false when it does not get to one within 6 seconds.
    public bool Follow(IEnumerable<Vector3> way, float pace, out string told, float frame = 1f / 60f)
    {
        Height = Tall; float worst = 0f; int inside = 0;
        foreach (Vector3 to in way)
        {
            float t = 0f; string last = "";
            while (true)
            {
                Vector3 off = to - Feet; off.y = 0f;
                if (off.magnitude < 0.12f) break;
                Walk(off.normalized * pace, frame);
                if (Touched != "") last = Touched;
                if (!Fits(Feet, Tall, out _)) inside++;
                if ((t += frame) > 6f) { told = $"stuck at {Feet} on the way to {to}, against {last}; stands on {On}"; return false; }
            }
            worst = Mathf.Max(worst, Mathf.Abs(Feet.y - to.y));
        }
        told = $"ends at {Feet}, at most {worst:0.00} m off in height, {inside} frames inside something for WayOut";
        return true;
    }
}
