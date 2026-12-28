using UnityEngine;

// Glowing splinters that jump away and fall. The first one is a child; the others are made from it.
public class Sparks : MonoBehaviour
{
    public Transform One;
    // Its height is the floor they jump on.
    public Transform Ground;
    public int Count = 26;
    public float Speed = 2.4f, Lasts = 0.5f, Size = 1f;

    Transform[] all;
    Vector3[] speeds;
    float[] left;

    void Awake()
    {
        (all, speeds, left) = (new Transform[Count], new Vector3[Count], new float[Count]);
        for (int i = 0; i < Count; i++)
        {
            all[i] = i == 0 ? One : Instantiate(One, transform);
            all[i].gameObject.SetActive(false);
        }
    }

    // Every frame while it burns; z is the way they go.
    public void Fly(float delta) => Throw(Mathf.CeilToInt(Count * delta / Lasts));

    // This many at once, as far as there are any left.
    public void Throw(int some)
    {
        for (int i = 0; i < Count && some > 0; i++)
        {
            if (left[i] > 0f) continue;
            Start(i, Lasts * Random.Range(0.4f, 1f));
            some--;
        }
    }

    public void Burst()
    {
        for (int i = 0; i < Count; i++) Start(i, Lasts * Random.Range(0.6f, 1.6f));
    }

    void Start(int i, float seconds)
    {
        left[i] = seconds;
        speeds[i] = (transform.forward + Random.insideUnitSphere * 0.9f) * Speed * Random.Range(0.4f, 1f);
        all[i].position = transform.position;
        all[i].gameObject.SetActive(true);
    }

    void Update()
    {
        float delta = Time.deltaTime;
        for (int i = 0; i < Count; i++)
        {
            if (left[i] <= 0f) continue;
            left[i] -= delta;
            speeds[i] += Vector3.down * 9.81f * delta;
            all[i].position += speeds[i] * delta;
            if (all[i].position.y < Ground.position.y && speeds[i].y < 0f) speeds[i] = new Vector3(speeds[i].x * 0.6f, speeds[i].y * -0.4f, speeds[i].z * 0.6f);
            // They go out, and do not just stop.
            all[i].localScale = Vector3.one * Size * Mathf.Clamp01(left[i] / (Lasts * 0.35f));
            if (speeds[i] != Vector3.zero) all[i].rotation = Quaternion.LookRotation(speeds[i]);
            if (left[i] <= 0f) all[i].gameObject.SetActive(false);
        }
    }
}
