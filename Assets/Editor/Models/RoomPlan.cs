using System;
using System.Linq;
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
        // Hangs with its feet up.
        public readonly bool IsOver;
        public Spot(string name, Vector3 at, float turn = 0f, bool isOver = false) => (Name, At, Turn, IsOver) = (name, at, turn, isOver);
    }

    // Where loot can lie: its underside stands at At. A lid is a part of a thing or of the shell, by name: the one of that name nearest to At.
    public readonly struct Loot
    {
        public readonly int Number;
        public readonly StashKind Kind;
        public readonly global::Size Most;
        public readonly Vector3 At, OpenTurn, OpenShift;
        public readonly float Turn, Heard;
        public readonly string Lid;
        public readonly bool IsDrawer;

        public Loot(int number, StashKind kind, global::Size most, Vector3 at, float turn = 0f) : this(number, kind, most, at, turn, null, default, default, 0f, false) { }

        Loot(int number, StashKind kind, global::Size most, Vector3 at, float turn, string lid, Vector3 openTurn, Vector3 openShift, float heard, bool isDrawer)
        {
            (Number, Kind, Most, At, Turn, Lid, OpenTurn, OpenShift, Heard, IsDrawer) = (number, kind, most, at, turn, lid, openTurn, openShift, heard, isDrawer);
        }

        // Heard: how many metres it carries when it opens.
        public Loot Below(string lid, Vector3 openTurn, Vector3 openShift = default, float heard = 0f) => new Loot(Number, Kind, Most, At, Turn, lid, openTurn, openShift, heard, false);
        public Loot Moved(Vector3 at, float turn) => new Loot(Number, Kind, Most, at, turn, Lid, OpenTurn, OpenShift, Heard, IsDrawer);
        public Loot InDrawer(string lid, float pull, float heard) => new Loot(Number, Kind, Most, At, Turn, lid, default, Vector3.forward * pull, heard, true);
    }

    // Where somebody hides: At is where the feet stand, the turn looks out. The leaf is found like a lid. Only a cupboard has a leaf.
    public readonly struct Hide
    {
        public readonly HideKind Kind;
        public readonly Vector3 At;
        public readonly float Turn;
        public readonly string Leaf;
        public Hide(HideKind kind, Vector3 at, float turn, string leaf = null) => (Kind, At, Turn, Leaf) = (kind, at, turn, leaf);
    }

    // A floor that is heard Reach metres away, but not below somebody who crouches. At is the middle.
    public readonly struct Loud
    {
        public readonly Vector3 At, Size;
        public readonly float Reach;
        public Loud(Vector3 at, Vector3 size, float reach) => (At, Size, Reach) = (at, size, reach);
    }

    // A piece of furniture with everything that belongs to it, see Hideouts.
    public class Piece
    {
        public Spot[] Things = Array.Empty<Spot>();
        public Box[] Solid = Array.Empty<Box>();
        public Loot[] Loots = Array.Empty<Loot>();
        public Hide[] Hides = Array.Empty<Hide>();
    }

    public RoomPlan With(params Piece[] pieces)
    {
        foreach (Piece piece in pieces)
        {
            Things = Things.Concat(piece.Things).ToArray();
            Solid = Solid.Concat(piece.Solid).ToArray();
            Loots = Loots.Concat(piece.Loots).ToArray();
            Hides = Hides.Concat(piece.Hides).ToArray();
        }
        return this;
    }

    public Loot[] Loots = Array.Empty<Loot>();
    public Hide[] Hides = Array.Empty<Hide>();
    public Loud[] Louds = Array.Empty<Loud>();

    public string Name;
    public Vector3 Size;
    // Of its floor, for a room that goes on further to one side.
    public Vector3 Middle;
    public Port[] Ports = Array.Empty<Port>();
    public Box[] Solid = Array.Empty<Box>();
    public Lamp[] Lamps = Array.Empty<Lamp>();
    public Spot[] Spots = Array.Empty<Spot>();
    // Loose things that stand in it: prefab name and place.
    public Spot[] Things = Array.Empty<Spot>();
}
