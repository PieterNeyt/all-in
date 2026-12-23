using UnityEngine;

// On an empty joint around whatever is held. The hand that is left shakes in waves; the joint is moved by nothing else.
public class Tremble : MonoBehaviour
{
    const float Turn = 1.1f, Shift = 0.003f, Speed = 9f, Waves = 0.4f, Fading = 1.5f;

    Losses losses;
    Vector3 restPlace;
    Quaternion restTurn;
    float amount;

    void Awake()
    {
        losses = GetComponentInParent<Losses>();
        (restPlace, restTurn) = (transform.localPosition, transform.localRotation);
    }

    void LateUpdate()
    {
        amount = Mathf.MoveTowards(amount, losses.Hands < 2 ? 1f : 0f, Time.deltaTime / Fading);
        float strength = amount * Mathf.Lerp(0.35f, 1f, Mathf.PerlinNoise(Time.time * Waves, 50f));
        transform.localPosition = restPlace + new Vector3(Shake(0f), Shake(10f), 0f) * (Shift * strength);
        transform.localRotation = restTurn * Quaternion.Euler(new Vector3(Shake(20f), Shake(30f), Shake(40f)) * (Turn * strength));
    }

    // From -1 to 1, without jumps.
    static float Shake(float seed) => Mathf.PerlinNoise(Time.time * Speed, seed + 0.5f) * 2f - 1f;
}
