using System;
using UnityEngine;

// How he stands, walks and runs. At first like the host, a little too even; the closer the hour the more his body lurches while his head stays where it is. In the end he runs on his arms.
public class DemonGait
{
    // From which danger he drops on his arms to hunt.
    public const float OnArms = 0.93f;
    const float Sole = 0.085f, Wrist = 0.1f, LeastPace = 0.15f, TwitchEnds = 9f;

    class Paw
    {
        public Vector3 At, From;
        public float Through = 1f, Time;
        public bool IsUp => Through < 1f;
    }

    readonly Walker walker;
    readonly Paw[] feet = { new Paw(), new Paw() }, hands = { new Paw(), new Paw() };
    System.Random chance;
    Vector3 going, twitch;
    Quaternion head;
    float clock, low, untilTwitch, tilt, wantedTilt, untilTilt, breath, reach;
    bool isPlaced;

    // A foot or a hand comes down here.
    public event Action<Vector3> Lands;

    public DemonGait(Walker walker, int seed) => (this.walker, chance) = (walker, new System.Random(seed));

    public float Breath => breath;

    static float Side(int i) => i == 0 ? -1f : 1f;
    float Between(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
    static float Long(Walker.Limb limb) => limb.Lower.localPosition.magnitude + limb.End.localPosition.magnitude;

    // Somebody who is put elsewhere does not walk there.
    public void Forget() => isPlaced = false;

    public void Show(float delta, float danger, Vector3 speed, Vector3 lookAt, HunterMood mood)
    {
        Vector3 place = walker.transform.position;
        Quaternion heading = Quaternion.Euler(0f, walker.transform.eulerAngles.y, 0f);
        float leg = Long(walker.Legs[0]), arm = Long(walker.Arms[0]);
        going = Vector3.Lerp(going, new Vector3(speed.x, 0f, speed.z), 1f - Mathf.Exp(-12f * delta));
        float pace = going.magnitude, wild = Mathf.SmoothStep(0f, 1f, (danger - 0.25f) / 0.75f);
        bool isHunting = mood == HunterMood.Hunts;
        low = Mathf.MoveTowards(low, isHunting && danger >= OnArms && pace > 2f ? 1f : 0f, delta * 3.5f);
        reach = Mathf.MoveTowards(reach, isHunting && danger < OnArms && pace > 1f ? 1f : 0f, delta * 2.5f);
        float four = Mathf.SmoothStep(0f, 1f, low);
        if (!isPlaced) Begin(place, heading);

        Step(delta, place, heading, pace, leg, four);
        Twitch(delta, wild, mood);
        breath += delta / Mathf.Lerp(4.6f, isHunting ? 0.9f : 2.1f, danger);

        float wave = clock * 2f * Mathf.PI, moving = Mathf.Clamp01(pace / 0.8f), lurch = Mathf.Sin(wave);
        // He falls into every second step and catches himself late.
        float heavy = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(wave + 0.6f)), 3f);
        Quaternion upright = Quaternion.Euler(Mathf.Lerp(2f, 17f, wild) + Mathf.Min(16f, pace * 3.2f) + heavy * 13f * wild * moving + twitch.x, (lurch * Mathf.Lerp(4f, 9f, wild) * moving) + twitch.y, lurch * Mathf.Lerp(1.5f, 10f, wild) * moving + twitch.z);
        Quaternion fallen = Quaternion.Euler(71f + 13f * Mathf.Sin(wave), 0f, 5f * Mathf.Sin(wave + 1f));
        float down = Mathf.Lerp(0.03f + 0.09f * wild + heavy * 0.06f * wild * moving, leg * 0.32f - 0.12f * Mathf.Cos(wave), four);
        walker.Stand(place, heading, feet[0].At, feet[1].At, Quaternion.Slerp(upright, fallen, four), -down);
        for (int i = 0; i < 2; i++) if (feet[i].IsUp) walker.Legs[i].End.rotation *= Quaternion.Euler(Mathf.Sin(feet[i].Through * Mathf.PI) * Mathf.Lerp(24f, 50f, four), 0f, 0f);

