using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public enum BagWish : byte { Take, Choose, Put, Open, Close }

[Serializable]
public struct BagsAsk
{
    public BagWish What;
    // A thing, a slot or a place.
    public int Which;
    public RoomSpot At;
    public bool Falls;
}

// Owner: loot. Everything loose in the castle: what lies where, and what everybody carries. What changes it is only called where it is decided.
// 1 2 3 and the wheel choose, G puts down. After Gait, so that the hands are where the things are.
[DefaultExecutionOrder(27)]
public class Bags : Post<BagsState, BagsAsk>, IKept
{
    const float FallHeard = 8f, StrainHeard = 5f, MusicHeard = 5f;
    const float Arm = 2.2f, Travels = 0.4f, Around = 0.25f, Flat = 0.75f, Strains = 3f, MusicLasts = 7f, SoonestMusic = 40f, LatestMusic = 110f, Gravity = 9.81f;

    static readonly Do[] SlotKeys = { Do.Slot1, Do.Slot2, Do.Slot3 };
    static readonly RaycastHit[] hits = new RaycastHit[32];

    public static Bags Now { get; private set; }

    // By Good; nothing for None.
    public GameObject[] Models;

    // What is shown of one thing on this computer.
    class Shown
    {
        public LootThing Thing;
        // Room is where House has marked it, -1 for the own hands.
        public int Body = -2, Plays, Room = -2;
        public RoomSpot At;
        public bool HasLanded;
        public Vector3 From;
        public float Fallen, Falls, PlaysUntil;
    }

    readonly Embrace[] embraces = new Embrace[Crew.Most];
    readonly OwnBody[] bodies = new OwnBody[Crew.Most];
    readonly float[] untilStrain = new float[Crew.Most];
    readonly Dictionary<int, Shown> shown = new Dictionary<int, Shown>();
    readonly Dictionary<int, Stash> stashes = new Dictionary<int, Stash>();
    readonly Dictionary<int, float> untilMusic = new Dictionary<int, float>();
    BagRules rules;
    int chosen;
    float choseAt = float.NegativeInfinity;

    protected override string Line => "bags";

    static int Key(int room, int place) => room * 100 + place;

    // ---- For everybody ----

    // In the hand, or None.
    public Good Held(int body) => rules.Held(body)?.What ?? Good.None;
    public bool Has(int body, Good good) => State.Things.Exists(t => t.Body == body && t.What == good);
    // Both arms full: no running, jumping, cupboard or torch.
    public bool IsLaden(int body) => rules.IsLaden(body);

    // The hand of a body on this computer, to hang a light or an effect on; null when its hands are empty.
    public Transform InHand(int body)
    {
        BagThing held = rules.Held(body);
        return held != null && shown.TryGetValue(held.Id, out Shown seen) && seen.Thing.gameObject.activeSelf ? seen.Thing.transform : null;
    }

    public void Lay(Good good, RoomSpot at)
    {
        if (Models[(int)good] == null) throw new InvalidOperationException($"There is no model of {good}.");
        rules.Lay(good, at);
        Changed();
    }

    // The thing in the hand is gone: used up or sold.
    public Good Spend(int body)
    {
        Good gone = rules.Spend(body);
        Changed();
        return gone;
    }

    // Everything falls where he stood.
    public void DropAll(int body)
    {
        RoomSpot at = OnFloor(Crew.Now.At(body));
        if (rules.DropAll(body, i => new RoomSpot(at.Room, at.At + Quaternion.Euler(0f, at.Turn + i * 90f, 0f) * Vector3.forward * Around, at.Turn + i * 70f)) == 0) return;
        Hunter.Now.Noise(at, FallHeard);
        Changed();
    }

    // Gone from the world; for the basket of Gerald.
    public bool Remove(Good good, RoomSpot near, float within)
    {
        bool isGone = rules.Remove(good, near, within);
        if (isGone) Changed();
        return isGone;
    }

    // ---- For the next evening ----

    public string KeptName => "bags";

    // What is in the bedroom, also in the hands of whoever stands there, and the things of Gerald wherever they are.
    public string Keep()
    {
        var kept = new BagsState { Last = State.Last };
        foreach (BagThing thing in State.Things)
        {
            RoomSpot at = thing.IsCarried ? Crew.Now.At(thing.Body) : thing.At;
            if (thing.IsCarried) at.At += Quaternion.Euler(0f, thing.Slot * 90f, 0f) * Vector3.forward * Around;
            if (at.Room == Night.Now.Bedroom || !Goods.IsLoot(thing.What)) kept.Things.Add(new BagThing { Id = thing.Id, What = thing.What, At = at });
        }
        return JsonUtility.ToJson(kept);
    }

