using UnityEngine;

// On the solid of a chair that can be tipped.
public class LooseChair : MonoBehaviour, IUsable
{
    public LooseChairs All;
    public int Which;

    public string Prompt => All.IsTipped(Which) ? "" : "Tip over";
    public void Use(Player player) => All.Tip(Which);
}
