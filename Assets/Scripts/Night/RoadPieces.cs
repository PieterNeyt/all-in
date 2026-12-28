using System;
using System.Collections.Generic;
using UnityEngine;

public enum PieceKind : byte { Cabinet, Ceiling, Chandelier }

[Serializable]
public class RoadPiece
{
    public PieceKind Kind;
    // Where it stands or hangs, in its room, and which way it falls. And the place on the way where it comes down.
    public RoomSpot At;
    public Vector3 Down;
    // It has a rope for whoever wants to pull it over; the others fall by themselves.
    public bool HasRope;
    public bool HasFallen, HasHit;
}

[Serializable]
public class PiecesState
{
    public List<RoadPiece> All = new List<RoadPiece>();
}

// What stands and hangs along the road back and comes down on him: just after somebody passed, or when somebody pulls. Without anything of a scene. Only runs where it is decided.
// Never on a person, never in the way of anybody: what lies there nobody bumps into.
public class RoadPieces
{
    // Seconds: how long it takes before it is down after somebody pulled, how long after that it still gets him, how long he lies under what fell by itself and under what somebody pulled over, and how long he trips over what lies there.
    public const float Tips = 0.55f;
    const float Still = 0.3f, Alone = 2.8f, Pulled = 5.5f, Trips = 1.6f;
    // Between two that fall by themselves, and how many of those in one chase.
    const float Again = 22f;
    const int Most = 4;
    // Metres: from a doorway, between him and the place, and how far everybody has to be. The first one is a promise, and that he runs into from further away.
    const float FromDoor = 2.3f, Near = 1.5f, FirstNear = 2.4f, Safe = 2.2f, Seen = 15f, UnderRope = 1.9f, OnFloor = 1f;
    // Of the cabinet: to the way from where it stands, and how near the end of the room its back is.
    const float WallNear = 1.2f, WallFar = 2.5f, AtWall = 0.9f;
    public const float RopeReach = 2.6f;

    public readonly PiecesState State;
    // How many fell by themselves and how many somebody pulled over him.
    public int ByItself { get; private set; }
    public int ByHand { get; private set; }

    readonly float[] since = new float[24];
    readonly bool[] hasTripped = new bool[24];
    float untilNext;

    public RoadPieces(PiecesState state) => State = state;

    // Road: the rooms in the order in which they come back through them, and front the place before the great door in the last one. One in every room that falls by itself, and a cabinet with a rope in every other room that has a wall for it.
    public void Lay(IHunterWorld world, List<int> road, RoomSpot front, int seed)
    {
        var chance = new System.Random(seed);
        State.All.Clear();
        (untilNext, ByItself, ByHand) = (0f, 0, 0);
        Array.Clear(since, 0, since.Length);
        Array.Clear(hasTripped, 0, hasTripped.Length);
        bool wantsRope = true;
        for (int i = 1; i < road.Count; i++)
        {
            List<Vector3> way = WayThrough(world, road, front, i);
            if (way.Count == 0) continue;
            int middle = way.Count / 2 + (way.Count > 6 ? chance.Next(-2, 3) : 0);
            State.All.Add(new RoadPiece { Kind = chance.Next(2) == 0 ? PieceKind.Ceiling : PieceKind.Chandelier, At = new RoomSpot(road[i], way[middle], chance.Next(360)), Down = way[middle] });
            if (!wantsRope || !FindWall(world, road[i], way, way[middle], chance, out RoadPiece cabinet))
            {
                wantsRope = true;
                continue;
            }
            State.All.Add(cabinet);
            wantsRope = false;
        }
    }

    // Every half metre between the two doors, away from both.
    static List<Vector3> WayThrough(IHunterWorld world, List<int> road, RoomSpot front, int i)
    {
        var way = new List<Vector3>();
        NpcGround ground = world.Ground(road[i]);
        int into = PortTo(world, road[i], road[i - 1]), on = i + 1 < road.Count ? PortTo(world, road[i], road[i + 1]) : -1;
        if (into < 0) return way;
        Vector3 from = ground.Ports[into] - ground.PortsOut[into] * 1.1f, to = on < 0 ? front.At : ground.Ports[on] - ground.PortsOut[on] * 1.1f;
        var corners = new List<Vector3>();
        if (!ground.Route(from, to, corners)) return way;
        Vector3 at = from;
        foreach (Vector3 corner in corners)
        {
            float far = (corner - at).magnitude;
            for (float d = 0f; d < far; d += 0.5f)
            {
                Vector3 place = Vector3.Lerp(at, corner, d / far);
                if (!Array.Exists(ground.Ports, p => (p - place).magnitude < FromDoor) && ground.Stands(place, 0.3f, out Vector3 floor)) way.Add(floor);
            }
            at = corner;
        }
        return way;
    }

