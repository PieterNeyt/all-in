// What a player sees of his own hands with everything he can hold, and what others see of him. Main <folder> [good ...]
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static partial class Look
{
    static readonly (string name, float eye, float radius)[] Bodies = { ("2 The big one", 1.4f, 0.34f), ("1 The IT nerd", 1.76f, 0.22f), ("3 The tiny tourist", 1.25f, 0.22f), ("4 The gym bro", 1.57f, 0.32f) };

    static void Main(string[] a)
    {
        GameObject[] people = People.Friends.Select(People.Build).ToArray();
        var things = LootModels.All().Concat(ShopTools.All()).ToDictionary(o => o.name);
        Good[] goods = Enumerable.Range(1, Goods.Count - 1).Select(i => (Good)i).Where(g => g != Good.Suitcase && (a.Length < 2 || a.Skip(1).Contains(g.ToString()))).ToArray();
        var small = goods.Where(g => Goods.Of(g).Size != Size.Large).ToArray();
        if (small.Length > 0) for (int k = 0; k < small.Length; k += 6) Sheet($"{a[0]}/view {k / 6 + 1}.png", 3, 640, 360, small.Skip(k).Take(6).Select(g => View(people, 1, things, g, 0f)));
        foreach (int body in new[] { 0, 2, 3 }) if (a.Length > 1 && small.Length > 0) Sheet($"{a[0]}/view body {body}.png", 3, 640, 360, small.SelectMany(g => new[] { -45f, 0f, 35f }.Select(up => View(people, body, things, g, up))));
        var large = goods.Where(g => Goods.Of(g).Size == Size.Large).ToArray();
        if (large.Length > 0) Sheet($"{a[0]}/view large.png", 4, 560, 315, new[] { 1, 0, 2, 3 }.SelectMany(b => large.Select(g => View(people, b, things, g, 0f))));
        Sheet($"{a[0]}/outside.png", 6, 300, 380, goods.Select(g => View(people, 1, things, g, 0f, true)));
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
