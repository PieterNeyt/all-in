using System.Collections.Generic;
using UnityEngine;

// What stands in the way of eyes in one room, in the room itself, because the room may not stand on this computer. Doors are not in here.
public class HunterSight
{
    readonly NpcBox[] boxes;
    public IReadOnlyList<NpcBox> Boxes => boxes;

    public HunterSight(IEnumerable<NpcBox> solid) => boxes = new List<NpcBox>(solid).ToArray();

    public bool IsClear(Vector3 a, Vector3 b)
    {
        foreach (NpcBox box in boxes) if (Cuts(box, a, b - a)) return false;
        return true;
    }

    static bool Cuts(NpcBox box, Vector3 from, Vector3 way)
    {
        Vector3 start = from - box.Middle;
        float first = 0f, last = 1f;
        return Slab(Vector3.Dot(start, box.X), Vector3.Dot(way, box.X), box.Half.x, ref first, ref last)
            && Slab(Vector3.Dot(start, box.Y), Vector3.Dot(way, box.Y), box.Half.y, ref first, ref last)
            && Slab(Vector3.Dot(start, box.Z), Vector3.Dot(way, box.Z), box.Half.z, ref first, ref last);
    }

    static bool Slab(float start, float way, float half, ref float first, ref float last)
    {
        if (Mathf.Abs(way) < 1e-6f) return Mathf.Abs(start) <= half;
        float a = (-half - start) / way, b = (half - start) / way;
        first = Mathf.Max(first, Mathf.Min(a, b));
        last = Mathf.Min(last, Mathf.Max(a, b));
        return first <= last;
    }
}
