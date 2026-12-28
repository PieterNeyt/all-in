using System;
using UnityEngine;

// How the behind of Gerald moves: two legs that are too short, two cheeks that always come a moment later, a crown that does not stay straight and a box that never lies still on top.
// Its front is -z, so whoever runs after it sees the best side. Only what is seen and heard; where it is comes from BehindRun, and from Bags when somebody has it.
public class BehindLook : MonoBehaviour
{
    [Serializable]
    public struct Leg
    {
        public Transform Hip, Knee, Foot;
    }

    public const float Thigh = 0.082f, Shin = 0.074f, Sole = 0.03f;
    const float Toes = 0.082f, Heel = 0.034f;
    // Swings a second of the cheeks and of the crown, and how soon they come to rest.
    const float CheekBeat = 4.1f, CheekRests = 0.17f, CrownBeat = 2.7f, CrownRests = 0.22f, FurthestCheek = 0.05f;
    const float BoxFalls = 15f, BoxHighest = 0.16f, StepLong = 0.62f;
    const float Tau = Mathf.PI * 2f;

    // How high it is when it stands.
    const float OnFeet = 0.15f;

    // Rig goes up, down and over; Flesh is what gets squeezed. Both cheeks are bones of it.
    public Transform Rig, Flesh, CheekL, CheekR, Crown, Box;
    public Leg[] Legs;
    // Where the box is while it sits on the throne: before it on the cushion.
    public Vector3 Lap;

    // What one moment looks like, before everything that lags behind it.
    struct Pose
    {
        public float High, Pitch, Roll, Twist, Tall, Grown, Lapped, Slid, Apart;
        public Vector2 Hip, Knee, Foot;
        // The feet carry it. Otherwise it floats, sits or lies.
        public bool Stands;
    }

    Vector3 crownAt, boxAt, cheekLAt, cheekRAt, boxTilt, wasAt, wasSpeed, swing, swung;
    Vector3 cheekL, cheekR, speedL, speedR;
    Vector2 lean, leaning;
    float beat, boxUp, boxSpeed, squeeze = 1f, squeezing, untilRattle, untilSqueak, clock;
    int foot = -1, act = -1;
    bool isKnown;

    void Awake() => (crownAt, boxAt, cheekLAt, cheekRAt) = (Crown.localPosition, Box.localPosition, CheekL.localPosition, CheekR.localPosition);

    static float Bump(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);
    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    static float Shiver(float time, float seed) => Mathf.Sin(time * 47f + seed) * 0.6f + Mathf.Sin(time * 31f + seed * 2.3f) * 0.4f;

    // ---- What it does

    // On its way or on the throne. Since: seconds of this act; pace: metres a second; bend: degrees a second.
    public void Show(BehindAct what, int acts, float since, float pace, float bend, bool isTired, int slips, float delta)
    {
        clock += delta;
        if (act != acts) Begins(what);
        act = acts;
        Pose pose = what switch
        {
            BehindAct.Sits => Sits(),
            BehindAct.Leaps => Leaps(since / BehindRules.LeapTime),
            BehindAct.Climbs => Climbs(since / BehindRules.ClimbTime),
            BehindAct.Slips => SlipsAway(since / BehindRules.SlipTime, delta),
            BehindAct.Looks => isTired ? Pants() : LooksBack(since, slips),
            BehindAct.Shakes => Shakes(since),
            BehindAct.Lies => Lies(since),
            _ => Runs(pace, bend, isTired, delta),
        };
        if (what is not (BehindAct.Sits or BehindAct.Leaps or BehindAct.Climbs)) pose.Slid = Mathf.Lerp(0.35f, 1f, (slips + (isTired ? 1f : 0f)) / BehindRules.Escapes);
        Put(pose, delta);
    }

