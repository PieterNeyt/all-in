using UnityEngine;

// The curtain of the theatre opens for whoever comes in, and then the candle mirror on the stage looks for him between the pews. Every computer by itself, so nothing is sent: everybody is the one who is found.
public class TheatreCurtain : MonoBehaviour
{
    // Seconds: before it opens, how long that takes, and when nobody is there before it is shut again.
    const float OpensAfter = 3.5f, Takes = 3.4f, ShutsAfter = 20f, Gathered = 0.17f;
    // Of the light: before it comes, how long it searches and how long it stays on him, and the rest until the next time.
    const float LightAfter = 1.6f, Searches = 3.2f, Stays = 4.5f, Least = 70f, Most = 120f, Turns = 38f, Sweeps = 34f, Power = 60f;

    public Room Room;
    // They hang at their outer ends.
    public Transform[] Halves;
    public Transform Head, Shine;
    public Light Beam;

    float here, gone = ShutsAfter, open, untilLight = LightAfter, searched = -1f;

    void Awake() => Light(false);

    void Update()
    {
        bool isHere = Room.IsShown && Crew.Now.At(Crew.Now.Me).Room == NightRooms.NumberOf(Room.Name);
        (here, gone) = isHere ? (here + Time.deltaTime, 0f) : (0f, gone + Time.deltaTime);
        if (gone > ShutsAfter) open = 0f;
        else if (here > OpensAfter && open < 1f)
        {
            if (open == 0f) Mixer.Here.Play("Curtain opens", Halves[0].position + Vector3.down * 2f, 0.9f);
            open = Mathf.Min(1f, open + Time.deltaTime / Takes);
        }
        for (int i = 0; i < Halves.Length; i++) Halves[i].localScale = new Vector3(Mathf.Lerp(1f, Gathered, Mathf.SmoothStep(0f, 1f, open - 0.04f * i)), 1f, 1f);
        if (!isHere)
        {
            if (searched >= 0f) End();
            return;
        }
        if (open < 1f) return;
        if (searched >= 0f) Search();
        // One thing at a time: not while he works at something.
        else if ((untilLight -= Time.deltaTime) < 0f && Crew.Now.Mine.EyeAt == null) Begin();
    }

    void Begin()
    {
        searched = 0f;
        Light(true);
        Head.rotation = Quaternion.LookRotation(To()) * Quaternion.Euler(0f, Random.value < 0.5f ? Sweeps : -Sweeps, 0f);
        Mixer.Here.Play("Mirror lights", Head.position, 0.8f);
    }

    Vector3 To() => Crew.Now.Mine.Eye.position + Vector3.down * 0.35f - Head.position;

    void Search()
    {
        float before = searched;
        searched += Time.deltaTime;
        // First from side to side between the pews, always a little nearer, and then it does not let go.
        float astray = searched < Searches ? Sweeps * (1f - searched / Searches) * Mathf.Cos(searched / Searches * 2.5f * Mathf.PI) : 0f;
        Quaternion goal = Quaternion.LookRotation(To()) * Quaternion.Euler(0f, astray, 0f);
        Quaternion last = Head.rotation;
        Head.rotation = Quaternion.RotateTowards(last, goal, Turns * Time.deltaTime);
        if (Quaternion.Angle(last, Head.rotation) > 3f * Time.deltaTime) Mixer.Here.Keep("Mirror squeaks", Head, 0.6f);
        Beam.intensity = Power * (0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 7f, 2f));
        if (before < Searches + Stays && searched >= Searches + Stays) Mixer.Here.Play("One clap", Head.position + Head.forward * 6f + Vector3.down * 0.6f, 1f);
        if (searched > Searches + Stays + 0.9f) End();
    }

    void End()
    {
        (searched, untilLight) = (-1f, Random.Range(Least, Most));
        Light(false);
    }

    void Light(bool isOn)
    {
        Beam.enabled = isOn;
        Shine.gameObject.SetActive(isOn);
    }
}
