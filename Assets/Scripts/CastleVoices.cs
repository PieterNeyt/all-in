using System;
using UnityEngine;

// Puts every voice where it comes from, on both computers: the head of the host, a vent of the room you are in, or a crack.
[DefaultExecutionOrder(15)]
public class CastleVoices : MonoBehaviour
{
    [Serializable]
    public class RoomVents
    {
        public Transform[] Vents;
    }


    public Moving Castle;
    public Evening Story;
    // By number, as in Moving.
    public RoomVents[] Rooms;
    public Transform Host, Guest, HostHead;
    public Transform Viewer;

    // After HostActor has put the host in his place, and before the sound is mixed.
    void LateUpdate()
    {
        CastleState now = Castle.State;

        Guest.position = Castle.Nook.Mouth.position;
        Host.position = Story.State.IsHostHere ? HostHead.position : NookRoom.IsPeep(now.Nook) ? Castle.Nook.Mouth.position : In(Vent(now.Room));
    }

    // In front of the bars, because a wall would make it dull.
    static Vector3 In(Transform vent) => vent.position + vent.forward * 0.3f;

    Transform Vent(int room)
    {
        Transform best = null;
        float closest = float.MaxValue;
        foreach (Transform vent in Rooms[room].Vents)
        {
            float off = (vent.position - Viewer.position).sqrMagnitude;
            if (off < closest) (best, closest) = (vent, off);
        }
        return best;
    }
}
