// What a piece of loot does when somebody has it in his hand.
public enum LifeKind : byte { None, Trembles, Whispers, Bites, Groans }

public readonly struct Living
{
    // By itself, every so many seconds. Heard is for the hunter, in metres.
    public readonly float Soonest, Latest, Heard, Lasts, Loud;
    public readonly string Sound;
    public Living(float soonest, float latest, float heard, string sound, float lasts, float loud) => (Soonest, Latest, Heard, Sound, Lasts, Loud) = (soonest, latest, heard, sound, lasts, loud);
}

// All loot is half alive, and nobody notices until it is picked up.
public static class LifeRules
{
    // From the hand to the bite: it shakes harder and harder first.
    public const float BitesAfter = 0.8f;

    static readonly Living[] kinds =
    {
        default,
        new Living(6f, 14f, 0f, "Loot trembles", 1.3f, 0.5f),
        new Living(9f, 18f, 0f, "Loot whispers", 2.4f, 0.55f),
        new Living(9f, 18f, 0f, "Loot gnashes", 1f, 0.45f),
        new Living(12f, 20f, 9f, "Loot groans", 2.4f, 0.8f),
    };

    public static Living Of(LifeKind kind) => kinds[(int)kind];

    // The heart out of the tree only beats: with a bite it would stay behind in the woods.
    public static LifeKind Of(Good what) =>
        !Goods.IsLoot(what) || what == Good.WoodHeart ? LifeKind.None :
        Goods.Of(what).Size == Size.Large ? LifeKind.Groans :
        Goods.IsRare(what) ? LifeKind.Bites :
        Goods.Of(what).Size == Size.Medium ? LifeKind.Whispers : LifeKind.Trembles;

    // Once in its life, and then it is tame.
    public static bool WillBite(BagThing thing) => !thing.HasBitten && Of(thing.What) == LifeKind.Bites;
}
