// What Gerald takes and what he asks, apart from the scene.
public static class TradeRules
{
    // What lies in the room is of everybody. What somebody has on him he only sells himself.
    public static bool Takes(BagThing thing, int body, int home) => Goods.IsLoot(thing.What) && (thing.IsCarried ? thing.Body == body : thing.At.Room == home);

    // For on the screen. He never says what the dynamite is for.
    public static string About(Good good) => good switch
    {
        Good.Torch => "Light. He sees it too.",
        Good.Goggles => "See in the dark. They do not last the night.",
        Good.Horn => "He runs, and lets go of anything. Two blows.",
        Good.Broom => "Knocks him down once, and breaks.",
        Good.Spell => "To read aloud at the sealed door.",
        Good.Welder => "For the door that is welded shut.",
        Good.Crowbar => "For the door with the planks.",
        Good.Rope => "Two ends. Each hold one, and he falls over it.",
        Good.Bell => "Two of them. Shake one, the other one rings.",
        Good.SoulWick => "For the kettle under the stairs. Brings back who died.",
        Good.Dynamite => "Works once. Stand back.",
        _ => throw new System.ArgumentException($"Gerald does not sell {good}."),
    };
}
