using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public enum BagWish : byte { Take, Choose, Put, Open, Close, Stow, Throw, Wind }

[Serializable]
public struct BagsAsk
{
    public BagWish What;
    // A thing, a slot or a place.
    public int Which;
    public RoomSpot At;
    public bool Falls;
    // Of a throw: how far up he looks, in degrees, and how far his arm was back, from 0 to 1.
    public float Up, Power;
}

// Owner: loot. Everything loose in the castle: what lies where, and what everybody carries. What changes it is only called where it is decided.
// 1 to 4 and the wheel choose, G puts down. After Gait, so that the hands are where the things are.
[DefaultExecutionOrder(27)]
public class Bags : Post<BagsState, BagsAsk>, IKept
{
    const float FallHeard = 8f, StrainHeard = 5f, OverHeads = 1.95f;
    const float Arm = 2.2f, Travels = 0.4f, Around = 0.25f, Widest = 0.3f, Flat = 0.75f, Strains = 3f, Gravity = 9.81f, Shoulders = 0.3f;

    // Shown.Body of what is in the air.
    const int Flies = -3;

    static readonly Do[] SlotKeys = { Do.Slot1, Do.Slot2, Do.Slot3, Do.Slot4, Do.Slot5, Do.Slot6 };
    static readonly RaycastHit[] hits = new RaycastHit[32];

    public static Bags Now { get; private set; }

    // By Good; nothing for None.
    public GameObject[] Models;
    // Of all loot that is alive.

    // What is shown of one thing on this computer.
    class Shown
    {
        public LootThing Thing;
        // Room is where House has marked it, -1 for the own hands.
        public int Body = -2, Slot, Plays, Stirs, Room = -2;
        public bool HasBitten;
        public float StirredAt = float.NegativeInfinity;
        public RoomSpot At;
        public bool HasLanded, IsRoomSeen, IsInCircle, IsAway;
        public Vector3 From;
        public float Fallen, Falls, PlaysUntil, Opened, Lift;
        // Where it lies when that can shut.
        public Stash In;
    }

    readonly Embrace[] embraces = new Embrace[Crew.Most];
    readonly HandLag lag = new HandLag();
    readonly OwnBody[] bodies = new OwnBody[Crew.Most];
    readonly float[] untilStrain = new float[Crew.Most];
    readonly Dictionary<int, Shown> shown = new Dictionary<int, Shown>();
    readonly Dictionary<int, Stash> stashes = new Dictionary<int, Stash>();
    readonly Dictionary<int, float> untilCall = new Dictionary<int, float>(), untilStir = new Dictionary<int, float>();
    BagRules rules;
    int chosen, takenBack;
    uint shownSeed;
    float choseAt = float.NegativeInfinity;

    protected override string Line => "bags";

    static int Key(int room, int place) => room * 100 + place;

    // ---- For everybody ----

    // In the hand, or None.
    public Good Held(int body) => rules.Held(body)?.What ?? Good.None;
    public BagThing Holds(int body) => rules.Held(body);
    // As it is shown on this computer; null when it is not yet.
    public LootThing ThingOf(int id) => shown.TryGetValue(id, out Shown seen) ? seen.Thing : null;
    public bool Has(int body, Good good)
    {
        foreach (BagThing thing in State.Things) if (thing.Body == body && thing.What == good) return true;
        return false;
    }
    public bool HasSpoils(int body) => rules.HasSpoils(body) || BombRun.IsAt(body);
    // What all loot in a room is worth, also what somebody there carries.
    public int WorthIn(int room) => State.Things.Where(t => Goods.IsLoot(t.What) && (t.IsCarried ? Crew.Now.At(t.Body) : t.At).Room == room).Sum(t => Goods.Of(t.What).Coins);
    // Both arms full: no running, jumping, cupboard or torch.
    public bool IsLaden(int body) => rules.IsLaden(body) || BombRun.IsAt(body);
    public Walker WalkerOf(int body) => bodies[body].Gait.Walker;

    // What is seen in his hands: goggles that he looks through are on his head, and whoever hides puts it away.
    Good InFist(int body) => Hunter.Now.IsHidden(body) || BombRun.IsAt(body) || Held(body) == Good.Goggles && Tools.Now.IsWearing(body) ? Good.None : Held(body);

    // The hand of a body on this computer, to hang a light or an effect on; null when its hands are empty.
    public Transform InHand(int body)
    {
        BagThing held = rules.Held(body);
        return held != null && shown.TryGetValue(held.Id, out Shown seen) && seen.Thing.gameObject.activeSelf ? seen.Thing.transform : null;
    }

    // Of the luggage every kind has its own, see LuggageKinds.
    public GameObject ModelOf(Good good, int extra) => good == Good.Proof ? LuggagePile.Now.Kinds[extra] : Models[(int)good];

    public void Lay(Good good, RoomSpot at, int extra = 0)
    {
        if (ModelOf(good, extra) == null) throw new InvalidOperationException($"There is no model of {good}.");
        rules.Lay(good, Goods.IsBody(good) ? InReach(at) : at, 0, extra);
        Changed();
    }

    // Hit while he had something in his hand that breaks.
    public void Fumble(int body)
    {
        if (Held(body) != Good.Egg) return;
        RoomSpot at = OnFloor(Crew.Now.At(body));
        rules.Put(body, at, true);
        Hunter.Now.Noise(at, FallHeard);
        Changed();
    }

    // False when he has no free slot for it: then it still has to be laid somewhere.
    public bool Give(int body, Good good)
    {
        bool isGiven = rules.Give(body, good);
        if (isGiven) Changed();
        return isGiven;
    }

