using UnityEngine;

// Where the bomb grows in the bedroom, and where the parts are put on it.
public class BombPlace : MonoBehaviour, IUsable
{
    public BombLook Look;

    static int Left => Chores.Needed - Chores.Now.State.Parts;

    public string Prompt => Left <= 0 ? "" : Bags.Now.Held(Crew.Now.Me) == Good.BombPart ? "Put it on the bomb" : Prompts.No($"It still needs {Left} {(Left == 1 ? "part" : "parts")}. See the board");
    public void Use(Player player) => Chores.Now.Bring();

    void Update() => Look.Show(Chores.Now.State.Parts, Chores.Needed);
}
