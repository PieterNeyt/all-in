using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// How deep the cart of the cleaning lady goes into walls and furniture: her own rules in the real rooms, many nights after each other without waiting.
// bash AgentScripts/trial.sh Night TryCart TryCart.Nights "[20,600]" 1000
public static class TryCart
{
    const float Delta = 1f / 30f;
    // The cart as boxes in its own places, from low to high. See CartRooms.
    static readonly (Vector3 low, Vector3 high)[] Parts =
    {
        (new Vector3(-0.361f, 0.139f, -0.568f), new Vector3(0.361f, 0.987f, 0.798f)), (new Vector3(-0.37f, 0.554f, -0.672f), new Vector3(0.329f, 0.938f, -0.55f)), (new Vector3(-0.375f, 0.06f, -0.551f), new Vector3(0.375f, 0.3f, -0.25f)),
    };

    // Everything that is seen of one room, in its own places, as triangles in cells.
    class Things
    {
        const float Cell = 0.5f;
        readonly Dictionary<(int, int), List<(Vector3 a, Vector3 b, Vector3 c, string name)>> cells = new Dictionary<(int, int), List<(Vector3, Vector3, Vector3, string)>>();

        public Things(Room room, IEnumerable<Door> doors, float[] floors)
        {
            Transform inside = room.transform;
            foreach (MeshRenderer part in room.GetComponentsInChildren<MeshRenderer>())
            {
                if (!part.enabled || part.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || IsLoose(part) || part.GetComponentInParent<Door>() != null) continue;
                Add(part, inside, floors);
            }
            // The leaves as they stand open.
            foreach (Door door in doors)
            {
                Quaternion[] were = Array.ConvertAll(door.Leaves, l => l.localRotation), folds = Array.ConvertAll(door.Folds, l => l.localRotation);
                Door.State was = door.Now;
                door.Show(new Door.State { IsOpen = true }, true);
                foreach (MeshRenderer part in door.GetComponentsInChildren<MeshRenderer>()) if (part.enabled && !IsLoose(part) && part.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) Add(part, inside, floors);
                door.Show(was, true);
            }
        }

        // Locks of rooms that are shut now, loot, and what is only seen.
        static bool IsLoose(MeshRenderer part) => part.name is "Dark" or "Shadow" or "Bricks" or "Smoke" or "Threshold" || part.transform.parent.name.StartsWith("Lock ") || part.GetComponentInParent<RoomLock>() != null || part.GetComponentInParent<LootThing>() != null;

