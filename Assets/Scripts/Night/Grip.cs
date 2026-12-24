using UnityEngine;

// On the part of a thing that is clicked: a lid or a leaf answers for the place it belongs to, and moves along with it.
public class Grip : MonoBehaviour, IUsable
{
    public MonoBehaviour Of;

    IUsable Place => (IUsable)Of;
    public string Prompt => Place.Prompt;
    public bool IsHeld => Place.IsHeld;
    public string More => Place.More;
    public void Use(Player player) => Place.Use(player);
    public void LetGo(Player player) => Place.LetGo(player);
    public void UseMore(Player player) => Place.UseMore(player);
}
