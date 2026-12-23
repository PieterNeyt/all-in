# Pushing, chairs, a way out: blocks
New files: Effort.cs, WayOut.cs (plain classes, on no object).

Assets/Scripts/ChairGame.cs

OLD
```
public struct ChairAsk
```
NEW
```
[Serializable]
public struct ChairAsk
```

Assets/Scripts/BentGame.cs

OLD
```
public struct BentAsk
```
NEW
```
[Serializable]
public struct BentAsk
```

Assets/Scripts/BathGame.cs

OLD
```
public struct BathAsk
```
NEW
```
[System.Serializable]
public struct BathAsk
```

Assets/Scripts/ClockGame.cs

OLD
```
public struct ClockAsk
```
NEW
```
[Serializable]
public struct ClockAsk
```

Assets/Scripts/GalleryGame.cs

OLD
```
public struct GalleryAsk
```
NEW
```
[Serializable]
public struct GalleryAsk
```

Assets/Scripts/LibraryGame.cs

OLD
```
public struct LibraryAsk
```
NEW
```
[Serializable]
public struct LibraryAsk
```

Assets/Scripts/ArchedGame.cs

OLD
```
public struct ArchedAsk
```
NEW
```
[Serializable]
public struct ArchedAsk
```

Assets/Scripts/Guestbook.cs

OLD
```
public struct BookAsk
```
NEW
```
[System.Serializable]
public struct BookAsk
```

Assets/Scripts/Album.cs

OLD
```
public struct AlbumAsk { }
```
NEW
```
[Serializable]
public struct AlbumAsk { }
```

Assets/Scripts/Post.cs

OLD
```
        if (line != null) line.CustomMessagingManager.RegisterNamedMessageHandler(Line, Hear);
```
NEW
```
        // JsonUtility leaves it out without a word, and then every question of a guest is an empty one.
        if (!typeof(TAsk).IsSerializable) Debug.LogError($"{typeof(TAsk)} needs [Serializable]");
        if (line != null) line.CustomMessagingManager.RegisterNamedMessageHandler(Line, Hear);
```

Assets/Scripts/Player.cs

OLD
```
    void Use(Player player);
}
```
NEW
```
    // With IsHeld it comes again and again, as long as the key is down.
    void Use(Player player);
    void LetGo(Player player) { }
    // Something else happens when the key stays down: what, or "".
    string More => "";
    void UseMore(Player player) { }
}
```

Assets/Scripts/Player.cs

OLD
```
    public Speaker Who = Speaker.Driver;
```
NEW
```
    const float Tap = 0.35f, LeastPush = 0.5f, PushAgain = 0.4f, HandsReach = 2.9f, Thick = 0.3f, StaysWith = 8f;
    static readonly RaycastHit[] around = new RaycastHit[32];

    public Speaker Who = Speaker.Driver;
```

Assets/Scripts/Player.cs

OLD
```
    void Awake()
    {
        body = GetComponent<CharacterController>();
```
NEW
```
    // What the hands are at, and where they hold it.
    IUsable held, aimed;
    Transform heldAt;
    Vector3 grip;
    float heldFor, untilAgain, leaning;
    WayOut wayOut;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        wayOut = new WayOut(body, Physique);
```

Assets/Scripts/Player.cs

OLD
```
        if (!HasControl)
        {
```
NEW
```
        if (!HasControl)
        {
            LetGo();
```

Assets/Scripts/Player.cs

OLD
```
        isRunning = isCrouching = false;
```
NEW
```
        isRunning = isCrouching = false;
        wayOut?.Forget();
```

Assets/Scripts/Player.cs

OLD
```
        stride = next % 2f;
        Pose();
```
NEW
```
        stride = next % 2f;
        if (wayOut.Look(steer != Vector2.zero, height, delta, out Vector3 spot, out bool mustDuck))
        {
            Place(spot, transform.eulerAngles.y, pitch);
            height = mustDuck ? Physique.Low : Physique.Tall;
        }
        Pose();
```

Assets/Scripts/Player.cs

