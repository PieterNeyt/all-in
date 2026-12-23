using UnityEngine;

// The big one empties the van, one case at a time and in a hurry, their own last. Everybody else watches the case that moves. The nerd and the tourist never let go of theirs.
public static class Unpacking
{
    public const float Pace = 1.45f, Gate = 0.45f, First = 1.05f, Second = 2f, Third = 2.9f;
    const float Slide = 0.35f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    static float Ease(float from, float to, float at) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));
    static float Bump(float start, float length, float t) => t < start || t > start + length ? 0f : Mathf.Sin((t - start) / length * Mathf.PI);

    static readonly Vector3 Giver = V(-1.2f, 50f, -29.2f), Strong = V(-1f, 50f, -30.2f), Tiny = V(0.3f, 50f, -31.45f), Thin = V(-0.35f, 50f, -32.6f), Edge = V(-0.72f, 50.53f, -28.87f);
    // Side by side on the floor of the van, the second one behind the first.
    static readonly Vector3[] Boot = { V(-0.4f, 50.575f, -27.95f), V(-0.4f, 50.575f, -27.73f), V(0.2f, 50.575f, -27.95f) };
    const float ToVan = 55f, ToStrong = 168f, Facing = 112f;

    // What everybody looks at.
    static Vector3 watched;

    public static void Show(Walker giver, Walker strong, Walker tiny, Walker thin, Transform gate, float since)
    {
        float t = since * Pace;
        float effort = Mathf.Max(Mathf.Max(Bump(First, 0.7f, t), Bump(Second, 0.7f, t)), Bump(Third, 0.7f, t));
        Plant(giver, Giver, Facing, Quaternion.Euler(4f + effort * 13f, Mathf.DeltaAngle(Facing, Turned(t)), 0f));
        Plant(strong, Strong, Face(Strong, Giver), Quaternion.Euler(16f * Mathf.Max(Bump(First + 0.25f, 0.8f, t), Bump(Second + 0.25f, 0.8f, t)), Bump(Second + 0.8f, 0.5f, t) * 10f - Bump(First + 0.8f, 0.5f, t) * 12f, Bump(First + 1f, 0.5f, t) * -5f));
        watched = gate.position + V(-0.4f, 0.4f, -0.4f);

        // The boot: one hand on the edge until it falls.
        if (t < First - 0.15f) giver.Hand(0, Vector3.Lerp(giver.Hanging(0), gate.TransformPoint(-0.8f, 0.72f, -0.1f), Ease(0f, 0.3f, t) * (1f - Ease(Gate + 0.25f, Gate + 0.5f, t))));

        Give(giver, strong, 1, 0, 0, First, t);
        Give(giver, strong, 0, 1, 1, Second, t);
        Keep(giver, t);
        Plant(tiny, Tiny, Face(Tiny, Giver), Quaternion.Euler(0f, 0f, 3f));
        tiny.Carry(1, 0, Mathf.Sin(t * 1.3f) * 1.5f);
        Plant(thin, Thin, Face(Thin, Giver), Quaternion.identity);
        thin.Carry(1, 0, Mathf.Sin(t * 1.1f + 1f) * 1.5f);
        foreach (Walker who in new[] { giver, strong, tiny, thin }) Watch(who, watched);
    }

    static void Give(Walker giver, Walker taker, int hand, int held, int place, float start, float t)
    {
        Transform item = taker.Cases[held];
        (Vector3 middle, Quaternion turn, float grip) = Take(item, place, start, t, 0.95f);
        Pass(taker, hand, held, middle, turn, Ease(start + 0.3f, start + 0.62f, t), Ease(start + 0.62f, start + 0.95f, t), Mathf.Sin((t - start - 0.95f) * 9f) * 9f * Mathf.Exp((start + 0.95f - t) * 4f));
        if (t < start - 0.15f || t > start + 0.95f) return;
        Grab(giver, item.localScale.y, middle, turn, grip * (1f - Ease(start + 0.62f, start + 0.8f, t)));
        watched = Vector3.Lerp(watched, middle, Ease(start - 0.1f, start + 0.2f, t));
    }

    // The last one is their own.
    static void Keep(Walker giver, float t)
    {
        Transform item = giver.Cases[0];
        (Vector3 middle, Quaternion turn, float grip) = Take(item, 2, Third, t, 0.8f);
        if (t >= Third - 0.15f) Grab(giver, item.localScale.y, middle, turn, grip * (1f - Ease(Third + 0.62f, Third + 0.8f, t)));
        Pass(giver, 1, 0, middle, turn, Ease(Third + 0.35f, Third + 0.62f, t), Ease(Third + 0.62f, Third + 0.95f, t), Mathf.Sin((t - Third - 0.95f) * 9f) * 9f * Mathf.Exp((Third + 0.95f - t) * 4f));
        if (t >= Third - 0.15f) watched = Vector3.Lerp(watched, middle, Ease(Third - 0.1f, Third + 0.2f, t));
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
        Go(First, ToStrong, 0.3f, 0.72f);
        Go(Second, ToStrong, 0.3f, 0.72f);
        Go(Third, Facing, 0.3f, 0.72f);
        return turn;
    }

    // The middle of a case in the hands of the giver.
    static Vector3 Between(float t, float high) => Giver + Quaternion.Euler(0f, Turned(t), 0f) * Vector3.forward * 0.42f + Vector3.up * high;

    static void Place(Transform item, Vector3 middle, Quaternion turn) => item.SetPositionAndRotation(middle - turn * Vector3.up * 0.255f * item.localScale.y, turn);

    // Out of the boot into the hands of the giver.
    static (Vector3 middle, Quaternion turn, float grip) Take(Transform item, int place, float start, float t, float high)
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
