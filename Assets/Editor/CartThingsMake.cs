using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Editor: looks up in the scene of the nights what the cart of the cleaning lady would go through. Again after any change of a room.
public static class CartThingsMake
{
    const string Path = "Assets/Rooms/Cart things.asset";
    // Places to begin for every end, and out of how many at least.
    const int Starts = 12, Pocket = 500;
    // How uneven a floor is, how thin a box may be, and further than anything.
    const float Rolls = 0.05f, Thin = 0.04f, Far = 1e6f;

    // In the open scene, and then it is saved.
    public static string Again()
    {
        string said = Look(Object.FindAnyObjectByType<Maid>(), Object.FindAnyObjectByType<House>());
        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
        return said;
    }

    public static string Look(Maid maid, House house)
    {
        var floors = new List<CartThings.Floor>();
        for (int i = 0; i < house.Rooms.Length; i++)
        {
            Room room = house.Rooms[i];
            if (room == null) continue;
            foreach (float high in Enumerable.Range(0, NightRing.Ports(i)).Select(port => room.transform.InverseTransformPoint(room.At(NightRing.PortName(i, port)).position).y).Select(y => Mathf.Round(y * 100f) / 100f).Distinct()) floors.Add(FloorOf(room, i, high));
        }
        var things = AssetDatabase.LoadAssetAtPath<CartThings>(Path);
        if (things == null) AssetDatabase.CreateAsset(things = ScriptableObject.CreateInstance<CartThings>(), Path);
        // They only know how they stand open once they are awake.
        MethodInfo wakes = typeof(Door).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (var door in house.Doors) wakes.Invoke(door.Door, null);
        things.Floors = floors.ToArray();
        things.Doors = house.Rooms.Select((room, i) => new CartThings.Door { Ports = room == null ? new CartPort[0] : Enumerable.Range(0, NightRing.Ports(i)).Select(port => PortOf(house, i, port)).ToArray() }).ToArray();
        maid.Things = things;
        LookAround(house, things, out string said);
        EditorUtility.SetDirty(things);
        AssetDatabase.SaveAssetIfDirty(things);
        return $"cart things: {floors.Count} floors, {floors.Sum(f => f.Bits.Length) / 1024} kB\n{said}";
    }

    // From every end of every doorway: where does the cart come?
    static void LookAround(House house, CartThings things, out string said)
    {
        CartGround[] grounds = CartGround.Of(things, house.Rooms.Length);
        var ways = new List<CartThings.Way>();
        var starts = new List<CartThings.Start>();
        var chance = new System.Random(1);
        (int room, int end)[] all = Enumerable.Range(0, grounds.Length).Where(i => grounds[i] != null).SelectMany(i => Enumerable.Range(0, grounds[i].Ports.Length * 2).Select(end => (i, end))).ToArray();
        // Every search by itself on another core; what is done with them goes one by one, because of the chances.
        var found = new (List<CartPose> free, int ends)[all.Length];
        Parallel.For(0, all.Length, n => found[n] = PlacesFrom(grounds, all[n].room, all[n].end));
        int next = 0;
        said = "";
        for (int i = 0; i < grounds.Length; i++)
        {
            if (grounds[i] == null) continue;
            CartPort[] doors = grounds[i].Ports;
            said += house.Rooms[i].Name + ":";
            for (int end = 0; end < doors.Length * 2; end++)
            {
                (List<CartPose> free, int ends) = found[next++];
                int places = free.Count;
                // Not in a pocket between the leaves of a door.
                if (places > Pocket) for (int k = 0; k < Starts; k++) starts.Add(StartOf(i, end, free[chance.Next(places)]));
                ways.Add(new CartThings.Way { Room = i, End = end, Ends = ends });
                said += $" {NightRing.PortName(i, end / 2)}{(end % 2 == 0 ? "h" : "n")} {places}>{string.Join("", Enumerable.Range(0, doors.Length * 2).Select(k => ends >> k & 1))}";
            }
            said += "\n";
            // Before a doorway that it does not get through.
            int fits = ways.Where(w => w.Room == i && w.Ends != 0).Aggregate(0, (bits, w) => bits | 1 << w.End);
            foreach (CartThings.Way way in ways.Where(w => w.Room == i)) way.Ends &= fits;
        }
        (things.Ways, things.Starts) = (ways.ToArray(), starts.ToArray());
    }

