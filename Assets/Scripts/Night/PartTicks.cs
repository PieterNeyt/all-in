using UnityEngine;

// A part of the bomb that lies somewhere ticks, and what is in lost luggage moves, so that one can find it again by ear. Every computer hears it for itself.
public class PartTicks : MonoBehaviour
{
    // Seconds between two, metres that it carries, how many of them a shut door takes, and over how many it dies away at the end. Near it is as loud as beside it.
    const float Every = 1f, Carries = 15f, ShutDoor = 5f, Fades = 1.5f, Near = 4f, Loud = 0.7f, High = 0.15f;
    // Ticks between two times that a case is heard.
    const int Rests = 9;

    float until;
    int tick;

    void Update()
    {
        until -= Time.deltaTime;
        if (until > 0f) return;
        until = Every;
        tick++;
        if (Night.Now.State.Phase is not (NightPhase.Out or NightPhase.Demon) || LastDay.Now.IsUnderway) return;
        foreach (BagThing part in Chores.Lying) Sound(part, "Fuse ticks", Loud);
        foreach (BagThing luggage in Chores.LyingLuggage)
            if ((tick + luggage.Id * 4) % Rests == 0) Sound(luggage, LuggageKinds.All[luggage.Extra].Sound, LuggageKinds.All[luggage.Extra].Loud);
    }

    void Sound(BagThing thing, string name, float loud)
    {
        if (!House.Now.Hear(thing.At, out Vector3 from, out float length, out int shut)) return;
        // From is the thing itself, or the doorway it comes through.
        float far = length + shut * ShutDoor + Vector3.Distance(from, Crew.Now.View.transform.position);
        if (far < Carries) Mixer.Here.Play(name, from + Vector3.up * High, loud * Mathf.Clamp01((Carries - far) / Fades)).minDistance = Near;
    }
}
