using UnityEngine;

// One thing on the way out that can be touched. What it means is up to EscapeGame.
public class EscapeSpot : MonoBehaviour, IUsable
{
    public EscapeGame Game;
    public EscapeWish What;
    public int Which;

    public string Prompt => Game.PromptFor(this);

    public void Use(Player player) => Game.Touch(this);
}
