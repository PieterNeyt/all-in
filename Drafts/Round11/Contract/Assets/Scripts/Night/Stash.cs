using System;
using UnityEngine;

public enum StashKind : byte { Open, Inside, Below, Behind }

// Owner of the type: loot. The rooms put 30 of these in every room prefab, as children of Spots, with the loot point as their own transform.
// Inside and most of Below and Behind have a Lid that turns or slides away with one click.
public class Stash : MonoBehaviour, IUsable
{
    public int Number;
    public StashKind Kind;
    public Size Most;
    // The part that moves; none for a place without one.
    public Transform Lid;
    // How the Lid stands when it is open, in its own rest.
    public Vector3 OpenTurn, OpenShift;
    // How far it can be heard when it opens, in metres; 0 for silent.
    public float Heard;

    [NonSerialized] public bool IsOpen;
    public string Prompt => IsOpen ? "Close" : "Open";
    public void Use(Player player) => throw new NotImplementedException();
}
