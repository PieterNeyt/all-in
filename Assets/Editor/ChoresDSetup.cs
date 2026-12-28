using System.Linq;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: the tasks of the orangery, the theatre, the ballroom, the wedding hall and the upside room. Called by NightSetup after what lives in those rooms, and before the hooks look for room.
public static class ChoresDSetup
{
    // On the stage, and the pew where nobody sits: in the second row, right of the middle.
    static readonly Vector3 BoothAt = V(-3f, JesterTheatre.StageHigh, 5.4f), MirrorAt = V(0f, 0f, 1f), SeatAt = V(1.8f, 0f, -1.43f);
    static readonly Vector3[] SceneryAt = { V(-1.5f, JesterTheatre.StageHigh, 5.9f), V(1.4f, JesterTheatre.StageHigh, 6.5f), V(2.9f, JesterTheatre.StageHigh, 5.3f) };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static string Models() => $"{ChoreOrangery.All().Length + ChoreTheatre.All().Length + ChoreWedding.All().Length + ChoreUpside.All().Length + ChoreDungeon.All().Length} models for the tasks of the dungeon, the orangery, the theatre, the wedding hall and the upside room";

    public static void Add(House house)
    {
        int orangery = NightRooms.NumberOf(Orangery.Name), theatre = NightRooms.NumberOf(JesterTheatre.Name), wedding = NightRooms.NumberOf(WeddingHall.Name), upside = NightRooms.NumberOf(UpsideRoom.Name);
        Prune(house.Rooms[orangery], orangery);
        Well(house.Rooms[orangery], orangery);
        Puppet(house.Rooms[theatre], theatre);
        Stage(house.Rooms[theatre], theatre);
        int ballroom = NightRooms.NumberOf(Ballroom.Name);
        Bones(house.Rooms[ballroom], ballroom);
        Hoist(house.Rooms[ballroom], ballroom);
        Cake(house.Rooms[wedding], wedding);
        Veil(house.Rooms[wedding], wedding);
        Fish(house.Rooms[upside], upside);
        Lay(house.Rooms[upside], upside);
        int dungeon = NightRooms.NumberOf(DungeonCorridor.Name);
        Levers(house.Rooms[dungeon], dungeon);
    }

    // ---- The dungeon corridor

    static void Levers(Room room, int number)
    {
        var work = ChoresBSetup.Task<CellLevers>(room, number, true, "One reads the signs behind the grate, one pulls the levers", V(-0.3f, 0.01f, 0.5f));
        work.Levers = Enumerable.Range(0, CellLevers.Many).Select(i =>
        {
            Transform plate = Put(ChoreDungeon.Lever(i), work.transform, DungeonCorridor.LeverAt(i), Quaternion.Euler(0f, DungeonCorridor.LeverTurn, 0f));
            ChoresBSetup.Touch(plate, "Touch the lever", V(0f, 0.1f, 0.06f), V(0.24f, 0.62f, 0.16f), work, i);
            return Of(plate, "Arm");
        }).ToArray();
        Transform grate = work.Grate = Place(work.transform, "Behind the grate", DungeonCorridor.GrateMiddle, Quaternion.Euler(0f, DungeonCorridor.GrateTurn, 0f));
        work.Tablets = Enumerable.Range(0, CellLevers.Many).Select(i => ChoresBSetup.Hidden(Put(ChoreDungeon.Tablet(i), grate, Vector3.zero, Quaternion.identity))).ToArray();
        work.Eyes = ChoresBSetup.Hidden(Put(ChoreDeep.Eyes, grate, V(0f, 0f, -0.12f), Quaternion.identity)).gameObject;
        work.Eyes.transform.localScale = Vector3.one * 3f;
    }

    // ---- The wedding hall