    // In somebody's arms, and after that wherever it was laid: jerk is that of PartLook, from 0 to 1.
    public void Tame(bool isCarried, float jerk, float side, float delta)
    {
        clock += delta;
        act = -1;
        float breath = Mathf.Sin(clock * 3.1f), kicks = isCarried ? 0.35f + jerk : jerk * 0.5f;
        var pose = new Pose { Tall = 1f + 0.018f * breath, Grown = 1f, Slid = 0.8f, Apart = isCarried ? 34f : 12f, Twist = side * 9f * jerk, Roll = side * 5f * jerk };
        // Bicycles in the air, or sits on the floor with its legs before it.
        for (int i = 0; i < 2; i++)
        {
            float turn = clock * (isCarried ? 9f : 6f) + i * Mathf.PI;
            pose.Hip[i] = (isCarried ? 62f : 84f) + 26f * kicks * Mathf.Sin(turn);
            pose.Knee[i] = (isCarried ? 28f : 8f) + 34f * kicks * (1f + Mathf.Cos(turn));
            pose.Foot[i] = 70f + 14f * Mathf.Sin(clock * 2.3f + i * 1.9f) * Mathf.Max(kicks, 0.3f);
        }
        if (isCarried && jerk > 0.4f) Squeak(0.35f, 1.4f);
        Put(pose, delta);
    }

    void Begins(BehindAct what)
    {
        foot = -1;
        if (act == -1) return;
        switch (what)
        {
            case BehindAct.Leaps:
                Say("Behind squeaks", 1f);
                squeezing = -5f;
                break;
            case BehindAct.Slips:
                Say("Behind slips", 0.9f);
                (squeezing, boxSpeed) = (6f, 1.7f);
                break;
            case BehindAct.Lies:
                Say("Behind squeaks", 0.9f);
                (squeezing, boxSpeed) = (-9f, 1.4f);
                break;
            // It is startled.
            case BehindAct.Runs:
                Squeak(0.6f, 0.4f);
                squeezing = 3f;
                break;
        }
    }

    Pose Sits()
    {
        // Settles itself every so often, first the one side and then the other.
        float shuffle = Mathf.Repeat(clock, 6.5f) - 5.2f, wiggle = Bump(shuffle / 1.1f) * Mathf.Sin(shuffle * 17f);
        return new Pose { Tall = 1f + 0.012f * Mathf.Sin(clock * 1.6f), Roll = 5f * wiggle, Twist = 3.5f * wiggle, Lapped = 1f, Apart = 6f };
    }

    Pose Leaps(float t)
    {
        // It makes itself flat, goes off as a cork, and the legs are only there when it is in the air already.
        float shut = Bump(t / 0.16f), legs = Mathf.Clamp01((t - 0.14f) / 0.22f), air = Bump((t - 0.12f) / 0.88f);
        var pose = new Pose { Tall = 1f - 0.38f * shut + 0.2f * Bump((t - 0.14f) / 0.4f), High = OnFeet * Ease(t), Grown = legs + 0.35f * Bump(legs), Lapped = 1f - Mathf.Clamp01((t - 0.1f) / 0.75f), Pitch = -16f * air, Roll = 10f * Mathf.Sin(t * 14f) * air, Apart = 22f * air + 4f };
        for (int i = 0; i < 2; i++)
        {
            float kick = t * 26f + i * Mathf.PI;
            (pose.Hip[i], pose.Knee[i], pose.Foot[i]) = (52f * Mathf.Sin(kick) * air, 42f + 34f * Mathf.Cos(kick) * air, 18f);
        }
        return pose;
    }

    Pose Climbs(float t)
    {
        float legs = 1f - Mathf.Clamp01((t - 0.62f) / 0.3f), air = Bump(t);
        var pose = new Pose { Tall = 1f + 0.16f * Bump(t / 0.5f) - 0.3f * Bump((t - 0.8f) / 0.35f), High = OnFeet * (1f - Ease(t)), Grown = legs, Lapped = Mathf.Clamp01((t - 0.3f) / 0.6f), Pitch = 14f * air, Apart = 12f * air + 5f };
        for (int i = 0; i < 2; i++) (pose.Hip[i], pose.Knee[i], pose.Foot[i]) = (40f * air, 75f * air, 10f);
        return pose;
    }

