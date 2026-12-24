using UnityEngine;

// What of a room can be seen from outside, through its open doorways, and which shadows can fall into view. Only sums, so that they can be checked outside Unity.
public class Doorways
{
    // The hole that every wall leaves for a doorway (RoomPlan.HoleWide and HoleHigh) and a little more. Whoever stands closer than Near looks along the wall behind it.
    public const float HalfWide = 1.55f, High = 3.85f, Low = -0.3f, Near = 0.7f;
    const int Sides = 4;

    Plane[] planes = new Plane[Sides];
    int count;
    bool isAll;

    // Whoever stands in the room itself sees everything.
    public void Begin(bool isAll) => (this.isAll, count) = (isAll, 0);

    // A straight line only comes into a room from the outer side of the wall. The port lies on that side and points out of the room.
    public void Through(Vector3 eye, Vector3 port, Vector3 right, Vector3 outwards)
    {
        Vector3 way = eye - port;
        float far = Vector3.Dot(way, outwards), aside = Vector3.Dot(way, right);
        if (Mathf.Abs(far) < Near && Mathf.Abs(aside) < HalfWide + Near && way.y > Low - Near && way.y < High + Near) isAll = true;
        if (isAll || far <= 0f) return;
        if (planes.Length < (count + 1) * Sides) System.Array.Resize(ref planes, (count + 1) * Sides);
        Vector3 left = -right * HalfWide - way, low = Vector3.up * Low, high = Vector3.up * High, wide = right * (2f * HalfWide), middle = Vector3.up * (High / 2f) - way;
        int first = count++ * Sides;
        planes[first] = Side(eye, left + low, left + high, middle);
        planes[first + 1] = Side(eye, left + wide + low, left + wide + high, middle);
        planes[first + 2] = Side(eye, left + low, left + wide + low, middle);
        planes[first + 3] = Side(eye, left + high, left + wide + high, middle);
    }

    static Plane Side(Vector3 eye, Vector3 a, Vector3 b, Vector3 inside)
    {
        Vector3 normal = Vector3.Cross(a, b).normalized;
        return new Plane(Vector3.Dot(normal, inside) < 0f ? -normal : normal, eye);
    }

    public bool Shows(Bounds part)
    {
        if (isAll) return true;
        for (int i = 0; i < count; i++) if (IsIn(i * Sides, part)) return true;
        return false;
    }

    bool IsIn(int first, Bounds part)
    {
        for (int i = first; i < first + Sides; i++)
        {
            Vector3 n = planes[i].normal, half = part.extents;
            if (planes[i].GetDistanceToPoint(part.center) < -(Mathf.Abs(n.x) * half.x + Mathf.Abs(n.y) * half.y + Mathf.Abs(n.z) * half.z)) return false;
        }
        return true;
    }

    // Everything a thing keeps dark lies between the ball around it and that same ball, grown, where the light ends. Not in view when both lie beside the same side of it.
    public static bool Throws(Plane[] view, Vector3 lamp, float range, Bounds part)
    {
        Vector3 way = part.center - lamp;
        float round = part.extents.magnitude, far = way.magnitude;
        if (far > range + round) return false;
        if (far <= round * 1.01f) return true;
        float grown = Mathf.Max(1f, (range + round) / (far - round));
        foreach (Plane side in view)
            if (side.GetDistanceToPoint(part.center) < -round && side.GetDistanceToPoint(lamp + way * grown) < -round * grown) return false;
        return true;
    }
}
