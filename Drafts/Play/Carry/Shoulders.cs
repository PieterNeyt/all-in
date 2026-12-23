using UnityEngine;
using UnityEngine.InputSystem;

// The IT nerd on the shoulders of the big one. The one below walks, sees less and holds the shins; the one above reaches what nobody reaches alone.
// Before OwnBody, so that the body above is in its place before it is shown.
[DefaultExecutionOrder(-15)]
public class Shoulders : MonoBehaviour
{
    public const int Below = 0, Above = 1;
    const float Lies = 1.6f, Glide = 0.3f, Lintel = 0.12f, Elsewhere = 2.5f;
    static float Raise = 0.45f, Aside = 0.1f, Roll = 5f;

    public Partner Partner;
    public Carrying Carrying;
    // Hangs over the eyes of whoever is below.
    public GameObject Hem;

    readonly Wobble wobble = new Wobble();
    float lying, climbing, turn, wasTurn, fallWay, ledBy;
    Vector2 steer;
    Vector3 last, from;
    bool isLeading, isFast, isRolled;

    public bool IsLifted { get; private set; }
    // Put somewhere else by the story while up there.
    public bool IsApart { get; private set; }
    public bool IsLying => lying > 0f;
    public float Wobbling => wobble.Now;
    public bool HasRoom => !IsLying && Carrier.Crouched < 0.1f && !Carrier.InAir && !Rider.InAir;

    Player Carrier => Stage.Bodies[Below];
    Player Rider => Stage.Bodies[Above];
    bool IsAlone => Partner.enabled;
    Camera View => Stage.View;

    static NetStage Stage => NetStage.Now;

    bool IsMoved(Player player) => player == Stage.Me || IsAlone;

    Walker WalkerOf(int i) => Partner.Chain.Bodies[i].Gait.Walker;

    void Start()
    {
        foreach (Player body in Stage.Bodies) body.Shoulders = this;
        // In the corner of the eyes, and nobody walks into it.
        Hem.transform.SetParent(View.transform, false);
        Hem.SetActive(false);
        Tune.Slider("Shoulders/How high (m)", () => Raise, v => Raise = v, 0f, 1f);
        Tune.Slider("Shoulders/Sways aside (m)", () => Aside, v => Aside = v, 0f, 0.4f);
        Tune.Slider("Shoulders/Rolls (degrees)", () => Roll, v => Roll = v, 0f, 20f);
        Tune.Slider("Shoulders/Safe speed (m/s)", () => Wobble.Safe, v => Wobble.Safe = v, 0f, 5f);
        Tune.Slider("Shoulders/Running", () => Wobble.Runs, v => Wobble.Runs = v, 0f, 1f);
        Tune.Slider("Shoulders/Turning", () => Wobble.Turns, v => Wobble.Turns = v, 0f, 2f);
        Tune.Slider("Shoulders/Calms down", () => Wobble.Calms, v => Wobble.Calms = v, 0f, 1f);
        Tune.Text("Shoulders/Wobble", () => IsLifted ? wobble.Now.ToString("0.00") : "nobody is up", this);
    }

    public void Up()
    {
        (IsLifted, IsApart, climbing, isLeading) = (true, false, 0f, false);
        from = last = Rider.transform.position;
        turn = wasTurn = Carrier.transform.eulerAngles.y;
        wobble.Begin();
        Rider.GetComponent<CharacterController>().enabled = false;
        Mixer.Here.Play("Rug lifted", Carrier.transform.position, 0.5f);
    }

    public void Down(bool isFall)
    {
        IsLifted = false;
        Rider.GetComponent<CharacterController>().enabled = true;
        // A collider that was off forgets whom it may touch.
        Physics.IgnoreCollision(Carrier.GetComponent<CharacterController>(), Rider.GetComponent<CharacterController>());
        if (IsMoved(Rider) && !IsApart) Rider.Place(Beside(isFall), Rider.transform.eulerAngles.y, Rider.State.Up);
        if (!isFall) return;
        (lying, fallWay) = (Lies, Carrier.transform.eulerAngles.y % 2f < 1f ? 1f : -1f);
        Mixer.Here.Play("Body dragged", Carrier.transform.position, 0.6f).pitch = 1.4f;
        Mixer.Here.Play("Creak", Carrier.transform.position, 0.8f).pitch = 1.5f;
    }

