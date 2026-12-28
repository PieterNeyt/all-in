using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// From the plan of a room to a prefab to play in: shell, things, collision, lamps, doorways, spots and its own bounced light.
// Its children: Shell, Things, Solid, Lamps, Spots and Ports, each with parts that carry the names of the plan.
public static class RoomMaker
{
    public const string Folder = "Assets/Rooms";

    public static string PathOf(RoomPlan plan) => $"{Folder}/{plan.Name}.prefab";

    // By the name of its class or of its plan.
    public static Type Find(string name) =>
        All().FirstOrDefault(t => t.Name == name || PlanOf(t).Name == name) ?? throw new ArgumentException($"No room {name}. There are: {string.Join(", ", All().Select(t => t.Name))}");

    public static Type[] All() => typeof(RoomMaker).Assembly.GetTypes().Where(t => t.GetField("Plan", BindingFlags.Public | BindingFlags.Static)?.FieldType == typeof(RoomPlan)).OrderBy(t => t.Name).ToArray();

    public static RoomPlan PlanOf(Type room) => (RoomPlan)room.GetField("Plan").GetValue(null);

    static T Call<T>(Type room, string what) => (T)(room.GetMethod(what, Type.EmptyTypes) ?? throw new MissingMethodException(room.Name, what)).Invoke(null, null);

    // Without new models only places, lamps and light are done again.
    public static string Make(string name, bool withModels)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Not while the game runs.");
        Type room = Find(name);
        RoomPlan plan = PlanOf(room);
        string report = "";
        if (withModels)
        {
            GameObject[] things = Call<GameObject[]>(room, "Things");
            report = string.Join("\n", things.Select(t => Model.Report(t, 250000)).Prepend(Model.Report(Call<GameObject>(room, "Build"), 250000))) + "\n";
        }

        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        var root = new GameObject(plan.Name);
        try
        {
            Transform Group(string group) => Empty(group, root.transform, Vector3.zero, 0f);
            Put(plan.Name, root.transform, Vector3.zero, 0f).name = "Shell";
            Transform placed = Group("Things"), lamps = Group("Lamps"), spots = Group("Spots"), ports = Group("Ports");
            foreach (RoomPlan.Spot thing in plan.Things) Put(thing.Name, placed, thing.At, thing.Turn).localRotation *= Quaternion.Euler(0f, 0f, thing.IsOver ? 180f : 0f);
            Collide(plan, Group("Solid"));
            foreach (RoomPlan.Lamp lamp in plan.Lamps.Where(l => !IsFill(l))) Shine(lamp, lamps);
            HallScene.SizeShadows(lamps);
            Flames(placed, lamps.GetComponentsInChildren<Light>());
            foreach (RoomPlan.Spot spot in plan.Spots) Empty(spot.Name, spots, spot.At, spot.Turn);
            RoomPlaces.Add(root.transform, plan);

            bool hasDoorway = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/Doorway.prefab") != null;
            for (int i = 0; i < plan.Ports.Length; i++)
            {
                RoomPlan.Port port = plan.Ports[i];
                if (hasDoorway) Put(Shared.DoorwayOf(plan.Name, i), ports, port.At, port.Turn).name = port.Name;
                else Empty(port.Name, ports, port.At, port.Turn);
            }
            if (!hasDoorway) report += "No prefab Doorway yet: the ports are empty.\n";
            string[] fills = plan.Lamps.Where(IsFill).Select(l => l.Name).ToArray();
            if (fills.Length > 0) report += $"Left out, because the bounced light does this: {string.Join(", ", fills)}\n";

            report += Bounce(root, plan);
            Finish(root, plan);
            CheapShadows.Give(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, PathOf(plan), out bool isSaved);
            if (!isSaved) throw new InvalidOperationException("Could not save " + PathOf(plan));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
        return $"{report}\nMade {PathOf(plan)}";
    }

    // Lamps that only stood in for bounced light.
    static bool IsFill(RoomPlan.Lamp lamp) => lamp.Name.StartsWith("Fill", StringComparison.OrdinalIgnoreCase) || lamp.Name.Contains("bounce", StringComparison.OrdinalIgnoreCase);

