using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Owner: carry. The finished bomb on its way to the front door, on the trolley of the night porter: pushed together, let go, stolen, pulled back, hung on the door and lit.
// It goes with whoever took it first, so his own computer never waits for it; the others walk along around it. After House and Bags.
[DefaultExecutionOrder(28)]
public class BombRun : Post<BombRunState, BombAsk>, IUsable
{
    // From one to four carriers, in metres per second. Those who walk along have to be able to catch up.
    static readonly float[] Speeds = { 2.1f, 2.3f, 2.4f, 2.5f };
    // Seconds to hang it on the door, for how many still live. Whoever is hurt lets go, and then it begins again: so the others keep him away.
    static readonly float[] Hangs = { 6f, 7f, 10f, 11f };
    // And for somebody who began alone.
    const float HangsAlone = 2.8f;
    const float CatchesUp = 1.2f, Pulling = 1.6f;
    // One press of the key that stays down pulls this long, and this much is needed.
    const float Pull = 0.4f, PullsNeeded = 4f, SlidesBack = 0.12f, PullLasts = 0.9f;
    // In metres: from where it can be taken, when somebody has lost it, and how far from a doorway it is laid down.
    const float Reach = 3.2f, Lost = 3.6f, FromDoorway = 1.35f, Room = 0.45f;
    // Metres that it goes well, and how much of that a full turn costs.
    const float Soonest = 28f, Latest = 45f, TurnCosts = 3f;
    // Before the front door, seen from it, and before his chest.
    public static readonly Vector3 AtDoor = new Vector3(0f, 0f, 0.95f);
    static readonly Vector3 OnHisChest = new Vector3(0f, 1.05f, 0.75f);
    static readonly string[] Sounds = { "Fuse ticks", "Bomb lurches", "Bomb lands", "Bomb taken up", "Bomb rolls", "Bomb chained" };
    // It is heard from this speed, and at this one it is as loud as it gets, in metres a second.
    const float RollsFrom = 0.2f, RollsWhole = 2.2f, ChainsEvery = 0.9f, WheelWide = 0.1f;

    public static BombRun Now { get; private set; }

    // Where they want to go with it.
    public static RoomSpot Front => new RoomSpot(NightRing.Hall, InHall(new Vector3(0f, 0f, 2f)));

    // By the scene builder: the look, the trolley in it with the bomb on it, its wheels, its solid and its light.
    public BombLook Look;
    public Transform Bomb;
    public Transform[] Wheels;
    public Collider Solid;
    public Light Glow;

    readonly BombBody body = new BombBody();
    readonly float[] pulledAt = new float[Crew.Most];
    BombWhere shown;
    int leader = -1, lurches, falls, number = int.MinValue;
    float untilLurch = Latest, untilTick, sinceTick = 1f, untilChain, hangsUntil, hung;
    Vector3 lastAt;
    bool isSeen;

    protected override string Line => "bomb run";

    public bool IsStolen => State.Where == BombWhere.Stolen;
    public bool CanSteal => State.Where == BombWhere.Lies;
    public bool IsBurning => State.Where == BombWhere.Door;
    public float Left => GreatDoor.Now.State.Left;
    public bool Holds(int body) => State.Holders.Contains(body);
    public static bool IsAt(int body) => Now != null && Now.Holds(body);
    public static float Speed(int carriers) => Speeds[Mathf.Clamp(carriers, 1, Speeds.Length) - 1];

    // Where it is now on this computer, on the floor below it.
    public RoomSpot At => State.Where switch
    {
        // Where nobody draws it, whoever leads is near enough.
        BombWhere.Carried => isSeen ? House.Now.SpotOf(Vector3.up * -0.4f + body.Place, body.Front) : Crew.Now.At(State.Holders[0]),
        BombWhere.Stolen => Before(LordHunt.Now.At, OnHisChest.z),
        _ => State.At,
    };

    static RoomSpot Before(RoomSpot who, float far) => new RoomSpot(who.Room, who.At + Quaternion.Euler(0f, who.Turn, 0f) * Vector3.forward * far, who.Turn);

    void Awake() => Now = this;

