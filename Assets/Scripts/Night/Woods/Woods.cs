using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The woods behind the Glutton, once in a whole game: whoever stands in his mouth when it shuts goes in together and comes out together. For the others the night goes on. The host decides, WoodsRules says how; every computer brings its own body there and back.
// They stand in a place of their own, and the Glutton room is put below it: so everybody inside is still in that room for the rest of the game, only far from its middle, and on his computer nothing else of the castle stands.
// After House and Spectate, and after everybody who poses a body.
[DefaultExecutionOrder(45)]
public class Woods : Post<WoodsState, WoodsAsk>
{
    // Metres that the Glutton room hangs below the woods.
    const float Below = 300f;
    // Seconds between two words of the host, and how far a clock here may be off before it is put right.
    const float TellAgain = 1f, Off = 0.25f;
    // In the throat: the pace of whoever crawls, how far he gets before the slowest place, how high his eyes are, and how far apart two are.
    const float Crawls = 1.3f, Leads = 3.5f, CrawlEyes = 0.55f, CrawlsApart = 0.9f, Row = 1.2f;
    // How long it stays dark after he shut his mouth, and how much is left of what shakes for whoever wants a calm view.
    const float Dark = 1.6f, Calm = 0.25f;
    const float Reads = 9f;
    // Seconds that are left of the night when he has spat them out.
    const float LeastAfter = 60f;
    // How long it is dark for whoever he swallows, and from how far the others hear that.
    const float Gulp = 0.7f, GulpCarries = 90f;
    // Beside each other: out on the path, and on the floor before him.
    const float Apart = 0.8f;
    static readonly Vector3 SpatOut = new Vector3(0f, -1f, 1.2f), SpatOutDead = new Vector3(0f, -1f, 1.5f);

    public static Woods Now { get; private set; }

    // The mouth is at its origin, see WoodsMap. Off as long as nobody is inside.
    public Transform Place;
    public WoodsPart[] Parts;
    // Before the holes until everybody is there, and behind them until everybody is through; on the way back that one is shut again.
    public Collider BeforeHoles, BehindHoles;
    // In the mouth of the gate, until the way back goes through it.
    public Collider Gate;
    public WoodsRoot[] Roots;
    public WoodsRoot Heart;
    public WoodsSpit Spit;

    WoodsRules rules;
    WoodsStage shown = WoodsStage.Over;
    bool isInside, isHome;
    int swallowed;
    float untilSwallowed;
    float untilTell;
    // How the Glutton room stood before.
    Pose stood;

    protected override string Line => "woods";
    static Player Mine => Crew.Now.Mine;

    public static bool IsOn => Now.State.IsOn;
    // Inside, or just spat out: nobody finds or hurts him, and one o'clock does not count for him.
    public static bool Holds(int body) => IsOn && NightRules.Has(Now.State.In, body);
    // Nobody who lives is outside: the clock of the night, the demon and the cleaning lady stand still.
    public static bool StopsNight
    {
        get
        {
            if (!IsOn) return false;
            foreach (int body in Crew.Now.Playing) if (!Night.Now.IsDead(body) && !Holds(body)) return false;
            return true;
        }
    }
    // What lies in there is nowhere yet: nothing is kept for the next evening.
    public static bool IsBetween => IsOn && Now.State.Stage < WoodsStage.Over;
    // A place that only is in the Glutton room because that hangs below the woods.
    public static bool IsAt(RoomSpot spot) => spot.Room == NightRing.Glutton && spot.At.y > Below / 2f;
    // As many as live inside.
    public int RootCount => WoodsRules.Count(State.In);
    // Among those, or -1 for whoever is not inside.
    public int PlaceOf(int body) => NightRules.Has(State.In, body) ? WoodsRules.PlaceOf(State.In, body) : -1;
    // He swallowed this one in the chase: no body any more until the others are in or too late, see Spectate.
    public static bool IsSafe(int body) => IsOn && Now.State.Stage == WoodsStage.Chase && NightRules.Has(Now.State.Safe, body);
    // He has this one: no body any more either, but among the dead when it is over.
    public static bool IsCaught(int body) => IsOn && Now.State.Stage == WoodsStage.Chase && NightRules.Has(Now.State.Caught, body);
    // He comes after this one.
    public static bool IsHunted(int body) => Holds(body) && Now.State.Stage == WoodsStage.Chase && !IsThrough(body);
    public static bool IsThrough(int body) => IsSafe(body) || IsCaught(body);
    public string TellSafe()
    {
        return $"You are safe. {WoodsRules.Count(rules.Out)} of {RootCount} still out there";
    }

