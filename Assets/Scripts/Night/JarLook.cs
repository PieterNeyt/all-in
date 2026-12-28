using UnityEngine;

// The heart in its jar, and what is left of it when it is dead. Both are always there, one of them without a size: LootThing counts its parts once.
public class JarLook : MonoBehaviour
{
    const float Idle = 0.85f, Breathes = 0.05f, Weak = 0.82f;

    public Transform Heart, Dried;

    // Swell from 0 to 1 while it answers.
    public void Show(float swell, bool isWeak, bool isDead)
    {
        float idle = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * Idle * 2f * Mathf.PI)), 6f);
        Heart.localScale = isDead ? Vector3.zero : Vector3.one * ((isWeak ? Weak : 1f) * (1f + Breathes * idle + 0.16f * swell));
        Dried.localScale = isDead ? Vector3.one : Vector3.zero;
    }
}
