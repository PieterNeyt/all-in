using UnityEngine;

// The big red doors of the dining hall: always on the right of the great hall, low light until midnight, and then everything burns.
public class DiningDoors : MonoBehaviour
{
    const float Low = 0.55f, Rises = 1.5f;
    public const string Name = "Side door R";

    public Light[] Lanterns;
    public Transform[] Flames;
    // The light under the door, before and after it is time.
    public GameObject Waiting, Served;
    public AudioSource Murmur;

    float[] full;
    float level = Low, loud;
    bool isServed;

    void Awake()
    {
        full = System.Array.ConvertAll(Lanterns, l => l.intensity);
        loud = Murmur.volume;
        Show(false);
    }

    public void Show(bool isServed)
    {
        this.isServed = isServed;
        Waiting.SetActive(!isServed);
        Served.SetActive(isServed);
    }

    void Update()
    {
        level = Mathf.MoveTowards(level, isServed ? 1f : Low, Time.deltaTime / Rises);
        Murmur.volume = loud * level;
        for (int i = 0; i < Lanterns.Length; i++)
        {
            float lick = Mathf.PerlinNoise(Time.time * 4f, i * 5f);
            Lanterns[i].intensity = full[i] * level * (0.88f + 0.24f * lick);
            Flames[i].localScale = new Vector3(1f, level * (0.9f + 0.4f * lick), 1f);
            Flames[i].localRotation = Quaternion.Euler(lick * 14f - 7f, 0f, Mathf.PerlinNoise(Time.time * 3f, i * 2f) * 14f - 7f);
        }
    }
}