    static void Cake(Room room, int number)
    {
        var work = ChoresBSetup.Task<CutCake>(room, number, false, "Cut the wedding cake", V(1.9f, 0.01f, 1.7f));
        Transform page = work.Page = Place(work.transform, "On the table", WeddingHall.CakeAt + Vector3.up * WeddingThings.TableHigh, Quaternion.Euler(0f, 180f, 0f)), things = Group(room, "Things");
        work.StandAt = Place(work.transform, "Whoever cuts", WeddingHall.CakeAt + V(0f, 0f, -0.98f), Quaternion.identity);
        work.Pieces = Enumerable.Range(0, CutCake.Slices).Select(i => Of(things, WeddingThings.SlicePart + i)).ToArray();
        (work.SliceTurn, work.High, work.Low, work.Heart) = (WeddingThings.SliceTurn, WeddingThings.CakeHigh, WeddingThings.CakeLow, WeddingThings.CakeHeart);
        work.Knife = Put(ChoreWedding.Knife, page, Vector3.zero, Quaternion.identity);
        // Where the blood comes to the edge of the plate.
        work.Pool = ChoresBSetup.Hidden(Put(ChoreWedding.Pool, page, V(0f, 0.004f, 0.52f), Quaternion.identity));
        work.Runs = ChoresBSetup.Hidden(Put(ChoreWedding.Runs, page, Vector3.zero, Quaternion.identity));
        work.Eye = ChoresBSetup.Hidden(Put(ChoreWedding.Eye, page, V(0f, 0.135f, WeddingThings.CakeHeart - 0.024f), Quaternion.identity));
        ChoresBSetup.Touch(page, "Touch the cake", V(0f, 0.16f, 0.36f), V(0.9f, 0.4f, 0.4f), work, 0);
    }

    static void Veil(Room room, int number)
    {
        var work = ChoresBSetup.Task<SewVeil>(room, number, true, "Mend her veil while a friend looks at her", V(1.1f, WeddingHall.StepHigh + 0.01f, 4.4f));
        Transform her = work.Her = Put(ChoreWedding.Bride, work.transform, WeddingHall.BrideAt, Quaternion.identity);
        (work.Head, work.Arm, work.Tear) = (Of(her, ChoreWedding.Head), Of(her, ChoreWedding.Arm), Of(her, ChoreWedding.Tear));
        work.Gaps = Enumerable.Range(0, SewVeil.Stitches).Select(i => Of(her, ChoreWedding.Gap + i)).ToArray();
        work.Threads = Enumerable.Range(0, SewVeil.Stitches).Select(i => Of(her, ChoreWedding.Stitch + i)).ToArray();
        work.Needle = ChoresBSetup.Hidden(Put(ChoreWedding.Needle, work.Tear, Vector3.zero, Quaternion.identity));
        work.StandAt = Place(work.transform, "Whoever sews", WeddingHall.BrideAt + V(0f, 0f, -0.82f), Quaternion.identity);
        ChoresBSetup.Touch(work.Tear, "Touch the veil", Vector3.zero, V(0.5f, 0.6f, 0.12f), work, 0);
        // Stands there only when she does.
        Box(her, "Solid bride", V(0f, 0.85f, 0f), V(0.42f, 1.7f, 0.36f), Quaternion.identity);
        her.gameObject.SetActive(false);
    }

    // ---- The orangery

    static void Prune(Room room, int number)
    {
        var work = ChoresBSetup.Task<PruneTree>(room, number, false, "Cut the dead twigs from the tree", V(1f, 0.01f, -1.3f));
        Transform page = work.Page = Put(ChoreOrangery.Bough, work.transform, V(0f, 1.23f, 0.05f), Quaternion.identity);
        work.StandAt = Place(work.transform, "Whoever prunes", V(0f, 0f, -0.64f), Quaternion.identity);
        Transform[] Every(string model) => Enumerable.Range(0, PruneTree.Count).Select(_ => ChoresBSetup.Hidden(Put(model, work.transform, Vector3.zero, Quaternion.identity))).ToArray();
        (work.Dry, work.Living, work.Finger) = (Every(ChoreOrangery.Dry), Every(ChoreOrangery.Living), ChoresBSetup.Hidden(Put(ChoreOrangery.Finger, work.transform, Vector3.zero, Quaternion.identity)));
        work.Blood = Enumerable.Range(0, PruneTree.Count).Select(i => ChoresBSetup.Hidden(Put(ChoreOrangery.Blood, page, PruneTree.Base(i), Quaternion.identity))).ToArray();
        work.Shears = Put(ChoreOrangery.Shears, work.transform, Vector3.zero, Quaternion.identity);
        work.Blades = new[] { Of(work.Shears, ChoreOrangery.LeftBlade), Of(work.Shears, ChoreOrangery.RightBlade) };
        // On the edge of the bed.
        work.ShearsRest = Place(work.transform, "Shears rest", Orangery.Tree + V(0.78f, Orangery.BedHigh + 0.02f, -0.72f), Quaternion.Euler(0f, 65f, 0f));
        ChoresBSetup.Touch(page, "Touch the bough", V(0f, 0f, 0f), V(1.3f, 0.5f, 0.2f), work, 0);
    }

