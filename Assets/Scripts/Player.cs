using UnityEngine;
using UnityEngine.UI;

// Anything that can be touched. Needs a solid collider on itself or on a child.
public interface IUsable
{
    // What can be done, without the key. Prompts.No says why it cannot be done.
    string Prompt { get; }
    // The key has to stay down.
    bool IsHeld => false;
    // With IsHeld it comes again and again, as long as the key is down.
    void Use(Player player);
    void LetGo(Player player) { }
    // Something else happens when the key stays down: what, or "".
    string More => "";
    void UseMore(Player player) { }
}

// A body in first person. With HasControl it listens to this keyboard and mouse; without, whoever else drives it calls Look and Move.
[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    public static float WalkSpeed = 2.7f, SprintSpeed = 4.7f, CrouchSpeed = 1.3f;
    const float Skin = 0.03f, StepHeight = 0.3f;
    static float Starting = 9f, Stopping = 7f, Bobbing = 1f;
    const float Gravity = 9.81f;
    static float JumpHeight = 0.62f, Sensitivity = 0.09f;
    const float Forgiven = 0.12f, SteepestLook = 85f, BlockedAfter = 0.3f, Ahead = 0.4f;

    const float DipTime = 0.19f;
    const float Tap = 0.35f, LeastPush = 0.5f;
    // Seconds after which a key that stays down counts again.
    public const float PushAgain = 0.4f;
    public const float HandsReach = 3.5f;
    static readonly Collider[] around = new Collider[256];
    static readonly RaycastHit[] between = new RaycastHit[32];

    public Speaker Who = Speaker.Driver;
    public Transform Eye;
    // Only keeps the words. The Hud draws them, with the keys.
    public Text Hint;
    public bool HasControl;

    // On a chair or on their back: how high the eyes are. The body walks nowhere, somebody else puts it where it belongs.
    [System.NonSerialized] public float Seated;
    // Hands tied: looks around and touches nothing.
    [System.NonSerialized] public bool IsTied;
    // In the world, while the body bends without the feet: at the knot of a friend, or up from the bed.
    [System.NonSerialized] public Vector3? EyeAt;
    // Set while he crawls through a secret duct: that moves the body itself (Ducts), and gives how high the eyes are.
    [System.NonSerialized] public System.Func<Vector2, float, float> Crawls;
    // From 0 to 1: how heavy the legs are.
    [System.NonSerialized] public float Heavy;
    // No running and no jumping with something big in both arms.
    [System.NonSerialized] public bool HasArmsFull;
    // The last frame in which a task had the mouse, and the feet: then the mouse moves the hands, and he does not walk.
    [System.NonSerialized] public int HandsTurnedAt = -2, FeetBracedAt = -2;
    // With others at something heavy: this fast, however he walks. 0 is by himself.
    [System.NonSerialized] public float Pace;
    // A full bag on the back.
    [System.NonSerialized] public bool MayNotRun;

    public Physique Physique => Physique.Of(Who);
    public float EyeHeight => Physique.Eye;
    public Vector3 Speed => went;
    public float Crouched => Seated > 0f ? 0f : Mathf.InverseLerp(Physique.Tall, Physique.Low, height);
    public bool InAir => sinceGround > Forgiven;
    public bool Works => isWorking || held != null && held.IsHeld;
    public BodyState State => new BodyState { Place = transform.position, Turn = transform.eulerAngles.y, Up = pitch, Crouched = Crouched, InAir = InAir, Works = Works, Speed = speed, Wish = wish };

    CharacterController body;
    Vector3 speed, went, wish;
    // Only of a body that is moved on another computer.
    bool isWorking;
    bool isRunning, isCrouching;
    readonly Stride stride = new Stride();
    float height, pitch, fall, bob, climb, sinceGround, sinceJumpKey = 1f, dip, dipSpeed, stumbling;
    float blocked;
    int walkedAt = -1;
    string told = "";
    int toldAt = -1;

    // At the bottom of the screen, with the keys as Prompts writes them, and what kind of thing it is about.
    public string Line { get; private set; } = "";
    public string About { get; private set; } = "";
    // A hint, for this frame.
    public string Told => toldAt == Time.frameCount ? told : "";

    // What the hands are at, and where they hold it.
    IUsable held, aimed;
    public IUsable Aimed => aimed;
    Transform heldAt;
    Collider past;
    Vector3 grip;
    float heldFor, untilAgain, leaning;
    WayOut wayOut;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        wayOut = new WayOut(body, Physique);
        body.radius = Physique.Radius;
        body.skinWidth = Skin;
        body.stepOffset = StepHeight;
        body.minMoveDistance = 0f;
        height = Physique.Tall;
        Pose();
        Settings.Apply();
    }

    void Start()
    {
        Tune.Slider("Player/Walk", () => WalkSpeed, v => WalkSpeed = v, 0f, 6f);
        Tune.Slider("Player/Run", () => SprintSpeed, v => SprintSpeed = v, 0f, 10f);
        Tune.Slider("Player/Crouch", () => CrouchSpeed, v => CrouchSpeed = v, 0f, 4f);
        Tune.Slider("Player/Starting", () => Starting, v => Starting = v, 1f, 40f);
        Tune.Slider("Player/Stopping", () => Stopping, v => Stopping = v, 1f, 40f);
        Tune.Slider("Player/Jump height", () => JumpHeight, v => JumpHeight = v, 0f, 2f);
        Tune.Slider("Player/Head bob", () => Bobbing, v => Bobbing = v, 0f, 3f);
        Tune.Slider("Player/Mouse", () => Sensitivity, v => Sensitivity = v, 0.01f, 0.4f);
        Physique.AddTo("The IT nerd", Physique.Thin);
        Physique.AddTo("The big one", Physique.Big);
        Physique.AddTo("The tiny tourist", Physique.Small);
        Physique.AddTo("The gym bro", Physique.Broad);
    }

    void Update()
    {
        if (!HasControl)
        {
            LetGo();
            Say("");
            return;
        }
        if (Time.frameCount - HandsTurnedAt > 1) Look(Keys.Turn(Sensitivity, Time.deltaTime));
        Vector2 wish = Time.frameCount - FeetBracedAt > 1 ? Keys.Walk : Vector2.zero;
        if (Keys.Down(Do.Jump))
        {
            Jump();
            isCrouching = false;
        }
        isCrouching = Keys.Latch(isCrouching, Do.Crouch, Comforts.CrouchToggles.IsOn);
        // Standing still ends it, also when it was pressed once.
        isRunning = Keys.Latch(isRunning, Do.Run, Comforts.RunToggles.IsOn) && wish.y > 0f;
        Move(wish, isRunning, isCrouching, Time.deltaTime);
        if (IsTied || Crawls != null || Hunter.Now != null && Hunter.Now.IsHidden((int)Who))
        {
            LetGo();
            Say("");
        }
        else Touch(Keys.Down(Do.Use) && !Throwing.IsWinding);
    }

    // Puts the body somewhere at once. Turn and look up are in degrees.
    public void Place(Vector3 place, float turn, float up)
    {
        bool isSolid = body.enabled;
        body.enabled = false;
        transform.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        body.enabled = isSolid;
        isRunning = isCrouching = false;
        wayOut?.Forget();
        (speed, went, wish, fall, climb, bob, pitch) = (Vector3.zero, Vector3.zero, Vector3.zero, 0f, 0f, 0f, up);
        Pose();
    }

    // A body that is moved on another computer.
    public void Show(BodyState state, float delta)
    {
        Vector3 moved = state.Place - transform.position;
        // Somebody who is put elsewhere did not run there.
        went = moved.sqrMagnitude > 1f ? Vector3.zero : new Vector3(moved.x, 0f, moved.z) / delta;
        transform.SetPositionAndRotation(state.Place, Quaternion.Euler(0f, state.Turn, 0f));
        pitch = state.Up;
        height = Mathf.Lerp(Physique.Tall, Physique.Low, state.Crouched);
        sinceGround = state.InAir ? Forgiven + 1f : 0f;
        isWorking = state.Works;
        Pose();
    }

    // How far the mouse wants to turn now, for whoever moves the head himself.
    public static Vector2 Turning => Keys.Turn(Sensitivity, Time.deltaTime);

    // In degrees: x to the right, y up.
    public void Look(Vector2 turn)
    {
        transform.Rotate(0f, turn.x, 0f);
        pitch = Mathf.Clamp(pitch + turn.y, -SteepestLook, SteepestLook);
    }

    // Remembered for a moment, so that a key pressed just before landing still counts.
    public void Jump()
    {
        if (!HasArmsFull) sinceJumpKey = 0f;
    }

    // On his own feet, and moved by this computer.
    public bool Walks => Time.frameCount - walkedAt <= 1;

    // A door that comes past.
    public void StepAside(Vector3 step) => body.Move(step + (body.isGrounded ? Vector3.down * StepHeight : Vector3.zero));

    // A tug at the waist: half a step, and the knees give.
    public void Nudge(Vector3 push)
    {
        speed += push;
        Sink(0.07f);
    }

    // How hard the feet hold on, while something pulls. Crouching is bracing yourself.

    public void Stagger(float seconds)
    {
        stumbling = seconds;
        Sink(0.16f);
    }

    public bool IsStumbling => stumbling > 0f;

    // So fast that it comes this deep.
    void Sink(float deep) => dipSpeed = Mathf.Max(dipSpeed, deep * 2f * 2.718f / DipTime);

    // One moment of walking. The steer is x to the right and y forward, each from -1 to 1.
    public void Move(Vector2 steer, bool sprint, bool crouch, float delta)
    {
        if (delta <= 0f) return;
        if (Crawls != null)
        {
            Vector3 was = transform.position;
            float eyes = Crawls(steer, delta);
            (went, wish) = ((transform.position - was) / delta, transform.TransformDirection(steer.x, 0f, steer.y));
            (speed, fall, bob, climb, sinceGround, sinceJumpKey) = (went, 0f, 0f, 0f, 0f, 1f);
            height = Mathf.MoveTowards(height, eyes + Physique.Tall - EyeHeight, 3.2f * delta);
            Pose();
            return;
        }
        if (Seated > 0f)
        {
            (speed, went, wish, fall, bob, climb, sinceGround, sinceJumpKey) = (Vector3.zero, Vector3.zero, transform.TransformDirection(steer.x, 0f, steer.y), 0f, 0f, 0f, 0f, 1f);
            Pose();
            return;
        }
        // One frame between dying and watching the others.
        if (!body.enabled) return;
        walkedAt = Time.frameCount;
        bool isLow = crouch || height < Physique.Tall && IsBelowSomething();
        bool isSprinting = sprint && !isLow && !HasArmsFull && !MayNotRun && steer.y > 0f;
        height = Mathf.MoveTowards(height, isLow ? Physique.Low : Physique.Tall, 3.2f * delta);

        steer = Vector2.ClampMagnitude(steer, 1f);
        wish = transform.TransformDirection(steer.x, 0f, steer.y) * (isLow ? CrouchSpeed : Pace > 0f ? Pace : isSprinting ? SprintSpeed : WalkSpeed) * (1f - 0.8f * Heavy);
        stumbling -= delta;
        float grip = steer == Vector2.zero ? Stopping : Starting;
        speed = Vector3.MoveTowards(speed, wish, grip * (stumbling > 0f ? 0.3f : 1f) * delta);

        bool wasGrounded = body.isGrounded && fall >= 0f;
        sinceGround = wasGrounded ? 0f : sinceGround + delta;
        sinceJumpKey += delta;
        if (wasGrounded) fall = 0f;
        else fall += Gravity * (fall > 0f ? 1.5f : 1.15f) * delta;
        if (sinceJumpKey < Forgiven && sinceGround < Forgiven && fall >= 0f && !isLow)
        {
            fall = -Mathf.Sqrt(2f * Gravity * 1.15f * JumpHeight);
            (sinceGround, sinceJumpKey, wasGrounded) = (Forgiven + delta, 1f, false);
            Step(0.7f, Tread.Step);
        }
        float landing = fall;
        Vector3 before = transform.position;
        // On the ground it is pushed down a whole step, so it does not float off every stair on the way down.
        body.Move(speed * delta + Vector3.down * (wasGrounded ? StepHeight : fall * delta));
        Vector3 moved = transform.position - before;
        if ((body.collisionFlags & CollisionFlags.Above) != 0 && fall < 0f) fall = 0f;
        // The knees give way for a moment after a fall.
        if (!wasGrounded && body.isGrounded && landing > 1.5f)
        {
            Sink(Mathf.Min(0.16f, landing * 0.035f));
            Step(1f, Tread.Run);
        }
        dip = Mathf.SmoothDamp(dip, 0f, ref dipSpeed, DipTime, 100f, delta);

        // The eye glides over the stairs instead of jumping up every step.
        if (wasGrounded) climb -= moved.y;
        climb = Mathf.Clamp(climb * Mathf.Exp(-10f * delta), -0.35f, 0.35f);

        moved.y = 0f;
        went = moved / delta;
        bool isWalking = body.isGrounded && moved.magnitude > 0.2f * delta;
        bob = Mathf.Lerp(bob, !isWalking ? 0f : isLow ? 0.012f : isSprinting ? 0.04f : 0.02f, 1f - Mathf.Exp(-8f * delta));
        if (bob < 0.0005f) stride.Stand();
        stride.Walk(isWalking ? moved.magnitude : 0f, isLow ? 0.6f : isSprinting ? 1.2f : 0.8f, delta);
        if (wayOut.Look(steer != Vector2.zero, height, delta, out Vector3 spot, out bool mustDuck))
        {
            Place(spot, transform.eulerAngles.y, pitch);
            height = mustDuck ? Physique.Low : Physique.Tall;
        }
        Pose();
    }

    // Somebody else walks. In the air, because the feet stand on nothing.
    bool IsBelowSomething() => Physics.SphereCast(transform.position + Vector3.up * (body.radius + Skin), body.radius * 0.9f, Vector3.up, out _, Physique.Tall - body.radius * 1.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

    // How far the steps move the eye, seen from the body.
    public Vector3 Sway => stride.Sway * (Settings.CalmCamera.IsOn ? 0f : bob * Bobbing);

    void Pose()
    {
        // The skin around the body counts for what it fits under.
        body.height = height - Skin * 2f;
        body.center = Vector3.up * (height / 2f);
        // With the whole weight against it.
        leaning = Mathf.MoveTowards(leaning, held != null && held.IsHeld ? 1f : 0f, Time.deltaTime * 4f);
        float moving = Settings.CalmCamera.IsOn ? 0f : 1f;
        Eye.localPosition = Sway + new Vector3(0f, (Seated > 0f ? Seated : EyeHeight - (Physique.Tall - height)) + climb - dip * moving - 0.07f * leaning, 0.08f * leaning);
        if (EyeAt.HasValue) Eye.position = EyeAt.Value;
        Eye.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
    }

    void Step(float loudness, Tread tread) => Mixer.Here.Step(transform.position, loudness, tread, Physique.Pitch);

    // A foot that is seen comes down, 0 is the left one. Also of a body that is moved on another computer.
    public void Landed(int foot)
    {
        stride.Landed(foot);
        if (Visitors.Quacks(this)) Mixer.Here.Play("Visitor quack", transform.position, 0.45f);
        float pace = went.magnitude;
        if (Crouched > 0.5f) Step(0.12f, Tread.Creep);
        else Step(Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(0.5f, SprintSpeed, pace)), pace > (WalkSpeed + SprintSpeed) / 2f ? Tread.Run : Tread.Step);
    }

    void Touch(bool isUsing)
    {
        Collider solid = null;
        Vector3 place = Vector3.zero;
        IUsable usable = aimed = held ?? Aim(out solid, out place);
        string prompt = usable == null ? "" : usable.Prompt;
        if (prompt != "" && Trips.Refuses(usable)) (prompt, usable) = (Prompts.No("Your hands do not listen"), null);
        blocked = wish != Vector3.zero && went.magnitude < 0.25f * wish.magnitude ? blocked + Time.deltaTime : 0f;
        if (prompt == "" && blocked > BlockedAfter) Say("", WayOn(), "way");
        else Say(Prompts.Words(prompt), Prompts.Line(prompt, usable != null && usable.IsHeld), prompt == "" || Prompts.IsRefusal(prompt) ? "" : (usable.IsHeld ? "hold " : "") + prompt.Split(' ')[0]);
        if (held != null) Hold();
        else if (isUsing && usable != null) Begin(usable, solid, place);
    }

    // The thing in reach that is nearest to the middle of the view and in sight. How tall this body is makes no difference.
    IUsable Aim(out Collider best, out Vector3 place)
    {
        (best, place) = (null, Vector3.zero);
        IUsable found = null;
        float least = TouchRules.Wide, half = (TouchRules.Above + TouchRules.Below) / 2f;
        Vector3 feet = transform.position;
        IUsable ahead = Physics.Raycast(Eye.position, Eye.forward, out RaycastHit hit, TouchRules.Along(Eye.forward), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.GetComponentInParent<IUsable>() : null;
        int count = Physics.OverlapBoxNonAlloc(feet + Vector3.up * (TouchRules.Above - half), new Vector3(TouchRules.Far, half, TouchRules.Far), around, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider solid = around[i];
            IUsable usable = solid.transform == transform ? null : solid.GetComponentInParent<IUsable>();
            string prompt = usable == null ? "" : usable.Prompt;
            if (prompt == "") continue;
            float later = (Prompts.IsRefusal(prompt) ? TouchRules.Refused : 0f) - (usable == ahead ? TouchRules.Ahead : usable == aimed ? TouchRules.Stays : 0f);
            Vector3 near = InView(solid);
            // Is the best of it hidden, then its middle or its nearest side.
            for (int k = 0; k < 3; k++)
            {
                Vector3 at = k == 0 ? near : k == 1 ? solid.bounds.center : Nearest(solid, Eye.position);
                float off = TouchRules.Off(Eye.InverseTransformPoint(StrangeHall.Seen(at))) + later;
                if (off >= least || !TouchRules.IsInReach(feet, at) || !IsInSight(solid, usable, at)) continue;
                (least, found, best, place) = (off, usable, solid, near);
                break;
            }
        }
        return found;
    }

    // Where a thing comes closest to the middle of the view, as far as the hands go.
    Vector3 InView(Collider solid)
    {
        Vector3 eye = Eye.position, ahead = Eye.forward, near = solid.bounds.center;
        float most = TouchRules.Along(ahead);
        for (int i = 0; i < 4; i++) near = Nearest(solid, eye + ahead * Mathf.Clamp(Vector3.Dot(near - eye, ahead), 0f, most));
        return near;
    }

    static Vector3 Nearest(Collider solid, Vector3 place) => solid is CharacterController ? solid.bounds.ClosestPoint(place) : solid.ClosestPoint(place);

    // Never through a wall or a door. People, and what the thing lies in, are not in the way.
    bool IsInSight(Collider solid, IUsable usable, Vector3 place)
    {
        Vector3 way = place - Eye.position;
        int count = Physics.RaycastNonAlloc(Eye.position, way, between, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider first = between[i].collider;
            if (first is CharacterController) continue;
            IUsable other = first.GetComponentInParent<IUsable>();
            if (other == usable) continue;
            if (other is Door || other is ShutDoor || (Nearest(solid, between[i].point) - between[i].point).magnitude > TouchRules.Lies) return false;
        }
        return true;
    }

    void Begin(IUsable usable, Collider solid, Vector3 place)
    {
        if (!usable.IsHeld && usable.More == "")
        {
            usable.Use(this);
            return;
        }
        (held, heldAt, grip, heldFor, untilAgain) = (usable, solid.transform, solid.transform.InverseTransformPoint(place), 0f, 0f);
        // What he touches is a box in the air, and it would keep him away from what he works at.
        if (usable is Handle) Physics.IgnoreCollision(past = solid, body);
        Hold();
    }

    void Hold()
    {
        bool isDown = Keys.Held(Do.Use);
        heldFor += Time.deltaTime;
        if (heldAt == null || !held.IsHeld && held.More == "")
        {
            Drop();
            return;
        }
        if (!held.IsHeld)
        {
            if (isDown && heldFor < Tap) return;
            IUsable what = held;
            Drop();
            if (isDown) what.UseMore(this);
            else what.Use(this);
            return;
        }
        // A short press gives a short push.
        if (!isDown && heldFor > LeastPush || (heldAt.TransformPoint(grip) - Eye.position).magnitude > HandsReach)
        {
            LetGo();
            return;
        }
        untilAgain -= Time.deltaTime;
        if (untilAgain > 0f) return;
        untilAgain = PushAgain;
        held.Use(this);
    }

    void Drop()
    {
        held = null;
        if (past != null && past.enabled && past.gameObject.activeInHierarchy) Physics.IgnoreCollision(past, body, false);
        past = null;
    }

    void LetGo()
    {
        if (held == null) return;
        IUsable what = held;
        Drop();
        if (heldAt != null && what.IsHeld) what.LetGo(this);
    }

    // Walks against something: the key that gets this body below it or onto it.
    string WayOn()
    {
        if (Seated > 0f || InAir) return "";
        if (Crouched < 0.1f && IsOpen(Skin, Physique.Low)) return $"{Prompts.Key(Do.Crouch)}{(Comforts.CrouchToggles.IsOn ? " " : " hold: ")}Crouch";
        return !HasArmsFull && IsOpen(JumpHeight, JumpHeight + Physique.Tall) ? $"{Prompts.Key(Do.Jump)} Jump" : "";
    }

    bool IsOpen(float from, float to)
    {
        float round = body.radius * 0.95f;
        Vector3 feet = transform.position;
        return !Physics.CapsuleCast(feet + Vector3.up * (from + round), feet + Vector3.up * (to - round), round, wish.normalized, Ahead, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    public void Say(string words) => Say(words, words, "");

    void Say(string words, string line, string about)
    {
        if (line == Line) return;
        (Line, About, Hint.text, Hint.enabled) = (line, line == "" ? "" : about, words, false);
    }

    // The first one of a frame counts.
    public void Tell(string words)
    {
        if (Told == "") (told, toldAt) = (words, Time.frameCount);
    }
}
