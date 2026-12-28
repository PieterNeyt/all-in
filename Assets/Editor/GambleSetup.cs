using System.Linq;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: the pit boss, his table and what is played on it, and the two who lost. Called by NightSetup after the other tasks, before the hooks look for room.
public static class GambleSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Add(House house)
    {
        int number = NightRooms.NumberOf(GambleRoom.Name);
        Room room = house.Rooms[number];
        Transform own = Place(room.transform, "Gambling", GambleRoom.TableAt, Quaternion.Euler(0f, GambleRoom.TableTurn, 0f));
        var table = own.gameObject.AddComponent<GambleTable>();
        (table.Number, table.Middle) = (number, own);
        Handles(own, table);
        GambleProps props = Props(own);
        var show = own.gameObject.AddComponent<GambleShow>();
        (show.Table, show.Props, show.Room) = (table, props, room);
        show.Figure = Put(PitBossModel.Name, own, V(0f, 0f, GambleRoom.BossZ), Quaternion.identity);
        show.Lamps = AllOf(Group(room, "Lamps"), GambleRoom.TableLamp).Select(l => l.GetComponent<Light>()).ToArray();
        Guests(room);
    }

    static void Handles(Transform own, GambleTable table)
    {
        for (int game = 0; game < 3; game++) for (int i = 0; i < GambleTable.Stakes; i++) ChoresBSetup.Touch(own, "Touch a stake", GambleThings.StakeAt(game, i) + V(0f, 0.06f, 0.01f), V(0.3f, 0.16f, 0.24f), table, GambleTable.StakeHandle((GambleGame)game, i));
        for (int i = 0; i < 2; i++) ChoresBSetup.Touch(own, "Touch higher or lower", GambleThings.PickAt(0, i) + V(0f, 0.03f, 0f), V(0.5f, 0.1f, 0.24f), table, GambleTable.PickHandle(GambleGame.Bones, i));
        for (int i = 0; i < 3; i++) ChoresBSetup.Touch(own, "Touch a part of the wheel", GambleThings.PickAt(2, i) + V(0f, 0.03f, 0f), V(0.32f, 0.1f, 0.24f), table, GambleTable.PickHandle(GambleGame.Wheel, i));
        for (int i = 0; i < GambleRules.Skulls; i++) ChoresBSetup.Touch(own, "Touch a skull", GambleThings.SkullAt(i) + V(0f, 0.12f, 0.02f), V(0.34f, 0.26f, 0.28f), table, GambleTable.PickHandle(GambleGame.Skulls, i));
        ChoresBSetup.Touch(own, "Touch the house chip", GambleThings.StakeAt(2, GambleTable.Stakes) + V(0f, 0.06f, 0.01f), V(0.3f, 0.16f, 0.24f), table, GambleTable.Chip);
        // The wheel itself is too far away for a hand: whoever points at it touches this.
        ChoresBSetup.Touch(own, "Touch the wheel", V(GambleThings.WheelX - 0.25f, 1.85f, -0.42f), V(1.5f, 1.7f, 0.06f), table, GambleTable.Wheel);
    }

    static GambleProps Props(Transform own)
    {
        var props = own.gameObject.AddComponent<GambleProps>();
        Transform At(string model, Vector3 at) => Put(model, own, at, Quaternion.identity);
        Transform Hidden(string model) => ChoresBSetup.Hidden(At(model, Vector3.zero));
        // What a stake is, for whoever comes in.
        for (int game = 0; game < 3; game++) for (int i = 0; i < GambleTable.Stakes; i++) At(GambleThings.CoinsName(i), GambleThings.StakeAt(game, i));
        props.Dice = Enumerable.Range(0, 2).Select(i => At(GambleThings.DieName, V(GambleThings.BonesX, GambleThings.High + GambleThings.DieHalf, GambleThings.PlayZ))).ToArray();
        props.Skulls = Enumerable.Range(0, GambleRules.Skulls).Select(i => At(GambleThings.SkullName, GambleThings.SkullAt(i))).ToArray();
        props.Eye = Hidden(GambleThings.EyeName);
        props.Stakes = Enumerable.Range(0, GambleTable.Stakes).Select(i => Hidden(GambleThings.CoinsName(i))).Append(Hidden(GambleThings.ChipName)).ToArray();
        (props.Chip = Hidden(GambleThings.ChipName)).localPosition = GambleThings.StakeAt(2, GambleTable.Stakes);
        props.Pays = Enumerable.Range(0, 5).Select(_ => Hidden(GambleThings.CoinsName(1))).ToArray();
        props.Cards = Enumerable.Range(0, Crew.Most).Select(_ => Hidden(GambleThings.CardName)).ToArray();
        props.DeckHalves = Enumerable.Range(0, 2).Select(i => At(GambleThings.DeckName, V(0.92f, GambleThings.High + 0.011f * i, -0.42f))).ToArray();
        Transform wheel = At(GambleThings.WheelName, V(GambleThings.WheelAt.x, 0f, GambleThings.WheelAt.z));
        (props.Wheel, props.Pointer) = (Of(wheel, GambleThings.TurnsPart), Of(wheel, GambleThings.PointerPart));
        Quaternion slate = Quaternion.LookRotation(GambleThings.SlateTurn * Vector3.back, GambleThings.SlateTurn * Vector3.up), flat = Quaternion.LookRotation(Vector3.down, Vector3.back);
        GamblePlate Plate(Vector3 at, Quaternion turn, float size, float below, float wide, bool isPale)
        {
            var plate = Place(own, "Words", at, turn).gameObject.AddComponent<GamblePlate>();
            (plate.Clay, plate.Size, plate.Below, plate.Wide, plate.IsPale) = (Model.Clay(), size, below, wide, isPale);
            return plate;
        }
        props.Slates = Enumerable.Range(0, 3).Select(game => Plate(GambleThings.SlateAt(game) + GambleThings.SlateTurn * V(0f, 0f, 0.003f), slate, 0.0062f, 0.0057f, 0.72f, true)).ToArray();
        // The stake comes to lie to the right of the words.
        props.Picks = Enumerable.Range(0, 2).Select(i => Plate(GambleThings.PickAt(0, i) + V(0.045f, 0.012f, 0f), flat, 0.0078f, 0.0062f, 0.27f, false))
            .Concat(Enumerable.Range(0, 3).Select(i => Plate(GambleThings.PickAt(2, i) + V(0.035f, 0.012f, 0f), flat, 0.0078f, 0.0058f, 0.22f, i != GambleRules.Bone))).ToArray();
        return props;
    }

    static void Guests(Room room)
    {
        var guests = Place(room.transform, "Who lost", Vector3.zero, Quaternion.identity).gameObject.AddComponent<GambleGuests>();
        guests.Room = room;
        guests.Heads = new[] { (GambleThings.SlumpedName, V(0f, 0.985f, 0.3f), Quaternion.Euler(48f, 0f, 14f)), (GambleThings.CardsName, V(0f, 1.15f, 0f), Quaternion.Euler(22f, 0f, -4f)) }
            .Select(g => Put(GambleThings.HeadName, Thing(room, g.Item1), g.Item2, g.Item3)).ToArray();
    }
}
