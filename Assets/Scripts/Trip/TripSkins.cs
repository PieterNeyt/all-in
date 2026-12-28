using System;
using UnityEngine;

// What balloons, paper and zipper are made of. In Resources/Trip/Skins, made by TripSkinsMaker. By number of the Speaker.
public class TripSkins : ScriptableObject
{
    // The head as a balloon. Shape 0 swells it, 1 opens the mouth, 2 opens it swollen. Patch: to which shred a point belongs.
    [Serializable]
    public struct Head
    {
        public Mesh Mesh;
        public int[] Patch;
        public Vector3[] Middles;
    }

    // A place on the card, feet at the origin, around which this flap turns.
    [Serializable]
    public struct Flap
    {
        public string Name;
        public int Parent;
        public Vector3 Hinge;
    }

    // Bone n of the mesh is flap n.
    [Serializable]
    public struct Card
    {
        public Mesh Mesh;
        public Flap[] Flaps;
        // Of the last piece of each of the eight legs.
        public Vector3[] Tips;
        public float Tall;
    }

    // Trunk and head as one coat that is open at the back. Bones: trunk, head, and then for every row from top to bottom left hinge, left edge, right hinge, right edge.
    [Serializable]
    public struct Suit
    {
        public Mesh Mesh;
        public Vector3[] Bones;
        public int HeadRows, HeadTeeth;
        // From the crown to the belt, where the zipper lies, and which way its outside points.
        public Vector3[] Seam, Out;
    }

    public GameObject[] Friends;
    public Head[] Heads;
    public Card[] Cards;
    public Suit[] Suits;
    public Mesh Knot, Cord, Tooth, Slider, Tab;
    public Material Clay;

    static TripSkins now;
    public static TripSkins Now => now != null ? now : now = Resources.Load<TripSkins>("Trip/Skins");
}
