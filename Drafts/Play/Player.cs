using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

// Anything that can be touched. Needs a solid collider on itself or on a child.
public interface IUsable
{
    string Prompt { get; }
    void Use(Player player);
}

// A body in first person. With HasControl it listens to this keyboard and mouse; without, whoever else drives it calls Look and Move.
[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    public const float WalkSpeed = 2.3f, SprintSpeed = 4.3f, CrouchSpeed = 1.1f;
    const float Skin = 0.03f, StepHeight = 0.3f;
    const float Starting = 9f, Stopping = 7f, Gravity = 9.81f;
    const float JumpHeight = 0.62f, Forgiven = 0.12f;
    const float Sensitivity = 0.09f, SteepestLook = 85f, Reach = 2.2f;
    const float RingInside = 5.6f, RingOutside = 7f;
    static readonly Vector2 RingMiddle = new Vector2(0f, 9f);

    public Speaker Who = Speaker.Driver;
    public Transform Eye;
    public AudioClip[] Wood, Stone;
    public AudioSource Feet;
    public Text Hint;
    public bool HasControl;

    // Set while tied to somebody.
    [System.NonSerialized] public Chain Chain;

    public Physique Physique => Physique.Of(Who);
    public float EyeHeight => Physique.Eye;
    public Vector3 Speed => went;
    public float Crouched => Mathf.InverseLerp(Physique.Tall, Physique.Low, height);
    public bool InAir => sinceGround > Forgiven;
    public BodyState State => new BodyState { Place = transform.position, Turn = transform.eulerAngles.y, Up = pitch, Crouched = Crouched, InAir = InAir };

    CharacterController body;
    AudioClip lastStep;
    Vector3 speed, went;
    float height, pitch, fall, stride, bob, climb, sinceGround, sinceJumpKey = 1f, dip;
    bool isCursorFree;
    string said = "";

    void Awake()
    {
        body = GetComponent<CharacterController>();
        body.radius = Physique.Radius;
        body.skinWidth = Skin;
        body.stepOffset = StepHeight;
        body.minMoveDistance = 0f;
        height = Physique.Tall;
        Pose();
    }

    void Update()
    {
        if (!HasControl)
        {
            Say("");
            return;
        }
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool isClicked = mouse.leftButton.wasPressedThisFrame, wasFree = isCursorFree;
        if (keys.escapeKey.wasPressedThisFrame) isCursorFree = true;
        else if (isClicked) isCursorFree = false;
        Cursor.lockState = isCursorFree ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isCursorFree;
        // The click that locks the cursor again does not touch anything.
        if (isCursorFree || wasFree)
        {
            Move(Vector2.zero, false, false, Time.deltaTime);
            Say("");
            return;
        }
        Look(mouse.delta.ReadValue() * Sensitivity);
        // Keys are named by their place on a qwerty keyboard, so this is ZQSD on azerty.
        var wish = new Vector2(Axis(keys.aKey, keys.leftArrowKey, keys.dKey, keys.rightArrowKey), Axis(keys.sKey, keys.downArrowKey, keys.wKey, keys.upArrowKey));
        if (keys.spaceKey.wasPressedThisFrame) Jump();
        // C as well, because Ctrl together with a letter is a shortcut in the editor.
        Move(wish, keys.shiftKey.isPressed, keys.ctrlKey.isPressed || keys.cKey.isPressed, Time.deltaTime);
        if (keys.rKey.wasPressedThisFrame && Chain != null) Chain.Tug(this);
        Touch(isClicked || keys.eKey.wasPressedThisFrame);
    }

    static float Axis(KeyControl less, KeyControl lessToo, KeyControl more, KeyControl moreToo) => (more.isPressed || moreToo.isPressed ? 1f : 0f) - (less.isPressed || lessToo.isPressed ? 1f : 0f);

    // Puts the body somewhere at once. Turn and look up are in degrees.
    public void Place(Vector3 place, float turn, float up)
    {
        body.enabled = false;
        transform.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        body.enabled = true;
        (speed, went, fall, climb, bob, pitch) = (Vector3.zero, Vector3.zero, 0f, 0f, 0f, up);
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
        Pose();
    }

    // In degrees: x to the right, y up.
    public void Look(Vector2 turn)
    {
        transform.Rotate(0f, turn.x, 0f);
        pitch = Mathf.Clamp(pitch + turn.y, -SteepestLook, SteepestLook);
    }

    // Remembered for a moment, so that a key pressed just before landing still counts.
    public void Jump() => sinceJumpKey = 0f;

    // A tug at the waist: half a step, and the knees give.
    public void Nudge(Vector3 push)
    {
        speed += push;
        dip = 0.07f;
    }

    // One moment of walking. The wish is x to the right and y forward, each from -1 to 1.
    public void Move(Vector2 wish, bool sprint, bool crouch, float delta)
    {
        if (delta <= 0f) return;
        bool isLow = crouch || height < Physique.Tall && IsBelowSomething();
        bool isSprinting = sprint && !isLow && wish.y > 0f;
        height = Mathf.MoveTowards(height, isLow ? Physique.Low : Physique.Tall, 3.2f * delta);

        wish = Vector2.ClampMagnitude(wish, 1f);
        Vector3 wanted = transform.TransformDirection(wish.x, 0f, wish.y) * (isLow ? CrouchSpeed : isSprinting ? SprintSpeed : WalkSpeed);
        speed = Vector3.MoveTowards(speed, wanted, (wish == Vector2.zero ? Stopping : Starting) * delta);
        if (Chain != null) speed = Chain.Hold(this, speed);

        bool wasGrounded = body.isGrounded && fall >= 0f;
        sinceGround = wasGrounded ? 0f : sinceGround + delta;
        sinceJumpKey += delta;
        if (wasGrounded) fall = 0f;
        else fall += Gravity * (fall > 0f ? 1.5f : 1.15f) * delta;
        if (sinceJumpKey < Forgiven && sinceGround < Forgiven && fall >= 0f && !isLow)
        {
            fall = -Mathf.Sqrt(2f * Gravity * 1.15f * JumpHeight);
            (sinceGround, sinceJumpKey, wasGrounded) = (Forgiven + delta, 1f, false);
            Step(0.7f);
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
            dip = Mathf.Min(0.16f, landing * 0.035f);
            Step(1f);
        }
        dip *= Mathf.Exp(-9f * delta);

        // The eye glides over the stairs instead of jumping up every step.
        if (wasGrounded) climb -= moved.y;
        climb = Mathf.Clamp(climb * Mathf.Exp(-10f * delta), -0.35f, 0.35f);

        moved.y = 0f;
        went = moved / delta;
        bool isWalking = body.isGrounded && moved.magnitude > 0.2f * delta;
        bob = Mathf.Lerp(bob, !isWalking ? 0f : isLow ? 0.012f : isSprinting ? 0.04f : 0.02f, 1f - Mathf.Exp(-8f * delta));
        if (bob < 0.0005f) stride = 0.5f;
        float next = stride + moved.magnitude / (isLow ? 0.6f : isSprinting ? 1.2f : 0.8f);
        if (body.isGrounded && Mathf.Floor(next) > Mathf.Floor(stride)) Step(isLow ? 0.3f : isSprinting ? 1f : 0.6f);
        stride = next % 2f;
        Pose();
    }

    bool IsBelowSomething() => Physics.SphereCast(transform.position + Vector3.up * (body.radius + Skin), body.radius * 0.9f, Vector3.up, out _, Physique.Tall - body.radius * 1.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

    // The head is at its lowest when a foot lands, and leans from one leg to the other.
    void Pose()
    {
        // The skin around the body counts for what it fits under.
        body.height = height - Skin * 2f;
        body.center = Vector3.up * (height / 2f);
        Eye.localPosition = new Vector3(Mathf.Sin(stride * Mathf.PI) * bob * 0.6f, EyeHeight - (Physique.Tall - height) + climb - dip - Mathf.Cos(stride * Mathf.PI * 2f) * bob, 0f);
        Eye.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
    }

    void Step(float loudness)
    {
        AudioClip[] clips = IsOnStone() ? Stone : Wood;
        int last = System.Array.IndexOf(clips, lastStep);
        lastStep = clips[last < 0 ? Random.Range(0, clips.Length) : (last + Random.Range(1, clips.Length)) % clips.Length];
        Feet.pitch = Random.Range(0.9f, 1.1f);
        Feet.PlayOneShot(lastStep, loudness * Random.Range(0.9f, 1.1f));
    }

    // The stairs stand over a part of the ring, so only at the height of the floor.
    bool IsOnStone()
    {
        Vector3 place = transform.position;
        float distance = Vector2.Distance(new Vector2(place.x, place.z), RingMiddle);
        return place.y < 0.1f && distance > RingInside && distance < RingOutside;
    }

    void Touch(bool isUsing)
    {
        IUsable usable = Physics.Raycast(Eye.position, Eye.forward, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.GetComponentInParent<IUsable>() : null;
        bool isTooHigh = usable != null && hit.collider.bounds.min.y - transform.position.y > Physique.High;
        Say(usable == null ? "" : isTooHigh ? "Too high" : usable.Prompt);
        if (isUsing && usable != null && !isTooHigh) usable.Use(this);
    }

    public void Say(string words)
    {
        if (words == said) return;
        said = words;
        Hint.text = words;
    }
}