    public void GiveBack(string words)
    {
        rules.Now = State = JsonUtility.FromJson<BagsState>(words);
        Changed();
    }

    // ---- For the screen ----

    // What was just chosen counts already, before the host has heard of it.
    public int ChosenSlot => Time.time - choseAt < Travels ? chosen : State.Chosen[Me];
    public Good InSlot(int slot) => rules.In(Me, slot)?.What ?? Good.None;
    public bool IsHolding => Held(Me) != Good.None;

    public string PromptFor(LootThing thing, string take)
    {
        BagThing it = rules.Find(thing.Id);
        // Gone on the line, and here only a moment later.
        if (it == null || it.IsCarried || StashOf(it) is Stash place && !place.IsOpen) return "";
        if (rules.HasRoom(Me, it.What)) return take;
        return Prompts.No(IsLaden(Me) ? "Your arms are full" : "Your pockets are full");
    }

    public void Take(LootThing thing) => Ask(new BagsAsk { What = BagWish.Take, Which = thing.Id });

    public void Turn(Stash stash)
    {
        if (!stash.IsOpen && stash.Heard > 0f) Hunter.Now.Noise(new RoomSpot(stash.Room, InRoom(stash)), stash.Heard);
        Ask(new BagsAsk { What = stash.IsOpen ? BagWish.Close : BagWish.Open, Which = Key(stash.Room, stash.Number) });
    }

    // ---- Where it is decided ----

    void Awake()
    {
        Now = this;
        rules = new BagRules(State);
        for (int i = 0; i < embraces.Length; i++) embraces[i] = new Embrace();
    }

