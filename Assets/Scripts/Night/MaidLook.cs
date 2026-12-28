using UnityEngine;

// Pull: out of a hiding place by the collar. Carry: with him in her hands. Load: into the cart.
public enum MaidPose { Walk, Mop, PlaceSign, Pull, Push, Tip, Stare, Warn, Lunge, Carry, Load }

// The cleaning lady as she is seen and heard, on the prefab Assets/Models/Cleaning lady.prefab. Knows nothing of rules: Maid tells every frame what she does and where.
public class MaidLook : MonoBehaviour
{
    public static readonly string[] Sounds = { "Maid wheel", "Maid cart", "Maid slipper", "Maid drags", "Maid mops", "Maid wrings", "Maid dips", "Maid mutters", "Maid gasps", "Maid sign", "Maid tips", "Maid strings", "Maid grabs", "Maid shrieks" };
    const float TipRolls = 0.7f, Blends = 0.55f, Jump = 1.2f, Turns = 5.5f, Starts = 7f, MopMoves = 0.6f, Looks = 0.13f, LampOn = 1.15f, Collar = 0.58f, SignTop = 0.575f;
    // In the cart: the signs beside the bucket.
    static readonly Vector3 SignsIn = new Vector3(0.23f, 0.24f, 0.42f), Axle = new Vector3(0f, MaidCart.Wheel, MaidCart.AxleZ);

    public Transform Body, Cart, Mop, Sign;
    public Light Lamp;

    // In the world: what she looks at. Nothing is the floor before her, or whoever sits in the cart.
    public Vector3? Sees;

    // In the world: the floor between the big wheels of the cart, and which way she is from there. Nothing is where it was.
    public (Vector3 at, float turn)? CartAt;

    // In the cart: where whoever she caught sits, looking to her. It lies over with the cart.
    public Transform Seat => cart.Seat;
    // While she pulls: from the hiding place by the collar to the seat. After that the same as Seat.
    public Transform Held { get; private set; }
    // On the floor, in the world: where the sign stands that she puts down, and the middle of what she mops.
    public Vector3 SignAt => transform.TransformPoint(0f, 0f, MaidPoses.SignAhead);
    public Vector3 WetAt => transform.TransformPoint(0f, 0f, MaidPoses.MopAhead);
    public MaidSteps Steps { get; } = new MaidSteps();

    readonly MaidFrame shown = new MaidFrame(), before = new MaidFrame(), now = new MaidFrame(), other = new MaidFrame();
    MaidRig rig;
    MaidCart cart;
    MaidMop mop;
    MaidPose pose;
    Vector3 at, speed, eyes, swings;
    float turn, body, since, time, mutters = 2f, stroke, wasStroke;
    (Vector3 at, float turn) cartIs;
    bool hasBegun, hasMop = true, hadMop = true;
    (Vector3 at, Vector3 up) mopFrom, mopNow;

    // Every frame. Degrees, and metres a second; at is on the floor between her feet.
    public void Show(MaidPose pose, Vector3 at, float turn, float speed)
    {
        Move(pose, at, turn, speed, Time.deltaTime);
        Hear(Time.deltaTime);
    }

    // The same without a sound: for pictures, that choose their own time.
    public void Move(MaidPose pose, Vector3 at, float turn, float pace, float delta)
    {
        if (!hasBegun) Begin(pose, at, turn);
        else if ((at - this.at).sqrMagnitude > Jump * Jump) Carry(at, turn);
        // Out of a hiding place he first comes off the floor.
        if (pose == MaidPose.Carry && this.pose == MaidPose.Pull && since < MaidPoses.Lifted) pose = MaidPose.Pull;
        if (pose != this.pose) Change(pose);
        since += pose == MaidPose.Mop ? delta * MaidPoses.MopsFast : delta;
        time += delta;
        Vector3 moved = (at - this.at) / Mathf.Max(delta, 1e-4f), wanted = moved.magnitude > 0.02f ? moved.normalized * Mathf.Min(moved.magnitude, Mathf.Max(pace, 0.1f) * 1.3f) : Vector3.zero;
        speed = Vector3.Lerp(speed, wanted, 1f - Mathf.Exp(-Starts * delta));
        (this.at, this.turn) = (at, turn);
        transform.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        body = Mathf.LerpAngle(body, turn + Aside(), 1f - Mathf.Exp(-Turns * delta));
        Body.SetPositionAndRotation(at, Quaternion.Euler(0f, body, 0f));
        Steps.Walk(at, body, speed, delta);
        MoveCart(delta);
        MoveMop(delta);
        MoveHeld();
        Pose(delta);
        shown.Mix(before, now, MaidPoses.In(since, 0f, pose == MaidPose.Stare ? 0.12f : Blends));
        swings = Vector3.Lerp(swings, new Vector3(Mathf.Clamp(Vector3.Dot(speed, Body.forward) * 9f, -8f, 10f), 0f, -3f * Steps.Over), 1f - Mathf.Exp(-5f * delta));
        rig.Put(shown, Steps.Ankles, Steps.Soles, swings);
    }

