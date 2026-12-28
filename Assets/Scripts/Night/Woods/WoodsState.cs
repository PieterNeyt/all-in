using System;

[Serializable]
public class WoodsState
{
    // From the mouth that shuts behind them until a moment after he spat them out.
    public bool IsOn;
    public WoodsStage Stage = WoodsStage.Over;
    // Seconds in this stage, and since everybody pulled at the man in the tree.
    public float Since, Idle;
    // How far the roots are out of him, 0 to 1.
    public float Pulled;
    // A bit for every body that is inside and lives, and for every one that was too late: those stay until the next game.
    public int In, Lost;
    // Among In: who reached the mouth in the chase. For good, wherever his body is after that.
    public int Safe;
    // Among In: whom he caught in the chase. They are gone for the others, and among Lost when it is over.
    public int Caught;
    // Midnight came while they were inside: whoever comes out of it is at home at once.
    public bool IsHome;
    // By number of the root: who pulls at it, or -1. And who took the heart, or -1.
    public int[] Hands = { -1, -1, -1, -1 };
    public int Heart = -1;
}

public enum WoodsWhat { Pull, LetGo, TakeHeart }

[Serializable]
public struct WoodsAsk
{
    public int What, Root;
}
