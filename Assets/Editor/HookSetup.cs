using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor: the hooks and chains and the crosses in every room upstairs, for whoever was caught. Called by NightSetup when everything else stands in the rooms, because it measures where a body can hang.
public static class HookSetup
{
    // In a room, and how many of those are crosses; and in how many rooms there has to be one.
    const int Least = 3, Most = 4, Crosses = 2, CrossRooms = 3, Tries = 150;
    // Grid of places to look at; how far apart they hang; how high a ceiling may be; from ankle to sole.
    const float Step = 0.25f, Apart = 2f, Highest = 16f, Sole = 0.1f, HeadFree = 0.47f;
    // A hanging body with a bit of swing, and somebody who stands a metre before it.
    const float BodyWide = 0.42f, SwingWide = 0.5f, Before = 1f, HelperWide = 0.34f, HelperTall = 1.95f;
    // Free before a door: from the outer face of the wall.
    const float DoorHalf = 1.5f, DoorDeep = 2.3f, FromSpots = 0.55f;
    // The pendulum swings along x through the whole clock room, and the bells of the crypt hang in the middle.
    const float Pendulum = 1.7f, FromCords = 0.6f, FromBells = 1.5f;
    // How much room there is around a place on the ground, from much to only just.
    static readonly float[] Clears = { 1.1f, 0.85f, 0.6f, 0.37f };
    // A cross needs a bare piece of wall: half as wide, so high, and with no deeper hollows. The minion clings above it. The floor of whoever comes off it is this far from the wall, and so far out nothing is in his way.
    const float CrossHalf = 0.5f, CrossHigh = 2.15f, Even = 0.14f, MinionHigh = 3.3f, FromWall = 0.5f, CrossFree = 0.75f;
    static readonly Rect BelowTable = Rect.MinMaxRect(UpsideRoom.Table.xMin - 0.6f, UpsideRoom.Table.yMin - 1.4f, UpsideRoom.Table.xMax + 1.2f, UpsideRoom.Table.yMax + 0.4f);
    // Parts of a shell that turn or swing.
    static readonly string[] Moving = { "Wheel", "Great wheel", "Pendulum", "Weight" };

    class Place
    {
        // On the floor below, on the ceiling, and where the chain hangs. All in the room.
        public Vector3 Floor, Ceiling, Down, Top, Way;
        // Then Top is its foot against the wall.
        public bool IsCross;
        public int Pairs;
        public float Clear;
        // Where the body is.
        public Vector3 Body => IsCross ? (Floor + Top) / 2f : Floor;
        public float Ring => Top.y - Pairs * MinionModels.PairLong - MinionModels.IronLong;
    }

    // The head of the tallest hangs half a metre above the floor.
    static float Low => new[] { Physique.Thin, Physique.Big, Physique.Small, Physique.Broad }.Max(p => p.Tall) - Sole + HeadFree;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Far(Vector3 a, Vector3 b) => V(a.x - b.x, 0f, a.z - b.z).magnitude;

    public static string Add(House house)
    {
        var tied = Object.FindAnyObjectByType<NightTied>(FindObjectsInactive.Include) ?? throw new InvalidOperationException("NightBegin has to come before the hooks.");
        Physics.SyncTransforms();
        var hooks = new List<Hook>();
        var report = new List<string>();
        for (int i = 0; i < house.Rooms.Length; i++)
        {
            if (house.Rooms[i] == null || i == NightRing.Hall || i == NightRing.Bedroom || i == NightRing.Ritual || i == NightRing.Glutton || NightRooms.All[i].Has(RoomIs.Slim) || NightRooms.All[i].Has(RoomIs.Strange) && !house.Rooms[i].IsUpside) continue;
            Hook[] here = new Finder(house.Rooms[i], i).Places().Select(p => p.IsCross ? Nail(house.Rooms[i].transform, i, p) : Hang(house.Rooms[i].transform, i, p)).ToArray();
            hooks.AddRange(here);
            report.Add($"{house.Rooms[i].Name}: {string.Join(", ", here.Select(h => $"{h.transform.localPosition} {(h.IsCross ? "cross" : $"ring {h.High:F2} chain {h.Top.position.y - h.Ring.position.y:F1}")}"))}");
        }
        int withCross = hooks.Where(h => h.IsCross).Select(h => h.Room).Distinct().Count();
        if (withCross < CrossRooms) throw new InvalidOperationException($"Only {withCross} rooms have a wall for a cross, and {CrossRooms} need one.\n{string.Join("\n", report)}");
        tied.Hooks = hooks.ToArray();
        Debug.Log("Hooks\n" + string.Join("\n", report));
        return $"{hooks.Count(h => !h.IsCross)} hooks, {hooks.Count(h => h.IsCross)} crosses";
    }