OLD
```
        body.center = Vector3.up * (height / 2f);
```
NEW
```
        body.center = Vector3.up * (height / 2f);
        // With the whole weight against it.
        leaning = Mathf.MoveTowards(leaning, held != null && held.IsHeld ? 1f : 0f, Time.deltaTime * 4f);
```

Assets/Scripts/Player.cs

OLD
```
- Mathf.Cos(stride * Mathf.PI * 2f) * sway, 0f);
```
NEW
```
- Mathf.Cos(stride * Mathf.PI * 2f) * sway - 0.07f * leaning, 0.08f * leaning);
```

Assets/Scripts/Player.cs

OLD
```
        IUsable usable = Physics.Raycast(Eye.position, Eye.forward, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.GetComponentInParent<IUsable>() : null;
        bool isTooHigh = usable != null && hit.collider.bounds.min.y - transform.position.y > Physique.High;
```
NEW
```
        bool isTooHigh = false;
        RaycastHit hit = default;
        IUsable usable = aimed = held ?? Aim(out hit, out isTooHigh);
```

Assets/Scripts/Player.cs

OLD
```
        if (isUsing && usable != null && !isTooHigh) usable.Use(this);
    }
```
NEW
```
        if (held != null) Hold();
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
    }
```

Assets/Scripts/Handle.cs

OLD
```
    public void Use(Player player) => ((IHandled)Owner).Use(Number);
```
NEW
```
    public void Use(Player player) => ((IHandled)Owner).Use(Number);

    public void LetGo(Player player) => ((IHandled)Owner).LetGo(Number);
```

Assets/Scripts/RoomGame.cs

OLD
```
    bool IsHeldAt(int handle) => false;
    void Use(int handle);
```
NEW
```
    bool IsHeldAt(int handle);
    void Use(int handle);
    void LetGo(int handle);
```

Assets/Scripts/RoomGame.cs

OLD
```
    public abstract void Use(int handle);
```
NEW
```
    public abstract void Use(int handle);
    public virtual bool IsHeldAt(int handle) => false;
    public virtual void LetGo(int handle) { }
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
    public int Pusher = -1;
```
NEW
```
    // Somebody stands where it has to go.
    public bool IsBlocked;
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
public struct ShrinkingAsk
```
NEW
```
[Serializable]
public struct ShrinkingAsk
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
so he pushes.
```
NEW
```
so they push: he quickly, the thin one slowly, from either side.
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
    const float PushTime = 7f, Reach = 2f, AtShoes
```
NEW
```
    const float StrongPushes = 4.5f, ThinPushes = 12f, Reach = 2.9f, Half = 0.4f, Beside = 0.15f, AtShoes
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
    float shown, sinceSound = SoundEvery;
```
NEW
```
    readonly Effort effort = new Effort();
    float shown, sinceSound = SoundEvery;
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
IsDone ? "" : State.Pusher == Me ? "Stop pushing" : Me == Strong ? "Push" : Prompts.Other("Only the big one can push this");
```
NEW
```
IsDone ? "" : State.IsBlocked ? "Push. Somebody stands in its way" : Me == Strong ? "Push" : "Push. It goes slowly, for you";

    public override bool IsHeldAt(int handle) => !IsDone;
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
        if (!IsDone) Ask(new ShrinkingAsk { IsPushing = State.Pusher != Me });
    }
```
NEW
```
        if (!IsDone) Ask(new ShrinkingAsk { IsPushing = true });
    }

    public override void LetGo(int handle) => Ask(new ShrinkingAsk());
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
        if (body != Strong || IsDone) return;
        State.Pusher = ask.IsPushing ? body : -1;
        Changed();
```
NEW
```
        if (ask.IsPushing) effort.Keep(body);
        else effort.End(body);
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
        bool isNear = (BodyOf(Strong).transform.position - Crate.position).magnitude < Reach;
        if (State.Pusher >= 0 && !isNear) Judge(new ShrinkingAsk(), Strong);
        // Alone the big one pushes as long as he stands by it.
        if (State.Pusher < 0 && isNear && IsComputer(Strong)) Judge(new ShrinkingAsk { IsPushing = true }, Strong);
        if (State.Pusher < 0) return;
        State.Pushed = Mathf.Min(1f, State.Pushed + delta / PushTime);
        if (IsDone) State.Pusher = -1;
        Changed();
```
NEW
```
        // Alone the big one pushes as long as he stands by it.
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
        BodyOf(body).GetComponent<CharacterController>().Move(Room.transform.forward * (room - off.z));
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
"The crate moves, if you push." : "You fit past it. Your friend does not."
```
NEW
```
"The crate moves, if you keep pushing." : "You fit past it. Your friend does not. Push along, from either side."
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
        sinceSound += delta;
        if (shown == before
```
NEW
```
        if (shown != before && !IsCatchingUp)
            for (int i = 0; i < 2; i++) if (IsMine(i) && IsHere(i)) MakeRoom(i);
        sinceSound += delta;
        if (shown == before
```