    static void Well(Room room, int number)
    {
        var work = ChoresBSetup.Task<WellWater>(room, number, true, "Water the roots from the well", V(-2.6f, 0.01f, 3.7f));
        Transform own = work.transform, well = work.Well = Place(own, "At the well", Orangery.Well, Quaternion.identity);
        work.Pulley = Of(Group(room, "Things"), OrangeryThings.PulleyPart);
        (work.PulleyHigh, work.PulleySize, work.Deep) = (OrangeryThings.PulleyHigh, OrangeryThings.PulleySize, OrangeryThings.Water + 0.12f);
        work.Rim = V(0.49f, OrangeryThings.WellHigh + WellWater.LipHigh, -0.47f);
        work.Hauls = Place(well, "Whoever hauls", V(0f, 0f, -1.18f), Quaternion.identity);
        Transform line = Place(well, "Rope", Vector3.zero, Quaternion.identity);
        work.Line = line.gameObject.AddComponent<MeshFilter>();
        line.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        work.Pail = Put(ChoreOrangery.Pail, own, Vector3.zero, Quaternion.identity);
        work.Water = Of(work.Pail, ChoreOrangery.PailWater);
        work.Stream = ChoresBSetup.Hidden(Put(ChoreOrangery.Stream, own, Vector3.zero, Quaternion.identity));
        work.Arm = ChoresBSetup.Hidden(Put(ChoreParts.Arm, own, Vector3.zero, Quaternion.identity));
        // Out of the bed, to the side of the well.
        Vector3 way = V(-0.93f, 0f, 0.37f), from = Orangery.Tree + way * Orangery.BedHalf;
        Transform root = Place(own, "The thirsty root", from, Quaternion.LookRotation(way));
        (work.Lash, work.Flowers) = (Put(ChoreOrangery.Lash, root, Vector3.zero, Quaternion.identity), ChoresBSetup.Hidden(Put(ChoreOrangery.Flowers, root, Vector3.zero, Quaternion.identity)));
        work.Roots = Place(root, "Roots", V(0f, 0.05f, 0.36f), Quaternion.identity);
        work.Pours = Place(root, "Whoever pours", V(0f, 0f, 1.12f), Quaternion.identity);
        ChoresBSetup.Touch(well, "Touch the rope", V(0f, 1.45f, -0.45f), V(0.4f, 1f, 0.34f), work, WellWater.Rope);
        ChoresBSetup.Touch(well, "Touch the bucket", work.Rim + V(0f, 0.04f, 0f), V(0.42f, 0.5f, 0.42f), work, WellWater.Bucket);
        ChoresBSetup.Touch(root, "Touch the roots", V(0f, 0.12f, 0.4f), V(0.6f, 0.3f, 0.9f), work, WellWater.Pour);
    }

    // ---- The theatre

    static void Puppet(Room room, int number)
    {
        var work = ChoresBSetup.Task<Marionette>(room, number, false, "Let the marionette play her scene", V(-2.1f, JesterTheatre.StageHigh + 0.01f, 4.3f));
        Transform own = Put(ChoreTheatre.Booth, work.transform, BoothAt, Quaternion.identity), booth = work.Booth = Place(own, "Her stage", V(-0.19f, ChoreTheatre.BoothHigh, 0f), Quaternion.identity);
        work.StandAt = Place(own, "Whoever plays", V(0f, 0f, -0.68f), Quaternion.identity);
        work.Her = Figure(ChoreTheatre.Puppet, booth, Vector3.zero);
        work.Shadow = Figure(ChoreTheatre.Shadow, booth, ChoreTheatre.ShadowAt);
        // As flat as a shadow.
        work.Shadow.transform.localScale = V(1.2f, 1.2f, 0.04f);
        work.Cross = Put(ChoreTheatre.Cross, booth, V(0f, 0.6f, 0f), Quaternion.identity);
        Transform strings = Place(booth, "Strings", Vector3.zero, Quaternion.identity);
        work.Strings = strings.gameObject.AddComponent<MeshFilter>();
        strings.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        ChoresBSetup.Touch(booth, "Touch the marionette", V(0.19f, 0.42f, -0.02f), V(0.8f, 0.9f, 0.34f), work, 0);
        Box(Group(room, "Solid"), "Puppet booth", BoothAt + V(0f, 0.65f, 0f), V(0.95f, 1.3f, 0.46f), Quaternion.identity);
    }