    void Start()
    {
        Room[] rooms = House.Now.Rooms;
        for (int room = 0; room < rooms.Length; room++)
        {
            if (rooms[room] == null) continue;
            foreach (Stash stash in rooms[room].GetComponentsInChildren<Stash>(true))
            {
                stash.Room = room;
                stashes.Add(Key(room, stash.Number), stash);
            }
        }
        foreach (OwnBody own in FindObjectsByType<OwnBody>(FindObjectsInactive.Include)) bodies[Array.IndexOf(Crew.Now.Bodies, own.Player)] = own;
        Tune.Button("Loot/Show all places", ShowPlaces, this);
        Tune.Button("Loot/Lay one of everything here", () => { if (Decides) LayAll(); }, this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    protected override void Judge(BagsAsk ask, int body)
    {
        if (Night.Now.IsTied(body)) return;
        bool isRight = false;
        switch (ask.What)
        {
            case BagWish.Take:
                BagThing thing = rules.Find(ask.Which);
                isRight = thing != null && !(StashOf(thing) is Stash place && !State.Open.Contains(Key(place.Room, place.Number))) && rules.Take(body, ask.Which);
                break;
            case BagWish.Choose:
                isRight = rules.Choose(body, ask.Which);
                break;
            case BagWish.Put:
                isRight = rules.Put(body, ask.At, ask.Falls);
                break;
            case BagWish.Open:
                isRight = !State.Open.Contains(ask.Which);
                if (isRight) State.Open.Add(ask.Which);
                break;
            case BagWish.Close:
                isRight = State.Open.Remove(ask.Which);
                break;
        }
        if (isRight) Changed();
    }

    // The place it was laid in tonight when that can shut, or null.
    Stash StashOf(BagThing thing)
    {
        if (thing.Place == 0) return null;
        Stash stash = stashes[Key(thing.At.Room, thing.Place)];
        return stash.Lid != null ? stash : null;
    }

    static Vector3 InRoom(Stash stash) => House.Now.Rooms[stash.Room].transform.InverseTransformPoint(stash.transform.position);

    void Fill(uint seed)
    {
        rules.Clear(seed, Night.Now.Bedroom);
        for (int room = 0; room < House.Now.Rooms.Length; room++)
        {
            Room at = House.Now.Rooms[room];
            if (at == null || !LootSpawn.Rooms.TryGetValue(at.Name, out var plan)) continue;
            var places = stashes.Values.Where(s => s.Room == room).OrderBy(s => s.Number).Select(s => (s.Number, s.Kind, s.Most)).ToArray();
            foreach ((int number, Good what) in LootSpawn.Fill(new System.Random(unchecked((int)seed * 31 + room)), plan.count, plan.kinds, places))
            {
                Stash stash = stashes[Key(room, number)];
                rules.Lay(what, new RoomSpot(room, InRoom(stash), stash.transform.eulerAngles.y - at.transform.eulerAngles.y), number);
            }
        }
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        rules.Now = State;
        if (Decides) Decide();
        Press();
    }

    void Decide()
    {
        // Every night has a seed of its own, from the moment that the door shuts behind the last one.
        if (State.Seed != Night.Now.State.Seed) Fill(Night.Now.State.Seed);
        foreach (BagThing thing in State.Things)
        {
            if (thing.What != Good.MusicBox) continue;
            if (!untilMusic.TryGetValue(thing.Id, out float left)) left = Random.Range(SoonestMusic, LatestMusic);
            left -= Time.deltaTime;
            if (left <= 0f)
            {
                left = Random.Range(SoonestMusic, LatestMusic);
                thing.Plays++;
                Hunter.Now.Noise(thing.IsCarried ? Crew.Now.At(thing.Body) : thing.At, MusicHeard);
                Changed();
            }
            untilMusic[thing.Id] = left;
        }
    }

    // ---- The keys of whoever plays here ----

    void Press()
    {
        Player me = Crew.Now.Mine;
        if (!me.HasControl) return;
        if (!IsLaden(Me)) Choose();
        if (!IsHolding || !shown.ContainsKey(rules.Held(Me).Id) || !Keys.Down(Do.Put)) return;
        RoomSpot at = Below(me, out bool falls);
        if (falls) Hunter.Now.Noise(at, FallHeard);
        Ask(new BagsAsk { What = BagWish.Put, At = at, Falls = falls });
    }

    void Choose()
    {
        int slot = Array.FindIndex(SlotKeys, Keys.Down), way = Keys.Wheel < 0f || Keys.Down(Do.NextPage) ? 1 : Keys.Wheel > 0f || Keys.Down(Do.LastPage) ? -1 : 0;
        if (slot < 0 && way != 0) slot = (ChosenSlot + way + BagRules.Slots) % BagRules.Slots;
        if (slot < 0 || slot == ChosenSlot) return;
        (chosen, choseAt) = (slot, Time.time);
        Ask(new BagsAsk { What = BagWish.Choose, Which = slot });
    }

    // Where you look when that is flat and in reach: there it is laid down without a sound. Otherwise it falls in front of the feet.
    RoomSpot Below(Player me, out bool falls)
    {
        Bounds size = shown[rules.Held(Me).Id].Thing.Bounds;
        float wide = Mathf.Max(size.extents.x, size.extents.z), turn = me.transform.eulerAngles.y + 180f;
        falls = !(Hits(me.Eye.position, me.Eye.forward, Arm, out RaycastHit hit) && hit.normal.y > Flat);
        if (!falls) return House.Now.SpotOf(hit.point, turn);
        Vector3 ahead = me.transform.forward, from = me.Eye.position;
        float far = me.Physique.Radius + wide + 0.1f;
        if (Hits(from, ahead, far + wide, out RaycastHit wall)) far = Mathf.Max(0f, wall.distance - wide);
        return House.Now.SpotOf(Hits(from + ahead * far, Vector3.down, 6f, out RaycastHit floor) ? floor.point : me.transform.position, turn);
    }

    // Whoever is taken in a jump: it does not stay hanging there.
    static RoomSpot OnFloor(RoomSpot at)
    {
        if (House.Now.IsPlaced(at.Room) && Hits(House.Now.World(at) + Vector3.up * 0.3f, Vector3.down, 3f, out RaycastHit floor))
            at.At = House.Now.Rooms[at.Room].transform.InverseTransformPoint(floor.point);
        return at;
    }

    // Not people: nothing is laid down on a head.
    static bool Hits(Vector3 from, Vector3 way, float far, out RaycastHit nearest)
    {
        nearest = default;
        bool isHit = false;
        int count = Physics.RaycastNonAlloc(from, way, hits, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider is CharacterController || isHit && hits[i].distance >= nearest.distance) continue;
            (nearest, isHit) = (hits[i], true);
        }
        return isHit;
    }

    // ---- What is seen and heard, the same on every computer ----

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        foreach (KeyValuePair<int, Stash> place in stashes)
            if (place.Value.Lid != null && place.Value.IsOpen != State.Open.Contains(place.Key)) Show(place.Value, !place.Value.IsOpen);
        for (int body = 0; body < Crew.Now.Bodies.Length; body++) Burden(body, delta);
        foreach (BagThing thing in State.Things) Show(thing, delta);
        if (shown.Count == State.Things.Count) return;
        foreach (int gone in shown.Keys.Where(id => rules.Find(id) == null).ToArray())
        {
            Destroy(shown[gone].Thing.gameObject);
            shown.Remove(gone);
        }
    }

