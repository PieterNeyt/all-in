using UnityEngine;

// The laundry corridor: now and then one of the sheets moves, as if somebody walked along behind it. There is no draught.
public class MovingSheets : MonoBehaviour
{
    const float Least = 12f, Most = 30f, Lasts = 3.4f, Swings = 15f, Pace = 6f;

    public Room Room;
    public Transform[] Sheets;

    int which;
    float next, begun = -Lasts;

    void Update()
    {
        if (!Room.IsShown) return;
        if (Time.time > next)
        {
            which = Random.Range(0, Sheets.Length);
            (begun, next) = (Time.time, Time.time + Random.Range(Least, Most));
            Mixer.Here.Play("Cloth slides", Sheets[which].position + Vector3.down, 0.3f);
        }
        float t = Mathf.Clamp01((Time.time - begun) / Lasts);
        Sheets[which].localRotation = Quaternion.Euler(0f, 0f, Swings * Mathf.Sin(t * Lasts * Pace) * t * (1f - t) * (1f - t) * 6f);
    }
}
