using System;
using System.Collections.Generic;

public enum NoteEnd : byte { Open, Done, Refused, Shown }

// The paper of one of the two.
[Serializable]
public class NoteSlip
{
    // The place in NotePair.All. Below 0: the other computer may not know.
    public int Pair = -1, Side;
    public NoteEnd End;
    public float Age, Far;

    public NotePair Of => NotePair.All[Pair];
    public Note Note => Of.Notes[Side];
}

[Serializable]
public class NotePile
{
    public List<NoteSlip> Slips = new List<NoteSlip>();

    public NoteSlip Last => Slips.Count == 0 ? null : Slips[Slips.Count - 1];
    // The one that still has to be done.
    public NoteSlip Open => Last != null && Last.End == NoteEnd.Open ? Last : null;
}

// Everything of one night. The papers of a pair have the same place in both piles.
[Serializable]
public class NoteState
{
    public NotePile[] Piles = { new NotePile(), new NotePile() };
    // One bit for every pair that was used, also on other evenings.
    public ulong Met;
    // The end: nobody has a secret any more.
    public bool IsTold;

    // What the computer of this body may know: its own, and what the friend showed.
    public NoteState For(int body)
    {
        if (IsTold) return this;
        var known = new NoteState();
        known.Piles[body] = Piles[body];
        foreach (NoteSlip slip in Piles[1 - body].Slips) known.Piles[1 - body].Slips.Add(slip.End == NoteEnd.Shown ? slip : new NoteSlip());
        return known;
    }

    public int Count(NotePlace place)
    {
        int count = 0;
        foreach (NoteSlip slip in Piles[0].Slips) if (slip.Of.Place == place) count++;
        return count;
    }
}

// Who gets which paper, and whether it was done. No scene and no network, so it can be tried without Unity.
public class NoteRules
{
    // What happens while somebody still reads is not held against them.
    public const float Reading = 6f;
    const double Special = 0.6;

    public readonly NoteState State;
    readonly Random chance;
    readonly List<int> fresh = new List<int>(), special = new List<int>();

    public NoteRules(NoteState state, int seed) => (State, chance) = (state, new Random(seed));

    public bool IsAnyOpen => State.Piles[0].Open != null || State.Piles[1].Open != null;

    // Both get one at the same moment. Computer: the body that nobody plays, or -1.
    public bool Give(NotePlace place, NoteMoment first, NoteMoment second, int computer)
    {
        CloseAll();
        Find(place, first, second, computer);
        if (fresh.Count == 0)
        {
            // Everything was used on other evenings.
            for (int i = 0; i < NotePair.All.Length; i++) if (NotePair.All[i].Place == place) State.Met &= ~(1UL << i);
            Find(place, first, second, computer);
        }
        if (fresh.Count == 0) return false;
        List<int> from = special.Count > 0 && chance.NextDouble() < Special ? special : fresh;
        int which = from[chance.Next(from.Count)], side = chance.Next(2);
        Note[] notes = NotePair.All[which].Notes;
        // Side is the paper of the first body.
        if (computer >= 0 && notes[computer == 0 ? side : 1 - side].Does == NoteDeed.None) side = 1 - side;
        State.Met |= 1UL << which;
        State.Piles[0].Slips.Add(new NoteSlip { Pair = which, Side = side });
        State.Piles[1].Slips.Add(new NoteSlip { Pair = which, Side = 1 - side });
        return true;
    }

    void Find(NotePlace place, NoteMoment first, NoteMoment second, int computer)
    {
        fresh.Clear();
        special.Clear();
        for (int i = 0; i < NotePair.All.Length; i++)
        {
            NotePair pair = NotePair.All[i];
            if (pair.Place != place || (State.Met >> i & 1) != 0 || computer >= 0 && !pair.IsForComputer || IsOfTonight(i)) continue;
            if (pair.Fits != null && !(pair.Fits(first) && pair.Fits(second))) continue;
            fresh.Add(i);
            if (pair.Fits != null) special.Add(i);
        }
    }

    bool IsOfTonight(int pair) => State.Piles[0].Slips.Exists(s => s.Pair == pair);

    // True when a paper is over.
    public bool Step(NoteMoment first, NoteMoment second, float delta)
    {
        bool isFirst = Judge(State.Piles[0].Open, first, delta), isSecond = Judge(State.Piles[1].Open, second, delta);
        return isFirst || isSecond;
    }

    static bool Judge(NoteSlip slip, NoteMoment now, float delta)
    {
        if (slip == null) return false;
        Note note = slip.Note;
        slip.Age += delta;
        if (!note.IsNever || slip.Age > Reading)
        {
            float adds = note.While == null ? note.Times(now) : note.While(now) ? delta : 0f;
            slip.Far = note.InOneGo && adds == 0f ? 0f : slip.Far + adds;
        }
        if (Math.Abs(slip.Far) >= note.Enough) slip.End = note.IsNever ? NoteEnd.Refused : NoteEnd.Done;
        else if (slip.Age >= note.Seconds) slip.End = note.IsNever ? NoteEnd.Done : NoteEnd.Refused;
        return slip.End != NoteEnd.Open;
    }

    // The friend may read it. After that it does not matter any more what happens.
    public bool Show(int body)
    {
        NoteSlip open = State.Piles[body].Open;
        if (open == null) return false;
        open.End = NoteEnd.Shown;
        return true;
    }

    // The time for it is over.
    public bool CloseAll()
    {
        bool isAny = IsAnyOpen;
        foreach (NotePile pile in State.Piles) if (pile.Open is NoteSlip open) open.End = open.Note.IsNever ? NoteEnd.Done : NoteEnd.Refused;
        return isAny;
    }

    // What the host lets slip at the table, the first and the second time: about the castle, and the second time rather about a paper that was shown. "": nothing.
    public string Slip(int which)
    {
        if (which == 1 && (State.Piles[0].Slips.Exists(IsShown) || State.Piles[1].Slips.Exists(IsShown))) return "notes.shown";
        foreach (NoteSlip slip in State.Piles[0].Slips) if (slip.Of.Place == NotePlace.Castle && which-- == 0) return slip.Of.Slip;
        return "";
    }

    static bool IsShown(NoteSlip slip) => slip.End == NoteEnd.Shown;

    // Below the last page.
    public static string Verdict(NoteState state)
    {
        int done = 0, refused = 0, shown = 0;
        foreach (NotePile pile in state.Piles)
            foreach (NoteSlip slip in pile.Slips)
            {
                if (slip.End == NoteEnd.Done) done++;
                else if (slip.End == NoteEnd.Shown) shown++;
                else refused++;
            }
        return shown > 1 ? "You tell each other everything. It must be exhausting."
            : shown == 1 ? "One of you cannot keep a secret. I can."
            : refused == 0 ? "You did all of it. Nobody has ever done all of it."
            : done == 0 ? "You did none of it. I felt quite alone."
            : done > refused ? "Thank you both. You are easier than the last ones."
            : "I will ask again tomorrow. More slowly.";
    }
}
