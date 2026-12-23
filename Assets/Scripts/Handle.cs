using UnityEngine;

// In a file of its own name: the built game crashes on a scene with a component that has none.
public class Handle : MonoBehaviour, IUsable
{
    public Component Owner;
    public int Number;

    public string Prompt => ((IHandled)Owner).PromptOf(Number);

    public bool IsHeld => ((IHandled)Owner).IsHeldAt(Number);

    public void Use(Player player) => ((IHandled)Owner).Use(Number);

    public void LetGo(Player player) => ((IHandled)Owner).LetGo(Number);
}
