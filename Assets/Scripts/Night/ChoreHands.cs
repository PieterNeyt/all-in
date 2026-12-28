using UnityEngine;

// The hands of everybody who is at a task, on what they hold. The same from his own eyes and for the others. After Bags, which has the hands before.
[DefaultExecutionOrder(28)]
public class ChoreHands : MonoBehaviour
{
    const float Comes = 0.22f, Settles = 1f;
    // How much of an arm is used before the body goes along, how far the hips go and sink (a part of the legs), up on the toes, and how far the trunk bends in degrees.
    const float Reaches = 0.93f, HipsGo = 0.18f, Sinks = 0.38f, OnToes = 0.07f, Bends = 55f, Follows = 10f;
    // Where even that is too short he steps closer, at most this far.
    const float Closest = 0.45f, ComesCloser = 3f, FromEyes = 0.35f;
    const int Rounds = 8;

    public static ChoreHands Now { get; private set; }

    class Hold
    {
        public Transform On;
        public Vector3 At;
        public Quaternion Turn;
        public bool IsClosed;
        public int Frame = -1;
        public float Much, For;
        public Vector3 Goal => On.TransformPoint(At);
    }

    // Seen from his feet.
    class Lean
    {
        public Vector3 Moved;
        public Quaternion Turned = Quaternion.identity;
    }

    // For trials: how far a hand of whoever plays here was from what it should hold, at most, and what that was.
    public float Missed { get; private set; }
    public string MissedAt { get; private set; }
    public void Forget() => (Missed, MissedAt) = (0f, "");

    // How much closer whoever plays here has to stand than the task says. Only grows while he stands where he should: furniture stops him.
    public Vector3 Closer { get; private set; }
    [System.NonSerialized] public bool IsAtPlace;

    // Where his own eyes were when he last saw it, while he leans.
    public Vector3? SawFrom { get; private set; }

    readonly Hold[] holds = new Hold[Crew.Most * 2];
    readonly Lean[] leans = new Lean[Crew.Most];

    void Awake()
    {
        Now = this;
        for (int i = 0; i < holds.Length; i++) holds[i] = new Hold();
        for (int i = 0; i < leans.Length; i++) leans[i] = new Lean();
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    // Every frame. Hand 0 is the left one. The place is one of the thing, and so is the turn: its z to where the thumb points, its y away from the fingers.
    public void Put(int body, int hand, Transform on, Vector3 at, Quaternion turn, bool isClosed)
    {
        Hold hold = holds[body * 2 + hand];
        (hold.On, hold.At, hold.Turn, hold.IsClosed, hold.Frame) = (on, at, turn, isClosed, Time.frameCount);
    }

    // The palm flat against something that looks along out, the fingers along up.
    public static Quaternion Flat(int hand, Vector3 fingers, Vector3 palm) => Quaternion.LookRotation(Vector3.Cross(palm * (hand == 0 ? 1f : -1f), -fingers), -fingers);

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        for (int i = 0; i < leans.Length; i++) Bow(i, delta);
        IsAtPlace = false;
        for (int i = 0; i < holds.Length; i++)
        {
            Hold hold = holds[i];
            bool isThere = IsAt(hold);
            hold.For = isThere ? hold.For + delta : 0f;
            hold.Much = Mathf.MoveTowards(hold.Much, isThere ? 1f : 0f, delta / Comes);
            if (hold.Much == 0f || hold.On == null || !Crew.Now.IsPlaying(i / 2) || Crew.Now.IsGone(i / 2)) continue;
            Walker walker = LockActs.Now.WalkerOf(i / 2);
            int hand = i % 2;
            float much = Mathf.SmoothStep(0f, 1f, hold.Much);
            Transform own = walker.Arms[hand].End;
            bool isClosed = hold.IsClosed && isThere;
            Stance.Shut(walker, hand, isClosed);
            Vector3 goal = hold.Goal, got = walker.Has(hand, Vector3.Lerp(own.position + own.rotation * walker.GripOf(hand), goal, much), Quaternion.Slerp(own.rotation, hold.On.rotation * hold.Turn, much), isClosed);
            float off = (got - goal).magnitude;
            if (hold.For > Settles && i / 2 == Crew.Now.Me && off > Missed) (Missed, MissedAt) = (off, $"{(hand == 0 ? "left" : "right")} hand at {hold.On.name}");
        }
    }

    static bool IsAt(Hold hold) => hold.Frame == Time.frameCount && hold.On != null;