    static void Show(Stash stash, bool isOpen)
    {
        bool isNear = House.Now.IsPlaced(stash.Room);
        stash.Show(isOpen, !isNear);
        if (!isNear) return;
        string sound = stash.Kind == StashKind.Inside ? isOpen ? "Lid opens" : "Lid shuts" : stash.Kind == StashKind.Below ? "Rug lifted" : "Creak";
        Mixer.Here.Play(sound, stash.transform.position, 0.35f);
    }

    // Slow, bent and out of breath.
    void Burden(int body, float delta)
    {
        Player who = Crew.Now.Bodies[body];
        bool isLaden = IsLaden(body);
        // Heavy takes 0.8 of the speed at 1.
        (who.Heavy, who.HasArmsFull) = (rules.Slows(body) / 0.8f, isLaden);
        Gait gait = bodies[body].Gait;
        gait.Load = Mathf.MoveTowards(gait.Load, isLaden ? 1f : 0f, delta * 2f);
        gait.CaseHigh = Held(body) == Good.Suitcase ? Embrace.HandleHigh : 0f;
        untilStrain[body] = isLaden ? untilStrain[body] - delta : 1f;
        if (untilStrain[body] > 0f) return;
        untilStrain[body] = Strains;
        if (IsSeen(body)) Mixer.Here.Play("Strains", who.Eye.position, 0.3f);
        if (body == Me) Hunter.Now.Noise(Crew.Now.At(body), StrainHeard);
    }

    static bool IsSeen(int body) => Crew.Now.Bodies[body].gameObject.activeInHierarchy && House.Now.IsPlaced(Crew.Now.At(body).Room);

    void Show(BagThing now, float delta)
    {
        if (!shown.TryGetValue(now.Id, out Shown was)) shown.Add(now.Id, was = new Shown { Thing = LootThing.Make(Models[(int)now.What], now.Id, now.What), Plays = now.Plays });
        if (now.Plays != was.Plays) (was.Plays, was.PlaysUntil) = (now.Plays, Time.time + MusicLasts);
        if (now.IsCarried) Carry(now, was, delta);
        else Lie(now, was, delta);
        (was.Body, was.At) = (now.Body, now.At);
        if (Time.time < was.PlaysUntil && (now.IsCarried ? IsSeen(now.Body) : House.Now.IsPlaced(now.At.Room)))
            Mixer.Here.Keep("Music box plays", now.IsCarried ? Crew.Now.Bodies[now.Body].transform : was.Thing.transform, 0.35f);
    }

    void Carry(BagThing now, Shown was, float delta)
    {
        LootThing thing = was.Thing;
        if (was.Body != now.Body)
        {
            if (IsSeen(now.Body) && was.Body == -1) Mixer.Here.Play("Key picked up", thing.transform.position, 0.3f);
            thing.transform.SetParent(null, true);
            thing.Forget();
            thing.Show(false, true);
            if (now.Slot == BagRules.Arms) embraces[now.Body].Begin(Crew.Now.Bodies[now.Body]);
        }
        bool isHeld = rules.Held(now.Body).Id == now.Id && IsSeen(now.Body);
        if (thing.gameObject.activeSelf != isHeld) thing.gameObject.SetActive(isHeld);
        if (!isHeld) return;
        Mark(was, now.Body == Me ? -1 : Crew.Now.At(now.Body).Room);
        Hold(now, thing, delta);
    }

    // Only drawn where the doorway of its room shows it; what you hold yourself is never cut.
    static void Mark(Shown was, int room)
    {
        if (was.Room == room) return;
        was.Room = room;
        House.Mark(was.Thing, room);
    }

