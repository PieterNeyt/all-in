using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static RoomPuzzleSetup;
using Models = ChairLibraryBathModels;

// Editor: the tasks of the chair room, the library and the bath house. Called by NightSetup after what stands in the rooms, and before the hooks look for room.
public static class ChairLibraryBathSetup
{
    const int LibraryRoom = 3, BathRoom = 5, ChairsRoom = 6;
    const float Gallery = 4.7f;

    // Around the table the crowd is gone: in x and z. And the table in it.
    static readonly Rect Clearing = Rect.MinMaxRect(-3.35f, -4.95f, 0.45f, -1.5f);
    static readonly Vector3 TableAt = new Vector3(-1.4f, 0f, -3.15f);
    // Where in the crowd the chairs of the judge got lost, and where the broken one can be: near a way each.
    static readonly Vector2[] Lost = { H(1.64f, -5.44f), H(-3.96f, -2.79f), H(1.64f, -1.43f), H(0.58f, -0.79f), H(-0.83f, 0.59f), H(-0.41f, -0.11f), H(-3.27f, -1.48f), H(4.48f, -4.08f) };
    static readonly Vector2[] Rocking = { H(4.14f, 0.61f), H(-3.96f, 2.62f), H(-0.77f, 4.59f), H(1.65f, -0.13f) };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static Quaternion Yaw(float turn) => Quaternion.Euler(0f, turn, 0f);

    public static void Add(House house)
    {
        Chairs(house.Rooms[ChairsRoom]);
        Library(house.Rooms[LibraryRoom]);
        Bath(house.Rooms[BathRoom]);
    }

    static T Task<T>(Room room, int number, bool isTogether, string words, Vector3 drop) where T : MonoBehaviour
    {
        Transform own = Place(room.transform, isTogether ? "Chore together" : "Chore alone", Vector3.zero, Quaternion.identity);
        var chore = own.gameObject.AddComponent<Chore>();
        (chore.Task, chore.Room, chore.IsTogether, chore.Words, chore.Drop) = (Chore.Number(number, isTogether), number, isTogether, words, Place(own, "Drop", drop, Quaternion.identity));
        var work = own.gameObject.AddComponent<T>();
        typeof(T).GetField("Chore").SetValue(work, chore);
        typeof(T).GetField("Room").SetValue(work, room);
        return work;
    }

    static ChoreLight Dim(Room room)
    {
        if (room.TryGetComponent(out ChoreLight light)) return light;
        light = room.gameObject.AddComponent<ChoreLight>();
        light.Room = room;
        return light;
    }

