using System.Linq;
using UnityEngine;

// The van is emptied one case at a time and in a hurry. Everybody watches the case that moves.
public static class Unpacking
{
    public const float Pace = 1.45f, Gate = 0.45f;
    const float Slide = 0.35f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    static float Ease(float from, float to, float at) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));
    static float Bump(float start, float length, float t) => t < start || t > start + length ? 0f : Mathf.Sin((t - start) / length * Mathf.PI);

    static readonly Vector3 Giver = V(-1.2f, 50f, -29.2f), Strong = V(-1f, 50f, -30.2f), Tiny = V(0.3f, 50f, -31.45f), Thin = V(-0.35f, 50f, -32.6f), Edge = V(-0.72f, 50.53f, -28.87f);
    // Side by side on the floor of the van, the second one behind the first.
    static readonly Vector3[] Boot = { V(-0.4f, 50.575f, -27.95f), V(-0.4f, 50.575f, -27.73f), V(0.2f, 50.575f, -27.95f) };
    const float ToVan = 55f, ToStrong = 168f, Facing = 112f;

    // When a case starts to move, for one, two or three of them.
    static readonly float[][] Starts = { new[] { 1.5f }, new[] { 1.2f, 2.5f }, new[] { 1.05f, 2f, 2.9f } };

    // What everybody looks at.
    static Vector3 watched;
    static float[] starts;
    // This many of the cases are for somebody else.
    static int given;

    // Who is there, the strongest first. The first one empties the van for the second and for themselves; the rest never let go of theirs.
    static readonly Speaker[] Strongest = { Speaker.Driver, Speaker.Bro, Speaker.Nerd, Speaker.Tourist };
    public static Walker[] Order(Walker[] here) => here.OrderBy(w => System.Array.IndexOf(Strongest, w.Who)).ToArray();

    public static float[] StartsOf(Walker[] crew) => Starts[crew.Take(2).Sum(w => w.Cases.Length) - 1];

    public static void Show(Walker[] crew, Transform gate, float since)
    {
        float t = since * Pace, effort = 0f, bows = 0f, turns = 0f, leans = 0f;
        Walker giver = crew[0], taker = crew.Length > 1 ? crew[1] : null;
        (starts, given) = (StartsOf(crew), taker == null ? 0 : taker.Cases.Length);
        foreach (float start in starts) effort = Mathf.Max(effort, Bump(start, 0.7f, t));
        for (int i = 0; i < given; i++)
        {
            bows = Mathf.Max(bows, Bump(starts[i] + 0.25f, 0.8f, t));
            turns += Bump(starts[i] + 0.8f, 0.5f, t) * (i == 0 ? -12f : 10f);
            if (i == 0) leans = Bump(starts[i] + 1f, 0.5f, t) * -5f;
        }
        Plant(giver, Giver, Facing, Quaternion.Euler(4f + effort * 13f, Mathf.DeltaAngle(Facing, Turned(t)), 0f));
        watched = gate.position + V(-0.4f, 0.4f, -0.4f);
        // The boot: one hand on the edge until it falls.
        if (t < starts[0] - 0.15f) giver.Hand(0, Vector3.Lerp(giver.Hanging(0), gate.TransformPoint(-0.8f, 0.72f, -0.1f), Ease(0f, 0.3f, t) * (1f - Ease(Gate + 0.25f, Gate + 0.5f, t))));
        if (taker != null)
        {
            Plant(taker, Strong, Face(Strong, Giver), Quaternion.Euler(16f * bows, turns, leans));
            for (int held = 0; held < given; held++) Give(giver, taker, held, held, t);
        }
        for (int held = 0; held < giver.Cases.Length; held++) Keep(giver, held, given + held, t);
        for (int i = 2; i < crew.Length; i++)
        {
            Vector3 place = crew[i].Who == Speaker.Nerd ? Thin : Tiny;
            Plant(crew[i], place, Face(place, Giver), Quaternion.Euler(0f, 0f, i == 3 ? 3f : 0f));
            crew[i].Carry(1, 0, Mathf.Sin(t * 1.2f + i) * 1.5f);
        }
        foreach (Walker who in crew) Watch(who, watched);
    }

    static void Give(Walker giver, Walker taker, int held, int place, float t)
    {
        float start = starts[place];
        Transform item = taker.Cases[held];
        (Vector3 middle, Quaternion turn, float grip) = Take(giver, item, place, start, t, 0.95f);
        Pass(taker, 1 - held, held, middle, turn, Ease(start + 0.3f, start + 0.62f, t), Ease(start + 0.62f, start + 0.95f, t), Mathf.Sin((t - start - 0.95f) * 9f) * 9f * Mathf.Exp((start + 0.95f - t) * 4f));
        if (t < start - 0.15f || t > start + 0.95f) return;
        Grab(giver, item.localScale.y, middle, turn, grip * (1f - Ease(start + 0.62f, start + 0.8f, t)));
        watched = Vector3.Lerp(watched, middle, Ease(start - 0.1f, start + 0.2f, t));
    }

    // Their own come last. Whoever has two takes each by the handle, because the other hand is full.
    static void Keep(Walker giver, int held, int place, float t)
    {
        float start = starts[place];
        bool isByHandle = giver.Cases.Length > 1;
        Transform item = giver.Cases[held];
        (Vector3 middle, Quaternion turn, float grip) = Take(giver, item, place, start, t, 0.8f);
        if (t >= start - 0.15f && !isByHandle) Grab(giver, item.localScale.y, middle, turn, grip * (1f - Ease(start + 0.62f, start + 0.8f, t)));
        Pass(giver, 1 - held, held, middle, turn, isByHandle ? grip : Ease(start + 0.35f, start + 0.62f, t), Ease(start + 0.62f, start + 0.95f, t), Mathf.Sin((t - start - 0.95f) * 9f) * 9f * Mathf.Exp((start + 0.95f - t) * 4f));
        if (t >= start - 0.15f) watched = Vector3.Lerp(watched, middle, Ease(start - 0.1f, start + 0.2f, t));
    }

    // From wherever the case is into one hand, by the handle, and down along the leg. The hand goes to the handle first.
    static void Pass(Walker taker, int hand, int held, Vector3 middle, Quaternion turn, float reach, float given, float swing)
    {
        Transform item = taker.Cases[held];
        if (given >= 1f)
        {
            taker.Carry(hand, held, swing);
            return;
        }
        Vector3 rest = taker.Arms[hand].End.position;
        if (given > 0f)
        {
            taker.Carry(hand, held, 0f);
            (Vector3 place, Quaternion hanging) = (item.position, item.rotation);
            Place(item, middle, turn);
            item.SetPositionAndRotation(Vector3.Lerp(item.position, place, given), Quaternion.Slerp(item.rotation, hanging, given));
        }
        else Place(item, middle, turn);
        Vector3 handle = item.TransformPoint(0f, 0.522f, 0f);
        if (reach >= 1f) taker.Grab(hand, handle);
        else if (reach > 0f) taker.Hand(hand, Vector3.Lerp(rest, taker.HandAt(hand, handle), reach));
    }

    static float Face(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

    // A body on two feet that stay put.
    static void Plant(Walker who, Vector3 place, float heading, Quaternion turn)
    {
        Quaternion way = Quaternion.Euler(0f, heading, 0f);
        who.Stand(place, way, place + way * V(who.Apart(0) * 1.25f, 0f, 0.02f), place + way * V(who.Apart(1) * 1.25f, 0f, -0.02f), turn);
        for (int i = 0; i < 2; i++)
        {
            who.Open(i);
            who.Hand(i, who.Hanging(i));
        }
    }

    // Which way the giver is turned.
    static float Turned(float t)
    {
        float turn = Facing;
        void Go(float start, float to, float from, float until) => turn = Mathf.Lerp(Mathf.Lerp(turn, ToVan, Ease(start - 0.3f, start + 0.1f, t)), to, Ease(start + from, start + until, t));
        Go(0.3f, ToVan, 0f, 0.1f);
        for (int i = 0; i < starts.Length; i++) Go(starts[i], i < given ? ToStrong : Facing, 0.3f, 0.72f);
        return turn;
    }

    // The middle of a case in the hands of the giver.
    static Vector3 Between(float t, float high) => Giver + Quaternion.Euler(0f, Turned(t), 0f) * Vector3.forward * 0.42f + Vector3.up * high;

    static void Place(Transform item, Vector3 middle, Quaternion turn) => item.SetPositionAndRotation(middle - turn * Vector3.up * 0.255f * item.localScale.y, turn);

    // Out of the boot into the hands of the giver.
    static (Vector3 middle, Quaternion turn, float grip) Take(Walker giver, Transform item, int place, float start, float t, float high)
    {
        float slid = Ease(start - 0.05f, start + Slide, t), lifted = Ease(start + Slide - 0.05f, start + Slide + 0.4f, t);
        Vector3 middle = Vector3.Lerp(Vector3.Lerp(Boot[place], Edge, slid) + Vector3.up * 0.255f * item.localScale.y, Between(t, high), lifted);
        return (middle, Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(0f, Turned(t), 0f), lifted), Ease(start - 0.15f, start + 0.15f, t));
    }

    // Both hands on the short sides of the case.
    static void Grab(Walker giver, float size, Vector3 middle, Quaternion turn, float grip)
    {
        for (int i = 0; i < 2; i++) giver.Hand(i, Vector3.Lerp(giver.Hanging(i), middle + turn * V((i == 0 ? -0.35f : 0.35f) * size, 0.05f, -0.04f), grip), 0.8f);
    }

    static void Watch(Walker who, Vector3 point)
    {
        Vector3 way = Quaternion.Inverse(who.Body.rotation) * (point - who.Head.position - Vector3.up * 0.15f);
        float turn = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -62f, 62f), nod = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -25f, 28f);
        who.Head.localRotation = Quaternion.Euler(nod, turn, 0f);
    }
}