Assets/Scripts/Door.cs

OLD
```
: Now.IsOpen ? "Close" : "Open";
```
NEW
```
: Now.IsOpen ? "Close" + Chained : "Open";
    // Why nobody fits through while it is open.
    [NonSerialized] public string Chained = "";
```

Assets/Scripts/Moving.cs

OLD
```
            locked[i] = CastleRules.IsLocked(State, door.Room, door.Port);
```
NEW
```
            locked[i] = CastleRules.IsLocked(State, door.Room, door.Port);
            door.Door.Answer = CastleRules.Behind(door.Room, door.Port, State.Hour, out _) == CastleRules.Friends ? "Locked. The room of your friends." : "Locked.";
```

Assets/Scripts/Moving.cs

OLD
```
        if (port != null) doors[State.Room][State.Port].Widest = NookRoom.IsPeep(State.Nook) ? Crack : WideOpen;
```
NEW
```
        if (port != null)
        {
            bool isPeep = NookRoom.IsPeep(State.Nook);
            (doors[State.Room][State.Port].Widest, doors[State.Room][State.Port].Chained) = (isPeep ? Crack : WideOpen, isPeep ? ". It is on a chain, you can only look" : "");
        }
```

Assets/Scripts/Moving.cs

OLD
```
        if (behind != null) doors[State.Behind][State.BehindPort].Widest = WideOpen;
```
NEW
```
        if (behind != null) (doors[State.Behind][State.BehindPort].Widest, doors[State.Behind][State.BehindPort].Chained) = (WideOpen, "");
```

Assets/Scripts/DinnerTable.cs

OLD
```
State.Step == DinnerStep.Puzzle && Stage.Me.Physique.IsStrong ? $"Sit down      {Prompts.Key(Do.Crouch)} Crouch first: Tip the chair" : "Sit down",
```
NEW
```
"Sit down",
```

Assets/Scripts/DinnerTable.cs

OLD
```
                if (isPuzzle && isStrong && IsLow(Stage.Me)) return DinnerWish.Tip;
                return State.Step >= DinnerStep.Table && State.Step < DinnerStep.Fifth && !IsLow(Stage.Me) ? DinnerWish.Sit : (DinnerWish?)null;
```
NEW
```
                // Low he is after the sign below it. The other one of the two is there for whoever keeps the key down.
                if (isPuzzle && isStrong && IsLow(Stage.Me)) return DinnerWish.Tip;
                return State.Step >= DinnerStep.Table && State.Step < DinnerStep.Fifth ? DinnerWish.Sit : (DinnerWish?)null;
```

Assets/Scripts/DinnerTable.cs

