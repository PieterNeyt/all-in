using UnityEngine;

// A thing that can be picked up. It stands upright on its lowest point.
public class Loose : MonoBehaviour, IUsable
{
    public string Name;
    // Said to whoever takes it first. Empty for ordinary things.
    public string Words = "";
    public Collider Solid;
    // Seen from itself: its middle, how far it goes down from its origin, and from its middle to the side.
    public Vector3 Middle;
    public float Down, Size;

    [System.NonSerialized] public Carrying Carrying;

    public string Prompt => Carrying.PromptFor(this);

    public void Use(Player player) => Carrying.Take(this);
}