    // Squeezed thin out of two hands, and fat again before it lands. The legs do not wait for the floor.
    Pose SlipsAway(float t, float delta)
    {
        beat += delta * 4.4f;
        var pose = new Pose { Tall = 1f + 0.34f * Bump(t / 0.45f) - 0.16f * Bump((t - 0.4f) / 0.6f), Grown = 1f, High = OnFeet, Pitch = Mathf.Lerp(-20f, 12f, t), Roll = 16f * Mathf.Sin(t * 9f) * (1f - t), Apart = 14f };
        for (int i = 0; i < 2; i++)
        {
            float turn = (beat + i * 0.5f) * Tau;
            (pose.Hip[i], pose.Knee[i], pose.Foot[i]) = (62f * Mathf.Sin(turn), 48f + 38f * Mathf.Cos(turn), 12f);
        }
        return pose;
    }

    Pose Runs(float pace, float bend, bool isTired, float delta)
    {
        float fast = Mathf.Clamp01(pace / BehindRules.RunSpeed), steps = pace / Mathf.Lerp(0.34f, StepLong, fast);
        // Small steps first: it wants to be away before its feet have hold of the floor.
        if (pace > 0.1f) steps = Mathf.Max(steps, isTired ? 2.2f : 3.4f);
        beat += delta * steps / 2f;
        float swings = Mathf.Lerp(20f, 58f, fast), waddle = -Mathf.Cos(beat * Tau), hop = Mathf.Abs(Mathf.Sin(beat * Tau));
        var pose = new Pose
        {
            Stands = true, Grown = 1f, Apart = isTired ? 13f : 7f,
            High = Mathf.Lerp(0.004f, 0.045f, fast) * hop,
            Tall = 1f + Mathf.Lerp(0.02f, 0.07f, fast) * (hop - 0.5f) + (isTired ? 0.05f * Mathf.Sin(clock * 11f) : 0f),
            // Leans to where it goes and into a bend, and waddles over whichever foot is down.
            Pitch = Mathf.Lerp(3f, 17f, fast) + (isTired ? 9f : 0f),
            Roll = waddle * Mathf.Lerp(isTired ? 15f : 10f, 7f, fast) + Mathf.Clamp(bend * 0.045f, -20f, 20f) * fast,
            Twist = waddle * Mathf.Lerp(8f, 13f, fast),
        };
        for (int i = 0; i < 2; i++)
        {
            float turn = (beat + i * 0.5f) * Tau, up = Mathf.Max(0f, Mathf.Cos(turn));
            (pose.Hip[i], pose.Knee[i], pose.Foot[i]) = (swings * Mathf.Sin(turn) + 8f, 12f + Mathf.Lerp(30f, 72f, fast) * up, -22f * up * fast + 20f * Mathf.Max(0f, Mathf.Sin(turn)) * fast);
        }
        int down = (int)Mathf.Repeat(Mathf.Floor(beat * 2f + 0.34f), 2f);
        if (down != foot && pace > 0.1f)
        {
            // What it comes down on shakes the cheek above it.
            float hard = Mathf.Lerp(0.35f, 1f, fast);
            if (foot >= 0) Mixer.Here.Play("Behind slaps", transform.position, 0.22f + 0.36f * hard);
            if (down == 1) speedL.y -= 0.42f * hard;
            else speedR.y -= 0.42f * hard;
            squeezing -= 0.5f * hard;
            foot = down;
        }
        if (isTired) Pant();
        else Squeak(0.4f, UnityEngine.Random.Range(0.7f, 1.6f));
        return pose;
    }

