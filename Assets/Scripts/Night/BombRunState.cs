using System;
using System.Collections.Generic;

public enum BombWhere { None, Lies, Carried, Stolen, Door, Gone }
public enum BombWish { Hold, LetGo, Pull, Place }

[Serializable]
public class BombRunState
{
    public BombWhere Where;
    // On the floor in the middle below it. Only of a bomb that nobody has.
    public RoomSpot At;
    // Whoever has his hands on it. The first one leads: it goes where he goes. While it is stolen they pull.
    public List<int> Holders = new List<int>();
    // From 0 to 1: how far it is pulled out of his arms.
    public float Loose;
    // From 0 to 1: how far it hangs on the front door.
    public float Hung;
    // Only go up: how often a wheel caught, and how often it fell out of everybody's hands.
    public int Lurches, Falls;
}

[Serializable]
public struct BombAsk
{
    public int What;
}