    static PuppetFigure Figure(string model, Transform booth, Vector3 at)
    {
        Transform own = Put(model, booth, at, Quaternion.identity);
        var figure = own.gameObject.AddComponent<PuppetFigure>();
        Transform[] Both(string name) => new[] { Of(own, name + 0), Of(own, name + 1) };
        (figure.Hip, figure.Head, figure.Arms, figure.Legs, figure.Shins) = (Of(own, ChoreTheatre.Hip), Of(own, ChoreTheatre.Head), Both(ChoreTheatre.Arm), Both(ChoreTheatre.Leg), Both(ChoreTheatre.Shin));
        figure.Ties = Enumerable.Range(0, PuppetFigure.Tied).Select(i => Of(own, ChoreTheatre.Tie + i)).ToArray();
        return figure;
    }

    static void Stage(Room room, int number)
    {
        var work = ChoresBSetup.Task<StageLight>(room, number, true, "Light the stage, set the scenery straight", V(0.8f, JesterTheatre.StageHigh + 0.01f, 5.2f));
        Transform own = work.transform, mirror = Put(TheatreThings.MirrorName, own, MirrorAt, Quaternion.identity), solid = Group(room, "Solid");
        (work.Head, work.Shine, work.Beam) = (Of(mirror, TheatreThings.HeadPart), Of(mirror, TheatreThings.ShinePart), NewRoomsSetup.Beam(Of(mirror, TheatreThings.HeadPart)));
        ChoresBSetup.Touch(work.Head, "Touch the mirror", Vector3.zero, V(0.8f, 0.6f, 0.34f), work, StageLight.Mirror);
        Box(solid, "Candle mirror", MirrorAt + V(0f, 0.7f, 0f), V(0.45f, 1.4f, 0.45f), Quaternion.identity);
        work.Flats = SceneryAt.Select((at, i) => Put(ChoreTheatre.Flats[i], own, at, Quaternion.identity)).ToArray();
        work.StandAt = SceneryAt.Select(at => Place(own, "Whoever sets it straight", at + V(0f, 0f, -0.62f), Quaternion.identity)).ToArray();
        work.Middles = ChoreTheatre.Middles;
        for (int i = 0; i < StageLight.Pieces; i++)
        {
            ChoresBSetup.Touch(work.Flats[i], "Touch the scenery", V(0f, ChoreTheatre.Middles[i], 0f), V(0.9f, 1.7f, 0.1f), work, i + 1);
            Box(solid, "Scenery", SceneryAt[i] + V(0f, 0.9f, 0.15f), V(0.6f, 1.8f, 0.42f), Quaternion.identity);
        }
        work.Guest = ChoresBSetup.Hidden(Put(Shrouded.Guest, own, SeatAt, Quaternion.identity));
    }

    // ---- The ballroom

    static void Bones(Room room, int number)
    {
        var work = ChoresBSetup.Task<MusicianBones>(room, number, false, "Give the musicians their bones back", V(-2.4f, 0.01f, 2.4f));
        Transform own = work.transform, things = Group(room, "Things");
        Transform cellist = Of(things, Orchestra.Cellist), violinist = Of(things, Orchestra.Violinist), hornist = Of(things, Orchestra.Hornist);
        work.Bones = new[] { Of(cellist, Orchestra.Forearm), Of(violinist, Orchestra.Head), Of(hornist, Orchestra.Shin) };
        work.Axes = new[] { Vector3.forward, Vector3.up, Vector3.forward };
        work.Heads = new[] { cellist, violinist, hornist }.Select(m => Of(m, Orchestra.Head)).ToArray();
        work.Bows = new[] { cellist, violinist }.Select(m => Of(m, Orchestra.Forearm)).ToArray();
        work.Bow = Of(cellist, Orchestra.Bow);
        // Beside what he holds, on the side of what he misses.
        Vector3[] before = { V(0.75f, 0f, 0.7f), V(0.4f, 0f, 0.86f), V(-0.35f, 0f, 1f) };
        work.StandAt = Ballroom.Players.Select((p, i) => Place(own, "Whoever gives it back", p.At + Quaternion.Euler(0f, p.Turn, 0f) * before[i], Quaternion.identity)).ToArray();
        // Side by side on the velvet: the arm and the shin lie along it, the skull stands between them.
        (Vector3 at, Quaternion turn)[] lies = { (V(-0.62f, 0.02f, 0f), Quaternion.Euler(0f, 90f, 0f)), (V(-0.06f, 0f, 0f), Quaternion.Euler(0f, 160f, 0f)), (V(0.2f, 0.03f, 0f), Quaternion.Euler(0f, 90f, 90f)) };
        work.CaseAt = lies.Select(l => Place(own, "In the case", Ballroom.CaseAt + V(0f, Orchestra.CaseHigh, 0f) + l.at, l.turn)).ToArray();
        for (int i = 0; i < MusicianBones.Many; i++)
        {
            Transform player = Place(own, "At the musician", Ballroom.Players[i].At, Quaternion.Euler(0f, Ballroom.Players[i].Turn, 0f));
            ChoresBSetup.Touch(player, "Touch the musician", V(0f, 0.75f, 0.1f), V(0.7f, 1.3f, 0.7f), work, i);
            ChoresBSetup.Touch(own, "Touch the bone", Ballroom.CaseAt + V(-0.46f + 0.44f * i, 0.24f, 0f), V(0.36f, 0.16f, 0.4f), work, MusicianBones.Many + i);
        }
    }

