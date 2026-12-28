using System;

public enum Good : byte
{
    None,
    // Loot, in the order of the catalogue: L01 to L19.
    Cutlery, Dentures, Receiver, PocketWatch, RoomKeys, Doll, Teapot, Crow, MusicBox, Suitcase, Candlestick, Helmet, Basin, EyeJar, GoldFrame, Skeleton, GoldChair, GoldClock, Bust,
    // Of Gerald. He does not sell Dynamite any more: it keeps its number for games that were kept.
    Torch, Dynamite, Goggles, Horn, Broom, Spell, Welder, Crowbar,
    // Loot that does something, see Quirks. At the end, so that a game that was kept still fits.
    Egg, Mask, Heart, Coffin,
    // Of Gerald. The bell calls a lonely heart, and is not sold alone.
    Rope, Bell,
    // What belongs to Gerald himself, in the order of ShopState.Parts.
    Brain, Leg, GeraldHeart, Behind,
    // Whoever died, in the order of Speaker.
    DriverBody, NerdBody, TouristBody, BroBody,
    // Of Gerald: three things for the kettle in the witch room. And what is brewed of it.
    SoulWick, Brew,
    // Of Gerald: points at the door to the part of him that is wanted tonight.
    Compass,
    // For the hole between the teeth before the throne room.
    GoldTooth,
    // From the shelves of the witch room, for the kettle there: see KettleRules. They never leave that room.
    Salt, ToadSweat, ColdMoon, WidowsBlush, Nightshade, Thistle, Knuckles, Tail,
    // What comes out of a task, see Chores.
    BombPart,
    // From the drug room, in the order of TripKind.
    GreenShroom, BlueShroom, RedShroom,
    // Of Gerald, one use each.
    Wedge, Mouse, Yarn, Tonic, Chalk, LonelyHeart,
    // Loot again, at the end for games that were kept: each belongs to a room, see LootSpawn.
    EyePen, EyeBook, Goblet, ServedHand, IronMask, RingFinger, Toad, Hourglass, HairySoap, Thumbscrew, HandMirror, RestlessBottle, Wine, Rat, GraveCrown, FingerInkpot, Razor, Axe, Urn, Sceptre, Cane, Portrait, Wig, Lantern, Spectacles, Paintbox, Gavel, Perfume, Cogwheel, Mortar, Signet, Medal, BabyShoe, GoldOrange, Collar, Violin,
    // Out of the man in the tree, once in a game: the dearest there is.
    WoodHeart,
    // What a task leaves behind, for the porter: see NightPorter.
    Proof,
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
    public static bool IsLoot(Good good) => good >= Good.Cutlery && good <= Good.Bust || good >= Good.Egg && good <= Good.Coffin || good >= Good.EyePen && good <= Good.WoodHeart;
    public static bool IsPart(Good good) => good >= Good.Brain && good <= Good.Behind;
    public static bool IsBody(Good good) => good >= Good.DriverBody && good <= Good.BroBody;
    public static Good BodyOf(int body) => Good.DriverBody + (byte)body;
    // What helps, and is not brought to anybody: it has slots of its own.
    public static bool IsTool(Good good) => !IsLoot(good) && !IsPart(good) && !IsBody(good) && !IsIngredient(good) && good != Good.BombPart && good != Good.Proof;
    public static bool IsIngredient(Good good) => good >= Good.Salt && good <= Good.Tail;
    // Where one of these lies, that room is in the castle again the next night, see Bags.HeldRooms.
    public static bool HoldsRoom(Good good) => IsPart(good) || IsBody(good);
    public static bool IsShroom(Good good) => good >= Good.GreenShroom && good <= Good.RedShroom;
    public static Good ShroomOf(TripKind kind) => Good.GreenShroom + (byte)kind;
    public static TripKind KindOf(Good shroom) => (TripKind)(shroom - Good.GreenShroom);
    // Whose body this is.
    public static int Whose(Good good) => good - Good.DriverBody;
    public static bool IsRare(Good good) => IsLoot(good) && Of(good).Coins >= 15;
    public static Goods Of(Good good) => all[(int)good];
    // What Gerald asks. Fewer hands bring home less: half the price alone, three quarters for two.
    public static int PriceFor(Good good, int players) => (Of(good).Coins * (players == 1 ? 2 : players == 2 ? 3 : 4) + 3) / 4;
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
        new Goods("Bell", Size.Small, 0.4f, 0),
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
        new Goods("Compass", Size.Small, 0.3f, 90),
        new Goods("Golden tooth", Size.Small, 0.9f, 90),
        new Goods("Grave salt", Size.Small, 0.4f, 0),
        new Goods("Toad sweat", Size.Small, 0.3f, 0),
        new Goods("Cold moon", Size.Small, 0.3f, 0),
        new Goods("Widow's blush", Size.Small, 0.3f, 0),
        new Goods("Nightshade", Size.Small, 0.1f, 0),
        new Goods("Dry thistle", Size.Small, 0.1f, 0),
        new Goods("Knuckle bones", Size.Small, 0.3f, 0),
        new Goods("Restless tail", Size.Small, 0.2f, 0),
        new Goods("Bomb part", Size.Large, 15f, 0),
        new Goods("Green shroom", Size.Small, 0.1f, 0),
        new Goods("Blue shroom", Size.Small, 0.1f, 0),
        new Goods("Red shroom", Size.Small, 0.1f, 0),
        new Goods("Door wedge", Size.Small, 0.3f, 20),
        new Goods("Wind-up mouse", Size.Small, 0.2f, 15),
        new Goods("Homesick yarn", Size.Small, 0.1f, 15),
        new Goods("Nosebleed tonic", Size.Small, 0.3f, 20),
        new Goods("Chalk", Size.Small, 0.05f, 5),
        new Goods("Lonely heart", Size.Small, 0.9f, 30),
        new Goods("Pen through an eye", Size.Small, 0.1f, 4),
        new Goods("Watching book", Size.Medium, 2.2f, 22),
        new Goods("Skull goblet", Size.Medium, 1.8f, 25),
        new Goods("Served hand", Size.Medium, 3f, 12),
        new Goods("Iron mask", Size.Medium, 6f, 15),
        new Goods("Ring finger", Size.Small, 0.1f, 10),
        new Goods("Stuffed toad", Size.Medium, 1.2f, 8),
        new Goods("Bone hourglass", Size.Medium, 2.5f, 20),
        new Goods("Soap with hair", Size.Small, 0.4f, 4),
        new Goods("Thumbscrew", Size.Small, 1.6f, 5),
        new Goods("Hand mirror", Size.Medium, 0.7f, 10),
        new Goods("Restless bottle", Size.Medium, 1.6f, 20),
        new Goods("Wine of 1666", Size.Medium, 1.4f, 15),
        new Goods("Two-headed rat", Size.Medium, 1f, 4),
        new Goods("Grave crown", Size.Medium, 1.5f, 30),
        new Goods("Finger inkpot", Size.Small, 0.5f, 8),
        new Goods("Pearl razor", Size.Small, 0.2f, 9),
        new Goods("Headsman's axe", Size.Medium, 5f, 12),
        new Goods("Burial urn", Size.Medium, 4f, 8),
        new Goods("Sceptre", Size.Medium, 2f, 30),
        new Goods("Raven cane", Size.Medium, 0.9f, 18),
        new Goods("Blinking portrait", Size.Medium, 1.2f, 25),
        new Goods("Judge's wig", Size.Medium, 1.6f, 18),
        new Goods("Grave lantern", Size.Medium, 2.2f, 8),
        new Goods("Gilded spectacles", Size.Small, 0.1f, 9),
        new Goods("Bloody paintbox", Size.Medium, 1.2f, 5),
        new Goods("Judge's gavel", Size.Medium, 1.1f, 8),
        new Goods("Perfume bottle", Size.Medium, 0.6f, 18),
        new Goods("Golden cogwheel", Size.Medium, 3f, 10),
        new Goods("Bone mortar", Size.Medium, 3.5f, 5),
        new Goods("Signet ring", Size.Small, 0.1f, 12),
        new Goods("Dusty medal", Size.Small, 0.2f, 4),
        new Goods("Silver baby shoe", Size.Medium, 0.9f, 18),
        new Goods("Golden orange", Size.Medium, 1.6f, 15),
        new Goods("Jester's collar", Size.Medium, 1.8f, 15),
        new Goods("Clutched violin", Size.Medium, 0.8f, 15),
        new Goods("Wood heart", Size.Medium, 2.4f, 200),
        new Goods("Lost luggage", Size.Large, 13f, 0),
    };
}
