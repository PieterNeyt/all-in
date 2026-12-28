using UnityEngine;

public enum DuctKind : byte { Grate, Painting, Hearth, Hatch, Cupboard, Bookcase }

// The secret way between two rooms, as a shape: in from a mouth, a bend, straight on, a bend, and out. In metres of the way itself: the first mouth is at the origin and z goes in.
// Turned half around it is the same, so both ends look alike. From its middle neither mouth can be seen: there House changes the room, and nothing moves.
public class DuctShape
{
    // How far a hatch lies above it.
    public const float Leg = 1.9f, Wide = 3f, Drop = 1.15f;
    const float Turns = 0.12f, Around = 0.1f;

    // On hands and knees, and upright.
    public static readonly DuctShape Low = new DuctShape(0.46f, 0.92f, 0.46f, 0.92f, 0.2f, 0.55f, 0.5f), Tall = new DuctShape(0.7f, 2.3f, 0.42f, 2.04f, 0.34f, 1.1f, 1.5f);

    public static DuctShape Of(DuctKind kind) => kind is DuctKind.Cupboard or DuctKind.Painting or DuctKind.Bookcase ? Tall : Low;

    static readonly Pose other = new Pose(new Vector3(Wide, 0f, 2f * Leg), Quaternion.Euler(0f, 180f, 0f));

    // Gap: the hole of a mouth. First: where the rail begins, past whatever turns open there. Eyes: how high somebody looks and is heard.
    public readonly float Half, High, GapHalf, GapHigh, First, Eyes;
    readonly Bounds[] legs, rail;

    // Aside is what a body keeps from the walls.
    DuctShape(float half, float high, float gapHalf, float gapHigh, float aside, float first, float eyes)
    {
        (Half, High, GapHalf, GapHigh, First, Eyes) = (half, high, gapHalf, gapHigh, first, eyes);
        legs = new[] { Box(-half, 0f, half, Leg + half), Box(-half, Leg - half, Wide + half, Leg + half), Box(Wide - half, Leg - half, Wide + half, 2f * Leg) };
        rail = new[] { Box(aside - half, first, half - aside, Leg + half - aside), Box(aside - half, Leg - half + aside, Wide + half - aside, Leg + half - aside), Box(Wide - half + aside, Leg - half + aside, Wide + half - aside, 2f * Leg - first) };
    }

    Bounds Box(float x0, float z0, float x1, float z1)
    {
        var box = new Bounds();
        box.SetMinMax(new Vector3(x0, 0f, z0), new Vector3(x1, High, z1));
        return box;
    }

    // The way in the space of a room, from the mouth in it: on the floor before a wall with z into it, or in the middle of a hatch.
    public static Pose In(Pose mouth, DuctKind kind, int end)
    {
        Pose from = kind == DuctKind.Hatch ? new Pose(new Vector3(0f, -Drop, -Low.Half), Quaternion.identity) : Pose.identity;
        return (end == 0 ? Pose.identity : other).GetTransformedBy(from).GetTransformedBy(mouth);
    }

    public static Vector3 FromOther(Vector3 place) => other.position + other.rotation * place;

    public bool Has(Vector3 place, float around = Around)
    {
        foreach (Bounds leg in legs)
            if (place.x > leg.min.x - around && place.x < leg.max.x + around && place.z > leg.min.z && place.z < leg.max.z && place.y > -0.2f && place.y < High + 0.08f) return true;
        return false;
    }

    // The nearest place where a body can be.
    public Vector3 OnRail(Vector3 place)
    {
        place.y = 0f;
        Vector3 best = rail[0].ClosestPoint(place);
        for (int i = 1; i < rail.Length; i++)
        {
            Vector3 at = rail[i].ClosestPoint(place);
            if ((at - place).sqrMagnitude < (best - place).sqrMagnitude) best = at;
        }
        return best;
    }

    // The end that is nearest, on the way through.
    public static int EndAt(Vector3 place) => place.x > Wide / 2f ? 1 : 0;

    // Metres from the nearest mouth, on the way through.
    public float Deep(Vector3 place)
    {
        if (EndAt(place) == 1) place = FromOther(place);
        return place.z < Leg - Half ? place.z : Leg + Mathf.Max(0f, place.x);
    }

    // From there straight on to the nearest mouth.
    public Vector3 ToMouth(Vector3 place)
    {
        bool isSecond = EndAt(place) == 1;
        if (isSecond) place = FromOther(place);
        Vector3 way = place.x > Half / 2f ? Vector3.left : Vector3.back;
        return isSecond ? -way : way;
    }

    // Whoever belongs to this end is well past the middle.
    public static bool IsPast(Vector3 place, int end) => end == 0 ? place.x > Wide / 2f + Turns : place.x < Wide / 2f - Turns;

    // What is left of a sound out of a room in there: nothing where the room changes.
    public static float Lets(Vector3 ear) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(ear.x - Wide / 2f) - Turns) / 0.9f));
}
