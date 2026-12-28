using UnityEngine;

// A friend on the floor, to take by the hand. Follows him, and stands in nobody's way.
public class LordHelp : MonoBehaviour, IUsable
{
    int body;
    BoxCollider solid;

    public string Prompt => LordHunt.Now.IsDown(Crew.Now.Me) ? "" : BombRun.Now.Holds(Crew.Now.Me) ? Prompts.No("Your arms are full") : $"Pull {NetPlayer.NameOf(body)} up";
    public bool IsHeld => true;

    public void Use(Player player)
    {
        if (!BombRun.Now.Holds(Crew.Now.Me)) LordHunt.Now.PullUp(body);
    }

    public void Begin(int body, Vector3 size)
    {
        this.body = body;
        solid = gameObject.AddComponent<BoxCollider>();
        (solid.size, solid.center) = (size, Vector3.up * size.y / 2f);
        gameObject.SetActive(false);
    }

    public void Show(bool isThere, Vector3 at)
    {
        if (gameObject.activeSelf != isThere) gameObject.SetActive(isThere);
        if (!isThere) return;
        transform.position = at;
        var mine = Crew.Now.Mine.GetComponent<CharacterController>();
        // Again every time: Unity forgets it when one of the two was off.
        if (mine.enabled) Physics.IgnoreCollision(solid, mine);
    }
}