    // Given and in his hand at once, for what he goes on with.
    public bool Hand(int body, Good good)
    {
        if (!rules.Give(body, good)) return false;
        rules.Choose(body, State.Things[State.Things.Count - 1].Slot);
        Changed();
        return true;
    }

    // Before every night all goggles are full.
    public void Charge()
    {
        foreach (BagThing thing in State.Things) if (thing.What == Good.Goggles) thing.Used = 0f;
        Changed();
    }

    // One night older, see LonelyHeart.
    public void Age(BagThing thing)
    {
        thing.Extra++;
        Changed();
    }

    // The thing in the hand is gone: used up or sold.
    public Good Spend(int body)
    {
        Good gone = rules.Spend(body);
        Changed();
        return gone;
    }

    // Whoever dies loses it for good: it does not fall and nobody finds it.
    public void LoseCompass(int body)
    {
        if (State.Things.RemoveAll(t => t.Body == body && t.What == Good.Compass) > 0) Changed();
    }

    // For the last day everybody gets one that he does not have to buy. Before his feet when his hands and pockets are full.
    public void GiveCompasses()
    {
        foreach (int body in Crew.Now.Playing)
            if (!State.Things.Exists(t => t.Body == body && t.What == Good.Compass) && !rules.Give(body, Good.Compass)) rules.Lay(Good.Compass, Beside(Feet(body), 0));
        Changed();
    }

    // Everything falls where he stood.
    public void DropAll(int body)
    {
        RoomSpot at = Feet(body);
        List<BagThing> dead = State.Things.FindAll(t => t.Body == body && Goods.IsBody(t.What));
        int fell = rules.DropAll(body, i => Beside(at, i));
        // Also when he only waited at a coffin.
        Changed();
        if (fell == 0) return;
        foreach (BagThing one in dead) one.At = InReach(one.At);
        Hunter.Now.Noise(at, FallHeard);
    }

    // What they had who are not here any more, for whoever is.
    public void LayOfGone(Func<int, RoomSpot> where)
    {
        int laid = 0;
        foreach (BagThing thing in State.Things.FindAll(t => t.IsCarried && !Crew.Now.IsPlaying(t.Body))) rules.LayOut(thing, where(laid++));
        Changed();
    }

    // Laid in the ritual circle by whoever has it in his hand.
    public void LayDown(int body, RoomSpot at)
    {
        rules.Put(body, at, false);
        Changed();
    }

    // Brought somewhere by nobody they saw, before a night.
    public void LayDown(BagThing thing, RoomSpot at)
    {
        (thing.At, thing.Place) = (at, 0);
        Changed();
    }

    // From the ritual circle again, into a free slot.
    public bool PickUp(int body, BagThing thing)
    {
        bool isTaken = rules.Take(body, thing.Id);
        if (isTaken) Changed();
        return isTaken;
    }

    // How much floor a body wants around it, and how far its head and feet are from its middle.
    const float Roomy = 0.6f, Narrow = 0.3f, NotFar = 1.5f, Furthest = 15f, HeadToFeet = 0.75f;

    // The nearest floor where one can walk, however he died: a body that nobody can get at is a friend who never comes back.
    static RoomSpot InReach(RoomSpot at)
    {
        // Nobody stays there: Woods brings all of it back.
        if (Woods.IsAt(at)) return at;
        NpcGround ground = House.Now.Ground(at.Room);
        if (!Finds(Roomy, NotFar) && !Finds(Narrow, Furthest)) throw new InvalidOperationException($"{ground.Name} has no floor for a body near {at.At}.");
        for (int i = 0; i < 8; i++)
        {
            float turn = at.Turn + i * 22.5f;
            Vector3 along = Quaternion.Euler(0f, turn, 0f) * Vector3.forward * HeadToFeet;
            if (!ground.Stands(at.At + along, Narrow, out _) || !ground.Stands(at.At - along, Narrow, out _)) continue;
            at.Turn = turn;
            break;
        }
        return at;

        bool Finds(float room, float most)
        {
            for (float far = 0f; far < most; far += 0.25f)
                for (int i = 0; i < 16; i++)
                    // Also from a table or a ledge down.
                    for (float down = 0f; down < 3f; down += 0.7f)
                    {
                        if (!ground.Stands(at.At + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far + Vector3.down * down, room, out Vector3 floor)) continue;
                        at.At = floor;
                        return true;
                    }
            return false;
        }
    }

    public static RoomSpot Feet(int body)
    {
        RoomSpot at = OnFloor(Crew.Now.At(body));
        at.At = House.Now.Rooms[at.Room].transform.InverseTransformPoint(FromWalls(House.Now.World(at), Around + Widest, Widest));
        return at;
    }

    // The first one lands before him, the next ones around him.
    static RoomSpot Beside(RoomSpot at, int i) => new RoomSpot(at.Room, at.At + Quaternion.Euler(0f, at.Turn + i * 72f, 0f) * Vector3.forward * Around, at.Turn + i * 70f);

    // What lay on a chair that goes over lies on the floor.
    public void Spill(RoomSpot chair)
    {
        foreach (BagThing thing in State.Things)
        {
            Vector3 off = thing.At.At - chair.At;
            if (thing.IsCarried || thing.At.Room != chair.Room || off.y < 0.3f || off.y > 1.1f || new Vector2(off.x, off.z).magnitude > 0.4f) continue;
            thing.At.At.y = chair.At.y;
            BagRules.Fall(thing);
            Changed();
        }
    }

    // They are all awake again: nobody lies anywhere.
    public void Bury()
    {
        if (State.Things.RemoveAll(t => Goods.IsBody(t.What)) > 0) Changed();
    }

