using UnityEngine;

// A part of Gerald is alive: it mutters, kicks, beats or rattles, and works against whoever carries it. By the shared clock, so everybody sees the same.
// After Bags, which has put it in the arms.
[DefaultExecutionOrder(28)]
public class PartLook : MonoBehaviour
{
    // Seconds between two jerks and how long one lasts, and how hard it pulls at whoever carries it.
    const float Every = 3.4f, Lasts = 0.5f, Pulls = 1.1f;

    public Good What;

    LootThing thing;
    // Of the behind. What Gerald wears of it has none: there only the box rattles.
    BehindLook behind;
    Transform brain, thigh, shin, heart, cover, jewels;
    Vector3 brainSize, heartSize, jewelsAt;
    Quaternion thighTurn, shinTurn, jewelsTurn;
    int jerked = -1;

    Transform Find(string name)
    {
        foreach (Transform part in GetComponentsInChildren<Transform>(true)) if (part.name == name) return part;
        throw new MissingReferenceException($"{name} is not in {What}.");
    }

    void Start()
    {
        thing = GetComponent<LootThing>();
        switch (What)
        {
            case Good.Brain: brainSize = (brain = Find("Brain")).localScale; break;
            case Good.Leg:
                (thigh, shin) = (Find("Thigh"), Find("Shin"));
                (thighTurn, shinTurn) = (thigh.localRotation, shin.localRotation);
                break;
            case Good.GeraldHeart:
                (heart, cover) = (Find("Heart"), Find("Cover"));
                heartSize = heart.localScale;
                break;
            default:
                if ((behind = GetComponent<BehindLook>()) != null) break;
                jewels = Find("Jewels");
                (jewelsAt, jewelsTurn) = (jewels.localPosition, jewels.localRotation);
                break;
        }
    }

    static float Bump(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);

    // Which jerk it is, how far in it from 0 to 1, and to which side.
    (int slot, float t, float side) Now()
    {
        double clock = GeraldSenses.Clock;
        int slot = (int)(clock / Every);
        uint seed = (uint)slot * 31u + (uint)What;
        return (slot, ((float)(clock - slot * (double)Every) - (Every - Lasts) * GeraldActs.Chance(seed, 1)) / Lasts, GeraldActs.Chance(seed, 2) < 0.5f ? -1f : 1f);
    }

    // Before the hands are put on it, so that they go along.
    public void Jerk()
    {
        (_, float t, float side) = Now();
        transform.Rotate(new Vector3(-3f, side * 5f, side * 4f) * Bump(t), Space.Self);
        transform.position += Vector3.up * (0.025f * Bump(t));
    }

    void LateUpdate()
    {
        (int slot, float t, float side) = Now();
        BagThing held = thing == null ? null : Bags.Now.State.Things.Find(b => b.Id == thing.Id);
        if (behind == null) Move((float)(GeraldSenses.Clock % 4096.0), Bump(t));
        else if (held != null && Time.deltaTime > 0f && !BehindRun.Now.IsWild(held)) behind.Tame(held.IsCarried, Bump(t), side, Time.deltaTime);
        if (held == null || !held.IsCarried) return;
        if (t < 0f || t > 1f || jerked == slot) return;
        jerked = slot;
        Mixer.Here.Play(What == Good.Behind ? "Cage rattles" : What == Good.Leg ? "Loot thuds" : "Wet slap", transform.position, 0.45f);
        if (held.Body == Crew.Now.Me) Crew.Now.Mine.Nudge(Crew.Now.Mine.transform.right * (side * Pulls));
    }

    void Move(float now, float jerk)
    {
        switch (What)
        {
            case Good.Brain:
                brain.localScale = brainSize * (1f + 0.012f * Mathf.Sin(now * 1.7f) + 0.03f * jerk);
                break;
            case Good.Leg:
                shin.localRotation = shinTurn * Quaternion.Euler(-38f * jerk + 4f * Mathf.Sin(now * 2.1f), 0f, 0f);
                thigh.localRotation = thighTurn * Quaternion.Euler(-9f * jerk, 0f, 0f);
                break;
            case Good.GeraldHeart:
                float beat = Mathf.Repeat(now, 0.95f), full = Bump(beat / 0.2f) + 0.6f * Bump((beat - 0.26f) / 0.22f);
                heart.localScale = heartSize * (1f + 0.13f * full);
                // On its hinge: open far enough to see what is under it.
                cover.localRotation = Quaternion.Euler(-24f - 10f * full - 14f * jerk, 0f, 0f);
                break;
            default:
                jewels.localPosition = jewelsAt + Vector3.up * (0.02f * jerk * Mathf.Abs(Mathf.Sin(now * 31f)));
                jewels.localRotation = jewelsTurn * Quaternion.Euler(5f * jerk * Mathf.Sin(now * 47f), 0f, 7f * jerk * Mathf.Sin(now * 39f));
                break;
        }
    }
}
