using UnityEngine;

public enum DinnerUse { Chair, HostChair, Plate, Lid, Snorer, Guest, Cap, Sideboard, Cord, Key, BedLeft, BedRight, Crack }

// Anything of the dinner that can be touched. What it says and does is up to the table.
public class DinnerThing : MonoBehaviour, IUsable
{
    public DinnerTable Table;
    public DinnerUse Kind;
    public int Which;

    public string Prompt => Table.Prompt(this);

    public bool IsHeld => Table.IsPush(this);
    public string More => Table.More(this);

    public void Use(Player player) => Table.Touch(this);

    public void LetGo(Player player) => Table.LetGo();

    public void UseMore(Player player) => Table.TouchMore(this);
}