    // The room was put elsewhere, and everything that she remembers goes with it.
    void Carry(Vector3 to, float turned)
    {
        Matrix4x4 by = Matrix4x4.TRS(to, Quaternion.Euler(0f, turned, 0f), Vector3.one) * Matrix4x4.TRS(at, Quaternion.Euler(0f, turn, 0f), Vector3.one).inverse;
        Steps.Carry(by, turned - turn);
        cart.Carry(by);
        cartIs = (by.MultiplyPoint3x4(cartIs.at), cartIs.turn + turned - turn);
        mop.Carry(by);
        (eyes, speed, body, at) = (by.MultiplyPoint3x4(eyes), by.MultiplyVector(speed), body + turned - turn, to);
    }

    void Begin(MaidPose pose, Vector3 at, float turn)
    {
        (rig, cart, mop) = (new MaidRig(Body), new MaidCart(Cart), new MaidMop(Mop));
        Held = new GameObject("Held").transform;
        Held.SetParent(transform, false);
        Steps.Landed += Lands;
        (hasBegun, this.pose, this.at, this.turn, body) = (true, pose, at, turn, turn);
        transform.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        Body.SetPositionAndRotation(at, transform.rotation);
        Steps.Begin(at, turn);
        Steps.Walk(at, turn, Vector3.zero, 0f);
        float faces = IsBefore(pose) ? turn + 180f : turn;
        cartIs = CartAt ?? (at - Quaternion.Euler(0f, faces, 0f) * Vector3.forward * CartPose.Arm, faces);
        cart.Begin(cartIs.at, cartIs.turn);
        mopFrom = mopNow = MaidPoses.MopOnShoulder(0f, 0f);
        mop.Begin(Body.TransformPoint(mopNow.at), Body.TransformDirection(mopNow.up));
        hadMop = hasMop = TakesMop(pose);
        eyes = at + transform.forward * 2f + Vector3.up * 0.3f;
        Sign.gameObject.SetActive(false);
        MoveHeld();
        Pose(0f);
        before.Mix(now, now, 1f);
        shown.Mix(now, now, 1f);
    }

    static bool IsBefore(MaidPose pose) => pose is MaidPose.Push or MaidPose.Tip;
    static bool IsGrabbing(MaidPose pose) => pose is MaidPose.Pull or MaidPose.Carry or MaidPose.Load;
    // While she carries somebody it stays where it was.
    bool TakesMop(MaidPose pose) => pose is MaidPose.Walk or MaidPose.Mop or MaidPose.Stare or MaidPose.Warn or MaidPose.Lunge || pose == MaidPose.Carry && hasMop;

    void Change(MaidPose to)
    {
        before.Mix(shown, shown, 1f);
        (mopFrom, hadMop, hasMop) = (mopNow, hasMop, TakesMop(to));
        // Out of a hiding place he is off the floor already.
        (pose, since) = (to, to == MaidPose.Load || to == MaidPose.Carry && pose == MaidPose.Pull ? MaidPoses.Lifted : 0f);
        Sign.gameObject.SetActive(false);
    }

    // ---- Her cart

    // Degrees that her body turns away from what she does: to the bucket or the signs, and back.
    float Aside() => pose switch
    {
        MaidPose.Mop => ToCart(MaidCart.WaterAt) * MaidPoses.Stays(since, 0f, 0.45f, MaidPoses.Wrings - 0.6f, MaidPoses.Wrings - 0.15f),
        MaidPose.PlaceSign => ToCart(SignsIn) * MaidPoses.Stays(since, 0f, 0.35f, 0.85f, 1.1f),
        _ => 0f,
    };

    // Always over her right side, so that she does not change her mind halfway.
    float ToCart(Vector3 there)
    {
        Vector3 way = cart.Root.TransformPoint(there) - at;
        return Mathf.Repeat(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg - turn, 360f);
    }

