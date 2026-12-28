using System;
using System.Collections.Generic;
using System.Linq;

// What a task gives: a part for the bomb, or something else.
public enum ChoreGift : byte { Part, Coins, Thing, Door, Calm }

[Serializable]
public class ChoreDeal
{
    // Of the Chore in that room.
    public int Task, Room;
    public bool IsTogether;
    public ChoreGift Gift;
    // How many coins, which Good or which room; nothing for the others.
    public int With;
    // From 0 to 1.
    public float Done;
    public bool IsDone => Done >= 1f;
    public bool IsBomb => Gift == ChoreGift.Part;
    // In a room that came into the castle tonight.
    [NonSerialized] public bool IsNew;
    public int People => IsTogether ? 2 : 1;
}

// Which tasks there are tonight and what they give, apart from the scene. They belong to everybody: together they ask as many people as there are players.
public static class ChoreRules
{
    public const int Coins = 20;
    // Nights that a part stays where it was left: that of its task and two more.
    const int Lies = 3;
    static readonly ChoreGift[] others = { ChoreGift.Coins, ChoreGift.Coins, ChoreGift.Thing, ChoreGift.Thing, ChoreGift.Calm, ChoreGift.Door };

    // Cases until all guests of the porter are packed: most of what a game has when nearly every task is done.
    public static int LuggageFor(int players) => players switch { 1 => 4, 2 => 6, 3 => 9, _ => 10 };
    // For about six nights, see tasks-sim.sh.
    public static int PartsFor(int players) => players switch { 1 => 5, 2 => 6, _ => 7 };
    public static bool IsCleared(int from, int night) => night - from >= Lies;
    public static int People(IEnumerable<ChoreDeal> tonight) => tonight.Sum(d => d.People);

    // Open: every task in a room that can be reached. Before: what has been, the oldest first.
    public static List<ChoreDeal> Deal(ChoreDeal[] open, List<int> before, int players, int living, Random chance)
    {
        var tonight = new List<ChoreDeal>();
        int New(bool isTogether) => open.Count(d => d.IsTogether == isTogether && !before.Contains(d.Task));
        int[] pairs = Enumerable.Range(0, living / 2 + 1).ToArray(), fresh = Array.FindAll(pairs, p => p <= New(true) && players - 2 * p <= New(false));
        if (fresh.Length > 0) pairs = fresh;
        for (int left = pairs[chance.Next(pairs.Length)]; left > 0; left--) Add(open, before, tonight, true, chance);
        while (People(tonight) < players && Add(open, before, tonight, false, chance) != null) { }
        return tonight;
    }

    // Every task in a room of its own, and one that was there before only when all others of its kind have been.
    static ChoreDeal Add(ChoreDeal[] open, List<int> before, List<ChoreDeal> tonight, bool isTogether, Random chance)
    {
        ChoreDeal[] fits = Array.FindAll(open, d => d.IsTogether == isTogether && !tonight.Exists(t => t.Room == d.Room));
        if (fits.Length == 0) return null;
        ChoreDeal[] unseen = Array.FindAll(fits, d => !before.Contains(d.Task)), fresh = Array.FindAll(unseen, d => d.IsNew);
        if (fresh.Length > 0) unseen = fresh;
        ChoreDeal one = unseen.Length > 0 ? unseen[chance.Next(unseen.Length)] : fits.OrderBy(d => before.LastIndexOf(d.Task)).First();
        tonight.Add(one);
        return one;
    }

    // One or two of them give a part as long as the bomb misses any. What lies somewhere counts as missing, so there always is a new one.
    public static void Promise(List<ChoreDeal> tonight, int missing, int loose, Good[] things, int[] locked, Random chance)
    {
        int bombs = missing <= 0 ? 0 : missing - loose >= 2 && chance.Next(2) == 0 ? 2 : 1;
        List<ChoreGift> left = others.Where(g => g != ChoreGift.Door || locked.Length > 0).ToList();
        foreach (ChoreDeal deal in tonight.OrderBy(_ => chance.Next()).ToArray())
        {
            deal.Gift = bombs-- > 0 ? ChoreGift.Part : left[chance.Next(left.Count)];
            if (deal.Gift is not (ChoreGift.Part or ChoreGift.Coins)) left.RemoveAll(g => g == deal.Gift);
            deal.With = deal.Gift switch { ChoreGift.Coins => Coins, ChoreGift.Thing => (int)things[chance.Next(things.Length)], ChoreGift.Door => locked[chance.Next(locked.Length)], _ => 0 };
        }
    }

    // Somebody left during the night: what is done stays, and of the rest goes what was begun least. Half of a pair gets a task for one instead.
    public static void Fit(List<ChoreDeal> tonight, ChoreDeal[] open, List<int> before, int players, Random chance)
    {
        while (People(tonight) > players)
        {
            ChoreDeal gone = tonight.Where(d => !d.IsDone).OrderBy(d => d.People).ThenBy(d => d.IsBomb).ThenBy(d => d.Done).FirstOrDefault();
            if (gone == null) return;
            tonight.Remove(gone);
            ChoreDeal heir = People(tonight) < players ? Add(open, before.Append(gone.Task).ToList(), tonight, false, chance) : gone.IsBomb ? tonight.Find(d => !d.IsDone && !d.IsBomb) : null;
            if (heir != null) (heir.Gift, heir.With) = (gone.Gift, gone.With);
        }
    }
}
