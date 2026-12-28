using UnityEngine;

// Lets a friend walk, stand, turn, crouch and jump from nothing but how this transform moves. The model hangs below it.
public class Gait : MonoBehaviour
{
    public enum Posture { Hang, Hold, Hips, Flex }

    // From the ankle to the ball of the foot, and from the hips to the ball when standing.
    const float Sole = 0.085f, Ball = 0.1f, Ahead = 0.07f, Tip = 0.045f;
    // The stairs are a slope to walk on; the steps that are seen lie on it.
    const float Rise = 0.225f, Going = 0.396f;
    const float HeadLimit = 70f, HeadUp = 50f, HeadDown = 40f;
    // Where a handle goes through the closed hand, and where the case hangs: from the middle of the body, for the long arms of the nerd.
    static readonly Vector3 Grip = new Vector3(0.026f, -0.1f, 0f);
    const float Aside = 0.26f, HalfCase = 0.12f;

    class Foot
    {
        public Vector3 Spot, From, To, Rest;
        public float Turn, FromTurn, ToTurn, Roll, FromRoll, RestTurn, Through = 1f, Time = 0.3f;
        public bool IsUp => Through < 1f;
        // How far the toes are still up after the heel came down.
        public float Strike;
    }

    Moves.Pose moves;
    // In whole cycles of two steps.
    float wave, waveSpeed;
    bool HasMoves => moves != null && !IsOwn;
    // Both hands stay at what he carries, so the shoulders stay calmer.
    float Calm => IsHolding || CaseHigh > 0f ? 0.4f : 1f;
    // Quick is the speed against the length of the legs.
    static float Runs(float quick) => Mathf.InverseLerp(0.85f, 1.35f, quick);

    public Walker Walker;
    public Face Face;
    public float Crouch;
    public bool InAir;
    public int Seed;
    public Vector3 LookAt;
    public bool HasLook;
    public Posture Arms;
    // Away from you, bent forward, with both arms still reaching for you. Whoever moves this backwards also keeps it turned towards the one it looks at.
    public bool RunsBack;
    // A heavy case hangs from the left hand, this high below the handle. 0 is no case.
    public float CaseHigh;
    // From 0 to 1: bent over something big in both arms.
    public float Load;
    // From 0 to 1: how hunted he looks.
    [System.NonSerialized] public float Fright;
    // Seen from inside his own head.
    [System.NonSerialized] public bool IsOwn;
    // The right hand has something, and is shut around it. Whoever puts it there turns the hand, after this has been shown.
    [System.NonSerialized] public bool IsHolding, IsShut;
    // How far something pulls each hand away from where it wants to be, in metres in the world. Set by the chain.
    [System.NonSerialized] public readonly Vector3[] Drawn = new Vector3[2];

    readonly Foot[] feet = { new Foot(), new Foot() }; // left, right
    readonly float[] swing = new float[2], swingSpeed = new float[2], posture = new float[4];
    System.Random chance;
    float leg, arm, time, breath, breathTime, share, stretch, stretchSpeed, groundSpeed, sagSpeed, missing, steep, swingTime = 0.4f, bob, bobSpeed;
    Vector3 last, going, push;
    float lastTurn, turning, clock, moving, ground, sag, dip, air, falling;
    float weight, support, supportSpeed, untilShift, sinceStep;
    float lean, leanSpeed, turnSpeed;
    Vector2 gaze, gazeSpeed, head, headSpeed, dart;
    float untilDart, untilBlink, blink = 1f, lookTurn;
    int next;
    float back;
    // On a chair only the head turns.
    [System.NonSerialized] public bool IsSeated;
    bool isPlaced, isWalking, isTurning, wasInAir;
    GameObject fist, rightFist;
    Quaternion openHand, openRight;
    bool isTurned, wasShut;

    float Between(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());

    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    static float Side(int i) => i == 0 ? -1f : 1f;

    // Slow and never the same, from -1 to 1.
    float Drift(float speed, float row) => Mathf.PerlinNoise(time * speed + Seed * 0.71f, row + Seed * 1.37f) * 2f - 1f;

    void LateUpdate() => Show(Time.deltaTime);

    public void Show(float delta)
    {
        if (delta <= 0f) return;
        Vector3 place = transform.position;
        // Somebody who is put elsewhere does not walk there.
        if (!isPlaced || (place - last).sqrMagnitude > 1f) Begin();
        time += delta;
        Vector3 moved = (place - last) / delta, before = going;
        going = Vector3.Lerp(going, new Vector3(moved.x, 0f, moved.z), 1f - Mathf.Exp(-14f * delta));
        push = Vector3.Lerp(push, (going - before) / delta, 1f - Mathf.Exp(-8f * delta));
        last = place;

        LookAround(delta);
        float turn = transform.eulerAngles.y;
        steep = Mathf.Lerp(steep, InAir ? 0f : Mathf.Clamp01(Mathf.Abs(moved.y) / Mathf.Max(0.5f, going.magnitude) * 2f), 1f - Mathf.Exp(-8f * delta));
        turning = Mathf.Lerp(turning, Mathf.DeltaAngle(lastTurn, turn) / delta, 1f - Mathf.Exp(-14f * delta));
        lastTurn = turn;

        float pace = going.magnitude;
        isWalking = pace > (isWalking ? 0.1f : 0.2f);
        moving = Mathf.MoveTowards(moving, isWalking ? 1f : 0f, delta * 5f);
        if (InAir) Fly(moved.y, delta);
        else
        {
            if (wasInAir) Land();
            Step(pace, delta);
        }
        wasInAir = InAir;
        back = Mathf.MoveTowards(back, RunsBack ? 1f : 0f, delta * 6f);
        Pose(pace, delta);
        Reach(pace, delta);
        Turn(delta);
    }

