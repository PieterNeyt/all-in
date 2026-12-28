using UnityEngine;

// On a cabinet with a rope: whoever pulls it lets it fall over the way.
public class PieceRope : MonoBehaviour, IUsable
{
    // From its middle to its front edge, in metres.
    public const float Deep = 0.24f;

    public BoxCollider Solid;
    [System.NonSerialized] public int Which;

    public string Prompt => LordHunt.IsOn ? "Pull the cabinet over" : "";
    public void Use(Player player) => LordPieces.Now.Pull(Which);
}
