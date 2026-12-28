using System;
using System.Collections.Generic;
using UnityEngine;

// The way of whoever is dragged, from where he fell to below a hook: over the real floor, in soft bends, and as far from walls and furniture as there is room. Only made where it is decided.
public static class DragWay
{
    const float Narrowest = 0.3f, Edge = 0.05f;
    // From a doorway: where the way turns towards it, and how much of that stays straight.
    const float Inside = 1.1f, Straight = 0.9f, DoorHalf = 0.6f;
    // The bends: metres between two places, how often they are moved, how far away from what is near, and how often only to make it smooth.
    const float Coarse = 0.3f, Push = 0.02f;
    const int Rounds = 30, Smooths = 4;
    // The heights: metres between two places, and on how many of them on both sides the body rests.
    const float Fine = 0.1f;
    const int Rests = 2;
    // How far a place on the way can be from the straight line that is sent instead of it.
    const float Off = 0.012f;
    // The minion stops this far behind the hook, so that the ankle comes below it.
    const float Behind = DragPose.HeldNear + 0.15f;
    // In the great hall a slope is walked on, and the steps that are seen lie on it, see Gait.
    const float Rise = 0.225f, Flat = 0.97f;

    // Near things count double.
    static readonly (float far, float much)[] Rings = { (0.35f, 1f), (0.65f, 0.5f) };
    static readonly float[] Ends = { 0f, 20f, -20f, 40f, -40f, 60f, -60f, 80f, -80f };
    static readonly RaycastHit[] hits = new RaycastHit[32];

    public static List<RoomSpot> To(RoomSpot him, Hook hook)
    {
        var way = new List<RoomSpot>();
        int room = him.Room, came = -1;
        Vector3 at = Nearest(House.Now.Ground(room), him.At);
        foreach ((int from, int port) in House.Now.Way(him.Room, hook.Room))
        {
            Through(way, from, at, came, House.Now.PortOf(from, port).At, port);
            room = House.Now.Behind(from, port, out came);
            at = House.Now.PortOf(room, came).At;
        }
        if (room != hook.Room) throw new InvalidOperationException($"No way from room {him.Room} to hook {hook.name} in room {hook.Room}.");
        Through(way, room, at, came, Nearest(House.Now.Ground(room), House.Now.Rooms[room].transform.InverseTransformPoint(hook.transform.position)), -1);
        return way;
    }

    // One room, from a doorway or a place to a doorway or the hook. A port below 0 is none.
    public static void Through(List<RoomSpot> way, int room, Vector3 from, int inPort, Vector3 to, int outPort)
    {
        NpcGround ground = House.Now.Ground(room);
        var corners = new List<Vector3> { from };
        if (inPort >= 0) corners.Add(Inner(ground, inPort));
        // Whoever fell in the doorway goes straight through it.
        if (outPort < 0 || inPort >= 0 || !IsInDoor(ground, outPort, from))
        {
            Vector3 goal = outPort >= 0 ? Inner(ground, outPort) : to;
            if (!ground.Route(corners[corners.Count - 1], goal, corners)) throw new InvalidOperationException($"{ground.Name}: no way from {from} to {to}.");
        }
        if (outPort >= 0) corners.Add(to);

        List<Vector3> places = Spread(corners, Coarse, p => ground.Stands(p, Edge, out Vector3 floor) ? floor : p);
        Soften(ground, places, p => inPort >= 0 && IsNear(p, from) || outPort >= 0 && IsNear(p, to));
        if (outPort < 0) GoPast(ground, places);
        places = Spread(places, Fine, p => Floor(room, p));
        Rest(places);
        foreach (Vector3 place in Thin(places)) way.Add(new RoomSpot(room, new Vector3(Short(place.x), Short(place.y), Short(place.z))));
    }

    static float Short(float metres) => Mathf.Round(metres * 1000f) / 1000f;

    static Vector3 Inner(NpcGround ground, int port) => ground.Ports[port] - ground.PortsOut[port] * Inside;

    static bool IsInDoor(NpcGround ground, int port, Vector3 place)
    {
        Vector3 to = place - ground.Ports[port], ahead = ground.PortsOut[port];
        return Vector3.Dot(to, ahead) > -Inside && Mathf.Abs(to.x * ahead.z - to.z * ahead.x) < DoorHalf;
    }

    static bool IsNear(Vector3 place, Vector3 door) => new Vector2(place.x - door.x, place.z - door.z).magnitude < Straight;

    // Somebody can be caught in a cupboard, against a wall or on top of something.
    public static Vector3 Nearest(NpcGround ground, Vector3 at)
    {
        for (float far = 0f; far < 3f; far += 0.25f)
            for (int i = 0; i < (far == 0f ? 1 : 12); i++)
                foreach (float below in new[] { 0f, 0.7f, 1.4f, 2.1f })
                    if (ground.Stands(at + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * far + Vector3.down * below, Narrowest, out Vector3 floor)) return floor;
        throw new InvalidOperationException($"{ground.Name}: no floor near {at}.");
    }

