using UnityEngine;

// Somebody on a hook or a cross, as something to take hold of, and the ropes that he is tied with. Goes along to his hook, whichever that is. A friend keeps the key down as long as he holds him up.
public class TiedRope : MonoBehaviour, IUsable
{
    const float Wide = 0.5f, Lowest = 0.25f, BelowRing = 0.3f, Arms = 0.3f;

    public int Body;
    public Freer Freer;
    // Drawn by TiedKnot.
    public MeshRenderer Cords;

    bool isPulled;

    public string Prompt => !IsHeld || Body == Crew.Now.Me ? "" : isPulled || !Freer.Knots.IsTaken(Body) ? "Get them down" : Prompts.No("Somebody is helping already");
    public bool IsHeld => NightTied.IsHung(Body);

    // Comes again and again: he may still be on his way from the last time.
    public void Use(Player player) => isPulled = isPulled || Freer.Begin(Body);

    public void LetGo(Player player)
    {
        if (isPulled) Freer.End();
        isPulled = false;
    }

    void Update()
    {
        if (isPulled && !IsHeld) isPulled = false;
    }

    // From his hands to his shins.
    public void HangOn(Hook hook, Walker body)
    {
        transform.SetParent(hook.IsCross ? hook.Top : hook.transform, false);
        transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        var box = GetComponent<BoxCollider>();
        if (hook.IsCross)
        {
            (box.center, box.size) = (new Vector3(0f, 1.05f, 0.3f), new Vector3(0.6f, 1.7f, 0.4f));
            return;
        }
        float high = hook.High, top = high - BelowRing, low = Mathf.Max(Lowest, high - TiedBody.Long(body) - Arms);
        (box.center, box.size) = (new Vector3(0f, (low + top) / 2f, 0f), new Vector3(Wide, top - low, Wide));
    }

    // What fell stays on the floor, and nobody can take hold of it.
    public void Show(bool isSeen, bool isTied) => (Cords.enabled, GetComponent<BoxCollider>().enabled) = (isSeen, isTied);
}
