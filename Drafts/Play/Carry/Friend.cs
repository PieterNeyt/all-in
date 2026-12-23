using UnityEngine;

// The friend can be touched as well: to give something, or to go up on the shoulders.
public class Friend : MonoBehaviour, IUsable
{
    public Player Player;
    public Carrying Carrying;

    public string Prompt => Carrying.PromptFor(Player);

    public void Use(Player player) => Carrying.Touch(Player);
}
