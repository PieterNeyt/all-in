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
    };

    // The egg: a coin for so many seconds in a warm hand, outside the bedroom.
    public const float CoinEvery = 5f;
    public const int MostGrown = 25, Broken = -9;
    // How near he has to come to his heart, and how long he runs with it.
    public const float HeartReach = 1.6f, HeartFlees = 12f;
    // The coffin: how far the first one may go while he waits, and how far the two may be apart.
    public const float Waits = 2.2f, Apart = 2.1f;

    // Instead of the name alone. Empty: nothing special about it.
    public static string TakeWords(BagThing thing) => thing.What switch
    {
        Good.Egg => thing.Extra == Broken ? "Take what is left of the egg" : $"Take the egg, worth {BagRules.WorthOf(thing)}. It grows in your hand",
        Good.Mask => "Take the mask. It looks at him",
        Good.Heart => "Take his heart. He wants it back",
        Good.Coffin => thing.Other < 0 ? "Take one end. It needs two" : "Take the other end",
        _ => "",
    };
}
