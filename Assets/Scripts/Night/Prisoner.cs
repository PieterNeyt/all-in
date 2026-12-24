using System;
using UnityEngine;
using Random = UnityEngine.Random;

// Gerald at the window: he sways on his board, looks at you, over his shoulder and up, and turns to stone when he hears something.
// After Voice, which only moves the mouth.
[DefaultExecutionOrder(21)]
public class Prisoner : MonoBehaviour
{
    [Serializable]
    public struct Arm
    {
        public Transform Upper, Lower;
        // On the bar, and on the rope.
        public Vector3 Bar, Haul;
        public float Side;
    }

    public Transform Body, Head, Beard;
    public Face Face;
    public Arm[] Arms;
    public Light Lamp;
    // Metres, from GeraldShop; the hand holds a little below its wrist.
    public float Upper, Lower;

    const float LooksBack = 2.6f, Lean = 14f, Blink = 0.16f;

    Quaternion head = Quaternion.identity;
    Vector3 looksAt;
    Vector2 eyes;
    float untilBack = 7f, back, side = 1f, stone, shrug, did, lasts, hauling, hauled, untilBlink = 2f, blink = 1f, bright, untilTwitch, height;
    bool isHushed;
    Mime mime;

    // While he says something, on this computer.
    public void Do(Mime what, float seconds) => (mime, did, lasts) = (what, 0f, seconds);

    void Awake()
    {
        bright = Lamp.intensity;
        looksAt = transform.TransformPoint(0f, 1.6f, 2f);
    }

    // Every frame. Height is where the basket is, 0 below; eye is whoever stands in front of him, or nobody.
    public void Show(bool isHushed, float height, bool isHauling, Vector3? eye)
    {
        float delta = Time.deltaTime;
        if (isHushed && !this.isHushed) side = Random.value < 0.5f ? -1f : 1f;
        this.isHushed = isHushed;
        if (height != this.height) hauled += delta;
        this.height = height;
        hauling = Mathf.MoveTowards(hauling, isHauling ? 1f : 0f, delta * 3f);
        stone = Mathf.MoveTowards(stone, isHushed ? 1f : 0f, delta * (isHushed ? 5f : 0.7f));
        if (eye != null) looksAt = Vector3.Lerp(looksAt, eye.Value, 1f - Mathf.Exp(-3f * delta));
        Turn(delta);
    }