OLD
```
    public string Prompt(DinnerThing thing) => Wish(thing) is DinnerWish wish ? wish switch
```
NEW
```
    public string Prompt(DinnerThing thing)
    {
        string more = More(thing);
        return Words(thing) + (more == "" ? "" : $"      {Prompts.Key(Do.Use)} hold: {more}");
    }

    // For the big one at a chair of the puzzle: sitting down and tipping it are both there.
    public string More(DinnerThing thing) => thing.Kind != DinnerUse.Chair || State.Step != DinnerStep.Puzzle || !Stage.Me.Physique.IsStrong ? "" : Wish(thing) switch { DinnerWish.Sit => "Tip the chair", DinnerWish.Tip => "Sit down", _ => "" };

    public void TouchMore(DinnerThing thing) => Ask(new DinnerAsk { Wish = Wish(thing) == DinnerWish.Sit ? DinnerWish.Tip : DinnerWish.Sit, Which = thing.Which });

    public bool IsPush(DinnerThing thing) => Wish(thing) == DinnerWish.Push;

    public void LetGo() => Ask(new DinnerAsk { Wish = DinnerWish.LetGo });

    string Words(DinnerThing thing) => Wish(thing) is DinnerWish wish ? wish switch
```

Assets/Scripts/DinnerTable.cs

OLD
```
Which = which, IsLow = IsLow(Stage.Me) });
```
NEW
```
Which = which });
```

Assets/Scripts/DinnerTable.cs

OLD
```
    public int Which;
    public bool IsLow;
```
NEW
```
    public int Which;
```

Assets/Scripts/DinnerTable.cs

OLD
```
Rules.Tip(ask.Which, isStrong, ask.IsLow)
```
NEW
```
Rules.Tip(ask.Which, isStrong)
```

Assets/Scripts/DinnerRules.cs

OLD
```
    // Only somebody strong, and only from below there is something to see.
    public bool Tip(int chair, bool isStrong, bool isLow)
```
NEW
```
    // Only somebody strong.
    public bool Tip(int chair, bool isStrong)
```

Assets/Scripts/DinnerRules.cs

OLD
```
!isStrong || !isLow || IsTaken(chair)
```
NEW
```
!isStrong || IsTaken(chair)
```

Assets/Scripts/Dinner.cs

OLD
```
"Crouch at an empty chair and tip it over. There is a sign below"
```
NEW
```
"Tip an empty chair over. There is a sign below"
```

Assets/Scripts/Dinner.cs

OLD
```
$"The big one: {Prompts.Key(Do.Crouch)} Crouch at a chair, then {Prompts.Key(Do.Use)} Tip it over"
```
NEW
```
$"The big one at a chair: {Prompts.Key(Do.Use)} hold: Tip it over"
```

Assets/Scripts/DinnerThing.cs

OLD
```
    public void Use(Player player) => Table.Touch(this);
```
NEW
```
    public bool IsHeld => Table.IsPush(this);
    public string More => Table.More(this);

    public void Use(Player player) => Table.Touch(this);

    public void LetGo(Player player) => Table.LetGo();

    public void UseMore(Player player) => Table.TouchMore(this);
```

Assets/Scripts/DinnerShow.cs

OLD
```
    Moving[] chairs, plates;
```
NEW
```
    const float Upright = 0.5f, HalfChair = 0.39f;

    Moving[] chairs, plates;
    Collider[][] solids;
    CharacterController[] people;
    bool[] loose;
```

Assets/Scripts/DinnerShow.cs

OLD
```
        plates = new Moving[HostPlates.childCount];
```
NEW
```
        (solids, loose) = (Array.ConvertAll(Chairs, c => c.GetComponentsInChildren<Collider>()), new bool[Chairs.Length]);
        plates = new Moving[HostPlates.childCount];
```

Assets/Scripts/DinnerShow.cs

OLD
```
            tips[i] = Mathf.Lerp(tips[i], i == State.Tipped && tipping > 0f ? TipBack : 0f, Soft(6f));
```
NEW
```
            // It does not come back onto somebody, and as long as it moves it lets everybody through.
            bool isFilled = !isTaken && IsSomebodyAt(i);
            tips[i] = Mathf.Lerp(tips[i], !isTaken && (i == State.Tipped && tipping > 0f || tips[i] < -Upright && isFilled) ? TipBack : 0f, Soft(6f));
            Loosen(i, !isTaken && (tips[i] < -Upright || turned > 0f && turned < 1f || loose[i] && isFilled));
```

