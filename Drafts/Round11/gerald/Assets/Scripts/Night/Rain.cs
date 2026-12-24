using UnityEngine;

// The streaks are there twice, one above the other: after one height it looks the same again.
public class Rain : MonoBehaviour
{
    public float High;
    const float Speed = 5.5f;

    Vector3 rest;

    void Awake() => rest = transform.localPosition;

    void Update()
    {
        transform.localPosition = rest + Vector3.down * Mathf.Repeat(Time.time * Speed, High);
        Mixer.Here.Keep("Rain on the sill", transform.parent, 0.16f);
    }
}
