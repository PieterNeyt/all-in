using UnityEngine;

// On the body of a player, above Hurt: whoever hangs or lies there is helped first.
public class BelowFriend : MonoBehaviour, IUsable
{
    public BelowGame Game;
    public Hurt Hurt;
    // As in BelowState: 0 or 1.
    public int Body;

    bool IsBound => Game.State.Bound[Body].By != BelowHold.None;

    public string Prompt => IsBound ? Game.Prompt(BelowUse.Free) : Hurt.Prompt;

    public void Use(Player player)
    {
        if (IsBound) Game.Touch(BelowUse.Free);
        else Hurt.Use(player);
    }
}
