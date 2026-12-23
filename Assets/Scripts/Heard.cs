using System;
using UnityEngine;

// What there is to hear for the host: the voices of the players, their feet, and whatever breaks. Only on the machine that decides.
// One question for every part of the game: how loud is it here, and where did it come from.
//     Heard.Here.Noise(place, 0.8f);                                       something falls
//     if (Heard.Here.Listen(ear, out Heard.Sound sound)) goTo(sound.Place);
// The Mixer makes it, so every scene has one.
public class Heard : MonoBehaviour
{
    public struct Sound
    {
        // Where it was made.
        public Vector3 Place;
        // The first doorway on the way there, or the place itself when nothing is in between: look there.
        public Vector3 From;
        // Close to 0 is hardly heard, 1 is right beside his ear.
        public float Loud;
        // How loud it was where it was made, see Hearing.
        public float Made;
        // 0 or 1 for a player, -1 for a thing.
        public int Body;
        public bool IsVoice;
    }

    struct Something
    {
        public Vector3 Place;
        public float Made, Left;
        public int Body;
    }

    static float Runs = 0.6f, Walks = 0.3f, Lands = 0.62f;
    // A cough or a click of the microphone is over before it counts.
    const float Grows = 4f;

    public static Heard Here { get; private set; }

    readonly Something[] things = new Something[12];
    readonly float[] voices = new float[2], feet = new float[2];
    readonly bool[] wasInAir = new bool[2];
    Mixer mixer;

    void Awake() => (Here, mixer) = (this, GetComponent<Mixer>());

    void OnDestroy()
    {
        if (Here == this) Here = null;
    }

    void Start()
    {
        Tune.Slider("Sound/Heard/Running", () => Runs, v => Runs = v, 0f, 1f);
        Tune.Slider("Sound/Heard/Walking", () => Walks, v => Walks = v, 0f, 1f);
        Tune.Slider("Sound/Heard/Landing", () => Lands, v => Lands = v, 0f, 1f);
        Tune.Text("Sound/Heard/Voices", () => $"{voices[0]:0.00}  {voices[1]:0.00}", this);
    }

    void Update()
    {
        NetStage stage = NetStage.Now;
        if (!Session.Decides || stage == null) return;
        float delta = Time.deltaTime;
        for (int i = 0; i < 2; i++)
        {
            Player body = stage.Bodies[i];
            voices[i] = Mathf.MoveTowards(voices[i], Talk.Loudness(body.Who), delta * Grows);
            float speed = body.Speed.magnitude;
            feet[i] = body.InAir || body.Crouched > 0.5f || speed < 0.3f ? 0f : speed > Player.WalkSpeed + 0.5f ? Runs : Walks;
            if (wasInAir[i] && !body.InAir) Noise(body.transform.position, Lands, 0.3f, i);
            wasInAir[i] = body.InAir;
        }
        for (int i = 0; i < things.Length; i++) things[i].Left -= delta;
    }

    // 1 can be heard two rooms away, 0.5 across a small room. Seconds is how long it can still be heard: longer than you ask Listen.
    public void Noise(Vector3 place, float made, float seconds = 0.4f, int body = -1)
    {
        int free = 0;
        for (int i = 1; i < things.Length; i++) if (things[i].Left < things[free].Left) free = i;
        things[free] = new Something { Place = place, Made = made, Left = seconds, Body = body };
    }

    // The loudest at this place, false for nothing. A few rays, so ask it a few times a second.
    public bool Listen(Vector3 ear, out Sound loudest)
    {
        loudest = default;
        for (int i = 0; i < things.Length; i++) if (things[i].Left > 0f) Weigh(ear, things[i].Place, things[i].Made, things[i].Body, false, ref loudest);
        NetStage stage = NetStage.Now;
        if (stage != null)
            for (int i = 0; i < 2; i++)
            {
                Weigh(ear, stage.Bodies[i].Eye.position, voices[i], i, true, ref loudest);
                Weigh(ear, stage.Bodies[i].transform.position + Vector3.up * 0.2f, feet[i], i, false, ref loudest);
            }
        return loudest.Loud > 0f;
    }

    void Weigh(Vector3 ear, Vector3 place, float made, int body, bool isVoice, ref Sound loudest)
    {
        // Too far, even in the open.
        if (Hearing.Left(made, (place - ear).magnitude, 0f) <= loudest.Loud) return;
        Ways.Way way = mixer.Way(ear, place);
        float loud = Hearing.Left(made, way.Length, way.Behind);
        if (loud > loudest.Loud) loudest = new Sound { Place = place, From = way.From, Loud = loud, Made = made, Body = body, IsVoice = isVoice };
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Here = null;
}