    void MoveCart(float delta)
    {
        float over = pose == MaidPose.Tip ? MaidPoses.Tipped(since) : 0f;
        cart.Tip(over);
        cartIs = CartAt ?? cartIs;
        // When it lies over the wheels come to her, or her arms are too short.
        cart.Stand(cartIs.at + Quaternion.Euler(0f, cartIs.turn, 0f) * Vector3.forward * (TipRolls * over), cartIs.turn, delta);
    }

    // ---- The mop

    void MoveMop(float delta)
    {
        float lies = 0f;
        (Vector3 at, Vector3 up) to = MaidPoses.MopOnShoulder(Steps.Over, Steps.Rises);
        if (pose == MaidPose.Mop)
        {
            float dry = MaidPoses.In(since, MaidPoses.Wrings - 0.6f, MaidPoses.Wrings);
            wasStroke = stroke;
            stroke = since > MaidPoses.Wrings ? MaidPoses.Strokes(since - MaidPoses.Wrings, out _) : 0f;
            (Vector3 at, Vector3 up) wet = MaidPoses.MopInBucket(since, Body.InverseTransformPoint(cart.Tilt.TransformPoint(MaidCart.WaterAt - Axle))), floor = MaidPoses.MopOnFloor(stroke);
            // Over the rim, and then down.
            to = (Vector3.Lerp(wet.at, floor.at, dry) + Vector3.up * (0.3f * Mathf.Sin(dry * Mathf.PI)), Vector3.Slerp(wet.up, floor.up, dry));
            lies = MaidPoses.In(since, MaidPoses.Wrings - 0.15f, MaidPoses.Wrings + 0.05f);
        }
        else if (pose == MaidPose.Stare)
        {
            // It comes off her shoulder and stands beside her.
            float down = MaidPoses.In(since, 0.5f, 1.7f);
            to = (Vector3.Lerp(to.at, new Vector3(-0.4f, MaidMop.High, 0.2f), down), Vector3.Slerp(to.up, new Vector3(0.05f, 1f, -0.03f).normalized, down));
            lies = MaidPoses.In(since, 1.5f, 1.7f);
        }
        else if (pose is MaidPose.Warn or MaidPose.Lunge) to = MaidPoses.MopRaised(Mathf.Sin(time * 41f));
        else if (!hasMop)
        {
            // In the bucket, against the rim.
            to = (Body.InverseTransformPoint(cart.Tilt.TransformPoint(new Vector3(0.02f, 0.5f, 0.4f) - Axle)), Body.InverseTransformDirection(cart.Tilt.TransformDirection(new Vector3(-0.26f, 1f, 0.03f).normalized)));
        }
        float blend = MaidPoses.In(since, 0f, MopMoves);
        mopNow = (Vector3.Lerp(mopFrom.at, to.at, blend), Vector3.Slerp(mopFrom.up, to.up, blend).normalized);
        mop.Put(Body.TransformPoint(mopNow.at), Body.TransformDirection(mopNow.up), Body.forward, lies, delta);
    }

    Vector3 OnMop(float metres) => mopNow.at + mopNow.up * metres;

    // ---- Her body

