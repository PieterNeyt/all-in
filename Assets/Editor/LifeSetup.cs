using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

// Editor: finds in every room where rats can run, where moths have a flame and where a spider can hang, and puts the small life in the scene. Called by NightSetup.
public static class LifeSetup
{
    const string HolesPath = "Assets/Rooms/Rat holes.asset";
    const float Cell = 0.05f, Clear = 0.1f, Step = LifePlaces.Step, FromPort = 1.1f, HolesApart = 1.8f, Open = 0.2f;
    const int MostHoles = 10, MostCrossings = 28, MostDrops = 12, MostBodies = 10;

    // The open floor of one room, in cells.
    class Floor
    {
        public Vector3 Low;
        public float Level;
        public int Wide, Deep;
        public bool[] IsFree;
        public float[] High, Far;

        public int At(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x - Low.x) / Cell), z = Mathf.FloorToInt((p.z - Low.z) / Cell);
            return x < 0 || z < 0 || x >= Wide || z >= Deep ? -1 : z * Wide + x;
        }

        public Vector3 Place(int i) => new Vector3(Low.x + (i % Wide + 0.5f) * Cell, High[i], Low.z + (i / Wide + 0.5f) * Cell);
        public bool Has(Vector3 p) => At(p) is int i && i >= 0 && IsFree[i];

        public bool HasLine(Vector3 a, Vector3 b, float room = 0f, float ends = 0f)
        {
            float length = Vector3.Distance(a, b);
            int steps = Mathf.CeilToInt(length / (Cell * 0.5f));
            for (int k = 0; k <= steps; k++)
            {
                float along = length * k / Mathf.Max(1, steps);
                int i = At(Vector3.Lerp(a, b, along / Mathf.Max(length, 1e-4f)));
                if (i < 0 || !IsFree[i] || along > ends && along < length - ends && Far[i] < room) return false;
            }
            return true;
        }
    }

    public static string Add(House house)
    {
        AssetDatabase.DeleteAsset(HolesPath);
        var life = new GameObject("Small life").AddComponent<SmallLife>();
        life.Rooms = new LifePlaces[house.Rooms.Length];
        var report = new List<string>();
        for (int i = 0; i < house.Rooms.Length; i++)
        {
            // Everything small in there has been eaten, or knows better.
            if (house.Rooms[i] == null || i == NightRing.Glutton || NightRooms.All[i].Has(RoomIs.Strange)) continue;
            life.Rooms[i] = AddTo(house.Rooms[i]);
            if (life.Rooms[i] == null)
            {
                report.Add($"{house.Rooms[i].Name}: no walls for rats");
                continue;
            }
            report.Add($"{house.Rooms[i].Name}: line {life.Rooms[i].Line.Length / 3 * Step:0} m, {life.Rooms[i].Holes.Length} holes, {life.Rooms[i].Crossings.Length} crossings, {life.Rooms[i].Flames.Length} flames, {life.Rooms[i].Drops.Length} drops, {life.Rooms[i].Rats} rats");
        }
        // The bedroom is a safe place, but not a clean one.
        life.Rooms[NightRing.Bedroom].Rats = 2;
        life.Bodies = Enumerable.Range(0, MostBodies).Select(_ => CastleSetup.Put(LifeModels.RatName, life.transform).GetComponent<RatBody>()).ToArray();
        (life.Clay, life.Moth, life.Spider, life.Legs, life.Thread) = (Model.Clay(), LifeModels.MeshOf("Moth"), LifeModels.MeshOf("Spider"), LifeModels.MeshOf("Legs"), LifeModels.MeshOf("Thread"));
        return string.Join("\n", report);
    }

    public static LifePlaces AddTo(Room room)
    {
        RoomRays rays = RoomRays.Of(room.transform);
        Vector3[] ports = Array.ConvertAll(room.Ports, p => room.transform.InverseTransformPoint(p.At.position));
        Floor floor = FloorOf(room, rays, ports);
        Vector3[] line = Around(floor);
        var chance = new System.Random(room.Name.Length * 31 + line.Length);
        var places = room.gameObject.AddComponent<LifePlaces>();
        places.Line = line.SelectMany(p => new[] { p.x, p.y, p.z }).Select(v => checked((short)Mathf.RoundToInt(v * 1000f))).ToArray();
        places.Holes = HolesOf(line, rays, ports, chance);
        if (places.Holes.Length < 2)
        {
            UnityEngine.Object.DestroyImmediate(places);
            return null;
        }
        places.Crossings = CrossingsOf(line, floor, chance);
        places.Flames = FlamesOf(room, rays);
        places.Drops = DropsOf(line, rays, places.Flames, ports, chance);
        places.Rats = Mathf.Clamp(Mathf.RoundToInt(line.Length * Step / 9f), 3, 6);
        PutHoles(room, places);
        return places;
    }

    // ---- The floor

    static Floor FloorOf(Room room, RoomRays rays, Vector3[] ports)
    {
        Bounds bounds = room.Bounds;
        // The door of the witch room is far above its floor.
        float port = Mathf.Min(0f, ports.Min(p => p.y));
        // What most of the floor has, tables do not count for that much.
        var heights = new Dictionary<int, int>();
        for (float x = bounds.min.x; x < bounds.max.x; x += 0.2f)
            for (float z = bounds.min.z; z < bounds.max.z; z += 0.2f)
                if (rays.Shoot(new Vector3(x, port + 1.2f, z), Vector3.down, 3f, out RoomRays.Hit hit) && !hit.IsBack)
                {
                    int high = Mathf.RoundToInt((port + 1.2f - hit.Far) / 0.02f);
                    heights[high] = heights.TryGetValue(high, out int count) ? count + 1 : 1;
                }
        float level = heights.OrderByDescending(h => h.Value).First().Key * 0.02f;
        var floor = new Floor { Low = bounds.min, Level = level, Wide = Mathf.CeilToInt(bounds.size.x / Cell), Deep = Mathf.CeilToInt(bounds.size.z / Cell) };
        int all = floor.Wide * floor.Deep;
        (floor.IsFree, floor.High, floor.Far) = (new bool[all], new float[all], new float[all]);
        Vector3[] ways = Enumerable.Range(0, 12).Select(k => Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward).ToArray();
        Parallel.For(0, all, i =>
        {
            Vector3 p = floor.Place(i);
            p.y = level + 0.17f;
            if (!rays.Shoot(p, Vector3.down, 0.24f, out RoomRays.Hit hit) || hit.IsBack || hit.Far < 0.12f) return;
            floor.High[i] = p.y - hit.Far;
            foreach (float high in new[] { 0.06f, 0.12f })
                foreach (Vector3 way in ways)
                    if (rays.Shoot(new Vector3(p.x, level + high, p.z), way, Clear, out _)) return;
            floor.IsFree[i] = true;
        });
        // What the game draws itself is not in the room now: the chairs of the crowd.
        if (room.GetComponent<ChairCrowd>() != null)
            foreach (BoxCollider box in room.transform.Find("Solid").GetComponentsInChildren<BoxCollider>().Where(b => b.name == "Chair")) Block(floor, room.transform.InverseTransformPoint(box.transform.TransformPoint(box.center)), 0.4f);
        // Loot can lie there.
        foreach (Stash stash in room.GetComponentsInChildren<Stash>(true))
        {
            Vector3 at = room.transform.InverseTransformPoint(stash.transform.position);
            if (Mathf.Abs(at.y - level) < 0.15f && stash.Kind == StashKind.Open) Block(floor, at, 0.2f);
        }
        KeepLargest(floor);
        Measure(floor);
        return floor;
    }

    static void Block(Floor floor, Vector3 at, float wide)
    {
        for (int i = 0; i < floor.IsFree.Length; i++) if (floor.IsFree[i] && Flat(floor.Place(i) - at).magnitude < wide) floor.IsFree[i] = false;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    static IEnumerable<int> Beside(Floor floor, int i)
    {
        int x = i % floor.Wide, z = i / floor.Wide;
        if (x > 0) yield return i - 1;
        if (x < floor.Wide - 1) yield return i + 1;
        if (z > 0) yield return i - floor.Wide;
        if (z < floor.Deep - 1) yield return i + floor.Wide;
    }

    static void KeepLargest(Floor floor)
    {
        var known = new bool[floor.IsFree.Length];
        var best = new List<int>();
        for (int i = 0; i < known.Length; i++)
        {
            if (known[i] || !floor.IsFree[i]) continue;
            var piece = new List<int> { i };
            known[i] = true;
            for (int k = 0; k < piece.Count; k++)
                foreach (int n in Beside(floor, piece[k]))
                    if (!known[n] && floor.IsFree[n] && Mathf.Abs(floor.High[n] - floor.High[piece[k]]) < 0.04f)
                    {
                        known[n] = true;
                        piece.Add(n);
                    }
            if (piece.Count > best.Count) best = piece;
        }
        Array.Clear(floor.IsFree, 0, floor.IsFree.Length);
        foreach (int i in best) floor.IsFree[i] = true;
    }

    // How far every cell is from what is not free, up to half a metre.
    static void Measure(Floor floor)
    {
        var line = new Queue<int>();
        for (int i = 0; i < floor.Far.Length; i++)
        {
            floor.Far[i] = floor.IsFree[i] ? 0.5f : 0f;
            if (!floor.IsFree[i]) line.Enqueue(i);
        }
        while (line.Count > 0)
        {
            int i = line.Dequeue();
            foreach (int n in Beside(floor, i))
                if (floor.Far[n] > floor.Far[i] + Cell)
                {
                    floor.Far[n] = floor.Far[i] + Cell;
                    line.Enqueue(n);
                }
        }
    }

    // ---- The line along the walls

    static Vector3[] Around(Floor floor)
    {
        // Around the outside of the open floor, with the wall at one hand.
        int start = Array.IndexOf(floor.IsFree, true);
        int[] stepX = { 1, 1, 0, -1, -1, -1, 0, 1 }, stepZ = { 0, 1, 1, 1, 0, -1, -1, -1 };
        bool IsFree(int x, int z) => x >= 0 && z >= 0 && x < floor.Wide && z < floor.Deep && floor.IsFree[z * floor.Wide + x];
        var cells = new List<int>();
        int cx = start % floor.Wide, cz = start / floor.Wide, way = 0;
        (int x, int z, int way) first = (-1, -1, -1);
        for (int guard = 0; guard < floor.IsFree.Length * 4; guard++)
        {
            int next = -1;
            for (int k = 0; k < 8 && next < 0; k++)
            {
                int turn = (way + 5 + k) % 8;
                if (IsFree(cx + stepX[turn], cz + stepZ[turn])) next = turn;
            }
            if (next < 0) throw new InvalidOperationException("The floor is one cell.");
            if (first.way < 0) first = (cx, cz, next);
            else if (first == (cx, cz, next)) break;
            cells.Add(cz * floor.Wide + cx);
            (cx, cz, way) = (cx + stepX[next], cz + stepZ[next], next);
        }
        List<Vector3> line = Shorten(cells.ConvertAll(floor.Place), floor);
        line = Even(line, Step);
        for (int round = 0; round < 24; round++)
            for (int i = 0; i < line.Count; i++)
            {
                Vector3 to = Vector3.Lerp(line[i], (line[(i + line.Count - 1) % line.Count] + line[(i + 1) % line.Count]) / 2f, 0.5f);
                if (floor.Has(to)) line[i] = to;
            }
        return Even(line, Step).ToArray();
    }

    // No nooks where a rat would have to turn on the spot.
    static List<Vector3> Shorten(List<Vector3> line, Floor floor)
    {
        const float Nook = 1.6f;
        for (bool isShorter = true; isShorter;)
        {
            isShorter = false;
            for (int i = 0; i < line.Count; i++)
            {
                float along = 0f;
                int best = 0;
                for (int k = 1; k < line.Count / 2 && along < Nook; k++)
                {
                    Vector3 to = line[(i + k) % line.Count];
                    along += Flat(to - line[(i + k - 1) % line.Count]).magnitude;
                    if (k > 1 && Flat(to - line[i]).magnitude < along * 0.55f && floor.HasLine(line[i], to)) best = k;
                }
                if (best == 0 || i + best >= line.Count) continue;
                line.RemoveRange(i + 1, best - 1);
                isShorter = true;
            }
        }
        return line;
    }

    static List<Vector3> Even(List<Vector3> line, float step)
    {
        float whole = 0f;
        for (int i = 0; i < line.Count; i++) whole += Vector3.Distance(line[i], line[(i + 1) % line.Count]);
        int count = Mathf.RoundToInt(whole / step);
        var even = new List<Vector3>();
        float gone = 0f;
        for (int i = 0; i < line.Count; i++)
        {
            Vector3 a = line[i], b = line[(i + 1) % line.Count];
            float length = Vector3.Distance(a, b);
            while (even.Count < count && even.Count * whole / count < gone + length) even.Add(Vector3.Lerp(a, b, (even.Count * whole / count - gone) / length));
            gone += length;
        }
        return even;
    }

    // ---- What there is along it

    static LifePlaces.Hole[] HolesOf(Vector3[] line, RoomRays rays, Vector3[] ports, System.Random chance)
    {
        var holes = new List<LifePlaces.Hole>();
        foreach (int i in Enumerable.Range(0, line.Length).OrderBy(_ => chance.Next()))
        {
            if (holes.Count == MostHoles) break;
            Vector3 at = line[i], along = Flat(line[(i + 2) % line.Length] - line[(i + line.Length - 2) % line.Length]).normalized, wall = -Inside(along);
            if (ports.Any(p => Flat(p - at).magnitude < FromPort) || holes.Any(h => Flat(h.Mouth - at).magnitude < HolesApart)) continue;
            float Far(float up, float aside) => rays.Shoot(at + Vector3.up * up + along * aside, wall, 0.4f, out RoomRays.Hit hit) ? hit.Far : 9f;
            float left = Far(0.04f, -0.06f), right = Far(0.04f, 0.06f), middle = Far(0.04f, 0f), top = Far(0.12f, 0f);
            float nearest = Mathf.Min(Mathf.Min(left, right), Mathf.Min(middle, top));
            // Flat, and a real wall above it, not the side of a cupboard.
            if (Mathf.Max(Mathf.Max(left, right), Mathf.Max(middle, top)) > nearest + 0.035f || nearest > 0.24f || Mathf.Min(Far(0.5f, 0f), Far(1f, 0f)) < nearest - 0.02f || Mathf.Max(Far(0.5f, 0f), Mathf.Max(Far(1f, 0f), Far(1.8f, 0f))) > nearest + 0.14f) continue;
            Vector3 straight = (along + wall * ((right - left) / 0.12f)).normalized;
            wall = -Inside(straight);
            holes.Add(new LifePlaces.Hole { Mouth = at + wall * (nearest - 0.004f), In = wall, At = i });
        }
        return holes.ToArray();
    }

    // The line goes around with the open floor on this side.
    static Vector3 Inside(Vector3 along) => new Vector3(-along.z, 0f, along.x);

    static LifePlaces.Crossing[] CrossingsOf(Vector3[] line, Floor floor, System.Random chance)
    {
        var all = new List<LifePlaces.Crossing>();
        for (int k = 0; k < 6000 && all.Count < MostCrossings; k++)
        {
            int a = chance.Next(line.Length), b = chance.Next(line.Length);
            float far = Flat(line[a] - line[b]).magnitude;
            if (far < 1.4f || far > 6f || all.Any(c => Flat(line[c.From] - line[a]).magnitude + Flat(line[c.To] - line[b]).magnitude < 2.2f) || !floor.HasLine(line[a], line[b], Open, 0.35f)) continue;
            all.Add(new LifePlaces.Crossing { From = a, To = b });
        }
        return all.ToArray();
    }

    static LifePlaces.Flame[] FlamesOf(Room room, RoomRays rays)
    {
        Flicker[] candles = room.GetComponentsInChildren<Flicker>(true);
        return room.Lamps.Where(l => l != null && l.type != LightType.Directional).Select(lamp =>
        {
            Vector3 at = lamp.transform.position;
            foreach (Flicker candle in candles.Where(c => c.Lamp == lamp && c.Flames.Length > 0))
            {
                Vector3 flame = candle.Flames.Aggregate(Vector3.zero, (sum, f) => sum + f.position) / candle.Flames.Length;
                if (Vector3.Distance(flame, at) < 0.8f) at = flame;
            }
            at = room.transform.InverseTransformPoint(at);
            Vector3 open = Vector3.zero;
            for (int k = 0; k < 64; k++)
            {
                Vector3 way = Quaternion.Euler(-60f + 40f * (k % 4), k * 22.5f, 0f) * Vector3.forward;
                open += way * (rays.Shoot(at + way * 0.05f, way, 0.7f, out RoomRays.Hit hit) ? hit.Far : 0.7f);
            }
            Vector3 middle = at + Vector3.ClampMagnitude(open / 20f, 0.22f) + Vector3.up * 0.04f;
            float wide = 0.4f;
            for (int k = 0; k < 64; k++)
            {
                Vector3 way = Quaternion.Euler(-60f + 40f * (k % 4), k * 22.5f, 0f) * Vector3.forward;
                if (rays.Shoot(middle, way, wide, out RoomRays.Hit hit) && Vector3.Angle(way, at - middle) > 50f) wide = Mathf.Min(wide, hit.Far);
            }
            return new LifePlaces.Flame { Lamp = lamp, Middle = middle, Wide = wide };
        }).Where(f => f.Wide > 0.1f).ToArray();
    }

    static LifePlaces.Drop[] DropsOf(Vector3[] line, RoomRays rays, LifePlaces.Flame[] flames, Vector3[] ports, System.Random chance)
    {
        var drops = new List<LifePlaces.Drop>();
        for (int k = 0; k < 4000 && drops.Count < MostDrops; k++)
        {
            int i = chance.Next(line.Length);
            Vector3 along = Flat(line[(i + 2) % line.Length] - line[(i + line.Length - 2) % line.Length]).normalized;
            Vector3 at = line[i] + Inside(along) * Mathf.Lerp(0.3f, 0.9f, (float)chance.NextDouble()), eye = at + Vector3.up * 1.6f;
            if (drops.Any(d => Flat(d.Top - at).magnitude < 1.4f) || ports.Any(p => Flat(p - at).magnitude < 1.4f)) continue;
            if (flames.Length > 0 && flames.Min(f => Vector3.Distance(f.Middle, eye)) > 3.5f) continue;
            if (!rays.Shoot(eye, Vector3.up, 5f, out RoomRays.Hit roof) || roof.IsBack || roof.Far < 0.7f) continue;
            bool isOpen = true;
            for (int n = 0; n < 24 && isOpen; n++) isOpen = !rays.Shoot(eye + Vector3.up * ((n / 8) * roof.Far * 0.4f - 0.2f), Quaternion.Euler(0f, n * 45f, 0f) * Vector3.forward, 0.12f, out _);
            if (isOpen) drops.Add(new LifePlaces.Drop { Top = eye + Vector3.up * roof.Far, Length = roof.Far + Mathf.Lerp(-0.25f, 0.2f, (float)chance.NextDouble()) });
        }
        return drops.ToArray();
    }

    // All holes of a room are one mesh.
    static void PutHoles(Room room, LifePlaces places)
    {
        Sculpt sculpt = LifeModels.Holes(places.Holes);
        Mesh mesh = sculpt.ToMesh($"{room.Name} rat holes");
        if (AssetDatabase.LoadMainAssetAtPath(HolesPath) == null) AssetDatabase.CreateAsset(mesh, HolesPath);
        else AssetDatabase.AddObjectToAsset(mesh, HolesPath);
        var holes = new GameObject("Rat holes", typeof(MeshFilter), typeof(MeshRenderer));
        holes.transform.SetParent(room.transform, false);
        holes.GetComponent<MeshFilter>().sharedMesh = mesh;
        var look = holes.GetComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (Model.Clay(), UnityEngine.Rendering.ShadowCastingMode.Off);
    }
}