    // Where it can come from this end, and before which ends that is.
    static (List<CartPose>, int) PlacesFrom(CartGround[] grounds, int room, int end)
    {
        int port = end / 2, ends = 0;
        CartPort[] doors = grounds[room].Ports;
        CartPose from = CartPose.In(doors[port], end % 2 == 0);
        var search = new CartWay(null, grounds) { Most = int.MaxValue };
        if (!search.Fits(room, grounds[room].LevelOf(from.Axle.y), port, from.Axle, from.Turn, out _)) return (new List<CartPose>(), 0);
        search.Begin(room, port, from, false, null, _ => false);
        search.Step(int.MaxValue, out bool _);
        List<CartPose> free = search.Places.Where(p => search.IsOut(room, port, p)).ToList();
        for (int to = 0; to < doors.Length * 2; to++)
            if (Mathf.Abs(doors[to / 2].At.y - from.Axle.y) < 0.5f && free.Exists(p => CartWay.IsBefore(p, doors[to / 2], to % 2 == 0, to % 2 != 0))) ends |= 1 << to;
        return (free, ends);
    }

    static CartThings.Start StartOf(int room, int end, CartPose at) => new CartThings.Start { Room = room, End = end, At = at.Axle, Heading = at.Heading };

    static CartThings.Floor FloorOf(Room room, int number, float high)
    {
        Bounds size = room.Bounds;
        float outside = CartGround.Outside + 0.3f;
        var floor = new CartThings.Floor
        {
            Room = number, High = high, Left = size.min.x - outside, Back = size.min.z - outside,
            Wide = Mathf.CeilToInt((size.size.x + 2f * outside) / CartGround.Cell), Deep = Mathf.CeilToInt((size.size.z + 2f * outside) / CartGround.Cell),
        };
        floor.Bits = new byte[floor.Wide * floor.Deep / 8 + 1];
        foreach (MeshRenderer part in room.GetComponentsInChildren<MeshRenderer>())
        {
            if (!part.enabled || part.shadowCastingMode == ShadowCastingMode.ShadowsOnly || part.name is "Dark" or "Smoke" or "Shadow" or "Bricks" or "Threshold" || part.GetComponentInParent<Door>() != null || part.GetComponentInParent<RoomLock>() != null || part.GetComponentInParent<LootThing>() != null) continue;
            // Letters, and what gets its mesh while the game runs.
            if (!part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
            Mesh mesh = filter.sharedMesh;
            Matrix4x4 to = room.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
            Vector3[] points = mesh.vertices.Select(to.MultiplyPoint3x4).ToArray();
            int[] corners = mesh.triangles;
            for (int k = 0; k < corners.Length; k += 3) Fill(floor, points[corners[k]], points[corners[k + 1]], points[corners[k + 2]]);
        }
        // Walls and boxes that are not seen, but not the grips of what somebody can use.
        var ground = new bool[floor.Wide * floor.Deep];
        IEnumerable<NpcBox> solids = room.GetComponentsInChildren<BoxCollider>().Where(b => !b.isTrigger && b.GetComponentInParent<IUsable>() == null && b.GetComponentInParent<Door>() == null && b.GetComponentInParent<RoomLock>() == null && b.GetComponentInParent<LootThing>() == null).Select(b => BoxOf(room.transform, b));
        foreach (NpcBox box in solids.Concat(Props(room))) Fill(box, floor, ground);
        for (int i = 0; i < ground.Length; i++) if (!ground[i]) floor[i] = true;
        return floor;
    }

    static NpcBox BoxOf(Transform inside, BoxCollider box) => new NpcBox
    {
        Middle = inside.InverseTransformPoint(box.transform.TransformPoint(box.center)), Half = Vector3.Scale(box.size, box.transform.lossyScale) / 2f,
        X = inside.InverseTransformDirection(box.transform.right), Y = inside.InverseTransformDirection(box.transform.up), Z = inside.InverseTransformDirection(box.transform.forward),
    };

    // What stands on the floor without anything solid: small things of the guests, and what is somewhere else every time.
    static IEnumerable<NpcBox> Props(Room room)
    {
        foreach (NpcProp prop in room.GetComponentsInChildren<NpcProp>())
            foreach (MeshFilter part in Shapes(prop)) yield return Box(room, part, part.transform.localToWorldMatrix);
        foreach (ChoreWatcher thing in room.GetComponentsInChildren<ChoreWatcher>())
            foreach (MeshFilter part in Shapes(thing))
                foreach (Transform place in thing.Places) yield return Box(room, part, place.localToWorldMatrix * thing.transform.worldToLocalMatrix * part.transform.localToWorldMatrix);
    }

    // Not what gets its mesh while the game runs.
    static IEnumerable<MeshFilter> Shapes(Component thing) => thing.GetComponentsInChildren<MeshFilter>().Where(part => part.sharedMesh != null);

    static NpcBox Box(Room room, MeshFilter part, Matrix4x4 at)
    {
        Matrix4x4 to = room.transform.worldToLocalMatrix * at;
        return new NpcBox
        {
            Middle = to.MultiplyPoint3x4(part.sharedMesh.bounds.center), Half = Vector3.Scale(part.sharedMesh.bounds.extents, to.lossyScale),
            X = to.MultiplyVector(Vector3.right).normalized, Y = to.MultiplyVector(Vector3.up).normalized, Z = to.MultiplyVector(Vector3.forward).normalized,
        };
    }

    static CartPort PortOf(House house, int room, int port)
    {
        Transform inside = house.Rooms[room].transform, hole = house.Rooms[room].At(NightRing.PortName(room, port));
        var at = new RoomSpot(room, inside.InverseTransformPoint(hole.position), hole.eulerAngles.y - inside.eulerAngles.y);
        Door door = house.Doors.First(d => d.Room == room && d.Port == port).Door;
        Matrix4x4 to = Matrix4x4.TRS(at.At, Quaternion.Euler(0f, at.Turn, 0f), Vector3.one).inverse * inside.worldToLocalMatrix;
        (float leaves, float half) = (0f, door.Opening.x / 2f);
        Door.State was = door.Now;
        door.Show(new Door.State { IsOpen = true }, true);
        foreach (MeshFilter part in door.Leaves.SelectMany(leaf => leaf.GetComponentsInChildren<MeshFilter>()))
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = to.MultiplyPoint3x4(part.transform.TransformPoint(part.sharedMesh.bounds.center + Vector3.Scale(part.sharedMesh.bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
                (leaves, half) = (Mathf.Max(leaves, -corner.z), Mathf.Min(half, Mathf.Abs(corner.x)));
            }
        door.Show(was, true);
        return new CartPort { At = at.At, Turn = at.Turn, Wide = door.Opening.x, Leaves = leaves, Between = half * 2f };
    }


    // Every cell that the piece of the triangle between the floor and the top of the cart touches.
    static void Fill(CartThings.Floor floor, Vector3 a, Vector3 b, Vector3 c)
    {
        float low = floor.High + CartGround.Steps, high = floor.High + CartGround.High;
        if (Mathf.Max(a.y, b.y, c.y) < low || Mathf.Min(a.y, b.y, c.y) > high) return;
        List<Vector3> shape = Cut(Cut(new List<Vector3> { a, b, c }, 1, low, 1f), 1, high, -1f);
        if (shape.Count == 0) return;
        int first = Mathf.Max(0, Row(shape.Min(p => p.z))), last = Mathf.Min(floor.Deep - 1, Row(shape.Max(p => p.z)));
        for (int z = first; z <= last; z++)
        {
            List<Vector3> strip = Cut(Cut(shape, 2, floor.Back + z * CartGround.Cell, 1f), 2, floor.Back + (z + 1) * CartGround.Cell, -1f);
            if (strip.Count == 0) continue;
            int from = Mathf.Max(0, Mathf.FloorToInt((strip.Min(p => p.x) - floor.Left) / CartGround.Cell)), to = Mathf.Min(floor.Wide - 1, Mathf.FloorToInt((strip.Max(p => p.x) - floor.Left) / CartGround.Cell));
            for (int x = from; x <= to; x++) floor[z * floor.Wide + x] = true;
        }

        int Row(float z) => Mathf.FloorToInt((z - floor.Back) / CartGround.Cell);
    }

    // What is left of it on one side of a plane.
    static List<Vector3> Cut(List<Vector3> shape, int axis, float at, float way)
    {
        var left = new List<Vector3>();
        for (int i = 0; i < shape.Count; i++)
        {
            Vector3 p = shape[i], q = shape[(i + 1) % shape.Count];
            float dp = (p[axis] - at) * way, dq = (q[axis] - at) * way;
            if (dp >= 0f) left.Add(p);
            if (dp >= 0f != dq >= 0f && Mathf.Abs(dp - dq) > 1e-6f) left.Add(Vector3.Lerp(p, q, dp / (dp - dq)));
        }
        return left;
    }

    static Vector2 Reach(NpcBox box, Vector3 half) => new Vector2(
        Mathf.Abs(box.X.x) * half.x + Mathf.Abs(box.Y.x) * half.y + Mathf.Abs(box.Z.x) * half.z,
        Mathf.Abs(box.X.z) * half.x + Mathf.Abs(box.Y.z) * half.y + Mathf.Abs(box.Z.z) * half.z);

    static void Fill(NpcBox box, CartThings.Floor to, bool[] ground)
    {
        (float level, float left, float back, int wide, int deep) = (to.High, to.Left, to.Back, to.Wide, to.Deep);
        // What is thinner than a cell would fall between two of them.
        var half = new Vector3(Mathf.Max(box.Half.x, Thin), Mathf.Max(box.Half.y, Thin), Mathf.Max(box.Half.z, Thin));
        Vector2 reach = Reach(box, half);
        int x0 = Mathf.Max(0, Mathf.FloorToInt((box.Middle.x - reach.x - left) / CartGround.Cell)), x1 = Mathf.Min(wide - 1, Mathf.FloorToInt((box.Middle.x + reach.x - left) / CartGround.Cell));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((box.Middle.z - reach.y - back) / CartGround.Cell)), z1 = Mathf.Min(deep - 1, Mathf.FloorToInt((box.Middle.z + reach.y - back) / CartGround.Cell));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                Vector3 line = new Vector3(left + (x + 0.5f) * CartGround.Cell, 0f, back + (z + 0.5f) * CartGround.Cell) - box.Middle;
                float low = -Far, high = Far;
                if (!Cut(line, box.X, half.x, ref low, ref high) || !Cut(line, box.Y, half.y, ref low, ref high) || !Cut(line, box.Z, half.z, ref low, ref high) || low >= high) continue;
                ground[z * wide + x] |= Mathf.Abs(high - level) < Rolls + Thin - Mathf.Min(box.Half.y, Thin);
                if (high > level + Rolls + Thin - Mathf.Min(box.Half.y, Thin) && low < level + CartGround.High) to[z * wide + x] = true;
            }
    }

    // Where the plumb line goes in and out between two sides.
    static bool Cut(Vector3 line, Vector3 axis, float half, ref float low, ref float high)
    {
        float start = Vector3.Dot(line, axis);
        if (Mathf.Abs(axis.y) < 1e-4f) return Mathf.Abs(start) <= half;
        float a = (-half - start) / axis.y, b = (half - start) / axis.y;
        (low, high) = (Mathf.Max(low, Mathf.Min(a, b)), Mathf.Min(high, Mathf.Max(a, b)));
        return true;
    }
}
