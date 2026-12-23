using System;
using UnityEngine;

// What there is to sit on. Goes over the line as it is.
public enum SeatKind : byte { Soft, Small, Dining, Throne }

// How every body sits on every seat, worked out from the length of its own legs and arms. All measures are from the floor below the middle of the seat, z the way it faces.
public static class Seating
{
    const float Sole = 0.085f, Ball = 0.1f, Past = 0.05f, Sinks = 0.02f, Perch = 0.3f, Hangs = 8f, NeckAside = 72f, NeckUp = 42f;
    // The eyes seen from where the head turns, far enough forward to stay clear of the own collar.
    static readonly Vector3 Eyes = new Vector3(0f, 0.2f, 0.15f);

    // The top of the cushion, its front, the back at that height and how far it leans, and the table: its edge and top.
    readonly struct Size
    {
        public readonly float High, Front, Back, Lean, Edge, Top;
        public Size(float high, float front, float back, float lean, float edge = 0f, float top = 0f) => (High, Front, Back, Lean, Edge, Top) = (high, front, back, lean, edge, top);
    }

    static Size Of(SeatKind kind) => kind switch
    {
        SeatKind.Soft => new Size(0.49f, 0.36f, -0.19f, 8f),
        SeatKind.Small => new Size(0.56f, 0.21f, -0.17f, 4f),
        SeatKind.Dining => new Size(0.585f, 0.34f, -0.28f, 7f, 0.52f, 1f),
        SeatKind.Throne => new Size(0.665f, 0.44f, -0.38f, 7f),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    // Friends only send how high they sit.
    public static SeatKind KindOf(float high) => high > 0.55f ? SeatKind.Small : high > 0.5f ? SeatKind.Dining : SeatKind.Soft;

    // Where the head points before it is put on the seat.
    public static Vector2 LookOf(Walker walker, float turn)
    {
        Vector3 to = Quaternion.Euler(0f, -turn, 0f) * walker.Head.forward;
        return new Vector2(Mathf.Atan2(to.x, to.z), Mathf.Asin(Mathf.Clamp(to.y, -1f, 1f))) * Mathf.Rad2Deg;
    }

    enum Rest { Thighs, Clasped, Belly, Fists, Exact }

    // Thick: from the hip to below the thigh. Deep: from the spine to the back. Lean is forward, without and with a table. Out turns the thighs, Ahead puts the feet before the knees.
    readonly struct Way
    {
        public readonly float Thick, Deep, Lean, TableLean, Out, Ahead, Heel, Restless, Swings;
        public readonly Rest Hands;
        public Way(float thick, float deep, float lean, float tableLean, float outward, float ahead, float heel, float restless, float swings, Rest hands) =>
            (Thick, Deep, Lean, TableLean, Out, Ahead, Heel, Restless, Swings, Hands) = (thick, deep, lean, tableLean, outward, ahead, heel, restless, swings, hands);
    }

    static Way Of(Speaker who) => who switch
    {
        // Folded up: knees together, heels off the floor, bent over his own hands.
        Speaker.Nerd => new Way(0.055f, 0.1f, 17f, 11f, -1f, -0.13f, 26f, 1.3f, 0f, Rest.Clasped),
        Speaker.Driver => new Way(0.085f, 0.15f, -13f, -5f, 13f, 0f, 0f, 0.8f, 4f, Rest.Belly),
        Speaker.Tourist => new Way(0.065f, 0.1f, 3f, 4f, 0f, 0f, 0f, 1.2f, 11f, Rest.Thighs),
        Speaker.Bro => new Way(0.065f, 0.14f, -7f, -4f, 27f, 0.04f, 0f, 0.7f, 5f, Rest.Fists),
        // Nothing of him moves, and nothing of him bends.
        Speaker.Host => new Way(0.075f, 0.1f, -1f, -1f, 0f, 0f, 0f, 0f, 0f, Rest.Exact),
        _ => new Way(0.075f, 0.13f, -5f, 2f, 5f, 0f, 0f, 1f, 3f, Rest.Thighs),
    };

    // Where every part of a body is, in the world.
    public class Shape
    {
        public Vector3 Hips;
        public Quaternion Turn, Head;
        public readonly Vector3[] Ankles = new Vector3[2], Knees = new Vector3[2], Hands = new Vector3[2], Elbows = new Vector3[2];
        public readonly Quaternion[] Feet = new Quaternion[2], Palms = new Quaternion[2];

        // Knees and elbows are the way they point, not where they are.
        public void Read(Walker walker)
        {
            (Hips, Turn, Head) = (walker.Body.position, walker.Body.rotation, walker.Head.rotation);
            for (int i = 0; i < 2; i++)
            {
                (Ankles[i], Knees[i], Feet[i]) = Of(walker.Legs[i], walker.Body.forward);
                (Hands[i], Elbows[i], Palms[i]) = Of(walker.Arms[i], -walker.Body.forward);
            }
        }

        static (Vector3, Vector3, Quaternion) Of(Walker.Limb limb, Vector3 straight) => (limb.End.position, ((limb.Lower.position - (limb.Upper.position + limb.End.position) / 2f) + straight * 0.02f).normalized, limb.End.rotation);

        public void Put(Walker walker)
        {
            walker.Body.SetPositionAndRotation(Hips, Turn);
            walker.Head.rotation = Head;
            for (int i = 0; i < 2; i++)
            {
                Bend(walker.Legs[i], Ankles[i], Knees[i]);
                walker.Legs[i].End.rotation = Feet[i];
                Bend(walker.Arms[i], Hands[i], Elbows[i]);
                walker.Arms[i].End.rotation = Palms[i];
            }
        }
    }

    // Bones turn with the knee or the elbow, so that they do not flip when they point forward.
    static void Bend(Walker.Limb limb, Vector3 target, Vector3 to)
    {
        limb.Reach(target, to, to);
        Vector3 upper = limb.Lower.position - limb.Upper.position, lower = limb.End.position - limb.Lower.position, axis = Vector3.Cross(to, limb.End.position - limb.Upper.position).normalized;
        limb.Upper.rotation = Quaternion.LookRotation(Vector3.Cross(upper, axis), -upper);
        limb.Lower.rotation = Quaternion.LookRotation(Vector3.Cross(lower, axis), -lower);
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Slow and never the same, from -1 to 1.
    static float Drift(float at, float row) => Mathf.Clamp(Mathf.PerlinNoise(at, row) * 2f - 1f, -1f, 1f);

    // The hand model hangs with its fingers down, the palm towards the leg and the thumb in front.
    static Quaternion Held(Vector3 fingers, Vector3 palm, float side)
    {
        Vector3 up = -fingers.normalized, across = -side * Vector3.ProjectOnPlane(palm, up).normalized;
        return Quaternion.LookRotation(Vector3.Cross(across, up), up);
    }

    static float Long(Walker.Limb limb) => limb.Lower.localPosition.magnitude + limb.End.localPosition.magnitude;

    // Hips on the cushion, and how the thighs lie: as far forward as the knees need, never further than the edge.
    static (float ahead, float drop, bool isFlat) Settle(Walker walker, Size size, Way way)
    {
        float thigh = walker.Legs[0].Lower.localPosition.magnitude, shin = walker.Legs[0].End.localPosition.magnitude, least = size.Back + way.Deep, room = (size.Front - size.Back) * Perch;
        float heel = way.Heel * Mathf.Deg2Rad, ankle = Sole * Mathf.Cos(heel) + Ball * Mathf.Sin(heel), drop = size.High + way.Thick - (ankle + Mathf.Sqrt(shin * shin - way.Ahead * way.Ahead));
        if (Mathf.Abs(drop) < thigh * 0.8f)
        {
            float along = Mathf.Sqrt(thigh * thigh - drop * drop), ahead = Mathf.Max(least, size.Front + Past - along);
            // Down to the floor the thigh may not go through the edge of the cushion.
            if (drop > 0f) ahead = Mathf.Max(ahead, size.Front - (way.Thick + Sinks) * along / drop);
            if (ahead < size.Front - room) return (ahead, drop, true);
        }
        float hanging = Mathf.Sin(Hangs * Mathf.Deg2Rad) * thigh;
        return (Mathf.Clamp(size.Front + Past - Mathf.Sqrt(thigh * thigh - hanging * hanging), least, size.Front - room + 0.02f), hanging, false);
    }

    static float Leans(Walker walker, Size size, Way way, float ahead)
    {
        float high = walker.Arms[0].Upper.localPosition.y;
        float most = Mathf.Atan2(ahead - way.Deep - size.Back, high * 0.8f) * Mathf.Rad2Deg + size.Lean;
        return Mathf.Max(size.Edge > 0f ? way.TableLean : way.Lean, -most);
    }

    // Where the eyes of somebody who sits still are. Seen from the seat.
    public static Vector3 EyeOf(Walker walker, SeatKind kind)
    {
        (Size size, Way way) = (Of(kind), Of(walker.Who));
        float ahead = Settle(walker, size, way).ahead;
        return V(0f, size.High + way.Thick + 0.01f, ahead) + Quaternion.Euler(Leans(walker, size, way, ahead), 0f, 0f) * walker.Body.InverseTransformPoint(walker.Head.position) + Eyes * walker.Head.localScale.x;
    }

    // Time only makes them breathe and shift. Bite goes from 0 to 1 for one bite, and is below 0 for none.
    public static void Work(Shape shape, Walker walker, SeatKind kind, Vector3 place, Quaternion heading, Vector2 look, float time, float bite = -1f)
    {
        (Size size, Way way) = (Of(kind), Of(walker.Who));
        (float ahead, float drop, bool isFlat) = Settle(walker, size, way);
        float seed = (int)walker.Who * 7.3f, breath = way.Restless > 0f ? Mathf.Sin(time * 1.5f + seed) : 0f, shift = way.Restless * Drift(time * 0.13f, seed), nods = way.Restless * Drift(time * 0.19f, seed + 3f);
        float aside = Mathf.Clamp(look.x, -NeckAside, NeckAside), twist = Mathf.Clamp(aside * 0.2f, -12f, 12f) * (way.Restless > 0f ? 1f : 0f), eats = bite < 0f ? 0f : Mathf.Sin(Mathf.Clamp01(bite) * Mathf.PI);
        float lean = Leans(walker, size, way, ahead) + breath * 0.8f + nods * 1.6f + eats * 7f;
        Vector3 hips = V(shift * 0.012f, size.High + way.Thick + 0.01f + breath * 0.002f, ahead);
        Quaternion turn = Quaternion.Euler(lean, twist, shift * -2.2f);

        shape.Hips = place + heading * hips;
        shape.Turn = heading * turn;
        shape.Head = heading * Quaternion.Euler(Mathf.Clamp(-look.y, -NeckUp, NeckUp) + nods * 1.5f, aside + shift * 2f, shift * 2f);
        Vector3 neck = hips + turn * walker.Body.InverseTransformPoint(walker.Head.position), mouth = neck + turn * V(0f, 0.09f, 0.17f) * walker.Head.localScale.x;

        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f, outward = way.Out * side * Mathf.Deg2Rad, thigh = walker.Legs[i].Lower.localPosition.magnitude, shin = walker.Legs[i].End.localPosition.magnitude, along = Mathf.Sqrt(thigh * thigh - drop * drop);
            Vector3 hip = hips + turn * walker.Legs[i].Upper.localPosition, knee = V(hip.x + Mathf.Sin(outward) * along, hips.y - 0.01f - drop, ahead + Mathf.Cos(outward) * along), ankle;
            Quaternion foot;
            if (isFlat)
            {
                // A nervous leg goes up and down by itself, now and then.
                float heel = way.Heel > 0f && i == 1 ? way.Heel + Mathf.Clamp01(Drift(time * 0.17f, seed + 9f) * 4f - 1f) * Mathf.Sin(time * 34f) * 4f : way.Heel, up = heel * Mathf.Deg2Rad;
                foot = Quaternion.Euler(heel, side * (way.Out * 0.8f + (way.Heel > 0f ? -7f : 0f)), 0f);
                ankle = V(knee.x, Sole * Mathf.Cos(up) + Ball * Mathf.Sin(up), knee.z + way.Ahead);
            }
            else
            {
                float swing = way.Swings * (0.35f + 0.65f * Mathf.Clamp01(Drift(time * 0.11f, seed + 5f) + 0.5f)) * Mathf.Sin(time * 2.5f + i * 2.6f), hangs = (4f + swing) * Mathf.Deg2Rad;
                foot = Quaternion.Euler(way.Restless > 0f ? 13f - swing * 0.6f : 0f, side * way.Out * 0.6f, 0f);
                ankle = knee + V(0f, -Mathf.Cos(hangs), Mathf.Sin(hangs)) * shin;
            }
            (shape.Ankles[i], shape.Feet[i], shape.Knees[i]) = (place + heading * ankle, heading * foot, heading * (knee - (hip + ankle) / 2f).normalized);

            Vector3 shoulder = hips + turn * walker.Arms[i].Upper.localPosition;
            (Vector3 hand, Vector3 fingers, Vector3 palm, Vector3 elbow) = Hold(walker, kind, size, way, i, hips, turn, shoulder, hip, knee);
            if (i == 1 && bite >= 0f && size.Edge > 0f)
            {
                // From the plate to the mouth and back.
                float up = Mathf.SmoothStep(0f, 1f, (bite - 0.28f) / 0.24f) * Mathf.SmoothStep(0f, 1f, (0.9f - bite) / 0.25f), there = Mathf.SmoothStep(0f, 1f, bite / 0.2f) * Mathf.SmoothStep(0f, 1f, (1f - bite) / 0.15f);
                Vector3 fork = Vector3.Lerp(V(0.07f, size.Top + 0.09f, size.Edge + 0.1f), mouth + V(0.09f, -0.07f, 0.1f), up);
                (hand, fingers, palm, elbow) = (Vector3.Lerp(hand, fork, there), Vector3.Lerp(fingers, Vector3.Lerp(V(-0.5f, -0.35f, 1f), V(-1f, 0.45f, 0.1f), up), there), Vector3.Lerp(palm, Vector3.Lerp(V(-0.6f, -1f, 0f), V(0f, 0f, -1f), up), there), Vector3.Lerp(elbow, V(0.9f, -0.7f, -0.3f), there));
            }
            (shape.Hands[i], shape.Palms[i], shape.Elbows[i]) = (place + heading * hand, heading * Held(fingers, palm, side), heading * elbow.normalized);
        }
    }

    // The wrist, where the fingers and the palm point, and the elbow.
    static (Vector3, Vector3, Vector3, Vector3) Hold(Walker walker, SeatKind kind, Size size, Way way, int i, Vector3 hips, Quaternion turn, Vector3 shoulder, Vector3 hip, Vector3 knee)
    {
        float side = i == 0 ? -1f : 1f, reach = Long(walker.Arms[i]) * 0.96f;
        if (kind == SeatKind.Throne) return (V(side * 0.575f, size.High + 0.345f, 0.2f), V(0f, -0.06f, 1f), V(0f, -1f, 0f), V(side, -0.5f, -0.6f));
        if (size.Edge > 0f)
        {
            // On the edge of the table, as far as the arms go. The host lays one on the other.
            bool isExact = way.Hands == Rest.Exact;
            Vector3 there = V(side * (isExact ? 0.075f : way.Hands == Rest.Fists ? 0.27f : 0.17f), size.Top + (isExact && i == 1 ? 0.06f : 0.032f), size.Edge + (isExact ? 0.09f : 0.05f)), to = there - shoulder;
            there.z = Mathf.Min(there.z, shoulder.z + Mathf.Sqrt(Mathf.Max(0f, reach * reach - to.x * to.x - to.y * to.y)));
            return (there, V(side * (isExact ? -1f : -0.45f), -0.05f, isExact ? 0.2f : 1f), V(0f, -1f, 0f), V(side * 0.7f, -1f, -0.3f));
        }
        Vector3 On(float share, float inward) => Vector3.Lerp(hip, knee, share) + V(side * -inward, way.Thick * 0.8f + 0.035f, 0f);
        Vector3 thigh = (knee - hip).normalized;
        switch (way.Hands)
        {
            // Between the knees, one in the other.
            case Rest.Clasped: return (V(side * 0.045f, knee.y + 0.075f, knee.z - 0.1f), V(side * -0.35f, -0.45f, 1f), V(-side, -0.2f, 0f), V(side * 0.5f, -1f, -0.4f));
            case Rest.Belly: return (hips + turn * V(side * 0.125f, 0.2f, 0.285f), turn * V(side * -1f, -0.15f, 0.25f), turn * V(0f, -0.75f, -1f), V(side, -0.7f, -0.2f));
            case Rest.Fists: return (On(0.5f, 0f), V(side * -0.75f, thigh.y, 0.6f), V(0f, -1f, 0f), V(side, 0.15f, -0.35f));
            case Rest.Exact: return (On(0.62f, 0f), thigh, V(0f, -1f, 0f), V(side * 0.4f, -0.3f, -1f));
            default: return (On(0.58f, 0.01f), V(side * -0.2f, thigh.y, 1f), V(0f, -1f, 0f), V(side * 0.8f, -0.3f, -0.8f));
        }
    }
}
