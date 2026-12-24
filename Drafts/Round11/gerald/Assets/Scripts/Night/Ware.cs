using UnityEngine;

// A thing on the plank of Gerald. Look and click to buy it.
public class Ware : MonoBehaviour, IUsable
{
    public Good Good;
    public GameObject Tag;

    public string Prompt => Shop.Now.PromptFor(Good);
    public void Use(Player player) => Shop.Now.Buy(Good);

    public void Show(bool isThere)
    {
        if (gameObject.activeSelf == isThere) return;
        gameObject.SetActive(isThere);
        Tag.SetActive(isThere);
    }
}
