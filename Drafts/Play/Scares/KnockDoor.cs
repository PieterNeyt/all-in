using UnityEngine;

// The wardrobe can be knocked on. That is all it does, most of the time.
public class KnockDoor : MonoBehaviour, IUsable
{
    public Scares Scares;

    public string Prompt => "Knock";

    public void Use(Player player) => Scares.Knock();
}
