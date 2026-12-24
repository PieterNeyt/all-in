using System;
using UnityEngine;

// How he stands, walks and runs. His body, his arms and the rhythm of his feet are recorded (DemonMoves): stiff as the host, halfway the night he drags a leg, then hunched, at the end crouched with claws, and on four legs he runs like a wolf.
// What stands on the floor stays there until it is lifted, at any speed.
public class DemonGait
{
    // From which danger he drops on his arms to hunt.
    public const float OnArms = 0.93f;
    const float Sole = 0.085f, LeastPace = 0.15f, RunsLow = 2f, TwitchEnds = 8f, TwitchBegins = 22f;
    // How high the heel gets before a foot leaves, how far a foot turns on the floor before it is put down again, and the longest a paw is in the air.
    const float HeelUp = 48f, TurnsMost = 34f, LongestStep = 0.56f, Settled = 0.7f;
    // Half the width between the hips of whoever was recorded, in legs; how far a foot at least comes off the floor; how much of the nodding is left; how low a hand hangs at most.
    const float Wide = 0.1f, LeastLift = 0.055f, Nods = 0.7f, HandLow = 0.36f;
    // The back of a wolf slopes down to its shoulders, his does not.
    const float WolfLower = 104f, FourLies = 74f, FourFolds = 1.7f;
    // How far a knee goes along with its foot.
    const float KneeOut = 35f, KneeSpeed = 420f;

    // The points of his toes and of his claws, from the ankle and from the wrist: on those he turns when he leaves the floor. And how a foot lies when toes and heel both touch.
    static readonly Vector3 HostToes = new Vector3(0f, -0.066f, 0.168f), Toes = new Vector3(0f, -0.076f, 0.255f), Claws = new Vector3(0f, -0.291f, -0.093f);
    const float HostLies = 14f, FootLies = 7.5f, ClawsAhead = 0.235f;

    class Paw
    {
        public Vector3 At, From, To;
        public float Through = 1f, Turn, TurnFrom, Pitch, PitchFrom;
        // Leaves the floor when the clock is here.
        public float Leaves;
        // How high the floor is where it goes.
        public float High;
        // Which stride this one belongs to.
        public int Stride, Lifted;
        public bool IsUp => Through < 1f;
    }

    readonly Walker walker;
    readonly DemonMoves moves = new DemonMoves();
    readonly float[] knees = new float[2];
    readonly Paw[] feet = { new Paw(), new Paw() }, hands = { new Paw(), new Paw() };
    System.Random chance;
    Vector3 going, twitch, pulled, toes;
    Quaternion head;
    // From 0 to 1: how far he has turned round to whoever he drags.
    float round;
    float lies, clock, low, untilTwitch, tilt, wantedTilt, untilTilt, breath, still = 1f, runs, seconds, rhythm = 1f, turned, turning, steep;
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
        if (!isPlaced) Begin(place, heading, ahead, new Vector3(speed.x, 0f, speed.z), mood == HunterMood.Hunts && danger >= OnArms);
        going = Vector3.Lerp(going, new Vector3(speed.x, 0f, speed.z), 1f - Mathf.Exp(-12f * delta));
        if (delta > 0f) turning = Mathf.Lerp(turning, Mathf.DeltaAngle(turned, ahead) / delta, 1f - Mathf.Exp(-12f * delta));
        turned = ahead;
        steep = Mathf.Lerp(steep, Mathf.Clamp01(Mathf.Abs(speed.y) / Mathf.Max(going.magnitude, 0.5f) / 0.57f), 1f - Mathf.Exp(-6f * delta));
        float pace = going.magnitude, wild = Mathf.SmoothStep(0f, 1f, (danger - 0.25f) / 0.75f);
        // One leg that does not want to: worst just before he is whole.
        float limp = Mathf.SmoothStep(0f, 1f, (danger - 0.3f) / 0.4f) * Mathf.Lerp(1f, 0.45f, (danger - 0.85f) / 0.15f);
        bool isHunting = mood == HunterMood.Hunts;
        low = Mathf.MoveTowards(low, isHunting && danger >= OnArms && pace > RunsLow ? 1f : 0f, delta * 3.5f);
        float four = Mathf.SmoothStep(0f, 1f, low);
        still = Mathf.MoveTowards(still, pace > LeastPace ? 0f : 1f, delta * 3f);
        runs = Mathf.MoveTowards(runs, Mathf.InverseLerp(2.7f, 3.7f, pace), delta * 3f);
        // Whoever waits for you does not even breathe.
        if (mood != HunterMood.Waits && mood != HunterMood.Stares) seconds += delta;
        moves.Mix(danger, Mathf.SmoothStep(0f, 1f, runs), Mathf.SmoothStep(0f, 1f, still), four);

