using UnityEngine;

// What an eye can see through a doorway, as planes for the shaders (Doorway.hlsl).
// Of every room only what its own doorway shows is drawn, so its outside is never seen.
public static class Sightlines
{
    public const int PerRoom = 8, Sides = 4;
    // The hole that every wall leaves for a doorway (RoomPlan.HoleWide and HoleHigh) and a little more. Whoever stands closer than Near looks along the wall behind it.
    public const float HalfWide = 1.55f, High = 3.85f, Low = -0.3f, Near = 0.7f;
    static readonly Vector4 all = new Vector4(0f, 0f, 0f, 1f), nothing = new Vector4(0f, 0f, 0f, -1f);

    public static void All(Vector4[] planes, int first, int count = PerRoom)
    {
        for (int i = first; i < first + count; i++) planes[i] = all;
    }

    public static void Nothing(Vector4[] planes, int first, int count = PerRoom)
    {
        for (int i = first; i < first + count; i++) planes[i] = nothing;
    }

    // Four planes through the eye and the edges of the hole. The port lies on the outer face of the wall and points away from the eye.
    public static void Through(Vector3 eye, Vector3 port, Vector3 right, Vector3 outwards, Vector4[] planes, int first)
    {
        Vector3 way = port - eye;
        float far = Vector3.Dot(way, outwards), aside = Vector3.Dot(way, right);
        // In the doorway itself.
        if (Mathf.Abs(far) < Near && Mathf.Abs(aside) < HalfWide + Near && way.y < Near - Low && way.y > -High - Near)
        {
            All(planes, first, Sides);
            return;
        }
        // From behind nobody looks through it.
        if (far <= 0f)
        {
            Nothing(planes, first, Sides);
            return;
        }
        Vector3 left = way - right * HalfWide, end = way + right * HalfWide, low = Vector3.up * Low, high = Vector3.up * High, middle = way + Vector3.up * (High / 2f);
        planes[first] = Side(eye, left + low, left + high, middle);
        planes[first + 1] = Side(eye, end + low, end + high, middle);
        planes[first + 2] = Side(eye, left + low, end + low, middle);
        planes[first + 3] = Side(eye, left + high, end + high, middle);
    }

    // The same through any hole with four corners: left and right, low and high.
    public static void Through(Vector3 eye, Vector3 left, Vector3 right, Vector3 leftHigh, Vector3 rightHigh, Vector3 inwards, Vector4[] planes, int first)
    {
        const float near = 0.25f;
        Vector3 middle = (left + rightHigh) / 2f;
        float far = Vector3.Dot(middle - eye, inwards);
        planes[first + Sides] = Past(left, inwards);
        if (far < near) return;
        planes[first] = Side(eye, left - eye, leftHigh - eye, middle - eye);
        planes[first + 1] = Side(eye, right - eye, rightHigh - eye, middle - eye);
        planes[first + 2] = Side(eye, left - eye, right - eye, middle - eye);
        planes[first + 3] = Side(eye, leftHigh - eye, rightHigh - eye, middle - eye);
    }

    // Only what lies further than this wall.
    public static Vector4 Past(Vector3 wall, Vector3 outwards) => new Vector4(outwards.x, outwards.y, outwards.z, -Vector3.Dot(outwards, wall));

    static Vector4 Side(Vector3 eye, Vector3 a, Vector3 b, Vector3 inside)
    {
        Vector3 normal = Vector3.Cross(a, b).normalized;
        if (Vector3.Dot(normal, inside) < 0f) normal = -normal;
        return new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, eye));
    }

    public static bool Shows(Vector4[] planes, int first, Vector3 place)
    {
        for (int i = first; i < first + PerRoom; i++)
            if (planes[i].x * place.x + planes[i].y * place.y + planes[i].z * place.z + planes[i].w < 0f) return false;
        return true;
    }
}
