using UnityEngine;

// What lives in the Restless bottle: it turns slowly, and now and then throws itself against the glass.
public class BottleThing : MonoBehaviour
{
    const float Lurches = 5.3f;

    public Transform Thing;

    void Update() => Show(Time.time);

    public void Show(float time)
    {
        float since = Mathf.Repeat(time, Lurches), hit = Mathf.Exp(-since * 5f) * Mathf.Sin(since * 34f), side = Mathf.Floor(time / Lurches) * 137f;
        Thing.localRotation = Quaternion.Euler(7f * Mathf.Sin(time * 0.9f) + 9f * hit, time * 22f + 24f * Mathf.Sin(time * 0.7f), 6f * Mathf.Sin(time * 1.3f) - 12f * hit);
        Thing.localPosition = new Vector3(0f, 0.062f + 0.005f * Mathf.Sin(time * 1.1f), 0f) + Quaternion.Euler(0f, side, 0f) * Vector3.right * (0.006f * hit);
    }
}