    // Gone from the world: sold.
    public void Remove(BagThing thing)
    {
        State.Things.Remove(thing);
        Changed();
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
            if (thing.IsCarried) at.At += Quaternion.Euler(0f, thing.Slot * 60f, 0f) * Vector3.forward * Around;
            if (Goods.IsBody(thing.What)) at = InReach(at);
            if (at.Room == Night.Now.Bedroom || !Goods.IsLoot(thing.What)) kept.Things.Add(new BagThing { Id = thing.Id, What = thing.What, At = at, Extra = thing.Extra, Used = thing.Used, HasBitten = thing.HasBitten });
        }
        return JsonUtility.ToJson(kept);
    }

    public void GiveBack(string words)
    {
        rules.Now = State = JsonUtility.FromJson<BagsState>(words);
        // Nobody holds an end yet, and an older save does not know Other.
        foreach (BagThing thing in State.Things) thing.Other = -1;
        Changed();
    }

    // ---- For the screen ----

    // What was just chosen counts already, before the host has heard of it.
    public int ChosenSlot => Time.time - choseAt < Travels ? chosen : State.Chosen[Me];
    public bool HasRoom(int body, Good good) => !BombRun.IsAt(body) && rules.HasRoom(body, good);
    public Good InSlot(int slot) => rules.In(Me, slot)?.What ?? Good.None;
    // How far the thing in it is used up, as BagThing.Used.
    public float UsedIn(int slot) => rules.In(Me, slot)?.Used ?? 0f;
    public bool IsHolding => Held(Me) != Good.None;

    public string PromptFor(LootThing thing, string take)
    {
        BagThing it = rules.Find(thing.Id);
        // Gone on the line, and here only a moment later.
        if (it == null || it.IsCarried || StashOf(it) is Stash place && !place.IsOpen) return "";
        if (it.What == Good.Coffin && it.Other == Me) return Prompts.No("Hold on. Somebody has to take the other end");
        if (Goods.IsBody(it.What)) take = "Pick up " + NetPlayer.NameOf(Goods.Whose(it.What));
        if (Goods.IsShroom(it.What) && rules.HasShroom(Me)) return Prompts.No("One is enough");
        if (HasRoom(Me, it.What)) return Quirks.TakeWords(it) is { Length: > 0 } words ? words : take;
        return Prompts.No(WhyFull(it.What));
    }

    public string WhyFull(Good what) => BombRun.IsAt(Me) ? "Your arms are full" : $"{(IsLaden(Me) ? "Your arms are full" : Goods.IsTool(what) ? "All your slots are full" : "Your slots for loot are full")}. {Prompts.Key(Do.Put)} lays down what you hold";

    public void Take(LootThing thing) => Ask(new BagsAsk { What = BagWish.Take, Which = thing.Id });

    // See Throwing.
    public void Throw(BagsAsk ask) => Ask(ask);
    public void Wind(bool isBack) => Ask(new BagsAsk { What = BagWish.Wind, Which = isBack ? 1 : 0 });
    // Only where it is decided: something of what flies has changed.
    public void Tell() => Changed();

    // The bro: into his bag, or out of it.
    public void Stow() => Ask(new BagsAsk { What = BagWish.Stow });
    public Good InSack => rules.In(Me, BagRules.Sack)?.What ?? Good.None;

    public void Turn(Stash stash)
    {
        if (!stash.IsOpen && stash.Heard > 0f) Hunter.Now.Noise(new RoomSpot(stash.Room, InRoom(stash)), stash.Heard);
        Ask(new BagsAsk { What = stash.IsOpen ? BagWish.Close : BagWish.Open, Which = Key(stash.Room, stash.Number) });
    }

    // ---- Where it is decided ----

    void Awake()
    {
        Now = this;
        gameObject.AddComponent<Throwing>();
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
        if (!Night.Now.IsLoose(body)) return;
        bool isRight = false;
        switch (ask.What)
        {
            case BagWish.Take:
                BagThing thing = rules.Find(ask.Which);
                isRight = thing != null && !Throwing.Now.IsInAir(thing.Id) && !Trips.Now.IsTripping(body) && !BombRun.IsAt(body) && !(StashOf(thing) is Stash place && !State.Open.Contains(Key(place.Room, place.Number))) && BehindRun.Now.Lets(thing, body) && rules.Take(body, ask.Which);
                // It is seen in the hand before it bites, and not only felt in a pocket.
                if (isRight && LifeRules.WillBite(thing)) rules.Choose(body, thing.Slot);
                break;
            case BagWish.Choose:
                isRight = rules.Choose(body, ask.Which);
                break;
            case BagWish.Put:
                isRight = rules.Held(body)?.Id == ask.Which && rules.Put(body, Goods.IsBody(Held(body)) ? InReach(ask.At) : Ritual.Now.Platform.Lowered(ask.At), ask.Falls);
                break;
            case BagWish.Throw:
                Throwing.Now.Throws(ask, body);
                isRight = true;
                break;
            case BagWish.Wind:
                State.Winding = ask.Which == 1 ? State.Winding | 1 << body : State.Winding & ~(1 << body);
                isRight = true;
                break;
            case BagWish.Stow:
                isRight = !Hunter.Now.IsHidden(body) && !Hunter.Now.Drags(body) && rules.Stow(body);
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
    static Vector3 InRoom(PartSpot spot) => House.Now.Rooms[spot.Room].transform.InverseTransformPoint(spot.transform.position);

    // What the guest left behind: always something that lies in his room tonight. The same on every computer.
    public Good Wanted(uint seed, int eventRoom)
    {
        return LootSpawn.Lost(new System.Random(unchecked((int)seed * 31 + eventRoom)), House.Now.Rooms[eventRoom].Name);
    }

    // Only where it is decided. From the floor of the bedroom, or out of the hands of whoever stands there.
    public bool GiveToGuest(uint seed, int eventRoom)
    {
        Good wanted = Wanted(seed, eventRoom);
        BagThing thing = State.Things.Find(t => t.What == wanted && (t.IsCarried ? Crew.Now.At(t.Body) : t.At).Room == Night.Now.Bedroom);
        if (thing == null) return false;
        State.Things.Remove(thing);
        Changed();
        return true;
    }

    void Fill(uint seed)
    {
        rules.Clear(seed, Night.Now.Bedroom, Night.Now.IsLastDay);
        SaveTools();
        LayParts();
        Changed();
        if (Night.Now.IsLastDay) return;
        if (NightRing.IsThere(Night.Now.State.Order, NightRing.Drug)) foreach (Shroom spot in Trips.Now.Shrooms) rules.Lay(Goods.ShroomOf(spot.Kind), In(NightRing.Drug, spot.transform));
        int players = Crew.Now.Playing.Count(b => !Night.Now.IsDead(b)), special = Night.Now.State.EventRoom;
        NightEvent tonight = Night.Now.State.Event;
        var names = House.Now.Rooms.Select((r, i) => (r, i)).Where(r => r.r != null && LootSpawn.Rooms.ContainsKey(r.r.Name) && NightRing.IsThere(Night.Now.State.Order, r.i)).ToDictionary(r => r.i, r => r.r.Name);
        var places = stashes.Values.Where(s => names.ContainsKey(s.Room)).OrderBy(s => s.Room).ThenBy(s => s.Number).Select(s => new LootSpawn.Place(s.Room, s.Number, s.Most, s.Kind == StashKind.Open));
        (int, Good)? lost = tonight == NightEvent.Guest ? (special, Wanted(seed, special)) : null;
        foreach ((LootSpawn.Place place, Good drawn) in LootSpawn.Deal(new System.Random((int)seed), EventRules.Pieces(tonight, LootSpawn.Pieces(names.Count)), names, places, Night.Now.IsNew, tonight == NightEvent.Rich ? special : -1, lost))
        {
            // Nobody carries a coffin alone.
            Good what = drawn == Good.Coffin && players < 2 ? Good.Skeleton : drawn;
            Stash stash = stashes[Key(place.Room, place.Number)];
            rules.Lay(what, new RoomSpot(place.Room, InRoom(stash), stash.transform.eulerAngles.y - House.Now.Rooms[place.Room].transform.eulerAngles.y), place.Number);
        }
        Changed();
    }

    // The rooms that may not go away before the next night, for what somebody left there or carries there: a saved game lays that down. A part that nobody touched yet just goes along with its room.
    public IEnumerable<int> HeldRooms
    {
        get
        {
            PartSpot[] own = FindObjectsByType<PartSpot>(FindObjectsInactive.Include);
            return State.Things.Where(t => Goods.HoldsRoom(t.What) && (t.IsCarried || !own.Any(s => s.What == t.What && s.Room == t.At.Room && (InRoom(s) - t.At.At).sqrMagnitude < 0.01f))).Select(Chores.RoomOf).Distinct();
        }
    }

    // Tools in a room that went away.
    void SaveTools()
    {
        foreach (BagThing thing in State.Things) if (!thing.IsCarried && !NightRing.IsThere(Night.Now.State.Order, thing.At.Room) && !Goods.HoldsRoom(thing.What)) LayDown(thing, LostBasket.Now.Free());
    }

    // All of them are needed. What was left somewhere stays there; only his behind goes back to where it sits.
    void LayParts()
    {
        foreach (PartSpot spot in FindObjectsByType<PartSpot>(FindObjectsInactive.Include))
        {
            if (Shop.Now.HasPart(spot.What)) continue;
            BagThing thing = State.Things.Find(t => t.What == spot.What);
            if (thing != null && (thing.IsCarried || thing.At.Room == Night.Now.Bedroom || thing.What != Good.Behind)) continue;
            if (thing != null) State.Things.Remove(thing);
            rules.Lay(spot.What, In(spot.Room, spot.transform));
        }
    }

    static RoomSpot In(int number, Transform spot)
    {
        Transform room = House.Now.Rooms[number].transform;
        return new RoomSpot(number, room.InverseTransformPoint(spot.position), spot.eulerAngles.y - room.eulerAngles.y);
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
            if (thing.Other >= 0) KeepTogether(thing);
            if (thing.What == Good.Egg) Warm(thing);
            if (LifeRules.Of(thing.What) != LifeKind.None) Stir(thing);
            // As long as nobody touched it his heart is still.
            if (Quirks.CallsNow(thing, out Quirks.Call call) && !(thing.What == Good.Heart && thing.Place != 0)) Calls(thing, call);
        }
        TakeBack();
    }

    void Calls(BagThing thing, Quirks.Call call)
    {
        if (!untilCall.TryGetValue(thing.Id, out float left)) left = Random.Range(call.Soonest, call.Latest);
        left -= Time.deltaTime;
        if (left <= 0f)
        {
            left = Random.Range(call.Soonest, call.Latest);
            thing.Plays++;
            // A part that nobody touches would only call him to a room that is shut.
            if (!Goods.IsPart(thing.What) || thing.IsCarried) Hunter.Now.Noise(thing.IsCarried ? Crew.Now.At(thing.Body) : thing.At, call.Heard);
            Changed();
        }
        untilCall[thing.Id] = left;
    }

    // Only in the hand: once at first, and then every so often. What bites does that first and lies on the floor.
    void Stir(BagThing thing)
    {
        if (!thing.IsCarried || rules.Held(thing.Body) != thing || Hunter.Now.IsHidden(thing.Body))
        {
            untilStir.Remove(thing.Id);
            return;
        }
        Living life = LifeRules.Of(LifeRules.Of(thing.What));
        bool isFirst = !untilStir.TryGetValue(thing.Id, out float left);
        if (!isFirst && (left -= Time.deltaTime) > 0f)
        {
            untilStir[thing.Id] = left;
            return;
        }
        bool willBite = LifeRules.WillBite(thing);
        untilStir[thing.Id] = willBite ? LifeRules.BitesAfter : Random.Range(life.Soonest, life.Latest);
        if (willBite && !isFirst)
        {
            thing.HasBitten = true;
            rules.Put(thing.Body, Beside(Feet(thing.Body), 0), true);
        }
        else
        {
            thing.Stirs++;
            if (life.Heard > 0f) Hunter.Now.Noise(Crew.Now.At(thing.Body), life.Heard);
        }
        Changed();
    }

    // In the hand, not in a pocket, and not safe at home.
    void Warm(BagThing egg)
    {
        if (!egg.IsCarried || rules.Held(egg.Body) != egg || Crew.Now.At(egg.Body).Room == Night.Now.Bedroom) return;
        float left = (untilCall.TryGetValue(egg.Id, out float before) ? before : Quirks.CoinEvery) - Time.deltaTime;
        untilCall[egg.Id] = left > 0f ? left : Quirks.CoinEvery;
        if (left <= 0f && BagRules.Grow(egg)) Changed();
    }

    // Too far apart and it falls between them. Whoever waits at an end and walks off does not wait any more.
    void KeepTogether(BagThing thing)
    {
        RoomSpot other = Crew.Now.At(thing.Other), at = thing.IsCarried ? Crew.Now.At(thing.Body) : thing.At;
        if (Stretch.Between(at, other) <= (thing.IsCarried ? Quirks.Apart : Quirks.Waits)) return;
        Changed();
        if (!thing.IsCarried)
        {
            thing.Other = -1;
            return;
        }
        if (at.Room == other.Room) at.At = (at.At + other.At) / 2f;
        at = OnFloor(at);
        rules.Put(thing.Body, at, true);
        Hunter.Now.Noise(at, FallHeard);
    }

    // He picks it up and is gone with it.
    void TakeBack()
    {
        HunterState he = Hunter.Now.State;
        if (he.Mood is HunterMood.Away or HunterMood.Stares or HunterMood.Drags || he.Dazed > 0f || rules.Near(Good.Heart, he.At, Quirks.HeartReach) is not { Place: 0 }) return;
        rules.Remove(Good.Heart, he.At, Quirks.HeartReach);
        State.TakenBack++;
        Hunter.Now.Scare(Quirks.HeartFlees);
        Changed();
    }

    // ---- The keys of whoever plays here ----

    void Press()
    {
        Player me = Crew.Now.Mine;
        if (!me.HasControl || BombRun.IsAt(Me)) return;
        if (!IsLaden(Me)) Choose();
        // What was just chosen counts already, as in ChosenSlot.
        BagThing held = rules.In(Me, BagRules.Arms) ?? rules.In(Me, ChosenSlot);
        // In a duct it would be lost.
        if (held == null || !shown.ContainsKey(held.Id) || me.Crawls != null || !Throwing.Now.Press(me, held, shown[held.Id].Thing)) return;
        RoomSpot at = Below(me, held, out bool falls);
        if (falls) Hunter.Now.Noise(at, FallHeard);
        Ask(new BagsAsk { What = BagWish.Put, Which = held.Id, At = at, Falls = falls });
    }

    void Choose()
    {
        int slot = Array.FindIndex(SlotKeys, Keys.Down), way = Keys.Wheel < 0f || Keys.Down(Do.NextPage) ? 1 : Keys.Wheel > 0f || Keys.Down(Do.LastPage) ? -1 : 0;
        if (slot < 0 && way != 0) slot = (ChosenSlot + way + BagRules.SlotsOf(Me)) % BagRules.SlotsOf(Me);
        if (slot < 0 || slot >= BagRules.SlotsOf(Me) || slot == ChosenSlot) return;
        (chosen, choseAt) = (slot, Time.time);
        Ask(new BagsAsk { What = BagWish.Choose, Which = slot });
    }

    // Where you look when that is flat and in reach: there it is laid down without a sound. Otherwise it falls in front of the feet.
    RoomSpot Below(Player me, BagThing held, out bool falls)
    {
        Bounds size = shown[held.Id].Thing.Bounds;
        float wide = Goods.IsBody(held.What) ? Shoulders : Mathf.Max(size.extents.x, size.extents.z), turn = me.transform.eulerAngles.y + 180f;
        falls = !(Hits(me.Eye.position, me.Eye.forward, Arm, out RaycastHit hit) && hit.normal.y > Flat && !LostBasket.Is(hit));
        if (!falls) return House.Now.SpotOf(FromWalls(hit.point, wide, size.center.y), turn);
        Vector3 ahead = me.transform.forward, from = me.Eye.position;
        float far = me.Physique.Radius + wide + 0.1f;
        if (Hits(from, ahead, far + wide, out RaycastHit wall)) far = Mathf.Max(0f, wall.distance - wide);
        return House.Now.SpotOf(Hits(from + ahead * far, Vector3.down, 6f, out RaycastHit floor) && !LostBasket.Is(floor) ? FromWalls(floor.point, wide, size.center.y) : me.transform.position, turn);
    }

    // The nearest place where something this wide does not stick in a wall, on the same floor or board.
    static Vector3 FromWalls(Vector3 at, float wide, float high)
    {
        high = Mathf.Max(high, 0.1f);
        Vector3 middle = at + Vector3.up * high;
        for (int i = 0; i < 8; i++)
        {
            if (!Hits(middle, Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward, wide, out RaycastHit wall)) continue;
            Vector3 off = Vector3.ProjectOnPlane(wall.normal, Vector3.up).normalized;
            middle += off * Mathf.Max(0f, wide - Vector3.Dot(middle - wall.point, off));
        }
        return Hits(middle, Vector3.down, high + 0.1f, out RaycastHit board) ? board.point : at;
    }

    // Whoever is taken in a jump: it does not stay hanging there. A room that is parked is as solid as one that stands here.
    static RoomSpot OnFloor(RoomSpot at)
    {
        if (Hits(House.Now.World(at) + Vector3.up * 0.3f, Vector3.down, 3f, out RaycastHit floor))
            at.At = House.Now.Rooms[at.Room].transform.InverseTransformPoint(floor.point);
        return at;
    }

    // Not people: nothing is laid down on a head.
    public static bool Hits(Vector3 from, Vector3 way, float far, out RaycastHit nearest)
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

    // Whoever comes in later does not hear him growl for what he took back before.
    protected override void Heard(BagsState before)
    {
        if (before == null) takenBack = State.TakenBack;
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        bool isNewNight = shownSeed != State.Seed;
        shownSeed = State.Seed;
        foreach (KeyValuePair<int, Stash> place in stashes)
        {
            if (place.Value.Lid == null || place.Value.IsOpen == State.Open.Contains(place.Key)) continue;
            if (isNewNight) place.Value.Show(!place.Value.IsOpen, !House.Now.IsPlaced(place.Value.Room));
            else Show(place.Value, !place.Value.IsOpen);
        }
        for (int body = 0; body < Crew.Now.Bodies.Length; body++) Burden(body, delta);
        foreach (BagThing thing in State.Things) Show(thing, delta);
        if (takenBack != State.TakenBack && House.Now.IsPlaced(Hunter.Now.State.At.Room)) Mixer.Here.Play("Demon growls", Hunter.Now.Look.Walker.Head.position, 1f);
        takenBack = State.TakenBack;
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
        string sound = stash.Kind == StashKind.Inside ? isOpen ? "Lid opens" : "Lid falls shut" : stash.Kind == StashKind.Below ? "Rug lifted" : "Creak";
        Mixer.Here.Play(sound, stash.transform.position, 0.35f);
    }

    // Slow, bent and out of breath.
    void Burden(int body, float delta)
    {
        Player who = Crew.Now.Bodies[body];
        bool isLaden = IsLaden(body);
        // Heavy takes 0.8 of the speed at 1.
        // He who comes after them must not be faster because somebody carries his heart.
        float heavy = Woods.IsHunted(body) ? body == Me ? WoodsHellWay.Slowed : 0f : Visitors.IsFeather(body) ? 0f : rules.Slows(body) / 0.8f;
        (who.Heavy, who.HasArmsFull, who.MayNotRun) = (heavy, isLaden, rules.HasFullSack(body));
        Gait gait = bodies[body].Gait;
        gait.Load = Mathf.MoveTowards(gait.Load, isLaden || body != Me && who.Works ? 1f : 0f, delta * 2f);
        // Hunted, with him in the same room, or late in the night.
        HunterState him = Hunter.Now.State;
        bool isHunted = him.Mood == HunterMood.Hunts && (him.Prey == body || him.At.Room == Crew.Now.At(body).Room);
        gait.Fright = Mathf.MoveTowards(gait.Fright, isHunted ? 1f : 0.6f * Mathf.InverseLerp(0.6f, 1f, Night.Now.Danger), delta);
        Good held = InFist(body);
        gait.CaseHigh = held == Good.Suitcase ? Embrace.HandleHigh : 0f;
        (gait.IsHolding, gait.IsShut) = (isLaden || Grips.IsInHand(held), Grips.IsClosed(held));
        // Before what he holds takes one of the two hands away again.
        if (body != Me && who.Works) Seen.Work(gait.Walker, who.Eye.position, Quaternion.Euler(-who.State.Up, who.transform.eulerAngles.y, 0f), Time.time);
        untilStrain[body] = isLaden ? untilStrain[body] - delta : 1f;
        if (untilStrain[body] > 0f) return;
        untilStrain[body] = Strains;
        if (IsSeen(body)) Mixer.Here.Play("Strains", who.Eye.position, 0.6f);
        if (body == Me) Hunter.Now.Noise(Crew.Now.At(body), StrainHeard);
    }

    static bool IsSeen(int body) => !Crew.Now.IsGone(body) && Crew.Now.Bodies[body].gameObject.activeInHierarchy && House.Now.IsPlaced(Crew.Now.At(body).Room);

    void Show(BagThing now, float delta)
    {
        if (!shown.TryGetValue(now.Id, out Shown was)) shown.Add(now.Id, was = new Shown { Thing = LootThing.Make(ModelOf(now.What, now.Extra), now.Id, now.What, now.Extra), Plays = now.Plays, Stirs = now.Stirs, HasBitten = now.HasBitten });
        if (now.Plays != was.Plays) (was.Plays, was.PlaysUntil) = (now.Plays, Time.time + Quirks.CallOf(now).Lasts);
        if (now.What == Good.Egg) was.Thing.Grow(now.Extra);
        if (now.IsCarried) Carry(now, was, delta);
        else if (Throwing.Now.Show(now, was.Thing, out int room))
        {
            Mark(was, room);
            was.Body = Flies;
            return;
        }
        else Lie(now, was, delta);
        if (LifeRules.Of(now.What) != LifeKind.None) Live(now, was, delta);
        (was.Body, was.Slot, was.At) = (now.Body, now.Slot, now.At);
        // In the woods it has its own place in the music.
        if (now.What == Good.WoodHeart && now.IsCarried)
        {
            if (!Woods.IsOn && IsSeen(now.Body)) WoodsSounds.Beat(Crew.Now.Bodies[now.Body].transform, now.Body == Me);
        }
        else if (Time.time < was.PlaysUntil && (now.IsCarried ? IsSeen(now.Body) : House.Now.IsPlaced(now.At.Room)))
            Mixer.Here.Keep(Quirks.CallOf(now).Sound, now.IsCarried ? Crew.Now.Bodies[now.Body].transform : was.Thing.transform, Quirks.CallOf(now).Loud);
    }

    void Live(BagThing now, Shown was, float delta)
    {
        LootThing thing = was.Thing;
        bool isAwake = now.IsCarried && thing.gameObject.activeSelf;
        if (now.Stirs != was.Stirs) (was.Stirs, was.StirredAt) = (now.Stirs, Time.time);
        if (now.HasBitten && !was.HasBitten)
        {
            was.StirredAt = float.NegativeInfinity;
            if (was.Body >= 0 && IsSeen(was.Body)) Mixer.Here.Play("Loot bites", thing.transform.position, 0.8f);
        }
        was.HasBitten = now.HasBitten;
        if (!isAwake) return;
        LifeKind kind = LifeRules.Of(now.What);
        Living life = LifeRules.Of(kind);
        float since = Time.time - was.StirredAt;
        bool willBite = LifeRules.WillBite(now), isStirring = !willBite && since < life.Lasts;
        float stirs = isStirring ? Mathf.Sin(Mathf.PI * since / life.Lasts) : 0f;
        if (willBite) thing.Shake(Mathf.Clamp01(since / LifeRules.BitesAfter));
        else if (kind is LifeKind.Trembles or LifeKind.Bites) thing.Shake(stirs);
        if (isStirring) Mixer.Here.Keep(life.Sound, Crew.Now.Bodies[now.Body].transform, life.Loud);
    }

    void Carry(BagThing now, Shown was, float delta)
    {
        LootThing thing = was.Thing;
        if (was.Body != now.Body)
        {
            if (IsSeen(now.Body) && was.Body == -1) Mixer.Here.Play("Key picked up", thing.transform.position, 0.5f);
            thing.transform.SetParent(null, true);
            thing.Forget();
            if (thing.Body != null) thing.Body.Lie(false);
            thing.Show(false, true);
        }
        if (was.Body != now.Body || was.Slot != now.Slot)
        {
            if (was.Body == now.Body && BagRules.Sack == Mathf.Max(was.Slot, now.Slot) && IsSeen(now.Body)) Mixer.Here.Play("Bag rustles", Crew.Now.Bodies[now.Body].Eye.position, 0.7f);
            if (now.Slot == BagRules.Arms) embraces[now.Body].Begin(Crew.Now.Bodies[now.Body]);
        }
        bool isWorn = now.What == Good.Goggles && Tools.Now.IsWearing(now.Body), isHeld = IsSeen(now.Body) && (isWorn ? now.Body != Me : rules.Held(now.Body)?.Id == now.Id && !Hunter.Now.IsHidden(now.Body) && !BombRun.IsAt(now.Body));
        if (thing.gameObject.activeSelf != isHeld) thing.gameObject.SetActive(isHeld);
        if (!isHeld) return;
        Mark(was, now.Body == Me || now.Other == Me ? -1 : House.Now.DrawnIn(now.Body));
        thing.transform.localScale = ChalkLines.SizeOf(now);
        if (isWorn) Seen.Wear(bodies[now.Body].Gait.Walker, bodies[now.Body].Gait.Face, thing.transform);
        else Hold(now, thing, delta);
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
        bool isMoved = was.Body != now.Body || was.At.Room != now.At.Room || was.At.At != now.At.At, isSwitched = was.IsRoomSeen != room.IsShown;
        if (isMoved) was.In = StashOf(now);
        // The circle itself says what can be done there, and RitualScene has a body of its own.
        bool isInCircle = Goods.IsBody(now.What) && Ritual.Now.Has(now), isEaten = GluttonFeed.Now.Hides(now), isAway = isEaten || isInCircle && Ritual.Now.IsPlaying;
        Stash stash = was.In;
        float opened = stash == null ? 0f : stash.Opened, lift = Ritual.Now.Platform.LiftAt(now.At);
        if (!isMoved && !isSwitched && was.HasLanded && was.Opened == opened && was.IsInCircle == isInCircle && was.IsAway == isAway && was.Lift == lift) return;
        (was.IsRoomSeen, was.Opened, was.IsInCircle, was.IsAway, was.Lift) = (room.IsShown, opened, isInCircle, isAway, lift);
        // The room has switched on or off everything in it.
        if (isSwitched) thing.Forget();
        bool fallsUp = room.IsUpside && Goods.IsLoot(now.What), isHard = now.HasFallen && !fallsUp;
        // Above the heads and within reach. Only what is seen: for the rules it lies on the floor below that.
        Vector3 rest = fallsUp && now.Place == 0 ? new Vector3(now.At.At.x, OverHeads + thing.Bounds.max.y * ChalkLines.SizeOf(now).y, now.At.At.z) : now.At.At;
        if (isMoved)
        {
            // A room that does not stand here lies far below, and it would fall all that way.
            bool wasHeld = (was.Body >= 0 || was.Body == Flies && fallsUp) && thing.gameObject.activeSelf && House.Now.IsPlaced(now.At.Room);
            thing.gameObject.SetActive(true);
            thing.transform.SetParent(room.transform, true);
            thing.Forget();
            if (thing.Body != null) thing.Body.Lie(true);
            thing.transform.localScale = ChalkLines.SizeOf(now);
            Mark(was, now.At.Room);
            thing.transform.localRotation = Quaternion.Euler(0f, now.At.Turn, fallsUp ? 180f : 0f);
            // From the hand to where it lands, both in the room.
            (was.From, was.Fallen, was.HasLanded) = (thing.transform.localPosition, 0f, !wasHeld);
            was.Falls = !wasHeld ? 0f : now.HasFallen ? Mathf.Sqrt(2f * Mathf.Max(0.05f, fallsUp ? rest.y - was.From.y : was.From.y - rest.y) / Gravity) : 0.18f;
        }
        if (was.Fallen < was.Falls)
        {
            was.Fallen += delta;
            float t = Mathf.Clamp01(was.Fallen / was.Falls);
            thing.transform.localPosition = new Vector3(Mathf.Lerp(was.From.x, rest.x, t), Mathf.Lerp(was.From.y, rest.y, now.HasFallen ? t * t : t), Mathf.Lerp(was.From.z, rest.z, t));
        }
        else
        {
            thing.transform.localPosition = rest + Vector3.up * lift;
            if (stash != null) thing.transform.position += stash.Moved;
            if (!was.HasLanded && House.Now.IsPlaced(now.At.Room)) Mixer.Here.Play(isHard ? FallOf(now.What) : "Shoe pat", thing.transform.position, isHard ? 1f : 0.5f).minDistance = isHard ? 4f : 2f;
            was.HasLanded = true;
        }
        thing.Show(!isInCircle && !isEaten, room.IsShown && !isAway && (stash == null || !stash.IsDark));
    }

    public static string FallOf(Good what)
    {
        switch (what)
        {
            case Good.Cutlery: case Good.PocketWatch: case Good.RoomKeys: case Good.EyePen: case Good.Razor: case Good.Spectacles: case Good.Signet: case Good.Medal: case Good.Collar: return "Cutlery";
            case Good.Doll: case Good.EyeJar: case Good.Dentures: case Good.Hourglass: case Good.HandMirror: case Good.RestlessBottle: case Good.Wine: case Good.FingerInkpot: case Good.Perfume: return "Porcelain breaks";
            case Good.Skeleton: return "Bone cracks";
            case Good.Egg: return "Egg breaks";
            case Good.Teapot: case Good.Candlestick: case Good.Helmet: case Good.Basin: case Good.Horn: case Good.Welder: case Good.Crowbar: case Good.Bell: case Good.Compass: case Good.GoldTooth: case Good.BombPart:
            case Good.Goblet: case Good.ServedHand: case Good.IronMask: case Good.Thumbscrew: case Good.GraveCrown: case Good.Axe: case Good.Urn: case Good.Sceptre: case Good.Lantern: case Good.Cogwheel: case Good.BabyShoe: case Good.GoldOrange: return "Loot clangs";
            default: return "Loot thuds";
        }
    }

    // Grips knows how each of them is held. The case hangs from the left hand, small things are in the right one, and big things in both arms.
    void Hold(BagThing now, LootThing thing, float delta)
    {
        Player who = Crew.Now.Bodies[now.Body];
        Gait gait = bodies[now.Body].Gait;
        if (now.Other >= 0)
        {
            Player friend = Crew.Now.Bodies[now.Other];
            Grips.Between(gait.Walker, who.transform.position, who.EyeHeight, bodies[now.Other].Gait.Walker, friend.transform.position, friend.EyeHeight, thing.transform, thing.Bounds);
            return;
        }
        if (now.Slot == BagRules.Arms)
        {
            embraces[now.Body].Hold(who, gait.Walker, thing, now.What, now.Body == Me, delta);
            return;
        }
        if (now.What == Good.Suitcase)
        {
            gait.Carry(thing.transform);
            return;
        }
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f);
        if (thing.Body != null)
        {
            if (now.Body == Me) thing.Body.HangOwn(gait.Walker, heading, who.Eye.position);
            else thing.Body.Hang(gait.Walker, heading);
            return;
        }
        // Back and up before he throws it.
        float back = Throwing.Now.Wound(now.Body);
        Quaternion swing = (now.What == Good.Broom ? Tools.Now.SwingOf(now.Body) : Quaternion.identity) * Quaternion.Euler(-35f * back, 0f, 0f);
        if (now.Body == Me) Grips.Hold(gait.Walker, thing.transform, now.What, who.Eye.position - who.transform.rotation * who.Sway * 0.5f + who.Eye.rotation * new Vector3(0.05f, 0.1f, -0.1f) * back, lag.Follow(who, delta), swing);
        else Grips.Carry(gait.Walker, thing.transform, now.What, who.Physique.Radius - 0.2f * back, who.State.Up + 40f * back, heading, swing);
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
        for (int good = 1; good < Goods.Count; good++) if (Models[good] != null && !Goods.IsBody((Good)good) && good != (int)Good.Proof) rules.Lay((Good)good, new RoomSpot(at.Room, at.At + new Vector3((good - 1) % 6 * 0.7f - 1.75f, 0f, (good - 1) / 6 * 0.7f + 0.8f)));
        Changed();
    }
}