    void Lie(BagThing now, Shown was, float delta)
    {
        LootThing thing = was.Thing;
        Room room = House.Now.Rooms[now.At.Room];
        Stash stash = StashOf(now);
        if (was.Body != now.Body || was.At.Room != now.At.Room || was.At.At != now.At.At)
        {
            bool wasHeld = was.Body >= 0 && thing.gameObject.activeSelf;
            thing.gameObject.SetActive(true);
            thing.transform.SetParent(room.transform, true);
            thing.Forget();
            Mark(was, now.At.Room);
            thing.transform.localRotation = Quaternion.Euler(0f, now.At.Turn, 0f);
            // From the hand to where it lands, both in the room.
            (was.From, was.Fallen, was.HasLanded) = (thing.transform.localPosition, 0f, !wasHeld);
            was.Falls = !wasHeld ? 0f : now.HasFallen ? Mathf.Sqrt(2f * Mathf.Max(0.05f, was.From.y - now.At.At.y) / Gravity) : 0.18f;
        }
        if (was.Fallen < was.Falls)
        {
            was.Fallen += delta;
            float t = Mathf.Clamp01(was.Fallen / was.Falls);
            thing.transform.localPosition = new Vector3(Mathf.Lerp(was.From.x, now.At.At.x, t), Mathf.Lerp(was.From.y, now.At.At.y, now.HasFallen ? t * t : t), Mathf.Lerp(was.From.z, now.At.At.z, t));
        }
        else
        {
            thing.transform.localPosition = now.At.At;
            if (stash != null) thing.transform.position += stash.Moved;
            if (!was.HasLanded && House.Now.IsPlaced(now.At.Room)) Mixer.Here.Play(now.HasFallen ? FallOf(now.What) : "Shoe pat", thing.transform.position, now.HasFallen ? 0.7f : 0.2f);
            was.HasLanded = true;
        }
        thing.Show(true, room.IsShown && (stash == null || !stash.IsDark));
    }

    static string FallOf(Good what)
    {
        switch (what)
        {
            case Good.Cutlery: case Good.PocketWatch: case Good.RoomKeys: return "Cutlery";
            case Good.Doll: case Good.EyeJar: case Good.Dentures: return "Plate";
            case Good.Skeleton: return "Bone cracks";
            case Good.Teapot: case Good.Candlestick: case Good.Helmet: case Good.Basin: case Good.Horn: case Good.Welder: case Good.Crowbar: return "Loot clangs";
            default: return "Loot thuds";
        }
    }

    // It looks at whoever holds it. The case hangs from the left hand, small things are in the right one, and big things in both arms.
    void Hold(BagThing now, LootThing thing, float delta)
    {
        Player who = Crew.Now.Bodies[now.Body];
        Gait gait = bodies[now.Body].Gait;
        if (now.Slot == BagRules.Arms)
        {
            embraces[now.Body].Hold(who, gait.Walker, thing, now.Body == Me, delta);
            return;
        }
        if (now.What == Good.Suitcase)
        {
            gait.Carry(thing.transform);
            return;
        }
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f), turn = heading * Quaternion.Euler(0f, 180f, 0f);
        Vector3 half = thing.Bounds.extents, place = who.Eye.position + heading * Quaternion.Euler(-Mathf.Clamp(who.State.Up, -30f, 25f), 0f, 0f) * new Vector3(0.17f + half.x * 0.5f, -0.26f - half.y * 0.5f, 0.42f + half.z);
        gait.Walker.Hand(1, place + heading * new Vector3(0.03f, -Mathf.Min(0.05f, half.y), -half.z), 0.7f);
        thing.transform.SetPositionAndRotation(place - turn * thing.Bounds.center, turn);
    }

    // ---- To try things ----

    // A ball for every place, for a minute: the bigger, the more fits.
    void ShowPlaces()
    {
        foreach (Stash stash in stashes.Values)
        {
            GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(mark.GetComponent<Collider>());
            mark.transform.SetParent(stash.transform, false);
            mark.transform.localScale = Vector3.one * (0.08f + 0.06f * (int)stash.Most);
            Destroy(mark, 60f);
        }
    }

    void LayAll()
    {
        RoomSpot at = Crew.Now.At(Me);
        for (int good = 1; good < Goods.Count; good++) if (Models[good] != null) rules.Lay((Good)good, new RoomSpot(at.Room, at.At + new Vector3((good - 1) % 6 * 0.7f - 1.75f, 0f, (good - 1) / 6 * 0.7f + 0.8f)));
        Changed();
    }
}
