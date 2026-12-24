using System.Collections.Generic;
using UnityEngine;

// Owner: castle. The castle as this computer has placed it around whoever plays here.
public class House : MonoBehaviour
{
    public static House Now { get; private set; }

    // By number; null where there is none.
    public Room[] Rooms;

    // The room of this computer's own player.
    public int Here => throw new System.NotImplementedException();
    public Vector3 World(RoomSpot spot) => throw new System.NotImplementedException();
    // Of a place in the world of this computer.
    public RoomSpot SpotOf(Vector3 place, float turn = 0f) => throw new System.NotImplementedException();
    // Whether what is in that room can be drawn and heard straight on this computer now.
    public bool IsPlaced(int room) => throw new System.NotImplementedException();

    // The same on every computer: they follow from Night.Now.State.Order and the doors.
    public static int Ports(int room) => throw new System.NotImplementedException();
    // -1 when that door leads nowhere.
    public int Behind(int room, int port, out int behindPort) => throw new System.NotImplementedException();
    public bool IsDoorOpen(int room, int port) => throw new System.NotImplementedException();
    // The doors one after the other; empty when there is no way. Locked ones do not count.
    public List<(int room, int port)> Way(int from, int to) => throw new System.NotImplementedException();
    // On the floor in the doorway, seen from this room.
    public RoomSpot PortOf(int room, int port) => throw new System.NotImplementedException();
    // Where one can walk inside a room, in places of the room itself.
    public NpcGround Ground(int room) => throw new System.NotImplementedException();
    // Only where it is decided. The hunter uses it as well.
    public void Open(int room, int port, bool isOpen) => throw new System.NotImplementedException();
}