        Step(delta, place, heading, ahead, pace, leg, arm, four, wild, limp);
        Twitch(delta, wild, mood);
        breath += delta / Mathf.Lerp(4.6f, isHunting ? 0.9f : 2.1f, danger);

        Vector3 hips = moves.Three(clock, seconds, DemonMoves.Hips) * leg, body = moves.Three(clock, seconds, DemonMoves.Body);
        // The faster he goes the further he hangs over.
        Quaternion upright = Quaternion.Euler(body.x + Mathf.Max(0f, pace - 1.5f) * Mathf.Lerp(1f, 3.5f, wild) + twitch.x, body.y + twitch.y, body.z + twitch.z);
        // Upright and half round, otherwise his own back hides his face.
        round = Mathf.MoveTowards(round, mood == HunterMood.Drags && Vector3.Dot(lookAt - place, heading * Vector3.forward) < 0f ? 1f : 0f, delta * 2.5f);
        upright = Quaternion.Slerp(upright, Quaternion.Euler(-6f, 62f, 0f), Mathf.SmoothStep(0f, 1f, round));
        // His back folds when the feet come under him and stretches when they push off.
        Quaternion fallen = Quaternion.Euler(FourLies + (moves.Gallop(clock, DemonMoves.Body) - WolfLower) * FourFolds, 0f, 5f * Mathf.Sin(clock * 2f * Mathf.PI + 1f));
        hips = Vector3.Lerp(hips, new Vector3(0f, leg * (0.7f + 0.6f * (moves.Gallop(clock, DemonMoves.Hips + 1) - 1f)), 0f), four);
        Stand(place, heading, hips, Quaternion.Slerp(upright, fallen, four), leg, four, delta);

