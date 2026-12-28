using System.Collections.Generic;
using UnityEngine;

// What more than one task needs.
public static class ChoreKit
{
    // Out of the picture of whoever plays here.
    public static bool IsUnseen(Vector3 place, float half = 64f)
    {
        Transform eye = Crew.Now.View.transform;
        return Vector3.Angle(eye.forward, place - eye.position) > half;
    }

    // Nobody who walks in this room looks that way. From where they say that they are: their bodies do not stand here when this room does not.
    public static bool IsUnseenByAll(int room, Vector3 place)
    {
        foreach (int body in Crew.Now.Playing)
        {
            if (Crew.Now.IsGone(body) || Crew.Now.At(body).Room != room) continue;
            if (OffView(body, room, place) < 64f) return false;
        }
        return true;
    }

    // Degrees from the middle of what somebody in this room sees.
    public static float OffView(int body, int room, Vector3 place)
    {
        BodyState state = RoomBody.InWorld(Crew.Now.StateOf(body), room);
        Vector3 eye = state.Place + Vector3.up * Crew.Now.Bodies[body].EyeHeight;
        return Vector3.Angle(Quaternion.Euler(-state.Up, state.Turn, 0f) * Vector3.forward, place - eye);
    }

    public static float Near(float speed, float delta) => 1f - Mathf.Exp(-speed * delta);

    static readonly List<Vector3> way = new List<Vector3>();

    // Where it is decided: one step of a thing that walks through a room by itself, around whatever stands there. In places of the room.
    public static Vector3 Walk(int room, Vector3 at, Vector3 to, float step)
    {
        way.Clear();
        return House.Now.Ground(room).Route(at, to, way) ? Vector3.MoveTowards(at, way[0], step) : at;
    }
}
