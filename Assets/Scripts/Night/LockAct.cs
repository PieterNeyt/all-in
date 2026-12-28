using UnityEngine;

// Somebody at work on a lock with a tool. His drawn body stands where it can do that, whatever his own place is, and all of him moves: hips, knees, feet, shoulders and head, each a moment after the other. The same from his own eyes and for everybody else, from Done of LockWork.
public abstract class LockAct
{
    const float Comes = 0.5f, Steps = 2.4f, Sole = 0.085f, Tip = 0.145f, Turns = 200f, Settles = 0.9f;
    // How much of an arm is used, and how far the hips help when it is too short.
    const float Reaches = 0.95f, Helps = 0.22f;
    // The knees bend no further than this part of the leg. A step that is too wide for that is made smaller.
    const float Deepest = 0.34f;
    // From the middle of the body to the player, and on to his eyes when he pushes.
    const float Behind = 0.16f, Leans = 0.08f;

    // Of the body: where the hips are (x to his right, far is from the door), how deep he sinks as a part of his legs, and how the trunk is turned.
    protected struct Trunk { public float X, Far, Sinks, Pitch, Yaw, Roll; }
    // A foot on the floor, how high it is lifted, which way it points and how far its heel is up.
    protected struct Foot { public float X, Far, Up, Yaw, Heel; }

    protected RoomLock Hung { get; private set; }
    // Seconds of work. Before is that of the last frame.
    protected float Done { get; private set; }
    protected float Before { get; private set; }
    // Seconds since it gave way.
    protected float Since { get; private set; } = float.PositiveInfinity;
    protected int Body { get; private set; }
    // He has not let go of the key.
    protected bool IsAtWork => frame == Time.frameCount;
    // Of the lock: x to the left of whoever stands before it, z to him.
    protected Transform Lock => Hung.transform;
    protected Quaternion Facing => Lock.rotation * Quaternion.Euler(0f, 180f, 0f);

    int frame = -1;
    float much, floor;

    // Seconds until it gives way.
    protected abstract float Ends { get; }
    // Seconds that he is still busy with himself after it gave way.
    protected abstract float Lasts { get; }
    // Before the door, for this body: that of the hips when he does nothing yet, and how far they are back from there after it gave way.
    protected abstract float Stands(Walker walker);
    protected abstract float Backs { get; }
    protected abstract Vector3 LooksAt { get; }
    // Of his own view, seen from him.
    protected abstract Vector3 Sway { get; }
    protected abstract void Pose(Walker walker, Transform tool, float much, float delta);
    protected abstract void After(Walker walker, float much);
    protected abstract void Rest(float delta);

    // Every frame while it goes on, before it is drawn.
    public void Work(RoomLock hung, LockWork work)
    {
        if (!Crew.Now.Bodies[work.Body].Works) return;
        bool goesOn = frame == Time.frameCount - 1 && hung == Hung && Done <= work.Done;
        (Before, Done) = (goesOn ? Done : work.Done, work.Done);
        (Hung, Body, frame, Since) = (hung, work.Body, Time.frameCount, float.PositiveInfinity);
    }

    public void Break(RoomLock hung)
    {
        if (hung == Hung && much > 0f && Since > Lasts) Since = 0f;
    }

    // After Bags has put the tool in his hand.
    public void Show(float delta)
    {
        if (!IsAtWork) Before = Done;
        Player who = Crew.Now.Bodies[Body];
        Since += delta;
        bool isAfter = Since < Lasts && who.State.Wish == Vector3.zero;
        much = Mathf.MoveTowards(much, IsAtWork || isAfter ? 1f : 0f, delta / Comes);
        if (much == 0f)
        {
            Rest(delta);
            return;
        }
        Walker walker = LockActs.Now.WalkerOf(Body);
        floor = who.transform.position.y;
        if (Body == Crew.Now.Me && (IsAtWork || isAfter)) Lead(who, walker, delta);
        Transform tool = Bags.Now.InHand(Body);
        // The tool is gone with the lock, sometimes a frame before the lock knows it.
        if (tool == null && Since == float.PositiveInfinity && Done > Ends - 0.3f) Since = 0f;
        if (Since < float.PositiveInfinity)
        {
            Rest(delta);
            After(walker, Ease(much));
        }
        else if (tool != null && Hung.Fall != null) Pose(walker, tool, Ease(much), delta);
        else much = 0f;
        if (Body == Crew.Now.Me && !Settings.CalmCamera.IsOn) who.Eye.position += Facing * Sway * Ease(much);
    }

