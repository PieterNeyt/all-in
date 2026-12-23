// First half of the blocks: line, holding, crate, doors. Used by make.js.
module.exports=B=>{
for(const [s,f,sys] of [['ChairAsk','ChairGame',1],['BentAsk','BentGame',1],['BathAsk','BathGame',0],['ClockAsk','ClockGame',1],['GalleryAsk','GalleryGame',1],['LibraryAsk','LibraryGame',1],['ArchedAsk','ArchedGame',1],['BookAsk','Guestbook',0],['AlbumAsk { }','Album',1]])
  B(f+'.cs',`public struct ${s}`,`[${sys?'':'System.'}Serializable]\npublic struct ${s}`);
B('Post.cs','        if (line != null) line.CustomMessagingManager.RegisterNamedMessageHandler(Line, Hear);',
`        // JsonUtility leaves it out without a word, and then every question of a guest is an empty one.
        if (!typeof(TAsk).IsSerializable) Debug.LogError($"{typeof(TAsk)} needs [Serializable]");
        if (line != null) line.CustomMessagingManager.RegisterNamedMessageHandler(Line, Hear);`);
B('Player.cs','    void Use(Player player);\n}',
`    // With IsHeld it comes again and again, as long as the key is down.
    void Use(Player player);
    void LetGo(Player player) { }
    // Something else happens when the key stays down: what, or "".
    string More => "";
    void UseMore(Player player) { }
}`);
B('Player.cs','    public Speaker Who = Speaker.Driver;',
`    const float Tap = 0.35f, LeastPush = 0.5f, PushAgain = 0.4f, HandsReach = 2.9f, Thick = 0.3f, StaysWith = 8f;
    static readonly RaycastHit[] around = new RaycastHit[32];

    public Speaker Who = Speaker.Driver;`);
B('Player.cs','    void Awake()\n    {\n        body = GetComponent<CharacterController>();',
`    // What the hands are at, and where they hold it.
    IUsable held, aimed;
    Transform heldAt;
    Vector3 grip;
    float heldFor, untilAgain, leaning;
    WayOut wayOut;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        wayOut = new WayOut(body, Physique);`);
B('Player.cs','        if (!HasControl)\n        {','        if (!HasControl)\n        {\n            LetGo();');
B('Player.cs','        isRunning = isCrouching = false;','        isRunning = isCrouching = false;\n        wayOut?.Forget();');
B('Player.cs','        stride = next % 2f;\n        Pose();',
`        stride = next % 2f;
        if (wayOut.Look(steer != Vector2.zero, height, delta, out Vector3 spot, out bool mustDuck))
        {
            Place(spot, transform.eulerAngles.y, pitch);
            height = mustDuck ? Physique.Low : Physique.Tall;
        }
        Pose();`);
B('Player.cs','        body.center = Vector3.up * (height / 2f);',
`        body.center = Vector3.up * (height / 2f);
        // With the whole weight against it.
        leaning = Mathf.MoveTowards(leaning, held != null && held.IsHeld ? 1f : 0f, Time.deltaTime * 4f);`);
B('Player.cs','- Mathf.Cos(stride * Mathf.PI * 2f) * sway, 0f);','- Mathf.Cos(stride * Mathf.PI * 2f) * sway - 0.07f * leaning, 0.08f * leaning);');
B('Player.cs','        IUsable usable = Physics.Raycast(Eye.position, Eye.forward, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.GetComponentInParent<IUsable>() : null;\n        bool isTooHigh = usable != null && hit.collider.bounds.min.y - transform.position.y > Physique.High;',
`        bool isTooHigh = false;
        RaycastHit hit = default;
        IUsable usable = aimed = held ?? Aim(out hit, out isTooHigh);`);
B('Player.cs','        if (isUsing && usable != null && !isTooHigh) usable.Use(this);\n    }',
`        if (held != null) Hold();
        else if (isUsing && usable != null && !isTooHigh) Begin(usable, hit);
    }

    // What the middle of the view is on. Is there nothing to do, then the nearest thing around it that is in sight.
    IUsable Aim(out RaycastHit best, out bool isTooHigh)
    {
        isTooHigh = false;
        if (Physics.Raycast(Eye.position, Eye.forward, out best, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            IUsable exact = best.collider.GetComponentInParent<IUsable>();
            isTooHigh = exact != null && IsTooHigh(best.collider);
            if (exact != null && (isTooHigh || exact.Prompt != "")) return exact;
        }
        IUsable found = null;
        float least = float.PositiveInfinity;
        int count = Physics.SphereCastNonAlloc(Eye.position, Thick, Eye.forward, around, Reach - Thick, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit near = around[i];
            // What it begins in has no place.
            if (near.distance <= 0f || near.transform == transform) continue;
            IUsable usable = near.collider.GetComponentInParent<IUsable>();
            if (usable == null || IsTooHigh(near.collider)) continue;
            string prompt = usable.Prompt;
            if (prompt == "") continue;
            Vector3 way = near.point - Eye.position;
            if (Physics.Raycast(Eye.position, way, out RaycastHit first, way.magnitude - 0.02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && first.collider.GetComponentInParent<IUsable>() != usable) continue;
            // What can be done goes before what cannot, and the last one keeps a little ahead so that it does not flicker.
            float off = Vector3.Angle(Eye.forward, way) + (Prompts.IsRefusal(prompt) ? 45f : 0f) - (usable == aimed ? StaysWith : 0f);
            if (off < least) (least, found, best) = (off, usable, near);
        }
        return found;
    }

    bool IsTooHigh(Collider thing) => thing.bounds.min.y - transform.position.y > Physique.High;

    void Begin(IUsable usable, RaycastHit hit)
    {
        if (!usable.IsHeld && usable.More == "")
        {
            usable.Use(this);
            return;
        }
        (held, heldAt, grip, heldFor, untilAgain) = (usable, hit.collider.transform, hit.collider.transform.InverseTransformPoint(hit.point), 0f, 0f);
        Hold();
    }

    void Hold()
    {
        bool isDown = Keys.Held(Do.Use);
        heldFor += Time.deltaTime;
        if (heldAt == null || !held.IsHeld && held.More == "")
        {
            held = null;
            return;
        }
        if (!held.IsHeld)
        {
            if (isDown && heldFor < Tap) return;
            IUsable what = held;
            held = null;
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

    void LetGo()
    {
        if (held == null) return;
        IUsable what = held;
        held = null;
        if (heldAt != null && what.IsHeld) what.LetGo(this);
    }`);
B('Handle.cs','    public void Use(Player player) => ((IHandled)Owner).Use(Number);','    public void Use(Player player) => ((IHandled)Owner).Use(Number);\n\n    public void LetGo(Player player) => ((IHandled)Owner).LetGo(Number);');
B('RoomGame.cs','    bool IsHeldAt(int handle) => false;\n    void Use(int handle);','    bool IsHeldAt(int handle);\n    void Use(int handle);\n    void LetGo(int handle);');
B('RoomGame.cs','    public abstract void Use(int handle);','    public abstract void Use(int handle);\n    public virtual bool IsHeldAt(int handle) => false;\n    public virtual void LetGo(int handle) { }');
const S='ShrinkingGame.cs';
B(S,'    public int Pusher = -1;','    // Somebody stands where it has to go.\n    public bool IsBlocked;');
B(S,'public struct ShrinkingAsk','[Serializable]\npublic struct ShrinkingAsk');
B(S,'so he pushes.','so they push: he quickly, the thin one slowly, from either side.');
B(S,'    const float PushTime = 7f, Reach = 2f, AtShoes','    const float StrongPushes = 4.5f, ThinPushes = 12f, Reach = 2.9f, Half = 0.4f, Beside = 0.15f, AtShoes');
B(S,'    float shown, sinceSound = SoundEvery;','    readonly Effort effort = new Effort();\n    float shown, sinceSound = SoundEvery;');
B(S,'IsDone ? "" : State.Pusher == Me ? "Stop pushing" : Me == Strong ? "Push" : Prompts.Other("Only the big one can push this");','IsDone ? "" : State.IsBlocked ? "Push. Somebody stands in its way" : Me == Strong ? "Push" : "Push. It goes slowly, for you";\n\n    public override bool IsHeldAt(int handle) => !IsDone;');
B(S,'        if (!IsDone) Ask(new ShrinkingAsk { IsPushing = State.Pusher != Me });\n    }','        if (!IsDone) Ask(new ShrinkingAsk { IsPushing = true });\n    }\n\n    public override void LetGo(int handle) => Ask(new ShrinkingAsk());');
B(S,`        if (body != Strong || IsDone) return;
        State.Pusher = ask.IsPushing ? body : -1;
        Changed();`,`        if (ask.IsPushing) effort.Keep(body);
        else effort.End(body);`);
B(S,`        bool isNear = (BodyOf(Strong).transform.position - Crate.position).magnitude < Reach;
        if (State.Pusher >= 0 && !isNear) Judge(new ShrinkingAsk(), Strong);
        // Alone the big one pushes as long as he stands by it.
        if (State.Pusher < 0 && isNear && IsComputer(Strong)) Judge(new ShrinkingAsk { IsPushing = true }, Strong);
        if (State.Pusher < 0) return;
        State.Pushed = Mathf.Min(1f, State.Pushed + delta / PushTime);
        if (IsDone) State.Pusher = -1;
        Changed();`,`        // Alone the big one pushes as long as he stands by it.
        if (IsComputer(Strong)) effort.Keep(Strong);
        effort.Step(delta);
        float pace = 0f;
        for (int i = 0; i < 2; i++) if (effort.Is(i) && Flat(BodyOf(i).transform.position, Crate.position) < Reach) pace += 1f / (i == Strong ? StrongPushes : ThinPushes);
        bool isBlocked = pace > 0f && (IsInWay(0) || IsInWay(1));
        if (isBlocked != State.IsBlocked)
        {
            State.IsBlocked = isBlocked;
            Changed();
        }
        if (pace == 0f || isBlocked) return;
        State.Pushed = Mathf.Min(1f, State.Pushed + delta * pace);
        Changed();
    }

    // Between the crate and the wall it goes to.
    bool IsInWay(int body)
    {
        Vector3 off = At(BodyOf(body)) - Room.transform.InverseTransformPoint(Crate.position);
        float round = BodyOf(body).Physique.Radius;
        return off.x < -Half * 0.5f && off.x > -Half - round - Beside && Mathf.Abs(off.z) < Half + round;
    }

    // It also comes a little towards whoever pushes from the far side: he steps back.
    void MakeRoom(int body)
    {
        Vector3 off = At(BodyOf(body)) - Room.transform.InverseTransformPoint(Crate.position);
        float room = Half + BodyOf(body).Physique.Radius + 0.03f;
        if (Mathf.Abs(off.x) > Half || off.z < 0f || off.z > room || off.y > Half) return;
        BodyOf(body).GetComponent<CharacterController>().Move(Room.transform.forward * (room - off.z));`);
B(S,'"The crate moves, if you push." : "You fit past it. Your friend does not."','"The crate moves, if you keep pushing." : "You fit past it. Your friend does not. Push along, from either side."');
B(S,'        sinceSound += delta;\n        if (shown == before','        if (shown != before && !IsCatchingUp)\n            for (int i = 0; i < 2; i++) if (IsMine(i) && IsHere(i)) MakeRoom(i);\n        sinceSound += delta;\n        if (shown == before');
B('Door.cs',': Now.IsOpen ? "Close" : "Open";',`: Now.IsOpen ? "Close" + Chained : "Open";
    // Why nobody fits through while it is open.
    [NonSerialized] public string Chained = "";`);
B('Moving.cs','            locked[i] = CastleRules.IsLocked(State, door.Room, door.Port);',`            locked[i] = CastleRules.IsLocked(State, door.Room, door.Port);
            door.Door.Answer = CastleRules.Behind(door.Room, door.Port, State.Hour, out _) == CastleRules.Friends ? "Locked. The room of your friends." : "Locked.";`);
B('Moving.cs','        if (port != null) doors[State.Room][State.Port].Widest = NookRoom.IsPeep(State.Nook) ? Crack : WideOpen;',`        if (port != null)
        {
            bool isPeep = NookRoom.IsPeep(State.Nook);
            (doors[State.Room][State.Port].Widest, doors[State.Room][State.Port].Chained) = (isPeep ? Crack : WideOpen, isPeep ? ". It is on a chain, you can only look" : "");
        }`);
B('Moving.cs','        if (behind != null) doors[State.Behind][State.BehindPort].Widest = WideOpen;','        if (behind != null) (doors[State.Behind][State.BehindPort].Widest, doors[State.Behind][State.BehindPort].Chained) = (WideOpen, "");');
};
