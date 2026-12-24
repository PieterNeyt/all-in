using UnityEngine;

public enum DinnerUse { Chair, HostChair, Plate, Lid, Snorer, Guest, Sideboard, Cord, Key, BedLeft, BedRight, Crack }

// Anything of the dinner that can be touched. What it says and does is up to the table.
public class DinnerThing : MonoBehaviour, IUsable
{
    public DinnerTable Table;
    public DinnerUse Kind;
    public int Which;

    public string Prompt => Table.Prompt(this);

    public bool IsHeld => Table.IsEffort(this);

    public void Use(Player player) => Table.Touch(this);

    public void LetGo(Player player) => Table.LetGo();

}
