using System.Collections.Generic;
using UnityEngine;

// How Gerald walks through the castle when he is free: along the ground of a room, and through a door that he first beats open when it is shut. Only runs where it is decided.
public class LordWay
{
    // Metres inside a door where he stands before it, and seconds: how often he looks for the way again, and how long he may stand still on it.
    const float Inside = 1.1f, Again = 0.25f, Still = 1.5f, TurnsFast = 420f;

    readonly IHunterWorld world;
    readonly List<Vector3> way = new List<Vector3>();
    RoomSpot goal, last;
    int corner, exit = -1, entry;
    float across = -1f, untilPlan, beats, still, turnsTo;
    bool hasWay;

    // Seconds that a shut door holds him.
    public float DoorHolds;
    public RoomSpot At;
    // He beats on a door that is shut.
    public bool IsAtDoor { get; private set; }
    // How often he could not go on.
    public int Stuck { get; private set; }

    public LordWay(IHunterWorld world) => this.world = world;

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static float Turn(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

    public void Put(RoomSpot at)
    {
        (At, turnsTo) = (at, at.Turn);
        Stop();
        across = -1f;
    }

    // Also halfway through a door: there he first goes on.
    public void Stop() => (hasWay, IsAtDoor, beats, still) = (false, false, 0f, 0f);

    public void Face(Vector3 place)
    {
        if ((Flat(place - At.At)).sqrMagnitude > 0.01f) turnsTo = Turn(place - At.At);
    }

    // On foot, through the doors; infinite without a way.
    public float Far(RoomSpot to)
    {
        if (to.Room == At.Room) return (to.At - At.At).magnitude;
        List<(int room, int port)> doors = world.Way(At.Room, to.Room);
        if (doors.Count == 0) return float.PositiveInfinity;
        float far = 0f;
        Vector3 at = At.At;
        foreach ((int room, int port) in doors)
        {
            far += (world.Ground(room).Ports[port] - at).magnitude;
            at = world.Ground(world.Behind(room, port, out int own)).Ports[own];
        }
        return far + (to.At - at).magnitude;
    }

    // True when nothing shut is between him and this place, in this room or the next.
    public bool IsOpenTo(int room)
    {
        if (room == At.Room) return true;
        for (int port = 0; port < world.Ground(At.Room).Ports.Length; port++)
            if (world.Behind(At.Room, port, out _) == room && world.IsDoorOpen(At.Room, port)) return true;
        return false;
    }

    public void Rest(float delta)
    {
        // Never in the middle of a doorway.
        if (across >= 0f) Cross(1.5f * delta);
        At.Turn = Mathf.MoveTowardsAngle(At.Turn, turnsTo, TurnsFast * delta);
    }

    // True when he is there, or as near as he can come.
    public bool Go(RoomSpot to, float speed, float delta)
    {
        bool isThere = Walk(to, speed, delta);
        At.Turn = Mathf.MoveTowardsAngle(At.Turn, turnsTo, TurnsFast * delta);
        return isThere;
    }

    bool Walk(RoomSpot to, float speed, float delta)
    {
        if (across >= 0f)
        {
            Cross(speed * delta);
            return false;
        }
        untilPlan -= delta;
        bool isElsewhere = goal.Room != to.Room || (goal.At - to.At).sqrMagnitude > 0.04f;
        if (!hasWay || isElsewhere && untilPlan <= 0f)
        {
            (goal, untilPlan) = (to, Again);
            if (!Plan()) return Fail();
        }
        Follow(speed * delta);
        still = At.Room == last.Room && (At.At - last.At).magnitude < speed * delta * 0.2f && corner < way.Count ? still + delta : 0f;
        last = At;
        if (still > Still) return Fail();
        if (corner < way.Count) return false;
        if (exit < 0) return !isElsewhere;
        return AtDoor(delta);
    }

    bool Fail()
    {
        Stuck++;
        Stop();
        return true;
    }

    bool Plan()
    {
        (corner, exit, hasWay) = (0, -1, false);
        way.Clear();
        NpcGround ground = world.Ground(At.Room);
        Vector3 to = goal.At;
        if (goal.Room != At.Room)
        {
            List<(int room, int port)> doors = world.Way(At.Room, goal.Room);
            if (doors.Count == 0) return false;
            exit = doors[0].port;
            to = ground.Ports[exit] - ground.PortsOut[exit] * Inside;
        }
        else if (!Beside(ground, ref to)) return false;
        return hasWay = ground.Route(At.At, to, way);
    }

    // Somebody on a table: as close as he gets.
    static bool Beside(NpcGround ground, ref Vector3 to)
    {
        Vector3 wanted = to;
        if (ground.Stands(wanted, 0.3f, out to)) return true;
        for (float far = 0.25f; far < 2.6f; far += 0.25f)
            for (int i = 0; i < 12; i++)
                for (float down = 0f; down < 3.5f; down += 0.75f)
                    if (ground.Stands(wanted + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * far + Vector3.down * down, 0.3f, out to)) return true;
        return false;
    }

    void Follow(float left)
    {
        NpcGround ground = world.Ground(At.Room);
        while (corner < way.Count && left > 0f)
        {
            Vector3 to = Flat(way[corner] - At.At);
            float far = to.magnitude;
            if (far > 0.02f) turnsTo = Turn(to);
            if (far > left)
            {
                Vector3 next = At.At + to / far * left;
                At.At = ground.Stands(next, 0f, out Vector3 floor) ? floor : next;
                return;
            }
            left -= far;
            At.At = way[corner++];
        }
    }

    bool AtDoor(float delta)
    {
        turnsTo = Turn(world.Ground(At.Room).PortsOut[exit]);
        IsAtDoor = !world.IsDoorOpen(At.Room, exit);
        if (!IsAtDoor)
        {
            (across, beats) = (0f, 0f);
            return false;
        }
        beats += delta;
        if (beats < DoorHolds) return false;
        world.Open(At.Room, exit);
        beats = 0f;
        return false;
    }

    // Straight through the hole. Halfway he is in the other room.
    void Cross(float step)
    {
        across += step;
        NpcGround ground = world.Ground(At.Room);
        if (exit >= 0)
        {
            Vector3 outwards = ground.PortsOut[exit];
            turnsTo = Turn(outwards);
            At.At = ground.Ports[exit] - outwards * (Inside - across);
            if (across < Inside) return;
            float off = At.Turn - turnsTo;
            (At.Room, exit) = (world.Behind(At.Room, exit, out entry), -1);
            ground = world.Ground(At.Room);
            turnsTo = Turn(-ground.PortsOut[entry]);
            At.Turn = turnsTo + off;
        }
        At.At = ground.Ports[entry] - ground.PortsOut[entry] * Mathf.Min(across - Inside, Inside);
        if (across < Inside * 2f) return;
        ground.Stands(At.At, 0.1f, out At.At);
        (across, hasWay) = (-1f, false);
    }
}
