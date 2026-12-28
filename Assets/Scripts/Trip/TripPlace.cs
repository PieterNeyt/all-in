using System.Collections.Generic;
using UnityEngine;

// Where something of the trip can stand in the real room. Never close to the real hunter: he stays the only one that is true.
public static class TripPlace
{
    const float FromHim = 1.4f, Round = 0.27f, Tall = 1.65f, Low = 0.2f, Furthest = 4.6f;
    // In degrees: how wide you see without turning, and how far apart two of them stand.
    const float Seen = 34f, Apart = 19f;

    // As far as the first thing that is not somebody.
    public static float Free(Vector3 from, Vector3 way, float most)
    {
        float gone = 0f;
        while (Physics.Raycast(from + way * gone, way, out RaycastHit hit, most - gone, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            gone += hit.distance;
            if (!(hit.collider is CharacterController)) return gone;
            gone += 0.02f;
        }
        return most;
    }

    public static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up).normalized;

    public static Player You(Tripping trip) => trip.View.GetComponentInParent<Player>();

    // Somebody fits here, with his feet at this height.
    public static bool IsFree(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * (Low + Round), feet + Vector3.up * (Tall - Round), Round, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

    // On the floor you stand on yourself: in view between near and far, as close as can be to so many degrees aside. Is nothing free there, then the nearest free place around you.
    public static Vector3 Stand(Tripping trip, float aside, float near, float far, List<Vector3> others = null)
    {
        Vector3 eye = trip.View.transform.position, ahead = Flat(trip.View.transform.forward), floor = new Vector3(eye.x, You(trip).transform.position.y, eye.z), best = floor + ahead * near;
        float least = float.MaxValue;
        for (float off = near; off <= Furthest; off += 0.2f)
            for (float turn = -174f; turn <= 180f; turn += 6f)
            {
                Vector3 way = Quaternion.Euler(0f, turn, 0f) * ahead, feet = floor + way * off;
                bool isSeen = Mathf.Abs(turn) <= Seen && off <= far;
                float cost = isSeen ? Mathf.Abs(turn - aside) * 0.02f + (off - near) * 0.3f : 10f + off + Mathf.Abs(turn) * 0.02f;
                if (others != null) foreach (Vector3 other in others) cost += Mathf.Max(0f, Apart - Vector3.Angle(Flat(other - floor), way)) * 0.6f;
                if (cost >= least || !IsFree(feet) || Physics.SphereCast(eye, Round, way, out _, off, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || AwayFromHim(feet) != feet) continue;
                (least, best) = (cost, feet);
            }
        return best;
    }

    // Never closer to your eyes than this, as far as the wall behind him lets him.
    public static Vector3 From(Transform eye, Vector3 place, float least)
    {
        Vector3 way = Vector3.ProjectOnPlane(place - eye.position, Vector3.up);
        if (way.magnitude >= least) return place;
        Vector3 to = way.magnitude < 0.05f ? Flat(eye.forward) : way.normalized;
        return place + to * Mathf.Max(way.magnitude, Mathf.Min(least, Free(eye.position, to, least + Round) - Round)) - way;
    }

    public static bool IsSeen(Transform eye, Vector3 place, float far)
    {
        Vector3 way = place - eye.position;
        return way.magnitude < far && Vector3.Angle(eye.forward, way) < 45f && Free(eye.position, way.normalized, way.magnitude) >= way.magnitude - 0.4f;
    }

    public static Vector3 AwayFromHim(Vector3 place)
    {
        if (Hunter.Now == null || Hunter.Now.State.Mood == HunterMood.Away) return place;
        Vector3 away = Vector3.ProjectOnPlane(place - Hunter.Now.Look.transform.position, Vector3.up);
        return away.magnitude < FromHim ? place + away.normalized * (FromHim - away.magnitude) : place;
    }
}
