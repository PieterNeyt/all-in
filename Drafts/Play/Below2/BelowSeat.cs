using UnityEngine;

// The foot care chair is solid around whoever is strapped in it, so the straps are reached through the chair.
public class BelowSeat : MonoBehaviour, IUsable
{
    public Hurt[] Hurts;

    Hurt InIt => System.Array.Find(Hurts, h => h.State.Now == HurtState.Phase.Strapped);

    public string Prompt => InIt == null ? "" : InIt.Prompt;

    public void Use(Player player)
    {
        if (InIt != null) InIt.Use(player);
    }
}
