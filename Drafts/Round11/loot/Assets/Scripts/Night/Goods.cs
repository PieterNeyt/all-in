using System;

public enum Good : byte
{
    None,
    // Loot, in the order of the catalogue: L01 to L19.
    Cutlery, Dentures, Receiver, PocketWatch, RoomKeys, Doll, Teapot, Crow, MusicBox, Suitcase, Candlestick, Helmet, Basin, EyeJar, GoldFrame, Skeleton, GoldChair, GoldClock, Bust,
    // Of Gerald.
    Torch, Dynamite, Goggles, Horn, Broom, Spell, Welder, Crowbar,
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
    public static bool IsLoot(Good good) => good >= Good.Cutlery && good <= Good.Bust;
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
        new Goods("Crowbar", Size.Small, 2f, 120),
    };
}