    void Begin()
    {
        if (chance == null)
        {
            chance = new System.Random(Seed);
            leg = Walker.Legs[0].Lower.localPosition.magnitude + Walker.Legs[0].End.localPosition.magnitude;
            arm = Walker.Arms[0].Lower.localPosition.magnitude + Walker.Arms[0].End.localPosition.magnitude;
            Transform hand = Walker.Arms[0].End, closed = hand.Find("Fist");
            (openHand, fist) = (hand.localRotation, closed != null ? closed.gameObject : null);
            Transform right = Walker.Arms[1].End, shut = right.Find("Fist");
            (openRight, rightFist) = (right.localRotation, shut != null ? shut.gameObject : null);
            if (Walker.Who != Speaker.Host) moves = new Moves.Pose(Walker.Who, Seed);
            breathTime = Between(3.3f, 4.7f);
            weight = Between(0f, 1f) < 0.5f ? -0.8f : 0.8f;
            untilShift = Between(2f, 7f);
            untilBlink = Between(0.5f, 4f);
            for (int i = 0; i < 2; i++) Rest(i);
        }
        last = transform.position;
        lastTurn = transform.eulerAngles.y;
        (going, push, turning, clock) = (Vector3.zero, Vector3.zero, 0f, 0f);
        for (int i = 0; i < 2; i++)
        {
            Foot foot = feet[i];
            foot.Spot = Ground(Home(i, transform.position, lastTurn, 1f));
            (foot.Turn, foot.Roll, foot.Through) = (HomeTurn(i, lastTurn, 1f), 0f, 1f);
        }
        isPlaced = true;
    }

    // Nobody stands with both feet side by side.
    void Rest(int i)
    {
        feet[i].Rest = new Vector3(Side(i) * Between(-0.005f, 0.05f), 0f, Between(-0.05f, 0.09f)) * leg;
        feet[i].RestTurn = Side(i) * Between(2f, 20f);
    }

    Vector3 Home(int i, Vector3 place, float turn, float rest) => place + Quaternion.Euler(0f, turn, 0f) * (new Vector3(Walker.Apart(i) * (1f + Crouch * 0.35f + (HasMoves ? 0.25f * Load : 0f)), 0f, Ahead) + feet[i].Rest * rest);

    float HomeTurn(int i, float turn, float rest) => turn + Side(i) * 6f + feet[i].RestTurn * rest;