    static Transform Put(string name, Transform parent, Vector3 place, float turn)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no model {name}.");
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return item;
    }

    static Transform Empty(string name, Transform parent, Vector3 place, float turn)
    {
        Transform item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return item;
    }

    static void Collide(RoomPlan plan, Transform parent)
    {
        foreach (RoomPlan.Box box in plan.Solid)
        {
            Transform item = Empty(box.Name, parent, box.Middle, 0f);
            item.localRotation = Quaternion.Euler(box.Turn);
            item.gameObject.AddComponent<BoxCollider>().size = box.Size;
        }
    }

    static Color Shade(string hex) => ColorUtility.TryParseHtmlString(hex, out Color color) ? color : throw new ArgumentException("Not a colour: " + hex);

    static void Shine(RoomPlan.Lamp lamp, Transform parent)
    {
        var light = Empty(lamp.Name, parent, lamp.At, 0f).gameObject.AddComponent<Light>();
        (light.type, light.color, light.range, light.intensity) = (LightType.Point, Shade(lamp.Color), lamp.Range, lamp.Power);
        light.shadows = lamp.HasShadow ? LightShadows.Soft : LightShadows.None;
        if (lamp.Wide == 0f) return;
        (light.type, light.spotAngle, light.innerSpotAngle) = (LightType.Spot, lamp.Wide, lamp.Wide * 0.7f);
        light.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, lamp.To - lamp.At);
    }

    // Candles lick, and go out together with the nearest lamp.
    static void Flames(Transform things, Light[] lamps)
    {
        if (lamps.Length == 0) return;
        foreach (Transform thing in things)
        {
            Transform[] flames = thing.GetComponentsInChildren<Transform>().Where(t => t != thing && t.name == "Candle").ToArray();
            if (flames.Length == 0) continue;
            foreach (Transform flame in flames)
            {
                // Flicker turns and scales it around its origin: anywhere else it would jump about.
                Bounds burning = flame.GetComponent<MeshFilter>().sharedMesh.bounds;
                if (burning.SqrDistance(Vector3.zero) > 0.05f * 0.05f) throw new InvalidOperationException($"{thing.name}: the origin of a Candle is not at its own flame.");
            }
            var flicker = thing.gameObject.AddComponent<Flicker>();
            (flicker.Flames, flicker.Lamp) = (flames, lamps.OrderBy(l => (l.transform.position - thing.position).sqrMagnitude).First());
        }
    }

    // With the leaves out of the way, as far as the outer face of the wall: behind a leaf in its place the doorway is black.
    static RoomRays RaysOf(Transform root)
    {
        const float outwards = 0.53f;
        Transform[] leaves = root.Find("Ports").GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Leaf")).ToArray();
        Vector3[] shut = leaves.Select(l => l.localPosition).ToArray();
        foreach (Transform leaf in leaves) leaf.localPosition += Vector3.forward * outwards;
        RoomRays rays = RoomRays.Of(root);
        for (int i = 0; i < leaves.Length; i++) leaves[i].localPosition = shut[i];
        return rays;
    }

    static string Bounce(GameObject root, RoomPlan plan)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        RoomRays rays = RaysOf(root.transform);
        // As wide as the plan says, as high and low as the models go: a basin lies below the floor.
        Bounds all = root.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
        float low = all.min.y - 0.5f, high = all.max.y + 0.5f;
        var light = root.AddComponent<RoomLight>();
        (light.Middle, light.Size) = (plan.Middle + new Vector3(0f, (low + high) / 2f, 0f), new Vector3(plan.Size.x, high - low, plan.Size.z));
        var bounce = new RoomBounce(rays, light.Middle, light.Size, plan.Lamps.Where(l => !IsFill(l)).Select(l =>
        {
            Color color = Shade(l.Color).linear * l.Power;
            return (l.At, new Vector3(color.r, color.g, color.b), l.Range);
        }).ToArray());
        bounce.Solve();

        var grid = new Texture3D(bounce.Count.x * 4, bounce.Count.y, bounce.Count.z, TextureFormat.RGBAHalf, false) { name = plan.Name + " light" };
        grid.SetPixels(bounce.Pixels());
        grid.Apply(false);
        string path = $"{Folder}/{plan.Name} light.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(grid, path);
        (light.Grid, light.Cell) = (grid, bounce.Cell);
        return $"Bounced light: {rays.A.Length:N0} triangles, {bounce.Good} of {bounce.Count.x} x {bounce.Count.y} x {bounce.Count.z} points of {bounce.Cell:F2} m inside, {watch.Elapsed.TotalSeconds:F1} s";
    }

    // What the moving castle has to know.
    static void Finish(GameObject root, RoomPlan plan)
    {
        var room = root.AddComponent<Room>();
        Transform ports = root.transform.Find("Ports");
        room.Name = plan.Name;
        room.Ports = plan.Ports.Select(p => new Room.Port { Name = p.Name, At = ports.Find(p.Name) }).ToArray();
        // A basin lies below the floor.
        float low = root.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y);
        room.Bounds = new Bounds(plan.Middle + new Vector3(0f, (plan.Size.y + low) / 2f, 0f), new Vector3(plan.Size.x, plan.Size.y - low, plan.Size.z));
        room.Lamps = root.transform.Find("Lamps").GetComponentsInChildren<Light>();
        room.Things = root.transform.Find("Things");
    }
}
