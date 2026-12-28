using UnityEngine;

// The front of the cage: whoever holds the key pulls, and all of them have to pull at once.
public class SoulGrip : MonoBehaviour, IUsable
{
    public SoulCage Cage;

    public string Prompt => Cage.Prompt;
    public bool IsHeld => true;
    public void Use(Player player) => Cage.Hold(!Cage.IsFree);
    public void LetGo(Player player) => Cage.Hold(false);
}
