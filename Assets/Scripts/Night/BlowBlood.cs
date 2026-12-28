using UnityEngine;

// Drops that fly once from one place, fall and stay on the floor. From the time alone: with the time of a blow they can hang still in the air.
public class BlowBlood
{
    const float Falls = 4.9f;

    readonly Transform[] drops;
    readonly float seed;
    Vector3 from, way;
    bool hasBegun;

    public BlowBlood(GameObject drop, Transform on, int count, float seed)
    {
        this.seed = seed;
        drops = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            drops[i] = Object.Instantiate(drop, on).transform;
            drops[i].gameObject.SetActive(false);
        }
    }

    float Own(int i, float kind) => Mathf.Repeat(Mathf.Sin(i * 12.9f + (kind + seed) * 78.2f) * 437.5f, 1f);

    // Below 0 not yet. Where and which way count from its first moment.
    public void Show(float since, Vector3 from, Vector3 way, float floor)
    {
        if (since < 0f) return;
        if (!hasBegun) (hasBegun, this.from, this.way) = (true, from, way);
        for (int i = 0; i < drops.Length; i++)
        {
            Vector3 speed = this.way * (0.4f + 1.4f * Own(i, 1f)) + new Vector3(Own(i, 2f) - 0.5f, Own(i, 3f) - 0.35f, Own(i, 4f) - 0.5f) * 1.8f, at = this.from + speed * since + Vector3.down * (Falls * since * since), moves = speed + Vector3.down * (2f * Falls * since);
            float size = 0.8f + 3f * Own(i, 5f) * Own(i, 6f);
            bool lies = at.y < floor + 0.004f;
            if (lies) at.y = floor + 0.004f;
            drops[i].gameObject.SetActive(true);
            drops[i].SetPositionAndRotation(at, lies ? Quaternion.Euler(90f, 360f * Own(i, 7f), 0f) : Quaternion.LookRotation(moves));
            drops[i].localScale = lies ? new Vector3(size * 1.6f, size * 1.6f, size * 0.2f) : new Vector3(size, size, size * (1f + 0.4f * moves.magnitude));
        }
    }
}