    void Pose(float delta)
    {
        Vector3 Handle(int k) => Body.InverseTransformPoint(cart.Handles[k].position);
        // Her right hand pulls near the middle.
        Vector3 pulls = Vector3.Lerp(Handle(0), Handle(1), 0.72f);
        float pace = speed.magnitude;
        switch (pose)
        {
            case MaidPose.Walk:
                MaidPoses.Walk(now, time, Steps.Over, Steps.Rises, pace, Sees.HasValue);
                MaidPoses.Carries(now, OnMop(MaidPoses.ShoulderGrip), mopNow.up);
                MaidPoses.Drags(now, 1, pulls);
                break;
            case MaidPose.Mop:
                float listens = 0f;
                if (since > MaidPoses.Wrings) MaidPoses.Strokes(since - MaidPoses.Wrings, out listens);
                MaidPoses.Mop(now, since, stroke, listens, Steps.Over);
                // Lower on the stick while it stands in the bucket, or her hands are above her head.
                float grips = Mathf.Lerp(-0.38f, 0f, MaidPoses.In(since, MaidPoses.Wrings - 0.6f, MaidPoses.Wrings));
                MaidPoses.HoldsMop(now, 0, OnMop(0.8f + grips), mopNow.up);
                MaidPoses.HoldsMop(now, 1, OnMop(1.2f + grips), mopNow.up);
                break;
            case MaidPose.PlaceSign:
                MaidPoses.PlaceSign(now, since, time, MoveSign());
                break;
            case MaidPose.Pull:
                MaidPoses.Pull(now, since, Body.InverseTransformPoint(Held.position) + Vector3.up * Collar, Handle(1), Handle(0));
                break;
            case MaidPose.Load:
                goto case MaidPose.Pull;
            case MaidPose.Carry:
                MaidPoses.Carry(now, time, Lifts, Steps.Over, Steps.Rises, pace, Body.InverseTransformPoint(Held.position) + Vector3.up * Collar);
                if (hasMop) MaidPoses.Carries(now, OnMop(MaidPoses.ShoulderGrip), mopNow.up);
                break;
            case MaidPose.Warn:
                MaidPoses.Warn(now, since, time);
                MaidPoses.Carries(now, OnMop(MaidPoses.RaisedGrip), mopNow.up);
                break;
            case MaidPose.Lunge:
                MaidPoses.Lunge(now, time, Steps.Over, Steps.Rises);
                MaidPoses.Carries(now, OnMop(MaidPoses.RaisedGrip), mopNow.up);
                break;
            case MaidPose.Push:
                MaidPoses.Push(now, time, Steps.Over, Steps.Rises, pace);
                break;
            case MaidPose.Tip:
                MaidPoses.Tip(now, since);
                break;
            case MaidPose.Stare:
                MaidPoses.Stare(now, since, time);
                MaidPoses.Hangs(now, 1, MaidPoses.In(since, 0.7f, MaidPoses.Unfolds), time);
                MaidPoses.Carries(now, OnMop(Mathf.Lerp(MaidPoses.ShoulderGrip, 1.12f, MaidPoses.In(since, 0.5f, 1.7f))), mopNow.up);
                break;
        }
        if (IsBefore(pose)) for (int k = 0; k < 2; k++) MaidPoses.Pushes(now, k, Handle(1 - k));
        // The hand that had the mop brings it to the bucket first.
        float into = pose == MaidPose.Load ? since - MaidPoses.Lifted : since, lets = pose == MaidPose.Pull ? 0.2f : MopMoves - 0.05f;
        if (hadMop && !hasMop && into < lets + 0.25f)
        {
            MaidPoses.Carries(other, OnMop(Mathf.Lerp(MaidPoses.ShoulderGrip, 0.5f, MaidPoses.In(into, 0.1f, 0.45f))), mopNow.up);
            now.MixHand(0, other, now, MaidPoses.In(into, lets, lets + 0.25f));
        }
        Vector3 ahead = IsBefore(pose) || IsGrabbing(pose) ? Held.position + Vector3.up * 0.75f : Body.TransformPoint(0f, 0.3f, 2f);
        eyes = Vector3.Lerp(eyes, Sees ?? ahead, 1f - Mathf.Exp(-delta / Looks));
        now.Eyes = eyes;
    }

    // ---- What she has in her hands

    // Gives where her hands are on it, in the places of her body.
    Vector3 MoveSign()
    {
        float down = MaidPoses.In(since, 1.2f, MaidPoses.SignStands);
        Vector3 inCart = Body.InverseTransformPoint(cart.Root.TransformPoint(SignsIn)) + Vector3.up * (0.25f * MaidPoses.In(since, 0.7f, 0.95f)), front = new Vector3(0f, 0.42f, 0.52f), floor = Body.InverseTransformPoint(SignAt);
        Vector3 place = Vector3.Lerp(Vector3.Lerp(inCart, front, MaidPoses.In(since, MaidPoses.TakesSign, 1.25f)), floor, down);
        // From the moment it stands there is a real one.
        bool isOut = since > 0.7f && since < MaidPoses.SignStands;
        if (Sign.gameObject.activeSelf != isOut) Sign.gameObject.SetActive(isOut);
        Sign.SetPositionAndRotation(Body.TransformPoint(place), Quaternion.Slerp(Body.rotation, transform.rotation, down));
        // It opens on its way down.
        Sign.localScale = new Vector3(1f, 1f, Mathf.Lerp(0.14f, 1f, MaidPoses.In(since, 1.3f, 1.85f)));
        return place + Vector3.up * SignTop;
    }

    // How far he is off the floor.
    float Lifts => pose switch
    {
        MaidPose.Pull => MaidPoses.In(since, MaidPoses.Has, MaidPoses.Lifted),
        MaidPose.Carry => MaidPoses.In(since, 0f, 0.5f),
        _ => 1f,
    };