    void Turn(float delta)
    {
        float t = Time.time, alive = 1f - stone;
        did += delta;
        // Comes fast and goes slowly; whoever hears something stops.
        float now = Mathf.Clamp01(did / 0.2f) * Mathf.Clamp01((lasts - did) / 0.5f) * alive;
        float Now(Mime what) => mime == what ? now : 0f;
        float lean = Now(Mime.Lean), flinch = Now(Mime.Flinch), stare = Now(Mime.Stare), nod = Now(Mime.Nod) * Mathf.Exp(-did), shake = Now(Mime.Shake) * Mathf.Exp(-did * 0.7f);
        shrug = Now(Mime.Shrug);
        Voice.Of(Speaker.Gerald).Brows = Mathf.Max(shrug, flinch, lean * 0.7f);
        // Not over his shoulder in the middle of a sentence.
        if (did < lasts) (untilBack, back) = (Mathf.Max(untilBack, 1.5f), 0f);
        // Now and then he makes sure that nobody hangs behind him.
        if (!isHushed && (untilBack -= delta) <= 0f) (untilBack, back, side) = (Random.Range(9f, 19f), LooksBack, Random.value < 0.5f ? -1f : 1f);
        back -= delta;
        Quaternion sway = Quaternion.Euler(Lean + Mathf.Sin(t * 0.9f) * 1.6f * alive - 9f * stone, Mathf.Sin(t * 0.43f) * 3f * alive, Mathf.Sin(t * 0.61f) * 1.8f * alive) * Quaternion.Euler(5f * lean - 9f * flinch, 0f, 3f * shrug);
        Body.localRotation = Quaternion.Slerp(Body.localRotation, sway, 1f - Mathf.Exp(-6f * delta));

        Vector3 to = Head.parent.InverseTransformPoint(looksAt) - Head.localPosition - Vector3.up * 0.17f;
        float turn = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -42f, 42f), up = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -38f, 25f);
        bool isAway = isHushed || back > 0f;
        // He cannot turn his head right round, so the eyes do the rest.
        Quaternion wanted = isAway ? Quaternion.Euler(-6f, side * 66f, side * -7f) : Quaternion.Euler(up + Mathf.Sin(t * 1.3f) * 1.5f, turn, 5f * Mathf.Sin(t * 0.37f));
        // A yes, a no and a fright go quicker than a look.
        wanted *= Quaternion.Euler(22f * nod * Mathf.Sin(did * 9f) - 12f * flinch + 4f * lean, 30f * shake * Mathf.Sin(did * 8f), 11f * shrug - 7f * lean + 20f * stare * Mathf.SmoothStep(0f, 1f, did / 2f));
        head = Quaternion.Slerp(head, wanted, 1f - Mathf.Exp(-(isHushed ? 9f : 3.2f + 8f * Mathf.Max(flinch, nod, shake)) * delta));
        Head.localRotation = head;
        // The beard hangs down, whatever the head does.
        Beard.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(Head.rotation) * transform.rotation * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 2f, head.eulerAngles.y, 0f), 0.75f);

        Vector2 look = isAway ? new Vector2(side * 24f, 2f) : new Vector2(Mathf.DeltaAngle(head.eulerAngles.y, turn) * 0.6f, 0f);
        if (!isHushed && (untilTwitch -= delta) <= 0f) (untilTwitch, eyes) = (Random.Range(0.5f, 2.4f), stare > 0f ? Vector2.zero : Random.insideUnitCircle * 5f);
        look += isHushed ? Vector2.zero : eyes;
        blink += delta / Blink;
        if (!isHushed && stare == 0f && (untilBlink -= delta) <= 0f) (untilBlink, blink) = (Random.Range(1.5f, 5f), 0f);
        float shut = blink < 1f ? Mathf.Sin(blink * Mathf.PI) : -0.25f * Mathf.Max(stone, flinch, stare);
        for (int i = 0; i < 2; i++)
        {
            Face.Eyes[i].localRotation = Quaternion.Euler(-look.y, look.x, 0f) * Face.EyeRest[i];
            Face.Lids[i].localRotation = Quaternion.SlerpUnclamped(Face.LidRest[i], Quaternion.Euler(78f, 0f, 0f), shut);
        }
        foreach (Arm arm in Arms) Reach(arm);
        // It is he who shields it with his hand, when he hears something.
        Lamp.intensity = bright * Mathf.Lerp(0.86f + 0.14f * Mathf.PerlinNoise(t * 6f, 0f) + 0.05f * Mathf.Sin(t * 23f), 0.3f, stone);
    }

    void Reach(Arm arm)
    {
        // With both hands on the bars this is all the shrug there is.
        Vector3 bar = arm.Bar + Vector3.up * (0.06f * shrug);
        // Hand over hand, half a turn apart.
        float pull = Mathf.Repeat(hauled * 1.6f + (arm.Side > 0f ? 0.5f : 0f), 1f);
        Vector3 rope = arm.Haul + Vector3.down * (0.32f * Mathf.SmoothStep(0f, 1f, pull < 0.7f ? pull / 0.7f : (1f - pull) / 0.3f)), target = transform.TransformPoint(Vector3.Lerp(bar, rope, Mathf.SmoothStep(0f, 1f, hauling)));
        Transform shoulder = arm.Upper;
        Quaternion inside = Quaternion.Inverse(shoulder.parent.rotation);
        Reaching.Solve(inside * (target - shoulder.position), inside * transform.TransformDirection(arm.Side, -0.7f, -0.2f), Upper, Lower, out Quaternion upper, out Quaternion lower);
        (shoulder.localRotation, arm.Lower.localRotation) = (upper, lower);
    }
}
