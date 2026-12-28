using System;
using UnityEngine;

// On what blocks the way through the mirror door: nobody reaches the real door behind it, so touching this one touches that.
public class MirrorHandle : MonoBehaviour, IUsable
{
    [NonSerialized] public Door Behind;
    [NonSerialized] public bool IsOpening;

    public string Prompt => IsOpening ? "" : Behind.Prompt;
    public string More => Behind.More;
    public void Use(Player player) => Behind.Use(player);
    public void UseMore(Player player) => Behind.UseMore(player);
}
