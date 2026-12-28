using UnityEngine;

// The bomb in the bedroom and the sign above it. It only shows: whoever counts the parts calls Show every frame.
// Bomb can be carried away from here with all that moves on it; the sign stays.
public class BombLook : MonoBehaviour
{
    public const int Most = 12;
    // Where the minute hand stands as long as parts are missing, in degrees.
    const float FiveToTwelve = -30f;
    const float Fall = 0.24f, FallsFrom = 0.34f, Hop = 0.17f, HopHigh = 0.035f, Between = 0.16f;
    const float FlipLasts = 0.75f, LeastHigh = 0.6f, TickAngle = 6f, SparkEvery = 3.2f;

    public Transform Bomb, Load, Swing, MinuteHand, Needle, Valve, Bell, Rockets, Hanger, Plunger;
    public Transform[] Steps, Wheels;
    // How many teeth each wheel has.
    public int[] Teeth;
    // Above the floor, of what is there after so many steps.
    public float[] Heights;
    // Tens of the hundred, tens and ones on the left board, and again on the right one.
    public MeshFilter[] Plates;
    public Mesh[] Digits;
    public BoxCollider Solid;
    public Sparks Sparks;
    public Light Brew;

    public bool IsAlive { get; private set; }

    readonly float[] flips = new float[6];
    readonly int[] digits = { -1, -1, -1, -1, -1, -1 };
    Quaternion[] wheelsRest;
    Quaternion handRest, needleRest, valveRest, hangerRest;
    Vector3 plungerRest;
    BombDust dust;
    // Steps from "first" on belong to the part that was put on last.
    int parts = -1, of, shown, landed, first;
    float since = 99f, shake, hit = 99f, spark, needle;
    bool isReadyTold;

    public static int StepOf(int parts, int of) => Mathf.Clamp(Mathf.CeilToInt(parts * (float)Most / of), 0, Most);
    public static int PercentOf(int parts, int of) => parts >= of ? 100 : Mathf.RoundToInt(100f * parts / of);

    void Awake()
    {
        wheelsRest = System.Array.ConvertAll(Wheels, w => w.localRotation);
        (handRest, needleRest, valveRest, hangerRest, plungerRest) = (MinuteHand.localRotation, Needle.localRotation, Valve.localRotation, Hanger.localRotation, Plunger.localPosition);
        dust = new BombDust(Bomb);
        House.Mark(this, NightRing.Bedroom);
    }

    void OnDestroy() => dust.Forget();

    public void Show(int parts, int of)
    {
        float delta = Time.deltaTime;
        int step = StepOf(parts, of);
        if (parts != this.parts || of != this.of)
        {
            // Only a part that is put on now falls; for who comes in later it was always there.
            bool isPutOn = this.parts >= 0 && parts == this.parts + 1 && of == this.of;
            first = landed = isPutOn ? shown : step;
            (since, isReadyTold) = (isPutOn ? 0f : 99f, !isPutOn);
            if (!isPutOn) hit = 99f;
            (this.parts, this.of, shown) = (parts, of, step);
        }
        since += delta;
        hit += delta;
        ShowSteps();
        IsAlive = parts >= of && landed == shown && hit > FlipLasts;
        ShowShaking();
        ShowWorks(delta);
        ShowSign(delta);
        dust.Show(delta);
        float high = Mathf.Max(LeastHigh, Heights[landed]);
        if (Solid.size.y != high) (Solid.size, Solid.center) = (new Vector3(1.44f, high, 0.9f), Vector3.up * high / 2f);
    }

    void ShowSteps()
    {
        for (int i = 0; i < Most; i++)
        {
            // Two things for one part come one after the other.
            float own = since - Mathf.Max(0, i - first) * Between;
            bool isThere = i < first || i < shown && own >= 0f;
            if (Steps[i].gameObject.activeSelf != isThere) Steps[i].gameObject.SetActive(isThere);
            if (!isThere) continue;
            float high = i < first || own >= Fall + Hop ? 0f : own < Fall ? FallsFrom * (1f - own * own / (Fall * Fall)) : HopHigh * Mathf.Sin((own - Fall) / Hop * Mathf.PI);
            Steps[i].localPosition = Vector3.up * (high - Load.localPosition.y);
            if (i >= landed && own >= Fall) Land(i);
        }
    }

    void Land(int step)
    {
        landed = step + 1;
        (hit, shake) = (0f, 0.9f + 0.24f * landed);
        Vector3 at = Bomb.position + Vector3.up * Heights[landed] * 0.6f;
        dust.Burst(step < 4 ? 8 : 12, landed);
        Mixer.Here.Play("Bomb clank", at, 0.9f);
        Mixer.Here.Play("Bomb rattle", at, Mathf.Lerp(0.25f, 0.9f, landed / (float)Most));
    }

    static float Damped(float t, float often, float fades) => t > 8f ? 0f : Mathf.Exp(-fades * t) * Mathf.Sin(2f * Mathf.PI * often * t);

