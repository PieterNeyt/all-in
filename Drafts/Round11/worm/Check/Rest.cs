// The few things of the game that the demon touches and that are too large to take along.
using System.Collections.Generic;
using UnityEngine;

public enum HunterMood : byte { Away, Stares, Wanders, Listens, Hunts, Searches, Waits, Drags }
public enum Speaker { Driver, Nerd, Tourist, Bro, Host }
public class Walk { public float Speed, Stride, TurnsAround; public float Gone(float at) => 0f; public Vector3 At(float gone) => default; }
public static class Plan { public static Vector3 Tread(Vector3 p) => p; public static float Slope(float z) => 0f; public static float OnStairs(float z) => 0f; public static float Over(float z) => 0f; }
#if AFTER
public class DemonLook : MonoBehaviour { public Walker Walker; public DemonPart[] Parts; public DemonJoint[] Joints; public Transform Chest, Neck, Hat; public Transform[] Eyes; public Light Lamp, Sheen; public int Mouth; public DemonPart Flesh; public DemonSlime Slime; public DemonSplash Splash; public DemonDrops Drops; public DemonTurn.Things Turn; public const uint Own = 2, Unlit = 4; public MeshRenderer Shade; }
#else
public class DemonLook : MonoBehaviour { public Walker Walker; public DemonPart[] Parts; public DemonJoint[] Joints; public Transform Chest, Neck, Hat; public Transform[] Eyes; public Light Lamp, Sheen; }
#endif
public class BackwardHands : MonoBehaviour { public Transform Hours, Minutes; }
public static class Gait
{
    public static void Hinge(Walker.Limb limb, Vector3 axis)
    {
        Vector3 upper = limb.Lower.position - limb.Upper.position, lower = limb.End.position - limb.Lower.position;
        limb.Upper.rotation = Quaternion.LookRotation(Vector3.Cross(upper, axis), -upper);
        limb.Lower.rotation = Quaternion.LookRotation(Vector3.Cross(lower, axis), -lower);
    }
}
public static class More
{
    public static Transform Find(this Transform t, string name) => System.Linq.Enumerable.FirstOrDefault(t.children, c => c.name == name);
    public static Vector3 Scale(this Transform t) => t.parent == null ? t.localScale : Vector3.Scale(t.localScale, t.parent.Scale());
}
// The demon is not made lighter; of a friend it makes no difference here.
public class Slim
{
    readonly int[] all;
    public Slim(Vector3[][] points, Vector3[] normals, Vector4[][] rest, List<int> triangles) => all = triangles.ToArray();
    public static float Fine(float size) => 0f;
    public static float Budget(float size) => 0f;
    public static Vector3[] Soften(Vector3[] points, Vector3[] normals, List<int> triangles) => normals;
    public void To(float fine, int budget = 0) { }
    public int[] Triangles() => all;
    public static void Levels(Mesh mesh, float worth = 1f, Vector3[][] poses = null) { }
}