    // Dark until its task lights it; it goes out with the room.
    static Light Lamp(Room room, string name, Transform on, Vector3 at, string colour, float range)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(on, false);
        lamp.transform.localPosition = at;
        ColorUtility.TryParseHtmlString(colour, out Color shine);
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, shine, range, 0f, LightShadows.None);
        room.Lamps = room.Lamps.Append(lamp).ToArray();
        return lamp;
    }

    static Transform[] Rows(Transform parent, string name, int count, Func<int, (Vector3 at, Quaternion turn)> where) =>
        Enumerable.Range(0, count).Select(i => Place(parent, $"{name} {i}", where(i).at, where(i).turn)).ToArray();

    static T[] Without<T>(T[] all, HashSet<int> gone) => all.Where((_, i) => !gone.Contains(i)).ToArray();

    // ---- The chair room

    static void Chairs(Room room)
    {
        var crowd = room.GetComponent<ChairCrowd>();
        var loose = room.GetComponent<LooseChairs>();
        int[] covers = ChairPlaces.CoversOf(ChairRoom.Seats).Select(c => c.seat).ToArray();
        int Seat(Vector2 near)
        {
            int seat = loose.Seats.OrderBy(s => H(crowd.At[s].x - near.x, crowd.At[s].z - near.y).sqrMagnitude).First();
            if (covers.Contains(seat)) throw new InvalidOperationException($"Loot lies below the chair at {near}.");
            return seat;
        }
        int[] lost = Array.ConvertAll(Lost, Seat), rocking = Array.ConvertAll(Rocking, Seat);
        if (lost.Concat(rocking).Distinct().Count() != lost.Length + rocking.Length) throw new InvalidOperationException("Two chairs of the tasks stand in one place.");
        Shy(room, crowd, loose, rocking);
        Table(room, crowd, lost.Select(s => crowd.At[s]).ToArray());
        Clear(crowd, loose, lost.Concat(loose.Seats.Where(s => Clearing.Contains(H(crowd.At[s].x, crowd.At[s].z)) && !covers.Contains(s))).ToArray());
    }

    // Out of the crowd, with what is solid of it.
    static void Clear(ChairCrowd crowd, LooseChairs loose, int[] seats)
    {
        for (int i = 0; i < crowd.Kinds.Length; i++) crowd.Kinds[i].Seats = crowd.Kinds[i].Seats.Except(seats).ToArray();
        var gone = new HashSet<int>(seats.Distinct().Select(s => Array.IndexOf(loose.Seats, s)));
        foreach (int i in gone) UnityEngine.Object.DestroyImmediate(loose.Solids[i].gameObject);
        (loose.Seats, loose.Solids, loose.Away, loose.Lean) = (Without(loose.Seats, gone), Without(loose.Solids, gone), Without(loose.Away, gone), Without(loose.Lean, gone));
        for (int i = 0; i < loose.Solids.Length; i++) loose.Solids[i].GetComponent<LooseChair>().Which = i;
    }

    static void Shy(Room room, ChairCrowd crowd, LooseChairs loose, int[] seats)
    {
        var work = Task<ShyChairChore>(room, ChairsRoom, false, "Calm the frightened chair and give it back its leg", V(-1.55f, ChairRoom.Floor(1f), 1f));
        (work.Crowd, work.Loose, work.Seats, work.Dim) = (crowd, loose, seats, Dim(room));
        // The front to the way, because there he stands who strokes it.
        work.Places = Rows(work.transform, "Trembles here", seats.Length, i =>
        {
            Vector3 at = crowd.At[seats[i]], way = ChairRoom.NearestWay(at) - at;
            return (at, Yaw(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg));
        });
        Transform chair = work.Chair = Put(Models.ShyChair, work.transform, work.Places[0].localPosition, work.Places[0].localRotation);
        (work.Rocks, work.Leg) = (Of(chair, "Rocks"), Of(chair, "Leg"));
        work.Solid = Box(chair, "Touch the chair", V(0f, 0.5f, 0f), V(0.46f, 1f, 0.46f), Quaternion.identity);
        Touch(work.Solid.gameObject, work, 0);
    }

    static void Table(Room room, ChairCrowd crowd, Vector3[] lost)
    {
        var work = Task<TableChore>(room, ChairsRoom, true, "Bring four chairs to the big table and keep an eye on them", V(1.25f, 0.01f, -4.35f));
        Transform table = work.Table = Put(Models.JudgeTable, room.transform, TableAt, Quaternion.identity);
        // The ground of the demon is made of the boxes in here.
        Box(Group(room, "Solid"), "Judge table", TableAt + Vector3.up * 0.4f, V(2f * Models.TableHalf + 0.06f, 0.8f, 2f * Models.TableDeep + 0.06f), Quaternion.identity);
        work.Candles = Enumerable.Range(0, TableChore.Count).Select(i => Of(table, $"Flame {i}").gameObject).ToArray();
        work.Places = Rows(table, "Place", TableChore.Count, i => (Models.PlaceAt(i).at, Yaw(Models.PlaceAt(i).turn)));
        work.Guest = Put(Shrouded.Guest, table, Vector3.zero, Quaternion.identity);
        var chance = new System.Random(3);
        work.Starts = Rows(work.transform, "Lost", lost.Length, i => (lost[i], Yaw((float)chance.NextDouble() * 360f)));
        work.Chairs = work.Starts.Take(TableChore.Count).Select(s => Put(Models.JudgeChair, work.transform, s.localPosition, s.localRotation)).ToArray();
        work.Solids = work.Chairs.Select((c, i) =>
        {
            BoxCollider solid = Box(c, "Touch the chair", V(0f, 0.65f, -0.02f), V(0.44f, 1.3f, 0.44f), Quaternion.identity);
            Touch(solid.gameObject, work, i);
            return (Collider)solid;
        }).ToArray();
        (work.Lamp, work.Dim) = (Lamp(room, "Judge light", table, V(0f, 1.35f, 0f), "#ff9a4a", 5.5f), Dim(room));
    }

    // ---- The library

    static void Library(Room room)
    {
        Sort(room);
        Search(room);
    }

    static void Sort(Room room)
    {
        var work = Task<SortChore>(room, LibraryRoom, false, "Push four books back by colour", V(-1.9f, 0.01f, 2.9f));
        Vector3 at = V(-3.25f, 0f, 1.35f);
        Quaternion turn = Yaw(112f);
        Transform own = work.Case = Put(Models.BookCase, room.transform, at, turn);
        Box(Group(room, "Solid"), "Return case", at + Vector3.up * 0.76f, V(1.2f, 1.52f, 0.36f), turn);
        Quaternion Table(float side) => Yaw(side * 45f);
        // On the tables, and on the floor where nobody falls over them.
        (Vector3 at, float turn)[] lies =
        {
            (V(3f, 1.125f, -3f) + Table(1f) * V(0.35f, 0f, -0.12f), 60f), (V(-3f, 1.125f, -3f) + Table(-1f) * V(-0.4f, 0f, 0.1f), 10f),
            (V(-1.5f, 0.045f, -1.9f), 200f), (V(4.75f, 0.045f, 0.35f), 80f), (V(2.7f, 0.045f, 3.6f), 140f),
            (V(-6.5f, 0.045f, 1.9f), 30f), (V(6.6f, 0.045f, -1.95f), 250f), (V(-4.6f, 0.045f, -0.9f), 310f),
        };
        work.Lies = Rows(work.transform, "Lies", lies.Length, i => (lies[i].at, Yaw(lies[i].turn)));
        work.Holes = Rows(own, "Hole", SortChore.Books, i => (Models.HoleAt(i), Yaw(0f)));
        work.Covers = Enumerable.Range(0, SortChore.Books).Select(i => Put(Models.Book + i, work.transform, lies[i].at, Yaw(lies[i].turn) * Quaternion.Euler(0f, 0f, 90f))).ToArray();
        // Written on its back, for who stands before it.
        work.Names = work.Covers.Select(book =>
        {
            var name = new GameObject("Name", typeof(MeshFilter), typeof(MeshRenderer));
            name.transform.SetParent(book, false);
            name.transform.SetLocalPositionAndRotation(V(0f, 0f, 0.0055f), Yaw(180f));
            name.GetComponent<MeshRenderer>().sharedMaterial = Model.Clay();
            name.SetActive(false);
            return name.GetComponent<MeshFilter>();
        }).ToArray();
        work.Solids = work.Covers.Select((book, i) =>
        {
            // Larger than the book, so that nobody has to aim.
            BoxCollider solid = Box(book, "Touch the book", V(0f, 0.17f, -0.12f), V(0.14f, 0.42f, 0.36f), Quaternion.identity);
            Touch(solid.gameObject, work, i);
            return (Collider)solid;
        }).ToArray();
        for (int c = 0; c < SortChore.Books; c++) Touch(Box(own, $"Touch compartment {c}", Models.CompartmentAt(c) + V(0f, 0f, 0.1f), V(0.5f, 0.42f, 0.24f), Quaternion.identity).gameObject, work, SortChore.Books + c);
        work.Candle = Of(own, "Candle").gameObject;
        (work.Lamp, work.Dim) = (Lamp(room, "Case light", own, V(0.3f, 1.85f, 0.2f), "#ffab5c", 3.6f), Dim(room));
    }

    static void Search(Room room)
    {
        var work = Task<SearchChore>(room, LibraryRoom, true, "Listen for the books on the list upstairs", V(0f, 0.01f, -2.7f));
        Vector3 at = V(0.35f, 0f, 3.35f), list = V(0.55f, Gallery, -7.62f);
        Transform rack = Put(Models.Rack, room.transform, at, Yaw(180f)), desk = work.List = Put(Models.List, room.transform, list, Quaternion.identity);
        Box(Group(room, "Solid"), "List rack", at + Vector3.up * 0.9f, V(1.2f, 1.8f, 0.34f), Quaternion.identity);
        Box(Group(room, "Solid"), "List", list + Vector3.up * 0.5f, V(0.6f, 1f, 0.4f), Quaternion.identity);
        work.Slots = Rows(rack, "Slot", SearchChore.Books, i => (Models.SlotAt(i), Quaternion.identity));
        work.Ledges = Rows(rack, "Ledge", SearchChore.Listed, i => (Models.LedgeAt(i), Quaternion.identity));
        work.Covers = work.Slots.Select(slot =>
        {
            Transform book = Put(Models.Book + 0, work.transform, Vector3.zero, Quaternion.identity);
            book.SetPositionAndRotation(slot.position, slot.rotation);
            return book;
        }).ToArray();
        for (int i = 0; i < SearchChore.Books; i++) Touch(Box(work.Slots[i], $"Touch slot {i}", V(0f, 0.18f, -0.04f), V(0.32f, 0.38f, 0.2f), Quaternion.identity).gameObject, work, i);
        Transform slope = Of(desk, "Slope");
        (work.Cover, work.Page) = (Of(desk, "Cover"), Of(desk, "Page"));
        work.Lines = Enumerable.Range(0, SearchChore.Books).Select(i => Put(Models.Line + i, slope, Vector3.zero, Quaternion.identity)).ToArray();
        foreach (Transform line in work.Lines) line.gameObject.SetActive(false);
        Touch(Box(slope, "Touch the list", V(0f, 0.04f, 0f), V(0.8f, 0.14f, 0.5f), Quaternion.identity).gameObject, work, SearchChore.Books);
        work.Candles = Enumerable.Range(0, SearchChore.Listed).Select(i => Of(rack, $"Candle {i}").gameObject).ToArray();
        work.Lamp = Lamp(room, "Rack light", rack, V(0f, 2.35f, 0.25f), "#ffb067", 4f);
        work.ListLamp = Lamp(room, "List light", slope, V(-0.3f, 0.34f, -0.1f), "#ffb067", 2.6f);
        work.Dim = Dim(room);
    }

    // ---- The bath house

    static void Bath(Room room)
    {
        Hair(room);
        Pipe(room);
    }

    static void Hair(Room room)
    {
        var work = Task<DrainChore>(room, BathRoom, false, "Pull the hair out of the drain", V(-2.6f, 0.01f, 3f));
        // The one in the bath lies over the drain that is there.
        (Vector3 at, float turn)[] places = { (V(0f, -BathHouse.BathDeep + 0.022f, -0.15f), 200f), (V(3.75f, 0.004f, 3.05f), 100f), (V(3.35f, 0.004f, -3.45f), 20f) };
        work.Places = Rows(work.transform, "Stopped here", places.Length, i => (places[i].at, Yaw(places[i].turn)));
        Transform drain = work.Drain = Put(Models.Drain, work.transform, places[0].at, Yaw(places[0].turn));
        (work.Puddle, work.Heap) = (Of(drain, "Puddle"), Of(drain, "Heap"));
        work.Hairs = new GameObject("Hair", typeof(MeshFilter), typeof(MeshRenderer)).GetComponent<MeshFilter>();
        work.Hairs.transform.SetParent(drain, false);
        work.Hairs.GetComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        Touch(Box(drain, "Touch the hair", V(0f, 0.05f, 0f), V(0.5f, 0.12f, 0.5f), Quaternion.identity).gameObject, work, 0);
        work.Feet = Enumerable.Range(0, 6).Select(i => Put(Models.Feet, work.transform, Vector3.zero, Quaternion.identity)).ToArray();
        foreach (Transform foot in work.Feet) foot.gameObject.SetActive(false);
        work.Dim = Dim(room);
    }

    static void Pipe(Room room)
    {
        var work = Task<PipeChore>(room, BathRoom, true, "Shut the tap while one holds the pipe", V(5.35f, 0.01f, -2.9f));
        Vector3 at = V(7.5f, 0f, -0.86f);
        Transform own = Put(Models.Pipe, room.transform, at, Yaw(270f));
        Box(Group(room, "Solid"), "Burst pipe", at + V(-0.17f, 0.7f, 0f), V(0.34f, 1.4f, 1.36f), Quaternion.identity);
        (work.PipePart, work.Needle, work.Spray, work.Puddle) = (Of(own, "Pipe"), Of(own, "Needle"), Of(own, "Spray"), Of(own, "Puddle"));
        work.Cracks = Enumerable.Range(0, 3).Select(i => Of(own, $"Crack {i}")).ToArray();
        Touch(Box(own, "Touch the pipe", V(0f, Models.PipeHigh, Models.PipeOut + 0.02f), V(1.1f, 0.26f, 0.24f), Quaternion.identity).gameObject, work, PipeChore.Pipe);
        work.WheelPart = Of(Thing(room, "BathHouse tap"), "Wheel");
        Vector3 wheel = room.transform.InverseTransformPoint(work.WheelPart.position);
        Touch(Box(work.transform, "Touch the wheel", wheel + V(0.06f, 0f, 0f), V(0.14f, 0.74f, 0.74f), Quaternion.identity).gameObject, work, PipeChore.Wheel);
        work.Hanging = Thing(room, Shrouded.Hanging);
        Transform fire = Put(Models.Fire, work.transform, V(-5.795f, 0.53f, 4.25f), Yaw(90f));
        (work.Fire, work.FireLamp) = (fire.gameObject, Lamp(room, "Boiler light", fire, V(0f, 0.15f, 0.5f), "#ff7a2a", 6f));
        (work.Steam, work.Dim) = (RitualBones.Cloud(), Dim(room));
    }
}