    // Next to the one below, where a whole body fits: a fall goes forward, climbing down goes to the back.
    Vector3 Beside(bool isAhead)
    {
        Vector3 middle = Carrier.transform.position + Vector3.up * 0.8f;
        foreach (float angle in new[] { 0f, 40f, -40f, 90f, -90f, 180f })
        {
            Vector3 way = Quaternion.Euler(0f, isAhead ? angle : angle + 180f, 0f) * Carrier.transform.forward;
            if (Physics.SphereCast(middle, Rider.Physique.Radius, way, out RaycastHit hit, 0.75f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController)) continue;
            if (Physics.Raycast(middle + way * 0.75f, Vector3.down, out RaycastHit floor, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return floor.point;
        }
        return Carrier.transform.position;
    }

    // Asked by everybody who walks. True: this one sits, and only this much height fits under the ceiling.
    public bool Sits(Player who, ref Vector2 wish, ref bool sprint, ref bool crouch, float delta, out float fits)
    {
        fits = 0f;
        // Nobody gets up at once.
        if (IsLying) (wish, sprint, crouch) = (Vector2.zero, false, true);
        if (!IsLifted || IsApart) return false;
        if (who == Rider)
        {
            (steer, isFast) = (wish, sprint);
            fits = Mathf.Clamp(Ceiling() - Raise - Lintel, who.Physique.Low, who.Physique.Tall);
            return true;
        }
        crouch = false;
        if (!IsAlone || who == Stage.Me) return false;
        // The computer goes where the one above looks.
        turn = Mathf.MoveTowardsAngle(turn, Rider.transform.eulerAngles.y, 150f * delta);
        who.transform.rotation = Quaternion.Euler(0f, turn, 0f);
        (wish, sprint) = (steer, isFast);
        return false;
    }

    // Also a little ahead, so that a lintel comes as no surprise.
    float Ceiling()
    {
        const float Thick = 0.18f;
        float free = Raise + Rider.Physique.Tall + Lintel, low = Carrier.Physique.Tall - 0.3f, most = free - low;
        foreach (float ahead in new[] { 0f, 0.35f })
            if (Physics.SphereCast(Carrier.transform.position + Carrier.Speed * ahead + Vector3.up * low, Thick, Vector3.up, out RaycastHit hit, most, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController)) free = Mathf.Min(free, low + Thick + hit.distance);
        return free;
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        lying -= delta;
        if (!IsLifted) return;
        IsApart |= (Rider.transform.position - last).magnitude > Elsewhere;
        if (IsApart) return;
        climbing = Mathf.MoveTowards(climbing, 1f, delta / Glide);
        float now = Carrier.transform.eulerAngles.y;
        wobble.Go(Carrier.Speed.magnitude, Mathf.DeltaAngle(wasTurn, now) / delta, Carrier.InAir, delta);
        wasTurn = now;
        Vector3 seat = Carrier.transform.position + Vector3.up * Raise + Carrier.transform.right * (Wobble.Sway(wobble.Now, Time.time) * Aside);
        Rider.transform.position = last = Vector3.Lerp(from, seat, Mathf.SmoothStep(0f, 1f, climbing));
        // Up there you turn along with whoever is below, unless you are the one who steers.
        bool isLed = IsMoved(Rider) && !(IsAlone && Stage.Me == Rider);
        if (isLed && isLeading) Rider.transform.Rotate(0f, Mathf.DeltaAngle(ledBy, now), 0f);
        (isLeading, ledBy) = (isLed, now);
    }

    // After the bodies have been shown: arms and legs, and the camera of whoever plays here.
    public void Pose()
    {
        bool isBelow = IsLifted && Stage.Me == Carrier;
        if (Hem.activeSelf != isBelow) Hem.SetActive(isBelow);
        if (IsLifted && !IsApart) Ride();
        if (IsLying) Tumble();
        if (IsLifted || IsLying) Look();
        else if (isRolled)
        {
            isRolled = false;
            View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
    }

    void Ride()
    {
        Walker below = WalkerOf(Below), above = WalkerOf(Above);
        Vector3 forward = below.transform.forward, right = below.transform.right, head = below.Head.position;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 shin = head + right * side * 0.17f + forward * 0.24f + Vector3.down * 0.34f;
            above.Legs[i].Reach(shin, forward + right * side * 0.35f, forward);
            above.Legs[i].End.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(28f, side * 8f, 0f);
            if (Carrying.IsFree(Below, i)) below.Hand(i, shin + Vector3.up * 0.09f + forward * 0.05f, 0.8f);
            // Holds on to the head, and rather with both hands.
            if (Carrying.IsFree(Above, i)) above.Hand(i, head + Vector3.up * 0.22f + right * side * 0.1f + forward * 0.08f, 0.6f);
        }
    }

    // How far down, from 0 to 1.
    float Lying => Mathf.SmoothStep(0f, 1f, Mathf.Min((Lies - lying) / 0.25f, lying / 0.45f));

    // Both on their side, legs still walking.
    void Tumble()
    {
        for (int i = 0; i < 2; i++)
        {
            Walker walker = WalkerOf(i);
            Transform body = Stage.Bodies[i].transform;
            walker.transform.RotateAround(body.position, body.forward, (i == Below ? 78f : -78f) * fallWay * Lying);
            walker.transform.position += Vector3.up * Stage.Bodies[i].Physique.Radius * 0.8f * Lying;
            for (int leg = 0; leg < 2; leg++) walker.Legs[leg].Lower.Rotate(Mathf.Sin(Time.time * 17f + leg * Mathf.PI) * 28f * Lying, 0f, 0f);
        }
    }

    void Look()
    {
        Player me = Stage.Me;
        // Still on its way to the other body.
        if (View.transform.parent != me.Eye) return;
        isRolled = true;
        float roll = IsLifted ? Wobble.Sway(wobble.Now, Time.time) * Roll * (me == Rider ? 1.6f : 1f) : 0f, down = 0f;
        if (IsLying)
        {
            roll = (me == Carrier ? 62f : -62f) * fallWay * Lying;
            // As low as a cheek on the carpet.
            down = Mathf.Max(0f, me.Eye.position.y - me.transform.position.y - 0.28f) * Lying;
        }
        View.transform.SetPositionAndRotation(me.Eye.position + Vector3.down * down, me.Eye.rotation * Quaternion.Euler(0f, 0f, Settings.CalmCamera.IsOn ? 0f : roll));
    }

    // Space jumps off, crouching puts down.
    public bool WantsDown()
    {
        Keyboard keys = Keyboard.current;
        return Stage.Me == Rider ? keys.spaceKey.wasPressedThisFrame : keys.ctrlKey.wasPressedThisFrame || keys.cKey.wasPressedThisFrame;
    }
}
