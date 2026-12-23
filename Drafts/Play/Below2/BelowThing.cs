using UnityEngine;

// One thing in the kitchen or the comfort room that can be touched. What it does is decided in BelowRules.
public class BelowThing : MonoBehaviour, IUsable
{
    public BelowUse What;
    public BelowGame Game;

    public string Prompt => Game.Prompt(What);

    public void Use(Player player) => Game.Touch(What);
}