    // Whoever plays here goes to where his body stands, and first looks at what he does.
    void Lead(Player who, Walker walker, float delta)
    {
        Vector3 off = Place(walker) - who.transform.position;
        off.y = 0f;
        if (off.magnitude > 0.02f) who.StepAside(Vector3.ClampMagnitude(off, Steps * delta));
        if (Done > Settles || !IsAtWork) return;
        Vector3 to = Quaternion.Inverse(who.Eye.rotation) * (LooksAt - who.Eye.position);
        Vector2 turn = new Vector2(Mathf.Atan2(to.x, to.z), Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude)) * Mathf.Rad2Deg;
        who.Look(Vector2.ClampMagnitude(turn * (1f - Mathf.Exp(-7f * delta)), Turns * delta));
    }

    float Far(Walker walker) => Stands(walker) - Behind + (Since < Lasts ? Backs * Size(walker) : 0f);

    // Where the player himself belongs.
    public Vector3 Place(Walker walker) => At(0f, 0f, Far(walker));

    // What he sees of it himself. For SeeTools, which has the eyes of only one body.
    public Pose Sight(Walker walker)
    {
        Vector3 eye = At(0f, Physique.Of(walker.Who).Eye - 0.07f, Far(walker) - Leans) + Facing * Sway;
        return new Pose(eye, Quaternion.LookRotation(LooksAt - eye));
    }

    // ---- For the two acts

    protected bool Is(float moment) => Before < moment && Done >= moment;
    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    protected static float Rise(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, (t - from) / (to - from));
    // Up and down again between two moments, and around one.
    protected static float Hop(float t, float from, float to) => Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - from) / (to - from)));
    protected static float Bump(float t, float middle, float wide) => Mathf.Exp(-(t - middle) * (t - middle) / (wide * wide));

    // Through all keys (time, value, time, value) without a stop in any of them, so it goes a little too far and comes back.
    protected static float Track(float[] keys, float t)
    {
        int last = keys.Length / 2 - 1, i = 0;
        if (t <= keys[0]) return keys[1];
        if (t >= keys[last * 2]) return keys[last * 2 + 1];
        while (t > keys[i * 2 + 2]) i++;
        float a = keys[i * 2], wide = keys[i * 2 + 2] - a, u = (t - a) / wide, v = 1f - u;
        return (1f + 2f * u) * v * v * keys[i * 2 + 1] + u * v * v * wide * Slope(i) + u * u * (3f - 2f * u) * keys[i * 2 + 3] - u * u * v * wide * Slope(i + 1);

        float Slope(int k) => k == 0 || k == last ? 0f : (keys[k * 2 + 3] - keys[k * 2 - 1]) / (keys[k * 2 + 2] - keys[k * 2 - 2]);
    }

    // Before the lock: x to his right, up from the floor he stands on, and so far from the door.
    protected Vector3 At(float x, float up, float far)
    {
        Vector3 at = Lock.position + Facing * new Vector3(x, 0f, -far);
        at.y = floor + up;
        return at;
    }

    // Against the legs of the longest of them, so that a step is as wide as his legs make it.
    protected static float Size(Walker walker) => Leg(walker) / 0.82f;

    static float Leg(Walker walker) => walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude;

    // From how Gait has him to this.
    protected void Stand(Walker walker, Trunk trunk, Foot left, Foot right, float much)
    {
        float leg = Leg(walker);
        Vector3 ankle0 = walker.Legs[0].End.position, ankle1 = walker.Legs[1].End.position;
        Quaternion foot0 = walker.Legs[0].End.rotation, foot1 = walker.Legs[1].End.rotation, head = walker.Head.rotation;
        Vector3 place = Vector3.Lerp(walker.transform.position, At(trunk.X, 0f, trunk.Far), much), hips = Vector3.Lerp(walker.Body.position, At(trunk.X, leg * (0.985f - trunk.Sinks) + Sole + 0.01f, trunk.Far), much);
        Quaternion turn = Quaternion.Slerp(walker.Body.rotation, Facing * Quaternion.Euler(trunk.Pitch, trunk.Yaw, trunk.Roll), much);
        walker.transform.SetPositionAndRotation(place, Quaternion.Slerp(walker.transform.rotation, Facing, much));
        walker.Body.SetPositionAndRotation(hips, turn);
        // One foot steps up first.
        (ankle0, foot0) = Step(ankle0, foot0, left, Mathf.Clamp01(much * 1.6f));
        (ankle1, foot1) = Step(ankle1, foot1, right, Mathf.Clamp01(much * 1.6f - 0.6f));
        Legs(walker, ankle0, foot0, ankle1, foot1);
        walker.Head.rotation = head;
    }

    (Vector3, Quaternion) Step(Vector3 ankle, Quaternion turn, Foot foot, float much)
    {
        // The heel comes up around the ball of the foot.
        float heel = foot.Heel * Mathf.Deg2Rad;
        Vector3 to = At(foot.X, Sole * Mathf.Cos(heel) + Tip * Mathf.Sin(heel) + foot.Up, foot.Far);
        return (Vector3.Lerp(ankle, to, Ease(much)) + Vector3.up * (0.07f * Mathf.Sin(Mathf.PI * much)), Quaternion.Slerp(turn, Facing * Quaternion.Euler(foot.Heel, foot.Yaw, 0f), Ease(much)));
    }

    // The hips come down when a leg is too short.
    void Legs(Walker walker, Vector3 ankle0, Quaternion foot0, Vector3 ankle1, Quaternion foot1)
    {
        float most = Leg(walker) - 0.006f, sinks = 0f;
        for (int i = 0; i < 2; i++)
        {
            ref Vector3 ankle = ref (i == 0 ? ref ankle0 : ref ankle1);
            Vector3 hip = walker.Legs[i].Upper.position, flat = Vector3.ProjectOnPlane(ankle - hip, Vector3.up);
            float low = floor + Sole + most * (1f - Deepest) - ankle.y;
            flat = Vector3.ClampMagnitude(flat, Mathf.Sqrt(most * most - low * low));
            (ankle.x, ankle.z) = (hip.x + flat.x, hip.z + flat.z);
            sinks = Mathf.Max(sinks, hip.y - ankle.y - Mathf.Sqrt(most * most - flat.sqrMagnitude));
        }
        walker.Body.position += Vector3.down * sinks;
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb leg = walker.Legs[i];
            Vector3 ankle = i == 0 ? ankle0 : ankle1;
            Quaternion foot = i == 0 ? foot0 : foot1;
            Vector3 knee = Vector3.ProjectOnPlane(foot * Vector3.forward, Vector3.up).normalized + walker.transform.forward + walker.transform.right * (i == 0 ? -0.25f : 0.25f);
            leg.Reach(ankle, knee, knee);
            Gait.Hinge(leg, Vector3.Cross(knee, ankle - leg.Upper.position).normalized);
            leg.End.rotation = foot;
        }
    }

    // His face to a place, as far as a neck goes, and turned from there: away is to his right, tilt to his right shoulder.
    protected static void Look(Walker walker, Vector3 at, float away, float down, float tilt, float much)
    {
        Quaternion to = Quaternion.LookRotation(at - Eyes(walker)) * Quaternion.Euler(down, away, -tilt);
        walker.Head.rotation = Quaternion.Slerp(walker.Head.rotation, Quaternion.RotateTowards(walker.Body.rotation, to, 58f), much);
    }

    // The middle of his head, at the height of his eyes.
    protected static Vector3 Eyes(Walker walker) => walker.Head.position + walker.Head.up * Girth.Head(walker).high;

    // The hips go along as far as the arms are too short for these two places.
    protected void Close(Walker walker, Vector3 left, Vector3 right, float much)
    {
        float most = walker.ArmLength * Reaches;
        for (int i = 0; i < 2; i++)
        {
            float over = Mathf.Max((left - walker.Arms[0].Upper.position).magnitude, (right - walker.Arms[1].Upper.position).magnitude) - most;
            if (over <= 0f) return;
            Vector3 ankle0 = walker.Legs[0].End.position, ankle1 = walker.Legs[1].End.position;
            Quaternion foot0 = walker.Legs[0].End.rotation, foot1 = walker.Legs[1].End.rotation;
            walker.Body.position += Facing * Vector3.forward * (Mathf.Min(over * 1.2f, Helps / 2f) * much);
            Legs(walker, ankle0, foot0, ankle1, foot1);
        }
    }

    // From where the hand is now. Gives where it came.
    protected static Vector3 Hand(Walker walker, int i, Vector3 at, Quaternion turn, float much, bool isClosed)
    {
        Transform hand = walker.Arms[i].End;
        Stance.Shut(walker, i, isClosed);
        return walker.Has(i, Vector3.Lerp(hand.position + hand.rotation * walker.GripOf(i), at, much), Quaternion.Slerp(hand.rotation, turn, much), isClosed);
    }

    // An open hand with nothing in it: from the shoulder, in lengths of the arm, x to the outside. The fingers point on along the arm.
    protected void Free(Walker walker, int i, Vector3 way, float much)
    {
        Vector3 outside = Facing * (i == 0 ? Vector3.left : Vector3.right), to = Facing * new Vector3(i == 0 ? -way.x : way.x, way.y, way.z);
        Hand(walker, i, walker.Arms[i].Upper.position + to * walker.ArmLength, Quaternion.LookRotation(Vector3.Cross(outside, to) * (i == 0 ? 1f : -1f), -to), much, false);
    }
}
