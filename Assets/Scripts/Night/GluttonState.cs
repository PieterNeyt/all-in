using System;
using UnityEngine;

[Serializable]
public struct GluttonAsk
{
    // What he sees in his own hand.
    public int Thing;
}

// What the Glutton had in all nights together. No scene and no network.
[Serializable]
public class GluttonState
{
    const int Least = 20, ForEach = 15;

    // In coins. Need is 0 until the first bite.
    public int Eaten, Need;
    // Only goes up: how often something was thrown in, also what he does not eat.
    public int Meals;
    public Good Last;
    public int LastBy;
    public bool WasGood;
    // The number of what he spits back.
    public int Spat;

    // Whole seconds until his mouth shuts on whoever stands in it; 0 when nobody does.
    public int Shuts;

    // They have been inside, and he sleeps for the rest of the game.
    public bool IsOver;

    public bool IsFull => Need > 0 && Eaten >= Need;
    // His jaw goes down to the floor, for as long as it takes them.
    public bool IsOpen => IsFull && !IsOver;
    public float Share => Need == 0 ? 0f : Mathf.Clamp01(Eaten / (float)Need);

    public static int NeedOf(int players) => Least + ForEach * players;

    public void Eat(int worth, int players)
    {
        if (Need == 0) Need = NeedOf(players);
        Eaten += Mathf.Max(0, worth);
    }

    // Whoever leaves takes his part along; whoever comes later makes him no hungrier. True when that changed something.
    public bool Fits(int players)
    {
        if (Need <= NeedOf(players)) return false;
        Need = NeedOf(players);
        return true;
    }
}

[Serializable]
public class GluttonKept
{
    public int Eaten, Need;
    public bool IsOver;
}
