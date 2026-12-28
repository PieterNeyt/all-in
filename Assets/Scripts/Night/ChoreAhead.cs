using UnityEngine;

// How far a task is on this computer: what whoever plays here just did counts at once, before the host has said so.
public class ChoreAhead
{
    const float Waits = 2.5f;

    float since;

    public float Done { get; private set; }

    public void Add(float much) => (Done, since) = (Mathf.Min(1f, Done + much), 0f);

    // Every frame. What the host never counted has to be done again.
    public void Step(float progress, bool isOpen, float delta)
    {
        since += delta;
        if (!isOpen || Done < progress || since > Waits) Done = progress;
    }
}
