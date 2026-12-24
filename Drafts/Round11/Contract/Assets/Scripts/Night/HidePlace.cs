using UnityEngine;

public enum HideKind : byte { Cupboard, Low, Gap }

// Owner of the type: hunter. The rooms put these in the room prefabs, as children of Spots. Behind and under big things needs nothing: that is only sight.
// The transform is where the feet stand inside, z looks out. Low is only for the Driver, Gap only for the Nerd.
public class HidePlace : MonoBehaviour, IUsable
{
    public HideKind Kind;
    // The way he looks out, and the leaf that opens; none for Low and Gap.
    public Transform Eye, Leaf;
    // One in how many times he opens it when he stands before it.
    public int OneIn = 5;

    public string Prompt => "Hide";
    public void Use(Player player) => throw new System.NotImplementedException();
}
