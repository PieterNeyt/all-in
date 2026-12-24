using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static partial class Look
{
    static int Count(GameObject o) => o.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3);
    static Transform Named(GameObject o, string name) => o.GetComponentsInChildren<Transform>().First(t => t.name == name);
    static readonly Dictionary<string, int> Prices = new Dictionary<string, int> { ["Torch"] = 5, ["Dynamite"] = 100, ["Night goggles"] = 40, ["Horn"] = 25, ["Broom"] = 10, ["Spell"] = 30, ["Welder"] = 70, ["Crowbar"] = 120 };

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

    static void Aim(GameObject who, string which, Vector3 hand, Vector3 pole)
    {
        Transform upper = Named(who, "Upper arm " + which), lower = Named(who, "Lower arm " + which);
        Quaternion back = Quaternion.Inverse(upper.parent.rotation);
        Reaching.Solve(back * (hand - upper.position), back * pole, GeraldShop.Upper, GeraldShop.Lower + 0.07f, out Quaternion a, out Quaternion b);
        (upper.localRotation, lower.localRotation) = (a, b);
    }

    static GameObject Wall()
    {
        var wall = new GameObject("wall");
        var s = new Sculpt();
        Paint stone = Paint.Of("#4a4640", 0.1f);
        void Slab(float x0, float x1, float y0, float y1) => s.Box(stone, V((x0 + x1) / 2f, (y0 + y1) / 2f, -0.1f), V((x1 - x0) / 2f, (y1 - y0) / 2f, 0.1f), 0.005f, null, 1);
        Slab(-2f, -0.42f, 0f, 4.2f); Slab(0.42f, 2f, 0f, 4.2f); Slab(-0.42f, 0.42f, 0f, 1.13f); Slab(-0.42f, 0.42f, 3.2f, 4.2f);
        wall.AddComponent<MeshFilter>().sharedMesh = s.ToMesh("wall");
        return wall;
    }

    static List<GameObject> Shop(GameObject[] tools)
    {
        GameObject[] made = GeraldShop.All(n => Prices[n]);
        foreach (GameObject o in made) Console.WriteLine($"{o.name}: {Count(o)}  " + string.Join(", ", o.GetComponentsInChildren<MeshFilter>().Select(f => f.name + " " + f.sharedMesh.triangles.Length / 3)));
        made[2].transform.localPosition = GeraldShop.BasketRest;
        GameObject g = made[0];
        Named(g, "Body").localRotation = Quaternion.Euler(14f, 0f, 0f);
        Named(g, "Head").localRotation = Quaternion.Euler(-10f, 6f, 5f);
        Aim(g, "L", V(-0.17f, 1.5f, -0.11f), V(-1f, -0.6f, 0f));
        Aim(g, "R", V(0.18f, 1.6f, -0.11f), V(1f, -0.6f, 0f));
        foreach ((string name, Vector3 at, float turn, _) in GeraldShop.Wares) tools.First(o => o.name == name).transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        return made.Concat(tools.Where(t => GeraldShop.Wares.Any(w => w.name == t.name))).Append(Wall()).ToList();
    }

    static void Main(string[] a)
    {
        string to = a[0];
        GameObject[] tools = ShopTools.All();
        var dark = new Mood { Sky = V(0.012f, 0.014f, 0.02f), Ground = V(0.008f, 0.007f, 0.006f), Back = V(0.002f, 0.002f, 0.003f), Exposure = 1.6f, Lamps = new[] { (V(-0.05f, 1.36f, -0.02f), V(1f, 0.6f, 0.28f) * 0.62f), (V(0.3f, 2.6f, 2.6f), V(1f, 0.7f, 0.42f) * 1.1f) } };
        foreach (string what in a.Skip(1))
        {
            if (what == "tools")
            {
                foreach (GameObject o in tools) Console.WriteLine($"{o.name}: {Count(o)}");
                Sheet(to + "/tools.png", 4, 420, 380, tools.Select(o => Of(new[] { o }, 0.75f, 0.5f, 420, 380)));
            }
            if (what == "rules") Rules();
            if (what == "locks")
            {
                GameObject[] made = GreatLock.All();
                foreach (GameObject o in made) Console.WriteLine($"{o.name}: {Count(o)} in {o.GetComponentsInChildren<MeshFilter>().Length}");
                Sheet(to + "/locks.png", 2, 900, 760, new[] { Shoot(new[] { made[0] }, V(0.6f, 1.7f, 4.2f), V(0f, 1.95f, 0f), 60f, 900, 760, Moods["even"]), Shoot(new[] { made[0] }, V(0.5f, 1.65f, 1.6f), V(0f, 1.75f, 0f), 60f, 900, 760, Moods["warm"]) });
            }
            if (what == "shop")
            {
                List<GameObject> all = Shop(tools);
                Sheet(to + "/shop.png", 2, 900, 760, new[]
                {
                    Shoot(all, V(0.05f, 1.68f, 1.15f), V(0.05f, 1.45f, 0f), 62f, 900, 760, dark), Shoot(all, V(0.02f, 1.68f, 0.45f), V(0.02f, 1.62f, -0.3f), 40f, 900, 760, dark),
                    Shoot(all, V(0.05f, 1.72f, 0.95f), V(0.05f, 1.15f, 0.25f), 60f, 900, 760, Moods["warm"]), Shoot(all, V(1.3f, 1.8f, 1.5f), V(0.1f, 1.3f, 0f), 60f, 900, 760, Moods["even"]),
                });
            }
        }
    }

    // Baskets of one to eight pieces in fast and slow frames: every piece paid once, in order, and the basket free again.
    static void Rules()
    {
        var chance = new System.Random(1);
        int wrong = 0, runs = 20000;
        for (int run = 0; run < runs; run++)
        {
            var rules = new BasketRules();
            int pieces = 0, wanted = chance.Next(1, 9), paid = 0;
            for (float time = 0f; time < 40f; )
            {
                float delta = 0.005f + (float)chance.NextDouble() * (run % 3 == 0 ? 0.9f : 0.05f);
                time += delta;
                if (!rules.IsUp && pieces < wanted && (pieces == 0 || chance.Next(4) == 0)) { pieces++; rules.Put(); }
                int now = rules.Advance(delta, pieces);
                if (now < paid || now > paid + 1 || now > pieces) wrong++;
                paid = now;
                if (rules.IsEmpty) break;
            }
            if (!rules.IsEmpty || rules.IsUp || paid != pieces) wrong++;
        }
        RoomSpot At(float x, float z, float turn = 0f, int room = 1) => new RoomSpot(room, new Vector3(x, 0f, z), turn);
        bool isRight = BroomRules.IsHit(At(0, 0), At(0, 1.5f)) && !BroomRules.IsHit(At(0, 0), At(0, 2.2f)) && !BroomRules.IsHit(At(0, 0), At(0, -1f)) && BroomRules.IsHit(At(0, 0, 90f), At(1.5f, 0)) && !BroomRules.IsHit(At(0, 0), At(0, 1f, 0f, 2));
        Console.WriteLine($"baskets: {runs}, wrong {wrong}; broom {(isRight ? "right" : "WRONG")}");
    }
}
