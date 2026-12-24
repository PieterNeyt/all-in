using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Puts the game of a room on a room that stands in a scene. Everything it adds hangs under "Game", so doing it again starts clean.
// The castle has no games now (RoomScenery): only the tools below are in use.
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
    static Vector2 H(float x, float y) => new Vector2(x, y);

    // ---- Finding

    public static Transform[] AllOf(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();

    public static Transform Of(Transform root, string name)
    {
        Transform[] found = AllOf(root, name);
        return found.Length > 0 ? found[0] : throw new ArgumentException($"{root.name} has no {name}.");
    }

    public static Transform Group(Room room, string group) => room.transform.Find(group) ?? throw new ArgumentException($"{room.Name} has no {group}.");
    public static Transform Thing(Room room, string name) => Of(Group(room, "Things"), name);
    static Transform Spot(Room room, string name) => Of(Group(room, "Spots"), name);
    public static Collider Solid(Room room, string name) => Of(Group(room, "Solid"), name).GetComponent<Collider>();

    // ---- Making

    static T Game<T>(Room room) where T : MonoBehaviour
    {
        T game = Place(room.transform, Holder, Vector3.zero, Quaternion.identity).gameObject.AddComponent<T>();
        typeof(T).GetField("Room").SetValue(game, room);
        return game;
    }

    public static Transform Place(Transform parent, string name, Vector3 at, Quaternion turn)
    {
        Transform item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(at, turn);
        return item;
    }

    public static Transform Put(string model, Transform parent, Vector3 at, Quaternion turn)
    {
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(RoomProps.Load(model))).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(at, turn);
        return item;
    }

    public static void Touch(GameObject thing, Component game, int number)
    {
        var handle = thing.AddComponent<Handle>();
        (handle.Owner, handle.Number) = (game, number);
    }

    public static BoxCollider Box(Transform parent, string name, Vector3 at, Vector3 size, Quaternion turn)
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
    public static BoxCollider Ground(Transform parent, Floor floor, Vector3 at, Vector3 size, float turn = 0f)
    {
        BoxCollider box = Box(parent, floor.ToString(), at, size, Quaternion.Euler(0f, turn, 0f));
        box.isTrigger = true;
        box.gameObject.AddComponent<Ground>().Floor = floor;
        return box;
    }

    public static Written Write(Transform parent, string name, Vector3 at, Quaternion turn, Drawing what, Written.Hand by, string words, float size, float wide)
    {
        var writing = Place(parent, name, at, turn).gameObject.AddComponent<Written>();
        (writing.What, writing.By, writing.Words, writing.Size, writing.Wide, writing.Clay) = (what, by, words, size, wide, Model.Clay());
        return writing;
    }

    // A paper with something written on it. Read from its -z.
    public static void Note(Transform parent, string name, Vector3 at, Quaternion turn, Vector2 size, Written.Hand by, string words, float letters)
    {
        Transform paper = Put(RoomProps.Paper, parent, at, turn);
        (paper.name, paper.localScale) = (name, V(size.x, size.y, 1f));
        Write(parent, name + ", words", at + turn * V(0f, 0f, -0.003f), turn, Drawing.Words, by, words, letters, size.x * 0.86f);
    }

    // ---- The rooms

    // Three red books on every wall upstairs but the two at the clock and the stairs, one low, one in the middle and one high.
    static void LibraryAbove(Room room, LibraryGame game)
    {
        const float up = 4.7f, front = 8.07f, foot = 0.16f, step = 0.44f, bay = 1.2f;
        Transform own = game.transform, things = Group(room, "Things");
        game.Red = new Transform[(LibraryRules.LastWall - LibraryRules.FirstWall + 1) * 3];
        for (int i = 0; i < game.Red.Length; i++)
        {
            int wall = LibraryRules.FirstWall + i / 3, shelf = i % 3;
            Quaternion way = Quaternion.Euler(0f, wall * 45f, 0f), inward = way * Quaternion.Euler(0f, 180f, 0f);
            float along = ((shelf + wall + 2) % 3 - 1) * bay, high = foot + (1 + shelf * 2) * step;
            game.Red[i] = Put(RoomThings.RedBook, own, way * V(along, up + high, front), inward);
            // Taller than the book, so that nobody has to bend or aim.
            float bottom = shelf == 0 ? 0.35f : shelf == 1 ? 1.2f : 2.2f, top = shelf == 0 ? 1.12f : shelf == 1 ? 2f : 2.8f;
            BoxCollider touch = Box(own, "Touch red book", way * V(along, up + (bottom + top) / 2f, front + 0.05f), V(0.6f, top - bottom, 0.16f), inward);
            Touch(touch.gameObject, game, LibraryGame.RedFrom + i);
        }
        game.Arrow = Put(RoomThings.Needle, own, V(0f, 2.6f, 0f), Quaternion.identity);
        game.Dots = Enumerable.Range(1, 3).Select(i => Of(game.Arrow, "Light " + i).gameObject).ToArray();
        game.Star = Place(own, "Needle light", V(0f, 3.3f, 0f), Quaternion.identity).gameObject.AddComponent<Light>();
        (game.Star.type, game.Star.color, game.Star.range, game.Star.intensity, game.Star.shadows) = (LightType.Point, new Color(1f, 0.8f, 0.45f), 3.5f, 2f, LightShadows.None);
        game.Low = new[] { "Table light right", "Table light left", "Shelf light left", "Shelf light right", "Shelf light stairs" }.Select(n => Of(Group(room, "Lamps"), n).GetComponent<Light>()).ToArray();

        game.GlobeWorld = Of(Thing(room, "Library globe"), "World");
        Box(own, "Touch the globe", V(3.2f, 1.05f, 1.9f), V(1.02f, 0.9f, 1.02f), game, LibraryGame.Globe);
        game.OldClockAt = Box(own, "Touch the old clock", V(0f, up + 1.2f, 7.93f), V(0.72f, 1.7f, 0.08f), game, LibraryGame.OldClock).transform;
        Vector3 pile = Quaternion.Euler(0f, 315f, 0f) * V(0.6f, up, 7.5f);
        game.PileAt = AllOf(things, "Library pile").OrderBy(p => (p.localPosition - pile).sqrMagnitude).First();
        Box(own, "Touch the pile", pile + V(0f, 0.3f, 0f), V(0.46f, 0.6f, 0.46f), game, LibraryGame.Pile);
        game.Thrown = Put("Library book", own, Vector3.zero, Quaternion.identity);

        // On the posts between the shelves, before the books.
        Quaternion door = Quaternion.Euler(0f, 180f, 0f), second = Quaternion.Euler(0f, 90f, 0f);
        Note(own, "Rules of the library", door * V(-0.6f, up + 1.62f, 8.02f), door, H(0.34f, 0.42f), Written.Hand.Neat, "Rules. 1: One looks down. 2: One gets the book. 3: Nobody asks who else is reading.", 0.0031f);
        Note(own, "Late book", second * V(1.8f, up + 1.5f, 8.02f), second, H(0.3f, 0.32f), Written.Hand.Round, "I brought the book back late. They kept me instead.", 0.003f);
    }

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
        LibraryAbove(room, game);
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

        // The tap: the wheel on the left wall, a bracket beside it, and the pin high in the corner across the room.
        const float wallX = -7.5f, wheelHigh = 1.2f, wheelZ = 2.55f, holeZ = 2.02f;
        game.Wheel = Of(Thing(room, "BathHouse tap"), "Wheel");
        Box(own, "Touch the wheel", V(-6.9f, wheelHigh, wheelZ), V(0.1f, 0.74f, 0.74f), game, BathGame.Wheels);
        Put(BathProps.Bracket, own, V(wallX, wheelHigh, holeZ), Quaternion.Euler(0f, 90f, 0f));
        Box(own, "Touch the hole", V(-7.2f, wheelHigh, holeZ - 0.03f), V(0.56f, 0.34f, 0.26f), game, BathGame.Hole);
        game.PinHome = Place(own, "Pin goes here", V(wallX + 0.44f, wheelHigh, holeZ - 0.04f), Quaternion.identity);
        Quaternion corner = Quaternion.LookRotation(V(-1f, 0f, 1f));
        Vector3 hook = V(6.5f, 2.32f, -4.5f) + corner * V(0.35f, 0f, 0.03f);
        Put(BathProps.Hook, own, hook, corner);
        game.Pin = Put(BathProps.Pin, own, hook + corner * V(0f, -0.045f, 0.1f), corner * Quaternion.Euler(90f, 0f, 0f));
        Box(own, "Touch the pin", hook + corner * V(0f, -0.02f, 0.1f), V(0.26f, 0.28f, 0.26f), game, BathGame.Hook);
        game.Stream = Put(BathProps.Stream, own, V(3.95f, 0.64f, middle), Quaternion.identity);

        // The drain: the cistern in the last cubicle, higher than the big one can reach.
        Vector3 cistern = V(3.05f, 2.03f, 5.3f);
        game.FlushArm = Put(BathProps.Lever, own, cistern, Quaternion.Euler(0f, 180f, 0f));
        Box(own, "Touch the lever", cistern + V(0f, 0.22f, -0.04f), V(0.34f, 0.3f, 0.24f), game, BathGame.Lever);
        // The only one that somebody can hide in.
        var torn = game.gameObject.AddComponent<TornDoor>();
        (torn.Leaf, torn.Solid) = (AllOf(Group(room, "Things"), "BathHouse cubicle door")[5], (BoxCollider)Solid(room, "Door 6"));
        game.Shoes = Thing(room, "BathHouse shoes");
        Transform Stand(Vector3 at, float turn) => Place(own, "Shoes stand", at, Quaternion.Euler(0f, turn, 0f));
        game.ShoePlaces = new[] { Stand(game.Shoes.localPosition, game.Shoes.localEulerAngles.y), Stand(V(0.45f, 0f, 4.45f), 160f), Stand(V(2.2f, 0f, 4.7f), 90f), Stand(V(1.15f, -deep, 0.95f), 100f) };

        // Things that answer.
        Collider cubicle = Solid(room, "Door 2");
        game.KnockedDoor = cubicle.transform;
        Touch(cubicle.gameObject, game, BathGame.Cubicle);
        Touch(Solid(room, "Basket").gameObject, game, BathGame.Basket);
        string[] wiped = { "Behind you", "No, the other behind you", "Better wet" };
        float[] basins = { 1.3f, 2.75f, 4.2f };
        game.Mirrors = new GameObject[wiped.Length];
        for (int i = 0; i < wiped.Length; i++)
        {
            Vector3 mirror = V(basins[i], 1.62f, -5.5f);
            Box(own, "Touch the mirror", mirror + V(0f, 0.05f, 0.06f), V(0.5f, 0.6f, 0.03f), game, BathGame.MirrorFrom + i);
            game.Mirrors[i] = Write(own, "In the steam", mirror + V(0f, 0f, 0.05f), Quaternion.Euler(0f, 180f, 0f), Drawing.Words, Written.Hand.Faded, wiped[i], 0.006f, 0.42f).gameObject;
            game.Mirrors[i].SetActive(false);
        }
    }

    // Where the two of a pair are looked for: near the path, one after the other.
    static readonly Vector3[] PairsNear = { V(1.4f, 0f, -3.2f), V(-1.6f, 0f, 0.4f), V(1.4f, 0f, 4.8f) };
    // On the carpet: around each of these the chair that turns away is chosen. The last one is below the window.
    static readonly Vector3[] OddsNear = { V(1.35f, 0f, -3.6f), V(-1.6f, 0f, 1f), V(1.5f, 0f, 4.4f), V(0.3f, 0f, 6.4f) };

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

        const int each = 3;
        game.Odds = OddsNear.SelectMany(near => free.OrderBy(i => Apart(i, near)).Take(each)).ToArray();
        Collider good = Solid(room, "Clean chair");
        game.Good = Place(game.transform, "Good chair", good.transform.localPosition + Vector3.down * 0.47f, Quaternion.identity);
        Touch(good.gameObject, game, ChairGame.GoodChair);
        // On the front of the back rest.
        Transform thanks = Place(game.transform, "Thanks", game.Good.localPosition + V(0f, 0.78f, 0.17f), Quaternion.Euler(10f, 0f, 0f));
        Put(RoomProps.Paper, thanks, Vector3.zero, Quaternion.identity).localScale = V(0.44f, 0.36f, 1f);
        Write(thanks, "Words", V(0f, 0f, -0.003f), Quaternion.identity, Drawing.Words, Written.Hand.Host, "Thank you for sitting. Two seats are now yours. Next to Barnaby.", 0.0028f, 0.19f);
        game.Thanks = thanks.gameObject;
        game.Thanks.SetActive(false);
        Box(game.transform, "Touch the curtain", V(-1.5f, 2f, 6.95f), V(1.1f, 1.8f, 0.06f), game, ChairGame.Curtain);
        // On top of the low stack: only the tall one reaches it.
        ChairRoom.Seat high = seats.Where(s => (s.At - V(2.4f, s.At.y, -1.5f)).sqrMagnitude < 0.01f).OrderBy(s => s.Above.y).Last();
        Quaternion turned = Quaternion.Euler(0f, high.Turn, 0f);
        Put(RoomProps.Paper, game.transform, high.At + turned * (high.Above + V(0.03f, 0.83f, -0.17f)), turned * Quaternion.Euler(10f, 180f, 6f)).localScale = V(0.38f, 0.2f, 1f);
        Box(game.transform, "Touch the ticket", V(2.4f, 2.43f, -1.5f), V(0.52f, 0.2f, 0.52f), game, ChairGame.Ticket);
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
        // The small clocks that both can reach. The first one is right and stands still for good.
        const float lowest = 1.2f, highest = 2.15f;
        int[] small = Enumerable.Range(1, ClockRoom.SmallClocks.Length - 1).Where(i => ClockRoom.SmallClocks[i].At.y > lowest && ClockRoom.SmallClocks[i].At.y < highest).ToArray();
        game.Small = Array.ConvertAll(small, i => Of(shell, "Small minute hand " + (i + 1)));
        for (int i = 0; i < small.Length; i++)
        {
            ClockRoom.SmallClock clock = ClockRoom.SmallClocks[small[i]];
            Quaternion turn = Quaternion.Euler(0f, clock.Turn, 0f);
            float wide = Mathf.Max(clock.Size * 2.2f, 0.4f);
            Touch(Box(game.transform, "Touch a small clock", clock.At + turn * V(0f, 0f, clock.Size * 0.2f + 0.05f), V(wide, wide, clock.Size * 0.4f + 0.1f), turn).gameObject, game, ClockGame.ClockFrom + i);
        }
        // Before the glass and behind the hands. The wall around the dial hides him until he comes.
        game.Shadow = Put(RoomThings.Shadow, game.transform, V(3.4f, 5.3f, 7.15f), Quaternion.identity);

        // Below the platform, where one waits for the other.
        Quaternion below = Quaternion.Euler(0f, -15f, 0f);
        Touch(Box(game.transform, "Listen here", below * V(0f, 1.4f, 6.93f), V(0.7f, 0.9f, 0.08f), below).gameObject, game, ClockGame.Ear);
        Quaternion further = Quaternion.Euler(0f, -9f, 0f);
        Note(game.transform, "Minute", further * V(0f, 1.45f, 6.85f), further, H(0.34f, 0.34f), Written.Hand.Faded, "I only sat down for a minute. It is still that minute.", 0.0034f);
        Quaternion beside = Quaternion.Euler(0f, 9f, 0f);
        Note(game.transform, "Seven", beside * V(0f, 4.8f, 6.85f), beside, H(0.3f, 0.36f), Written.Hand.Neat, "Breakfast is at seven. Seven is when we say so.", 0.0034f);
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
        // The ones at eye level that both can touch. The yellow one keeps to itself.
        const float tooHigh = 2.3f;
        game.Low = Enumerable.Range(0, sitters.Length).Where(i => sitters[i].localPosition.y < tooHigh && sitters[i].name != yellow.name).ToArray();
        foreach (int i in game.Low) Box(sitters[i], "Touch the portrait", V(0f, -0.1f, 0.07f), V(0.8f, 1f, 0.12f), game, GalleryGame.Sitter + i);
        // On the stain below the loose corner of the carpet.
        game.BelowCarpet = Place(game.transform, "Below the carpet", V(0.88f, 0.012f, -9.98f), Quaternion.Euler(0f, 30f, 0f));
        Put("Puzzle photo", game.BelowCarpet, Vector3.zero, Quaternion.identity);
        Box(game.BelowCarpet, "Touch", V(0f, 0.06f, 0f), V(0.55f, 0.14f, 0.55f), game, GalleryGame.Carpet);
        // The empty chair at both suppers.
        game.Late = AllOf(things, "Portrait gallery supper").Select(s => Put(RoomThings.Guest, s, V(0.48f, 0f, 0.052f), Quaternion.identity).gameObject).ToArray();
        game.Candle = Of(Group(room, "Lamps"), "Candle light").GetComponent<Light>();
        Box(game.transform, "Touch the candles", V(2.3f, 0.45f, 9.9f), V(0.7f, 0.9f, 0.7f), game, GalleryGame.Candles);
        foreach (Transform bench in AllOf(things, "Portrait gallery bench")) Box(bench, "Touch the cushion", V(0f, 0.46f, 0f), V(1.2f, 0.12f, 0.45f), game, GalleryGame.Bench);
        Quaternion wall = Quaternion.Euler(0f, 90f, 0f);
        Note(game.transform, "Do not feed", V(3.42f, 1.3f, -3.2f), wall, H(0.3f, 0.36f), Written.Hand.Neat, "Please do not feed the portraits. They had a guest.", 0.0034f);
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
        game.Hinge = Of(Thing(room, "Corridor crack door"), "Hinge");
        game.Across = Place(game.transform, "Across from the door", V(-1.95f, 1.5f, 2.625f), Quaternion.identity);
        Box(game.transform, "Touch the crack door", V(1.97f, 1.1f, 2.625f), V(0.06f, 1.7f, 0.7f), game, ArchedGame.CrackDoor);
    }

    static void Shrinking(Room room)
    {
        const float opening = 5.7f, gap = 0.5f;
        var game = Game<ShrinkingGame>(room);
        Vector3 before = V(0f, 0f, opening + gap + RoomProps.CrateHalf);
        game.From = Place(game.transform, "Crate stands", before, Quaternion.identity);
        game.To = Place(game.transform, "Crate goes", before + V(-1.25f, 0f, 0.3f), Quaternion.identity);
        game.Crate = Put(RoomProps.Crate, game.transform, before, Quaternion.identity);
        Box(game.Crate, "Touch", Vector3.up * RoomProps.CrateHalf, Vector3.one * RoomProps.CrateHalf * 2f, game, 0);
        Shoes(room);
        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.4f, 0.2f, 13.6f));
    }

    // The last two places of the row are still free.
    public static void Shoes(Room room)
    {
        const float pair = 0.36f, last = -3.5f * pair;
        Transform shoes = Thing(room, "Shoe row");
        Quaternion onFloor = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        Write(shoes, "Place for the thin one", V(last - pair, 0.012f, 0f), onFloor, Drawing.Soles, Written.Hand.Faded, "46", 0f, 0f);
        Write(shoes, "Place for the big one", V(last - pair * 2f, 0.012f, 0f), onFloor, Drawing.Soles, Written.Hand.Faded, "41", 0f, 0f);

        // Low enough to step over, high enough to look at.
        var row = Place(shoes, "New shoes", V(last - pair * 1.5f, 0f, 0f), Quaternion.identity).gameObject.AddComponent<ShrinkingShoes>();
        (row.Room, row.Shoes) = (room, new GameObject[2]);
        for (int i = 0; i < 2; i++)
        {
            Vector3 at = V(pair * (0.5f - i), 0f, 0f);
            Box(row.transform, "Touch", at + Vector3.up * 0.12f, V(0.32f, 0.24f, 0.42f), row, i);
            Transform own = Put("BathHouse shoes", row.transform, at, Quaternion.identity);
            own.localScale = Vector3.one * (i == 0 ? 1.3f : 1.12f);
            row.Shoes[i] = own.gameObject;
            row.Shoes[i].SetActive(false);
        }
    }

    static void Bent(Room room)
    {
        var game = Game<BentGame>(room);
        game.Head = Of(Thing(room, "Bent corridor listener"), "Head");
        game.Ends = new[] { Spot(room, "Behind the corner"), Place(game.transform, "Behind the other corner", V(-4.25f, 0f, -2f), Quaternion.identity) };
        Box(game.Head, "Touch", V(0f, 0.12f, 0f), V(0.4f, 0.45f, 0.4f), game, 0);
        game.Corner = Place(game.transform, "Corner", V(-2.25f, 0f, 2.25f), Quaternion.identity);
        // In front of the one who listened, noses to the wall.
        game.Left = Put("BathHouse shoes", game.transform, V(-4.95f, 0f, 4.95f), Quaternion.Euler(0f, 315f, 0f)).gameObject;
        game.Left.SetActive(false);
        Ground(game.transform, Floor.Carpet, V(-4.25f, 0.05f, -1f), V(1.7f, 0.2f, 8.4f));
        Ground(game.transform, Floor.Carpet, V(1.7f, 0.05f, 4.25f), V(1.7f, 0.2f, 6.4f), 90f);
    }
}
