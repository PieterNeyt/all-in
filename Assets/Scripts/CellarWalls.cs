using UnityEngine;

// The walls go in and out, so slowly that you only notice that something moved. Together with the air of the cellar, which breathes in the same time.
public class CellarWalls : MonoBehaviour
{
    // RoomSound.CellarBreath, how long one breath is in "Room cellar".
    const float Breath = 12f;
    static float Deep = 0.04f;

    // Each goes out along its own z; more than 4 cm shows its edges.
    public Transform[] Parts;

    Vector3[] rests, ways;

    void Start()
    {
        rests = System.Array.ConvertAll(Parts, p => p.position);
        ways = System.Array.ConvertAll(Parts, p => p.forward);
        Tune.Slider("Cellar/Walls breathe (m)", () => Deep, v => Deep = v, 0f, 0.04f);
    }

    void Update()
    {
        float wide = 0.5f - 0.5f * Mathf.Cos(Mixer.Here.AirTime / Breath * 2f * Mathf.PI);
        for (int i = 0; i < Parts.Length; i++) Parts[i].position = rests[i] + ways[i] * (Deep * (1f - wide));
    }
}