    void Start()
    {
        Mixer.Here.Prepare(Sounds);
        body.Begin(Bomb);
        Show(false);
        Tune.Button("Bomb/Here", () => { if (Decides) Begin(Before(Crew.Now.At(Me), 1.4f)); }, this);
        Tune.Button("Bomb/Before the front door", () => { if (Decides) Begin(new RoomSpot(NightRing.Hall, InHall(new Vector3(0f, 0f, 3f)))); }, this);
        Tune.Text("Bomb/Now", () => $"{State.Where}, held by {string.Join(" ", State.Holders)}, loose {State.Loose:0.0}", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    static Vector3 InHall(Vector3 fromDoor) => House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(GreatDoor.Now.transform.TransformPoint(fromDoor));

    // ---- What can be done with it

    public string Prompt => State.Where switch
    {
        BombWhere.Lies => Bags.Now.IsLaden(Me) ? Prompts.No("Your arms are full") : "Push the bomb",
        BombWhere.Carried when !Holds(Me) => Bags.Now.IsLaden(Me) ? Prompts.No("Your arms are full") : "Help push the bomb",
        BombWhere.Stolen => "Pull it out of his arms",
        _ => "",
    };
    public bool IsHeld => IsStolen;
    public void Use(Player player) => Ask(IsStolen ? BombWish.Pull : BombWish.Hold);
    // From the front door, by whoever holds it: again and again as long as the key is down.
    public void Place() => Ask(BombWish.Place);
    public string HangsHow => State.Hung > 0f ? $"Chain the bomb to the door ({State.Hung * 100f:0}%)" : "Chain the bomb to the door";

    void Ask(BombWish what) => Ask(new BombAsk { What = (int)what });

    // ---- Only where it is decided

    public void Begin(RoomSpot at)
    {
        State.Holders.Clear();
        (State.Where, State.At, State.Loose, State.Hung) = (BombWhere.Lies, at, 0f, 0f);
        Changed();
    }

    public void End()
    {
        State.Holders.Clear();
        State.Where = BombWhere.None;
        Changed();
    }

    // Out of all hands, also his.
    public void Drop()
    {
        if (State.Where is not (BombWhere.Carried or BombWhere.Stolen)) return;
        RoomSpot at = Floor(At);
        State.Holders.Clear();
        (State.Where, State.At, State.Loose, State.Hung) = (BombWhere.Lies, at, 0f, 0f);
        State.Falls++;
        Changed();
    }

    public void Steal()
    {
        if (!CanSteal) return;
        (State.Where, State.Loose) = (BombWhere.Stolen, 0f);
        Changed();
    }

    // One pull. Everybody who does it adds his own.
    public void PullBack(int body)
    {
        if (!IsStolen || !CanHold(body) || Stretch.Between(Crew.Now.At(body), At) > Reach) return;
        if (!Holds(body)) State.Holders.Add(body);
        pulledAt[body] = Time.time;
        State.Loose += Pull / PullsNeeded;
        if (State.Loose >= 1f) (State.Where, State.Loose) = (BombWhere.Carried, 0f);
        Changed();
    }

    // It is blown up with the door.
    public void Bang()
    {
        State.Where = BombWhere.Gone;
        Changed();
        LastDay.Now.Next(EndStage.Chase);
    }

    static bool CanHold(int body) => Crew.Now.IsPlaying(body) && Night.Now.IsLoose(body) && !Hunter.Now.Drags(body) && !Hunter.Now.IsHidden(body) && !LastBlow.Now.Has(body) && !LordHunt.Now.IsDown(body);

    protected override void Judge(BombAsk ask, int body)
    {
        switch ((BombWish)ask.What)
        {
            case BombWish.Hold:
                if (State.Where is not (BombWhere.Lies or BombWhere.Carried) || Holds(body) || !CanHold(body) || Bags.Now.IsLaden(body) || Stretch.Between(Crew.Now.At(body), At) > Reach) return;
                State.Holders.Add(body);
                State.Where = BombWhere.Carried;
                break;
            case BombWish.LetGo:
                if (State.Where != BombWhere.Carried || !Holds(body)) return;
                Release(body);
                break;
            case BombWish.Pull:
                PullBack(body);
                return;
            case BombWish.Place:
                if (State.Where != BombWhere.Carried || !Holds(body) || !GreatDoor.Now.CanLight(Crew.Now.At(body))) return;
                hangsUntil = Time.time + Player.PushAgain * 1.6f;
                return;
        }
        Changed();
    }

    static int Living
    {
        get
        {
            int living = 0;
            foreach (int body in Crew.Now.Playing) if (!Night.Now.IsDead(body)) living++;
            return living;
        }
    }

    // Every moment that somebody keeps the key down at the door.
    void HangUp(float delta)
    {
        if (State.Where != BombWhere.Carried || Time.time > hangsUntil) return;
        State.Hung += delta / (Crew.Now.Playing.Count == 1 ? HangsAlone : Hangs[Mathf.Clamp(Living, 1, Hangs.Length) - 1]);
        if (State.Hung >= 1f)
        {
            State.Holders.Clear();
            (State.Where, State.At) = (BombWhere.Door, new RoomSpot(NightRing.Hall, InHall(AtDoor), GreatDoor.Now.transform.localEulerAngles.y));
            GreatDoor.Now.Light(LordLeap.Bang);
            // It hangs, so it is won.
            LordHunt.Now.End();
        }
        Changed();
    }

    // The next one leads. After the last one it stands on the floor.
    void Release(int body)
    {
        RoomSpot at = State.Holders.Count == 1 ? Floor(At) : default;
        State.Holders.Remove(body);
        if (State.Holders.Count == 0) (State.Where, State.At, State.Hung) = (BombWhere.Lies, at, 0f);
        Changed();
    }

    // The nearest free floor that is not in a doorway: there it would shut in whoever is behind it.
    static RoomSpot Floor(RoomSpot at)
    {
        NpcGround ground = House.Now.Ground(at.Room);
        for (float far = 0f; far < 4f; far += 0.25f)
            for (int i = 0; i < (far == 0f ? 1 : 16); i++)
                if (ground.Stands(at.At + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far, Room, out Vector3 floor) && !IsInDoorway(at.Room, floor)) return new RoomSpot(at.Room, floor, at.Turn);
        return at;
    }

    static bool IsInDoorway(int room, Vector3 place)
    {
        for (int port = 0; port < House.Ports(room); port++) if ((House.Now.PortOf(room, port).At - place).magnitude < FromDoorway) return true;
        return false;
    }

    void Decide(float delta)
    {
        if (State.Where == BombWhere.Carried)
            for (int i = State.Holders.Count - 1; i >= 0; i--)
            {
                int body = State.Holders[i];
                // Seen from whoever leads, and he never loses it.
                if (!CanHold(body) || i > 0 && Stretch.Between(Crew.Now.At(body), At) > Lost) Release(body);
            }
        if (State.Where == BombWhere.Carried) Stumble();
        HangUp(delta);
        if (!IsStolen) return;
        if (State.Holders.RemoveAll(body => !CanHold(body) || Time.time - pulledAt[body] > PullLasts) > 0) Changed();
        if (State.Holders.Count > 0 || State.Loose == 0f) return;
        State.Loose = Mathf.Max(0f, State.Loose - SlidesBack * delta);
        Changed();
    }

    // Sooner after a sharp turn, later with more hands on it.
    void Stumble()
    {
        RoomSpot at = Crew.Now.At(State.Holders[0]);
        float gone = Vector3.Distance(at.At, lastAt);
        lastAt = at.At;
        // Through a door the numbers are those of another room.
        if (gone < 1f) untilLurch -= gone / Mathf.Sqrt(State.Holders.Count) + Mathf.Abs(body.Turning) / 360f * TurnCosts * Time.deltaTime;
        if (untilLurch > 0f) return;
        untilLurch = Random.Range(Soonest, Latest);
        State.Lurches++;
        Changed();
    }

    // ---- Every frame

    protected override void Heard(BombRunState before)
    {
        // Whoever comes in later does not hear what happened before.
        if (before == null) (lurches, falls, shown, hung) = (State.Lurches, State.Falls, State.Where, State.Hung);
    }

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide(Time.deltaTime);
        Player me = Crew.Now.Mine;
        bool isMine = Holds(Me);
        me.Pace = !isMine ? 0f : IsStolen ? Pulling : Speed(State.Holders.Count) * (State.Holders[0] == Me ? 1f : CatchesUp);
        if (isMine && !IsStolen && me.HasControl && Keys.Down(Do.Put)) Ask(BombWish.LetGo);
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        int leads = State.Where == BombWhere.Carried ? State.Holders[0] : -1;
        if (shown != State.Where || leads != leader) Turn(leads);
        (shown, leader) = (State.Where, leads);
        RoomSpot at = At;
        Show(State.Where is not (BombWhere.None or BombWhere.Gone) && House.Now.IsPlaced(at.Room) && (leads < 0 || Crew.Now.Bodies[leads].gameObject.activeInHierarchy));
        if (isSeen)
        {
            Look.Show(BombLook.Most, BombLook.Most);
            Move(at, leads, delta);
            Mark(Holds(Me) ? -1 : House.Now.DrawnIn(at));
            foreach (int holder in State.Holders) if (Crew.Now.Bodies[holder].gameObject.activeInHierarchy) body.Hands(Crew.Now.Bodies[holder], Bags.Now.WalkerOf(holder));
            if (Holds(Me) && leads != Me) body.Keep(Crew.Now.Mine, delta);
            foreach (Transform wheel in Wheels) wheel.localRotation = Quaternion.Euler(0f, 0f, -body.Rolled / WheelWide * Mathf.Rad2Deg);
            Touch();
        }
        if (lurches != State.Lurches && isSeen) Lurch();
        if (falls != State.Falls && isSeen) Mixer.Here.Play("Bomb lands", Bomb.position, 1f).minDistance = 5f;
        (lurches, falls) = (State.Lurches, State.Falls);
        Tick(delta);
        Chain(delta);
    }

    // Heard and told as long as somebody hangs it on the door.
    void Chain(float delta)
    {
        bool isMore = State.Where == BombWhere.Carried && State.Hung > hung;
        if (isMore && hung == 0f && !Holds(Me)) NetNotice.Show("The bomb is being chained to the door. Keep Gerald away from it!");
        untilChain -= delta;
        if (isMore && isSeen && untilChain <= 0f)
        {
            untilChain = ChainsEvery;
            Mixer.Here.Play("Bomb chained", Bomb.position + Vector3.up * 0.8f, 0.8f);
        }
        hung = State.Hung;
    }

    // From one pair of hands to another, or to the floor: it goes there and does not jump.
    void Turn(int leads)
    {
        body.Change(leads >= 0 ? Crew.Now.Bodies[leads] : null);
        if (isSeen && leads >= 0 && leader < 0) Mixer.Here.Play("Bomb taken up", Bomb.position, 0.7f);
        else if (isSeen && State.Where is BombWhere.Lies or BombWhere.Door && falls == State.Falls && shown == BombWhere.Carried) Mixer.Here.Play("Bomb lands", Bomb.position, 0.45f);
    }

    void Move(RoomSpot at, int leads, float delta)
    {
        if (leads >= 0)
        {
            body.Follow(Crew.Now.Bodies[leads], leads == Me, State.Holders.Count, delta);
            float rolls = Mathf.InverseLerp(RollsFrom, RollsWhole, Vector3.ProjectOnPlane(Crew.Now.Bodies[leads].Speed, Vector3.up).magnitude);
            if (rolls > 0f) Mixer.Here.Keep("Bomb rolls", Bomb, 0.85f * Mathf.Sqrt(rolls), Mathf.Lerp(0.75f, 1.05f, rolls));
            return;
        }
        Vector3 place = House.Now.World(at);
        float turn = House.Now.Rooms[at.Room].transform.eulerAngles.y + at.Turn;
        if (IsStolen) body.Hang(Lord.Now.BombSeat.position, turn, State.Holders.Count > 0 ? 0.35f + State.Loose : 0f, delta);
        // On the door it snaps into place.
        else body.Lie(place, turn, IsBurning ? 1f : delta);
    }

    // It is carried past people, and never pushes them or shuts them in.
    void Touch()
    {
        Player me = Crew.Now.Mine;
        bool isLying = State.Where is BombWhere.Lies or BombWhere.Door;
        // Whoever has it in his arms has to reach past it for a door.
        if (Solid.enabled == (Holds(Me) && !IsStolen)) Solid.enabled = !Solid.enabled;
        if (Solid.enabled) Physics.IgnoreCollision(Solid, me.GetComponent<CharacterController>(), !isLying || body.Beside(me.transform.position) < 0.5f + me.Physique.Radius);
    }

    void Lurch()
    {
        body.Lurch(State.Lurches);
        Mixer.Here.Play("Bomb lurches", Bomb.position, 0.8f);
        if (!Holds(Me)) return;
        Player me = Crew.Now.Mine;
        me.Nudge(body.Falling * 0.35f);
    }

    // By itself it ticks once a second (BombLook), and over that faster and faster with the fuse. Its light goes along, never more than three times a second.
    void Tick(float delta)
    {
        sinceTick += delta;
        Glow.enabled = isSeen;
        Glow.intensity = Settings.FewFlashes.IsOn ? 1.5f : 1.1f + 2.2f * Mathf.Exp(-5f * sinceTick);
        if (!isSeen || !IsBurning || (untilTick -= delta) > 0f) return;
        untilTick = Mathf.Lerp(0.14f, 0.7f, Left / LordLeap.Bang);
        Mixer.Here.Play("Fuse ticks", Bomb.position, 0.5f);
        if (sinceTick > 0.34f) sinceTick = 0f;
    }

    void Show(bool isSeen)
    {
        this.isSeen = isSeen;
        if (Look.gameObject.activeSelf != isSeen) Look.gameObject.SetActive(isSeen);
    }

    void Mark(int room)
    {
        if (number == room) return;
        number = room;
        House.Mark(Look, room);
        House.MarkLamp(Glow, room < 0 ? House.Now.Here : room);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