    static Hook Hang(Transform room, int number, Place place)
    {
        var hook = new GameObject("Hook").AddComponent<Hook>();
        hook.transform.SetParent(room, false);
        hook.transform.SetLocalPositionAndRotation(place.Floor, Quaternion.LookRotation(place.Way));
        Transform mount = CastleSetup.Put(MinionModels.HookPlate, hook.transform);
        mount.localPosition = hook.transform.InverseTransformPoint(room.TransformPoint(place.Ceiling));
        mount.rotation = Quaternion.FromToRotation(Vector3.down, room.TransformDirection(place.Down)) * hook.transform.rotation;

        Transform top = Child("Top", hook.transform, V(0f, place.Top.y - place.Floor.y, 0f));
        int hung = 0;
        while (hung < place.Pairs)
        {
            bool isLong = place.Pairs - hung >= MinionModels.LongPairs;
            CastleSetup.Put(isLong ? MinionModels.HookLinks : MinionModels.HookLink, top).localPosition = V(0f, -hung * MinionModels.PairLong, 0f);
            hung += isLong ? MinionModels.LongPairs : 1;
        }
        CastleSetup.Put(MinionModels.HookEnd, top).localPosition = V(0f, -place.Pairs * MinionModels.PairLong, 0f);
        (hook.Kind, hook.Room, hook.Top, hook.High) = (HangKind.Hook, number, top, place.Ring - place.Floor.y);
        (hook.Wrists, hook.Ankles) = (new Transform[0], new Transform[0]);
        hook.Ring = Child("Ring", top, V(0f, place.Ring - place.Top.y, 0f));
        return hook;
    }

    static Hook Nail(Transform room, int number, Place place)
    {
        var hook = new GameObject("Cross").AddComponent<Hook>();
        hook.transform.SetParent(room, false);
        hook.transform.SetLocalPositionAndRotation(place.Floor, Quaternion.LookRotation(place.Way));
        Transform cross = CastleSetup.Put(MinionModels.WallCross, hook.transform);
        cross.SetLocalPositionAndRotation(hook.transform.InverseTransformPoint(room.TransformPoint(place.Top)), Quaternion.identity);
        var box = cross.gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (V(0f, 1.05f, 0.08f), V(0.8f, 1.9f, 0.16f));
        Transform[] Joints(string name) => new[] { CastleSetup.Named(cross, name + " L"), CastleSetup.Named(cross, name + " R") };
        (hook.Kind, hook.Room, hook.Top, hook.Wrists, hook.Ankles) = (HangKind.Cross, number, cross, Joints("Wrist"), Joints("Ankle"));
        hook.Ring = Child("Middle", cross, V(0f, 1.07f, 0.12f));
        hook.High = hook.transform.InverseTransformPoint(hook.Ring.position).y;
        hook.Unbind();
        return hook;
    }

