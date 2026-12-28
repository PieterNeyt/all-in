using System;
using UnityEngine;

// The body of Gerald. Takes a GeraldPose every frame and gets there as flesh does: the eyes jump, the head comes after them, the shoulders after the head, and the board he sits on after all of it.
[Serializable]
public class GeraldBody
{
    static readonly Vector3 Eyes = new Vector3(0f, 0.176f, 0.09f);
    const float NeckTurns = 58f, EyesTurn = 27f, EyesUp = 17f, EyesDown = 30f, BlinkLasts = 0.17f, HangsAt = 2.55f;
    // Where his clothes hang, for a length of 1.
    public const float ChestAt = 0.42f;

    public Transform Root, Body, Head, Beard, Hat, Seat, Chest;
    public Face Face;
    // His shirt, with its breath and its round back.
    public Face.Shape Shirt;
    public GeraldArm Left, Right;
    public Light Lamp;
    public float Bright;
    // Where the board was made, and where the hat is.
    public Vector3 SeatAt, HatRest;
    // How he is built now, and without his hat. By GeraldGrowth.
    [NonSerialized] public GeraldShape Build = GeraldShape.OfStage(0);
    [NonSerialized] public bool IsBare;

    GeraldSpring lean, roll, turn, slump, shoulders, headYaw, headUp, headRoll, nod, shake, tilt, lids, squint, brows, hat, weight, beardUp, beardRoll, beardYaw;
    GeraldSpring3 shift, board;
    Quaternion spine = Quaternion.identity, head = Quaternion.identity;
    Vector2 look, wander;
    Vector3 looked;
    float yawTo, upTo, time, breath, untilWander, untilBlink = 2f, blink = 1f, alive = 1f, lamp = 1f, shownBreath = -1f, shownSlump = -1f;
    bool isJumping, isTwice, isCut = true;

    public float Brows => brows.Now;
    public Quaternion HeadTurn => head;
    public Vector3 OfHead(Vector3 at) => Body.localPosition + spine * Head.localPosition + head * at * Build.Head;
    // A place on the body that the acts were made for.
    public Vector3 OfBody(Vector3 at) => Body.localPosition + spine * new Vector3(at.x * Build.Wide / 0.17f, at.y * Build.Tall, at.z);
    public Vector3 OfChest(Vector3 at) => Body.localPosition + spine * (Chest.localPosition + Chest.localRotation * at);

    // The next picture is there at once: nobody saw the one before.
    public void Cut() => isCut = true;

    static float Noise(float seed, float at) => Mathf.PerlinNoise(seed * 17.3f + at, seed * 5.1f) * 2f - 1f;

    public void Blink() => (blink, untilBlink) = (0f, UnityEngine.Random.Range(1.6f, 5.5f));

    public void Show(in GeraldPose p, float delta)
    {
        if (isCut) delta = Mathf.Max(delta, 1f / 60f);
        time += delta;
        alive = Mathf.MoveTowards(alive, p.IsStill ? 0f : 1f, delta * (p.IsStill ? 6f : 0.8f));
        Settle(p, delta);
        Turn(p, delta);
        Look(p, delta);
        Left.Show(p.Left, Joint(Left, p.Left.At), spine, p.Haste, delta, isCut);
        Right.Show(p.Right, Joint(Right, p.Right.At), spine, p.Haste, delta, isCut);
        lamp = Mathf.MoveTowards(lamp, p.Lamp, delta * 2.5f);
        Lamp.intensity = Bright * lamp * (0.86f + 0.14f * Mathf.PerlinNoise(time * 6f, 0f) + 0.05f * Mathf.PerlinNoise(time * 21f, 4f));
        isCut = false;
    }

    // One value to where it has to be, at once when nobody saw him before.
    float To(ref GeraldSpring spring, float wanted, float quick, float calm, float delta)
    {
        if (isCut) spring.Rest(wanted);
        return spring.Step(wanted, quick, calm, delta);
    }

