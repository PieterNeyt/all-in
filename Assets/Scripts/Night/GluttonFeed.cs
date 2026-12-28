using System;
using System.Linq;
using UnityEngine;

// Feeding the Glutton: loot goes in and is gone, anything else he spits back on the floor. He remembers what he had. When it is enough his mouth is the way into the Woods, once, and then he sleeps for good.
// The host says what he had, every computer lets the thing fly and his face answer. Before Bags, which does not draw what is in his mouth.
[DefaultExecutionOrder(26)]
public class GluttonFeed : Post<GluttonState, GluttonAsk>, IUsable, IKept
{
    // Seconds that a thing flies in and out, and how high it goes.
    const float Flies = 0.6f, Out = 0.55f, Arc = 0.5f;
    // Where it leaves the hand, seen from the feet.
    const float HandHigh = 1.25f, Before = 0.35f;
    // How large a thing may be between his lips, and how small it gets on his tongue.
    const float Mouthful = 0.85f, Least = 0.45f;
    // On the plan from his lips to whoever throws. How fast the cracks brighten, and from when.
    const float Reach = 4f, Brightens = 0.3f, BrightensAt = 4.4f;
    // In the room: how far aside and from where on somebody stands in his mouth, and how long he waits for the others, and when all who live are in.
    const float MouthHalf = 1.1f, MouthFrom = 2.3f, Waits = 10f, WaitsForAll = 1f;
    // Between his lips and on his tongue, in his own measure.
    static readonly Vector3 Lips = new Vector3(0f, 1.2f, 0.58f), Tongue = new Vector3(0f, 1.16f, 0.24f);

    public static GluttonFeed Now { get; private set; }

    public GluttonMouth Mouth;
    public Room Room;
    // Where he spits, in the room: before the puddle, where the floor is flat.
    public Vector3 Floor;
    // In the way as long as nobody can walk into him.
    public Collider[] Solids;

    // The last meal that this computer knows of, how long ago it was thrown, and how long he has had enough and how long he is shut for good; below 0 when he has not or is not.
    int seen;
    float meal = GluttonMouth.Eats + 60f, full = -1f, shut = -1f, share, free, stood, gathered;
    int inMouth;
    FeedMeter meter;
    GameObject flying;
    Vector3 from;
    Quaternion turns;
    float size;

    protected override string Line => "glutton";

    float Busy => State.WasGood ? GluttonMouth.Eats : GluttonMouth.Spits;
    bool IsSpitting => State.Meals > 0 && !State.WasGood && (seen != State.Meals || meal < GluttonMouth.LetsGo + Out);

    // It is in his mouth, or on its way there and back.
    public bool Hides(BagThing thing) => thing.Id == State.Spat && IsSpitting;

    public string Prompt
    {
        get
        {
            if (State.IsOver) return Prompts.No("He is full, and asleep");
            if (State.IsFull) return "";
            if (seen != State.Meals || meal < Busy) return Prompts.No("His mouth is full");
            return Bags.Now.Held(Me) == Good.None ? Prompts.No("He is hungry. Bring him something") : "Throw it in his mouth";
        }
    }

    public void Use(Player player)
    {
        if (Bags.Now.Holds(Me) is BagThing thing) Ask(new GluttonAsk { Thing = thing.Id });
    }

    void Awake() => (Now, meter) = (this, FeedMeter.Make(transform));

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- For the next evening

    public string KeptName => "glutton";
    public string Keep() => JsonUtility.ToJson(new GluttonKept { Eaten = State.Eaten, Need = State.Need, IsOver = State.IsOver });

    public void GiveBack(string words)
    {
        var kept = JsonUtility.FromJson<GluttonKept>(words);
        (State.Eaten, State.Need, State.IsOver) = (kept.Eaten, kept.Need, kept.IsOver);
        ShowAtOnce();
        Changed();
    }

    // ---- The way in

    bool IsWayIn => State.IsOpen && full >= GluttonMouth.Gapes;

    bool IsInMouth(int body) => Night.Now.IsLoose(body) && !LastBlow.Now.Has(body) && !Hunter.Now.Drags(body) && !Maid.Now.Has(body) && Crew.Now.At(body) is RoomSpot at && at.Room == NightRing.Glutton && Mathf.Abs(at.At.x) < MouthHalf && at.At.z > MouthFrom;

    // Before midnight, and not while the last day or the front door goes on.
    static bool MayShut => Night.Now.State.Phase == NightPhase.Out && !LastDay.Now.IsOn && !GreatDoor.IsBlown && GreatDoor.Now.State.Left < 0f;

