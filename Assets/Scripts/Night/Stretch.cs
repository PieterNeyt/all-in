using System.Collections.Generic;
using UnityEngine;

// How far it is from one place to another on foot, through the doors.
public static class Stretch
{
    public static float Between(RoomSpot from, RoomSpot to)
    {
        if (from.Room == to.Room) return Vector3.Distance(from.At, to.At);
        List<(int room, int port)> way = House.Now.Way(from.Room, to.Room);
        if (way.Count == 0) return float.PositiveInfinity;
        float far = 0f;
        Vector3 at = from.At;
        foreach ((int room, int port) in way)
        {
            far += Vector3.Distance(at, House.Now.PortOf(room, port).At);
            int behind = House.Now.Behind(room, port, out int own);
            at = House.Now.PortOf(behind, own).At;
        }
        return far + Vector3.Distance(at, to.At);
    }
}
