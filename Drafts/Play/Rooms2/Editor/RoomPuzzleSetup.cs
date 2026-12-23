using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Puts the game of a room on a room that stands in a scene. Everything it adds hangs under "Game", so doing it again starts clean.
public static class RoomPuzzleSetup
{
    const string Holder = "Game";

    // Rooms without a game here are left alone.
    public static void Add(Room room)
    {
        Transform old = room.transform.Find(Holder);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        foreach (Handle handle in room.GetComponentsInChildren<Handle>(true)) Object.DestroyImmediate(handle);
        switch (room.Name)
        {
            case "Library": Library(room); break;
            case "BathHouse": Bath(room); break;
            case "Chair room": Chairs(room); break;
            case "Clock room": Clock(room); break;
            case "Portrait gallery": Gallery(room); break;
            case "Arched corridor": Arched(room); break;
            case "Shrinking corridor": Shrinking(room); break;
            case "Bent corridor": Bent(room); break;
        }
        EditorUtility.SetDirty(room.gameObject);
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // ---- Finding

    static Transform[] AllOf(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();

    static Transform Of(Transform root, string name)
    {
        Transform[] found = AllOf(root, name);
        return found.Length > 0 ? found[0] : throw new ArgumentException($"{root.name} has no {name}.");
    }

    static Transform Group(Room room, string group) => room.transform.Find(group) ?? throw new ArgumentException($"{room.Name} has no {group}.");
    static Transform Thing(Room room, string name) => Of(Group(room, "Things"), name);
    static Transform Spot(Room room, string name) => Of(Group(room, "Spots"), name);
    static Collider Solid(Room room, string name) => Of(Group(room, "Solid"), name).GetComponent<Collider>();

    // ---- Making

    static T Game<T>(Room room) where T : MonoBehaviour
    {
        T game = Place(room.transform, Holder, Vector3.zero, Quaternion.identity).gameObject.AddComponent<T>();
        typeof(T).GetField("Room").SetValue(game, room);
        return game;
    }

    static Transform Place(Transform parent, string name, Vector3 at, Quaternion turn)
    {
        Transform item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(at, turn);
        return item;
    }

    static Transform Put(string model, Transform parent, Vector3 at, Quaternion turn)
    {
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(RoomProps.Load(model))).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(at, turn);
        return item;
    }

    static void Touch(GameObject thing, Component game, int number)
    {
        var handle = thing.AddComponent<Handle>();
        (handle.Owner, handle.Number) = (game, number);
    }

    static BoxCollider Box(Transform parent, string name, Vector3 at, Vector3 size, Quaternion turn)
    {
        var box = Place(parent, name, at, turn).gameObject.AddComponent<BoxCollider>();
        box.size = size;
        return box;
    }

    static BoxCollider Box(Transform parent, string name, Vector3 at, Vector3 size, Component game, int number)
    {
        BoxCollider box = Box(parent, name, at, size, Quaternion.identity);
        Touch(box.gameObject, game, number);
        return box;
    }

    // Lies over the floor and is only there for the steps.
    static BoxCollider Ground(Transform parent, Floor floor, Vector3 at, Vector3 size, float turn = 0f)
    {
        BoxCollider box = Box(parent, floor.ToString(), at, size, Quaternion.Euler(0f, turn, 0f));
        box.isTrigger = true;
        box.gameObject.AddComponent<Ground>().Floor = floor;
        return box;
    }

    static Written Write(Transform parent, string name, Vector3 at, Quaternion turn, Drawing what, Written.Hand by, string words, float size, float wide)
    {
        var writing = Place(parent, name, at, turn).gameObject.AddComponent<Written>();
        (writing.What, writing.By, writing.Words, writing.Size, writing.Wide, writing.Clay) = (what, by, words, size, wide, Model.Clay());
        return writing;
    }

    // ---- The rooms

    static void Library(Room room)
    {
        const int wall = 3;
        const float foot = 7.95f, around = wall * 45f;
        var game = Game<LibraryGame>(room);
        Transform own = game.transform, ladder = Thing(room, "Library ladder"), lectern = Thing(room, "Library lectern"), secret = Thing(room, "Library secret case");
        game.Wall = Place(own, "Wall", Quaternion.Euler(0f, around, 0f) * V(0f, 0f, foot), Quaternion.Euler(0f, around + 180f, 0f));
        (game.Ladder, game.LadderSolid) = (ladder, Solid(room, "Ladder"));
        (game.Case, game.CaseSolid) = (Of(secret, "Case"), Solid(room, "Secret case"));
        (game.Page, game.Clay) = (Of(lectern, "Page"), Model.Clay());
        Touch(game.LadderSolid.gameObject, game, LibraryGame.Ladders);
        Box(game.Wall, "Books in reach", V(0f, 2.95f, -0.14f), V(5.8f, 1.2f, 0.06f), game, LibraryGame.Shelves);
        game.Found = new Transform[LibraryRules.Books];
        for (int i = 0; i < LibraryRules.Books - 1; i++) game.Found[i] = Put("Library book", game.Wall, V(0f, 2.82f, -0.3f), Quaternion.identity);
        game.Found[LibraryRules.Books - 1] = Thing(room, "Library book");
        game.Falling = Put("Library book", own, Vector3.zero, Quaternion.identity);
        // On the back wall of the nook, above the desk.
        Quaternion into = Quaternion.Euler(0f, 225f, 0f);
        Transform paper = Put(RoomProps.Paper, own, into * V(0.35f, 1.5f, 11.13f), into);
        paper.localScale = V(0.9f, 0.7f, 1f);
        game.Map = Write(own, "Map", into * V(0.35f, 1.5f, 11.12f), into, Drawing.Map, Written.Hand.Round, "", 0f, 0f);
        game.Map.gameObject.SetActive(false);
    }

    static void Bath(Room room)
    {
        const float deep = 1.5f, middle = -0.15f, side = 4.2f;
        var game = Game<BathGame>(room);
        Transform own = game.transform, rail = Thing(room, "BathHouse towel rail");
        (game.Water, game.BathDeep) = (Of(Group(room, "Shell"), "Water"), deep);
        game.Flood = Put(RoomProps.Sheet, own, Vector3.zero, Quaternion.identity);
        game.Flood.gameObject.SetActive(false);
        game.Gauge = Place(own, "Hours", V(side, 0.8f - deep, middle), Quaternion.Euler(0f, 270f, 0f));
        game.Plug = Put(RoomProps.Plug, own, V(0f, 0.02f - deep, middle), Quaternion.identity);
        Box(game.Plug, "Touch", V(0f, 0.12f, 0f), V(0.36f, 0.24f, 0.36f), game, BathGame.Plugs);
        game.Chair = Put("Chair room bentwood chair", own, V(1.7f, -deep, 0.95f), Quaternion.Euler(0f, 100f, 0f));
        // On the back of the rest, the side that you see from the stairs.
        Write(game.Chair, "Pip", V(0f, 0.8f, -0.235f), Quaternion.identity, Drawing.Words, Written.Hand.Round, "Pip", 0.012f, 0.3f);
        game.Chair.gameObject.SetActive(false);
        game.BathFloor = Ground(own, Floor.Water, V(0f, 0.1f - deep, middle), V(side * 2f, 0.3f, 4.6f));
        game.RoomFloor = Ground(own, Floor.Water, V(0f, 0.05f, 0f), V(15f, 0.3f, 11f));
        game.RoomFloor.enabled = false;
        Transform herbs = Put(RoomProps.Herbs, rail, V(0.2f, -0.01f, 0.13f), Quaternion.identity);
        Box(herbs, "Touch", V(0f, -0.2f, 0f), V(0.2f, 0.4f, 0.12f), game, BathGame.Rack);
    }

    // Where the two of a pair are looked for: near the path, one after the other.
    static readonly Vector3[] PairsNear = { V(1.4f, 0f, -3.2f), V(-1.6f, 0f, 0.4f), V(1.4f, 0f, 4.8f) };

    static void Chairs(Room room)
    {
        const float tooHigh = 3.55f;
        ChairRoom.Seat[] seats = ChairRoom.Seats;
        var game = Game<ChairGame>(room);
        var crowd = game.gameObject.AddComponent<ChairCrowd>();
        (game.Crowd, crowd.Room, crowd.Clay) = (crowd, room, Model.Clay());
        crowd.At = Array.ConvertAll(seats, s => s.At);
        crowd.Above = Array.ConvertAll(seats, s => s.Above);
        crowd.Size = Array.ConvertAll(seats, s => s.Size);
        var chance = new System.Random(4);
        crowd.Off = Array.ConvertAll(seats, s => (float)chance.NextDouble() * 10f - 5f);
        crowd.Kinds = seats.Select((s, i) => (s.Name, i)).GroupBy(s => s.Name).Select(g => new ChairCrowd.Kind
        {
            Mesh = Of(RoomProps.Load(g.Key).transform, "Chair").GetComponent<MeshFilter>().sharedMesh,
            Seats = g.Select(s => s.i).ToArray()
        }).ToArray();
        // From here on the crowd draws them.
        var names = new HashSet<string>(seats.Select(s => s.Name));
        foreach (Transform chair in Group(room, "Things"))
            if (names.Contains(chair.name)) foreach (Renderer part in chair.GetComponentsInChildren<Renderer>(true)) part.enabled = false;

        // One solid for every stack, in the order of the seats.
        int[][] stacks = seats.Select((s, i) => (s.At, i)).GroupBy(s => s.At).Select(g => g.Select(s => s.i).ToArray()).ToArray();
        Transform[] solids = Group(room, "Solid").Cast<Transform>().Where(t => t.name == "Chair").ToArray();
        if (solids.Length != stacks.Length) throw new InvalidOperationException($"The chair room has {solids.Length} solid chairs and {stacks.Length} places. Make the room again.");
        var free = new List<int>();
        for (int i = 0; i < stacks.Length; i++)
        {
            if (stacks[i].Length > 1) continue;
            free.Add(stacks[i][0]);
            Touch(solids[i].gameObject, game, stacks[i][0]);
        }

        float Apart(int a, Vector3 b) => new Vector2(seats[a].At.x - b.x, seats[a].At.z - b.z).magnitude;
        (game.Below, game.Beside, game.Cords) = (new int[ChairRules.Cords], new int[ChairRules.Cords], new Transform[ChairRules.Cords]);
        for (int i = 0; i < ChairRules.Cords; i++)
        {
            Vector3 near = PairsNear[i];
            (int below, int beside) = (from a in free from b in free where a != b && Apart(a, seats[b].At) < 1f orderby Apart(a, near) + Apart(b, near) select (a, b)).First();
            free.Remove(below);
            free.Remove(beside);
            (game.Below[i], game.Beside[i]) = (below, beside);
            Vector3 at = seats[below].At, way = near - at;
            way.y = 0f;
            game.Cords[i] = Put(RoomProps.Cord, game.transform, at + way.normalized * 0.4f + Vector3.up * (tooHigh + 0.2f), Quaternion.identity);
            Box(game.Cords[i], "Touch", Vector3.up * 0.3f, V(0.22f, 0.7f, 0.22f), game, ChairGame.CordFrom + i);
        }
        crowd.Rows = Rows(seats, free);
    }

    // Side by side without a path in between.
    static ChairCrowd.Row[] Rows(ChairRoom.Seat[] seats, List<int> free)
    {
        const float deep = 0.65f, gap = 1f;
        var rows = new List<ChairCrowd.Row>();
        foreach (var line in free.GroupBy(i => Mathf.RoundToInt((seats[i].At.z + 6.8f) / deep)))
        {
            var row = new List<int>();
            foreach (int seat in line.OrderBy(i => seats[i].At.x))
            {
                if (row.Count > 0 && seats[seat].At.x - seats[row[row.Count - 1]].At.x > gap) Close();
                row.Add(seat);
            }
            Close();

            void Close()
            {
                if (row.Count > 1) rows.Add(new ChairCrowd.Row { Seats = row.ToArray() });
                row.Clear();
            }
        }
        return rows.ToArray();
    }

    static void Clock(Room room)
    {
        var game = Game<ClockGame>(room);
        Transform shell = Group(room, "Shell");
        (game.Pendulum, game.Lever, game.HourHand, game.MinuteHand, game.Place) = (Of(shell, "Pendulum"), Of(shell, "Lever"), Of(shell, "Dial hour hand"), Of(shell, "Dial minute hand"), Spot(room, "At the lever"));
        ClockRoom.Wheel[] wheels = ClockRoom.Wheels;
        (game.Wheels, game.TurnPerBeat, game.BobLow) = (Array.ConvertAll(wheels, w => Of(shell, w.Name)), ClockRoom.TurnPerBeat, 11.7f);
        (game.Turns, game.Phases, game.Ratios) = (Array.ConvertAll(wheels, w => w.Turn), Array.ConvertAll(wheels, w => w.Phase), Array.ConvertAll(wheels, w => w.Ratio));
        Transform lever = Spot(room, "Lever");
        // From 2.1 above the platform: only the tall one reaches it.
        Box(game.transform, "Touch the lever", lever.localPosition + V(0f, 0.2f, 0f), V(0.36f, 0.36f, 0.36f), game, 0);
    }

    static void Gallery(Room room)
    {
        var game = Game<GalleryGame>(room);
        Transform things = Group(room, "Things"), easel = Thing(room, "Portrait gallery easel"), frame = Thing(room, "Portrait gallery empty frame"), plate = Of(frame, "Name plate");
        (game.Sheet, game.FrameRoot) = (Of(easel, "Sheet"), frame);
        Transform[] sitters = things.Cast<Transform>().Where(t => t.name.StartsWith("Portrait gallery sitter")).ToArray();
        game.Eyes = Array.ConvertAll(sitters, s => Of(s, "Eyes"));
        game.Lights = Enumerable.Range(1, 4).Select(i => Of(Group(room, "Lamps"), "Wall light " + i).GetComponent<Light>()).ToArray();
        // They lean against the canvas.
        Quaternion lean = Quaternion.Euler(-9f, 0f, 0f);
        Vector3 up = lean * Vector3.up, ahead = lean * Vector3.forward;
        game.Photos = new Transform[GalleryRules.Photos];
        for (int i = 0; i < game.Photos.Length; i++) game.Photos[i] = Put("Puzzle photo", easel, V(0f, 0.62f, 0.12f) + lean * V(0f, 0.09f, 0.06f), Quaternion.LookRotation(-up, ahead));
        Box(easel, "Touch the cloth", V(0f, 1.25f, 0.44f), V(0.9f, 0.7f, 0.04f), game, GalleryGame.Cloth);
        Box(easel, "Touch the photo", V(0f, 0.62f, 0.44f), V(0.9f, 0.5f, 0.04f), game, GalleryGame.Picture);
        Box(frame, "Touch the frame", V(0f, 1.52f, 0.07f), V(1.1f, 2.2f, 0.06f), game, GalleryGame.Frame);
        Transform yellow = Of(things, "Portrait gallery sitter 3");
        Box(yellow, "Look at it", V(0f, 0f, 0.06f), V(0.9f, 1.1f, 0.06f), game, GalleryGame.Yellow);
        Quaternion toReader = Quaternion.Euler(0f, 180f, 0f);
        game.Reserved = Write(plate, "Reserved", V(0f, 0f, 0.014f), toReader, Drawing.Words, Written.Hand.Neat, "Reserved", 0.0045f, 0.3f).gameObject;
        game.Plate = Write(plate, "Gerald", V(0f, 0f, 0.014f), toReader, Drawing.Words, Written.Hand.Neat, "Gerald and friend. One night.", 0.0031f, 0.3f).gameObject;
        game.Plate.SetActive(false);
        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, 0f), V(2.2f, 0.2f, 20.6f));
    }

    static void Arched(Room room)
    {
        var game = Game<ArchedGame>(room);
        Transform drain = Thing(room, "Arched corridor drain");
        game.Grate = Of(drain, "Grate");
        // Turns up together with the grate; what lies under it can only be touched then.
        Box(game.Grate, "Touch", V(0f, 0.02f, -0.24f), V(0.56f, 0.06f, 0.56f), game, ArchedGame.Bars);
        Box(drain, "Touch the drain", V(0f, 0.01f, 0f), V(0.44f, 0.02f, 0.44f), game, ArchedGame.Hole);
        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.7f, 0.2f, 13.9f));
        game.Wet = Ground(game.transform, Floor.Water, V(0f, 0.05f, 7.1f), V(2.6f, 0.2f, 3.6f));
        game.Tag = Place(game.transform, "Tag", Vector3.zero, Quaternion.identity);
        Put(RoomProps.Paper, game.Tag, Vector3.zero, Quaternion.identity).localScale = V(0.12f, 0.2f, 1f);
        Write(game.Tag, "Words", V(0f, 0f, -0.002f), Quaternion.identity, Drawing.Words, Written.Hand.Round, "Do not disturb", 0.0028f, 0.1f);
        game.Tag.gameObject.SetActive(false);
    }

    static void Shrinking(Room room)
    {
        const float opening = 5.7f, gap = 0.5f, pair = 0.36f, last = -3.5f * pair;
        var game = Game<ShrinkingGame>(room);
        Vector3 before = V(0f, 0f, opening + gap + RoomProps.CrateHalf);
        game.From = Place(game.transform, "Crate stands", before, Quaternion.identity);
        game.To = Place(game.transform, "Crate goes", before + V(-1.25f, 0f, 0.3f), Quaternion.identity);
        game.Crate = Put(RoomProps.Crate, game.transform, before, Quaternion.identity);
        Box(game.Crate, "Touch", Vector3.up * RoomProps.CrateHalf, Vector3.one * RoomProps.CrateHalf * 2f, game, 0);
        // The last two places of the row are still free.
        Transform shoes = Thing(room, "Shoe row");
        Quaternion onFloor = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        Write(shoes, "Place for the thin one", V(last - pair, 0.012f, 0f), onFloor, Drawing.Soles, Written.Hand.Faded, "46", 0f, 0f);
        Write(shoes, "Place for the big one", V(last - pair * 2f, 0.012f, 0f), onFloor, Drawing.Soles, Written.Hand.Faded, "41", 0f, 0f);
        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.4f, 0.2f, 13.6f));
    }

    static void Bent(Room room)
    {
        var game = Game<BentGame>(room);
        game.Head = Of(Thing(room, "Bent corridor listener"), "Head");
        game.Ends = new[] { Spot(room, "Behind the corner"), Place(game.transform, "Behind the other corner", V(-4.25f, 0f, -2f), Quaternion.identity) };
        Box(game.Head, "Touch", V(0f, 0.12f, 0f), V(0.4f, 0.45f, 0.4f), game, 0);
        Ground(game.transform, Floor.Carpet, V(-4.25f, 0.05f, -1f), V(1.7f, 0.2f, 8.4f));
        Ground(game.transform, Floor.Carpet, V(1.7f, 0.05f, 4.25f), V(1.7f, 0.2f, 6.4f), 90f);
    }
}
