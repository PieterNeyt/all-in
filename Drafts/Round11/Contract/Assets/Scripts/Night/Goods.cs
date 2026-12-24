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
    public static Goods Of(Good good) => throw new NotImplementedException();
}
