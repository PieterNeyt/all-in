// What Gerald takes and what he asks, apart from the scene.
public static class TradeRules
{
    // What lies in the room is of everybody. What somebody has on him he only sells himself.
    public static bool Takes(BagThing thing, int body, int home) => Goods.IsLoot(thing.What) && (thing.IsCarried ? thing.Body == body : thing.At.Room == home);

    // The three sheets of the shop.
    public static readonly string[] Pages = { "TOOLS", "DOORS", "GERALD" };

    public static int PageOf(Good good) => good == Good.Compass ? 2 : Locks.RoomOf(good) > 0 ? 1 : 0;

    // For on the screen: what it does first, then what it costs you. Two lines fit.
    public static string About(Good good) => good switch
    {
        Good.Torch => "Lights your way. The demon sees the light too.",
        Good.Goggles => "See heat: friends, the demon, fresh footprints. Lasts 160 seconds.",
        Good.Horn => "Blow it near the demon: he drops you and runs off. Works twice.",
        Good.Broom => "Hit the demon to knock him down for 2 seconds. Works once.",
        Good.Spell => "Opens the Library. Read it aloud at the sealed door.",
        Good.Welder => "Opens the Bath house. Burns the welded door open.",
        Good.Crowbar => "Opens the Dining hall. Breaks the planks off the door.",
        Good.Rope => "Tie it in a doorway. The demon trips: down for 5 seconds. Once.",
        Good.Wedge => "Keeps one door shut for 15 seconds. For you and friends too.",
        Good.Mouse => "Put it down. Its noise lures the demon to it for 10 seconds.",
        Good.Yarn => "Rolls to your bedroom. Follow the red thread back.",
        Good.LonelyHeart => "Put it in a room, ring the bell, hear the way back. Lasts 2 nights.",
        Good.Chalk => "Draw arrows and signs on walls, doors and floors.",
        Good.Tonic => "Drink it. A blood trail leads you to the nearest open task.",
        Good.GoldTooth => "Opens the Throne room. Put it in the mouth on the door.",
        Good.SoulWick => "Brings a dead friend back. Use it at the kettle in the Witch room.",
        Good.Compass => "Points the way to my missing parts. You lose it if you die.",
        _ => throw new System.ArgumentException($"Gerald does not sell {good}."),
    };
}
