using System;
using UnityEngine;

// What answers in this room when he is near, found by FeelSetup. Places are those of the room itself.
public class FeelPlaces : MonoBehaviour
{
    [Serializable]
    public struct Fire
    {
        public Flicker Flicker;
        public Vector3 At;
    }

    [Serializable]
    public struct Flame
    {
        public Light Lamp;
        public Vector3 At;
    }

    [Serializable]
    public struct Hanging
    {
        public Transform On;
        public Quaternion Rest;
        public Vector3 At;
        // Degrees to each side at most, and how fast.
        public float Swing, Pace;
        // From a rod against the wall: only away from it.
        public bool IsCloth;
    }

    [Serializable]
    public struct Ringing
    {
        public Vector3 At;
        public bool IsGlass;
    }

    public Fire[] Fires;
    public Flame[] Lamps;
    public Hanging[] Hangs;
    public Ringing[] Rings;
    // At the ceiling where a lamp shines, and how far it is to the floor below.
    public Vector4[] Ceiling;
}