    void ShowShaking()
    {
        float now = Time.time, idle = 0.03f + 0.032f * landed;
        float side = shake * Damped(hit, 2.7f, 2.2f), ahead = shake * 0.45f * Damped(hit, 3.5f, 2.6f);
        // It never stands quite still, the less so the higher it is.
        Load.localRotation = Quaternion.Euler(ahead + idle * 0.5f * Mathf.Sin(now * 1.13f), 0f, side + idle * Mathf.Sin(now * 0.83f));
        // Everything is loose in its own way.
        for (int i = 0; i < landed; i++)
        {
            float own = shake * 0.22f * Damped(Mathf.Max(0f, hit - 0.012f * i), 4.3f + 0.7f * (i * 5 % 7), 3.4f);
            Steps[i].localRotation = Quaternion.Euler(own * (i % 2 == 0 ? 1f : -0.6f), 0f, own * (i % 3 == 0 ? -1f : 0.8f));
        }
        Bell.localRotation = Quaternion.Euler(shake * 1.8f * Damped(hit, 1.25f, 0.9f) + 1.2f * Mathf.Sin(now * 1.7f), 0f, shake * 4.5f * Damped(hit, 1.15f, 0.75f) + 1.5f * Mathf.Sin(now * 1.31f));
        Rockets.localRotation = Quaternion.Euler(shake * 1.1f * Damped(hit, 3.1f, 1.9f), 0f, shake * 1.5f * Damped(hit, 2.5f, 1.6f) + 0.25f * Mathf.Sin(now * 1.03f));
        Hanger.localRotation = hangerRest * Quaternion.Euler(shake * 2f * Damped(hit, 1.6f, 1.2f), 0f, shake * 5f * Damped(hit, 1.45f, 0.9f) + 2f * Mathf.Sin(now * 1.27f));
        Plunger.localPosition = plungerRest + Vector3.up * 0.018f * Mathf.Max(0f, Damped(hit, 2.4f, 4f));
    }

    void ShowWorks(float delta)
    {
        // The same tick on every computer.
        double clock = GeraldSenses.Clock;
        int ticks = (int)(clock % 3600d);
        float into = Mathf.Clamp01((float)(clock % 1d) / 0.09f), ticked = IsAlive ? ticks + into * into * (3f - 2f * into) - 1f : 0f;
        MinuteHand.localRotation = handRest * Quaternion.Euler(0f, 0f, FiveToTwelve + ticked * TickAngle);
        float turn = IsAlive ? ticked * 7.5f : shake * 1.6f * Damped(hit, 5f, 3f);
        for (int i = 0; i < Wheels.Length; i++) Wheels[i].localRotation = wheelsRest[i] * Quaternion.Euler(0f, 0f, turn * (i % 2 == 0 ? 1f : -1f) * Teeth[0] / Teeth[i]);
        needle = Mathf.Lerp(needle, parts / (float)of, 1f - Mathf.Exp(-4f * delta));
        float trembles = IsAlive ? 2.2f * Mathf.Sin(Time.time * 31f) * (0.5f + 0.5f * Mathf.Sin(Time.time * 2.3f)) : 0f;
        Needle.localRotation = needleRest * Quaternion.Euler(0f, 0f, -120f + 222f * needle + 6f * shake * Damped(hit, 4f, 2.5f) + trembles);
        Valve.localRotation = valveRest * Quaternion.Euler(0f, 0f, shake * 7f * Damped(hit, 1.9f, 1.7f) + (IsAlive ? 9f * Mathf.Sin(Time.time * 0.7f) : 0f));

        float glows = landed >= 11 ? IsAlive ? 0.75f + 0.25f * Mathf.Sin(Time.time * 1.9f) : 0.4f : 0f;
        Brew.intensity = Mathf.MoveTowards(Brew.intensity, glows, delta * 1.2f);

        if (!IsAlive) return;
        if (!isReadyTold)
        {
            isReadyTold = true;
            spark = 0.8f;
            Mixer.Here.Play("Bomb ready", Bomb.position + Vector3.up, 0.9f);
        }
        Mixer.Here.Keep("Bomb ticks", MinuteHand, 0.55f);
        spark -= delta;
        if (spark > 0f) return;
        spark = SparkEvery * Random.Range(0.7f, 1.4f);
        Sparks.Throw(Random.Range(4, 9));
        Mixer.Here.Play("Bomb crackle", Sparks.transform.position, 0.4f);
    }

    void ShowSign(float delta)
    {
        float now = Time.time;
        Swing.localRotation = Quaternion.Euler(0.35f * Mathf.Sin(now * 0.71f) + 0.13f * shake * Damped(hit, 0.6f, 0.5f), 1.1f * Mathf.Sin(now * 0.37f), 0.35f * Mathf.Sin(now * 0.59f) + 0.1f * shake * Damped(hit, 0.55f, 0.5f));
        // The number follows when the thing has landed.
        bool isWaiting = landed < shown || hit < 0.4f && since < 5f;
        int percent = PercentOf(parts, of);
        for (int i = 0; i < Plates.Length; i++)
        {
            int place = i % 3, wanted = place == 2 ? percent % 10 : place == 1 ? percent < 10 ? -1 : percent / 10 % 10 : percent < 100 ? -1 : 1;
            if (digits[i] != wanted && flips[i] <= 0f && !isWaiting) flips[i] = since < 5f ? FlipLasts + 0.07f * (2 - place) : 0.001f;
            if (flips[i] > 0f)
            {
                flips[i] -= delta;
                // Up behind the hooks with the old one, back with the new one.
                if (flips[i] < FlipLasts * 0.72f && digits[i] != wanted) Hang(i, wanted);
                float t = 1f - flips[i] / FlipLasts;
                Plates[i].transform.localRotation = Quaternion.Euler(t < 0f ? 0f : t < 0.28f ? -88f * Mathf.SmoothStep(0f, 1f, t / 0.28f) : -88f * Mathf.Exp(-6.5f * (t - 0.28f)) * Mathf.Cos((t - 0.28f) * 16f), 0f, 0f);
                if (flips[i] <= 0f) Plates[i].transform.localRotation = Quaternion.identity;
            }
        }
    }

    void Hang(int i, int digit)
    {
        digits[i] = digit;
        Plates[i].gameObject.SetActive(digit >= 0);
        if (digit >= 0) Plates[i].sharedMesh = Digits[digit];
    }
}
