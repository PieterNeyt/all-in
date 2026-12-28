using System;
using UnityEngine;

// What is left of somebody who bursts. In Resources/Trip/Gore, made by TripGoreMaker. By number of the Speaker.
[PreferBinarySerialization]
public class TripGore : ScriptableObject
{
    // Trunk and head in shreds, and the blood that sticks to them. Bone n of both is shred n; Middles are in the friend, feet at the origin.
    [Serializable]
    public struct Body
    {
        public Mesh Cloth, Wet;
        public Vector3[] Middles;
    }

    public Body[] Bodies;
    // Drop: its tail along +y. Pool and Splat lie on the floor, Runs come down a wall from the origin.
    public Mesh Drop, Pool, Splat, Runs;
    public Material Blood;

    static TripGore now;
    public static TripGore Now => now != null ? now : now = Resources.Load<TripGore>("Trip/Gore");
}
