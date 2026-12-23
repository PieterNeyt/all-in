using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Program
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static readonly (string name, Speaker who)[] Cast = { ("nerd", Speaker.Nerd), ("big", Speaker.Driver), ("pip", Speaker.Tourist), ("bro", Speaker.Bro), ("host", Speaker.Host) };

    public static void Main(string[] args)
    {
        string into = args[0];
        System.IO.Directory.CreateDirectory(into);
        bool isOld = args[1] == "before";
        foreach (string kind in args.Skip(2)) if (isOld) Sheet(kind, $"{into}/before-{kind}.png"); else if (kind == "eyes") Moves.Eyes($"{into}/after-eyes.png"); else if (kind == "bite") Moves.Bite($"{into}/after-bite.png"); else if (kind.StartsWith("down-")) Moves.Strip(Cast.First(c => c.name == kind.Substring(5)).who, $"{into}/after-{kind}.png"); else After.Sheet(kind, $"{into}/after-{kind}.png");
    }

    public static (Transform root, Gait gait, Walker walker) Body(Speaker who)
    {
        GameObject figure = who == Speaker.Host ? Host.Build() : People.Build(People.Friends[new[] { Speaker.Nerd, Speaker.Driver, Speaker.Tourist, Speaker.Bro }.ToList().IndexOf(who)]);
        Transform root = new GameObject("Root").transform;
        figure.transform.SetParent(root, false);
        var walker = figure.AddComponent<Walker>();
        walker.Find(who, Walker.Hold.Side);
        Gait gait = root.gameObject.AddComponent<Gait>();
        (gait.Walker, gait.Seed) = (walker, 7);
        return (root, gait, walker);
    }

    public static GameObject[] Place(string kind) => kind switch
    {
        "dining" => new[] { Made("DiningHall", "Chair"), Board(0.52f) },
        "throne" => new[] { Made("DiningHall", "HostChair"), Board(1.2f) },
        "small" => new[] { new GameObject("None") },
        "armchair" => new[] { HallFurniture.Armchair() },
        "sofa" => new[] { HallFurniture.Sofa() },
        "van" or "wheel" => new[] { Seats() },
        _ => throw new ArgumentException(kind),
    };

    static GameObject Made(string of, string what) => (GameObject)Type.GetType(of).GetMethod(what, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public).Invoke(null, null);

    // The table, cut off so that the legs can be seen.
    static GameObject Board(float edge)
    {
        var model = new Model("Table");
        var s = new Sculpt();
        s.Box(Paint.Of("#7a2a26", 0.1f), V(0f, 0.975f, edge + 0.3f), V(0.55f, 0.025f, 0.3f), 0.01f);
        s.Lathe(Paint.Of("#e8e4d8", 0.6f), V(0f, 1f, edge + 0.27f), Vector3.up, 30, new Vector2(0.125f, 0f), new Vector2(0.12f, 0.015f), new Vector2(0f, 0.008f));
        model.Part("Table", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Seats()
    {
        GameObject van = Van.Build();
        van.transform.localPosition = V(0.43f, 0f, -0.66f);
        foreach (Transform part in van.GetComponentsInChildren<Transform>()) if (part.name == "Body" || part.name == "Tailgate" || part.name == "Luggage" || part.name.StartsWith("Wheel ")) part.gameObject.SetActive(false);
        return van;
    }

    public static Mesh Ground()
    {
        var s = new Sculpt();
        for (int x = -4; x < 5; x++) for (int z = -4; z < 5; z++) s.Prism(Paint.Of((x + z & 1) == 0 ? "#4a4448" : "#575055"), V(x * 0.5f, -0.02f, z * 0.5f), new Vector2(0.25f, 0.25f), V(x * 0.5f, 0f, z * 0.5f), new Vector2(0.25f, 0.25f));
        return s.ToMesh("Floor");
    }

    public static readonly (Vector3 eye, Vector3 at)[] Views = { (V(2.9f, 1.15f, 0.25f), V(0f, 0.85f, 0.15f)), (V(0f, 1.35f, 3f), V(0f, 0.85f, 0f)), (V(1.9f, 1.5f, 2.2f), V(0f, 0.85f, 0.1f)) };

    static void Sheet(string kind, string path)
    {
        var cast = Cast.Where(c => c.name != "host" || kind == "dining" || kind == "throne" || kind == "van").Where(c => kind != "throne" || c.name == "host").Where(c => kind != "wheel" || c.name == "big").ToArray();
        var parts = new Picture[cast.Length * 3];
        Mesh floor = Ground();
        GameObject[] things = Place(kind);
        bool isVan = kind is "van" or "wheel";
        float up = isVan ? 0.35f : 0f;
        for (int n = 0; n < cast.Length; n++)
        {
            var (root, gait, walker) = Body(cast[n].who);
            if (isVan) Before.Still(walker, V(0f, 0.98f, 0f), kind == "wheel");
            else
            {
                for (int k = 0; k < 90; k++) gait.Show(1f / 60f);
                bool isHost = cast[n].who == Speaker.Host, isPlayer = n < 2;
                Before.PoseSit(walker, V(0f, 0f, isPlayer && kind == "dining" ? -0.12f : 0f), 0f, kind == "dining" ? 0.54f : kind == "throne" ? 0.62f : 0.46f, !isHost);
            }
            int row = n;
            System.Threading.Tasks.Parallel.For(0, 3, v => Draw(parts[row * 3 + v] = new Picture(300, 340), Views[v].eye + V(0f, up, 0f), Views[v].at + V(0f, up, 0f), root, things, floor));
        }
        Picture.Join(Turned(parts, 3), cast.Length).Save(path);
        Console.WriteLine(path);
    }

    public static Picture[] Turned(Picture[] parts, int rows) => Enumerable.Range(0, parts.Length).Select(i => { int columns = parts.Length / rows; return parts[i % columns * rows + i / columns]; }).ToArray();

    public static void Draw(Picture p, Vector3 eye, Vector3 at, Transform body, GameObject[] things, Mesh floor, float lens = 40f)
    {
        p.Draw(floor, Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one), eye, at, lens);
        p.Draw(body, eye, at, lens);
        foreach (GameObject thing in things) p.Draw(thing.transform, eye, at, lens);
    }
}
