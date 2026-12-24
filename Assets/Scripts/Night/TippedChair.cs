using UnityEngine;

// On what is solid of a chair in the dining hall.
public class TippedChair : MonoBehaviour, IUsable
{
    public int Which;

    public string Prompt => DiningNight.Now.IsDown(Which) ? "" : "Tip over";
    public void Use(Player player) => DiningNight.Now.Tip(Which);
}