    // For TalkVoice: whoever is safe calls out of the mouth. To each other they just talk, and in the castle nobody hears it.
    public NightTied.Call? CallOf() => IsThrough(Me) || !isInside ? null : new NightTied.Call(Place.TransformPoint(WoodsMap.WayOut + Vector3.up * 2f), 0f, 0);

    bool HasMe => NightRules.Has(State.In, Me);
    // Whoever plays here is in there, or is dead and watches somebody who is.
    public bool IsMine => IsOn && Crew.Now.IsIn && (HasMe || Spectate.Now.IsOn && Spectate.Now.Body >= 0 && Holds(Spectate.Now.Body));

    void Awake()
    {
        Now = this;
        rules = new WoodsRules(State);
    }

    void Start()
    {
        Tune.Button("Woods/Fill the Glutton", () => GluttonFeed.Now.Fill(), this);
        Tune.Button("Woods/Next stage", () => { if (Decides && IsOn) State.Since = State.Idle = 1000f; }, this);
        Tune.Text("Woods/Now", () => $"{State.Stage} for {State.Since:0.0} s, inside {State.In}, pulled {State.Pulled:0.00}, hands {string.Join(" ", State.Hands)}, heart {State.Heart}, safe {State.Safe}, caught {State.Caught}, lost {State.Lost}, he is at {WoodsChase.ManAt(State.Since):0} of {WoodsChase.Long:0} m", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- At the man in the tree

    public string RootPrompt(int root) => State.Hands[root] >= 0 && State.Hands[root] != Me ? Prompts.No("Somebody has this one. Take another") : RootCount == 1 ? "Pull" : "Pull, all of you at once";
    public string HeartPrompt => Bags.Now.HasRoom(Me, Good.WoodHeart) ? "Take it out" : Prompts.No("Put something down first");
    public void Pull(int root) => Ask(WoodsWhat.Pull, root);
    public void LetGo() => Ask(WoodsWhat.LetGo, 0);
    public void TakeHeart() => Ask(WoodsWhat.TakeHeart, 0);
    void Ask(WoodsWhat what, int root) => Ask(new WoodsAsk { What = (int)what, Root = root });

    // ---- Where it is decided

    protected override void Judge(WoodsAsk ask, int body)
    {
        bool isRight = false;
        switch ((WoodsWhat)ask.What)
        {
            case WoodsWhat.Pull: isRight = rules.Pull(body, ask.Root); break;
            case WoodsWhat.LetGo: isRight = rules.LetGo(body); break;
            case WoodsWhat.TakeHeart:
                isRight = rules.IsHeartBare && Bags.Now.Hand(body, Good.WoodHeart);
                if (isRight) rules.TakeHeart(body);
                break;
        }
        if (isRight) Changed();
    }

    void Decide()
    {
        int living = 0;
        foreach (int body in Crew.Now.Playing) if (!Night.Now.IsDead(body)) living |= 1 << body;
        if (!IsOn)
        {
            int taken = GluttonFeed.Now.Taken;
            if (taken == 0) return;
            GluttonFeed.Now.ShutForGood();
            foreach (int body in Crew.Now.Playing) if (NightRules.Has(taken, body)) LeaveCoffin(body, taken);
            rules.Enter(taken);
            Changed();
            return;
        }
        if (State.Stage == WoodsStage.Spit && SkipVote.Now.HasAgreed(SkipVote.Spit)) State.Since = float.MaxValue;
        WoodsStage before = State.Stage;
        bool isNew = rules.Step(Time.deltaTime, living, At);
        if (State.Stage == WoodsStage.Spit && before != WoodsStage.Spit) SkipVote.Now.Open(SkipVote.Spit);
        if (State.Stage == WoodsStage.Over && before != WoodsStage.Over) SpitOut();
        if (!isNew && (untilTell -= Time.deltaTime) > 0f) return;
        untilTell = TellAgain;
        Changed();
    }

    // In the space of the woods, also on a computer where they do not stand.
    public static Vector3 At(int body) => Crew.Now.At(body).At + Vector3.down * Below;

    // With somebody at the other end who stays outside.
    static void LeaveCoffin(int body, int taken)
    {
        BagThing thing = Bags.Now.Holds(body);
        if (thing != null && thing.Other >= 0 && !(NightRules.Has(taken, thing.Body) && NightRules.Has(taken, thing.Other))) Bags.Now.LayDown(body, Before(0, 1));
    }

    // Whoever was too late dies by the ordinary rules, and what was left in there lies before him. The others get a minute, or are at home when it is past midnight.
    void SpitOut()
    {
        if ((State.In & ~State.Lost) != 0)
        {
            State.IsHome = Night.Now.State.Phase == NightPhase.Demon;
            if (State.IsHome) House.Now.Open(Night.Now.Bedroom, Night.Now.DoorOut, false);
            else Night.Now.GiveTime(LeastAfter);
        }
        for (int i = 0; i < Crew.Most; i++) if (NightRules.Has(State.In & State.Lost, i)) Night.Now.Die(i, Before(PlaceOf(i), RootCount, true));
        int count = 0;
        foreach (BagThing thing in Bags.Now.State.Things.Where(t => !t.IsCarried && IsAt(t.At)).ToArray())
        {
            RoomSpot floor = Before(count % Crew.Most, Crew.Most);
            floor.At += Quaternion.Euler(0f, count * 80f, 0f) * Vector3.forward * 0.4f;
            floor.Turn = count++ * 70f;
            Bags.Now.LayDown(thing, floor);
        }
    }

    // On the floor before the Glutton, with the back to him. The dead lie a little nearer to him, where more of the floor is flat.
    public static RoomSpot Before(int place, int count, bool isDead = false) => new RoomSpot(NightRing.Glutton, (isDead ? SpatOutDead : SpatOut) + Vector3.right * ((place - (count - 1) / 2f) * Apart), 180f);

    // ---- On every computer

    protected override void Heard(WoodsState before)
    {
        rules = new WoodsRules(State);
        if (before != null && before.IsOn && before.Stage == State.Stage && Mathf.Abs(before.Since - State.Since) < Off) State.Since = before.Since;
    }

    protected override void Update()
    {
        if (Decides) Decide();
        else if (IsOn) rules.Run(Time.deltaTime);
        base.Update();
        // Whoever waits in bed for the next night never comes here.
        bool isIn = IsMine && State.Stage < WoodsStage.Spit;
        if (isIn && !isInside) GoIn();
        if (!isIn && isInside) ComeBack();
        isInside = isIn;
        bool wasHome = isHome;
        isHome = IsOn && State.IsHome;
        if (isHome && !wasHome && HasMe && !NightRules.Has(State.Lost, Me)) Crew.Now.WakeMe();
        if (isIn) Swallow();
        if (isIn && HasMe) TellWhatToDo();
        if (!isIn || shown == State.Stage) return;
        shown = State.Stage;
        BeforeHoles.enabled = shown < WoodsStage.Holes;
        BehindHoles.enabled = shown < WoodsStage.Rim || shown == WoodsStage.Chase;
        Gate.enabled = shown < WoodsStage.Chase;
        if (HasMe) BringMe();
    }

    void Swallow()
    {
        int more = State.Safe & ~swallowed;
        (swallowed, untilSwallowed) = (State.Safe, untilSwallowed - Time.deltaTime);
        if (more == 0) return;
        Mixer.Here.Play("Glutton swallows", Place.TransformPoint(WoodsMap.WayOut + Vector3.up * 2f)).minDistance = GulpCarries;
        if (NightRules.Has(more, Me)) untilSwallowed = Gulp;
    }

    // What everybody has to do together, for as long as it takes to read it.
    void TellWhatToDo()
    {
        if (State.Stage == WoodsStage.Tree)
        {
            int pulling = State.Hands.Count(body => body >= 0);
            if (rules.IsHeartBare) Mine.Tell("Take the heart out of him");
            else if (State.Hands.Contains(Me) && pulling < RootCount) Mine.Tell($"He only gives when everybody pulls at once: {pulling} of {RootCount}");
            else if (pulling == 0 && State.Since < Reads) Mine.Tell(RootCount == 1 ? "Pull the root out of him" : "Pull the roots out of him, all of you at once");
        }
        if (State.Stage != WoodsStage.Chase) return;
        int safe = WoodsRules.Count(State.Safe);
        if (IsThrough(Me)) return;
        if (Mine.HasArmsFull || Mine.MayNotRun) Mine.Tell("Too heavy to run. Drop it");
        else if (State.Since < WoodsChase.Loose) Mine.Tell("He is coming loose. Out through the gate");
        else if (safe > 0) Mine.Tell($"Run, and jump to the mouth: {safe} of {RootCount} are safe");
        else if (State.Since < WoodsChase.Comes + Reads) Mine.Tell("Run. Do not let him reach you");
    }

    void GoIn()
    {
        Transform room = House.Now.Rooms[NightRing.Glutton].transform;
        (stood, shown) = (new Pose(room.position, room.rotation), WoodsStage.Over);
        Trips.Now.Wake();
        House.Now.Stand(NightRing.Glutton, Place.position + Vector3.down * Below, Quaternion.identity);
        Place.gameObject.SetActive(true);
    }

    void ComeBack()
    {
        foreach (WoodsPart part in Parts) part.Leave();
        Place.gameObject.SetActive(false);
        House.Now.Stand(NightRing.Glutton, stood.position, stood.rotation);
        House.Now.Land();
        NightEyes.Now.Blink();
        if (HasMe)
        {
            Mine.Crawls = null;
            House.Now.Bring(Before(PlaceOf(Me), RootCount));
        }
        else if (Spectate.Now.IsOn && Spectate.Now.Body >= 0) House.Now.Bring(Crew.Now.At(Spectate.Now.Body));
        if (IsMine && State.Stage == WoodsStage.Spit) Spit.Begin(State.In, State.Lost, State.Heart);
    }

    // Where my own body begins in this stage.
    void BringMe()
    {
        Mine.Crawls = shown == WoodsStage.Throat ? Crawl : null;
        int place = PlaceOf(Me);
        float aside = (place - (RootCount - 1) / 2f) * Apart;
        if (shown == WoodsStage.Throat) Put(new Vector3((place % 2 - 0.5f) * CrawlsApart, 0f, Row * (place / 2 + 0.5f) - WoodsMap.ThroatLong), 0f);
        // In the Silence WoodsSpew brings him.
        else if (shown != WoodsStage.Silence && At(Me).z < WoodsRules.LeastFor(shown) - 0.1f) Put(OnPath(WoodsRules.LeastFor(shown) + 0.5f) + Vector3.right * aside, 0f);
    }

    void Put(Vector3 place, float turn)
    {
        NightEyes.Now.Blink();
        Mine.Place(Place.TransformPoint(place) + Vector3.up * 0.05f, Place.eulerAngles.y + turn, 0f);
    }

    static Vector3 OnPath(float z)
    {
        Vector3[] path = WoodsMap.Path;
        int next = Array.FindIndex(path, p => p.z >= z);
        return next <= 0 ? new Vector3(next < 0 ? path[path.Length - 1].x : path[0].x, 0f, z) : Vector3.Lerp(path[next - 1], path[next], Mathf.InverseLerp(path[next - 1].z, path[next].z, z));
    }

    // He swallows, and nobody stays behind or gets far ahead.
    float Crawl(Vector2 steer, float delta)
    {
        Vector3 at = Place.InverseTransformPoint(Mine.transform.position) + Place.InverseTransformDirection(Mine.transform.TransformDirection(steer.x, 0f, steer.y)) * (Crawls * delta);
        float least = Mathf.Min(WoodsSpew.Waits, WoodsRules.SwallowedTo(State.Since)), half = WoodsMap.ThroatHalf - Mine.Physique.Radius;
        Mine.transform.position = Place.TransformPoint(new Vector3(Mathf.Clamp(at.x, -half, half), 0f, Mathf.Clamp(at.z, least, Mathf.Min(WoodsSpew.Waits, least + Leads))));
        return CrawlEyes;
    }

    void LateUpdate()
    {
        if (!isInside) return;
        bool isTree = State.Stage == WoodsStage.Tree;
        for (int i = 0; i < Roots.Length; i++) Show(Roots[i], isTree && State.Pulled < 1f && i < RootCount);
        Show(Heart, rules.IsHeartBare);
        if (untilSwallowed > 0f) NightEyes.Now.Hold(1f);
        if (State.Stage == WoodsStage.Throat) NightEyes.Now.Hold(Mathf.Clamp01(1.4f - State.Since / Dark));
        Transform view = Crew.Now.View.transform;
        Vector3 eye = Place.InverseTransformPoint(view.position);
        var now = new WoodsMoment(State.Stage, State.Since, State.Pulled, Mathf.Clamp01(eye.z / WoodsMap.Trunk.z), Time.deltaTime, Settings.CalmCamera.IsOn ? Calm : 1f, eye, Place.InverseTransformDirection(view.forward));
        foreach (WoodsPart part in Parts) part.Show(now);
    }

    static void Show(WoodsRoot root, bool isThere)
    {
        if (root.gameObject.activeSelf != isThere) root.gameObject.SetActive(isThere);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Now = null;
}
