using UnityEngine;

// The ropes over somebody who is tied to the bed. A friend who keeps the key down for three seconds unties them.
public class TiedRope : MonoBehaviour, IUsable
{
    const float Long = 3f;

    public int Body;

    bool isPulled;
    float pulled;

    public string Prompt => Body == Crew.Now.Me ? "" : "Untie";
    public bool IsHeld => true;

    public void Use(Player player)
    {
        if (!isPulled) Mixer.Here.Play("Creak", transform.position, 0.6f);
        isPulled = true;
    }

    public void LetGo(Player player) => (isPulled, pulled) = (false, 0f);

    void OnDisable() => (isPulled, pulled) = (false, 0f);

    void Update()
    {
        if (!isPulled) return;
        pulled += Time.deltaTime;
        if (pulled < Long) return;
        (isPulled, pulled) = (false, 0f);
        Night.Now.AskUntie(Body);
    }
}
