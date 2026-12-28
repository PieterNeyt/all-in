using System;
using UnityEngine;

// The guests that became trees: arms across the path that break when you push on, faces that beg, and what is different at the tree that comes back.
// Every computer works it out from where everybody stands, so nothing of it is sent.
public class WoodsPlaceGuests : WoodsPart
{
    [Serializable]
    public class Arm
    {
        // Outer: what breaks off. Drop: one drop that falls from the stump again and again. Pool: the blood below it.
        public Transform Whole, Outer, Drop;
        public Renderer Pool;
        [NonSerialized] public float Broken = -1f, Fallen, Dripped;
        [NonSerialized] public Vector3 Place;
        [NonSerialized] public Quaternion Turn, Rest;
    }

    [Serializable]
    public class Barrier
    {
        public float Z;
        // The ones you broke in the ring before: they lie there already.
        public bool IsOld;
        public Collider Stop;
        public Arm[] Arms;
        public Face Face;
        [NonSerialized] public float Strain;
        [NonSerialized] public int Down;
    }

    [Serializable]
    public class Face
    {
        public Transform Joint, Eye;
        public SkinnedMeshRenderer Skin;
        [NonSerialized] public float Mouth;
        [NonSerialized] public Vector3 Place;
    }

    // Seconds of pushing for one arm, how near you have to be, and past it nothing can be whole any more.
    const float Holds = 0.55f, Near = 0.95f, Past = 1.3f;
    // Degrees that an arm gives before it goes, how fast it falls and how long it moves after that.
    const float Gives = 11f, Falls = 9f, Twitches = 5f;
    // Metres above the ground where the arm lies, seconds until the pool is there, and of one drop.
    const float Lies = 0.09f, Pours = 22f, DropLong = 0.75f, DropWide = 0.045f;
    // The one that stands there: from how near he hears you, degrees a second when nobody looks and when you do, and how far he gets.
    const float Hears = 6f, Turns = 38f, TurnsSeen = 7f, TurnsMost = 158f;
    // The hand in the hollow: from how near it comes out, and when it is gone again.
    const float Reaches = 5f, Shy = 1.5f, ReachLong = 0.3f;

    static readonly int Grown = Shader.PropertyToID("_Grown");

    // An arm broke here, in the world.
    public static event Action<Vector3> Broke;

    public Barrier[] Barriers;
    public Transform Head, Hand, Wrist;

