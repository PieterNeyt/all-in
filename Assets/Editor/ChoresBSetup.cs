using System;
using System.Linq;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: the tasks of the dining hall, the arched corridor, the shrinking corridor and the witch room. Called by NightSetup after ChoreSetup, and before the hooks look for room.
public static class ChoresBSetup
{
    const int Arched = 2;
    const float TableZ = 1f, ChairsApart = 2.152f, PlateX = 0.93f, TableHigh = 1f;

    // Of the dining hall: seats on the right side, not where the last clean plate stands; and the first of the full plates on the buffet.
    static readonly int[] Seats = { 2, 4, 5 };
    static readonly Vector3 PlatesAt = V(8.1f, 0.902f, 0.4f);
    const float PlatesApart = 0.3f;

    // Of the arched corridor, from the draught at the far end on.
    static readonly Vector3[] CandlesAt = { V(1.45f, 0f, 6.25f), V(-1.45f, 0f, 3.4f), V(1.45f, 0f, 1.9f), V(-1.45f, 0f, -1.9f) };
    const float CandleRange = 5.5f;
    static readonly Color Warm = new Color(1f, 0.62f, 0.3f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static string Models() => $"{ChoreParts.All().Length + ChoreDining.All().Length + ChoreArched.All().Length + ChoreShrinking.All().Length + ChoreWitch.All().Length} models for the tasks of the dining hall, the corridors and the witch room";

    public static void Add(House house)
    {
        Table(house.Rooms[DiningNight.Number]);
        Soup(house.Rooms[DiningNight.Number]);
        Candles(house.Rooms[Arched]);
        Walls(house.Rooms[NightRing.Shrinking]);
        Doll(house.Rooms[NightRing.Ritual]);
        Spirits(house.Rooms[NightRing.Ritual]);
    }

    // ---- What they share

    public static T Task<T>(Room room, int number, bool isTogether, string words, Vector3 drop) where T : MonoBehaviour
    {
        var work = ChoreSetup.Task<T>(room, number, isTogether, words, drop);
        typeof(T).GetField("Light").SetValue(work, Light(room));
        typeof(T).GetField("Shape").SetValue(work, Shape(room));
        return work;
    }

    static ChoreLight Light(Room room)
    {
        if (room.TryGetComponent(out ChoreLight light)) return light;
        light = room.gameObject.AddComponent<ChoreLight>();
        light.Room = room;
        return light;
    }

    static ChoreShape Shape(Room room)
    {
        ChoreShape shape = room.GetComponentInChildren<ChoreShape>(true);
        if (shape != null) return shape;
        shape = Put(ChoreParts.Shape, room.transform, Vector3.zero, Quaternion.identity).gameObject.AddComponent<ChoreShape>();
        shape.Room = room;
        shape.gameObject.SetActive(false);
        return shape;
    }

    public static Transform Hidden(Transform thing)
    {
        thing.gameObject.SetActive(false);
        return thing;
    }

    static Transform[] PerPlayer(string model, Room room) => Enumerable.Range(0, Crew.Most).Select(_ => Hidden(Put(model, room.transform, Vector3.zero, Quaternion.identity))).ToArray();

    public static void Touch(Transform on, string name, Vector3 at, Vector3 size, Component work, int handle) => RoomPuzzleSetup.Touch(Box(on, name, at, size, Quaternion.identity).gameObject, work, handle);

    static Transform Nearest(Transform[] things, Vector3 at) => things.OrderBy(t => (t.localPosition - at).sqrMagnitude).First();

    // ---- The dining hall

    static void Table(Room room)
    {
        var work = Task<LayTable>(room, DiningNight.Number, false, "Serve the dead guests at the table", V(6.6f, 0.01f, 1.6f));
        Transform own = work.transform, things = Group(room, "Things");
        work.Plates = Enumerable.Range(0, Seats.Length).Select(i => Hidden(Put(ChoreDining.Plate, own, PlatesAt + V(0f, 0f, -PlatesApart * i), Quaternion.Euler(0f, i * 23f, 0f)))).ToArray();
        Touch(own, "Touch the plates", PlatesAt + V(0f, 0.06f, -PlatesApart), V(0.36f, 0.16f, 0.9f), work, 0);
        Transform[] chairs = things.Cast<Transform>().Where(t => t.name == "Dining hall chair").ToArray(), old = things.Cast<Transform>().Where(t => t.name == "Dining hall old place").ToArray();
        int count = Seats.Length;
        (work.Places, work.Sheets, work.Settings, work.Flames, work.Old, work.Names, work.Clay) = (new Transform[count], new Transform[count], new Transform[count], new Transform[count], new GameObject[count], new MeshFilter[count], Model.Clay());
        for (int i = 0; i < count; i++)
        {
            float z = TableZ + (Seats[i] - 3.5f) * ChairsApart;
            Vector3 at = V(PlateX, TableHigh + 0.002f, z);
            work.Places[i] = Place(own, "Place " + (i + 1), at, Quaternion.Euler(0f, 90f, 0f));
            Touch(work.Places[i], "Touch the place", V(0f, 0.07f, 0.02f), V(0.55f, 0.14f, 0.4f), work, i + 1);
            Transform setting = work.Settings[i] = Hidden(Place(work.Places[i], "Served", Vector3.zero, Quaternion.identity));
            Put(ChoreDining.Plate, setting, Vector3.zero, Quaternion.identity);
            work.Flames[i] = Of(Put(ChoreDining.Candle, setting, V(-0.3f, 0f, -0.16f), Quaternion.identity), "Flame");
            // It leans back and is read by whoever serves him, over his shoulder.
            Transform card = Hidden(Put(ChoreDining.Card, work.Places[i], V(0.2f, 0f, -0.14f), Quaternion.Euler(0f, 180f, 0f)));
            Transform name = Place(card, "Name", V(0f, ChoreDining.CardMiddle, -0.0125f), Quaternion.Euler(ChoreDining.CardLeans, 0f, 0f));
            work.Names[i] = name.gameObject.AddComponent<MeshFilter>();
            name.gameObject.AddComponent<MeshRenderer>();
            work.Old[i] = Nearest(old, at).gameObject;
            // On the chair, so that he falls along with it. He looks at the table, wherever the chair looks.
            Transform chair = Nearest(chairs, V(1.72f, 0f, z)), seat = Place(chair, "Guest", Vector3.zero, Quaternion.identity);
            if (Mathf.Abs(chair.localPosition.z - z) > 0.4f) throw new InvalidOperationException($"No chair at {z}.");
            seat.rotation = room.transform.rotation * Quaternion.Euler(0f, -90f, 0f);
            work.Sheets[i] = Hidden(Put(Shrouded.Guest, seat, Vector3.zero, Quaternion.identity));
        }
        work.Held = PerPlayer(ChoreDining.Plate, room);
    }

    static void Soup(Room room)
    {
        var work = Task<SoupKettle>(room, DiningNight.Number, true, "Carry the soup to the table", V(-3.1f, 0.01f, -9.6f));
        work.Way = new[] { V(-3.7f, 0f, 6.1f), V(-3.75f, 0f, 2f), V(-3.75f, 0f, -6.6f), V(-3.3f, 0f, -8.4f), V(-2f, 0f, -9.1f), V(-0.75f, 0f, -9f), V(-0.75f, TableHigh + 0.002f, -7.6f) };
        Transform kettle = Put(ChoreDining.Kettle, work.transform, Vector3.zero, Quaternion.identity);
        (work.Pot, work.Soup, work.Ladle) = (Of(kettle, "Pot"), Of(kettle, "Soup"), Of(kettle, "Ladle"));
        work.Pot.localPosition = work.Way[0];
        var solid = Place(work.Pot, "Solid", V(0f, 0.31f, 0f), Quaternion.identity).gameObject.AddComponent<CapsuleCollider>();
        (solid.radius, solid.height) = (0.36f, 0.62f);
        for (int i = 0; i < 2; i++) Touch(work.Pot, "Touch the ear", V(i == 0 ? 0.45f : -0.45f, 0.48f, 0f), V(0.14f, 0.14f, 0.3f), work, i);
        // Out of the soup, over the rim: the soup does not turn it.
        work.Arm = Hidden(Put(ChoreParts.Arm, Place(work.Pot, "Drowned", V(0.05f, 0.42f, 0f), Quaternion.Euler(0f, 160f, 0f)), Vector3.zero, Quaternion.identity));
    }

    // ---- The arched corridor

    // On the wall, between the arches.
    static readonly Vector3[] HatchesAt = { V(-1.99f, 1.5f, 4.075f), V(1.99f, 1.5f, 8.3f), V(1.99f, 1.5f, 1.2f) };

    static void Candles(Room room)
    {
        var work = Task<WindCandles>(room, Arched, false, "Light the candles, mind the wind", V(0f, 0.01f, -7.6f));
        int count = CandlesAt.Length;
        (work.Wicks, work.Flames, work.Lamps) = (new Transform[count], new Transform[count], new Light[count]);
        for (int i = 0; i < count; i++)
        {
            Transform stand = Put(ChoreArched.Stand, work.transform, CandlesAt[i], Quaternion.Euler(0f, i * 47f, 0f));
            work.Wicks[i] = Of(stand, "Wick");
            // All flames lie down away from the far end.
            work.Wicks[i].rotation = room.transform.rotation;
            work.Flames[i] = Hidden(Of(stand, "Flame"));
            Touch(stand, "Touch the candle", V(0f, 1.13f, 0f), V(0.2f, 0.36f, 0.2f), work, i);
            var lamp = Place(work.Wicks[i], "Light", V(0f, 0.14f, 0f), Quaternion.identity).gameObject.AddComponent<Light>();
            (lamp.type, lamp.range, lamp.color, lamp.shadows, lamp.enabled) = (LightType.Point, CandleRange, Warm, LightShadows.None, false);
            work.Lamps[i] = lamp;
        }
        work.Leaves = HatchesAt.Select((at, i) =>
        {
            Transform hatch = Put(ChoreArched.Hatch, work.transform, at, Quaternion.Euler(0f, at.x < 0f ? 90f : -90f, 0f));
            Touch(hatch, "Touch the hatch", V(0f, 0f, 0.05f), V(0.42f, 0.5f, 0.12f), work, count + i);
            return Of(hatch, "Leaf");
        }).ToArray();
        work.Tapers = PerPlayer(ChoreArched.Taper, room);
        work.TaperTip = V(0f, ChoreArched.TaperLong + 0.01f, 0f);
        work.Stands = new[] { V(0f, 0f, 8.7f), V(0.4f, 0f, 6.8f), V(-0.4f, 0f, 5f), V(0.3f, 0f, 3.2f), V(-0.3f, 0f, 1.4f), V(0.3f, 0f, -0.4f) };
    }

    // ---- The shrinking corridor

    static void Walls(Room room)
    {
        var work = Task<PushWalls>(room, NightRing.Shrinking, true, "Push the walls apart", V(0f, 0.01f, -0.4f));
        Transform model = Put(ChoreShrinking.Frame, work.transform, V(0f, 0f, ChoreShrinking.FrameZ), Quaternion.identity);
        work.Mist = RitualBones.Cloud();
        work.Ribs = new[] { Of(model, "Left rib"), Of(model, "Right rib") };
        work.Backs = work.Ribs.Select((rib, i) => Place(rib, "Back", V(i == 0 ? ChoreShrinking.Front : -ChoreShrinking.Front, 0f, 0f), Quaternion.identity)).ToArray();
        for (int i = 0; i < 2; i++) Touch(work.Backs[i], "Touch the wall", V(0f, 1.2f, 0f), V(0.06f, 1.6f, 1f), work, i);
    }

    // ---- The witch room

    // In a corner between two walls, with its front to the circle.
    static Transform Corner(Component work, float way, float far)
    {
        work.transform.SetLocalPositionAndRotation(RitualRoom.Middle + Quaternion.Euler(0f, way, 0f) * V(0f, 0f, far), Quaternion.Euler(0f, way + 180f, 0f));
        return work.transform;
    }

    static void Doll(Room room)
    {
        var work = Task<DollChore>(room, NightRing.Ritual, false, "Sew the doll shut", V(0.75f, 0.01f, 0.5f));
        Transform own = Corner(work, 90f, 4.3f);
        Put(ChoreWitch.Stool, own, Vector3.zero, Quaternion.identity);
        work.StandAt = Place(own, "Whoever sews", V(0f, 0f, 0.62f), Quaternion.identity);
        work.Page = Place(own, "Belly", V(0f, ChoreWitch.DollHigh, 0f), Quaternion.LookRotation(Vector3.down, Vector3.back));
        work.Dolls = Enumerable.Range(0, Crew.Most).Select(body => Hidden(Put(ChoreWitch.Doll(body), own, V(0f, ChoreWitch.DollHigh, 0f), Quaternion.LookRotation(Vector3.up, Vector3.back)))).ToArray();
        work.Heads = work.Dolls.Select(doll => Of(doll, "Head")).ToArray();
        work.Needle = Put(ChoreWitch.Needle, own, Vector3.zero, Quaternion.identity);
        work.NeedleRest = Place(own, "Needle rest", V(-0.14f, ChoreWitch.StoolHigh + 0.004f, 0.12f), Quaternion.Euler(90f, 40f, 0f));
        work.Sewn = Enumerable.Range(0, DollChore.Stitches).Select(_ => Hidden(Put(ChoreWitch.Thread, own, Vector3.zero, Quaternion.identity))).ToArray();
        work.Loose = Hidden(Put(ChoreWitch.Thread, own, Vector3.zero, Quaternion.identity));
        Touch(own, "The doll", V(0f, ChoreWitch.DollHigh, 0.02f), V(0.36f, 0.2f, 0.5f), work, 0);
        Box(Group(room, "Solid"), "Doll stool", own.localPosition + V(0f, ChoreWitch.StoolHigh / 2f, 0f), V(0.46f, ChoreWitch.StoolHigh, 0.46f), own.localRotation);
    }

    static void Spirits(Room room)
    {
        var work = Task<SpiritBoard>(room, NightRing.Ritual, true, "Ask the spirit for a word", V(-0.9f, 0.01f, 0.8f));
        Transform own = Corner(work, 150f, 4.4f);
        Put(ChoreWitch.Board, own, Vector3.zero, Quaternion.identity);
        work.StandAt = new[] { 0.3f, -0.3f }.Select(x => Place(own, "Whoever pushes", V(x, 0f, 0.72f), Quaternion.identity)).ToArray();
        // A little to them and smaller than the board: the far letters are still within an arm.
        work.Page = Place(own, "Board", V(0f, ChoreWitch.BoardHigh + 0.001f, 0.04f), Quaternion.LookRotation(Vector3.down, Vector3.back));
        work.Page.localScale = V(0.8f, 0.8f, 1f);
        work.Letters = work.Page.gameObject.AddComponent<MeshFilter>();
        work.Page.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        work.Glass = Put(ChoreWitch.Tumbler, own, Vector3.zero, Quaternion.identity);
        work.Glow = Put(ChoreWitch.Glow, own, Vector3.zero, Quaternion.identity);
        for (int i = 0; i < 2; i++) Touch(own, i == 0 ? "Glass from the left" : "Glass from the right", V(i == 0 ? 0.23f : -0.23f, ChoreWitch.BoardHigh + 0.08f, 0f), V(0.46f, 0.2f, 0.54f), work, i);
        Box(Group(room, "Solid"), "Spirit table", own.localPosition + V(0f, ChoreWitch.BoardHigh / 2f, 0f), V(1f, ChoreWitch.BoardHigh, 0.62f), own.localRotation);
    }
}