    static void Hoist(Room room, int number)
    {
        var work = ChoresBSetup.Task<HoistChandelier>(room, number, true, "Hoist the chandelier, a rope on both sides", V(0f, 0.01f, -2.2f));
        Transform own = work.transform;
        work.Chandelier = Of(Group(room, "Things"), BallroomThings.ChandelierName);
        work.Lamp = Of(Group(room, "Lamps"), "Chandelier").GetComponent<Light>();
        work.Guest = ChoresBSetup.Hidden(Put(BallroomThings.GuestName, own, V(0f, HoistChandelier.Low - BallroomThings.RingLow, 0f), Quaternion.identity));
        // So that nobody walks through him.
        Box(work.Guest, "Him", V(0f, -1.15f, 0f), V(0.34f, 1.6f, 0.26f), Quaternion.identity);
        Transform line = Place(own, "Ropes", Vector3.zero, Quaternion.identity);
        work.Line = line.gameObject.AddComponent<MeshFilter>();
        line.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        float[] sides = { -1f, 1f };
        (work.Outer, work.Inner) = (sides.Select(s => Ballroom.Wheel(s, true)).ToArray(), sides.Select(s => Ballroom.Wheel(s, false)).ToArray());
        work.Sallies = sides.Select(s => Put(BallroomThings.SallyName, own, V(s * Ballroom.RopeX, 1.4f, 0f), Quaternion.identity)).ToArray();
        // Behind the rope, with the chandelier before him; a little aside, or the rope would stop him on his way there.
        work.StandAt = sides.Select(s => Place(own, "Whoever pulls", V(s * (Ballroom.RopeX + 0.62f), 0f, -0.3f), Quaternion.identity)).ToArray();
        for (int i = 0; i < 2; i++) ChoresBSetup.Touch(own, "Touch the rope", V(sides[i] * Ballroom.RopeX, 1.45f, 0f), V(0.14f, 1.2f, 0.14f), work, i);
    }

    // ---- The upside room, below the bare end of the table

    const float TheirTable = UpsideRoom.High - UpsideRoom.TableHigh;
    static readonly Vector3 BareEnd = V(1.05f, 0f, -0.6f), CageAt = V(2.2f, 0f, -2f);