Assets/Scripts/DinnerShow.cs

OLD
```
    void MoveChairs(float delta)
    {
```
NEW
```
    // Where the chair stands when it is upright.
    bool IsSomebodyAt(int chair)
    {
        Matrix4x4 at = (Chairs[chair].parent.localToWorldMatrix * Matrix4x4.TRS(chairs[chair].Rest, chairs[chair].Turn, Vector3.one)).inverse;
        foreach (Player player in NetStage.Now.Bodies)
        {
            Vector3 off = at.MultiplyPoint3x4(player.transform.position);
            float room = HalfChair + player.Physique.Radius;
            if (Mathf.Abs(off.x) < room && Mathf.Abs(off.z) < room) return true;
        }
        return false;
    }

    // Eyes and hands still find it. Every frame, because a body that is put somewhere forgets it.
    void Loosen(int chair, bool isLoose)
    {
        if (!isLoose && !loose[chair]) return;
        loose[chair] = isLoose;
        people ??= Array.ConvertAll(NetStage.Now.Bodies, b => b.GetComponent<CharacterController>());
        foreach (CharacterController person in people)
            if (person.enabled) foreach (Collider solid in solids[chair]) if (solid.enabled) Physics.IgnoreCollision(solid, person, isLoose);
    }

    void MoveChairs(float delta)
    {
```

Assets/Scripts/DinnerTable.cs

OLD
```
TakeKey, OpenCrack }
```
NEW
```
TakeKey, OpenCrack, LetGo }
```

Assets/Scripts/DinnerTable.cs

OLD
```
            DinnerWish.Pull => Rules.Pull(),
```
NEW
```
            DinnerWish.Pull => Rules.Pull(),
            DinnerWish.LetGo => Rules.LetGo(isStrong),
```

Assets/Scripts/DinnerTable.cs

OLD
```
        DinnerWish.Push => "Push",
```
NEW
```
        DinnerWish.Push => State.Board < 1f ? "Push" : "Keep it there. Your friend pulls the cord",
```

Assets/Scripts/DinnerTable.cs

OLD
```
            if (Rules.Step(
```
NEW
```
            (Rules.IsBlockedAhead, Rules.IsBlockedBehind) = (IsSomebodyBeside(1f), IsSomebodyBeside(-1f));
            if (Rules.Step(
```

Assets/Scripts/DinnerTable.cs

OLD
```
    void GetUp()
    {
```
NEW
```
    // Against the end of the sideboard, which slides along its wall.
    bool IsSomebodyBeside(float way)
    {
        Vector3 end = Board.position + Board.parent.forward * way * BoardHalf;
        foreach (Player body in Stage.Bodies)
        {
            Vector3 off = Board.parent.InverseTransformDirection(body.transform.position - end);
            if (Mathf.Abs(off.x) < 0.3f + body.Physique.Radius && off.z * way > -0.2f && off.z * way < body.Physique.Radius + 0.12f) return true;
        }
        return false;
    }

    void GetUp()
    {
```

Assets/Scripts/DinnerTable.cs

OLD
```
SomeWay = 0.5f, Reach = 3.5f;
```
NEW
```
SomeWay = 0.5f, Reach = 3.5f, BoardHalf = 1.12f;
```

Assets/Scripts/DinnerRules.cs

OLD
```
Together = 2.2f, Holds = 6f, SlidesBack = 0.12f,
```
NEW
```
Together = 3f, Holds = 10f, SlidesBack = 0.08f,
```

Assets/Scripts/DinnerRules.cs

OLD
```
    const float Shove = 0.2f, ShoveRest = 0.55f, ComputerShoves = 0.9f, ComputerPulls
```
NEW
```
    const float PushTime = 3.5f, ShoveEvery = 1.1f, ComputerPulls
```

Assets/Scripts/DinnerRules.cs