    static int PortTo(IHunterWorld world, int room, int next)
    {
        for (int port = 0; port < world.Ground(room).Ports.Length; port++) if (world.Behind(room, port, out _) == next) return port;
        return -1;
    }

    // Against the end of the room, so near the way that it falls across it, and with room to walk between.
    static bool FindWall(IHunterWorld world, int room, List<Vector3> way, Vector3 other, System.Random chance, out RoadPiece cabinet)
    {
        NpcGround ground = world.Ground(room);
        world.Size(room, out Vector3 low, out Vector3 high);
        cabinet = null;
        int first = chance.Next(way.Count);
        for (int k = 0; k < way.Count; k++)
        {
            Vector3 on = way[(first + k) % way.Count];
            if ((on - other).magnitude < 2f) continue;
            for (int side = 0; side < 4; side++)
            {
                Vector3 aside = Quaternion.Euler(0f, side * 90f, 0f) * Vector3.forward, across = new Vector3(aside.z, 0f, -aside.x);
                float far = 0f;
                while (far < WallFar + 0.2f && ground.Stands(on + aside * (far + 0.1f), 0f, out _)) far += 0.1f;
                Vector3 back = on + aside * far;
                float end = side switch { 0 => high.z - back.z, 1 => high.x - back.x, 2 => back.z - low.z, _ => back.x - low.x };
                if (far < WallNear || far > WallFar || end > AtWall) continue;
                Vector3 foot = back - aside * 0.35f;
                if (!ground.Stands(foot + across * 0.6f, 0f, out _) || !ground.Stands(foot - across * 0.6f, 0f, out _) || Array.Exists(ground.Ports, p => (p - foot).magnitude < FromDoor)) continue;
                cabinet = new RoadPiece { Kind = PieceKind.Cabinet, HasRope = true, At = new RoomSpot(room, foot, Mathf.Atan2(-aside.x, -aside.z) * Mathf.Rad2Deg), Down = on };
                return true;
            }
        }
        return false;
    }

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // Somebody pulls the rope. False when he is too far away or it lies there already.
    public bool Pull(int which, RoomSpot who)
    {
        if (which < 0 || which >= State.All.Count) return false;
        RoadPiece one = State.All[which];
        if (!one.HasRope || one.HasFallen || who.Room != one.At.Room || Flat(who.At, one.At.At) > RopeReach) return false;
        (one.HasFallen, since[which]) = (true, 0f);
        return true;
    }

    // True when something fell or hit him.
    public bool Step(float delta, LordRules him, LordPrey[] people, RoomSpot bomb)
    {
        untilNext -= delta;
        bool isNew = false;
        RoomSpot at = him.State.At;
        for (int i = 0; i < State.All.Count; i++)
        {
            RoadPiece one = State.All[i];
            if (one.HasFallen) since[i] += delta;
            if (one.At.Room != at.Room || Mathf.Abs(one.Down.y - at.At.y) > 1f) continue;
            float far = Flat(at.At, one.Down);
            var down = new RoomSpot(one.At.Room, one.Down, one.At.Turn);
            if (one.HasRope)
            {
                if (!one.HasFallen || one.HasHit) continue;
                bool isFalling = since[i] > Tips * 0.6f && since[i] < Tips + Still;
                if (isFalling && far < UnderRope && him.Pin(down, Pulled)) (one.HasHit, isNew, ByHand) = (true, true, ByHand + 1);
                else if (since[i] > Tips + Still && !hasTripped[i] && far < OnFloor && him.State.Mood == LordMood.Hunts) hasTripped[i] = him.Pin(down, Trips);
                continue;
            }
            if (one.HasFallen || untilNext > 0f || ByItself >= Most || him.State.Mood != LordMood.Hunts || far > (ByItself == 0 ? FirstNear : Near) || !IsSafe(one, people, bomb) || !him.Pin(down, Alone)) continue;
            (one.HasFallen, one.HasHit, since[i], untilNext, isNew) = (true, true, 0f, Again, true);
            ByItself++;
        }
        return isNew;
    }

    // Nobody under it, not the bomb either, and somebody near enough to see it.
    static bool IsSafe(RoadPiece one, LordPrey[] people, RoomSpot bomb)
    {
        if (bomb.Room == one.At.Room && Flat(bomb.At, one.Down) < Safe) return false;
        bool isSeen = false;
        foreach (LordPrey who in people)
        {
            if (!who.IsLoose || who.At.Room != one.At.Room) continue;
            float far = Flat(who.At.At, one.Down);
            if (far < Safe) return false;
            isSeen |= far < Seen;
        }
        return isSeen;
    }
}
