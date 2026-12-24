// What a player sees of his own hands with everything he can hold, and what others see of him. Main <folder> [good ...]
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static partial class Look
{
    static readonly (string name, float eye, float radius)[] Bodies = { ("2 The big one", 1.4f, 0.34f), ("1 The IT nerd", 1.76f, 0.22f), ("3 The tiny tourist", 1.25f, 0.22f), ("4 The gym bro", 1.57f, 0.32f) };

    static readonly Good[] Mine = { Good.Egg, Good.Mask, Good.Heart, Good.Rope, Good.Bell };

    static void Main(string[] a)
    {
        GameObject[] people = People.Friends.Select(People.Build).ToArray();
        GameObject[] made = { LootModels.WarmEgg(), LootModels.Mask(), LootModels.Heart(), LootModels.SmallCoffin() }, pairs = ShopPairs.All();
        foreach (GameObject o in made.Concat(pairs))
        {
            var meshes = o.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh).ToArray();
            Bounds b = BoundsOf(o);
            Console.WriteLine($"{o.name}: {string.Join(" + ", meshes.Select(m => m.GetIndexCount(0) / 3))} triangles, {b.size.x * 100:0.0} x {b.size.y * 100:0.0} x {b.size.z * 100:0.0} cm, from {b.min.y * 100:0.0}");
        }
        GameObject egg = made[0], whole = egg.transform.Find("Whole").gameObject, pieces = egg.transform.Find("Pieces").gameObject;
        var all = new List<byte[]>();
        void Add(GameObject o, float up = 0.25f) { all.Add(Of(new[] { o }, 0.3f, up, 520, 520, 1f, "even")); all.Add(Of(new[] { o }, 1.2f, up, 520, 520, 1f, "warm")); }
        pieces.SetActive(false); Add(egg); pieces.SetActive(true); whole.SetActive(false); Add(egg, 0.8f); whole.SetActive(true); pieces.SetActive(false);
        Add(made[1], 0.1f); Add(made[2]); Add(made[3], 0.15f); Add(pairs[0], 0.7f); Add(pairs[2]);
        Sheet($"{a[0]}/things.png", 4, 520, 520, all);
        var things = made.Concat(pairs).ToDictionary(o => o.name);
        Sheet($"{a[0]}/view.png", 3, 640, 360, Mine.Select(g => View(people, 1, things, g, 0f)));
        Sheet($"{a[0]}/view small and big.png", 5, 640, 360, new[] { 0, 2, 3 }.SelectMany(b => Mine.Select(g => View(people, b, things, g, 0f))));
        Sheet($"{a[0]}/outside.png", 5, 300, 380, Mine.Select(g => View(people, 1, things, g, 0f, true)));
        Sheet($"{a[0]}/coffin.png", 2, 800, 450, new[] { (1, 2, 1.7f, 0), (1, 2, 1.7f, 1), (0, 3, 2.3f, 0), (0, 3, 2.3f, 1), (1, 2, 1.7f, 2), (3, 0, 1.3f, 0) }.Select(p => Two(people, things["Small coffin"], p.Item1, p.Item2, p.Item3, p.Item4)));
    }

    // Two people with the coffin between them. From: 0 beside them, 1 from the eyes of the first, 2 from those of the second.
    static byte[] Two(GameObject[] people, GameObject coffin, int one, int other, float apart, int from)
    {
        corners = new List<Corner>();
        Walker Put(int body, Vector3 at, float turn)
        {
            GameObject who = UnityEngine.Object.Instantiate(people.First(p => p.name == Bodies[body].name));
            foreach (Transform fist in who.GetComponentsInChildren<Transform>().Where(t => t.name == "Fist").ToArray()) fist.gameObject.SetActive(false);
            var walker = who.AddComponent<Walker>();
            walker.Find(Speaker.Nerd, Walker.Hold.Side);
            Quaternion way = Quaternion.Euler(0f, turn, 0f);
            Vector3 back = at + way * V(0f, 0f, -0.16f);
            walker.Stand(back, way, back + way * V(walker.Apart(0), 0f, 0.07f), back + way * V(walker.Apart(1), 0f, 0.07f), Quaternion.Euler(10f, 0f, 0f), -0.03f);
            return walker;
        }
        Vector3 a = V(0f, 0f, 0f), b = V(0f, 0f, apart);
        Walker first = Put(one, a, 0f), second = Put(other, b, 180f);
        GameObject thing = UnityEngine.Object.Instantiate(coffin);
        Grips.Between(first, a, Bodies[one].eye, second, b, Bodies[other].eye, thing.transform, BoundsOf(coffin));
        if (from == 1) first.Head.gameObject.SetActive(false);
        if (from == 2) second.Head.gameObject.SetActive(false);
        Gather(first.transform, false);
        Gather(second.transform, false);
        Gather(thing.transform, false);
        Mood mood = Moods["even"];
        var own = new Mood { Sky = mood.Sky, Ground = mood.Ground, Back = mood.Back, Lamps = new[] { (V(-1.2f, 2.6f, apart / 2f), V(1f, 0.95f, 0.85f) * 6f) } };
        if (from == 0) return Draw(V(3.2f, 1.7f, apart / 2f + 0.5f), V(0f, 0.85f, apart / 2f), 40f, 800, 450, own);
        Vector3 eye = from == 1 ? a + V(0f, Bodies[one].eye, 0f) : b + V(0f, Bodies[other].eye, 0f), way = from == 1 ? V(0f, -0.45f, 1f) : V(0f, -0.45f, -1f);
        return Draw(eye, eye + way, 68f, 800, 450, own);
    }

    static byte[] View(GameObject[] people, int body, Dictionary<string, GameObject> things, Good what, float up, bool isOutside = false)
    {
        (string name, float eye, float radius) = Bodies[body];
        GameObject who = UnityEngine.Object.Instantiate(people.First(p => p.name == name)), thing = UnityEngine.Object.Instantiate(things[Goods.Of(what).Name]);
        foreach (Transform fist in who.GetComponentsInChildren<Transform>().Where(t => t.name == "Fist").ToArray()) fist.gameObject.SetActive(false);
        var walker = who.AddComponent<Walker>();
        walker.Find(Speaker.Nerd, Walker.Hold.Side);
        bool isLarge = Goods.Of(what).Size == Size.Large;
        Vector3 feet = Vector3.zero, at = V(0f, 0f, -0.16f);
        walker.Stand(at, Quaternion.identity, at + V(walker.Apart(0), 0f, 0.07f), at + V(walker.Apart(1), 0f, 0.07f), Quaternion.Euler(isLarge ? 13f : 0f, 0f, 0f), isLarge ? -0.05f : -0.01f);
        for (int i = 0; i < 2; i++) walker.Hand(i, walker.Hanging(i));
        Vector3 from = V(0f, eye, 0f);
        Quaternion view = Quaternion.Euler(-up, 0f, 0f);
        if (isLarge) Grips.Before(walker, thing.transform, what, BoundsOf(thing), feet, from.y, radius, Quaternion.identity, 0f, 0f);
        else Grips.Hold(walker, thing.transform, what, from, view, what == Good.Broom ? Quaternion.Euler(BroomRules.Pitch(1f), 0f, 0f) : Quaternion.identity);
        for (int i = 0; i < 2; i++)
        {
            Transform hand = walker.Arms[i].End;
            Transform fist = hand.children.First(c => c.name == "Fist");
            bool isClosed = i == 1 && Grips.IsClosed(what);
            fist.gameObject.SetActive(isClosed);
            if (isClosed) hand.GetComponent<MeshFilter>().sharedMesh = Nothing;
        }
        if (!isOutside) walker.Head.gameObject.SetActive(false);
        corners = new List<Corner>();
        Gather(who.transform, false);
        Gather(thing.transform, false);
        Mood mood = Moods["even"];
        var own = new Mood { Sky = mood.Sky, Ground = mood.Ground, Back = mood.Back, Lamps = new[] { (V(-0.9f, eye + 1.1f, 0.3f), V(1f, 0.95f, 0.85f) * 3f) } };
        return isOutside ? Draw(V(1.5f, eye + 0.1f, 1.7f), V(0f, eye - 0.55f, 0.1f), 50f, 300, 380, own) : Draw(from, from + view * Vector3.forward, 68f, isLarge ? 560 : 640, isLarge ? 315 : 360, own);
    }

    static readonly Mesh Nothing = Empty();
    static Mesh Empty() { var s = new Sculpt(); s.Box(Paint.Of("#000000"), V(0f, -50f, 0f), V(0.001f, 0.001f, 0.001f), 0f, null, 1); return s.ToMesh("nothing"); }

    static Bounds BoundsOf(GameObject o)
    {
        Renderer[] parts = o.GetComponentsInChildren<Renderer>();
        Bounds all = parts[0].bounds;
        foreach (Renderer part in parts) all.Encapsulate(part.bounds);
        return all;
    }
}

