using System;
using UnityEngine;

// How he stands, walks and runs. The host walks a little too slowly, too evenly and with still arms; halfway the night one leg no longer does what the other does; at the end he runs on his arms.
// What stands on the floor stays there until it is lifted, at any speed.
public class DemonGait
{
    // From which danger he drops on his arms to hunt.
    public const float OnArms = 0.93f;
    const float Sole = 0.085f, LeastPace = 0.15f, TwitchEnds = 8f, TwitchBegins = 22f;
    // How high the heel gets before a foot leaves, how far a foot turns on the floor before it is put down again, and the longest a paw is in the air.
    const float HeelUp = 48f, TurnsMost = 34f, LongestStep = 0.56f, Settled = 0.7f;

    // The points of his toes and of his claws, from the ankle and from the wrist: on those he turns when he leaves the floor. And how a foot lies when toes and heel both touch.
    static readonly Vector3 HostToes = new Vector3(0f, -0.066f, 0.168f), Toes = new Vector3(0f, -0.076f, 0.255f), Claws = new Vector3(0f, -0.291f, -0.093f);
    const float HostLies = 14f, FootLies = 7.5f, ClawsAhead = 0.235f;

    class Paw
    {
        public Vector3 At, From, To;
        public float Through = 1f, Turn, TurnFrom, Pitch, PitchFrom;
        // Leaves the floor when the clock is here.
        public float Leaves;
        public bool IsUp => Through < 1f;
    }

    readonly Walker walker;
    readonly Paw[] feet = { new Paw(), new Paw() }, hands = { new Paw(), new Paw() };
    System.Random chance;
    Vector3 going, twitch, pulled, toes;
    Quaternion head;
    // From 0 to 1: how far he has turned round to whoever he drags.
    float round;
    float lies, clock, low, untilTwitch, tilt, wantedTilt, untilTilt, breath, reach, rhythm = 1f, turned, turning, steep;
    bool isPlaced, wasGoing;

    // A foot or a hand comes down here.
    public event Action<Vector3> Lands;

    public DemonGait(Walker walker, int seed) => (this.walker, chance) = (walker, new System.Random(seed));

    public float Breath => breath;
    // The ankle of whoever he drags.
    public Vector3 Held;

    static float Side(int i) => i == 0 ? -1f : 1f;
    float Between(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
    static float Long(Walker.Limb limb) => limb.Lower.localPosition.magnitude + limb.End.localPosition.magnitude;

    // Somebody who is put elsewhere does not walk there.
    public void Forget() => isPlaced = false;

    public void Show(float delta, float danger, Vector3 speed, Vector3 lookAt, HunterMood mood)
    {
        Vector3 place = walker.transform.position;
        float ahead = walker.transform.eulerAngles.y;
        Quaternion heading = Quaternion.Euler(0f, ahead, 0f);
        float leg = Long(walker.Legs[0]), arm = Long(walker.Arms[0]);
        // The shoe becomes a foot with claws, longest at the end.
        (toes, lies) = (Vector3.Lerp(HostToes, Toes, danger * danger), Mathf.Lerp(HostLies, FootLies, danger * danger));
        if (!isPlaced) Begin(place, heading, ahead);
        going = Vector3.Lerp(going, new Vector3(speed.x, 0f, speed.z), 1f - Mathf.Exp(-12f * delta));
        if (delta > 0f) turning = Mathf.Lerp(turning, Mathf.DeltaAngle(turned, ahead) / delta, 1f - Mathf.Exp(-12f * delta));
        turned = ahead;
        steep = Mathf.Lerp(steep, Mathf.Clamp01(Mathf.Abs(speed.y) / Mathf.Max(going.magnitude, 0.5f) / 0.57f), 1f - Mathf.Exp(-6f * delta));
        float pace = going.magnitude, wild = Mathf.SmoothStep(0f, 1f, (danger - 0.25f) / 0.75f);
        // One leg that does not want to: worst just before he is whole.
        float limp = Mathf.SmoothStep(0f, 1f, (danger - 0.3f) / 0.4f) * Mathf.Lerp(1f, 0.45f, (danger - 0.85f) / 0.15f);
        bool isHunting = mood == HunterMood.Hunts;
        low = Mathf.MoveTowards(low, isHunting && danger >= OnArms && pace > 2f ? 1f : 0f, delta * 3.5f);
        reach = Mathf.MoveTowards(reach, isHunting && danger < OnArms && pace > 1f ? Mathf.SmoothStep(0f, 1f, (danger - 0.3f) / 0.2f) : 0f, delta * 2.5f);
        float four = Mathf.SmoothStep(0f, 1f, low);

        Step(delta, place, heading, ahead, pace, leg, arm, four, wild, limp);
        Twitch(delta, wild, mood);
        breath += delta / Mathf.Lerp(4.6f, isHunting ? 0.9f : 2.1f, danger);

        float wave = clock * 2f * Mathf.PI, moving = Mathf.Clamp01(pace / 0.8f), lurch = Mathf.Sin(wave);
        // He falls onto the leg that still works.
        float heavy = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(wave + 0.6f)), 3f) * limp * moving;
        Quaternion upright = Quaternion.Euler(Mathf.Lerp(1f, 17f, wild) + Mathf.Min(16f, pace * 3.2f) * Mathf.Lerp(0.25f, 1f, wild) + heavy * 13f + twitch.x, lurch * Mathf.Lerp(2f, 9f, wild) * moving + twitch.y, lurch * Mathf.Lerp(0.6f, 8f, wild) * moving + heavy * 5f + twitch.z);
        // Upright and half round, otherwise his own back hides his face.
        round = Mathf.MoveTowards(round, mood == HunterMood.Drags && Vector3.Dot(lookAt - place, heading * Vector3.forward) < 0f ? 1f : 0f, delta * 2.5f);
        upright = Quaternion.Slerp(upright, Quaternion.Euler(-6f, 62f, 0f), Mathf.SmoothStep(0f, 1f, round));
        // His back folds when the feet come under him and stretches when they push off.
        Quaternion fallen = Quaternion.Euler(74f - 10f * Mathf.Cos(wave), 0f, 5f * Mathf.Sin(wave + 1f));
        float down = Mathf.Lerp(0.03f + 0.09f * wild + heavy * 0.06f, leg * 0.33f + 0.05f * Mathf.Cos(2f * wave - 1.2f), four);
        walker.Stand(place, heading, At(feet[0], toes, toes.z) - Vector3.up * Sole, At(feet[1], toes, toes.z) - Vector3.up * Sole, Quaternion.Slerp(upright, fallen, four), -down);
        for (int i = 0; i < 2; i++)
        {
            // Without this a thigh that comes level turns half round in one frame.
            Gait.Hinge(walker.Legs[i], heading * Vector3.right);
            walker.Legs[i].End.rotation = Quaternion.Euler(feet[i].Pitch, feet[i].Turn, 0f);
        }

