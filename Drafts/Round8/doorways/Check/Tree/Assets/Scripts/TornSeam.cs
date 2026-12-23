using UnityEngine;

// The place where two rooms were pressed together. While the castle moves, the loose things tremble and dust falls out of the crack.
public class TornSeam : MonoBehaviour
{
    const float Tremble = 0.005f, Drop = 3.1f, Fall = 0.85f, Calm = 0.6f;

    // Both turn around their own origin. The dust starts above the arch and is only drawn while it falls.
    public Transform Loose, Dust;

    static float start = -100f, end = -100f;

    Quaternion rest;
    Vector3 top;
    MeshRenderer dust;

    // From the castle itself, on both computers at the same moment.
    public static void Shake(float seconds) => (start, end) = (Time.time, Time.time + seconds);

    void Awake()
    {
        (rest, top, dust) = (Loose.localRotation, Dust.localPosition, Dust.GetComponent<MeshRenderer>());
        dust.enabled = false;
    }

    void Update()
    {
        float left = end + Calm - Time.time;
        bool isMoving = left > 0f;
        if (!isMoving && !dust.enabled) return;
        dust.enabled = isMoving;
        if (!isMoving)
        {
            Loose.localRotation = rest;
            return;
        }
        float power = Mathf.Clamp01(left / Calm), beat = Time.time * 19f + top.y;
        Loose.localRotation = rest * Quaternion.Euler((Mathf.PerlinNoise(beat, 0f) - 0.5f) * 200f * Tremble * power, 0f, (Mathf.PerlinNoise(0f, beat) - 0.5f) * 400f * Tremble * power);
        // Every fall begins at the top again, ever faster as falling things do.
        float t = Mathf.Repeat(Time.time - start, Fall) / Fall;
        Dust.localPosition = top + Vector3.down * (Drop * t * t);
    }
}
