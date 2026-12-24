using UnityEngine;

// Whoever has something old in his hands lays it in here.
public class ShopBasket : MonoBehaviour, IUsable
{
    public string Prompt => Shop.Now.BasketPrompt;
    public void Use(Player player) => Shop.Now.Sell();
}