        Look(delta, heading, lookAt, wild, moving, mood);
        for (int i = 0; i < 2; i++) Hand(i, heading, place, arm, wave, moving, wild, danger, four, mood);
    }

    void Begin(Vector3 place, Quaternion heading)
    {
        for (int i = 0; i < 2; i++)
        {
            (feet[i].At, feet[i].Through) = (Ground(place + heading * new Vector3(walker.Apart(i), 0f, 0f)), 1f);
            (hands[i].At, hands[i].Through) = (Ground(place + heading * new Vector3(Side(i) * 0.3f, 0f, 0.7f)), 1f);
        }
        (head, going, low) = (heading, Vector3.zero, 0f);
        isPlaced = true;
    }

    static Vector3 Ground(Vector3 at) => Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point : at;

    // What stands stays where it stands, until it is lifted.
    void Step(float delta, Vector3 place, Quaternion heading, float pace, float leg, float four)
    {
        float stride = Mathf.Lerp(leg * Mathf.Lerp(1.15f, 2.7f, Mathf.InverseLerp(0.8f, 4.3f, pace)), 3.3f, four), floor = Mathf.Lerp(Mathf.Lerp(0.62f, 0.36f, Mathf.InverseLerp(0.8f, 4.3f, pace)), 0.34f, four);
        bool isGoing = pace > LeastPace;
        Vector3 ahead = isGoing ? going / pace : Vector3.zero;
        float before = clock;
        if (isGoing) clock += pace / stride * delta;
        for (int k = 0; k < 4; k++)
        {
            bool isFoot = k < 2;
            int i = k % 2;
            if (!isFoot && four <= 0f) break;
            Paw paw = isFoot ? feet[i] : hands[i];
            // On two legs left and right; on four first both hands, then both feet.
            float offset = isFoot ? Mathf.Lerp(i * 0.5f, 0.5f + i * 0.13f, four) : i * 0.16f, time = isGoing ? (1f - floor) * stride / pace : 0.32f;
            Vector3 home = place + heading * new Vector3(isFoot ? walker.Apart(i) * Mathf.Lerp(1f, 1.25f, four) : Side(i) * 0.27f, 0f, isFoot ? Mathf.Lerp(0f, -0.12f, four) : 0.72f);
            if (!paw.IsUp && (isGoing ? Mathf.Floor(clock + offset) > Mathf.Floor(before + offset) || (paw.At - home).magnitude > stride * 0.75f : (paw.At - home).magnitude > 0.16f && !(isFoot ? feet : hands)[1 - i].IsUp))
                (paw.From, paw.Through, paw.Time) = (paw.At, 0f, Mathf.Min(time, 0.7f));
            if (!paw.IsUp) continue;
            paw.Through = Mathf.Min(1f, paw.Through + delta / paw.Time);
            Vector3 to = Ground(home + going * ((1f - paw.Through) * paw.Time) + ahead * (floor * stride / 2f));
            float t = paw.Through;
            paw.At = Vector3.Lerp(paw.From, to, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * (Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI) * Mathf.Lerp(0.09f, 0.3f, four));
            if (t < 1f) continue;
            paw.At = to;
            Lands?.Invoke(to);
        }
    }

    // Something in him pulls the wrong string.
    void Twitch(float delta, float wild, HunterMood mood)
    {
        twitch = Vector3.Lerp(twitch, Vector3.zero, 1f - Mathf.Exp(-TwitchEnds * delta));
        untilTwitch -= delta;
        if (untilTwitch > 0f) return;
        // Whoever waits for you does not move at all.
        float much = mood == HunterMood.Waits || mood == HunterMood.Stares ? 0f : wild;
        twitch += new Vector3(Between(-5f, 9f), Between(-16f, 16f), Between(-11f, 11f)) * much;
        untilTwitch = Between(0.12f, Mathf.Lerp(3f, 0.9f, wild));
    }

    // His head does not take part: it stays level and looks where he wants to go.
    void Look(float delta, Quaternion heading, Vector3 lookAt, float wild, float moving, HunterMood mood)
    {
        untilTilt -= delta;
        if (untilTilt <= 0f)
        {
            bool isAskew = moving < 0.3f || mood == HunterMood.Listens || mood == HunterMood.Searches;
            (wantedTilt, untilTilt) = (isAskew ? Between(-1f, 1f) * Mathf.Lerp(10f, 38f, wild) : 0f, Between(0.8f, 3.2f));
        }
        tilt = Mathf.MoveTowards(tilt, wantedTilt, delta * Mathf.Lerp(30f, 420f, wild));
        Vector3 way = Quaternion.Inverse(heading) * (lookAt - walker.Head.position);
        float aside = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -80f, 80f), up = Mathf.Clamp(Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -45f, 40f);
        head = Quaternion.RotateTowards(head, heading * Quaternion.Euler(-up, aside, 0f), delta * Mathf.Lerp(160f, 540f, wild));
        walker.Head.rotation = head * Quaternion.Euler(0f, 0f, tilt);
    }

    void Hand(int i, Quaternion heading, Vector3 place, float arm, float wave, float moving, float wild, float danger, float four, HunterMood mood)
    {
        Walker.Limb limb = walker.Arms[i];
        Vector3 shoulder = limb.Upper.position;
        float side = Side(i), swing = Mathf.Sin(wave + i * Mathf.PI) * moving;
        // The longer the arms the more they hang before him, with open hands.
        Vector3 hanging = shoulder + heading * new Vector3(side * Mathf.Lerp(0.05f, 0.12f, wild), -arm * Mathf.Lerp(0.95f, 0.9f, wild), Mathf.Lerp(0.02f, 0.16f, wild) + swing * arm * Mathf.Lerp(0.3f, 0.16f, wild));
        Vector3 reaching = shoulder + heading * new Vector3(side * -0.04f, (i == 0 ? -0.12f : 0.06f) + 0.05f * Mathf.Sin(wave * 2f + i), arm * 0.86f);
        Vector3 at = Vector3.Lerp(hanging, reaching, Mathf.SmoothStep(0f, 1f, reach));
        Quaternion turn = heading * Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(-4f, -24f, wild), -72f, reach), side * Mathf.Lerp(-12f, -30f, wild), side * 8f * wild);
        if (mood == HunterMood.Drags && i == 1)
        {
            // What he has comes along behind him.
            at = place + heading * new Vector3(0.24f, 0.62f, -0.5f);
            turn = heading * Quaternion.Euler(38f, 0f, 0f);
        }
        // On the ball of the hand, with the fingers forward.
        Vector3 planted = hands[i].At + Vector3.up * Wrist;
        at = Vector3.Lerp(at, planted, four);
        limb.Reach(at, heading * new Vector3(side * Mathf.Lerp(0.5f, 1f, four), 0f, -1f), heading * Vector3.forward);
        limb.End.rotation = Quaternion.Slerp(turn, heading * Quaternion.Euler(-82f, side * 12f, 0f), four);
    }
}