    // Places at the same distance from each other. The height goes along with the floor and not with the straight line, that goes through stairs.
    static List<Vector3> Spread(List<Vector3> corners, float apart, Func<Vector3, Vector3> floor)
    {
        var places = new List<Vector3> { floor(corners[0]) };
        for (int i = 1; i < corners.Count; i++)
        {
            Vector3 way = corners[i] - corners[i - 1];
            int parts = Mathf.Max(1, Mathf.CeilToInt(new Vector2(way.x, way.z).magnitude / apart));
            for (int k = 1; k <= parts; k++)
            {
                Vector3 place = corners[i - 1] + way * (k / (float)parts);
                place.y = places[places.Count - 1].y;
                places.Add(floor(place));
            }
        }
        return places;
    }

    static void Soften(NpcGround ground, List<Vector3> places, Predicate<Vector3> stays)
    {
        for (int round = 0; round < Rounds + Smooths; round++)
            for (int i = 1; i < places.Count - 1; i++)
            {
                if (stays(places[i])) continue;
                Vector3 to = Vector3.Lerp(places[i], (places[i - 1] + places[i + 1]) / 2f, 0.5f);
                if (round < Rounds) to += Away(ground, places[i]) * Push;
                if (ground.Stands(to, Narrowest, out Vector3 floor)) places[i] = floor;
            }
    }

    // From every side where there is no floor.
    static Vector3 Away(NpcGround ground, Vector3 at)
    {
        Vector3 away = Vector3.zero;
        for (int i = 0; i < 8; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            foreach ((float far, float much) in Rings) if (!ground.Stands(at + way * far, Edge, out _)) away -= way * much;
        }
        return away;
    }

    // On from the hook the way he came, or as little aside as there is floor for. Close to a wall he stops below it.
    static void GoPast(NpcGround ground, List<Vector3> places)
    {
        Vector3 hook = places[places.Count - 1], came = DragPose.Flat(hook - places[Mathf.Max(0, places.Count - 4)]);
        foreach (float turn in Ends)
        {
            Vector3 end = hook + Quaternion.Euler(0f, turn, 0f) * came * Behind;
            if (!ground.Stands(end, Narrowest, out Vector3 floor) || !ground.Sees(hook, end)) continue;
            places.Add(floor);
            return;
        }
    }

    // What is seen as the floor at this place of a room, up to a step higher or lower.
    public static Vector3 Floor(int room, Vector3 place)
    {
        const float up = 0.4f;
        Transform inside = House.Now.Rooms[room].transform, solid = room == NightRing.Hall ? inside : inside.Find("Solid");
        Vector3 at = inside.TransformPoint(place);
        int count = Physics.RaycastNonAlloc(at + Vector3.up * up, Vector3.down, hits, up * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), best = -1;
        for (int i = 0; i < count; i++)
            if (hits[i].transform.IsChildOf(solid) && hits[i].collider is not CharacterController && hits[i].collider.GetComponentInParent<Door>() == null && (best < 0 || hits[i].point.y > hits[best].point.y)) best = i;
        if (best < 0) return place;
        place.y = inside.InverseTransformPoint(hits[best].point).y;
        if (room == NightRing.Hall && hits[best].normal.y < Flat) place.y = (Mathf.Floor(place.y / Rise + 0.001f) + 1f) * Rise;
        return place;
    }

    // Whoever lies on stairs lies on the edges of the steps.
    static void Rest(List<Vector3> places)
    {
        float[] floor = places.ConvertAll(p => p.y).ToArray(), highest = new float[floor.Length];
        for (int i = 0; i < floor.Length; i++)
        {
            highest[i] = floor[i];
            foreach (int k in Around(i, floor.Length)) highest[i] = Mathf.Max(highest[i], floor[k]);
        }
        for (int i = 0; i < floor.Length; i++)
        {
            float sum = 0f;
            int count = 0;
            foreach (int k in Around(i, floor.Length)) (sum, count) = (sum + highest[k], count + 1);
            places[i] = new Vector3(places[i].x, sum / count, places[i].z);
        }
    }

    static IEnumerable<int> Around(int i, int count)
    {
        for (int k = Mathf.Max(0, i - Rests); k <= Mathf.Min(count - 1, i + Rests); k++) yield return k;
    }

    // Only the places that are needed, because all of it goes over the line.
    static List<Vector3> Thin(List<Vector3> places)
    {
        var kept = new List<Vector3> { places[0] };
        Keep(0, places.Count - 1);
        return kept;

        void Keep(int first, int last)
        {
            Vector3 way = places[last] - places[first];
            int worst = -1;
            float most = Off;
            for (int i = first + 1; i < last; i++)
            {
                Vector3 to = places[i] - places[first];
                float along = way.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(to, way) / way.sqrMagnitude), off = (to - way * along).magnitude;
                if (off > most) (worst, most) = (i, off);
            }
            if (worst < 0)
            {
                kept.Add(places[last]);
                return;
            }
            Keep(first, worst);
            Keep(worst, last);
        }
    }
}
