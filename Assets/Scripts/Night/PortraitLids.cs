using UnityEngine;

// She looks at you for a while, and then she would rather not.
public class PortraitLids : MonoBehaviour
{
    const float Round = 11f, Shuts = 6f, Slow = 1.6f, Opens = 9.4f, Quick = 0.25f, Open = 0.16f;

    public Transform[] Lids;

    void Update() => Show(Time.time);

    public void Show(float time)
    {
        float at = Mathf.Repeat(time, Round), shut = Mathf.SmoothStep(0f, 1f, (at - Shuts) / Slow) * (1f - Mathf.SmoothStep(0f, 1f, (at - Opens) / Quick));
        foreach (Transform lid in Lids) lid.localScale = new Vector3(1f, Mathf.Lerp(Open, 1f, shut), 1f);
    }
}