        Look(delta, heading, lookAt, wild, moving, mood);
        for (int i = 0; i < 2; i++) Hand(i, heading, place, arm, wave, moving, wild, limp, four, mood);
    }

    void Begin(Vector3 place, Quaternion heading, float ahead)
    {
        for (int i = 0; i < 2; i++)
        {
            (feet[i].At, feet[i].Through, feet[i].Turn, feet[i].Pitch) = (Ground(place + heading * new Vector3(walker.Apart(i), 0f, 0f)), 1f, ahead + Side(i) * 7f, lies);
        }
        (head, going, low, turned, turning, steep) = (heading, Vector3.zero, 0f, ahead, 0f, 0f);
        (isPlaced, wasGoing) = (true, false);
    }

    static Vector3 Ground(Vector3 at) => Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point : at;

    // Where the ankle or the wrist is when the tip stays on its place on the floor.
    static Vector3 At(Paw paw, Vector3 tip, float tipAhead) => paw.At + Quaternion.Euler(0f, paw.Turn, 0f) * (Vector3.forward * tipAhead - Quaternion.Euler(paw.Pitch, 0f, 0f) * tip);

    // What stands stays where it stands, until it is lifted. A paw is on the floor over as many metres as it can reach, so the faster he goes the longer he is in the air.
    void Step(float delta, Vector3 place, Quaternion heading, float ahead, float pace, float leg, float arm, float four, float wild, float limp)
    {
        bool isGoing = pace > LeastPace, starts = isGoing && !wasGoing;
        wasGoing = isGoing;
        // The first step comes at once.
        if (starts) clock = Mathf.Floor(clock) + 0.999f;
        Vector3 way = isGoing ? going / pace : Vector3.zero;
        // On stairs smaller steps, otherwise his knees come through his chin.
        float shorter = Mathf.Lerp(1f, 0.6f, steep);
        // Of everything on legs, from a mouse to a horse: the step grows with the speed like this (Alexander). The host takes them too long.
        float stride = 2.3f * leg * Mathf.Pow(Mathf.Max(pace, 0.3f) * Mathf.Max(pace, 0.3f) / (9.81f * leg), 0.3f) * Mathf.Lerp(1.2f, 1f, wild) * rhythm * shorter;
        float before = clock;
        if (isGoing) clock += pace / stride * delta;
        if (Mathf.Floor(clock) > Mathf.Floor(before)) rhythm = Mathf.Lerp(1f, Between(0.78f, 1.2f), limp * (1f - four));
        for (int k = 0; k < 4; k++)
        {
            bool isFoot = k < 2;
            int i = k % 2;
            Paw paw = isFoot ? feet[i] : hands[i];
            // On two legs left and right, and the bad leg is late; on four first both hands, then both feet.
            float phase = clock + (isFoot ? Mathf.Lerp(i * (0.5f + 0.09f * limp), 0.5f + i * 0.13f, four) : i * 0.16f);
            if (!isFoot && four <= 0f)
            {
                paw.Leaves = Mathf.Ceil(phase + 0.7f);
                continue;
            }
            float span = isFoot ? leg * Mathf.Lerp(0.98f, 0.95f, four) : arm * 0.8f;
            span *= shorter;
            float air = isGoing ? Mathf.Clamp(1f - span / stride, 0.36f, 0.8f) * stride / pace : LongestStep;
            float longest = Mathf.Min(LongestStep, Mathf.Lerp(LongestStep, 0.24f, Mathf.Abs(turning) / 300f));
            air = Mathf.Min(air, longest);
            Vector3 home = place + heading * new Vector3(isFoot ? walker.Apart(i) * Mathf.Lerp(1f, 1.25f, four) : Side(i) * 0.24f, 0f, isFoot ? Mathf.Lerp(0f, 0.02f, four) : 0.66f);
            Vector3 off = paw.At - home;
            off.y = 0f;
            float behind = -Vector3.Dot(off, way), wanted = ahead + (isFoot ? Side(i) * Mathf.Lerp(7f, 4f, four) - (i == 0 ? 18f * limp * (1f - four) : 0f) : 0f), twisted = Mathf.Abs(Mathf.DeltaAngle(paw.Turn, wanted));
            Paw other = (isFoot ? feet : hands)[1 - i];
            if (starts) paw.Leaves = Mathf.Ceil(phase - 0.1f);
            // As long as he is falling forward his hands come along with him.
            if (!isFoot && low < 1f) paw.From += going * delta;
            if (!paw.IsUp)
            {
                bool isFar = off.magnitude > (isGoing ? span * 0.72f : 0.16f) || twisted > TurnsMost;
                bool mayLift = !other.IsUp || off.magnitude > span * 0.8f;
                if (isGoing && phase >= paw.Leaves || isFar && mayLift)
                    (paw.From, paw.Through, paw.TurnFrom, paw.PitchFrom, paw.Leaves) = (paw.At, 0f, paw.Turn, paw.Pitch, Mathf.Ceil(phase + pace * air / stride + 0.15f));
            }
            // Flat on two legs, on four on his toes and claws; the further he is past it the more it rolls over the tip.
            float comes = isFoot ? Mathf.Lerp(lies, 30f, four) : -74f, goes = isFoot ? HeelUp : -48f;
            if (!paw.IsUp)
            {
                paw.Pitch = Mathf.MoveTowards(paw.Pitch, isGoing ? Mathf.Lerp(comes, goes, Mathf.SmoothStep(0f, 1f, (behind / span - (isFoot ? 0.1f : -0.3f)) / 0.45f)) : comes, 420f * delta);
                continue;
            }
            paw.Through = Mathf.Min(1f, paw.Through + delta / air);
            float t = paw.Through, left = (1f - t) * air, smooth = Mathf.SmoothStep(0f, 1f, t);
            // As far before him as it will be behind him when its time comes to leave again.
            float half = isGoing ? Mathf.Clamp((paw.Leaves - phase) * stride - pace * left, 0f, span) / 2f : 0f;
            // Just before it lands the place is settled, but never out of reach: whoever stops now makes one more step.
            Vector3 under = home + going * left, reaches = Vector3.ProjectOnPlane(paw.To - under, Vector3.up);
            if (t < Settled) paw.To = Ground(under + way * half);
            else if (reaches.magnitude > span * 0.54f) paw.To = Ground(under + reaches.normalized * (span * 0.54f));
            paw.At = Vector3.Lerp(paw.From, paw.To, smooth);
            paw.At.y = Mathf.Lerp(paw.From.y, paw.To.y, smooth) + Arc(t) * (Mathf.Lerp(isFoot ? Mathf.Lerp(0.07f, i == 0 ? 0.06f : 0.17f, limp) : 0.2f, 0.22f, four) * shorter + Mathf.Abs(paw.To.y - paw.From.y) * 0.45f);
            paw.Turn = Mathf.LerpAngle(paw.TurnFrom, wanted + Mathf.Clamp(turning * (left + 0.1f), -60f, 60f), smooth);
            paw.Pitch = Mathf.Lerp(paw.PitchFrom, comes, Mathf.SmoothStep(0f, 1f, t / 0.85f)) + Mathf.Sin(t * Mathf.PI) * 30f * four;
            if (t >= 1f && (isFoot || four > 0.6f)) Lands?.Invoke(paw.To);
        }
    }

    // Off the floor at once and down on it at once, otherwise it scrapes.
    static float Arc(float t) { float half = (2f * t - 1f) * (2f * t - 1f); return 1f - half * half; }

    // Something in him pulls the wrong string.
    void Twitch(float delta, float wild, HunterMood mood)
    {
        pulled = Vector3.Lerp(pulled, Vector3.zero, 1f - Mathf.Exp(-TwitchEnds * delta));
        twitch = Vector3.Lerp(twitch, pulled, 1f - Mathf.Exp(-TwitchBegins * delta));
        untilTwitch -= delta;
        if (untilTwitch > 0f) return;
        // Whoever waits for you does not move at all.
        float much = mood == HunterMood.Waits || mood == HunterMood.Stares ? 0f : wild;
        pulled += new Vector3(Between(-5f, 9f), Between(-16f, 16f), Between(-11f, 11f)) * much;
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
        // Over his shoulder at whoever he drags a neck like his goes on turning, always past the same side.
        float around = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, most = mood == HunterMood.Drags ? 168f : 80f;
        if (mood == HunterMood.Drags && around < -90f) around += 360f;
        float aside = Mathf.Clamp(around, -most, most), up = Mathf.Clamp(Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -45f, 40f);
        head = Quaternion.RotateTowards(head, heading * Quaternion.Euler(-up, aside, 0f), delta * Mathf.Lerp(160f, 540f, wild));
        walker.Head.rotation = head * Quaternion.Euler(0f, 0f, tilt);
    }

    void Hand(int i, Quaternion heading, Vector3 place, float arm, float wave, float moving, float wild, float limp, float four, HunterMood mood)
    {
        Walker.Limb limb = walker.Arms[i];
        Vector3 shoulder = limb.Upper.position;
        // Against the leg of the same side.
        float side = Side(i), swing = Mathf.Cos(wave - 0.5f + i * Mathf.PI) * moving, reaches = Mathf.SmoothStep(0f, 1f, reach);
        // Of the two arms that want you, one gives up now and then.
        if (i == 1) reaches *= 1f - 0.55f * limp * (0.5f + 0.5f * Mathf.Sin(wave * 0.37f));
        // The host does not swing them. The longer the arms the more they hang before him, with open hands.
        Vector3 hanging = shoulder + heading * new Vector3(side * Mathf.Lerp(0.05f, 0.12f, wild), -arm * Mathf.Lerp(0.95f, 0.9f, wild), Mathf.Lerp(0.02f, 0.16f, wild) + swing * arm * Mathf.Lerp(0.05f, 0.2f, wild));
        Vector3 reaching = shoulder + heading * new Vector3(side * -0.04f, (i == 0 ? -0.12f : 0.06f) + 0.05f * Mathf.Sin(wave * 2f + i), arm * 0.86f);
        Vector3 at = Vector3.Lerp(hanging, reaching, reaches);
        Quaternion turn = heading * Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(-4f, -24f, wild), -72f, reaches), side * Mathf.Lerp(-12f, -30f, wild), side * 8f * wild);
        if (mood == HunterMood.Drags && i == 1)
        {
            // What he has comes along behind him.
            at = Held;
            turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(place - Held, Vector3.up)) * Quaternion.Euler(38f, 0f, 0f);
        }
        Paw paw = hands[i];
        // Before he falls on it, a hand is where it hangs, about to go to the floor.
        if (four <= 0f)
        {
            (paw.Through, paw.Turn, paw.Pitch) = (0f, heading.eulerAngles.y, -40f);
            paw.At += at - At(paw, Claws, ClawsAhead);
            (paw.From, paw.TurnFrom, paw.PitchFrom) = (paw.At, paw.Turn, paw.Pitch);
        }
        else at = Vector3.Lerp(at, At(paw, Claws, ClawsAhead), four);
        limb.Reach(at, heading * new Vector3(side * Mathf.Lerp(0.5f, 1f, four), 0f, -1f), heading * Vector3.forward);
        Gait.Hinge(limb, heading * Vector3.right);
        limb.End.rotation = Quaternion.Slerp(turn, Quaternion.Euler(paw.Pitch, paw.Turn, 0f), four * 2f);
    }
}
