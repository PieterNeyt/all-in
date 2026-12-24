using UnityEngine;

// How much reason whoever plays here has to be afraid. The music follows it, and is silent for a while when he is nowhere near.
// Every computer finds it out by itself. After Hunter, so that he stands where he is seen.
[DefaultExecutionOrder(46)]
public class Tension : MonoBehaviour
{
    // In metres: from where he is felt, and where it is no worse until he hunts you. Friends of whoever he hunts get no more than that either.
    const float Far = 14f, Close = 3f, Near = 0.5f;
    // The scream has its silence by then, so nobody hears the music fall.
    const float Forgets = 0.2f;
    // Seconds with and without music and air, at the start of the night and at the end.
    const float SoundsEarly = 20f, SoundsLate = 40f, QuietEarly = 45f, QuietLate = 12f;

    float held, left = SoundsEarly;
    bool isQuiet;

    void LateUpdate()
    {
        held = Hunter.Now.HoldsMe ? held + Time.deltaTime : 0f;
        if (held > Forgets) Mixer.Here.Fear = 0f;
        float danger = Afraid();
        Mixer.Here.Danger = danger;
        left -= Time.deltaTime;
        if (left <= 0f)
        {
            isQuiet = !isQuiet;
            float late = Night.Now.Danger;
            left = Random.Range(0.7f, 1.3f) * (isQuiet ? Mathf.Lerp(QuietEarly, QuietLate, late) : Mathf.Lerp(SoundsEarly, SoundsLate, late));
        }
        Mixer.Here.IsQuiet = isQuiet && danger == 0f;
    }

    static float Afraid()
    {
        Crew crew = Crew.Now;
        HunterState him = Hunter.Now.State;
        if (!crew.IsIn || Night.Now.State.Phase is not (NightPhase.Out or NightPhase.Demon)) return 0f;
        if (him.Mood == HunterMood.Away || Hunter.Now.HoldsMe || Night.Now.IsTied(crew.Me) || crew.At(crew.Me).Room == Night.Now.Bedroom) return 0f;
        if (him.Mood == HunterMood.Hunts && him.Prey == crew.Me) return 1f;
        if (!House.Now.IsPlaced(him.At.Room)) return 0f;
        return Near * Mathf.InverseLerp(Far, Close, Vector3.Distance(House.Now.World(him.At), crew.Mine.transform.position));
    }
}
