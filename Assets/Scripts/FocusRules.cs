using System;
using UnityEngine;

// What focus lights up, without anything of the scene.
public static class FocusRules
{
    public const float Far = 25f, HintAfter = 3f;
    const float Loosely = 0.1f, Most = 2f;

    // In metres. 0 is inside, measured in the room itself, because rooms turn.
    public static float Outside(Bounds room, Vector3 place)
    {
        Vector3 off = place - room.center, half = room.extents;
        return Vector3.Max(new Vector3(Mathf.Abs(off.x), Mathf.Abs(off.y), Mathf.Abs(off.z)) - half, Vector3.zero).magnitude;
    }

    // The room a place belongs to. One that lies inside another goes first, and in a wall it is the nearest. -1 for none.
    public static int RoomOf(Bounds[] rooms, Vector3[] places, float furthest)
    {
        int best = -1;
        (float far, float large) least = (furthest, float.MaxValue);
        for (int i = 0; i < rooms.Length; i++)
        {
            float far = Outside(rooms[i], places[i]), large = rooms[i].size.x * rooms[i].size.y * rooms[i].size.z;
            if (far > least.far || far == least.far && large >= least.large) continue;
            (best, least) = (i, (far, large));
        }
        return best;
    }

    // What is seen of a solid that has no picture of its own: everything that lies in it, or else the nearest that is not much larger. Empty: nothing fits.
    public static int[] PartsOf(Bounds solid, Bounds[] parts)
    {
        Bounds around = solid;
        around.Expand(Loosely * 2f);
        int[] inside = Array.FindAll(Indices(parts.Length), i => Outside(around, parts[i].min) == 0f && Outside(around, parts[i].max) == 0f);
        if (inside.Length > 0) return inside;
        int nearest = -1;
        float least = float.MaxValue;
        for (int i = 0; i < parts.Length; i++)
        {
            float far = (parts[i].center - solid.center).sqrMagnitude;
            if (far >= least || !parts[i].Intersects(around) || Largest(parts[i]) > Largest(solid) * Most) continue;
            (nearest, least) = (i, far);
        }
        return nearest < 0 ? new int[0] : new[] { nearest };
    }

    static int[] Indices(int count)
    {
        var all = new int[count];
        for (int i = 0; i < count; i++) all[i] = i;
        return all;
    }

    static float Largest(Bounds box) => Mathf.Max(box.size.x, Mathf.Max(box.size.y, box.size.z));
}
