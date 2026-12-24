using System;
using UnityEngine;

// What the castle has to know about a room besides its model. All in the room itself: origin on the floor in the middle.
public class RoomPlan
{
    // Every way through has the same size, so that every room fits against every other. Walls leave a hole of this size at a port.
    public const float HoleWide = 3f, HoleHigh = 3.8f, WallThick = 0.5f;

    // On the floor, in the middle of the hole, on the outer face of the wall. The turn points out of the room.
    public readonly struct Port
    {
        public readonly string Name;
        public readonly Vector3 At;
        public readonly float Turn;
        public Port(string name, Vector3 at, float turn) => (Name, At, Turn) = (name, at, turn);
    }

    public readonly struct Box
    {
        public readonly string Name;
        public readonly Vector3 Middle, Size, Turn;
        public Box(string name, Vector3 middle, Vector3 size, Vector3 turn = default) => (Name, Middle, Size, Turn) = (name, middle, size, turn);
    }

    public readonly struct Lamp
    {
        public readonly string Name, Color;
        public readonly Vector3 At;
        public readonly float Range, Power;
        public readonly bool HasShadow;
        // Degrees, and where it points. Without them it shines all around, which costs six times the shadow.
        public readonly float Wide;
        public readonly Vector3 To;
        public Lamp(string name, string color, Vector3 at, float range, float power, bool hasShadow = false, float wide = 0f, Vector3 to = default) => (Name, Color, At, Range, Power, HasShadow, Wide, To) = (name, color, at, range, power, hasShadow, wide, to);
    }

    // A place with a meaning for the game: where something stands, hides or can be used.
    public readonly struct Spot
    {
        public readonly string Name;
        public readonly Vector3 At;
        public readonly float Turn;
        public Spot(string name, Vector3 at, float turn = 0f) => (Name, At, Turn) = (name, at, turn);
    }

    public string Name;
    public Vector3 Size;
    public Port[] Ports = Array.Empty<Port>();
    public Box[] Solid = Array.Empty<Box>();
    public Lamp[] Lamps = Array.Empty<Lamp>();
    public Spot[] Spots = Array.Empty<Spot>();
    // Loose things that stand in it: prefab name and place.
    public Spot[] Things = Array.Empty<Spot>();
}
