using System;
using UnityEngine;

// A place in a room. Rooms stand somewhere else on every computer, so the line only ever carries this and never a place in the world.
[Serializable]
public struct RoomSpot
{
    // By number, see Ring; the great hall is 0.
    public int Room;
    public Vector3 At;
    public float Turn;
    public RoomSpot(int room, Vector3 at, float turn = 0f) => (Room, At, Turn) = (room, at, turn);
}