    // The whole body goes along to what the hands are at, as far as the arms are too short for it, and back.
    void Bow(int body, float delta)
    {
        Lean lean = leans[body];
        bool isMine = body == Crew.Now.Me, isAt = IsAt(holds[body * 2]) || IsAt(holds[body * 2 + 1]);
        Walker walker = LockActs.Now.WalkerOf(body);
        if (!Crew.Now.IsPlaying(body) || Crew.Now.IsGone(body))
        {
            walker.IsAtWork = false;
            (lean.Moved, lean.Turned) = (Vector3.zero, Quaternion.identity);
            return;
        }
        walker.IsAtWork = isAt;
        if (isMine && !isAt) Closer = Vector3.zero;
        (Vector3 moves, Quaternion turns, Vector3 lacks) = isAt ? Wanted(body, walker) : (Vector3.zero, Quaternion.identity, Vector3.zero);
        if (isMine && IsAtPlace && lacks.magnitude > 0.01f) Closer = Vector3.ClampMagnitude(Closer + lacks * (ComesCloser * delta), Closest);
        Quaternion feet = walker.transform.rotation, back = Quaternion.Inverse(feet);
        float near = 1f - Mathf.Exp(-Follows * delta);
        (lean.Moved, lean.Turned) = (Vector3.Lerp(lean.Moved, back * moves, near), Quaternion.Slerp(lean.Turned, back * turns * feet, near));
        if (!isAt && lean.Moved.magnitude < 0.002f && Quaternion.Angle(lean.Turned, Quaternion.identity) < 0.2f)
        {
            (lean.Moved, lean.Turned) = (Vector3.zero, Quaternion.identity);
            if (isMine) SawFrom = null;
            return;
        }
        Vector3 neck = walker.Head.position;
        Move(walker, feet * lean.Moved, feet * lean.Turned * back);
        if (!isMine) return;
        Look(Crew.Now.Mine, walker.Head.position, walker.Head.position - neck);
        SawFrom = Crew.Now.Mine.Eye.position;
    }

    // In the world: how far the hips go, how the trunk turns, and what is still too far on the floor.
    (Vector3, Quaternion, Vector3) Wanted(int body, Walker walker)
    {
        Vector3 hips = walker.Body.position, moved = Vector3.zero;
        Quaternion stood = walker.Body.rotation, turn = stood;
        float leg = walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude;
        Vector3 Pull(int hand, float reaches)
        {
            Hold hold = holds[body * 2 + hand];
            if (!IsAt(hold)) return Vector3.zero;
            Vector3 way = hold.Goal - hips - moved - turn * walker.Arms[hand].Upper.localPosition;
            return way.normalized * Mathf.Max(0f, way.magnitude - walker.ArmLength * reaches - 0.6f * walker.GripOf(hand).magnitude);
        }
        for (int i = 0; i < Rounds * 2; i++)
        {
            Vector3 pull = Pull(i % 2, Reaches);
            if (pull == Vector3.zero) continue;
            Vector3 goes = moved + pull, flat = Vector3.ClampMagnitude(new Vector3(goes.x, 0f, goes.z), HipsGo);
            flat.y = Mathf.Clamp(moved.y + 0.6f * pull.y, -Sinks * leg, OnToes);
            pull -= flat - moved;
            moved = flat;
            Vector3 arm = turn * walker.Arms[i % 2].Upper.localPosition;
            turn = Quaternion.RotateTowards(stood, Quaternion.FromToRotation(arm, arm + pull) * turn, Bends);
        }
        Vector3 left = Pull(0, 0.98f), right = Pull(1, 0.98f), lacks = left.magnitude > right.magnitude ? left : right;
        return (moved, turn * Quaternion.Inverse(stood), new Vector3(lacks.x, 0f, lacks.z).normalized * lacks.magnitude);
    }

    // The feet stay where they are and the head keeps looking where it did.
    static void Move(Walker walker, Vector3 by, Quaternion turn)
    {
        Quaternion head = walker.Head.rotation;
        Vector3 ankle0 = walker.Legs[0].End.position, ankle1 = walker.Legs[1].End.position;
        Quaternion foot0 = walker.Legs[0].End.rotation, foot1 = walker.Legs[1].End.rotation;
        walker.Body.SetPositionAndRotation(walker.Body.position + by, turn * walker.Body.rotation);
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb leg = walker.Legs[i];
            Vector3 knee = walker.transform.forward + walker.transform.right * (i == 0 ? -0.25f : 0.25f), ankle = i == 0 ? ankle0 : ankle1;
            leg.Reach(ankle, knee, knee);
            Gait.Hinge(leg, Vector3.Cross(knee, ankle - leg.Upper.position).normalized);
            leg.End.rotation = i == 0 ? foot0 : foot1;
        }
        walker.Head.rotation = head;
    }

    // His own eyes go along with the neck. Where a task has put them they only stay before it, as far as they do not come too close to the hands.
    void Look(Player who, Vector3 neck, Vector3 went)
    {
        if (!who.EyeAt.HasValue)
        {
            who.Eye.position += went;
            return;
        }
        Vector3 ahead = who.transform.forward, eye = who.Eye.position;
        float free = float.PositiveInfinity;
        for (int hand = 0; hand < 2; hand++) if (IsAt(holds[Crew.Now.Me * 2 + hand])) free = Mathf.Min(free, Vector3.Dot(holds[Crew.Now.Me * 2 + hand].Goal - eye, ahead) - FromEyes);
        float seen = Mathf.InverseLerp(75f, 50f, Vector3.Angle(who.Eye.forward, neck - eye)), needs = (Vector3.Dot(neck - eye, ahead) + 0.1f) * seen;
        if (needs > 0f && free > 0f) who.Eye.position += ahead * Mathf.Min(needs, free);
    }
}
