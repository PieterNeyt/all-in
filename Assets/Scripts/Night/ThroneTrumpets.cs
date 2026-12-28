using UnityEngine;

// The trumpets on the wall of the throne room greet whoever comes in, badly. Every computer sees by itself who comes in, so nothing is sent.
public class ThroneTrumpets : MonoBehaviour
{
    // Seconds before they have breath again, how long they play, and the most they shake, in degrees.
    const float Rests = 14f, Plays = 1.9f, Shakes = 3.2f;
    // One after the other, never together.
    const float Late = 0.13f;

    public Room Room;
    public Transform[] Horns;

    readonly bool[] wasHere = new bool[Crew.Most];
    Quaternion[] still;
    float since = 1000f;
    int sounded;

    void Awake() => still = System.Array.ConvertAll(Horns, h => h.localRotation);

    void Update()
    {
        since += Time.deltaTime;
        for (int i = 0; i < Crew.Most; i++)
        {
            bool isHere = Crew.Now.IsPlaying(i) && !Crew.Now.IsGone(i) && Crew.Now.At(i).Room == NightRing.Throne;
            if (isHere && !wasHere[i] && since > Rests) (since, sounded) = (0f, 0);
            wasHere[i] = isHere;
        }
        if (!Room.IsShown || since > Plays + Late * Horns.Length + 0.1f) return;
        for (int i = 0; i < Horns.Length; i++)
        {
            float own = since - Late * i;
            if (own >= 0f && sounded == i)
            {
                sounded++;
                // Two of six are enough noise, the others only pretend.
                if (i < 2) Mixer.Here.Play("Throne fanfare", Horns[i].position + Horns[i].forward, 0.85f);
            }
            float blows = Mathf.Clamp01(own * 9f) * Mathf.Clamp01((Plays - own) * 5f);
            Horns[i].localRotation = still[i] * Quaternion.Euler(blows * (-4f + Shakes * Mathf.Sin(own * 47f + i)), blows * Shakes * 0.6f * Mathf.Sin(own * 39f + 2f * i), 0f);
        }
    }
}
