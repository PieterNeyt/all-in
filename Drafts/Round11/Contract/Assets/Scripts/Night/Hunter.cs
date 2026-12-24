using System;
using UnityEngine;

public enum HunterMood : byte { Away, Stares, Wanders, Listens, Hunts, Searches, Waits, Drags }

[Serializable]
public class HunterState
{
    public HunterMood Mood;
    public RoomSpot At;
    // Whom he hunts or drags; -1 for nobody.
    public int Prey = -1;
    // Seconds left that he runs from a horn or lies from a broom.
    public float Scared, Dazed;
}

[Serializable]
public struct HunterAsk
{
    public int What;
    public RoomSpot At;
    public float Reach;
}

// Owner: hunter. He himself: where he goes, what he hears and whom he takes.
public class Hunter : Post<HunterState, HunterAsk>
{
    public static Hunter Now { get; private set; }

    protected override string Line => "hunter";
    protected override void Judge(HunterAsk ask, int body) => throw new NotImplementedException();

    // Something made a noise that carries this many metres. Call it once, on the computer of whoever made it.
    public void Noise(RoomSpot at, float reach) => throw new NotImplementedException();
    // Only where it is decided. He lets go and flees, or lies down for a while.
    public void Scare(float seconds) => throw new NotImplementedException();
    public void Daze(float seconds) => throw new NotImplementedException();
    public bool IsHidden(int body) => throw new NotImplementedException();
}
