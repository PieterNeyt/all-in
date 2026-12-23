using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

// Where somebody can walk, starting from the feet of a player. From every point the way back to those feet is known, so he always arrives.
// Leaves of doors do not count: they open for him.
public class CatchNet
{
    const float Cell = 0.4f, Step = 0.35f, Thick = 0.24f, Furthest = 17f, Crawls = 1.6f;
    static readonly RaycastHit[] hits = new RaycastHit[16];
    static readonly Collider[] touched = new Collider[16];

    public readonly List<Vector3> At = new List<Vector3>();
    public readonly List<float> Far = new List<float>();
    readonly List<int> from = new List<int>();
    readonly HashSet<(int, int, int)> known = new HashSet<(int, int, int)>();
    int next;

    public CatchNet(Vector3 feet) => Add(feet, -1, 0f);

    public bool IsDone => next >= At.Count;
    public Vector3 Start => At[0];

    void Add(Vector3 place, int before, float far)
    {
        At.Add(place);
        from.Add(before);
        Far.Add(far);
        known.Add(CellOf(place));
    }

    (int, int, int) CellOf(Vector3 place)
    {
        Vector3 off = place - At[0];
        return (Mathf.RoundToInt(off.x / Cell), Mathf.RoundToInt(off.y / 1.2f), Mathf.RoundToInt(off.z / Cell));
    }

    // A little every frame, so that nothing stutters.
    public void Grow(float milliseconds)
    {
        Stopwatch clock = Stopwatch.StartNew();
        while (!IsDone && clock.Elapsed.TotalMilliseconds < milliseconds)
        {
            int here = next++;
            if (Far[here] > Furthest) continue;
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue;
                    Vector3 way = new Vector3(x, 0f, z) * Cell, wanted = At[here] + way;
                    if (known.Contains(CellOf(wanted)) || !(FloorAt(wanted) is Vector3 floor) || known.Contains(CellOf(floor))) continue;
                    float far = Far[here] + way.magnitude;
                    // Close to whoever hides it is as low as the hiding place.
                    if (IsBetween(At[here] + Vector3.up * 0.5f, floor + Vector3.up * 0.5f) || far > Crawls && !HasRoom(floor)) continue;
                    Add(floor, here, far);
                }
        }
    }

    static bool Counts(Collider thing) => !(thing is CharacterController) && thing.GetComponentInParent<Door>() == null;

    static Vector3? FloorAt(Vector3 place)
    {
        int count = Physics.RaycastNonAlloc(place + Vector3.up * (Step + 0.1f), Vector3.down, hits, Step * 2f + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float high = float.NegativeInfinity;
        for (int i = 0; i < count; i++) if (Counts(hits[i].collider)) high = Mathf.Max(high, hits[i].point.y);
        return high == float.NegativeInfinity ? (Vector3?)null : new Vector3(place.x, high, place.z);
    }

    static bool HasRoom(Vector3 floor)
    {
        int count = Physics.OverlapCapsuleNonAlloc(floor + Vector3.up * (Step + Thick + 0.05f), floor + Vector3.up * 1.4f, Thick, touched, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (Counts(touched[i])) return false;
        return true;
    }

    // Something solid from here to there, doors and people left out.
    public static bool IsBetween(Vector3 a, Vector3 b)
    {
        int count = Physics.RaycastNonAlloc(a, (b - a).normalized, hits, (b - a).magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (Counts(hits[i].collider)) return true;
        return false;
    }

    public int Nearest(Vector3 place)
    {
        int best = 0;
        for (int i = 1; i < At.Count; i++) if ((At[i] - place).sqrMagnitude < (At[best] - place).sqrMagnitude) best = i;
        return best;
    }

    // From a point to the feet of the player, without the corners of the net.
    public List<Vector3> WayFrom(int point)
    {
        var raw = new List<Vector3>();
        for (int i = point; i >= 0; i = from[i]) raw.Add(At[i]);
        var way = new List<Vector3> { raw[0] };
        for (int here = 0; here < raw.Count - 1;)
        {
            int to = Mathf.Min(raw.Count - 1, here + 14);
            while (to > here + 1 && !IsStraight(raw, here, to)) to--;
            way.Add(raw[to]);
            here = to;
        }
        return way;
    }

    static bool IsStraight(List<Vector3> raw, int a, int b)
    {
        for (int i = a + 1; i < b; i++)
        {
            Vector3 on = Vector3.Lerp(raw[a], raw[b], (i - a) / (float)(b - a));
            if (Mathf.Abs(on.y - raw[i].y) > 0.15f || !HasRoom(new Vector3(on.x, raw[i].y, on.z))) return false;
        }
        return true;
    }
}
