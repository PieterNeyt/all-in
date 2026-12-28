using System;
using UnityEngine;

// Where small life can be in this room, found by LifeSetup. Everything in places of the room itself.
public class LifePlaces : MonoBehaviour
{
    // Metres between two points of the line.
    public const float Step = 0.08f;

    [Serializable]
    public struct Hole
    {
        // On the floor against the wall; In points into the wall.
        public Vector3 Mouth, In;
        // The nearest point of the line.
        public int At;
    }

    // Straight over the open floor, from one point of the line to another.
    [Serializable]
    public struct Crossing { public int From, To; }

    [Serializable]
    public struct Flame
    {
        public Light Lamp;
        // The middle of the open air beside it, and how far that goes.
        public Vector3 Middle;
        public float Wide;
    }

    // A place at the ceiling with nothing below it.
    [Serializable]
    public struct Drop
    {
        public Vector3 Top;
        public float Length;
    }

    // Around the room, along the walls and whatever stands against them, with the open floor on the left. In millimetres: x, y, z.
    public short[] Line;
    public Hole[] Holes;
    public Crossing[] Crossings;
    public Flame[] Flames;
    public Drop[] Drops;
    public int Rats;

    public Vector3[] Points()
    {
        var points = new Vector3[Line.Length / 3];
        for (int i = 0; i < points.Length; i++) points[i] = new Vector3(Line[i * 3], Line[i * 3 + 1], Line[i * 3 + 2]) / 1000f;
        return points;
    }
}