    void Settle(in GeraldPose p, float delta)
    {
        float haste = p.Haste, fast = Mathf.Min(haste, 2.2f);
        // Now on the one half of his seat and then on the other.
        float side = To(ref weight, Mathf.PerlinNoise(time * 0.075f, 3.7f) > 0.5f ? 1f : -1f, 1.7f, 0.95f, delta) * alive * Build.Sways;
        Vector3 sits = p.Shift + new Vector3(side * 0.018f, 0f, 0f);
        if (isCut) shift.Rest(sits);
        shift.Step(sits, 4.2f * haste, 0.86f, delta);
        // The board hangs on two long ropes: it answers late and goes on for a while.
        Vector3 swings = new Vector3(Noise(1f, time * 0.21f) * 0.016f, 0f, Noise(2f, time * 0.17f) * 0.012f) * (alive * Build.Sways) - new Vector3(shift.Now.x, 0f, shift.Now.z) * 0.3f;
        if (isCut) board.Rest(swings);
        board.Step(swings, 1.95f, 0.22f, delta);
        Vector3 hang = new Vector3(board.Now.x, 0f, board.Now.z), hips = Build.Hips;
        Seat.localRotation = Quaternion.Euler(-hang.z / HangsAt * Mathf.Rad2Deg, 0f, hang.x / HangsAt * Mathf.Rad2Deg);
        Seat.localPosition = Vector3.up * (SeatAt.y + HangsAt) - Seat.localRotation * Vector3.up * (SeatAt.y + HangsAt) + Vector3.up * (hips.y - SeatAt.y);

        // In quickly, out slowly, and then nothing for a moment. No two alike.
        breath = Mathf.Repeat(breath + delta * 0.24f * p.Breath * (1f + 0.3f * Noise(3f, time * 0.3f)), 1f);
        float full = p.Breath <= 0.05f ? 0.5f : breath < 0.36f ? Mathf.SmoothStep(0f, 1f, breath / 0.36f) : 1f - Mathf.SmoothStep(0f, 1f, (breath - 0.36f) / 0.5f);
        full *= 0.75f + 0.25f * Noise(4f, time * 0.11f) + 0.25f * Mathf.Clamp01(p.Breath - 1f);
        float round = To(ref slump, p.Slump + 0.06f * Noise(5f, time * 0.23f) * alive, 3.2f * fast, 0.9f, delta);
        // Less than a third of a millimetre nobody sees, and it is the dearest thing he does.
        if (isCut || Mathf.Abs(full - shownBreath) > 0.02f || Mathf.Abs(round - shownSlump) > 0.012f) Shirt.Show(shownBreath = full, shownSlump = round);

        float forward = To(ref lean, p.Lean + (1.3f * Noise(6f, time * 0.33f) - 0.7f * full) * alive, 4.6f * haste, 0.82f, delta);
        float aside = To(ref roll, p.Roll - side * 2f + 1.1f * Noise(7f, time * 0.27f) * alive, 3.4f * fast, 0.8f, delta);
        // After the head, never before it.
        float around = To(ref turn, p.Turn + headYaw.Now * 0.24f + 1.6f * Noise(8f, time * 0.19f) * alive, 3.1f * fast, 0.85f, delta);
        spine = Quaternion.Euler(forward, around, aside);
        Body.localPosition = hips + shift.Now + hang;
        Body.localRotation = spine;
        Vector3 chest = Vector3.up * (ChestAt * Build.Tall);
        (Chest.localPosition, Chest.localRotation) = (Bent(chest), Quaternion.Euler(GeraldSpine.Turned(ChestAt) * shownSlump, 0f, 0f));
    }

    Vector3 Bent(Vector3 rest) => rest + GeraldSpine.Breath(rest, Build.Tall) * shownBreath + GeraldSpine.Slump(rest, Build.Tall) * shownSlump;

    // A shoulder goes along with a hand that reaches.
    Vector3 Joint(GeraldArm arm, Vector3 at)
    {
        (arm.Upper, arm.Lower, arm.Size) = (Build.Upper, Build.Lower, Build.Hand);
        Vector3 rest = Bent(Build.Shoulder(arm.Side)) + new Vector3(-arm.Side * 0.012f, 0.045f, 0.008f) * shoulders.Now, way = Quaternion.Inverse(spine) * (arm.Wrist - Body.localPosition) - rest;
        return rest + Vector3.ClampMagnitude(way, 0.6f) * 0.04f;
    }