    void MoveHeld()
    {
        if (!IsGrabbing(pose))
        {
            Held.SetPositionAndRotation(Seat.position, Seat.rotation);
            return;
        }
        float over = pose == MaidPose.Load ? MaidPoses.In(since, MaidPoses.Lifted + 0.3f, MaidPoses.PullLasts - 0.2f) : 0f, swing = Mathf.Sin(time * 6f) * Lifts * (1f - over);
        // Somebody in a hiding place sits lower than whoever still stood.
        Vector3 hides = transform.TransformPoint(0f, pose == MaidPose.Pull ? 0.12f : 0.55f, MaidPoses.Reaches), hangs = transform.TransformPoint(-0.06f + 0.03f * swing, 0.86f, 0.66f);
        Vector3 place = Vector3.Lerp(Vector3.Lerp(hides, hangs, Lifts), Seat.position, over) + Vector3.up * (0.3f * Mathf.Sin(over * Mathf.PI));
        // Whoever it is looks at her all the time.
        Held.SetPositionAndRotation(place, Quaternion.Slerp(transform.rotation * Quaternion.Euler(0f, 180f, 6f * swing), Seat.rotation, over));
    }

    // ---- What is heard

    void Lands(int foot, Vector3 place)
    {
        if (Application.isPlaying) Mixer.Here.Play(foot == 1 ? "Maid drags" : "Maid slipper", place, foot == 1 ? 0.45f : 0.5f);
    }

    void Hear(float delta)
    {
        float rolls = Mathf.Clamp01(cart.Rolls / 0.9f);
        Lamp.intensity = LampOn * (0.86f + 0.1f * Mathf.PerlinNoise(time * 2.3f, 0f) + 0.08f * Mathf.PerlinNoise(time * 4f, 5f));
        if (cart.Rolls > 0.05f)
        {
            Mixer.Here.Keep("Maid wheel", cart.Root, 0.75f * Mathf.Sqrt(rolls), Mathf.Lerp(0.72f, 1.12f, rolls));
            Mixer.Here.Keep("Maid cart", cart.Root, 0.6f * rolls, Mathf.Lerp(0.8f, 1.1f, rolls));
        }
        void At(float moment, string name, Vector3 place, float loud) { if (since >= moment && since - delta < moment) Mixer.Here.Play(name, place, loud); }
        Vector3 mouth = rig.Head.position;
        switch (pose)
        {
            case MaidPose.Mop:
                At(0.85f, "Maid dips", mop.At, 0.7f);
                At(1.35f, "Maid dips", mop.At, 0.6f);
                At(1.95f, "Maid wrings", mop.At, 0.8f);
                // Whenever it goes through the middle.
                if (since > MaidPoses.Wrings && wasStroke * stroke < 0f) Mixer.Here.Play("Maid mops", mop.At, 0.55f);
                break;
            case MaidPose.PlaceSign:
                At(0.72f, "Maid sign", Sign.position, 0.35f);
                At(MaidPoses.SignStands, "Maid sign", SignAt, 0.8f);
                break;
            case MaidPose.Pull:
                At(0.3f, "Maid gasps", mouth, 0.9f);
                At(0.4f, "Maid strings", mouth, 0.7f);
                At(MaidPoses.Has, "Maid grabs", Held.position, 0.9f);
                return;
            case MaidPose.Load:
                At(MaidPoses.PullLasts - 0.35f, "Maid tips", Seat.position, 0.45f);
                return;
            case MaidPose.Warn:
                mutters = 2.5f;
                At(0.02f, "Maid shrieks", mouth, 1f);
                return;
            case MaidPose.Lunge:
                return;
            case MaidPose.Carry:
                At(0.02f, "Maid grabs", Held.position, 0.9f);
                At(0.4f, "Maid strings", mouth, 0.7f);
                break;
            case MaidPose.Tip:
                At(0.45f, "Maid gasps", mouth, 0.55f);
                At(0.95f, "Maid tips", Seat.position, 0.9f);
                At(2.3f, "Maid sign", cart.Root.position, 0.7f);
                break;
            case MaidPose.Stare:
                // She is quiet. That is the worst of it.
                mutters = 2.5f;
                At(3.2f, "Maid strings", mouth, 0.6f);
                At(4.2f, "Maid gasps", mouth, 0.5f);
                return;
        }
        mutters -= delta;
        if (mutters > 0f) return;
        Mixer.Here.Play("Maid mutters", mouth, pose == MaidPose.Push ? 0.75f : 0.6f);
        mutters = Random.Range(3.2f, 7.5f);
    }
}
