using UnityEngine;

// A thing on the plank of Gerald. Look and click to buy it.
public class Ware : MonoBehaviour, IUsable
{
    public Good Good;
    public GameObject Tag;

    public string Prompt => Shop.Now.PromptFor(Good) + (Shop.Now.IsTrading ? Use(Good) : "");

    static string Use(Good good) => good switch
    {
        Good.Torch => ". Light. He sees it too.",
        Good.Goggles => ". For the dark. They do not last the night.",
        Good.Horn => ". He lets go of anything and runs. Good for two blows.",
        Good.Broom => ". It knocks him down once, and breaks.",
        Good.Spell => ". To read aloud at the sealed door.",
        Good.Welder => ". For the door that is welded shut.",
        Good.Crowbar => ". For the door with the planks.",
        Good.Rope => ". Two ends. Each hold one, and he falls over it.",
        Good.Bell => ". Two of them. Shake one, and the other one rings.",
        _ => "",
    };
    public void Use(Player player) => Shop.Now.Buy(Good);

    public void Show(bool isThere)
    {
        if (gameObject.activeSelf == isThere) return;
        gameObject.SetActive(isThere);
        Tag.SetActive(isThere);
    }
}