public enum Speaker { Driver, Nerd, Tourist, Bro, Host }
public class Walk { public float Speed, Stride, TurnsAround; public float Gone(float t) => 0f; public Vector3 At(float t) => default; }
public static class Plan { public static float Over(float z) => 0f; public static Vector3 Tread(Vector3 p) => p; public static float Slope(float z) => 0f; public static float OnStairs(float z) => 0f; }

public class EggLook : MonoBehaviour { public GameObject Whole, Pieces; }
public class MaskLook : MonoBehaviour { public Transform Face; }
public static class Embrace { public const float HandleHigh = 0.36f; }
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
public static class Stonework
{
    public static readonly float[] Sides = { -1f, 1f };
    static System.Random random;
    public static void Seed(int seed) => random = new System.Random(seed);
    public static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    public static Vector2 H(float x, float y) => new Vector2(x, y);
    public static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners) => Flat(s, _ => paint, outward, corners);

    static void Flat(Sculpt s, Func<Vector3, Paint> paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross((corners[i] - corners[0]) * 100f, (corners[i + 1] - corners[0]) * 100f);
        if (normal.sqrMagnitude < 1e-8f) return;
        normal.Normalize();
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint(corner));
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }
}
public static class More
{
    public static Transform Find(this Transform t, string name) => t.children.FirstOrDefault(c => c.name == name);
    public static Vector3 Scale(this Transform t) => t.parent == null ? t.localScale : Vector3.Scale(t.localScale, t.parent.Scale());
}
namespace UnityEditor { public class MenuItem : Attribute { public MenuItem(string path) { } } }