    static void Fish(Room room, int number)
    {
        var work = ChoresBSetup.Task<HookSilver>(room, number, false, "Fish one piece of silver off the table above you", V(2.2f, 0.01f, -2.9f));
        Transform own = work.transform;
        work.Cage = ChoresBSetup.Hidden(Put(ChoreUpside.Cage, own, CageAt, Quaternion.identity));
        Box(work.Cage, "Silver cage", V(0f, ChoreUpside.CageHigh / 2f, 0f), V(0.5f, ChoreUpside.CageHigh, 0.5f), Quaternion.identity);
        work.ReelRest = Place(own, "Reel rests", CageAt + V(0f, ChoreUpside.CageHigh + 0.07f, 0f), Quaternion.Euler(10f, -115f, 0f));
        work.Reel = ChoresBSetup.Hidden(Put(ChoreUpside.Reel, own, work.ReelRest.localPosition, work.ReelRest.localRotation));
        work.Hook = ChoresBSetup.Hidden(Put(ChoreUpside.Hook, own, Vector3.zero, Quaternion.identity));
        work.Arm = ChoresBSetup.Hidden(Put(ChoreParts.Arm, own, Vector3.zero, Quaternion.identity));
        Transform line = ChoresBSetup.Hidden(Place(own, "Line", Vector3.zero, Quaternion.identity));
        work.Line = line.gameObject.AddComponent<MeshFilter>();
        line.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        work.Places = new[] { V(0.78f, TheirTable, -0.94f), V(1.36f, TheirTable, -0.84f), V(0.86f, TheirTable, -0.3f), V(1.32f, TheirTable, -0.26f) };
        // Against the lid of the cage, from below: they still fall up.
        work.Slots = new[] { V(-0.12f, 0f, -0.12f), V(0.12f, 0f, -0.12f), V(-0.12f, 0f, 0.12f), V(0.12f, 0f, 0.12f) }.Select(at => CageAt + at + Vector3.up * (ChoreUpside.CageHigh - 0.012f)).ToArray();
        work.Silver = ChoreUpside.Silver.Select((name, i) => ChoresBSetup.Hidden(Put(name, own, work.Places[i], Quaternion.Euler(0f, 0f, 180f)))).ToArray();
        (work.Eye, work.TableAt, work.Bare) = (ChoreUpside.Eye, TheirTable, Rect.MinMaxRect(0.6f, -1.12f, 1.5f, -0.08f));
        work.StandAt = Place(own, "Whoever fishes", V(BareEnd.x, 0f, -1.97f), Quaternion.identity);
        ChoresBSetup.Touch(work.Reel, "Touch the reel", V(0f, 0.06f, 0.05f), V(0.5f, 0.34f, 0.4f), work, 0);
    }

    static void Lay(Room room, int number)
    {
        const float claws = 0.245f;
        var work = ChoresBSetup.Task<TrayRise>(room, number, true, "Let the trays fall up onto the table", V(BareEnd.x, 0.01f, -2f));
        Transform own = work.transform;
        work.Frame = ChoresBSetup.Hidden(Put(ChoreUpside.Stand, own, BareEnd, Quaternion.identity));
        Box(work.Frame, "Tray stand", V(0f, ChoreUpside.ClawHigh / 2f, 0f), V(0.5f, ChoreUpside.ClawHigh, 0.56f), Quaternion.identity);
        work.Claws = new[] { -1f, 1f }.Select(side => Put(ChoreUpside.Claw, Place(work.Frame, "Claw", V(0f, ChoreUpside.ClawHigh - 0.02f, side * claws), Quaternion.Euler(0f, side < 0f ? 0f : 180f, 0f)), Vector3.zero, Quaternion.identity)).ToArray();
        work.Things = ChoreUpside.Trays.Select(name => ChoresBSetup.Hidden(Put(name, own, BareEnd, Quaternion.Euler(0f, 0f, 180f)))).ToArray();
        work.Loads = work.Things.Select(tray => Of(tray, "Load")).ToArray();
        work.Goals = new[] { -0.38f, 0f, 0.38f }.Select(z => V(BareEnd.x, TheirTable, BareEnd.z + z)).ToArray();
        (work.InClaws, work.Lower, work.TableAt, work.Half) = (BareEnd + Vector3.up * ChoreUpside.ClawHigh, 0.24f, TheirTable, ChoreUpside.TrayLong);
        (work.Cup, work.Shards) = (ChoresBSetup.Hidden(Put(ChoreUpside.Cup, own, Vector3.zero, Quaternion.identity)), ChoresBSetup.Hidden(Put(ChoreUpside.Shards, own, Vector3.zero, Quaternion.identity)));
        work.StandsAt = new[] { -1f, 1f }.Select(side => Place(own, "Whoever has an end", BareEnd + V(side * 0.86f, 0f, 0f), Quaternion.Euler(0f, -90f * side, 0f))).ToArray();
        work.Ends = Place(own, "Ends", work.InClaws, Quaternion.identity);
        for (int end = 0; end < 2; end++) ChoresBSetup.Touch(work.Ends, "Touch the tray", V((end == 0 ? -1f : 1f) * 0.36f, 0f, 0f), V(0.22f, 0.24f, 0.4f), work, end);
    }
}
