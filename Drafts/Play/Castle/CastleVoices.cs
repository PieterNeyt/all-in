using System;
using UnityEngine;

// Puts every voice where it comes from, on both computers: a vent of the room you are in, the head of the host, or a crack.
[DefaultExecutionOrder(15)]
public class CastleVoices : MonoBehaviour
{
    [Serializable]
    public class RoomVents
    {
        public Transform[] Vents;
    }

    // From this hour on they are further away.
    const int Further = 21;

    public Moving Castle;
    public Evening Story;
    // By number, as in Moving.
    public RoomVents[] Rooms;
    public Transform Host, Bro, Tourist, Guest, HostHead;
    public Transform Viewer;

    // After HostActor has put the host in his place, and before the sound is mixed.
    void LateUpdate()
    {
        CastleState now = Castle.State;
        bool isLate = now.Struck >= Further;
        Transform near = Vent(now.Room, false), far = Vent(now.Room, true);
        Vector3 friends = now.Mouth == Mouth.Door ? BehindDoor(now) : now.Mouth == Mouth.Far || isLate ? In(far) : In(near);
        (Bro.position, Tourist.position) = (friends, friends);
        Guest.position = Castle.Nook.Mouth.position;
        Host.position = Story.State.IsHostHere ? HostHead.position : NookRoom.IsPeep(now.Nook) ? Castle.Nook.Mouth.position : In(near);
    }

    Vector3 BehindDoor(CastleState now)
    {
        Transform port = Castle.PortOf(now.Room, CastleRules.ToHall);
        return port.position + Vector3.up * 1.5f;
    }

    // In front of the bars, because a wall would make it dull.
    static Vector3 In(Transform vent) => vent.position + vent.forward * 0.3f;

    Transform Vent(int room, bool isFar)
    {
        Transform best = null;
        float most = 0f;
        foreach (Transform vent in Rooms[room].Vents)
        {
            float off = (vent.position - Viewer.position).sqrMagnitude;
            if (best != null && (isFar ? off <= most : off >= most)) continue;
            (best, most) = (vent, off);
        }
        return best;
    }
}
