// Draws Gerald beside his photo and counts him. Main <folder> after gerald <photo as raw rgb, 860 x 860>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class Embrace { public const float HandleHigh = 0.36f; }
public class BackwardHands : MonoBehaviour { public Transform Hours, Minutes; }

static partial class Look
{
    static int Count(GameObject o) => o.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3);
    static Transform Named(GameObject o, string name) => o.GetComponentsInChildren<Transform>().First(t => t.name == name);
    static readonly Dictionary<string, int> Prices = new Dictionary<string, int> { ["Torch"] = 5, ["Dynamite"] = 100, ["Night goggles"] = 40, ["Horn"] = 25, ["Broom"] = 10, ["Spell"] = 30, ["Welder"] = 70, ["Crowbar"] = 120 };
    static string folder, kind;

    static byte[] Shoot(IEnumerable<GameObject> things, Vector3 from, Vector3 to, float view, int w, int h, Mood mood)
    {
        corners = new List<Corner>();
        foreach (GameObject o in things) Gather(o.transform, false);
        // Draw moves the lamps along by the middle of what is drawn: undo that here.
        Vector3 lo = V(1e9f, 1e9f, 1e9f), hi = -lo;
        foreach (Corner c in corners) { lo = Vector3.Min(lo, c.At); hi = Vector3.Max(hi, c.At); }
        float aside = (lo.x + hi.x) / 2f;
        return Draw(from, to, view, w, h, new Mood { Sky = mood.Sky, Ground = mood.Ground, Back = mood.Back, Exposure = mood.Exposure, Lamps = mood.Lamps.Select(l => (l.at - V(aside, 0f, 0f), l.light)).ToArray() });
    }

    // One row of pictures.
    static void Row(string name, int w, int h, params byte[][] shots)
    {
        Sheet($"{folder}/{name}.png", shots.Length, w, h, shots);
    }

    static void Tell(GameObject o)
    {
        MeshFilter[] all = o.GetComponentsInChildren<MeshFilter>();
        Vector3 lo = V(1e9f, 1e9f, 1e9f), hi = -lo;
        corners = new List<Corner>();
        Gather(o.transform, false);
        foreach (Corner c in corners) { lo = Vector3.Min(lo, c.At); hi = Vector3.Max(hi, c.At); }
        Console.WriteLine($"{kind} {o.name}: {Count(o)} in {all.Length}, from {lo.x:0.000} {lo.y:0.000} {lo.z:0.000} to {hi.x:0.000} {hi.y:0.000} {hi.z:0.000}  | " + string.Join(", ", all.GroupBy(f => f.name).Take(24).Select(g => $"{g.Key}{(g.Count() > 1 ? " x" + g.Count() : "")} {g.First().sharedMesh.triangles.Length / 3}")));
    }

    static void Aim(GameObject who, string which, Vector3 hand, Vector3 pole)
    {
        Transform upper = Named(who, "Upper arm " + which), lower = Named(who, "Lower arm " + which);
        Quaternion back = Quaternion.Inverse(upper.parent.rotation);
        Reaching.Solve(back * (hand - upper.position), back * pole, GeraldShop.Upper, GeraldShop.Lower + 0.07f, out Quaternion a, out Quaternion b);
        (upper.localRotation, lower.localRotation) = (a, b);
    }

    static GameObject Slabs(params (Vector3 low, Vector3 high, string color)[] slabs)
    {
        var wall = new GameObject("wall");
        var s = new Sculpt();
        foreach ((Vector3 low, Vector3 high, string color) in slabs) s.Box(Paint.Of(color, 0.1f), (low + high) / 2f, (high - low) / 2f, 0.005f, null, 1);
        wall.AddComponent<MeshFilter>().sharedMesh = s.ToMesh("wall");
        return wall;
    }

    static GameObject WindowWall() => Slabs((V(-2f, 0f, -0.2f), V(-0.42f, 4.2f, 0f), "#4a4640"), (V(0.42f, 0f, -0.2f), V(2f, 4.2f, 0f), "#4a4640"), (V(-0.42f, 0f, -0.2f), V(0.42f, 1.13f, 0f), "#4a4640"), (V(-0.42f, 3.2f, -0.2f), V(0.42f, 4.2f, 0f), "#4a4640"));

    static void Main(string[] a)
    {
        (folder, kind) = (a[0], a[1]);
        var lantern = new Mood { Sky = V(0.012f, 0.014f, 0.02f), Ground = V(0.008f, 0.007f, 0.006f), Back = V(0.002f, 0.002f, 0.003f), Exposure = 1.6f, Lamps = new[] { (V(-0.05f, 1.36f, -0.02f), V(1f, 0.6f, 0.28f) * 0.62f), (V(0.3f, 2.6f, 2.6f), V(1f, 0.7f, 0.42f) * 1.1f) } };
        GameObject[] tools = ShopTools.All();
        foreach (string what in a.Skip(2))
        {
            if (what == "gerald")
            {
                GameObject[] made = GeraldShop.All(n => Prices[n]);
                foreach (GameObject o in made) Tell(o);
                foreach (GameObject o in tools) if (o.name != "Broom" && o.name != "Welder") Tell(o);
                made[2].transform.localPosition = GeraldShop.BasketRest;
                GameObject g = made[0];
                Named(g, "Body").localRotation = Quaternion.Euler(14f, 0f, 0f);
                Named(g, "Head").localRotation = Quaternion.Euler(-10f, 6f, 5f);
                Aim(g, "L", V(-0.17f, 1.5f, -0.11f), V(-1f, -0.6f, 0f));
                Aim(g, "R", V(0.18f, 1.6f, -0.11f), V(1f, -0.6f, 0f));
                foreach ((string name, Vector3 at, float turn, _) in GeraldShop.Wares) tools.First(o => o.name == name).transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
                GameObject[] all = made.Concat(tools).Append(WindowWall()).ToArray();
                Row("shop", 860, 760, Shoot(all, V(0.05f, 1.68f, 1.15f), V(0.05f, 1.45f, 0f), 62f, 860, 760, lantern), Shoot(all, V(0.02f, 1.68f, 0.45f), V(0.02f, 1.62f, -0.3f), 40f, 860, 760, lantern), Shoot(all, V(1.3f, 1.8f, 1.5f), V(0.1f, 1.3f, 0f), 60f, 860, 760, Moods["even"]));
                // Beside the photo of the film, with the lantern of the window.
                Sheet($"{folder}/gerald next to photo.png", 2, 860, 860, new[] { File.ReadAllBytes(a[^1]), Shoot(all, V(0.02f, 1.7f, 0.55f), V(0.01f, 1.54f, -0.3f), 47f, 860, 860, lantern) });
                Named(g, "Head").localRotation = Quaternion.identity;
                var he = new[] { g };
                Row("gerald", 860, 860, Shoot(he, V(0.05f, 1.68f, 1f), V(0f, 1.35f, -0.4f), 50f, 860, 860, Moods["even"]), Shoot(he, V(0.04f, 1.68f, 0.35f), V(0f, 1.6f, -0.4f), 40f, 860, 860, Moods["even"]), Shoot(he, V(-0.65f, 1.7f, 0.15f), V(0f, 1.55f, -0.4f), 45f, 860, 860, Moods["warm"]));
                // In the middle of a blink.
                foreach (string which in new[] { "L", "R" }) Named(g, "Lid " + which).localRotation = Quaternion.Euler(78f, 0f, 0f);
                Named(g, "Head").localRotation = Quaternion.Euler(-10f, -30f, 0f);
                Row("gerald blinks", 700, 700, Shoot(he, V(0.04f, 1.68f, 0.35f), V(0f, 1.6f, -0.4f), 34f, 700, 700, Moods["even"]), Shoot(he, V(0f, 1.9f, -1.6f), V(0f, 1.4f, -0.4f), 45f, 700, 700, Moods["even"]));
                // Turned away over his shoulder, as he listens.
                Named(g, "Head").localRotation = Quaternion.Euler(-6f, 66f, -7f);
                Row("gerald listens", 860, 860, Shoot(all, V(0.02f, 1.68f, 0.45f), V(0.02f, 1.62f, -0.3f), 40f, 860, 860, lantern), Shoot(he, V(0.05f, 1.68f, 0.5f), V(0f, 1.5f, -0.4f), 45f, 860, 860, Moods["even"]));
            }
        }
    }
}

namespace UnityEditor { public class MenuItem : Attribute { public MenuItem(string path) { } } }
