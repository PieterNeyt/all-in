using UnityEngine;

// His face between the bars. Everybody clicks on it some day.
public class GeraldFace : MonoBehaviour, IUsable
{
    // Without a key, so that whatever he sells goes before it.
    public string Prompt => Prompts.No("Gerald");
    public void Use(Player player) => Shop.Now.Poke();
}