    // Only where it is decided, a bit for every body: whom he shuts his mouth on now, or 0.
    public int Taken => stood >= Waits || gathered >= WaitsForAll ? inMouth : 0;

    // Whoever stands in it first starts it; when nobody is left in it, it begins again.
    void Gather()
    {
        int living = 0;
        inMouth = 0;
        foreach (int body in Crew.Now.Playing)
        {
            if (!Night.Now.IsDead(body)) living |= 1 << body;
            if (IsWayIn && MayShut && IsInMouth(body)) inMouth |= 1 << body;
        }
        stood = inMouth != 0 ? stood + Time.deltaTime : 0f;
        gathered = inMouth != 0 && inMouth == living ? gathered + Time.deltaTime : 0f;
        int left = inMouth != 0 ? Mathf.Max(1, Mathf.CeilToInt(Waits - stood)) : 0;
        if (left == State.Shuts) return;
        State.Shuts = left;
        Changed();
    }

    public void ShutForGood()
    {
        (State.IsOver, State.Shuts, stood, gathered, inMouth) = (true, 0, 0f, 0f, 0);
        Night.Now.State.HasGluttonHad = true;
        Changed();
    }

    // To try it.
    public void Fill()
    {
        if (!Decides) return;
        State.Need = State.Eaten = GluttonState.NeedOf(Crew.Now.Playing.Count);
        State.IsOver = Night.Now.State.HasGluttonHad = false;
        Changed();
    }

    // ---- Where it is decided

    protected override void Judge(GluttonAsk ask, int body)
    {
        // Whoever has the other end of a coffin holds it too.
        BagThing thing = Bags.Now.Holds(body);
        if (thing == null || thing.Id != ask.Thing || State.IsFull || Time.time < free || !Night.Now.IsLoose(body) || !IsNear(Crew.Now.At(body))) return;
        (State.Last, State.LastBy, State.WasGood) = (thing.What, body, Goods.IsLoot(thing.What));
        State.Meals++;
        if (State.WasGood)
        {
            State.Eat(BagRules.WorthOf(thing), Crew.Now.Playing.Count);
            Bags.Now.Spend(body);
        }
        else
        {
            State.Spat = thing.Id;
            Bags.Now.LayDown(body, new RoomSpot(NightRing.Glutton, Floor + Vector3.right * (0.45f * (State.Meals % 3 - 1)), State.Meals * 70f));
        }
        free = Time.time + Busy;
        Changed();
    }

    bool IsNear(RoomSpot at)
    {
        Vector3 way = Room.transform.InverseTransformPoint(Mouth.transform.TransformPoint(Lips)) - at.At;
        return at.Room == NightRing.Glutton && new Vector2(way.x, way.z).magnitude < Reach;
    }

    protected override void Update()
    {
        base.Update();
        if (IsWayIn && Crew.Now.IsPlaying(Me) && !Night.Now.IsDead(Me) && Crew.Now.At(Me).Room == NightRing.Glutton) TellWayIn();
        if (!Decides) return;
        Gather();
        // At home some of them can still be on their way into the game.
        if (Night.Now.State.Phase is NightPhase.Out or NightPhase.Demon && State.Fits(Crew.Now.Playing.Count)) Changed();
    }

    void TellWayIn()
    {
        if (LastDay.Now.IsOn) return;
        int living = Crew.Now.Playing.Count(body => !Night.Now.IsDead(body)), inside = Crew.Now.Playing.Count(IsInMouth);
        if (!MayShut) Crew.Now.Mine.Tell("He takes nobody in after midnight");
        else if (State.Shuts == 0) Crew.Now.Mine.Tell("Go and stand in his mouth");
        else if (inside < living) Crew.Now.Mine.Tell($"His mouth shuts in {State.Shuts}: {inside} of {living} are in");
    }

    // ---- What is seen, the same on every computer

    // Whoever comes in later finds him as he is.
    protected override void Heard(GluttonState before)
    {
        if (before == null) ShowAtOnce();
    }

