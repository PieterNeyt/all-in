using System.Collections.Generic;
using System.Linq;

// What there is to say about the tasks of the night, once: the boards write it in ink and the list on the screen in light.
public static class ChoreWords
{
    public const string Goal = "Build the bomb. Blow the door. Get out.";

    static ChoresState Now => Chores.Now.State;

    public static string NameOf(int room) => House.Now.Rooms[room].Name switch { "BathHouse" => "Bath house", "Hall" => "Great hall", "TortureRoom" => "Torture room", var name => name };
    public static string What(ChoreDeal deal) => Chores.Now.ChoreOf(deal.Task).Words;

    public static bool IsBombReady => Now.Parts >= Chores.Needed;
    public static string Bomb => IsBombReady ? "The bomb is finished!" : $"Bomb: {Now.Parts} of {Chores.Needed} parts";

    // Where a part lies that somebody let fall; empty when there is none.
    public static string Lost
    {
        get
        {
            string[] parts = IsBombReady ? new string[0] : Chores.Now.PartRooms.Select(NameOf).ToArray(), proofs = Chores.Now.ProofRooms.Select(NameOf).ToArray();
            return string.Join(".  ", new[] { parts.Length == 0 ? "" : $"Bomb part: {string.Join(", ", parts)}", proofs.Length == 0 ? "" : $"Luggage for the porter: {string.Join(", ", proofs)}" }.Where(w => w != ""));
        }
    }

    // Before he has told what there is to do, and while somebody carries a proof.
    public static string Porter => !NightPorter.Now.State.HasTold ? "The porter has your tasks. He is at the desk, left of your door" : Bags.Now.State.Things.Exists(t => t.What == Good.Proof && t.IsCarried) ? "Bring the luggage to the porter" : "";

    public static string Got(ChoreGift gift, int with) => gift switch
    {
        ChoreGift.Part => "A part of the bomb. Carry it to your room",
        ChoreGift.Coins => $"{with} coins",
        ChoreGift.Thing => $"On the desk, for you: {Goods.Of((Good)with).Name.ToLowerInvariant()}",
        ChoreGift.Door => $"A lock falls open: {NameOf(with)}",
        _ => "The castle is calmer now. He is an hour behind tonight",
    };

    // What still has to be done first, and of that the bomb first.
    public static IEnumerable<ChoreDeal> InOrder => (NightPorter.Now.State.HasTold ? Now.Tonight : new List<ChoreDeal>()).OrderBy(d => d.IsDone).ThenBy(d => !d.IsBomb);
}