    // What is really below this foot. On the stairs it goes to the middle of a step.
    Vector3 Ground(Vector3 spot)
    {
        spot.y = transform.position.y;
        if (!Physics.Raycast(spot + Vector3.up * 0.55f, Vector3.down, out RaycastHit hit, 1.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return spot;
        spot.y = hit.point.y;
        if (hit.normal.y > 0.97f) return spot;
        float step = spot.y / Rise + 0.001f, whole = Mathf.Floor(step), along = step - whole;
        Vector3 up = new Vector3(-hit.normal.x, 0f, -hit.normal.z).normalized;
        // Going down it is the heel that has a step behind it.
        bool isDown = Vector3.Dot(up, transform.forward) < 0f;
        spot += up * (Mathf.Clamp(along, isDown ? 0.12f : 0.32f, isDown ? 0.4f : 0.78f) - along) * Going;
        spot.y = (whole + 1f) * Rise;
        return spot;
    }

    void Step(float pace, float delta)
    {
        Vector3 place = transform.position, ahead = isWalking ? going / pace : Vector3.zero;
        float turn = transform.eulerAngles.y, quick = pace / Mathf.Sqrt(9.81f * leg), length = 0f, stepTime = 0.5f, reach = 0f;
        if (isWalking)
        {
            // Longer steps and more of them, the way people do it. Sideways, low and on stairs they are shorter.
            float along = Vector3.Dot(ahead, transform.forward), straight = Mathf.Clamp01(RunsBack ? -along : along);
            length = 1.1f * leg * Mathf.Pow(quick, 0.45f) * (1f - 0.3f * Crouch) * Mathf.Lerp(0.65f, 1f, straight) * Mathf.Lerp(1f, 0.52f, steep);
            if (moves != null) length *= Mathf.Lerp(moves.Step(Runs(quick), Fright), 1f, steep) * (1f - 0.18f * Load);
            stepTime = Mathf.Min(length / pace, 0.62f);
            length = stepTime * pace;
            // Walking has a moment on both feet, running a moment on none.
            share = Mathf.Lerp(0.8f, 1.3f, Mathf.InverseLerp(0.6f, 1.6f, quick)) + 0.15f * steep;
            // Only who really runs, ahead, at an even pace, on the flat and with free arms, is ever on no foot.
            if (moves != null) share = Mathf.Lerp(Mathf.Lerp(0.74f, 0.9f, Mathf.InverseLerp(0.3f, 0.9f, quick) + steep), 1.2f, Mathf.InverseLerp(1.1f, 1.6f, quick) * Mathf.InverseLerp(12f, 5f, push.magnitude) * straight * (1f - steep) * (1f - Crouch) * (1f - Load));
            swingTime = stepTime * share;
            reach = Mathf.Min(length * (0.94f - share * 0.56f), 0.46f * leg);
            if (moving <= delta * 5f && !feet[0].IsUp && !feet[1].IsUp)
            {
                // The first step is for the foot that is most behind.
                next = Vector3.Dot(feet[0].Spot - feet[1].Spot, ahead) < 0f ? 0 : 1;
                clock = 1f;
            }
            clock += delta / stepTime;
            if (clock >= 1f && !feet[next].IsUp && MayLift(next))
            {
                Lift(next, swingTime);
                clock = Mathf.Min(clock - 1f, 0.5f);
                next = 1 - next;
            }
            // The clip follows the feet: it starts when the left one is lifted, and catches up when a step comes early.
            float at = (next == 1 ? 0f : 0.5f) + Mathf.Min(clock, 1f) * 0.5f, late = Mathf.Repeat(at - wave + 0.5f, 1f) - 0.5f;
            if (moving <= delta * 5f) (wave, waveSpeed) = (at, 0.5f / stepTime);
            waveSpeed = Mathf.Lerp(waveSpeed, (1f + Mathf.Clamp(late * 5f, -0.7f, 0.7f)) / (2f * stepTime), 1f - Mathf.Exp(-12f * delta));
            wave += waveSpeed * delta;
        }
        else Settle(place, turn, delta);

        // How far the hips come down when both legs stand wide.
        stretch = Mathf.SmoothDamp(stretch, leg - Mathf.Sqrt(leg * leg - reach * reach), ref stretchSpeed, 0.12f, 100f, delta);

        for (int i = 0; i < 2; i++)
        {
            Foot foot = feet[i];
            if (foot.IsUp)
            {
                // Aims for where the hips will be, until just before it lands.
                if (foot.Through < 0.8f)
                {
                    float left = (1f - foot.Through) * foot.Time, soon = turn + Mathf.Clamp(turning * left, -40f, 40f), rest = isWalking ? 0f : 1f;
                    foot.To = Ground(Home(i, place + going * left + ahead * reach, soon, rest));
                    foot.ToTurn = HomeTurn(i, soon, rest);
                }
                foot.Through = Mathf.Min(1f, foot.Through + delta / foot.Time);
                float t = foot.Through, up = foot.To.y - foot.From.y;
                foot.Spot = Vector3.Lerp(foot.From, foot.To, Ease(t));
                // Up the stairs a foot goes up before it goes forward.
                foot.Spot.y = foot.From.y + up * Ease(up > 0f ? t / 0.6f : (t - 0.3f) / 0.7f) + Mathf.Sin(t * Mathf.PI) * ((0.045f + 0.06f * Mathf.Min(quick, 1.5f) + 0.13f * back) * leg + Mathf.Max(0f, up) * 0.25f);
                foot.Turn = Mathf.LerpAngle(foot.FromTurn, foot.ToTurn, Ease(t));
                float toes = Mathf.Sin(Mathf.Clamp01((t - 0.35f) / 0.65f) * Mathf.PI) * 16f * moving * Mathf.Clamp01(Vector3.Dot(ahead, transform.forward));
                foot.Roll = Mathf.Lerp(foot.FromRoll, HeelUp(foot.To, foot.ToTurn), Ease(t * 1.3f)) - toes;
                // The heel comes down first.
                foot.Strike = HasMoves ? 20f * moving * Mathf.Clamp01(Vector3.Dot(ahead, transform.forward)) * (1f - steep) * (1f - 0.6f * Crouch) * (1f - 0.5f * Runs(quick)) : 0f;
                if (HasMoves) foot.Roll += toes * (1f - steep) - foot.Strike * Ease((t - 0.45f) / 0.4f);
            }
            else
            {
                foot.Strike = Mathf.MoveTowards(foot.Strike, 0f, delta * 190f);
                foot.Roll = HeelUp(foot.Spot, foot.Turn) - foot.Strike;
            }
            // Whoever spins fast turns on the sole.
            foot.Turn = turn + Mathf.Clamp(Mathf.DeltaAngle(turn, foot.Turn), -65f, 65f);
        }
    }

    // One foot stands until the other is down.
    bool MayLift(int i) => moves == null || !feet[1 - i].IsUp || share > 1f && isWalking;

    // The further a foot is behind, the more only its toes stay on the ground.
    float HeelUp(Vector3 spot, float turn)
    {
        float behind = Vector3.Dot(transform.position - spot, Quaternion.Euler(0f, turn, 0f) * Vector3.forward) + Ahead;
        return 52f * Ease(moves != null ? Mathf.InverseLerp(Mathf.Lerp(0.16f, 0.06f, moving * (1f - steep)), Mathf.Lerp(0.66f, 0.5f, moving * (1f - steep)), behind / leg) : Mathf.InverseLerp(0.16f, 0.66f, behind / leg));
    }

    void Lift(int i, float seconds)
    {
        Foot foot = feet[i];
        (foot.From, foot.FromTurn, foot.FromRoll, foot.Time, foot.Through) = (foot.Spot, foot.Turn, foot.Roll, Mathf.Clamp(seconds, 0.12f, 0.55f), 0f);
        sinceStep = 0f;
    }

    // Standing: the weight goes from one leg to the other, and a foot that stands badly is put down again.
    void Settle(Vector3 place, float turn, float delta)
    {
        untilShift -= delta;
        if (untilShift < 0f)
        {
            untilShift = Between(5f, 12f);
            weight = -Mathf.Sign(weight) * Between(0.45f, 1f);
            if (Between(0f, 1f) < 0.4f) Rest(weight > 0f ? 0 : 1);
        }
        sinceStep += delta;
        if (feet[0].IsUp || feet[1].IsUp || sinceStep < 0.36f) return;
        int worst = 0;
        float most = 0f;
        for (int i = 0; i < 2; i++)
        {
            Vector3 off = Home(i, place, turn, 1f) - feet[i].Spot;
            off.y = 0f;
            float bad = off.magnitude / (0.1f * leg) + Mathf.Abs(Mathf.DeltaAngle(feet[i].Turn, HomeTurn(i, turn, 1f))) / 26f;
            if (bad > most) (worst, most) = (i, bad);
        }
        if (most < 1f) return;
        Lift(worst, Mathf.Lerp(0.36f, HasMoves ? 0.15f : 0.2f, Mathf.InverseLerp(60f, 300f, Mathf.Abs(turning))));
        sinceStep = 0.36f - feet[worst].Time - 0.05f;
    }

    // Pulls the legs up while rising, and reaches for the ground again while falling.
    void Fly(float rising, float delta)
    {
        falling = rising;
        float turn = transform.eulerAngles.y, high = leg * 0.24f * Mathf.Clamp01(0.45f + rising * 0.4f);
        for (int i = 0; i < 2; i++)
        {
            Foot foot = feet[i];
            foot.Through = 1f;
            Vector3 wanted = Home(i, transform.position, turn, 0f) + transform.rotation * new Vector3(0f, high * (i == next ? 1f : 0.75f), leg * (i == next ? 0.14f : -0.12f)), now = foot.Spot + new Vector3(going.x, rising, going.z) * delta;
            foot.Spot = Vector3.Lerp(now, wanted, 1f - Mathf.Exp(-12f * delta));
            foot.Turn = Mathf.LerpAngle(foot.Turn, HomeTurn(i, turn, 0f), 1f - Mathf.Exp(-12f * delta));
            foot.Roll = Mathf.Lerp(foot.Roll, high / leg * 130f, 1f - Mathf.Exp(-12f * delta));
        }
    }

    void Land()
    {
        dip = Mathf.Clamp(-falling * 0.035f, 0f, 0.14f) * leg;
        clock = 0f;
        for (int i = 0; i < 2; i++) Lift(i, 0.12f);
    }

    void Pose(float pace, float delta)
    {
        Quaternion heading = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Vector3 place = transform.position, forward = heading * Vector3.forward;
        float quick = pace / Mathf.Sqrt(9.81f * leg);
        air = Mathf.MoveTowards(air, InAir ? 1f : 0f, delta * 6f);

        // The hips go over the leg that carries.
        bool isLifting = feet[0].IsUp != feet[1].IsUp;
        float carries = isLifting ? feet[0].IsUp ? 1f : -1f : isWalking ? support : weight;
        support = Mathf.SmoothDamp(support, carries, ref supportSpeed, isWalking || isLifting ? 0.1f : 0.6f, 100f, delta);
        float aside = support * Walker.Apart(1) * Mathf.Lerp(0.6f, 0.3f, moving) * (1f - air);

        // The stairs under the feet are not at the height of the slope.
        float low = Under(feet[0]), other = Under(feet[1]), high = InAir ? 0f : Mathf.Lerp(Mathf.Min(low, other), Mathf.Max(low, other), 0.28f) - place.y;
        ground = Mathf.SmoothDamp(ground, high, ref groundSpeed, 0.15f, 100f, delta);
        breath += delta / breathTime * (1f + moving * 0.6f);
        dip *= Mathf.Exp(-7f * delta);
        // Going down for a leg that is too short is quick, coming up again is slow.
        sag = Mathf.SmoothDamp(sag, Mathf.Min(sag + missing, 0.35f * leg), ref sagSpeed, 0.07f, 100f, delta);
        sag *= Mathf.Exp(-3f * delta);
        missing = 0f;
        // Walking is highest in the middle of a step, running lowest.
        float run = Mathf.InverseLerp(0.8f, 1.5f, quick), breathing = Mathf.Sin(breath * 2f * Mathf.PI);
        // Soft, because the rhythm jumps when a step comes early.
        bob = Mathf.SmoothDamp(bob, -Mathf.Lerp(0.85f * stretch * (0.5f + 0.5f * Mathf.Cos((clock - share - 0.04f + (HasMoves ? 0.05f * share / swingTime : 0f)) * 2f * Mathf.PI)), 0.035f * leg * Mathf.Cos((clock - 0.65f) * 2f * Mathf.PI), run) * (1f - air), ref bobSpeed, 0.04f, 100f, delta);
        float bounce = ground + bob + breathing * 0.003f - leg * (0.012f + 0.006f * moving + 0.075f * run * moving + 0.07f * back + 0.08f * steep + 0.62f * Crouch + 0.07f * Load) - dip - sag;

        lean = Mathf.SmoothDamp(lean, moving * Mathf.Min(quick, 2f) * 4f * Vector3.Dot(going, forward) / Mathf.Max(pace, 0.1f) + Mathf.Clamp(Vector3.Dot(push, forward) * 1.1f, -5f, 7f) + air * 9f, ref leanSpeed, 0.14f, 1000f, delta);
        float stride = Vector3.Dot(feet[1].Spot - feet[0].Spot, forward) / leg;
        Quaternion turn = Quaternion.Euler(Mathf.Lerp(lean, 24f, back) + Crouch * 32f + Load * 13f + breathing * 0.7f + Drift(0.21f, 1f) * 1.2f, -stride * 7f + Drift(0.17f, 2f) * 2.5f * (1f - moving), support * Mathf.Lerp(2.2f, 1.6f, moving) * (1f - air) + Drift(0.19f, 3f) * 0.8f);
        Vector3 middle = place + heading * new Vector3(aside + Drift(0.23f, 4f) * 0.006f, 0f, Drift(0.27f, 5f) * 0.008f - Crouch * 0.2f * leg);
        if (HasMoves)
        {
            float runs = Runs(quick), onGround = 1f - air;
            along = Mathf.MoveTowards(along, isWalking ? 1f : 0f, delta * 3f);
            moves.Show(delta, wave, waveSpeed, Ease(along), runs, Crouch, Fright);
            // In step with the foot that carries: that is where the weight is.
            aside = support * Walker.Apart(1) * Mathf.Lerp(0.5f, Mathf.Lerp(0.55f, 0.25f, runs) - 0.15f * Load, moving) * onGround;
            middle = place + heading * new Vector3(aside + moves.Hips.x * Mathf.Lerp(1f, 0.4f, moving) * leg * onGround, 0f, moves.Hips.z * leg * onGround - Crouch * 0.2f * leg);
            // The leg that carries is nearly straight in the middle of its step, also under something big.
            bounce += leg * (moves.Hips.y * runs * 0.5f * moving * onGround * (1f - Crouch) * (1f - Load) + Mathf.Lerp(0.012f, 0.022f, runs) * moving * (1f - Crouch) * (1f - steep) + 0.045f * Load);
            // Whoever spins, starts or stops gives in with his knees, so that the foot that stands can stay there.
            gives = Mathf.SmoothDamp(gives, Mathf.Max(Mathf.Clamp01(Mathf.Abs(turning) / 160f) * (1f - Mathf.Clamp01(going.magnitude / 1.5f)) * 1.8f, Mathf.Clamp01(push.magnitude / 9f)), ref givesSpeed, gives > 0.5f ? 0.1f : 0.05f, 100f, delta);
            bounce -= gives * 0.05f * leg * onGround * (1f - Crouch);
            rocks = Mathf.SmoothDamp(rocks, support * moving * onGround, ref rocksSpeed, 0.07f, 100f, delta);
            Walker.Rocks = rocks;
            float hurry = Mathf.Clamp(Vector3.Dot(push, forward) * 1.1f, -6f, 8f) + Mathf.Max(0f, quick - 1f) * 7f * moving * Mathf.Clamp(Vector3.Dot(going, forward) / Mathf.Max(pace, 0.1f), -0.5f, 1f);
            hurries = Mathf.SmoothDamp(hurries, hurry, ref hurriesSpeed, 0.14f, 1000f, delta);
            // Before the feet turn, the shoulders go along with the head. Something big in both arms is held up nearly straight.
            float twist = moves.Yaw * 0.7f;
            twist /= 1f + Mathf.Abs(twist) / Mathf.Lerp(60f, 20f, moving);
            turn = Quaternion.Euler(moves.Pitch * Mathf.Lerp(1f, Calm, 0.5f) + hurries + air * 9f + Crouch * 10f + Load * 3f + breathing * 0.7f, (twist + glances * head.x * 0.25f) * Calm + head.x * 0.16f * (1f - moving) * Calm, moves.Roll * Mathf.Lerp(1f, Calm, 0.5f) + support * Mathf.Lerp(1.2f, Mathf.Lerp(3.5f, 2f, runs), moving) * onGround);
        }
        body = turn;

        Vector3 hips = middle + Vector3.up * (leg * 0.985f + Sole + 0.01f + bounce);
        Vector3 leftAnkle = Within(0, hips + heading * turn * Walker.Legs[0].Upper.localPosition, out Quaternion left), rightAnkle = Within(1, hips + heading * turn * Walker.Legs[1].Upper.localPosition, out Quaternion right);
        Walker.Stand(middle, heading, leftAnkle - Vector3.up * Sole, rightAnkle - Vector3.up * Sole, turn, bounce);
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb limb = Walker.Legs[i];
            Vector3 ankle = i == 0 ? leftAnkle : rightAnkle;
            Vector3 knee = forward + Quaternion.Euler(0f, feet[i].Turn, 0f) * Vector3.forward + heading * Vector3.right * Side(i) * Crouch * 0.5f;
            limb.Reach(ankle, knee, forward);
            Hinge(limb, Vector3.Cross(knee, ankle - limb.Upper.position).normalized);
            limb.End.rotation = i == 0 ? left : right;
        }
    }

    // A leg that is too short lifts its heel, and a foot in the air comes along sooner. Only then the hips have to give in.
    Vector3 Within(int i, Vector3 hip, out Quaternion turn)
    {
        Foot foot = feet[i];
        float most = leg - 0.006f;
        turn = Quaternion.Euler(foot.Roll, foot.Turn, 0f);
        Vector3 ankle = Ankle(foot, turn);
        // A knee does not fold further than this.
        if (foot.IsUp) ankle.y = Mathf.Min(ankle.y, hip.y - leg * 0.42f * (1f - 0.8f * Crouch));
        if ((ankle - hip).magnitude <= most) return ankle;
        if (foot.IsUp || InAir) return hip + (ankle - hip).normalized * most;
        Vector3 away = new Vector3(ankle.x - hip.x, 0f, ankle.z - hip.z);
        float high = hip.y - ankle.y, wide = Mathf.Sqrt(Mathf.Max(0f, most * most - high * high));
        if (isWalking && Vector3.Dot(away, going) > 0f && wide > 0f)
        {
            // In front it lands a little closer instead.
            Vector3 closer = away.normalized * (wide - away.magnitude);
            foot.Spot += closer;
            return ankle + closer;
        }
        float low = foot.Roll, top = 72f;
        for (int k = 0; k < 9; k++)
        {
            foot.Roll = (low + top) / 2f;
            turn = Quaternion.Euler(foot.Roll, foot.Turn, 0f);
            ankle = Ankle(foot, turn);
            if ((ankle - hip).magnitude > most) low = foot.Roll;
            else top = foot.Roll;
        }
        Vector3 far = ankle - hip;
        if (far.magnitude <= most) return ankle;
        // The hips come down for it, but not in one jump.
        missing = Mathf.Max(missing, far.magnitude - most);
        // And a leg that is pulled along does not wait for the rhythm.
        if (MayLift(i))
        {
            Lift(i, swingTime);
            if (isWalking) (clock, next) = (0f, 1 - i);
        }
        // Then the other one hurries down first.
        else feet[1 - i].Time = Mathf.Min(feet[1 - i].Time, 0.11f);
        return hip + far.normalized * most;
    }

    // Bones turn with the knee or the elbow, so that they never flip around when they point forward.
    public static void Hinge(Walker.Limb limb, Vector3 axis)
    {
        Vector3 upper = limb.Lower.position - limb.Upper.position, lower = limb.End.position - limb.Lower.position;
        limb.Upper.rotation = Quaternion.LookRotation(Vector3.Cross(upper, axis), -upper);
        limb.Lower.rotation = Quaternion.LookRotation(Vector3.Cross(lower, axis), -lower);
    }

    static float Under(Foot foot) => foot.IsUp ? foot.To.y : foot.Spot.y;

    // Turns around the ball of the foot, or around the heel when the toes are up.
    Vector3 Ankle(Foot foot, Quaternion turn)
    {
        float up = Mathf.Sin(foot.Roll * Mathf.Deg2Rad);
        // In the end it stands on the tip of the shoe.
        return foot.Spot + turn * new Vector3(0f, Sole, -Ball) + Vector3.up * (up < 0f ? -up * (Ball + 0.06f) : HasMoves ? up * Tip : 0f);
    }

    float hurries, hurriesSpeed, along, glances, glanceSide, rocks, rocksSpeed, gives, givesSpeed;
    // The head follows the body a moment later.
    Quaternion neck = Quaternion.identity;
    Quaternion body = Quaternion.identity;

    void Reach(float pace, float delta)
    {
        for (int k = 0; k < posture.Length; k++) posture[k] = Mathf.MoveTowards(posture[k], k == (int)Arms && !isWalking && !InAir ? 1f : 0f, delta * 1.9f);
        Vector3 forward = transform.forward, right = transform.right;
        float run = Mathf.InverseLerp(0.9f, 1.7f, pace / Mathf.Sqrt(9.81f * leg));
        Close();
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb limb = Walker.Arms[i];
            Vector3 outside = right * Side(i), shoulder = limb.Upper.localPosition;
            // Against the leg on the same side, a moment later.
            float wanted = Mathf.Clamp(Vector3.Dot(feet[1 - i].Spot - feet[i].Spot, forward) * 0.42f * moving, -0.6f * arm, 0.6f * arm);
            swing[i] = Mathf.SmoothDamp(swing[i], wanted, ref swingSpeed[i], 0.07f, 100f, delta);
            Vector3 place = Walker.Hanging(i) + forward * (swing[i] + (0.05f + 0.03f * Side(i) * support + Drift(0.24f, 6f + i) * 0.025f) * (1f - moving) + run * 0.1f + Crouch * 0.12f)
                + Vector3.up * (Mathf.Abs(swing[i]) * (swing[i] > 0f ? 0.5f : 0.15f) + run * 0.35f * arm + air * 0.35f * arm) + outside * air * 0.3f * arm;
            Vector3 bend = -forward + outside * (0.25f + air);
            if (HasMoves && air < 1f)
            {
                Quaternion torso = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * body;
                Vector3 hand = moves.Hand(i) * arm, elbow = moves.Elbow(i) * arm;
                // Not everybody in the clips swings his arms with his steps.
                hand.z += swing[i] * 0.6f * (1f - Fright);
                // Low down the hands are before the knees and not on the floor.
                hand += new Vector3(0f, 0.36f, 0.26f) * (Crouch * arm);
                // The body is wider than that of the actor.
                hand.x = Side(i) * (Mathf.Max(hand.x * Side(i), 0.02f * arm) + Mathf.Abs(shoulder.x) * 0.3f);
                place = Vector3.Lerp(limb.Upper.position + torso * hand, place, air);
                bend = Vector3.Lerp(torso * (elbow + new Vector3(Side(i) * 0.03f, 0f, -0.05f) * arm), bend, air);
            }
            Blend(Ease(posture[(int)Posture.Hold]), new Vector3(Side(i) * 0.065f, shoulder.y * 0.5f + Drift(0.9f, 8f + i) * 0.012f, 0.19f + Drift(0.7f, 10f + i) * 0.012f), outside - Vector3.up * 0.8f - forward * 0.4f);
            Blend(Ease(posture[(int)Posture.Hips]), new Vector3(shoulder.x * 0.68f, 0.1f, 0.05f), outside - forward * 0.5f);
            Blend(Ease(posture[(int)Posture.Flex]), shoulder + new Vector3(Side(i) * 0.4f, 0.47f + Drift(0.8f, 12f) * 0.03f, 0.08f) * arm, outside - Vector3.up * 0.6f);
            Blend(back, shoulder + new Vector3(Side(i) * -0.05f, -0.12f + Mathf.Sin(time * 23f + i * 2f) * 0.05f, 0.9f) * arm, outside - Vector3.up * 0.6f);
            if (i == 0 && CaseHigh > 0f) (place, bend) = (Hang(), outside * 0.4f - forward);
            place += Drawn[i];
            limb.Reach(place, bend, forward);
            Hinge(limb, Vector3.Cross(place - limb.Upper.position, bend).normalized);
            if (i > 0)
            {
                if (isTurned) limb.End.localRotation = openRight;
                isTurned = IsHolding;
                continue;
            }

            if (CaseHigh > 0f)
            {
                caseTurn = transform.rotation * Quaternion.Euler(-swing[0] * 12f, 0f, 0f);
                Walker.Has(0, place + caseTurn * Walker.GripOf(0), caseTurn, true);
            }
            else limb.End.localRotation = openHand;

            void Blend(float much, Vector3 there, Vector3 elbow)
            {
                if (much <= 0f) return;
                // Around the body instead of through it.
                place = Vector3.Lerp(place, Walker.Body.TransformPoint(there), much) + (outside + forward) * Mathf.Sin(much * Mathf.PI) * 0.06f;
                bend = Vector3.Lerp(bend, elbow, much);
            }
        }
    }