        void Add(MeshRenderer part, Transform inside, float[] floors)
        {
            Mesh mesh = part.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null || !mesh.isReadable) return;
            Matrix4x4 to = inside.worldToLocalMatrix * part.transform.localToWorldMatrix;
            Vector3[] points = Array.ConvertAll(mesh.vertices, v => to.MultiplyPoint3x4(v));
            int[] corners = mesh.triangles;
            string name = part.name + " < " + part.transform.parent.name;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 a = points[corners[i]], b = points[corners[i + 1]], c = points[corners[i + 2]];
                float low = Mathf.Min(a.y, b.y, c.y), high = Mathf.Max(a.y, b.y, c.y);
                if (!floors.Any(f => high > f + 0.06f && low < f + 1.8f)) continue;
                for (int x = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / Cell); x <= Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / Cell); x++)
                    for (int z = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / Cell); z <= Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / Cell); z++)
                    {
                        if (!cells.TryGetValue((x, z), out var list)) cells[(x, z)] = list = new List<(Vector3, Vector3, Vector3, string)>();
                        list.Add((a, b, c, name));
                    }
            }
        }

        static readonly List<Vector3> from = new List<Vector3>(), to = new List<Vector3>();

        // In metres, and of what.
        public float Deepest(Matrix4x4 cart, out string what)
        {
            what = "";
            float most = 0f;
            Matrix4x4 back = cart.inverse;
            Vector3 at = cart.GetPosition();
            for (int x = Mathf.FloorToInt((at.x - 0.9f) / Cell); x <= Mathf.FloorToInt((at.x + 0.9f) / Cell); x++)
                for (int z = Mathf.FloorToInt((at.z - 0.9f) / Cell); z <= Mathf.FloorToInt((at.z + 0.9f) / Cell); z++)
                {
                    if (!cells.TryGetValue((x, z), out var list)) continue;
                    foreach ((Vector3 a, Vector3 b, Vector3 c, string name) in list)
                    {
                        Vector3 p = back.MultiplyPoint3x4(a), q = back.MultiplyPoint3x4(b), r = back.MultiplyPoint3x4(c);
                        if (Mathf.Min(p.x, q.x, r.x) > 0.38f || Mathf.Max(p.x, q.x, r.x) < -0.38f || Mathf.Min(p.z, q.z, r.z) > 0.8f || Mathf.Max(p.z, q.z, r.z) < -0.68f || Mathf.Min(p.y, q.y, r.y) > 1f || Mathf.Max(p.y, q.y, r.y) < 0.04f) continue;
                        foreach ((Vector3 low, Vector3 high) in Parts)
                        {
                            float deep = Inside(p, q, r, low, high);
                            if (deep > most) (most, what) = (deep, name);
                        }
                    }
                }
            return most;
        }

        // How far the piece of this triangle inside the box is from its nearest side.
        static float Inside(Vector3 a, Vector3 b, Vector3 c, Vector3 low, Vector3 high)
        {
            from.Clear();
            from.Add(a);
            from.Add(b);
            from.Add(c);
            for (int axis = 0; axis < 3; axis++)
                for (int side = 0; side < 2; side++)
                {
                    to.Clear();
                    for (int i = 0; i < from.Count; i++)
                    {
                        Vector3 p = from[i], q = from[(i + 1) % from.Count];
                        float dp = side == 0 ? p[axis] - low[axis] : high[axis] - p[axis], dq = side == 0 ? q[axis] - low[axis] : high[axis] - q[axis];
                        if (dp >= 0f) to.Add(p);
                        if (dp >= 0f != dq >= 0f && Mathf.Abs(dp - dq) > 1e-6f) to.Add(Vector3.Lerp(p, q, dp / (dp - dq)));
                    }
                    if (to.Count == 0) return 0f;
                    from.Clear();
                    from.AddRange(to);
                }
            float most = 0f;
            for (int i = 0; i < from.Count; i++)
                foreach (Vector3 p in new[] { from[i], (from[i] + from[(i + 1) % from.Count]) / 2f })
                    most = Mathf.Max(most, Mathf.Min(p.x - low.x, high.x - p.x, Mathf.Min(p.z - low.z, high.z - p.z)));
            return most;
        }
    }

    // The real rooms, in a castle of another seed, with every door open.
    class World : IHunterWorld
    {
        readonly HunterCastle castle;
        public int[] Order;
        readonly bool[] opened;
        public World(HunterCastle castle, int[] order, bool[] opened) => (this.castle, Order, this.opened) = (castle, order, opened);
        public int Rooms => castle.Rooms;
        public NpcGround Ground(int room) => castle.Ground(room);
        public void Size(int room, out Vector3 low, out Vector3 high) => castle.Size(room, out low, out high);
        public int Behind(int room, int port, out int own) => NightRing.Behind(Order, room, port, out own);
        public bool IsDoorOpen(int room, int port) => true;
        public void Open(int room, int port) { }
        public List<(int room, int port)> Way(int from, int to) => NightRing.Way(Order, opened, from, to);
        public bool IsClear(int room, Vector3 a, Vector3 b) => castle.IsClear(room, a, b);
        public bool IsLit(int room, Vector3 at) => false;
        public IReadOnlyList<HunterPlace> Places(int room) => castle.Places(room);
    }

    static T Of<T>(object from, string name) => (T)from.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(from);

    static Things[] ThingsOf(House house) => Enumerable.Range(0, house.Rooms.Length).Select(i => house.Rooms[i] == null ? null : new Things(house.Rooms[i], house.Doors.Where(d => d.Room == i).Select(d => d.Door), i == NightRing.Hall ? new[] { 0f, 5.4f } : new[] { 0f })).ToArray();

    public static async Task<string> Nights(int nights, float seconds)
    {
        for (float t = Time.realtimeSinceStartup + 60f; !(NightHands.IsPlaying && Crew.Now.Mine.HasControl) && Time.realtimeSinceStartup < t;) await Awaitable.NextFrameAsync();
        var said = new StringBuilder("\n");
        House house = House.Now;
        var watch = Stopwatch.StartNew();
        Things[] things = ThingsOf(house);
        said.AppendLine($"rooms read in {watch.ElapsedMilliseconds} ms");
        var castle = new HunterCastle(house);
        bool[] all = Array.ConvertAll(house.Rooms, r => r != null);
        RoomSpot[] hooks = NightTied.Now.Hooks.Select(h => new RoomSpot(h.Room, house.Rooms[h.Room].transform.InverseTransformPoint(h.transform.position))).ToArray();
        // By room: how many looks, how many of those in something, and how deep, empty and loaded.
        var looks = new int[house.Rooms.Length, 2]; var bad = new int[house.Rooms.Length, 2]; var deepest = new float[house.Rooms.Length, 2];
        var worst = new Dictionary<string, (float deep, int often)>();
        var doors = new HashSet<(int, int)>();
        int stuck = 0, tipped = 0, hangs = 0, took = 0, lunges = 0;
        CartGround[] grounds = CartGround.Of(Maid.Now.Things, house.Rooms.Length);
        said.AppendLine($"grounds at {watch.ElapsedMilliseconds} ms");
        for (int i = 0; i < grounds.Length; i++) if (grounds[i] != null) foreach (CartPort p in grounds[i].Ports) if (house.Rooms[i].Bounds.Contains(p.At + Vector3.up + Quaternion.Euler(0f, p.Turn, 0f) * Vector3.forward * 0.6f)) said.AppendLine($"PORT of {i} at {p.At} turn {p.Turn} looks IN, wide {p.Wide} leaves {p.Leaves}");
        said.AppendLine($"leaves {string.Join(" ", grounds.Where(g => g != null).SelectMany(g => g.Ports).Select(p => $"{p.Wide:0.0}/{p.Leaves:0.00}/{p.Between:0.00}").Distinct())}");
        var where = new List<string>();
        var stepping = new Stopwatch(); double longest = 0.0; float thinks = 0f;
        var stucks = new List<string>();
        for (int n = 0; n < nights; n++)
        {
            var world = new World(castle, house.Deal((uint)(1000 + n * 7919), all), all);
            var chance = new System.Random(n);
            var floor = new MaidFloorRules(world, new MaidFloorState(), NightRing.Bedroom, hooks, n);
            var state = new MaidState();
            var hung = new HashSet<int>();
            var rules = new MaidRules(world, grounds, Maid.Now.Things, state, floor, hooks, n);
            var guests = Enumerable.Range(0, 4).Select(_ => new MaidGuest { Hidden = -1 }).ToArray();
            void HideAway(int body)
            {
                var places = Enumerable.Range(0, world.Rooms).Where(r => floor.IsHers(r)).SelectMany(r => world.Places(r)).Where(p => guests.All(g => g.Hidden != p.Code)).ToList();
                HunterPlace place = places[chance.Next(places.Count)];
                guests[body] = new MaidGuest { IsLoose = true, Hidden = place.Code, At = new RoomSpot(HunterPlace.RoomOf(place.Code), place.Front) };
            }
            // The last one stands about, where she can see him.
            for (int i = 0; i < 3; i++) HideAway(i);
            void StandAbout()
            {
                int r; Vector3 at;
                do { r = chance.Next(world.Rooms); if (floor.IsHers(r)) { world.Size(r, out Vector3 low, out Vector3 high); if (world.Ground(r).Stands(new Vector3(Mathf.Lerp(low.x, high.x, (float)chance.NextDouble()), 0f, Mathf.Lerp(low.z, high.z, (float)chance.NextDouble())), 0.4f, out at)) break; } } while (true);
                guests[3] = new MaidGuest { IsLoose = true, Hidden = -1, At = new RoomSpot(r, at) };
            }
            StandAbout();
            rules.Took = body => { guests[body].Hidden = -1; took++; };
            rules.Hangs = (body, hook) => { hangs++; HideAway(body); };
            floor.Begin();
            if (!rules.Begin(guests)) { said.AppendLine($"night {n} did not begin"); continue; }
            MaidLook her = Object.Instantiate(Maid.Now.Look);
            her.gameObject.SetActive(true);
            // Where her room stands in a world of this trial, and the one she came from.
            Matrix4x4 stands = Matrix4x4.identity, stood = default;
            int room = state.At.Room, from = -1, step = 0;
            Vector3 last = state.At.At;
            var moods = new HashSet<MaidMood>();
            int gave = 0;
            for (float t = 0f; t < seconds; t += Delta, step++)
            {
                if (rules.Stuck != gave) { gave = rules.Stuck; stucks.Add($"night {n} at {t:0}: {rules.Mind()} in {state.At.Room} cart {state.Cart.At} {Mathf.Repeat(state.Cart.Turn, 360f):0} through {Of<int>(rules, "through")} exit {Of<int>(rules, "exit")} looked at {Of<System.Collections.IList>(Of<CartWay>(rules, "search"), "nodes").Count}"); }
                if (step % 1800 == 0 && state.Load != 3) StandAbout();
                if (state.Mood == MaidMood.Lunges && !moods.Contains(MaidMood.Lunges)) lunges++;
                moods.Clear(); moods.Add(state.Mood);
                if (state.Load >= 0) guests[state.Load].At = state.At;
                stepping.Restart();
                rules.Step(Delta, guests, new RoomSpot(-1, Vector3.zero), false);
                longest = Math.Max(longest, stepping.Elapsed.TotalMilliseconds);
                if (Of<bool>(rules, "isThinking")) thinks += Delta;
                floor.Step(Delta, r => false);
                if (step % 300 == 0)
                {
                    System.IO.Directory.CreateDirectory("Temp/Shots");
                    System.IO.File.AppendAllText("Temp/Shots/cart-goes.txt", $"{watch.Elapsed.TotalSeconds:0} s: night {n} at {t:0}: {rules.Mind()}, in {state.At.Room}, longest {longest:0} ms, thought {thinks:0} s\n");
                    await Awaitable.NextFrameAsync();
                }
                if (state.At.Room != room)
                {
                    int port = Enumerable.Range(0, NightRing.Ports(room)).First(p => world.Behind(room, p, out int o) == state.At.Room);
                    world.Behind(room, port, out int own);
                    doors.Add((room, port));
                    RoomSpot a = house.PortOf(room, port), b = house.PortOf(state.At.Room, own);
                    (stood, from) = (stands, room);
                    stands = stands * Matrix4x4.TRS(a.At, Quaternion.Euler(0f, a.Turn + 180f, 0f), Vector3.one) * Matrix4x4.TRS(b.At, Quaternion.Euler(0f, b.Turn, 0f), Vector3.one).inverse;
                    room = state.At.Room;
                }
                Vector3 now = stands.MultiplyPoint3x4(state.At.At);
                her.CartAt = (stands.MultiplyPoint3x4(state.Cart.At), stands.rotation.eulerAngles.y + state.Cart.Turn);
                her.Move(Maid.Pose(state), now, stands.rotation.eulerAngles.y + state.At.Turn, (now - last).magnitude / Delta, Delta);
                last = now;
                if (state.Load < 0 && state.Freed >= 0) { if (state.IsTipped) tipped++; HideAway(state.Freed); state.Freed = -1; }
                if (step % 6 != 0) continue;
                int loaded = state.Load >= 0 ? 1 : 0;
                looks[room, loaded]++;
                float deep = Look(room, stands, out string what), before = from < 0 ? 0f : Look(from, stood, out what);
                if (from >= 0 && before <= deep) Look(room, stands, out what);
                float most = Mathf.Max(deep, before);
                if (most < 0.005f) continue;
                bad[room, loaded]++;
                deepest[room, loaded] = Mathf.Max(deepest[room, loaded], most);
                string key = $"{house.Rooms[deep >= before ? room : from].Name}: {what}";
                worst.TryGetValue(key, out var old);
                worst[key] = (Mathf.Max(old.deep, most), old.often + 1);
                if (old.often < 1) where.Add($"{key} {most * 100f:0} cm: {state.Mood} in {state.At.Room} cart {state.Cart.At} {state.Cart.Turn:0} her {state.At.At}, {rules.Mind()}, gaps {string.Join(" ", new[] { 1.1f, 0.7f, 0.3f, -0.14f }.Select(z => grounds[state.Cart.Room].Gap(Mathf.Max(0, grounds[state.Cart.Room].LevelOf(state.Cart.At.y)), CartPose.On(state.Cart.At, state.Cart.Turn, z), -1).ToString("0.00")))}");

                float Look(int number, Matrix4x4 place, out string name)
                {
                    Matrix4x4 local = place.inverse * her.Cart.Find("Tilt").localToWorldMatrix * Matrix4x4.Translate(-new Vector3(0f, MaidCart.Wheel, MaidCart.AxleZ));
                    return things[number].Deepest(local, out name);
                }
            }
            stuck += rules.Stuck;
            Object.Destroy(her.gameObject);
            await Awaitable.NextFrameAsync();
        }
        int total = 0, wrong = 0;
        for (int i = 0; i < house.Rooms.Length; i++)
            for (int k = 0; k < 2; k++)
            {
                (total, wrong) = (total + looks[i, k], wrong + bad[i, k]);
                if (looks[i, k] > 0) said.AppendLine($"{house.Rooms[i].Name} {(k == 0 ? "empty" : "loaded")}: {looks[i, k]} looks, {100f * bad[i, k] / looks[i, k]:0.0}% in something, deepest {deepest[i, k] * 100f:0} cm");
            }
        said.AppendLine($"ALL {nights} nights of {seconds:0} s: {total} looks, {wrong} in something ({100f * wrong / total:0.00}%), {doors.Count} doors, gave up {stuck}, tipped out {tipped}, on hooks {hangs}, taken {took}, lunges {lunges}, longest step {longest:0.0} ms, stood still thinking {thinks:0} s; {watch.Elapsed.TotalSeconds:0} s");
        foreach (var one in worst.OrderByDescending(w => w.Value.often).Take(30)) said.AppendLine($"  {one.Value.often}x to {one.Value.deep * 100f:0} cm  {one.Key}");
        foreach (string one in where.Concat(stucks.Take(40))) said.AppendLine(one);
        System.IO.Directory.CreateDirectory("Temp/Shots");
        System.IO.File.WriteAllText("Temp/Shots/cart.txt", said.ToString());
        return said.ToString();
    }
}
