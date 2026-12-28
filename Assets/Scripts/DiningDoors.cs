using UnityEngine;

// The black doors on the right of the great hall. In the old story the dining hall is always behind them. Embers and somebody's feet until midnight, and then everything burns.
public class DiningDoors : MonoBehaviour
{
    const float Rises = 1.5f, Bright = 4f, Quiet = 0.55f;
    public const string Name = "Side door R";
    static readonly Color Embers = new Color(1f, 0.45f, 0.2f), Fire = new Color(1f, 0.62f, 0.3f);

    // As strong as they are before it is time.
    public Light[] Lamps;
    // The light above the doors, before and after it is time.
    public GameObject Waiting, Served;
    // What shows around the doors while they are shut: under them, and at midnight also between them.
    public GameObject Gap, Seam;
    public Transform[] Feet;
    public Transform Leaf;
    public AudioSource Murmur;

    float[] low;
    float level, loud;
    bool isServed;
    Quaternion shut;

    void Awake()
    {
        low = System.Array.ConvertAll(Lamps, l => l.intensity);
        loud = Murmur.volume;
        shut = Leaf.localRotation;
        Show(false);
    }

    public void Show(bool isServed)
    {
        this.isServed = isServed;
        Waiting.SetActive(!isServed);
        Served.SetActive(isServed);
        Seam.SetActive(isServed);
    }

    void Update()
    {
        level = Mathf.MoveTowards(level, isServed ? 1f : 0f, Time.deltaTime / Rises);
        Murmur.volume = loud * Mathf.Lerp(Quiet, 1f, level);
        for (int i = 0; i < Lamps.Length; i++)
        {
            Lamps[i].intensity = low[i] * Mathf.Lerp(1f, Bright, level) * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 3f, i * 5f));
            Lamps[i].color = Color.Lerp(Embers, Fire, level);
        }
        Gap.SetActive(Quaternion.Angle(Leaf.localRotation, shut) < 2f);
        // They walk, stop, and walk on, now and then out of sight.
        for (int i = 0; i < Feet.Length; i++)
        {
            Vector3 at = Feet[i].localPosition;
            at.x = Mathf.Clamp((Mathf.PerlinNoise(Time.time * 0.22f, 7f + i * 13f) - 0.5f) * 5f, -1.17f, 1.17f);
            Feet[i].localPosition = at;
        }
    }
}
