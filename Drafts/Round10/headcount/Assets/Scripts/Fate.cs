using System;
using System.Collections.Generic;

// Something a friend really went through together with the players tonight. The real one can tell about it at the table, the Copy cannot.
public enum Lived { WalkedAlong, HidBehindYou, FoundInRoom, SawHost, SawOther, HeardStep, WentMissing, HeldLight }

// What happened tonight and stays so until the morning, whatever scene it is. Read Fate.Tonight anywhere; only whoever decides changes it, with Fate.Change.
// Plain data: goes over the line and to the disk as it is (FateLine, Chapters).
[Serializable]
public class Fate
{
    public const int Nobody = -1, Barnaby = 0, Pip = 1;

    // Which friend the Copy looks like tonight. Known from the first scene on, told to nobody.
    public int Copied = Barnaby;
    // The knock: whether it came, who it really was, and what the two did.
    public bool KnockHeard, KnockWasReal, KnockOpened;
    // Barnaby, Pip: does not come back tonight.
    public bool[] Lost = { false, false };
    // How often each body was caught and sat down. In the order of NetStage.Bodies.
    public int[] SatDown = { 0, 0 };
    // Bodies that were late: somebody else sat in their chair. -1: nobody was late.
    public int LateChair = Nobody;
    // Dinners that ended with both sitting still, and what that took from the candles.
    public int Tries, CandlesLess;
    // See Live.
    public List<int> Shared = new List<int>();

    public static Fate Tonight => FateLine.Now.State;

    public static void Change(Action<Fate> how) => FateLine.Now.Change(how);

    // For the castle: this friend was there, and so were they.
    public static void Live(int friend, Lived what)
    {
        int id = (int)what * 2 + friend;
        if (!Tonight.Shared.Contains(id)) Change(f => f.Shared.Add(id));
    }

    public bool HasLived(int friend, Lived what) => Shared.Contains((int)what * 2 + friend);

    // It was let in, so it heard more and is better at being somebody.
    public bool CopyWasAmongYou => KnockHeard && KnockOpened && !KnockWasReal;
    // The real one was left outside. It sits at the table, but does not help.
    public bool TrustsLess => KnockHeard && !KnockOpened && KnockWasReal;

    public static Speaker SpeakerOf(int friend) => friend == Barnaby ? Speaker.Bro : Speaker.Tourist;
}
