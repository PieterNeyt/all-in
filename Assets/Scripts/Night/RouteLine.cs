using System.Collections.Generic;
using UnityEngine;

// The way on foot from one place to another through the doors of this night, as places on the floor so many metres apart, each turned to the next one.
public static class RouteLine
{
    const float BeforeDoor = 0.6f;

    // Empty when there is no way.
    public static List<RoomSpot> Between(RoomSpot from, RoomSpot to, float apart)
    {
        var line = new List<RoomSpot>();
        List<(int room, int port)> doors = House.Now.Way(from.Room, to.Room);
        if (from.Room != to.Room && doors.Count == 0) return line;
        Vector3 at = from.At;
        foreach ((int room, int port) in doors)
        {
            RoomSpot door = House.Now.PortOf(room, port);
            Walk(line, room, at, Inside(door), door.At, apart);
            int behind = House.Now.Behind(room, port, out int own);
            at = House.Now.PortOf(behind, own).At;
        }
        Walk(line, to.Room, at, to.At, to.At, apart);
        return line;
    }

    public static Vector3 Inside(RoomSpot door, float far = BeforeDoor) => door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * far;

    static void Walk(List<RoomSpot> line, int room, Vector3 from, Vector3 to, Vector3 end, float apart)
    {
        NpcGround ground = House.Now.Ground(room);
        var corners = new List<Vector3>();
        if (!ground.Route(from, to, corners)) corners.Add(to);
        corners.Add(end);
        float until = 0f;
        foreach (Vector3 corner in corners)
        {
            Vector3 way = corner - from;
            float turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            for (; until < way.magnitude; until += apart)
            {
                Vector3 place = from + way.normalized * until;
                line.Add(new RoomSpot(room, ground.Stands(place, 0f, out Vector3 floor) ? floor : place, turn));
            }
            until -= way.magnitude;
            from = corner;
        }
    }
}
