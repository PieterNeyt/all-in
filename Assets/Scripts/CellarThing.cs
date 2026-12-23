using UnityEngine;

// One thing in the cellar that can be touched. What it does is decided in CellarRules.
public class CellarThing : MonoBehaviour, IUsable
{
    public CellarUse What;
    public CellarGame Game;

    public string Prompt => Game.Prompt(What);

    public void Use(Player player) => Game.Touch(What);
}
