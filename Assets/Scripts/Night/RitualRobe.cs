using UnityEngine;

// One of the robes in the ritual room. Whoever has seen it and looks away for a while finds it a step further from the wall. Only for his own eyes: every computer has its own robe.
public class RitualRobe : MonoBehaviour
{
    const float Unseen = 7f, Step = 0.33f, Free = 1.1f, Aside = 0.2f;
    const int Most = 4;

    public Room Room;

    Vector3 home;
    Quaternion hangs;
    int steps, night;
    float unseen;
    bool isKnown;

    void Awake() => (home, hangs) = (transform.localPosition, transform.localRotation);

    void Update()
    {
        if (night != Night.Now.State.Number)
        {
            (night, steps, unseen, isKnown) = (Night.Now.State.Number, 0, 0f, false);
            Stand();
        }
        if (Room.IsShown && IsInView())
        {
            (isKnown, unseen) = (true, 0f);
            return;
        }
        if (!isKnown || steps == Most || (unseen += Time.deltaTime) < Unseen || IsNear()) return;
        (steps, unseen, isKnown) = (steps + 1, 0f, false);
        Stand();
    }

    // After the last step it has turned around.
    void Stand() => transform.SetLocalPositionAndRotation(home + hangs * Vector3.forward * (Step * steps), hangs * Quaternion.Euler(0f, steps == Most ? 180f : 0f, 0f));

    // Through a wall counts too: then it only waits a little longer.
    bool IsInView()
    {
        Vector3 seen = Crew.Now.View.WorldToViewportPoint(transform.position + Vector3.up);
        return seen.z > 0f && seen.x > -Aside && seen.x < 1f + Aside && seen.y > -1f && seen.y < 2f;
    }

    bool IsNear()
    {
        Vector3 to = Crew.Now.View.transform.position - transform.position;
        return Room.IsShown && new Vector2(to.x, to.z).magnitude < Free + Step;
    }
}
