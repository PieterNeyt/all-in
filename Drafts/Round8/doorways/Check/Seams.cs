using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

public partial class TornSeam : MonoBehaviour { public Transform Loose, Dust; }

// The torn doorways in a piece of a room: shut, and open with a neighbour behind it. Also how far they stand out.
static class Seams
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Run(string to, Action<MeshFilter[]> faces, Action<MeshFilter[], Vector3, Vector3, string> draw)
    {
        int plain = Count(Shared.Doorway());
        Console.WriteLine("old"); faces(Parts(Shared.Doorway()));
        GameObject[] all = Shared.TornDoorways();
        for (int i = 0; i < all.Length; i++)
        {
            Console.WriteLine($"{all[i].name}: {Count(all[i])} triangles, {Count(all[i]) - plain:+0;-0} | " + string.Join(", ", all[i].GetComponentsInChildren<MeshFilter>().Select(f => $"{f.name} {f.sharedMesh.triangles.Length / 3}")));
            Reach(all[i]);
            faces(Parts(all[i]));
            var shut = new GameObject("shut");
            Put(all[i], shut, 0f, 0f);
            Put(Shell(), shut, 0f, 0f);
            draw(Parts(shut), V(0.75f, 1.65f, -3.7f), V(0.12f, 2.05f, 0f), $"{to}/{i + 1} shut.png");
            draw(Parts(shut), V(0.55f, 1.65f, -2f), V(1.08f, 2.95f, -0.5f), $"{to}/{i + 1} corner.png");
            var open = new GameObject("open");
            Put(all[i], open, 0f, 84f);
            Put(all[(i + 2) % all.Length], open, 180f, 84f);
            Put(Shell(), open, 0f, 0f);
            Put(Shell(), open, 180f, 0f);
            draw(Parts(open), V(-0.35f, 1.6f, -1.2f), V(1.2f, 1.45f, 0f), $"{to}/{i + 1} seam.png");
        }
        foreach (Type t in typeof(Shared).Assembly.GetTypes())
            if (t.GetField("Plan", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is RoomPlan plan) Console.WriteLine($"{plan.Name}: {string.Join(", ", plan.Ports.Select((p, k) => p.Name + " " + Shared.DoorwayOf(plan.Name, k)))}");
    }

    static int Count(GameObject g) => g.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3);
    // The dust is only drawn while it falls.
    static MeshFilter[] Parts(GameObject g) => g.GetComponentsInChildren<MeshFilter>().Where(f => f.name != "Dust").ToArray();

    static void Put(GameObject model, GameObject into, float turn, float leaf)
    {
        GameObject own = UnityEngine.Object.Instantiate(model);
        own.transform.SetParent(into.transform, false);
        own.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        foreach (Transform part in own.GetComponentsInChildren<Transform>()) if (part.name == "Leaf") part.localRotation = Quaternion.Euler(0f, leaf, 0f);
    }

    static void Reach(GameObject door)
    {
        float jamb = 0f, room = 0f, high = 0f, wide = 0f, swing = 0f;
        foreach (MeshFilter f in door.GetComponentsInChildren<MeshFilter>())
        {
            if (f.name == "Leaf" || f.name == "Threshold" || f.name == "Dust") continue;
            foreach (Vector3 q in f.sharedMesh.points)
            {
                Vector3 p = f.transform.TransformPoint(q);
                if (p.y > 0.1f && p.y < 1.5f && p.z > -0.53f) jamb = Mathf.Max(jamb, 1.2f - Mathf.Abs(p.x));
                if (p.y > 0.1f) room = Mathf.Max(room, -p.z);
                high = Mathf.Max(high, p.y);
                wide = Mathf.Max(wide, Mathf.Abs(p.x));
                // Lower than the leaf is at that distance from its hinge.
                float r = new Vector2(p.x + 1.235f, p.z + 0.605f).magnitude, x = Mathf.Abs(r - 1.235f) + 0.676f;
                if (p.z < -0.607f && p.x > -1.2f && p.y > 0.055f && r < 2.47f && p.y < 1.55f + Mathf.Sqrt(Mathf.Max(0f, 1.919f * 1.919f - x * x))) swing = Mathf.Max(swing, -0.605f - p.z);
            }
        }
        Console.WriteLine($"  into the opening {jamb * 100f:0.0} cm, into the room to z -{room:0.000}, top {high:0.000}, side {wide:0.000}, into the swing of the leaf {swing * 100f:0.0} cm");
    }

    // A piece of a room around the hole, laid with the stones of today.
    static GameObject shell;
    static GameObject Shell()
    {
        if (shell != null) return shell;
        var s = new Sculpt();
        Stonework.Seed(3);
        Paint stone = Stonework.Weathered("#7d7580", "#554e5a"), joint = Paint.Of("#1c191d", 0.05f), flag = Paint.Of("#625b5c", 0.24f);
        Stonework.Wall(s, new Stonework.WallFace(V(0f, 0f, -0.5f), V(1f, 0f, 0f), V(0f, 0f, -1f)), -3f, 3f, 0f, 4.4f, stone, joint, 0.42f, Stonework.Hole(0f));
        Stonework.Floor(s, flag, -4.5f, -0.5f, 0.6f, _ => (-3f, 3f));
        var model = new Model("Shell");
        model.Part("Shell", null, default, s);
        return shell = model.Save();
    }
}