    // How the case would hang by itself.
    Quaternion caseTurn = Quaternion.identity;

    // The weight keeps the arm straight: it only sways a little. Crouching bends the arm, because a case does not go through the floor.
    Vector3 Hang()
    {
        Transform hand = Walker.Arms[0].End;
        Vector3 shoulder = Walker.Arms[0].Upper.position, place = shoulder - transform.right * (Mathf.Max(Aside, Girth.LeftLeg(Walker) + HalfCase) - Mathf.Max(0f, -transform.InverseTransformPoint(shoulder).x)) + transform.forward * (swing[0] * 0.16f + 0.03f);
        float grip = -Grip.y * hand.lossyScale.y;
        place.y = Mathf.Max(shoulder.y - arm * 0.965f, transform.position.y + ground + CaseHigh + grip + 0.02f);
        return place;
    }

    // Hangs the case in the hand, wherever that is by now. For whoever owns the case, after this has been shown.
    public void Carry(Transform item)
    {
        Quaternion turn = Walker.Gives(0, caseTurn, true) * caseTurn;
        item.SetPositionAndRotation(Walker.Arms[0].End.TransformPoint(Grip) - turn * Vector3.up * CaseHigh, turn * Quaternion.Euler(0f, 90f, 0f));
    }

    // One hand is two models: open, and closed around a handle.
    void Close()
    {
        // Only when it changes: the film shuts this hand itself.
        if (rightFist != null && wasShut != IsShut)
        {
            wasShut = IsShut;
            rightFist.SetActive(IsShut);
            Walker.Arms[1].End.GetComponent<MeshRenderer>().enabled = !IsShut;
        }

        bool isClosed = CaseHigh > 0f;
        if (fist == null || fist.activeSelf == isClosed) return;
        fist.SetActive(isClosed);
        Walker.Arms[0].End.GetComponent<MeshRenderer>().enabled = !isClosed;
    }

