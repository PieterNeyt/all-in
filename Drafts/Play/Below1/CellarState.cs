using System;

public enum CellarStep { Silence, Work, Loose, Book, First, Second, Third, Gone }

// What somebody can do. Left and Pull touch nothing: a computer tells them about its own body.
public enum CellarUse { Crate, Tongs, Squeeze, Case, Lever, Lamp, Book, Pen, Left, Pull }

public enum GeraldDoes { Away, Comes, Bars, Sighs, Listens, Leaves }

// Everything another computer has to know. Bodies are 0 for the big one and 1 for the nerd, -1 for nobody.
[Serializable]
public class CellarState
{
    public CellarStep Step;
    // From 0 to 1, where the tongs hang.
    public float Crate;
    // Off the hook, on the crate.
    public bool HasTongs;
    public int SqueezedBy = -1;
    public bool IsLockCut, IsCaseOpen, IsLeverPulled;
    public int LampBy = -1;
    public bool IsBookShut, IsRead;
    // Below the last name: nothing, a wrong name, the right one, and the one of the other as well.
    public int Written;
    // How often somebody walked up to the table and turned around.
    public int Lefts;
    public GeraldDoes Gerald;
    // Which junction, from 0.
    public int GeraldAt;
    // Whom something pulls at the wrist.
    public int Tugged = -1;
    // These only go up.
    public int Squeezes, Flights, Hints;
    public int[] Pulls = new int[2];
}
