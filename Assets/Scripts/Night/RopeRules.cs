using UnityEngine;

// A rope across a doorway, and whether somebody walks into it. Seen from the doorway: x along the wall, z out of the room where it was tied.
public static class RopeRules
{
    public const float Inside = 0.25f;
    const float HalfWide = 1.25f, Near = 0.45f, Slope = 1f;

    public static bool Trips(Vector3 who) => Mathf.Abs(who.x) < HalfWide && Mathf.Abs(who.z + Inside) < Near && Mathf.Abs(who.y) < Slope;
}
