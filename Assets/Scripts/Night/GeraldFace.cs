using UnityEngine;

// His face between the bars. Everybody clicks on it some day.
public class GeraldFace : MonoBehaviour, IUsable
{
    // Without a key, so that whatever he sells goes before it.
    public string Prompt => Prompts.No(!HasLoot ? "Gerald" : Shop.Now.IsTrading ? "Gerald. Lay it in the basket" : "Gerald. Shut the door first");
    static bool HasLoot => Goods.IsLoot(Bags.Now.Held(Crew.Now.Me));

    public void Use(Player player)
    {
        if (HasLoot) Shop.Now.Sell();
        else Shop.Now.Poke();
    }
}
