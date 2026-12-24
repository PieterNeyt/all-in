using UnityEngine;

// The plan of a tiny room, seen by whoever walks in: the origin lies on the floor in the middle of its doorway, on the face of the wall it is in.
// Its x goes to the right and its z into the wall. Beyond Wall the tiny room itself begins.
public class TinyRoom
{
    // A finished model that is melted into the room. Lod counts from the finest shape.
    public struct Prop
    {
        public string Model;
        public Vector3 At;
        public float Turn, Size;
        public int Lod;
        // Only this part of it. Null: all of it.
        public string Part;
    }

    public struct Line
    {
        public string Words;
        public Vector3 At;
        public float Turn, Size, Wide;
        public Written.Hand By;
    }

    public string Name, Room, Prompt = "Open the small door", Hum = "";
    // In the room of the castle: the way its z points is an angle around y.
    public Vector3 At;
    public float Yaw;
    public float Half, High, Wall, Leaf, X0, X1, Z1, Top;
    // On which side the leaf hangs, how far it opens and how long that takes.
    public float Hinge = -1f, Opens = 88f, Takes = 0.7f;
    public Floor Floor = Floor.Stone;
    public Vector3 Lamp;
    public Color Light = new Color(1f, 0.66f, 0.36f);
    public float Power = 1.6f, Reach = 4f;
    public Prop[] Props = new Prop[0];
    public Line[] Lines = new Line[0];
    // What somebody bumps into, besides the walls.
    public Bounds[] Solids = new Bounds[0];

    public string Model => "Tiny " + Name.ToLowerInvariant();
    public Bounds Doorway => Box(-Half, Half, 0f, High, -0.6f, Wall + 0.02f);
    public Bounds Inside => Box(X0, X1, 0f, Top, Wall, Z1);

    public static Bounds Box(float x0, float x1, float y0, float y1, float z0, float z1) =>
        new Bounds(new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0));

    // Floor, ceiling, walls and doorway: each room is solid by itself, whatever stands around it.
    public Bounds[] Shell()
    {
        const float thick = 0.2f;
        return new[]
        {
            Box(X0 - thick, X1 + thick, -thick, 0f, 0f, Z1 + thick), Box(X0 - thick, X1 + thick, Top, Top + thick, Wall, Z1 + thick),
            Box(X0 - thick, X0, 0f, Top, Wall, Z1 + thick), Box(X1, X1 + thick, 0f, Top, Wall, Z1 + thick), Box(X0, X1, 0f, Top, Z1, Z1 + thick),
            Box(X0 - thick, -Half, 0f, Top, 0f, Wall), Box(Half, X1 + thick, 0f, Top, 0f, Wall), Box(-Half, Half, High, Mathf.Max(Top, High + thick), 0f, Wall),
        };
    }
}
