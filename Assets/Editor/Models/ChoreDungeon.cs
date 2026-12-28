using System.Linq;
using UnityEngine;
using static ChoreParts;
using static Stonework;

// For the task of the dungeon corridor: four levers with a sign, and the signs behind the grate.
public static class ChoreDungeon
{
    public static string Lever(int i) => $"Chore cell lever {i}";
    public static string Tablet(int i) => $"Chore cell tablet {i}";
    static readonly Paint Plate = Paint.Of("#3b2f28", 0.3f, 0.4f).With(Pattern.Metal, "#1a1310", 2f), Bone = Paint.Of("#b9ad92", 0.12f), Grip = Paint.Of("#4a2c1a", 0.2f).With(Pattern.Wood, "#1c100a", 1f);

    public static GameObject[] All() => Enumerable.Range(0, CellLevers.Many).SelectMany(i => new[] { LeverModel(i), TabletModel(i) }).ToArray();

    // Its origin on the wall, that looks to +z. The arm turns around its own origin and points up.
    static GameObject LeverModel(int i)
    {
        Seed(1700 + i);
        var model = new Model(Lever(i));
        var s = new Sculpt();
        s.Box(Plate, V(0f, 0f, 0.01f), V(0.1f, 0.2f, 0.01f), 0.004f);
        foreach (float x in Sides) foreach (float y in Sides) Ironwork.Rivet(s, Iron, V(x * 0.084f, y * 0.182f, 0.02f), Vector3.forward, 0.009f);
        s.Box(Paint.Of("#070606", 0.05f), V(0f, -0.03f, 0.0205f), V(0.014f, 0.13f, 0.001f), 0f);
        ChoreBrews.Sign(s, Bone, new WallFace(V(0f, 0.31f, 0.012f), Vector3.right, Vector3.forward), 0f, 0f, 0.012f, 0.055f, i, 0.008f);
        s.Box(Plate, V(0f, 0.31f, 0.008f), V(0.085f, 0.085f, 0.008f), 0.004f);
        model.Part("Plate", null, Vector3.zero, s);
        Transform hinge = model.Joint("Arm", null, V(0f, -0.03f, 0.035f));
        var arm = new Sculpt();
        arm.Lathe(Iron, V(-0.03f, 0f, 0f), Vector3.right, 12, H(0f, 0f), H(0.024f, 0f), H(0.024f, 0.06f), H(0f, 0.06f));
        arm.Tube(Iron, new[] { Vector3.zero, V(0f, 0.08f, 0.03f), V(0f, 0.15f, 0.035f) }, _ => 0.0095f, 8);
        arm.Lathe(Grip, V(0f, 0.14f, 0.035f), Vector3.up, 12, H(0f, 0f), H(0.016f, 0.004f), H(0.02f, 0.05f), H(0.016f, 0.09f), H(0f, 0.1f));
        model.Part("Bar", hinge, Vector3.zero, arm);
        return model.Save();
    }

    // A plate on two short chains. Small: it is read from close by only.
    static GameObject TabletModel(int i)
    {
        Seed(1710 + i);
        var model = new Model(Tablet(i));
        var s = new Sculpt();
        s.Box(Plate.Times(0.8f), Vector3.zero, V(0.062f, 0.062f, 0.005f), 0.003f);
        ChoreBrews.Sign(s, Bone, new WallFace(V(0f, 0f, 0.005f), Vector3.right, Vector3.forward), 0f, 0f, 0.002f, 0.036f, i, 0.0045f);
        foreach (float side in Sides) s.Tube(Iron, new[] { V(side * 0.05f, 0.06f, 0f), V(side * 0.052f, 0.4f, 0f) }, _ => 0.003f, 5);
        model.Part("Tablet", null, Vector3.zero, s);
        return model.Save();
    }
}
