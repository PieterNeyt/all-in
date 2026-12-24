using System.Collections.Generic;
using UnityEngine;

// Whether any player can see somebody who stands in a place. Works from the eyes alone, so also for players on another computer.
public static class Sight
{
    // Wider than the corners of any picture, so that nothing changes at the edge of it.
    const float HalfView = 70f, Tall = 1.95f, Wide = 0.4f;

    public static bool IsSeen(List<Player> players, Vector3 place) => players.Exists(p => Sees(p.Eye, place));

    public static bool Sees(Transform eye, Vector3 place)
    {
        Vector3 across = Vector3.Cross(Vector3.up, place - eye.position).normalized * Wide;
        return SeesPoint(eye, place + Vector3.up * (Tall - 0.15f)) || SeesPoint(eye, place + Vector3.up * Tall * 0.55f) || SeesPoint(eye, place + Vector3.up * 0.15f)
            || SeesPoint(eye, place + Vector3.up * Tall * 0.7f + across) || SeesPoint(eye, place + Vector3.up * Tall * 0.7f - across);
    }

    // A face behind an edge, in a chair or behind bars: only what is well before it is in the way.
    public static bool SeesFace(Transform eye, Vector3 face, float within) => Vector3.Angle(eye.forward, face - eye.position) < within
        && (!Physics.Linecast(eye.position, Vector3.MoveTowards(face, eye.position, 0.4f), out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController);

    // Another player in between hides nobody.
    static bool SeesPoint(Transform eye, Vector3 point) => Vector3.Angle(eye.forward, point - eye.position) < HalfView
        && (!Physics.Linecast(eye.position, point, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController);

    // The floor below, looking past the players. Nothing there: null.
    public static Vector3? Floor(Vector3 place)
    {
        float highest = float.NegativeInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(place + Vector3.up * 1.2f, Vector3.down, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!(hit.collider is CharacterController)) highest = Mathf.Max(highest, hit.point.y);
        return highest == float.NegativeInfinity ? (Vector3?)null : new Vector3(place.x, highest, place.z);
    }

    // Room for a body, and nothing solid between here and there.
    public static bool IsFree(Vector3 from, Vector3 to) =>
        !Physics.CheckCapsule(to + Vector3.up * 0.7f, to + Vector3.up * 1.6f, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
        && (!Physics.Linecast(from + Vector3.up, to + Vector3.up, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController);
}