    // It has no face, so all of it turns, up on its toes: once over the one side, once over the other, and then it sees you.
    static Pose LooksBack(float since, int slips)
    {
        float first = Ease(since / 0.22f) * (1f - Ease((since - 0.78f) / 0.2f)), second = Ease((since - 0.86f) / 0.24f), side = (slips & 1) == 0 ? 1f : -1f, brakes = Bump(since / 0.34f);
        float turned = side * (first - second), listens = Bump((since - 0.3f) / 0.4f) + Bump((since - 1.15f) / 0.5f), taps = Mathf.Max(0f, Mathf.Sin(since * 26f)) * Bump((since - 1.05f) / 0.6f);
        var pose = new Pose { Stands = true, Grown = 1f, Tall = 1f + 0.07f * listens - 0.12f * brakes, Pitch = -20f * brakes - 4f * listens, Twist = 58f * turned, Roll = -9f * turned, Apart = 9f + 6f * brakes };
        for (int i = 0; i < 2; i++) (pose.Hip[i], pose.Knee[i], pose.Foot[i]) = (6f + 26f * brakes + (i == 0 ? 5f : -5f) * turned, 12f + 10f * brakes, -10f * listens + (i == (side > 0f ? 0 : 1) ? 20f * taps : 0f));
        return pose;
    }

    // Nowhere to go: pressed small, knees together, from one foot to the other.
    Pose Shakes(float since)
    {
        float afraid = Ease(since / 0.3f), dance = Mathf.Sin(since * 19f);
        var pose = new Pose { Stands = true, Grown = 1f, Tall = 1f - 0.1f * afraid + 0.012f * Shiver(clock, 0f), Pitch = -7f * afraid + 1.6f * Shiver(clock, 1f), Roll = 6f * dance * afraid, Twist = 5f * Mathf.Sin(since * 7f) + 2f * Shiver(clock, 2f), Apart = -9f * afraid };
        for (int i = 0; i < 2; i++)
        {
            float up = Mathf.Max(0f, i == 0 ? dance : -dance);
            (pose.Hip[i], pose.Knee[i], pose.Foot[i]) = (16f + 22f * up, 34f + 40f * up, 0f);
        }
        if (Mathf.Abs(dance) > 0.97f) Rattle(0.3f);
        Squeak(0.45f, 0.55f);
        return pose;
    }

    // Can hardly stand. All of it goes up and down with the breath.
    Pose Pants()
    {
        float breath = Mathf.Sin(clock * 11f);
        var pose = new Pose { Stands = true, Grown = 1f, Tall = 0.95f + 0.075f * breath, Pitch = 20f + 3f * breath, Roll = 5f * Mathf.Sin(clock * 1.9f), Apart = 17f };
        for (int i = 0; i < 2; i++) (pose.Hip[i], pose.Knee[i], pose.Foot[i]) = (20f, 40f + 5f * breath, 0f);
        Pant();
        return pose;
    }

    // Knocked over, flat on its front, with two feet that have not noticed yet.
    static Pose Lies(float since)
    {
        float over = Ease(since / 0.16f) * (1f - Ease((since - BehindRules.LiesFor + 0.35f) / 0.3f)), still = Mathf.Exp(-since * 0.7f);
        var pose = new Pose { Grown = 1f, Tall = 1f - 0.24f * over * (1f - 0.4f * Mathf.Sin(since * 14f) * Mathf.Exp(-since * 3f)), Pitch = 80f * over, High = Mathf.Lerp(OnFeet, 0.1f, over), Roll = 8f * Mathf.Sin(since * 5f) * still, Apart = 16f };
        for (int i = 0; i < 2; i++)
        {
            float turn = since * 15f + i * Mathf.PI;
            (pose.Hip[i], pose.Knee[i], pose.Foot[i]) = (-20f + 38f * Mathf.Sin(turn) * still, 30f + 30f * Mathf.Cos(turn) * still, -60f);
        }
        return pose;
    }

    // ---- Everything on its place, and what comes a moment later

    // How far below the hip the lowest side of that foot is.
    static float Reach(Pose pose, int i)
    {
        float upper = pose.Hip[i] * Mathf.Deg2Rad, lower = upper - pose.Knee[i] * Mathf.Deg2Rad, flat = pose.Foot[i] * Mathf.Deg2Rad, sole = Sole * Mathf.Cos(flat);
        return pose.Grown * (Thigh * Mathf.Cos(upper) + Shin * Mathf.Cos(lower) + sole + Mathf.Max(-Toes * Mathf.Sin(flat), Heel * Mathf.Sin(flat)));
    }

