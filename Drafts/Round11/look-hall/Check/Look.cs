// The hall as HallPlaces and NightSetup fill it, and the bedroom with Gerald, drawn ray by ray with their own lamps.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static partial class HallScene
{
    static void Shut(BoxCollider door, string answer) { }
    public static Transform Whole() { var root = new GameObject("Hall").transform; Furnish(root, false); return root; }
}

static class Look { static void Main(string[] a) => Tool.Draw(a); }

public static partial class Tool
{
    static Transform Set(string name, Transform root, Vector3 at, float turn)
    {
        var item = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.Made[name])).transform;
        item.SetParent(root, false);
        item.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        return item;
    }

    public static void Draw(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Directory.CreateDirectory(Path.GetDirectoryName(args[1]));
        bool isLast = args.Contains("last");
        if (args[0] == "Hall") MakeHall(isLast);
        else
        {
            Make("Bedroom");
            GeraldShop.All(_ => 25);
            Transform root = Root;
            var shop = new GameObject("Gerald").transform;
            shop.SetParent(root, false);
            shop.SetLocalPositionAndRotation(GeraldShop.InBedroom, Quaternion.Euler(0f, GeraldShop.TurnInBedroom, 0f));
            foreach (string name in new[] { "Gerald at the window", "Gerald stall", "Gerald night", "Gerald basket" }) Set(name, shop, name == "Gerald basket" ? GeraldShop.BasketRest : Vector3.zero, 0f);
#if AFTER

            foreach (RoomPlan.Port port in Plan.Ports.Take(2)) Set(Bedroom.BricksName, root, port.At, port.Turn);
#endif
            var glow = new Color(1f, 0.62f, 0.3f).linear * 1.6f;
            lamps = lamps.Append((shop.TransformPoint(-0.05f, 1.36f, -0.02f), V(glow.r, glow.g, glow.b), 3.2f, 0f, Vector3.zero)).ToArray();
            Finish(root, V(0f, 3f, 0f), V(12f, 7f, 10f));
        }
        Console.WriteLine($"{args[0]}: {Rays.A.Length:N0} triangles, " + string.Join(", ", Root.children.GroupBy(t => t.name).Select(g => (g.Key, g.Sum(t => t.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3)))).OrderByDescending(x => x.Item2).Take(12)));
        foreach (string view in args.Skip(2).Where(v => v.Contains(':')))
        {
            string[] p = view.Split(':');
            Picture($"{args[1]}_{args[0].ToLower()}_{p[0]}{(isLast ? "_last" : "")}.png", P(p[1]), P(p[2]), p.Length > 3 ? N(p[3]) : 68f, args[0] == "Bedroom" ? 0.6f : 1f);
        }
    }

    static void MakeHall(bool isLast)
    {
        Shared_();
        Hall.Build(); HallFurniture.All(); HallDecay.All(); Cloakroom.All(); GreatClock.Build(); PortraitGallery.Things(); Shared.ArmourAxe(); Shared.ArmourHalberd(); Shared.ArmourSword(); GreatLock.All();
        Transform root = Root = HallScene.Whole();
        foreach (Transform t in root.GetComponentsInChildren<Transform>()) if (t.name == "Light served" || t.name == "Seam" || t.name == "Feet") foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        Set("Great door ties", root, Vector3.zero, 0f);
        string[] stay = { "Dining light", "Window light", "Cloak light", "Great clock light", "Chandelier light", "Way light", "Stair light", "Shelf light" };
        var real = root.GetComponentsInChildren<Light>().Where(l => !isLast || l.name.StartsWith("Moon") || stay.Contains(l.name)).ToList();
        lamps = real.Select(l => { Color c = l.color.linear * l.intensity; return (l.transform.position, V(c.r, c.g, c.b), l.range, l.type == LightType.Spot ? l.spotAngle : 0f, l.transform.position + l.transform.forward); })
            .Concat(new[] { -5.5f, 5.5f }.Select(x => { Color c = new Color(1f, 0.76f, 0.5f).linear * 12f; return (V(x, 8.4f, 25.9f), V(c.r, c.g, c.b), 5f, 0f, Vector3.zero); })).ToArray();
        Finish(root, V(0f, 7f, 13.5f), V(27f, 14.4f, 28f));
    }

    static void Finish(Transform root, Vector3 middle, Vector3 size)
    {
        Rays = RoomRays.Of(root);
        bounce = new RoomBounce(Rays, middle, size, lamps.Select(l => (l.at, l.color * (l.wide > 0f ? (1f - Mathf.Cos(l.wide * Mathf.Deg2Rad / 2f)) / 2f : 1f), l.range)).ToArray());
        bounce.Solve();
    }

    static void Picture(string file, Vector3 from, Vector3 to, float fov, float least)
    {
        const int w = 960, h = 540;
        Vector3 f = (to - from).normalized, r = Vector3.Cross(Vector3.up, f).normalized, u = Vector3.Cross(f, r);
        float k = MathF.Tan(fov / 2f * Mathf.Deg2Rad) / (h / 2f);
        var pixels = new byte[w * h * 3];
        Parallel.For(0, w * h, i =>
        {
            Vector3 sum = Vector3.zero;
            for (int q = 0; q < 2; q++)
            {
                float px = i % w + 0.25f + 0.5f * q, py = i / w + 0.25f + 0.5f * q;
                Vector3 d = (f + r * ((px - w / 2f) * k) + u * ((h / 2f - py) * k)).normalized, c = Vector3.one * 0.011f;
                if (Rays.Shoot(from, d, 200f, out RoomRays.Hit hit))
                {
                    Color own = Rays.Color[hit.Side];
                    Vector3 n = hit.IsBack ? -Rays.Normal[hit.Side] : Rays.Normal[hit.Side], at = from + d * hit.Far + n * 0.004f, bounced = bounce.Arriving(at, n) * 1.3f;
                    Vector3 light = Vector3.Max(bounced, Vector3.zero) * 0.75f + Lit(at, n) - bounced + V(0.034f, 0.036f, 0.045f) * least + Vector3.one * Rays.Glow[hit.Side];
                    c = Vector3.Lerp(c, Vector3.Scale(V(own.r, own.g, own.b) * 0.83f, light), MathF.Exp(-Mist * hit.Far));
                }
                float x = (px / w - 0.5f) * 1.2f, y = (py / h - 0.5f) * 1.2f;
                sum += Shown(c * MathF.Pow(Mathf.Clamp01(1f - x * x - y * y), 0.18f)) / 2f;
            }
            (pixels[i * 3], pixels[i * 3 + 1], pixels[i * 3 + 2]) = ((byte)(sum.x * 255f), (byte)(sum.y * 255f), (byte)(sum.z * 255f));
        });
        Save(file, w, h, pixels);
        double mean = 0; for (int i = 0; i < w * h; i++) mean += (0.2126 * pixels[i * 3] + 0.7152 * pixels[i * 3 + 1] + 0.0722 * pixels[i * 3 + 2]) / 2.55;
        Console.WriteLine($"{Path.GetFileName(file)} mean {mean / (w * h):0.0}");
    }
}
