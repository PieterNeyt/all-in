using UnityEngine;

// The window of Gerald, above his goods. A click opens the shop; whoever keeps the key down pokes him.
public class GeraldFace : MonoBehaviour, IUsable
{
    static BagThing Part => Bags.Now.Holds(Crew.Now.Me) is BagThing held && Goods.IsPart(held.What) ? held : null;

    public string Prompt => Shop.Now.IsGiving ? "" : Part == null ? "Trade with Gerald. Keep it down to poke him" : Shop.Now.IsTrading ? $"Give Gerald his {Quirks.PartName(Part.What)}" : Prompts.No("Shut the door first");
    public string More => "Poke him";

    public void Use(Player player)
    {
        if (Shop.Now.IsGiving) return;
        if (Part == null) ShopPage.Open();
        else Shop.Now.GivePart(Part.Id);
    }
    public void UseMore(Player player) => Shop.Now.Poke();
}