    void Put(Pose pose, float delta)
    {
        // The whole of it gives a little under every blow, as a spring.
        int steps = Mathf.Max(1, Mathf.CeilToInt(delta / 0.008f));
        float part = delta / steps;
        for (int i = 0; i < steps; i++)
        {
            squeezing += ((1f - squeeze) * 900f - squeezing * 14f) * part;
            squeeze = Mathf.Clamp(squeeze + squeezing * part, 0.6f, 1.45f);
        }
        float tall = Mathf.Clamp(pose.Tall * squeeze, 0.55f, 1.5f), wide = 1f / Mathf.Sqrt(tall), stands = 0f;
        if (pose.Stands) for (int i = 0; i < 2; i++) stands = Mathf.Max(stands, Reach(pose, i) - Legs[i].Hip.localPosition.y);
        Rig.localPosition = Vector3.up * (pose.High + stands);
        // Forward is -z.
        Rig.localRotation = Quaternion.Euler(0f, pose.Twist * 0.3f, 0f) * Quaternion.Euler(-pose.Pitch * 0.35f, 0f, pose.Roll * 0.4f);
        Flesh.localRotation = Quaternion.Euler(-pose.Pitch * 0.65f, pose.Twist * 0.7f, pose.Roll * 0.6f);
        Flesh.localScale = new Vector3(wide, tall, wide);

        bool hasLegs = pose.Grown > 0.04f;
        for (int i = 0; i < 2; i++)
        {
            Leg leg = Legs[i];
            leg.Hip.localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? -1f : 1f) * pose.Apart) * Quaternion.Euler(pose.Hip[i], 0f, 0f);
            leg.Knee.localRotation = Quaternion.Euler(-pose.Knee[i], 0f, 0f);
            // Level by itself, and then as far as it is asked.
            leg.Foot.localRotation = Quaternion.Euler(pose.Knee[i] - pose.Hip[i] + pose.Pitch * 0.35f + pose.Foot[i], 0f, 0f);
            leg.Hip.localScale = Vector3.one * Mathf.Max(0.05f, pose.Grown);
            if (leg.Hip.gameObject.activeSelf != hasLegs) leg.Hip.gameObject.SetActive(hasLegs);
        }
        Lag(delta, pose);
    }

    void Lag(float delta, Pose pose)
    {
        Vector3 at = Flesh.TransformPoint(new Vector3(0f, 0.15f, 0f));
        // It came here from somewhere else: nothing swings.
        if (!isKnown || (at - wasAt).magnitude > 1.2f) (wasAt, wasSpeed, isKnown) = (at, Vector3.zero, true);
        Vector3 speed = (at - wasAt) / delta, push = Vector3.ClampMagnitude((speed - wasSpeed) / delta, 45f);
        (wasAt, wasSpeed) = (at, speed);
        swing = Vector3.SmoothDamp(swing, push, ref swung, 0.03f, float.PositiveInfinity, delta);
        Vector3 own = Flesh.InverseTransformDirection(swing);

        int steps = Mathf.Max(1, Mathf.CeilToInt(delta / 0.008f));
        float part = delta / steps, beats = CrownBeat * Tau;
        for (int i = 0; i < steps; i++)
        {
            Follow(ref cheekL, ref speedL, -own * 0.85f, part);
            Follow(ref cheekR, ref speedR, -own * 0.85f, part);
            // They lean against each other: what one gives, the other gets.
            Vector3 shared = (speedL - speedR) * (1.6f * part);
            (speedL, speedR) = (speedL - shared, speedR + shared);
            leaning += (-beats * beats * lean - 2f * CrownRests * beats * leaning + new Vector2(own.z, -own.x) * 95f) * part;
            lean = Vector2.ClampMagnitude(lean + leaning * part, 24f);
        }
        Cheek(CheekL, cheekLAt, cheekL, -1f);
        Cheek(CheekR, cheekRAt, cheekR, 1f);

        // Down over the one hip: further the longer it has run.
        Crown.SetLocalPositionAndRotation(crownAt + new Vector3(0.022f, -0.012f, 0.012f) * pose.Slid, Quaternion.Euler(lean.x * 0.6f + 8f * pose.Slid, 14f * pose.Slid, lean.y - 15f * pose.Slid));
        Bounce(delta, own, pose.Lapped);
    }

    static void Follow(ref Vector3 off, ref Vector3 speed, Vector3 push, float part)
    {
        const float beats = CheekBeat * Tau;
        speed += (push - beats * beats * off - 2f * CheekRests * beats * speed) * part;
        off = Vector3.ClampMagnitude(off + speed * part, FurthestCheek);
    }

    // It hangs from the side of the hip, so it also turns, and what goes down gets longer.
    static void Cheek(Transform cheek, Vector3 rest, Vector3 off, float side)
    {
        cheek.SetLocalPositionAndRotation(rest + off, Quaternion.Euler(off.y * 260f, off.x * 150f, side * off.y * 170f - off.x * 200f));
        float longer = 1f - off.y * 2.4f;
        cheek.localScale = new Vector3(1f / Mathf.Sqrt(longer), longer, 1f + off.z * 2f);
    }

    // The box lies loose in the crown: the floor below it drops away, it hangs in the air, and comes down.
    void Bounce(float delta, Vector3 own, float lapped)
    {
        boxSpeed += (-Mathf.Clamp(own.y, -40f, 40f) * 0.8f - BoxFalls) * delta;
        boxUp = Mathf.Min(boxUp + boxSpeed * delta, BoxHighest);
        if (boxUp >= BoxHighest) boxSpeed = Mathf.Min(0f, boxSpeed);
        if (boxUp <= 0f)
        {
            float hard = -boxSpeed;
            (boxUp, boxSpeed) = (0f, hard > 0.5f ? hard * 0.36f : 0f);
            if (hard > 0.55f)
            {
                boxTilt = Vector3.ClampMagnitude(boxTilt + new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(-1f, 1f)) * (hard * 7f), 15f);
                if (lapped <= 0f) Rattle(Mathf.Clamp(hard * 0.3f, 0.12f, 0.6f));
            }
        }
        boxTilt = Vector3.Lerp(boxTilt, Vector3.zero, 1f - Mathf.Exp(-(boxUp > 0f ? 1f : 5f) * delta));
        untilRattle -= delta;

        Vector3 top = Crown.localPosition + Crown.localRotation * (boxAt - crownAt) + Vector3.up * boxUp;
        Quaternion turn = Crown.localRotation * Quaternion.Euler(boxTilt);
        if (lapped <= 0f)
        {
            Box.SetLocalPositionAndRotation(top, turn);
            return;
        }
        // Once around its own long side on the way from the one place to the other.
        Box.SetLocalPositionAndRotation(Vector3.Lerp(top, Lap, lapped) + new Vector3(0f, 0.3f, 0.1f) * Bump(lapped), Quaternion.Slerp(turn, Quaternion.Euler(0f, -9f, 0f), lapped) * Quaternion.Euler(-360f * (1f - lapped), 0f, 0f));
    }

    // ---- Sounds

    void Say(string name, float loudness) => Mixer.Here.Play(name, transform.position + Vector3.up * 0.3f, loudness);

    void Rattle(float loudness)
    {
        if (untilRattle > 0f) return;
        untilRattle = 0.13f;
        Say("Box rattles", loudness);
    }

    void Squeak(float loudness, float again)
    {
        if (clock < untilSqueak) return;
        untilSqueak = clock + again;
        Say("Behind squeaks", loudness);
    }

    void Pant()
    {
        if (clock < untilSqueak) return;
        untilSqueak = clock + Tau / 11f * 2f;
        Say("Behind pants", 0.5f);
    }
}
