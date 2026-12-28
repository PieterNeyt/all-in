using UnityEngine;

// The heart out of the tree goes on beating, wherever somebody carries it.
public class WoodsTrunkHeart : MonoBehaviour
{
    const float Often = 1.15f;

    void Update() => transform.localScale = Vector3.one * (1f + 0.06f * Beat(Time.time * Often));

    // Two beats close together and then a rest. One for every whole number, 0 to 1.
    public static float Beat(float beats)
    {
        float t = Mathf.Repeat(beats, 1f);
        return Mathf.Exp(-Mathf.Pow((t - 0.1f) / 0.055f, 2f)) + 0.65f * Mathf.Exp(-Mathf.Pow((t - 0.33f) / 0.07f, 2f));
    }
}