OLD
```
    float sinceShove = 1000f, sincePull = 1000f, sinceHelp, untilSlide;
```
NEW
```
    // Somebody stands against one of its ends.
    public bool IsBlockedAhead, IsBlockedBehind;
    float sinceShove = 1000f, sincePull = 1000f, sinceHelp, untilSlide, pushing, untilShove, open;
```

Assets/Scripts/DinnerRules.cs

OLD
```
!isStrong || sinceShove < ShoveRest) return false;
        (State.Board, State.Shoves, sinceShove) = (Math.Min(1f, State.Board + Shove), State.Shoves + 1, 0f);
        return Done();
    }
```
NEW
```
!isStrong) return false;
        pushing = Effort.Lasts;
        return Done();
    }

    public bool LetGo(bool isStrong)
    {
        if (isStrong) pushing = 0f;
        return false;
    }
```

Assets/Scripts/DinnerRules.cs

OLD
```
            if (State.Board > 0f && sinceShove > Holds && (untilSlide -= delta) <= 0f)
```
NEW
```
            pushing -= delta;
            untilShove -= delta;
            open = State.Board >= Open ? open + delta : 0f;
            if (pushing > 0f)
            {
                sinceShove = 0f;
                if (State.Board < 1f && !IsBlockedAhead)
                {
                    State.Board = Math.Min(1f, State.Board + delta / PushTime);
                    if (untilShove <= 0f) (State.Shoves, untilShove) = (State.Shoves + 1, ShoveEvery);
                    if ((untilSlide -= delta) <= 0f || State.Board >= 1f) (untilSlide, hasChanged) = (SlideStep, true);
                }
            }
            else if (State.Board > 0f && sinceShove > Holds && !IsBlockedBehind && (untilSlide -= delta) <= 0f)
```

Assets/Scripts/DinnerRules.cs

OLD
```
!isStrongPlayed && sinceShove > ComputerShoves) hasChanged |= Push(true);
```
NEW
```
!isStrongPlayed) Push(true);
```

Assets/Scripts/DinnerRules.cs

OLD
```
isStrongPlayed && State.Board >= Open && sinceShove > ComputerPulls && sinceShove < Together)
```
NEW
```
isStrongPlayed && open > ComputerPulls && sinceShove < Together)
```

Assets/Scripts/LibraryGame.cs

OLD
```
        if (State.Pusher == Me) return "Let go";

```
NEW
```

```

Assets/Scripts/LibraryGame.cs

OLD
```
"Climb the ladder" : "Push the ladder";
    }
```
NEW
```
"Climb the ladder" : "Push the ladder, and walk along";
    }

    public override bool IsHeldAt(int handle) => handle == Ladders && Me == Strong && !IsDone && State.Rider != Me;

    public override void LetGo(int handle)
    {
        if (State.Pusher == Me) Ask(new LibraryAsk { What = LibraryWish.Leave });
    }
```

Assets/Scripts/LibraryGame.cs

OLD
```
        else if (State.Rider == Me || State.Pusher == Me) Ask(
```
NEW
```
        else if (State.Rider == Me) Ask(
```

Assets/Scripts/LibraryGame.cs

OLD
```
        if (IsAlone && ask.What == LibraryWish.Leave) rules.Leave(1 - body);
```
NEW
```
        // The thin one of the computer stays up there for a while, until he is pushed again.
        if (IsAlone && ask.What == LibraryWish.Leave) untilDown = body == Strong ? StaysUp : 0.01f;
```

Assets/Scripts/LibraryGame.cs

OLD
```
    void Push(float delta)
    {
```
NEW
```
    void Push(float delta)
    {
        if (untilDown > 0f)
        {
            untilDown -= delta;
            if (State.Pusher == Me || State.Rider == Me) untilDown = 0f;
            else if (untilDown <= 0f && IsAlone && rules.Leave(1 - Me)) Changed();
        }
```

Assets/Scripts/LibraryGame.cs

OLD
```
    const float ReadsWithin = 2.4f;
```
NEW
```
    const float ReadsWithin = 2.4f, StaysUp = 8f;
    float untilDown;
```
