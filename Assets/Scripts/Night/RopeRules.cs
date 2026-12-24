using UnityEngine;

// When a rope between two people is tight, and whether somebody walks into it.
public static class RopeRules
{
    public const float Shortest = 1.2f, Longest = 7f, Slope = 1f;
    // Whoever stands within Wide of the rope falls, but not at the hands: there he takes the one who holds it.
    const float Wide = 0.45f, Hands = 0.12f;

    public static bool IsTight(RoomSpot a, RoomSpot b)
    {
        float far = Flat(b.At - a.At).magnitude;
        return a.Room == b.Room && far >= Shortest && far <= Longest && Mathf.Abs(a.At.y - b.At.y) < Slope;
    }

    public static bool Trips(RoomSpot a, RoomSpot b, RoomSpot who)
    {
        if (who.Room != a.Room || !IsTight(a, b)) return false;
        Vector2 way = Flat(b.At - a.At), to = Flat(who.At - a.At);
        float along = Vector2.Dot(to, way) / way.sqrMagnitude;
        return along > Hands && along < 1f - Hands && (to - way * along).magnitude < Wide && Mathf.Abs(who.At.y - Mathf.Lerp(a.At.y, b.At.y, along)) < Slope;
    }

    static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
}
