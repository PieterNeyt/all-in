using UnityEngine;

// Candle flames that lick, and that go out together with the lamp next to them.
public class Flicker : MonoBehaviour
{
    public Transform[] Flames;
    public Light Lamp;

    float full;
    Room room;

    void Awake() => (full, room) = (Lamp.intensity, GetComponentInParent<Room>());

    void Update()
    {
        if (room != null && !room.IsShown) return;
        float power = Mathf.Clamp01(Lamp.intensity / full);
        for (int i = 0; i < Flames.Length; i++)
        {
            float lick = Mathf.PerlinNoise(Time.time * 5f, i * 5f), wide = Mathf.Min(1f, power * 3f) * (1.05f - lick * 0.15f);
            Flames[i].localScale = new Vector3(wide, power * (0.8f + lick * 0.45f), wide);
            Flames[i].localRotation = Quaternion.Euler(Mathf.PerlinNoise(Time.time * 3f, i) * 14f - 7f, 0f, Mathf.PerlinNoise(Time.time * 3f, i * 2f) * 14f - 7f);
        }
    }
}