    void Turn(in GeraldPose p, float delta)
    {
        float up = To(ref shoulders, p.Shoulders + 0.05f * Noise(9f, time * 0.4f) * alive, 7f * p.Haste, 0.75f, delta);
        Head.localScale = Vector3.one * Build.Head;
        Head.localPosition = Bent(Build.Neck) - new Vector3(0f, 0.016f, -0.012f) * up;
        // Where he looks, seen from between his eyes.
        Vector3 way = p.Looks - OfHead(Eyes);
        float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, down = -Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg;
        // A head is heavy: it starts slowly. Down it goes only so far, or his hat is all one sees; the rest is for his eyes.
        float quick = 7.4f * Mathf.Sqrt(p.Haste), starts = isCut ? 1f : 1f - Mathf.Exp(-11f * p.Haste * delta);
        yawTo += (Mathf.Clamp(yaw * p.Follows, -62f, 62f) - yawTo) * starts;
        upTo += (Mathf.Clamp(down * p.Follows * 0.8f, -36f, 17f) - upTo) * starts;
        float y = To(ref headYaw, yawTo + 1.8f * Noise(10f, time * 0.5f) * alive, quick, 0.86f, delta);
        float d = To(ref headUp, upTo + 1.3f * Noise(11f, time * 0.43f) * alive, quick * 0.9f, 0.88f, delta);
        float r = To(ref headRoll, weight.Now * 1.5f * alive + 2.2f * Noise(12f, time * 0.29f) * alive - headYaw.Now * 0.05f, 4f, 0.8f, delta);
        d += To(ref nod, p.Nod, 17f, 0.72f, delta);
        y += To(ref shake, p.Shake, 17f, 0.75f, delta);
        r += To(ref tilt, p.Tilt, 6f * p.Haste, 0.72f, delta);
        head = Quaternion.RotateTowards(spine, Quaternion.Euler(d, y, r), NeckTurns);
        Head.localRotation = Quaternion.Inverse(spine) * head;
        // Hair hangs, and comes after.
        float lagUp = To(ref beardUp, d, 8f, 0.32f, delta) - d, lagRoll = To(ref beardRoll, r, 8f, 0.32f, delta) - r, lagYaw = To(ref beardYaw, y, 9f, 0.4f, delta) - y;
        Vector3 seen = head.eulerAngles;
        Beard.localRotation = Quaternion.Inverse(head) * Quaternion.Euler(Mathf.DeltaAngle(0f, seen.x) * 0.3f + Mathf.Clamp(lagUp * 0.5f, -16f, 16f), seen.y + Mathf.Clamp(lagYaw * 0.35f, -12f, 12f), Mathf.DeltaAngle(0f, seen.z) * 0.3f + Mathf.Clamp(lagRoll * 0.6f, -12f, 12f));
        Hat.localPosition = HatRest + Vector3.up * To(ref hat, p.Hat, 9f, 0.7f, delta);
    }

    void Look(in GeraldPose p, float delta)
    {
        Vector3 way = Quaternion.Inverse(head) * (p.Looks - OfHead(Eyes));
        var wanted = new Vector2(Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -EyesTurn, EyesTurn), Mathf.Clamp(Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -EyesDown, EyesUp));
        if ((untilWander -= delta) <= 0f) (untilWander, wander) = (UnityEngine.Random.Range(0.3f, 2.1f), p.IsStill || p.IsStaring ? Vector2.zero : UnityEngine.Random.insideUnitCircle * 2.6f);
        wanted += wander;
        float far = Vector2.Distance(look, wanted);
        // Far jumps often take a blink with them.
        if ((p.Looks - looked).sqrMagnitude > 0.16f && far > 14f && !p.IsStaring && !p.IsStill && UnityEngine.Random.value < 0.6f) Blink();
        looked = p.Looks;
        isJumping = far > 3f || isJumping && far > 0.3f;
        look = isCut ? wanted : Vector2.MoveTowards(look, wanted, (isJumping ? 430f : 70f) * delta);

        blink += delta / BlinkLasts;
        if (blink >= 1f && isTwice) (blink, isTwice) = (0f, false);
        if (!p.IsStill && !p.IsStaring && (untilBlink -= delta) <= 0f)
        {
            Blink();
            isTwice = UnityEngine.Random.value < 0.16f;
        }
        // Shuts faster than it opens.
        float shut = blink >= 1f ? 0f : blink < 0.35f ? blink / 0.35f : 1f - Mathf.SmoothStep(0f, 1f, (blink - 0.35f) / 0.65f);
        float half = To(ref lids, p.Lids, 13f, 0.85f, delta), one = To(ref squint, p.Squint, 10f, 0.8f, delta), low = Mathf.Clamp01(-look.y / 60f);
        for (int i = 0; i < 2; i++)
        {
            // The left one goes its own way for as long as nothing holds it.
            float strays = i == 0 ? Build.Strays : 0f;
            Face.Eyes[i].localRotation = Quaternion.Euler(-look.y - strays * (0.5f + 0.4f * Noise(13f, time * 0.4f)), look.x - strays * (1f + 0.7f * Noise(14f, time * 0.31f)), 0f) * Face.EyeRest[i];
            float now = Mathf.Max(shut, Mathf.Clamp(half + low + (i == 0 ? one : -0.25f * one), -0.3f, 1f));
            Face.Lids[i].localRotation = Quaternion.SlerpUnclamped(Face.LidRest[i], Quaternion.Euler(78f, 0f, 0f), now);
        }
        To(ref brows, p.Brows, 11f, 0.75f, delta);
    }
}