    // Eyes first, then the head, and the body only when the neck cannot go further.
    void LookAround(float delta)
    {
        Vector2 wanted = Vector2.zero;
        if (HasLook)
        {
            Vector3 to = Quaternion.Inverse(Quaternion.Euler(0f, transform.eulerAngles.y, 0f)) * (LookAt - Walker.Head.position - Vector3.up * 0.2f);
            float across = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            // Right behind is as much left as right: stay on the side it was.
            if (Mathf.Abs(across) > 140f && lookTurn != 0f) across = Mathf.Abs(across) * Mathf.Sign(lookTurn);
            lookTurn = across;
            wanted = new Vector2(across, Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
            if (isWalking && Mathf.Abs(across) > 95f) wanted = Vector2.zero;
        }
        else lookTurn = 0f;
        // Now and then over the shoulder, with the shoulders of the clip.
        if (HasMoves && Fright > 0f && !IsSeated) glances = Fright * Mathf.InverseLerp(0.05f, 0.35f, Drift(0.45f, 30f + 7f * (int)Walker.Who));
        else glances = 0f;
        // To the side where the clip looks when it begins, and there for as long as it takes.
        if (glances <= 0f) glanceSide = 0f;
        else if (glanceSide == 0f) glanceSide = moves.Glance < 0f ? -1f : 1f;
        wanted.x = Mathf.Lerp(wanted.x, glanceSide * 110f, glances);

        isTurning = HasLook && !IsSeated && !isWalking && !InAir && Mathf.Abs(wanted.x) > (isTurning ? 14f : HeadLimit);
        float rate = isTurning ? Mathf.Clamp(wanted.x * 2.6f, -150f, 150f) : 0f;
        turnSpeed = isWalking ? 0f : Mathf.MoveTowards(turnSpeed, rate, delta * 420f);
        transform.Rotate(0f, turnSpeed * delta, 0f);

        if ((wanted - gaze).sqrMagnitude > 900f) untilBlink = Mathf.Min(untilBlink, 0.03f);
        gaze = Vector2.SmoothDamp(gaze, wanted, ref gazeSpeed, 0.045f, 2000f, delta);
        var neck = new Vector2(Mathf.Clamp(wanted.x * 0.88f, -HeadLimit - glances * 25f, HeadLimit + glances * 25f), Mathf.Clamp(wanted.y * 0.85f, -HeadDown, HeadUp));
        head = Vector2.SmoothDamp(head, neck, ref headSpeed, 0.24f, 260f, delta);
    }

    void Turn(float delta)
    {
        Quaternion heading = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        // The head stays calm while the body moves below it.
        neck = Quaternion.Slerp(neck, body, 1f - Mathf.Exp(-9f * delta));
        Walker.Head.rotation = Quaternion.Slerp(HasMoves ? heading * neck : Walker.Body.rotation, heading, HasMoves ? 0.7f : 0.8f) * Quaternion.Euler(-head.y + Drift(0.3f, 20f) * 1.6f, head.x + Drift(0.33f, 21f) * 2.5f, -head.x * 0.06f + Drift(0.26f, 22f) * 2f);
        if (Face == null) return;
        untilDart -= delta;
        if (untilDart < 0f)
        {
            untilDart = Between(0.5f, 2.2f);
            dart = Between(0f, 1f) < 0.45f ? Vector2.zero : new Vector2(Between(-5f, 5f), Between(-3f, 3f));
        }
        untilBlink -= delta;
        if (untilBlink < 0f) (untilBlink, blink) = (Between(1.8f, 5.5f), 0f);
        blink += delta;
        var eyes = new Vector2(Mathf.Clamp(gaze.x - head.x, -24f, 24f), Mathf.Clamp(gaze.y - head.y, -16f, 16f)) + dart;
        Face.Show(0.04f + 0.03f * Mathf.Sin(breath * 2f * Mathf.PI), 0f, Mathf.Clamp01(head.y / 45f), eyes, Ease(blink / 0.06f) * Ease((0.2f - blink) / 0.11f));
    }
}
