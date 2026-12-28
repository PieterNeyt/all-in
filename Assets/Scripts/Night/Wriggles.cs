using UnityEngine;

// A tail that was cut off and does not know it: a wave runs through it, and now and then it curls up. The joints hang on each other.
public class Wriggles : MonoBehaviour
{
    const float Wave = 5f, Apart = 0.75f, Little = 5f, Much = 17f, Curl = 21f;

    public Transform[] Links;

    float own;

    void Awake() => own = Random.value * 10f;

    void Update()
    {
        float time = Time.time + own, rest = Mathf.PerlinNoise(time * 0.45f, own), size = Mathf.Lerp(Little, Much, rest), curl = Curl * Mathf.Pow(Mathf.Clamp01(Mathf.PerlinNoise(own, time * 0.35f) * 2f - 0.9f), 2f);
        for (int i = 0; i < Links.Length; i++)
        {
            float part = (i + 1f) / Links.Length;
            Links[i].localRotation = Quaternion.Euler(-curl * part + size * 0.5f * part * Mathf.Sin(time * Wave * 0.6f - i * Apart), 0f, size * part * Mathf.Sin(time * Wave - i * Apart));
        }
    }
}
