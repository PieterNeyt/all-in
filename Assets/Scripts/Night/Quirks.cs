using System.Collections.Generic;
using UnityEngine;

// What the things do that are more than loot: how often, how far it is heard, and the one line that explains it.
public static class Quirks
{
    // By itself, every so many seconds. Heard is for the hunter, in metres.
    public readonly struct Call
    {
        public readonly float Soonest, Latest, Heard, Lasts, Loud;
        public readonly string Sound;
        public Call(float soonest, float latest, float heard, string sound, float lasts, float loud) => (Soonest, Latest, Heard, Sound, Lasts, Loud) = (soonest, latest, heard, sound, lasts, loud);
    }

    public static readonly Dictionary<Good, Call> Calls = new Dictionary<Good, Call>
    {
        [Good.MusicBox] = new Call(40f, 110f, 5f, "Music box plays", 7f, 0.35f),
        [Good.Coffin] = new Call(35f, 90f, 8f, "Coffin knocks", 2.4f, 0.8f),
        // He hears his own heart through every wall.
        [Good.Heart] = new Call(9f, 9f, 60f, "Heart beats", 8f, 0.5f),
        // Without a pause, all night long, also in a pocket.
        [Good.WoodHeart] = new Call(8f, 8f, 60f, "Woods heart beats", 8f, 0.4f),
        [Good.Brain] = new Call(7f, 13f, 6f, "Whisper beside", 3f, 0.6f),
        [Good.Leg] = new Call(6f, 14f, 7f, "Coffin knocks", 2.2f, 0.45f),
        [Good.GeraldHeart] = new Call(8f, 12f, 6f, "Heart beats", 7f, 0.4f),
        [Good.Behind] = new Call(8f, 17f, 7f, "Cage rattles", 1.4f, 0.5f),
    };

    // Luggage is only restless when somebody carries it; when it lies somewhere see PartTicks.
    public static bool CallsNow(BagThing thing, out Call call)
    {
        bool isLuggage = thing.What == Good.Proof;
        call = isLuggage || Calls.ContainsKey(thing.What) ? CallOf(thing) : default;
        return isLuggage ? thing.IsCarried : Calls.ContainsKey(thing.What);
    }

    public static Call CallOf(BagThing thing)
    {
        if (thing.What != Good.Proof) return Calls[thing.What];
        LuggageKind kind = LuggageKinds.All[thing.Extra];
        return new Call(8f, 20f, 5f, kind.Sound, kind.Lasts, kind.Loud);
    }

    // The egg: a coin for so many seconds in a warm hand, outside the bedroom.
    public const float CoinEvery = 5f;
    public const int MostGrown = 25, Broken = -9;
    // How near he has to come to his heart, and how long he runs with it.
    public const float HeartReach = 1.6f, HeartFlees = 12f;
    // The coffin: how far the first one may go while he waits, and how far the two may be apart.
    public const float Waits = 2.2f, Apart = 2.1f;

    // The brain says after what it has read.
    static readonly string[] Mutters = { "chapter two, chapter two", "the butler did it", "see page nine", "to be returned before midnight", "the end. The end. No. Go on" };

    // As it is said: his ...
    public static string PartName(Good part) => part switch { Good.Brain => "brain", Good.Leg => "leg", Good.GeraldHeart => "heart", _ => "behind" };

    // Instead of the name alone. Empty: nothing special about it.
    public static string TakeWords(BagThing thing) => thing.What switch
    {
        Good.Egg => thing.Extra == Broken ? "Take what is left of the egg" : $"Take the egg, {BagRules.WorthOf(thing)} life force in it. It grows in your hand",
        Good.Mask => "Take the mask. It looks at him",
        Good.Heart => "Take his heart. He wants it back",
        Good.WoodHeart => "Take the heart out of the tree. He hears it too",
        Good.Brain => $"Take the brain in both arms. It mutters: {Mutters[thing.Plays % Mutters.Length]}",
        Good.Leg => "Take the leg in both arms. It kicks",
        Good.GeraldHeart => "Take the heart on the dish in both arms",
        Good.Behind => BehindRun.Now.Words(thing),
        Good.Proof => $"Take the {LuggageKinds.All[thing.Extra].Name} in both arms",
        Good.GreenShroom or Good.BlueShroom or Good.RedShroom => $"Take the {Goods.Of(thing.What).Name.ToLowerInvariant()}. You can eat it",
        Good.Coffin => thing.Other < 0 ? "Take one end. It needs two" : "Take the other end",
        _ => "",
    };
}
