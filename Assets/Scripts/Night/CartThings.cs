using System;
using UnityEngine;

// Everything that is seen in the rooms and that her cart would go through, looked up in the editor: what is solid there is often smaller than how it looks. Made by CartThingsMake.
public class CartThings : ScriptableObject
{
    // One floor with doors on it, in places of its room. A bit for every cell that something stands in.
    [Serializable]
    public class Floor
    {
        public int Room, Wide, Deep;
        public float High, Left, Back;
        public byte[] Bits;

        public bool this[int cell]
        {
            get => (Bits[cell >> 3] >> (cell & 7) & 1) != 0;
            set => Bits[cell >> 3] = (byte)(value ? Bits[cell >> 3] | 1 << (cell & 7) : Bits[cell >> 3] & ~(1 << (cell & 7)));
        }
    }

    // The cart half through a doorway, with this end of it out of the room: before which ends of which doorways it can come from there, a bit for every one. None: it does not even stand there.
    [Serializable]
    public class Way
    {
        public int Room, End, Ends;
    }

    // A place where she can begin, as if she came from that end.
    [Serializable]
    public class Start
    {
        public int Room, End, Heading;
        public Vector3 At;
    }

    [Serializable]
    public class Door
    {
        public CartPort[] Ports = Array.Empty<CartPort>();
    }

    public Floor[] Floors;
    // By room.
    public Door[] Doors;
    public Way[] Ways;
    public Start[] Starts;

    // Which end is out of the room: she herself, or the front of the cart.
    public static int EndOf(int port, bool isHerOut) => port * 2 + (isHerOut ? 0 : 1);
}
