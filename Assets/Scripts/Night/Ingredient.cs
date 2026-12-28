using UnityEngine;

// One of the things on the shelves of the witch room that can go in the kettle. There is always more of it.
public class Ingredient : MonoBehaviour, IUsable
{
    public Good What;

    public string Prompt => Bags.Now.HasRoom(Crew.Now.Me, What) ? "Take the " + Goods.Of(What).Name.ToLowerInvariant() : Prompts.No(Bags.Now.WhyFull(What));
    public void Use(Player player) => Ritual.Now.Fetch(What);
}
