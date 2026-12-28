using UnityEngine;

// Finds a way for somebody tiny that crosses the picture: over the floor, over the top of a table, or along a wall as if there were a ledge.
public class TinyWays
{
    const float Far = 4.5f, WallFar = 2.4f, Longest = 1.5f, Pace = 0.12f, Ledge = 0.27f, Off = 0.05f, Table = 0.5f, Heap = 0.6f, WallHigh = 0.7f;

    public struct Way
    {
        // From where he comes, the place that you can see, and where he goes.
        public Vector3 From, Seen, To;
        // Over an edge he climbs and drops; anywhere else there is a crack.
        public bool FromEdge, ToEdge;
        // Of a wall, or up.
        public Vector3 Out;
    }

    static float Between(System.Random chance, float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());

    // False when this look met nothing to walk on.
    public static bool Find(Camera view, System.Random chance, float ground, out Way way)
    {
        way = default;
        float low = Between(chance, 0f, 1f);
        var point = new Vector3(Between(chance, 0.06f, 0.94f), Mathf.Lerp(0.04f, 0.56f, low * low), 0f);
        Ray look = view.ViewportPointToRay(point);
        if (!Physics.Raycast(look, out RaycastHit hit, Far, ~0, QueryTriggerInteraction.Ignore)) return false;
        // The box around bottles on a table is mostly air: they run between them, not over them.
        if (IsHeap(hit, ground) && !Physics.Raycast(hit.point + look.direction * 0.01f, look.direction, out hit, Far, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (!IsThing(hit) || IsHeap(hit, ground) || (hit.point - look.origin).magnitude < 0.45f) return false;
        Vector3 aside = Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized;
        if (hit.normal.y > 0.7f)
        {
            Vector3 along = Quaternion.Euler(0f, Between(chance, -55f, 55f), 0f) * aside * (chance.Next(2) * 2 - 1);
            way.Out = Vector3.up;
            way.Seen = hit.point;
            (way.From, way.FromEdge) = Over(hit.point, -along);
            (way.To, way.ToEdge) = Over(hit.point, along);
        }
        else if (Mathf.Abs(hit.normal.y) < 0.35f && hit.collider.bounds.size.y > WallHigh && (hit.point - look.origin).magnitude < WallFar)
        {
            Vector3 along = Vector3.Cross(Vector3.up, hit.normal).normalized * (chance.Next(2) * 2 - 1);
            Vector3 foot = hit.point + hit.normal * Off;
            // Rows, so that it looks as if they know a ledge that you do not see.
            foot.y = Mathf.Round(foot.y / Ledge) * Ledge;
            way.Out = hit.normal;
            way.Seen = foot;
            way.From = Along(foot, -along, hit.normal);
            way.To = Along(foot, along, hit.normal);
        }
        else return false;
        return (way.To - way.From).sqrMagnitude > 0.2f;
    }

    // Not on the heads of people.
    static bool IsThing(RaycastHit hit) => hit.collider is BoxCollider || hit.collider is MeshCollider;

    // Something low that stands on a table.
    static bool IsHeap(RaycastHit hit, float ground)
    {
        Bounds box = hit.collider.bounds;
        return box.min.y > ground + Table && box.size.y < Heap && Physics.Raycast(new Vector3(hit.point.x, box.min.y + 0.02f, hit.point.z), Vector3.down, 0.08f, ~0, QueryTriggerInteraction.Ignore);
    }

    static (Vector3 end, bool isEdge) Over(Vector3 from, Vector3 along)
    {
        bool isBlocked = Physics.Raycast(from + Vector3.up * 0.1f, along, out RaycastHit wall, Longest, ~0, QueryTriggerInteraction.Ignore);
        float free = isBlocked ? wall.distance - 0.07f : Longest;
        Vector3 end = from;
        for (float s = Pace; s < free; s += Pace)
        {
            Vector3 next = from + along * s;
            if (!Physics.Raycast(next + Vector3.up * 0.2f, Vector3.down, out RaycastHit under, 0.3f, ~0, QueryTriggerInteraction.Ignore)) return (next, true);
            if (Mathf.Abs(under.point.y - from.y) > 0.06f) break;
            end = under.point;
        }
        return (end, false);
    }

    static Vector3 Along(Vector3 from, Vector3 along, Vector3 normal)
    {
        Vector3 end = from;
        for (float s = Pace; s < Longest; s += Pace)
        {
            Vector3 next = from + along * s;
            if (!Physics.Raycast(next + normal * 0.25f, -normal, out RaycastHit wall, 0.4f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(wall.distance - 0.25f - Off) > 0.06f) break;
            end = next;
        }
        return end;
    }
}