    MaterialPropertyBlock block;
    Quaternion headRest, wristRest;
    Vector3 handRest;
    float turned, reached;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        (headRest, handRest, wristRest) = (Head.localRotation, Hand.localPosition, Wrist.localRotation);
        foreach (Barrier barrier in Barriers)
        {
            foreach (Arm arm in barrier.Arms) (arm.Place, arm.Turn, arm.Rest) = (arm.Outer.localPosition, arm.Outer.localRotation, arm.Whole.localRotation);
            barrier.Face.Place = barrier.Face.Joint.localPosition;
        }
        Whole();
    }

    void Whole()
    {
        foreach (Barrier barrier in Barriers)
        {
            (barrier.Strain, barrier.Down, barrier.Stop.enabled) = (0f, barrier.IsOld ? barrier.Arms.Length : 0, !barrier.IsOld);
            foreach (Arm arm in barrier.Arms) (arm.Broken, arm.Fallen, arm.Dripped) = (barrier.IsOld ? Pours + Twitches : -1f, 0f, 0f);
        }
        turned = reached = 0f;
    }

    public override void Leave() => Whole();

    public override void Show(WoodsMoment now)
    {
        if (now.IsFrom(WoodsStage.Rim)) return;
        foreach (Barrier barrier in Barriers)
        {
            if (!barrier.IsOld) Push(barrier, now);
            float shakes = now.Calm * barrier.Strain / Holds;
            for (int i = 0; i < barrier.Arms.Length; i++) Move(barrier.Arms[i], i == barrier.Down ? shakes : 0f, now.Delta);
            Beg(barrier, now);
        }
        Look(now);
        Reach(now);
    }

    // Where somebody stands, in the space of the woods.
    public static Vector3 At(int body) => Woods.At(body);

    // ---- The arms

    void Push(Barrier barrier, WoodsMoment now)
    {
        if (barrier.Down == barrier.Arms.Length) return;
        bool isPushed = false, isPast = false;
        foreach (int body in Crew.Now.Playing)
        {
            if (Woods.Now.PlaceOf(body) < 0) continue;
            float z = At(body).z - barrier.Z;
            isPushed |= Mathf.Abs(z) < Near;
            isPast |= z > Past;
        }
        barrier.Strain = isPast ? Holds : Mathf.Max(0f, barrier.Strain + (isPushed ? now.Delta : -now.Delta));
        if (barrier.Strain < Holds) return;
        Arm arm = barrier.Arms[barrier.Down++];
        (barrier.Strain, arm.Broken) = (0f, 0f);
        barrier.Stop.enabled = barrier.Down < barrier.Arms.Length;
        Broke?.Invoke(arm.Outer.position);
    }

    void Move(Arm arm, float strain, float delta)
    {
        if (arm.Broken < 0f)
        {
            // It bends along the way you go, and creaks in jerks.
            float jerk = strain * strain + 0.12f * strain * Mathf.Sin(Time.time * 41f);
            arm.Whole.localRotation = Quaternion.AngleAxis(Gives * jerk * Mathf.Sign(arm.Whole.localPosition.x), Vector3.up) * arm.Rest;
            Pour(arm, 0f);
            arm.Drop.gameObject.SetActive(false);
            return;
        }
        arm.Broken += delta;
        arm.Whole.localRotation = arm.Rest;
        // Down to where it lies, in the space of the arm, that hangs at its own height.
        float most = arm.Whole.localPosition.y + arm.Place.y - Lies;
        arm.Fallen = Mathf.Min(most, Falls * 0.5f * arm.Broken * arm.Broken);
        float down = arm.Fallen / most, alive = Mathf.Clamp01(1f - arm.Broken / Twitches), twitch = alive * alive * Mathf.Max(0f, Mathf.Sin(arm.Broken * 7f)) * Mathf.Sin(arm.Broken * 53f);
        arm.Outer.localPosition = arm.Place + Vector3.down * arm.Fallen;
        arm.Outer.localRotation = Quaternion.Euler(4f * down + 5f * twitch, 17f * down + 6f * twitch, 65f * down) * arm.Turn;
        Pour(arm, Mathf.Clamp01(arm.Broken / Pours));
        Drip(arm, delta);
    }

    void Pour(Arm arm, float grown)
    {
        block.SetFloat(Grown, Mathf.Sqrt(grown));
        arm.Pool.SetPropertyBlock(block);
        arm.Pool.enabled = grown > 0f;
    }

    // Faster at first, and it never stops.
    void Drip(Arm arm, float delta)
    {
        arm.Dripped += delta;
        float fall = 0.5f * 9.8f * arm.Dripped * arm.Dripped, high = arm.Whole.localPosition.y + arm.Place.y;
        bool isFalling = fall < high;
        arm.Drop.gameObject.SetActive(isFalling);
        arm.Drop.localPosition = arm.Place + Vector3.down * fall;
        arm.Drop.localScale = new Vector3(1f, 1f + Mathf.Min(1.5f, 2f * arm.Dripped), 1f) * DropWide;
        if (!isFalling && arm.Dripped > DropLong + Mathf.Lerp(0f, 1.6f, arm.Broken / Pours)) arm.Dripped = 0f;
    }

    // ---- The faces

    void Beg(Barrier barrier, WoodsMoment now)
    {
        Face face = barrier.Face;
        Arm last = barrier.Arms[Mathf.Max(0, barrier.Down - 1)];
        // He screams when it breaks, and after that he only breathes through his mouth.
        float since = barrier.Down > 0 ? last.Broken : 99f, breath = WoodsPlaceBreath.At(face.Place);
        float wanted = since < 2.6f ? 1f - 0.12f * Mathf.Abs(Mathf.Sin(since * 23f)) : Mathf.Max(barrier.Strain / Holds * 0.8f, (barrier.Down > 0 ? 0.35f : 0.08f) + 0.2f * breath);
        face.Mouth = Mathf.MoveTowards(face.Mouth, wanted, now.Delta * (since < 2.6f ? 7f : 1.4f));
        face.Skin.SetBlendShapeWeight(0, 100f * face.Mouth);
        face.Joint.localPosition = face.Place + face.Joint.localRotation * Vector3.forward * (0.03f * breath);
        if (face.Eye == null) return;
        Vector3 to = face.Joint.InverseTransformDirection(Crew.Now.View.transform.position - face.Eye.position);
        face.Eye.localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(to), 27f);
    }

    // ---- The tree that comes back

    // He turns his head towards you, but hardly as long as you look at him. It goes further than a head can.
    void Look(WoodsMoment now)
    {
        Vector3 to = transform.InverseTransformPoint(Head.position) - now.Eye;
        bool isSeen = Vector3.Dot(to.normalized, now.Ahead) > 0.75f;
        float speed = (isSeen ? TurnsSeen : Turns) * now.Delta;
        turned = Mathf.MoveTowards(turned, to.magnitude < Hears ? TurnsMost : 0f, speed);
        Vector3 way = Head.parent.InverseTransformPoint(Crew.Now.View.transform.position) - Head.localPosition;
        float side = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -turned, turned);
        Head.localRotation = Quaternion.AngleAxis(side, Vector3.up) * Quaternion.Slerp(headRest, Quaternion.identity, turned / TurnsMost);
    }

    void Reach(WoodsMoment now)
    {
        float far = Vector3.Distance(transform.InverseTransformPoint(Hand.parent.TransformPoint(handRest)), now.Eye);
        bool isOut = far < Reaches && far > Shy;
        reached = Mathf.MoveTowards(reached, isOut ? 1f : 0f, now.Delta * (far <= Shy ? 9f : 0.4f));
        Hand.localPosition = handRest + Vector3.right * (ReachLong * (Mathf.SmoothStep(0f, 1f, reached) - 1f));
        Wrist.localRotation = wristRest * Quaternion.Euler(0f, 18f * reached * Mathf.Sin(Time.time * 1.3f), 12f * reached * Mathf.Sin(Time.time * 2.1f));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Broke = null;
}
