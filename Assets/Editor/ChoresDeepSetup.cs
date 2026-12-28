using System.Linq;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: the tasks of the kitchen, the torture room and the cellar. Called by NightSetup after ChoresBSetup, and before the hooks look for room.
public static class ChoresDeepSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Two kettles before the range, and the stand beside the first one.
    static readonly Vector3 SoupAt = V(-3.4f, 0f, 2.8f), MeatAt = V(0.2f, 0f, 2.8f), SpicesAt = V(-4.45f, 0f, 2.85f);
    // Of the bed of the rack: its edge, how high it is, and where its straps are from the feet on. The wheel leaves no room further down.
    const float RackEdge = 0.43f, BedHigh = 0.78f, BesideRack = 0.92f;
    static readonly float[] StrapsAt = { 0f, -0.4f, -0.8f };
    // The second cell, and the grate over the ditch that is furthest from it.
    static readonly Vector3 CellMiddle = V(-2.375f, 0f, -4.72f), GrateAt = V(3.2f, 0f, 0.65f), GoalAt = V(7.125f, 0f, -5.1f);

    public static string Models() => $"{ChoreDeep.All().Length} models for the tasks of the kitchen, the torture room and the cellar";

    public static void Add(House house)
    {
        Soup(house.Rooms[NightRing.Kitchen]);
        Meat(house.Rooms[NightRing.Kitchen]);
        Maiden(house.Rooms[NightRing.Torture]);
        Rack(house.Rooms[NightRing.Torture]);
        Barrel(house.Rooms[NightRing.Cellar]);
        Bail(house.Rooms[NightRing.Cellar]);
    }

    static Transform Hidden(Transform thing) => ChoresBSetup.Hidden(thing);
    static void Reach(Transform on, string name, Vector3 at, Vector3 size, Component work, int handle) => ChoresBSetup.Touch(on, name, at, size, work, handle);

    // ---- The kitchen

    static Transform Kettle(Room room, Transform own, Vector3 at)
    {
        Transform kettle = Put(ChoreDining.Kettle, own, at, Quaternion.identity);
        Hidden(Of(kettle, "Ladle"));
        Box(Group(room, "Solid"), "Kettle", at + V(0f, 0.31f, 0f), V(0.72f, 0.62f, 0.72f), Quaternion.identity);
        return kettle;
    }

    static void Soup(Room room)
    {
        var work = ChoresBSetup.Task<SeasonSoup>(room, NightRing.Kitchen, false, "Season the soup", V(-2.4f, 0.01f, 1.2f));
        Transform own = work.transform, kettle = Kettle(room, own, SoupAt), stand = Put(ChoreDeep.Spices, own, SpicesAt, Quaternion.identity);
        Box(Group(room, "Solid"), "Spice stand", SpicesAt + V(0f, ChoreDeep.SpicesHigh / 2f, 0f), V(0.66f, ChoreDeep.SpicesHigh, 0.58f), Quaternion.identity);
        (work.Soup, work.Mist) = (Of(kettle, "Soup"), RitualBones.Cloud());
        work.StandAt = Place(own, "Whoever tastes", SoupAt + V(0f, 0f, -0.85f), Quaternion.identity);
        // In the soup, with its handle over the rim to whoever tastes.
        work.LadleRest = Place(own, "Spoon rest", SoupAt + V(0.1f, 0.5f, -0.12f), Quaternion.LookRotation(V(-0.12f, -0.75f, 0.65f), V(0f, 0.65f, 0.75f)));
        work.Ladle = Hidden(Put(ChoreDeep.Ladle, own, Vector3.zero, Quaternion.identity));
        work.Jars = Enumerable.Range(0, SeasonSoup.Kinds).Select(i => Place(stand, "Bowl", ChoreDeep.BowlAt(i), Quaternion.identity)).ToArray();
        work.Bits = Enumerable.Range(0, SeasonSoup.Kinds).Select(i => Hidden(Put(ChoreDeep.Bit(i), own, Vector3.zero, Quaternion.identity))).ToArray();
        work.Faces = Enumerable.Range(0, Crew.Most).Select(body => Hidden(Put(ChoreDeep.Face(body), work.Ladle, V(0f, 0.004f, 0f), Quaternion.identity))).ToArray();
        work.Looks = work.Faces.SelectMany(face => Enumerable.Range(0, SeasonSoup.Kinds).Select(i => Of(face, $"Look {i}"))).ToArray();
        Reach(own, "Touch the spoon", SoupAt + V(0f, 0.64f, 0f), V(0.72f, 0.3f, 0.72f), work, SeasonSoup.Spoon);
        for (int i = 0; i < SeasonSoup.Kinds; i++) Reach(work.Jars[i], "Touch the bowl", V(0f, 0.07f, 0f), V(0.24f, 0.18f, 0.22f), work, i + 1);
    }

    static void Meat(Room room)
    {
        var work = ChoresBSetup.Task<CatchMeat>(room, NightRing.Kitchen, true, "Catch the meat that walks away", V(-0.9f, 0.01f, 1.2f));
        Transform own = work.transform;
        Kettle(room, own, MeatAt);
        // It opens away from the range, towards whoever holds it.
        Transform rim = Place(own, "Rim", MeatAt + V(0f, ChoreDeep.KettleRim, ChoreDeep.KettleHalf), Quaternion.Euler(0f, 180f, 0f));
        work.LidPart = Put(ChoreDeep.KettleLid, rim, Vector3.zero, Quaternion.identity);
        work.Stick = Hidden(Put(ChoreDeep.LidStick, own, MeatAt + V(0.26f, ChoreDeep.KettleRim - 0.01f, -0.31f), Quaternion.Euler(37f, 0f, 0f)));
        work.StandLid = Place(own, "Whoever holds the lid", MeatAt + V(0f, 0f, -0.78f), Quaternion.identity);
        work.Mouth = Place(own, "Mouth", MeatAt + V(0f, 0.5f, 0f), Quaternion.identity);
        work.Starts = new[] { V(-1.6f, 0f, 0.9f), V(1.6f, 0f, -0.9f), V(-3.2f, 0f, -1.6f) };
        work.Meat = work.Starts.Select((at, i) => Hidden(Put(ChoreDeep.Ham, own, at, Quaternion.identity))).ToArray();
        for (int i = 0; i < work.Meat.Length; i++) Reach(work.Meat[i], "Touch the meat", V(0f, 0.3f, 0f), V(0.42f, 0.6f, 0.42f), work, i + 1);
        Reach(work.LidPart, "Touch the lid", V(0f, 0.04f, 0.78f), V(0.5f, 0.16f, 0.22f), work, CatchMeat.Lid);
        // The side of the kettle, so that the lid is not in the way.
        Reach(own, "Touch the kettle", MeatAt + V(0f, 0.33f, 0f), V(0.86f, 0.5f, 0.86f), work, CatchMeat.Pot);
    }

    // ---- The torture room

    static void Maiden(Room room)
    {
        var work = ChoresBSetup.Task<MaidenKeys>(room, NightRing.Torture, false, "Open the iron maiden", TortureRoom.Maiden + V(0.9f, 0.01f, -2.4f));
        Transform own = work.transform, maiden = Thing(room, "TortureRoom maiden");
        (work.Lid, work.Mist) = (Of(maiden, "Lid"), RitualBones.Cloud());
        work.Lock = Place(work.Lid, "Lock", TortureRoom.LockAt, Quaternion.Euler(0f, TortureRoom.LockTurn, 0f));
        Vector3 hole = maiden.InverseTransformPoint(work.Lock.position);
        work.StandAt = Place(maiden, "Whoever has the keys", V(hole.x + 0.15f, 0f, hole.z + 0.68f), Quaternion.Euler(0f, 180f, 0f));
        // On a nail in her side.
        work.RingRest = Place(maiden, "Nail", V(0.6f, 1.32f, 0.2f), Quaternion.Euler(0f, 90f, 0f));
        work.Ring = Hidden(Put(ChoreDeep.KeyRing, own, Vector3.zero, Quaternion.identity));
        work.KeyParts = Enumerable.Range(0, MaidenKeys.Many).Select(i => Put(ChoreDeep.Key(i), work.Ring, Vector3.zero, Quaternion.identity)).ToArray();
        Reach(maiden, "Touch the lock", hole + V(0f, 0f, 0.03f), V(0.36f, 0.44f, 0.3f), work, 0);
        Reach(maiden, "Touch the keys", V(0.62f, 1.25f, 0.2f), V(0.16f, 0.34f, 0.3f), work, 0);
    }

    static void Rack(Room room)
    {
        var work = ChoresBSetup.Task<RackStraps>(room, NightRing.Torture, true, "Free whoever lies on the rack", TortureRoom.Rack + V(1.9f, 0.01f, -1.6f));
        Transform own = work.transform;
        own.localPosition = TortureRoom.Rack;
        work.Guest = Hidden(Put(ChoreDeep.Guest, own, V(-0.08f, BedHigh, 0f), Quaternion.identity));
        work.Head = Of(work.Guest, "Head");
        (work.Bands, work.StandAt) = (new Transform[RackStraps.Straps], new Transform[RackStraps.Straps]);
        for (int i = 0; i < RackStraps.Straps; i++)
        {
            float x = StrapsAt[i / 2], side = i % 2 == 0 ? -1f : 1f;
            Quaternion inward = Quaternion.LookRotation(V(0f, 0f, -side));
            work.Bands[i] = Hidden(Put(ChoreDeep.Strap, own, V(x, BedHigh, side * RackEdge), inward));
            work.StandAt[i] = Place(own, "Whoever undoes it", V(x, 0f, side * BesideRack), inward);
            Reach(own, "Touch the strap", V(x, BedHigh + 0.12f, side * RackEdge * 0.6f), V(0.3f, 0.32f, 0.44f), work, i);
        }
    }

    // ---- The cellar

    static void Barrel(Room room)
    {
        var work = ChoresBSetup.Task<RollBarrel>(room, NightRing.Cellar, false, "Roll the barrel to its cradle", V(7.1f, 0.01f, -1.6f));
        Transform own = work.transform;
        (work.Start, work.StartWay) = (V(-6.6f, 0f, 2.6f), 90f);
        work.Cradle = Put(ChoreDeep.Cradle, own, GoalAt, Quaternion.Euler(0f, 180f, 0f));
        work.Push = Place(own, "Barrel", work.Start + V(0f, RollBarrel.Radius, 0f), Quaternion.Euler(0f, work.StartWay, 0f));
        work.Barrel = Put("Cellar barrel", work.Push, Vector3.zero, Quaternion.LookRotation(Vector3.right, Vector3.up));
        Box(work.Push, "Barrel, solid", Vector3.zero, V(RollBarrel.Long, RollBarrel.Radius * 1.8f, RollBarrel.Radius * 1.6f), Quaternion.identity);
        Reach(work.Push, "Touch the barrel", Vector3.zero, V(RollBarrel.Long + 0.02f, RollBarrel.Radius * 2f, RollBarrel.Radius * 2f), work, 0);
    }

    static void Bail(Room room)
    {
        var work = ChoresBSetup.Task<BailCell>(room, NightRing.Cellar, true, "Bail out the flooded cell", V(-0.6f, 0.01f, -1.5f));
        Transform own = work.transform;
        Put(ChoreDeep.Boards, own, V(CellMiddle.x, 0f, -3.02f), Quaternion.identity);
        work.Water = Hidden(Put(ChoreDeep.Flood, own, CellMiddle, Quaternion.identity));
        work.Rest = V(-4.1f, 0f, -2.05f);
        work.Pail = Hidden(Put("Cellar bucket", own, work.Rest, Quaternion.identity));
        work.InPail = Of(work.Pail, "Water");
        // On its back, looking up.
        work.Face = Hidden(Put(ChoreBrews.Face, work.Pail, V(0f, 0.15f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.forward)));
        work.Face.localScale = Vector3.one * 2.4f;
        work.Eyes = Hidden(Put(ChoreDeep.Eyes, work.Face, Vector3.zero, Quaternion.identity)).gameObject;
        // In the way between the bars.
        work.StandPool = Place(own, "Whoever scoops", V(-2.3f, 0f, -3.45f), Quaternion.Euler(0f, 180f, 0f));
        work.StandDrain = Place(own, "Whoever pours", GrateAt + V(0f, 0f, -0.75f), Quaternion.identity);
        work.DrainAt = Place(own, "Drain", GrateAt, Quaternion.identity);
        work.Pouring = Hidden(Put(ChoreDeep.Pour, own, GrateAt + V(0f, 0.8f, 0f), Quaternion.identity));
        Reach(work.Pail, "Touch the bucket", V(0f, 0.18f, 0f), V(0.42f, 0.42f, 0.42f), work, BailCell.Bucket);
        Reach(own, "Touch the water", V(CellMiddle.x, 0.1f, -4.3f), V(3.2f, 0.24f, 1.7f), work, BailCell.Pool);
        Reach(own, "Touch the drain", GrateAt + V(0f, 0.03f, 0f), V(1f, 0.1f, 0.5f), work, BailCell.Drain);
    }
}