        Look(delta, heading, lookAt, wild, Mathf.Clamp01(pace / 0.8f), mood);
        for (int i = 0; i < 2; i++) Hand(i, heading, place, arm, danger, wild, four, mood);
    }

    // Whoever hunts on four legs is on them at once, also after the film in which he fell on them.
    void Begin(Vector3 place, Quaternion heading, float ahead, Vector3 speed, bool mayBeLow)
    {
        for (int i = 0; i < 2; i++)
        {
            knees[i] = ahead;
            (feet[i].At, feet[i].Through, feet[i].Turn, feet[i].Pitch) = (Ground(place + heading * new Vector3(walker.Apart(i), 0f, 0f)), 1f, ahead + Side(i) * 7f, lies);
        }
        bool isLow = mayBeLow && speed.magnitude > RunsLow;
        for (int i = 0; i < 2; i++) (hands[i].At, hands[i].Through, hands[i].Turn, hands[i].Pitch) = (Ground(place + heading * new Vector3(Side(i) * 0.24f, 0f, 0.66f)), 1f, ahead, -74f);
        (head, going, low, turned, turning, steep) = (heading, speed, isLow ? 1f : 0f, ahead, 0f, 0f);
        (isPlaced, wasGoing) = (true, false);
    }

    // The body over two feet that stay where they are.
    void Stand(Vector3 place, Quaternion heading, Vector3 hips, Quaternion turn, float leg, float four, float delta)
    {
        walker.transform.SetPositionAndRotation(place, heading);
        Vector3 left = At(feet[0], toes, toes.z), right = At(feet[1], toes, toes.z), forward = heading * Vector3.forward;
        walker.Body.localPosition = hips + Vector3.up * Sole;
        walker.Body.localRotation = turn;
        // The hips sink as far as the furthest foot needs.
        float sink = 0f;
        for (int i = 0; i < 2; i++)
        {
            Vector3 foot = i == 0 ? left : right, hip = walker.Legs[i].Upper.position, flat = Vector3.ProjectOnPlane(foot - hip, Vector3.up);
            sink = Mathf.Max(sink, hip.y - foot.y - Mathf.Sqrt(Mathf.Max(0f, (leg - 0.004f) * (leg - 0.004f) - flat.sqrMagnitude)));
        }
        walker.Body.localPosition -= Vector3.up * sink;
        for (int i = 0; i < 2; i++)
        {
            Vector3 foot = i == 0 ? left : right, axis;
            // Never faster than this, otherwise a knee jerks when he turns on the spot.
            knees[i] = Mathf.MoveTowardsAngle(knees[i], heading.eulerAngles.y + Mathf.Sin((feet[i].Turn - heading.eulerAngles.y) * Mathf.Deg2Rad) * KneeOut * (1f - four), KneeSpeed * delta);
            axis = Quaternion.Euler(0f, knees[i], 0f) * Vector3.right;
            // Along the axis of the knee, so that it does not jump over when the foot is as high as the hip.
            walker.Legs[i].Reach(foot, Vector3.Cross(foot - walker.Legs[i].Upper.position, axis), forward);
            // Without this a thigh that comes level turns half round in one frame.
            Gait.Hinge(walker.Legs[i], axis);
            walker.Legs[i].End.rotation = Quaternion.Euler(feet[i].Pitch, feet[i].Turn, 0f);
        }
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
        float stride = leg * moves.Stride(Mathf.Max(pace, 0.3f) / Mathf.Sqrt(9.81f * leg)) * rhythm * shorter;
        float before = clock;
        if (isGoing) clock += pace / stride * delta;
        if (Mathf.Floor(clock) > Mathf.Floor(before)) rhythm = Mathf.Lerp(1f, Between(0.86f, 1.14f), limp * (1f - four));
        for (int k = 0; k < 4; k++)
        {
            bool isFoot = k < 2;
            int i = k % 2;
            Paw paw = isFoot ? feet[i] : hands[i];
            if (!isFoot && four <= 0f)
            {
                paw.Leaves = moves.Leaves(k, clock + 0.7f, out paw.Stride);
                continue;
            }
            float span = isFoot ? leg * Mathf.Lerp(0.98f, 0.95f, four) : arm * 0.8f;
            span *= shorter;
            float air = isGoing ? Mathf.Clamp(1f - span / stride, moves.Air(k, paw.IsUp ? paw.Lifted : paw.Stride) * 0.85f, 0.8f) * stride / pace : LongestStep;
            float longest = Mathf.Min(LongestStep, Mathf.Lerp(LongestStep, 0.24f, Mathf.Abs(turning) / 300f));
            air = Mathf.Min(air, longest);
            Vector3 home = place + heading * new Vector3(isFoot ? Mathf.Lerp(walker.Apart(i) + (moves.Swing(i, paw.Lifted, 1f, seconds, 2) - Side(i) * Wide) * leg, walker.Apart(i) * 1.25f, four) : Side(i) * 0.24f, 0f, isFoot ? Mathf.Lerp(0f, 0.02f, four) : 0.66f);
            Vector3 off = paw.At - home;
            off.y = 0f;
            float behind = -Vector3.Dot(off, way), wanted = ahead + (isFoot ? Mathf.Lerp(moves.Swing(i, paw.Lifted, 1f, seconds, 1), Side(i) * 4f, four) : 0f), twisted = Mathf.Abs(Mathf.DeltaAngle(paw.Turn, wanted));
            Paw other = (isFoot ? feet : hands)[1 - i];
            if (starts) paw.Leaves = moves.Leaves(k, clock - 0.1f, out paw.Stride);
            // As long as he is falling forward his hands come along with him.
            if (!isFoot && low < 1f) paw.From += going * delta;
            if (!paw.IsUp)
            {
                bool isFar = off.magnitude > (isGoing ? span * 0.72f : 0.16f) || twisted > TurnsMost;
                bool mayLift = !other.IsUp || off.magnitude > span * 0.8f;
                if (isGoing && clock >= paw.Leaves || isFar && mayLift)
                {
                    (paw.From, paw.Through, paw.TurnFrom, paw.PitchFrom, paw.Lifted, paw.High) = (paw.At, 0f, paw.Turn, paw.Pitch, paw.Stride, paw.At.y);
                    paw.Leaves = moves.Leaves(k, clock + pace * air / stride + 0.15f, out paw.Stride);
                }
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
            float half = isGoing ? Mathf.Clamp((paw.Leaves - clock) * stride - pace * left, 0f, span) / 2f : 0f;
            // Just before it lands the place is settled, but never out of reach: whoever stops now makes one more step.
            Vector3 under = home + going * left, reaches = Vector3.ProjectOnPlane(paw.To - under, Vector3.up);
            if (t < Settled) paw.To = Ground(under + way * half);
            else if (reaches.magnitude > span * 0.54f) paw.To = Ground(under + reaches.normalized * (span * 0.54f));
            paw.At = Vector3.Lerp(paw.From, paw.To, smooth);
            // Another stair under him is no jump of the foot.
            paw.High = Mathf.Lerp(paw.High, paw.To.y, Mathf.Max(1f - Mathf.Exp(-22f * delta), Mathf.InverseLerp(Settled, 1f, t)));
            paw.At.y = Mathf.Lerp(paw.From.y, paw.High, smooth) + Arc(t) * (Mathf.Lerp(isFoot ? Mathf.Max(LeastLift, leg * moves.Swing(i, paw.Lifted, t, seconds, 0)) : 0.2f, 0.22f, four) * shorter + Mathf.Abs(paw.High - paw.From.y) * 0.45f);
            paw.Turn = Mathf.LerpAngle(paw.TurnFrom, wanted + Mathf.Clamp(turning * (left + 0.1f), -60f, 60f), smooth);
            paw.Pitch = Mathf.Lerp(paw.PitchFrom, comes, Mathf.SmoothStep(0f, 1f, t / 0.85f)) + Mathf.Sin(t * Mathf.PI) * 30f * four;
            if (isFoot) paw.Pitch = Mathf.Lerp(paw.Pitch, Mathf.Max(comes, comes + moves.Swing(i, paw.Lifted, t, seconds, 3)), Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) / 0.25f) * (1f - four));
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
        walker.Head.rotation = head * Quaternion.Euler(moves.At(clock, seconds, DemonMoves.Head) * Nods, 0f, tilt + moves.At(clock, seconds, DemonMoves.Head + 2) * Nods);
    }

    void Hand(int i, Quaternion heading, Vector3 place, float arm, float danger, float wild, float four, HunterMood mood)
    {
        Walker.Limb limb = walker.Arms[i];
        Vector3 shoulder = limb.Upper.position;
        float side = Side(i);
        Vector3 at = shoulder + heading * moves.Three(clock, seconds, DemonMoves.Hands + 3 * i) * (arm * 0.985f);
        // Open claws beside him, not folded before his belly.
        at += heading * new Vector3(side * 0.3f, 0.04f, 0.14f) * (arm * Mathf.InverseLerp(0.82f, 1f, danger));
        // His arms are longer than those of whoever was recorded.
        at.y = Mathf.Max(at.y, Mathf.Min(place.y + HandLow, shoulder.y - arm * 0.3f));
        Vector3 bend = heading * (moves.Three(clock, seconds, DemonMoves.Elbows + 3 * i) + new Vector3(side * 0.06f, 0f, -0.12f));
        Quaternion? holds = null;
        if (mood == HunterMood.Drags && i == 1)
        {
            // What he has comes along behind him.
            at = Held;
            holds = Quaternion.LookRotation(Vector3.ProjectOnPlane(place - Held, Vector3.up)) * Quaternion.Euler(38f, 0f, 0f);
        }
        Paw paw = hands[i];
        // Before he falls on it, a hand is where it hangs, about to go to the floor.
        if (four <= 0f)
        {
            (paw.Through, paw.Turn, paw.Pitch) = (0f, heading.eulerAngles.y, -40f);
            paw.At += at - At(paw, Claws, ClawsAhead);
            (paw.From, paw.TurnFrom, paw.PitchFrom, paw.High) = (paw.At, paw.Turn, paw.Pitch, place.y);
        }
        else at = Vector3.Lerp(at, At(paw, Claws, ClawsAhead), four);
        bend = Vector3.Lerp(bend, Vector3.Cross(heading * Vector3.right, (at - shoulder).normalized) + heading * new Vector3(side * 0.8f, 0f, 0f), four);
        limb.Reach(at, bend, heading * Vector3.forward);
        Gait.Hinge(limb, Vector3.Slerp(Vector3.Cross(at - shoulder, bend).normalized, heading * Vector3.right, four));
        Quaternion open = limb.Lower.rotation * Quaternion.Euler(Mathf.Lerp(-3f, -16f, wild), side * Mathf.Lerp(-8f, -20f, wild), side * 6f * wild);
        limb.End.rotation = Quaternion.Slerp(holds ?? open, Quaternion.Euler(paw.Pitch, paw.Turn, 0f), four * 2f);
    }
}
