using UnityEngine;

// The IT nerd on the shoulders of the big one. The one below walks; the one above looks where they like and reaches what nobody reaches alone.
// Nothing here turns or rolls the eyes of somebody else: what sways are the bodies, not the cameras.
// Before OwnBody, so that the body above is in its place before it is shown.
[DefaultExecutionOrder(-15)]
public class Shoulders : MonoBehaviour
{
    public const int Below = 0, Above = 1;
    const float Lies = 1.1f, Glide = 0.45f, Lintel = 0.12f, Elsewhere = 2.5f, Twist = 40f, Neck = 75f, Behind = 0.12f, Step = 0.35f;
    static float Raise = 0.45f, Roll = 9f;

    public Partner Partner;
    public Carrying Carrying;

    readonly Wobble wobble = new Wobble();
    float lying, climbing, turn, wasTurn, fallWay, high;
    Vector2 steer;
    Vector3 last, from;
    bool isFast, isRolled, isHidden;
    Renderer[] rider;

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
        rider = WalkerOf(Above).GetComponentsInChildren<Renderer>(true);
        Tune.Slider("Shoulders/How high (m)", () => Raise, v => Raise = v, 0f, 1f);
        Tune.Slider("Shoulders/The one above sways (degrees)", () => Roll, v => Roll = v, 0f, 20f);
        Tune.Slider("Shoulders/Safe speed (m/s)", () => Wobble.Safe, v => Wobble.Safe = v, 0f, 5f);
        Tune.Slider("Shoulders/Running", () => Wobble.Runs, v => Wobble.Runs = v, 0f, 1f);
        Tune.Slider("Shoulders/Turning", () => Wobble.Turns, v => Wobble.Turns = v, 0f, 2f);
        Tune.Slider("Shoulders/Calms down", () => Wobble.Calms, v => Wobble.Calms = v, 0f, 1f);
        Tune.Text("Shoulders/Wobble", () => IsLifted ? wobble.Now.ToString("0.00") : "nobody is up", this);
    }

    public void Up()
    {
        (IsLifted, IsApart, climbing, high) = (true, false, 0f, Carrier.transform.position.y);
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
        // The guest sees the other body late, which looks the same.
        if (IsMoved(Rider) || Session.Decides) IsApart |= (Rider.transform.position - last).magnitude > Elsewhere;
        if (IsApart) return;
        climbing = Mathf.MoveTowards(climbing, 1f, delta / Glide);
        float now = Carrier.transform.eulerAngles.y;
        wobble.Go(Carrier.Speed.magnitude, Mathf.DeltaAngle(wasTurn, now) / delta, Carrier.InAir, delta);
        wasTurn = now;
        // Up there you glide over the stairs, as the eyes of whoever walks do.
        Vector3 seat = Carrier.transform.position;
        high = seat.y + Mathf.Clamp((high - seat.y) * Mathf.Exp(-10f * delta), -Step, Step);
        seat.y = high + Raise;
        Rider.transform.position = last = Vector3.Lerp(from, seat, Mathf.SmoothStep(0f, 1f, climbing));
    }

    // After the bodies have been shown: arms and legs, and the camera of whoever plays here.
    public void Pose()
    {
        // From below you would look out from inside their trousers.
        if (isHidden != (IsLifted && Stage.Me == Carrier))
        {
            isHidden = !isHidden;
            foreach (Renderer part in rider) part.forceRenderingOff = isHidden;
        }
        if (IsLifted && !IsApart) Ride();
        if (IsLying) Tumble();
        if (IsLying) Look();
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
        Seat(below, above, forward);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 shin = head + right * side * 0.17f + forward * 0.24f + Vector3.down * 0.34f;
            above.Legs[i].Reach(shin, forward + right * side * 0.35f, forward);
            above.Legs[i].End.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(28f, side * 8f, 0f);
            if (!isHidden && Carrying.IsFree(Below, i)) below.Hand(i, shin + Vector3.up * 0.09f + forward * 0.05f, 0.8f);
            // Holds on to the head, and rather with both hands.
            if (Carrying.IsFree(Above, i)) above.Hand(i, head + Vector3.up * 0.22f + right * side * 0.1f + forward * 0.08f, 0.6f);
        }
    }

    // The hips go where the one below goes, whatever the head looks at: otherwise the legs turn through the neck below.
    void Seat(Walker below, Walker above, Vector3 forward)
    {
        float ahead = below.transform.eulerAngles.y, now = above.transform.eulerAngles.y, turned = ahead + Mathf.Clamp(Mathf.DeltaAngle(ahead, now), -Twist, Twist);
        Quaternion look = above.Head.rotation;
        float chin = above.Head.position.y, spine = (above.Head.position - above.Body.position).magnitude;
        above.transform.RotateAround(Rider.transform.position, Vector3.up, Mathf.DeltaAngle(now, turned));
        // Your own body stays below your own eyes. Others see it sit on the neck, and bend forward under a lintel instead of sinking.
        if (Stage.Me != Rider)
        {
            Vector3 seat = below.Head.position - forward * Behind;
            seat.y = Mathf.Max(above.Body.position.y, seat.y);
            above.transform.position += seat - above.Body.position;
            float bent = Mathf.Acos(Mathf.Clamp((chin - seat.y) / spine, 0.35f, 1f)) * Mathf.Rad2Deg;
            above.Body.rotation = Quaternion.Euler(0f, turned, 0f) * Quaternion.Euler(bent, 0f, Wobble.Sway(wobble.Now, Time.time) * Roll);
        }
        above.Head.rotation = Quaternion.RotateTowards(Quaternion.Euler(0f, turned, 0f), look, Neck);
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
        float roll = (me == Carrier ? 14f : -14f) * fallWay * Lying, down = Mathf.Max(0f, me.Eye.position.y - me.transform.position.y - 0.5f) * Lying;
        View.transform.SetPositionAndRotation(me.Eye.position + Vector3.down * down, me.Eye.rotation * Quaternion.Euler(0f, 0f, Settings.CalmCamera.IsOn ? 0f : roll));
    }

    // Either of the two ends it. Crouching always does, and up there jumping as well.
    public bool WantsDown() => Keys.Down(Do.Crouch) || Stage.Me == Rider && Keys.Down(Do.Jump);

    public string WayDown => Prompts.Key(Stage.Me == Rider ? Do.Jump : Do.Crouch);
}
