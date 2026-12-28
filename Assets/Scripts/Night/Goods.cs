using System;

public enum Good : byte
{
    None,
    // Loot, in the order of the catalogue: L01 to L19.
    Cutlery, Dentures, Receiver, PocketWatch, RoomKeys, Doll, Teapot, Crow, MusicBox, Suitcase, Candlestick, Helmet, Basin, EyeJar, GoldFrame, Skeleton, GoldChair, GoldClock, Bust,
    // Of Gerald.
    Torch, Dynamite, Goggles, Horn, Broom, Spell, Welder, Crowbar,
    // Loot that does something, see Quirks. At the end, so that a game that was kept still fits.
    Egg, Mask, Heart, Coffin,
    // Of Gerald, two at a time.
    Rope, Bell,
    // What belongs to Gerald himself, in the order of ShopState.Parts.
    Brain, Leg, GeraldHeart, Behind,
    // Whoever died, in the order of Speaker.
    DriverBody, NerdBody, TouristBody, BroBody,
    // Of Gerald: three things for the kettle in the witch room. And what is brewed of it.
    SoulWick, Brew,
}

public enum Size : byte { Small, Medium, Large }

// Owner: loot. What there is to know about everything one can carry. The prefab is Assets/Models/<Name>.prefab.
public readonly struct Goods
{
    public readonly string Name;
    public readonly Size Size;
    public readonly float Kilos;
    // What Gerald gives for loot, or asks for his own things.
    public readonly int Coins;
    public Goods(string name, Size size, float kilos, int coins) => (Name, Size, Kilos, Coins) = (name, size, kilos, coins);
    public static bool IsLoot(Good good) => good >= Good.Cutlery && good <= Good.Bust || IsOdd(good);
    // One of a kind in a room.
    public static bool IsOdd(Good good) => good >= Good.Egg && good <= Good.Coffin;
    public static bool IsPart(Good good) => good >= Good.Brain && good <= Good.Behind;
    public static bool IsBody(Good good) => good >= Good.DriverBody && good <= Good.BroBody;
    public static Good BodyOf(int body) => Good.DriverBody + (byte)body;
    // Whose body this is.
    public static int Whose(Good good) => good - Good.DriverBody;
    // One for you and one for a friend.
    public static bool IsPair(Good good) => good == Good.Rope || good == Good.Bell;
    public static bool IsRare(Good good) => IsLoot(good) && Of(good).Coins >= 15;
    public static Goods Of(Good good) => all[(int)good];
    public static int Count => all.Length;

    static readonly Goods[] all =
    {
        default,
        new Goods("Silver cutlery", Size.Small, 0.4f, 2),
        new Goods("False teeth", Size.Small, 0.1f, 2),
        new Goods("Telephone receiver", Size.Small, 0.8f, 2),
        new Goods("Pocket watch", Size.Small, 0.2f, 2),
        new Goods("Room keys", Size.Small, 0.5f, 2),
        new Goods("Porcelain doll", Size.Medium, 1.5f, 5),
        new Goods("Silver teapot", Size.Medium, 2.5f, 5),
        new Goods("Stuffed crow", Size.Medium, 2f, 5),
        new Goods("Music box", Size.Medium, 1.8f, 5),
        new Goods("Guest suitcase", Size.Medium, 7f, 5),
        new Goods("Candelabrum", Size.Medium, 4f, 5),
        new Goods("Rusty helmet", Size.Medium, 5f, 5),
        new Goods("Copper basin", Size.Medium, 3f, 5),
        new Goods("Jar with an eye", Size.Medium, 3f, 15),
        new Goods("Golden frame", Size.Medium, 3f, 15),
        new Goods("Skeleton", Size.Large, 11f, 20),
        new Goods("Golden chair", Size.Large, 16f, 20),
        new Goods("Golden clock", Size.Large, 18f, 20),
        new Goods("Bust of the host", Size.Large, 14f, 20),
        new Goods("Torch", Size.Small, 0.5f, 5),
        new Goods("Dynamite", Size.Small, 1.5f, 100),
        new Goods("Night goggles", Size.Small, 0.6f, 40),
        new Goods("Horn", Size.Small, 0.5f, 25),
        new Goods("Broom", Size.Small, 1f, 10),
        new Goods("Spell", Size.Small, 0.1f, 30),
        new Goods("Welder", Size.Small, 2f, 70),
        new Goods("Crowbar", Size.Small, 2f, 80),
        new Goods("Warm egg", Size.Medium, 1.5f, 10),
        new Goods("Mask on a stick", Size.Medium, 0.8f, 15),
        new Goods("Heart of the host", Size.Medium, 1.5f, 45),
        new Goods("Small coffin", Size.Large, 24f, 50),
        new Goods("Rope", Size.Small, 1f, 15),
        new Goods("Bell", Size.Small, 0.4f, 12),
        new Goods("Gerald brain", Size.Large, 12f, 0),
        new Goods("Gerald leg", Size.Large, 14f, 0),
        new Goods("Gerald heart", Size.Large, 10f, 0),
        new Goods("Gerald behind", Size.Large, 20f, 0),
        new Goods("Body of the Driver", Size.Medium, 6f, 0),
        new Goods("Body of the Nerd", Size.Medium, 6f, 0),
        new Goods("Body of the Tourist", Size.Medium, 6f, 0),
        new Goods("Body of the Bro", Size.Medium, 6f, 0),
        new Goods("Soul wick", Size.Small, 0.6f, 15),
        new Goods("Brew", Size.Small, 0.8f, 0),
    };
}
