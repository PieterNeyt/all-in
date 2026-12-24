using UnityEngine;

// A leaf and somebody beside it, on the floor around the hinge: x along the leaf when it is shut, y to where it opens. Room is how near his middle may come.
// Angles in degrees, 0 for shut. Side is +1 when the leaf is further open than where he stands, or else -1.
public static class LeafRules
{
    const float Spare = 0.01f;

    public static float SideOf(Vector2 at, float turned) => turned < Angle(at) ? -1f : 1f;

    static float Angle(Vector2 at) => Mathf.Atan2(at.y, at.x) * Mathf.Rad2Deg;

    // How far the leaf can turn towards him from that side.
    public static float Edge(Vector2 at, float length, float room, float side)
    {
        float far = at.magnitude;
        if (far >= length + room) return -side * float.PositiveInfinity;
        float along = far * far - room * room;
        float wide = far <= room ? Mathf.PI / 2f : along <= length * length ? Mathf.Asin(room / far) : Mathf.Acos((far * far + length * length - room * room) / (2f * far * length));
        return Angle(at) + side * wide * Mathf.Rad2Deg;
    }

    // The step that brings him clear of the leaf, on his own side of it.
    public static Vector2 Step(Vector2 at, float turned, float length, float room, float side)
    {
        float angle = turned * Mathf.Deg2Rad;
        Vector2 along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), across = new Vector2(along.y, -along.x) * side;
        float reach = Vector2.Dot(at, along), off = Vector2.Dot(at, across);
        if (reach > 0f && reach < length) return across * Mathf.Max(0f, room - off);
        Vector2 away = at - along * Mathf.Clamp(reach, 0f, length);
        return away.normalized * Mathf.Max(0f, room - away.magnitude);
    }

    // As far as it can turn on its way to next before it touches him.
    public static float Held(Vector2 at, float turned, float next, float length, float room)
    {
        float side = SideOf(at, turned), edge = Edge(at, length, room, side);
        return side < 0f ? Mathf.Min(next, edge) : Mathf.Max(next, edge);
    }

    // The step out of the way of a leaf that goes to next. Before its end that is straight back; closer by it takes him along when it opens, and waits for him when it shuts.
    public static Vector2 Dodge(Vector2 at, float turned, float next, float length, float room, bool isOpening)
    {
        float side = SideOf(at, turned), far = at.magnitude;
        if (at.y <= 0f || side < 0f != isOpening || Held(at, turned, next, length, room) == next) return Vector2.zero;
        if (far > length) return at / far * (length + room + Spare - far);
        return isOpening ? Step(at, next, length, room, side) : Vector2.zero;
    }
}
