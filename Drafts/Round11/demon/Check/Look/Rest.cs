// The few things of the game that the demon touches and that are too large to take along.
using System.Collections.Generic;
using UnityEngine;

public enum HunterMood : byte { Away, Stares, Wanders, Listens, Hunts, Searches, Waits, Drags }
public enum Speaker { Host, Friend }
public class Walk { public float Speed, Stride, TurnsAround; public float Gone(float at) => 0f; public Vector3 At(float gone) => default; }
public static class Plan { public static Vector3 Tread(Vector3 p) => p; public static float Slope(float z) => 0f; public static float OnStairs(float z) => 0f; public static float Over(float z) => 0f; }
public class DemonLook : MonoBehaviour { public Walker Walker; public DemonPart[] Parts; public DemonJoint[] Joints; public Transform Chest, Neck, Hat; public Transform[] Eyes; public Light Lamp; }