    static Transform Child(string name, Transform parent, Vector3 place)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = place;
        return child;
    }

    // Measures one room. Everything in places of the room itself, only the solids are asked in the world.
    class Finder
    {
        readonly Room room;
        readonly int number;
        readonly Transform root;
        readonly RoomRays rays, shell;
        readonly List<NpcBox> solids;
        readonly Vector3[] ports, outs;
        readonly NpcRoomGround ground;
        readonly Transform[] spots;
        // Whatever somebody could walk to before anybody hung here.
        readonly List<Vector3> reached;

        public Finder(Room room, int number)
        {
            (this.room, this.number, root) = (room, number, room.transform);
            (rays, shell) = (RoomRays.Of(root), RoomRays.Of(root.Find("Shell")));
            solids = root.Find("Solid").GetComponentsInChildren<BoxCollider>().Where(b => !b.isTrigger).Select(Solid).ToList();
            Transform[] doors = Enumerable.Range(0, NightRing.Ports(number)).Select(port => room.At(NightRing.PortName(number, port))).ToArray();
            (ports, outs) = (Array.ConvertAll(doors, d => root.InverseTransformPoint(d.position)), Array.ConvertAll(doors, d => root.InverseTransformDirection(d.forward)));
            ground = new NpcRoomGround(room.Name, solids, ports, outs);
            spots = root.Find("Spots").Cast<Transform>().ToArray();
            reached = spots.Select(s => s.localPosition).Where(s => ground.Has(s) && ground.Route(Inside(0), s, new List<Vector3>())).ToList();
        }

        Vector3 Inside(int port) => ports[port] - outs[port] * NpcMap.Inside;

        // As House makes its ground: nothing is thinner than half a cell.
        NpcBox Solid(BoxCollider box)
        {
            Vector3 half = Vector3.Scale(box.size, box.transform.lossyScale) / 2f;
            Vector3[] axes = { box.transform.right, box.transform.up, box.transform.forward };
            for (int i = 0; i < 3; i++) if (Mathf.Abs(axes[i].y) < 0.5f) half[i] = Mathf.Max(half[i], 0.125f);
            return new NpcBox { Middle = root.InverseTransformPoint(box.transform.TransformPoint(box.center)), Half = half, X = root.InverseTransformDirection(axes[0]), Y = root.InverseTransformDirection(axes[1]), Z = root.InverseTransformDirection(axes[2]) };
        }

        public List<Place> Places()
        {
            var found = new List<Place>();
            Vector3 low = room.Bounds.min, high = room.Bounds.max;
            for (float x = low.x; x <= high.x; x += Step)
                for (float z = low.z; z <= high.z; z += Step)
                {
                    if (Fits(V(x, 0.4f, z)) is Place place) found.Add(place);
                    for (int turn = 0; turn < 360; turn += 90) if (OnWall(V(x, 0.4f, z), Quaternion.Euler(0f, turn, 0f)) is Place cross) found.Add(cross);
                }
            var chosen = new List<Place>();
            // First the crosses: there are fewer walls than ceilings.
            Choose(found.Where(p => p.IsCross).ToList(), chosen, Crosses);
            Choose(found.Where(p => !p.IsCross).ToList(), chosen, Most);
            if (chosen.Count < Least) throw new InvalidOperationException($"{room.Name} has room for {chosen.Count} hooks and crosses and needs {Least}; {found.Count} places fit by themselves.");
            return chosen;
        }

        void Choose(List<Place> found, List<Place> chosen, int most)
        {
            while (chosen.Count < most)
            {
                Place next = found.Where(p => chosen.All(c => Far(c.Floor, p.Floor) >= Apart)).OrderByDescending(p => Worth(p, chosen)).Take(Tries).FirstOrDefault(p => IsWalkable(chosen.Append(p)));
                if (next == null) break;
                chosen.Add(next);
            }
        }

        // Far from the others, with room around it, and rather on a short chain.
        static float Worth(Place place, List<Place> chosen) =>
            (chosen.Count == 0 ? 0f : Mathf.Min(6f, chosen.Min(c => Far(c.Floor, place.Floor)))) + 2f * place.Clear - 0.15f * Mathf.Max(0f, place.Top.y - 5f);

        // With all of them hanging there everything can still be reached, from every door.
        bool IsWalkable(IEnumerable<Place> hung)
        {
            Place[] all = hung.ToArray();
            var with = new NpcRoomGround(room.Name, solids.Concat(all.Select(p => NpcBox.Of(p.Body + Vector3.up * 1.2f, V(0.7f, 2f, 0.7f), Vector3.zero))).ToList(), ports, outs);
            IEnumerable<Vector3> goals = Enumerable.Range(1, ports.Length - 1).Select(Inside).Concat(all.Select(p => p.Floor + p.Way * Before)).Concat(reached);
            return goals.All(goal => with.Route(Inside(0), goal, new List<Vector3>()));
        }

        // Null when nobody can hang here.
        Place Fits(Vector3 at)
        {
            if (!ground.Stands(at, Clears[Clears.Length - 1], out Vector3 floor) || !IsFlat(floor) || IsKept(floor)) return null;
            if (!Ceiling(floor, out Vector3 ceiling, out Vector3 down)) return null;
            Vector3 top = ceiling + down * MinionModels.PlateDrop;
            // Straight below it, also when the vault leans there.
            (floor.x, floor.z) = (top.x, top.z);
            int pairs = Mathf.FloorToInt((top.y - floor.y - Low - MinionModels.IronLong) / MinionModels.PairLong);
            if (pairs < 0) return null;
            var place = new Place { Floor = floor, Ceiling = ceiling, Down = down, Top = top, Pairs = pairs, Clear = Clear(floor) };
            return IsFree(place) && Helper(place) ? place : null;
        }

        // Null when no cross fits on the wall behind this place. Turn is where it looks.
        Place OnWall(Vector3 at, Quaternion turn)
        {
            const float from = 1f;
            Vector3 way = turn * Vector3.forward, right = turn * Vector3.right;
            if (!ground.Stands(at, 0.3f, out Vector3 floor) || !rays.Shoot(floor + Vector3.up * 1.2f, -way, from + 0.3f, out RoomRays.Hit near)) return null;
            Vector3 foot = floor - way * near.Far;
            // Bare, and nothing in the way of the minion above it or of whoever stands before it. The cross leans on what sticks out most.
            float first = float.MaxValue, last = 0f;
            for (float y = 0.12f; y < MinionHigh; y += 0.2f)
                for (float x = -CrossHalf; x <= CrossHalf + 0.01f; x += 0.125f)
                {
                    Vector3 start = foot + way * CrossFree + right * x + Vector3.up * y;
                    bool isHit = rays.Shoot(start, -way, CrossFree + 2f * Even, out RoomRays.Hit hit);
                    if (isHit && (hit.IsBack || hit.Far < CrossFree - Even)) return null;
                    if (y >= CrossHigh) continue;
                    if (!isHit || !shell.Shoot(start, -way, CrossFree + 2f * Even, out RoomRays.Hit wall) || Mathf.Abs(wall.Far - hit.Far) > 0.01f || Moving.Any(name => rays.Part[hit.Side].StartsWith(name))) return null;
                    (first, last) = (Mathf.Min(first, hit.Far), Mathf.Max(last, hit.Far));
                }
            if (last - first > Even) return null;
            foot += way * (CrossFree - first);
            if (!ground.Stands(foot + way * FromWall, 0.3f, out floor) || Mathf.Abs(floor.y - foot.y) > 0.05f || !IsFlat(floor) || IsKept(floor)) return null;
            Vector3 stand = floor + way * (Before - FromWall + 0.15f);
            float clear = Clear(stand);
            Vector3 world = root.TransformPoint(foot + way * (CrossFree / 2f + 0.05f) + Vector3.up * 1.15f);
            if (clear == 0f || Physics.CheckBox(world, V(CrossHalf, 1f, CrossFree / 2f - 0.05f), root.rotation * turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
            return new Place { IsCross = true, Floor = floor, Top = V(foot.x, floor.y, foot.z), Way = way, Clear = clear };
        }

        float Clear(Vector3 at) => Clears.FirstOrDefault(c => ground.Stands(at, c, out _));

        // No step of a stair and no edge.
        bool IsFlat(Vector3 floor)
        {
            foreach (Vector3 way in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                if (!ground.Stands(floor + way * Step, 0.1f, out Vector3 beside) || Mathf.Abs(beside.y - floor.y) > 0.08f) return false;
            return true;
        }

        bool IsAtDoor(Vector3 at, float deep)
        {
            for (int i = 0; i < ports.Length; i++)
            {
                Vector3 to = at - ports[i];
                if (Mathf.Abs(to.x * outs[i].z - to.z * outs[i].x) < DoorHalf && -Vector3.Dot(to, outs[i]) < deep) return true;
            }
            return false;
        }

        static float FromLine(Vector3 at, Vector3 a, Vector3 b)
        {
            Vector3 along = V(b.x - a.x, 0f, b.z - a.z), to = V(at.x - a.x, 0f, at.z - a.z);
            return (to - along * Mathf.Clamp01(Vector3.Dot(to, along) / along.sqrMagnitude)).magnitude;
        }

        // Doors, loot, puzzles, hiding places and the way out of those keep their room.
        bool IsKept(Vector3 at)
        {
            if (IsAtDoor(at, DoorDeep)) return true;
            foreach (Transform spot in spots)
            {
                if (Mathf.Abs(spot.localPosition.y - at.y) > 2.5f) continue;
                if (Far(spot.localPosition, at) < FromSpots) return true;
                if (spot.TryGetComponent(out HidePlace _) && FromLine(at, spot.localPosition, spot.localPosition + spot.localRotation * Vector3.forward * 0.9f) < FromSpots) return true;
            }
            // Below the table are the tasks.
            if (room.IsUpside) return BelowTable.Contains(new Vector2(at.x, at.z));
            if (number == NightRing.Clock) return Mathf.Abs(at.z) < Pendulum;
            return number == NightRing.Crypt && (Far(at, Vector3.zero) < FromBells || Crypt.Sleepers.Any(s => FromLine(at, s.From, s.To) < FromCords));
        }

        // A piece of the building itself that is large enough for the plate. What hangs there or moves does not count.
        bool Ceiling(Vector3 floor, out Vector3 ceiling, out Vector3 down)
        {
            const float around = 0.1f, rough = 0.25f, from = 2f;
            (ceiling, down) = (floor, Vector3.down);
            float near = float.MaxValue, furthest = 0f;
            foreach (Vector3 aside in new[] { Vector3.zero, V(around, 0f, 0f), V(-around, 0f, 0f), V(0f, 0f, around), V(0f, 0f, -around) })
            {
                Vector3 start = floor + aside + Vector3.up * from;
                if (!rays.Shoot(start, Vector3.up, Highest, out RoomRays.Hit hit) || hit.IsBack || !shell.Shoot(start, Vector3.up, Highest, out RoomRays.Hit wall) || Mathf.Abs(wall.Far - hit.Far) > 0.01f) return false;
                if (Moving.Any(name => rays.Part[hit.Side].StartsWith(name))) return false;
                if (aside == Vector3.zero) (ceiling, down) = (start + Vector3.up * hit.Far, rays.Normal[hit.Side]);
                (near, furthest) = (Mathf.Min(near, hit.Far), Mathf.Max(furthest, hit.Far));
            }
            return furthest - near < rough && down.y < -0.65f;
        }

        // Nothing in the body, nothing that it swings against, and nothing through the chain.
        bool IsFree(Place place)
        {
            Vector3 world = root.TransformPoint(place.Floor);
            if (Physics.CheckCapsule(world + Vector3.up * (BodyWide + 0.1f), world + Vector3.up * (place.Ring - place.Floor.y), BodyWide, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            for (float y = 0.3f; y < place.Ring - place.Floor.y; y += 0.4f) if (IsHit(place.Floor + Vector3.up * y, SwingWide)) return false;
            for (float y = place.Ring - place.Floor.y; y < place.Top.y - place.Floor.y - 0.25f; y += 0.35f) if (IsHit(place.Floor + Vector3.up * y, 0.2f)) return false;
            return true;
        }

        bool IsHit(Vector3 from, float far)
        {
            for (int i = 0; i < 12; i++) if (rays.Shoot(from, Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward, far, out _)) return true;
            return false;
        }

        // The side with the most room for a friend.
        bool Helper(Place place)
        {
            float best = 0f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward, stand = place.Floor + way * Before;
                float clear = Clear(stand);
                if (clear <= best || !ground.Stands(stand, clear, out Vector3 floor) || Mathf.Abs(floor.y - place.Floor.y) > 0.15f || IsAtDoor(stand, 1.6f)) continue;
                Vector3 world = root.TransformPoint(floor);
                if (Physics.CheckCapsule(world + Vector3.up * (HelperWide + 0.1f), world + Vector3.up * (HelperTall - HelperWide), HelperWide, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (rays.IsBlocked(place.Floor + Vector3.up * 1.3f, floor + Vector3.up * 1.3f)) continue;
                (best, place.Way) = (clear, way);
            }
            return best > 0f;
        }
    }
}