    void ShowAtOnce() => (seen, share, full, shut) = (State.Meals, State.IsOver ? 0f : State.Share, State.IsFull ? 60f : -1f, State.IsOver ? 60f : -1f);

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        (meal, full, shut) = (meal + delta, full < 0f ? full : full + delta, shut < 0f ? shut : shut + delta);
        if (seen != State.Meals)
        {
            bool isNext = State.Meals == seen + 1;
            seen = State.Meals;
            if (isNext) Fling();
        }
        if (flying != null) Fly();
        // First he swallows.
        if (State.IsFull && full < 0f && meal >= Busy) full = 0f;
        if (State.IsOver && shut < 0f) shut = 0f;
        if (!State.IsOver) shut = -1f;
        if (meal > BrightensAt || !State.WasGood) share = Mathf.MoveTowards(share, State.IsOver ? 0f : State.Share, Brightens * delta);
        (Mouth.Share, Mouth.Now) = (share, new GluttonMouth.Doing { Meal = meal, Full = full, Shut = shut, IsBad = !State.WasGood });
        meter.Show(House.Now.Here == NightRing.Glutton && Crew.Now.Mine.HasControl && !State.IsOver && !IsWayIn, share, State.Need == 0 ? GluttonState.NeedOf(Crew.Now.Playing.Count) : State.Need);
        bool isSolid = !IsWayIn;
        // Not taken along, and he stands where the lips are now.
        if (State.IsOver && !Solids[0].enabled && !Woods.Holds(Me) && IsInMouth(Me)) House.Now.Bring(Woods.Before(0, 1));
        foreach (Collider solid in Solids) if (solid.enabled != isSolid) solid.enabled = isSolid;
    }

    void Fling()
    {
        if (flying != null) Destroy(flying);
        meal = 0f;
        Vector3 feet = Room.transform.InverseTransformPoint(Crew.Now.Bodies[State.LastBy].transform.position), way = Spot(Lips) - feet;
        way.y = 0f;
        from = feet + way.normalized * Before + Vector3.up * HandHigh;
        turns = Quaternion.LookRotation(way);
        flying = Instantiate(Bags.Now.ModelOf(State.Last, Bags.Now.State.Things.Find(t => t.Id == State.Spat)?.Extra ?? 0), Room.transform);
        foreach (Collider solid in flying.GetComponentsInChildren<Collider>()) Destroy(solid);
        if (flying.TryGetComponent(out BodyLook body)) body.Lie(true);
        if (flying.TryGetComponent(out BombPartLook part)) part.Show(State.Spat);
        House.Mark(flying.transform, NightRing.Glutton);
        Bounds all = flying.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
        size = Mathf.Min(1f, Mouthful / Mathf.Max(all.size.x, Mathf.Max(all.size.y, all.size.z)));
        Mouth.Lump = Goods.Of(State.Last).Size switch { Size.Small => 0.6f, Size.Medium => 0.85f, _ => 1.2f };
    }

    Vector3 Spot(Vector3 place) => Room.transform.InverseTransformPoint(Mouth.transform.TransformPoint(place));

    void Fly()
    {
        bool isIn = meal < GluttonMouth.LetsGo, isLoose = meal < Flies || !isIn;
        if (isIn ? State.WasGood && meal >= GluttonMouth.Shuts + 0.06f : meal >= GluttonMouth.LetsGo + Out)
        {
            Destroy(flying);
            flying = null;
            if (!isIn && Mouth.IsHeard) Mixer.Here.Play("Loot thuds", Room.transform.TransformPoint(Floor), 0.9f);
            return;
        }
        // Behind his teeth, until he lets it go.
        bool isDrawn = Room.IsShown && (isLoose || meal < GluttonMouth.Shuts + 0.06f);
        if (flying.activeSelf != isDrawn) flying.SetActive(isDrawn);
        if (!isDrawn) return;
        if (isIn) Move(from, Spot(Tongue), Mathf.Clamp01(meal / Flies), false);
        else Move(Bags.Now.State.Things.Find(t => t.Id == State.Spat)?.At.At ?? Floor, Spot(Tongue), 1f - (meal - GluttonMouth.LetsGo) / Out, true);
    }

    // Part: 0 in the hand or on the floor, 1 on his tongue. The nearer to his lips, the smaller.
    void Move(Vector3 far, Vector3 near, float part, bool isBack)
    {
        Quaternion tumbles = isBack ? Quaternion.Euler(300f * part, 0f, 0f) : turns * Quaternion.Euler(-250f * part, 0f, 50f * part);
        flying.transform.SetLocalPositionAndRotation(Vector3.Lerp(far, near, part) + Vector3.up * (Arc * 4f * part * (1f - part)), tumbles);
        flying.transform.localScale = Vector3.one * Mathf.Lerp(1f, size * Least, Mathf.SmoothStep(0f, 1f, (part - 0.45f) / 0.55f));
    }
}
