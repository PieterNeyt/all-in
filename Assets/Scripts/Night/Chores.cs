using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What a task still owes: the proof for the porter, or the part of the bomb that he gave for it and that is not on the bomb yet. Thing is the one of Bags.
[Serializable]
public class LoosePart
{
    public int Thing, Task, Night;
    // What the porter gives for it.
    public ChoreGift Gift;
    public int With;
}

[Serializable]
public class ChoresState
{
    // The night that Tonight was dealt for.
    public int Night;
    // How many players it was dealt for; 0 when it still has to be.
    public int Players;
    public List<ChoreDeal> Tonight = new List<ChoreDeal>();
    // What has been in the nights before, the oldest first.
    public List<int> Before = new List<int>();
    public List<LoosePart> Loose = new List<LoosePart>();
    // What the porter still has to lay down. Kept, so that it is not lost while he eats.
    public List<LoosePart> Owed = new List<LoosePart>();
    // On the bomb.
    public int Parts;
    // How many cases came out of tasks, and which kinds the porter got, the first one first: his pile, see LuggagePile. HasSprung: it was complete once.
    public int Cases;
    public List<int> Luggage = new List<int>();
    public bool HasSprung;
}

public enum ChoreWish : byte { Work, Bring }

[Serializable]
public struct ChoresAsk
{
    public ChoreWish What;
    public int Task;
    public float Seconds;
}

// Owner: board. The tasks of the night, for everybody together, and the parts of the bomb that come out of them. What is dealt and what it gives: ChoreRules.
public class Chores : Post<ChoresState, ChoresAsk>, IKept
{
    // Seconds of work in a whole task.
    public const float Long = 45f;
    const float Often = 0.2f, Reach = 3.2f, Tells = 5f, Whole = 0.999f;

    // Of Gerald, and worth the work.
    static readonly Good[] gifts = { Good.Horn, Good.Goggles, Good.SoulWick };

    public static Chores Now { get; private set; }

    // By the scene builder: where the bomb stands.
    public BombPlace Bomb;

    readonly Dictionary<int, Chore> all = new Dictionary<int, Chore>();
    readonly Dictionary<int, float> worked = new Dictionary<int, float>();
    readonly List<int> finished = new List<int>();
    readonly System.Random chance = new System.Random();
    float untilAsk;

    protected override string Line => "chores";

    // ---- For everybody

    public static int PartsFor(int players) => ChoreRules.PartsFor(players);
    public static int Needed => PartsFor(Crew.Now.Playing.Count);
    // The rooms where a part lies that nobody carries: for the list, and those rooms have to stay.
    public IEnumerable<int> PartRooms => Lying.Select(p => p.At.Room).Distinct();
    public IEnumerable<int> ProofRooms => LyingLuggage.Select(t => t.At.Room).Distinct();
    public static IEnumerable<BagThing> Lying => Bags.Now.State.Things.Where(t => t.What == Good.BombPart && !t.IsCarried && t.At.Room != Night.Now.Bedroom);

    public static IEnumerable<BagThing> LyingLuggage => Bags.Now.State.Things.Where(t => t.What == Good.Proof && !t.IsCarried);

    // Whether this computer has heard what there is.
    public bool IsKnown => KnowsAll;

    public Chore ChoreOf(int task) => all[task];
    public ChoreDeal DealOf(int task)
    {
        foreach (ChoreDeal deal in State.Tonight) if (deal.Task == task) return deal;
        return null;
    }
    public bool IsTonight(int task) => DealOf(task) != null;
    public float Progress(int task) => DealOf(task)?.Done ?? 0f;
    public bool IsDone(int task) => DealOf(task) is { IsDone: true };
    public bool HasWork(int room)
    {
        foreach (ChoreDeal deal in State.Tonight) if (deal.Room == room && !deal.IsDone) return true;
        return false;
    }
    // False when nobody else in that room has his hands free: then one does both sides in turns.
    public bool NeedsTwo(int task) => all[task].IsTogether && Crew.Now.Playing.Count(b => CanWork(b) && Crew.Now.At(b).Room == all[task].Room) >= 2;
    public static bool CanWork(int body) => Night.Now.IsLoose(body) && !Hunter.Now.Drags(body) && !Trips.Now.IsTripping(body) && !Bride.Now.Has(body) && !Maid.Now.Has(body);

    // What a guest did is gathered, or every frame would be a letter. Whoever calls it on the deciding computer has judged already who works there.
    public void Work(int task, float seconds)
    {
        if (!IsTonight(task) || IsDone(task)) return;
        if (Decides)
        {
            Progressed(DealOf(task), seconds);
            return;
        }
        worked.TryGetValue(task, out float before);
        worked[task] = before + seconds;
    }

    // What is in the arms goes on the bomb.
    public void Bring() => Ask(new ChoresAsk { What = ChoreWish.Bring });

    void Awake()
    {
        Now = this;
        gameObject.AddComponent<PartTicks>();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    void Start()
    {
        foreach (Chore chore in FindObjectsByType<Chore>(FindObjectsInactive.Include)) all.Add(chore.Task, chore);
        Tune.Button("Tasks/Finish all of tonight", () => { if (Decides) foreach (ChoreDeal deal in State.Tonight) if (!deal.IsDone) Finish(deal); }, this);
        Tune.Button("Tasks/One part more on the bomb", () => { if (Decides) Add(1); }, this);
        Tune.Text("Tasks/Tonight", () => $"night {State.Night}: {string.Join(", ", State.Tonight.Select(d => $"{d.Task} for {d.People} gives {d.Gift} {d.With} {d.Done:0.00}"))}; {State.Parts} of {Needed} parts, {State.Loose.Count} loose", this);
    }

    // ---- For the next evening

    public string KeptName => "chores";
    public string Keep() => JsonUtility.ToJson(State);

    public void GiveBack(string words)
    {
        State = JsonUtility.FromJson<ChoresState>(words);
        Changed();
    }

    // ---- Where it is decided

    protected override void Judge(ChoresAsk ask, int body)
    {
        if (!CanWork(body)) return;
        RoomSpot at = Crew.Now.At(body);
        if (ask.What == ChoreWish.Bring)
        {
            Room bedroom = House.Now.Rooms[Night.Now.Bedroom];
            if (at.Room != Night.Now.Bedroom || Bags.Now.Held(body) != Good.BombPart || State.Parts >= Needed || (at.At - bedroom.transform.InverseTransformPoint(Bomb.transform.position)).magnitude > Reach) return;
            int thing = Bags.Now.Holds(body).Id;
            State.Loose.RemoveAll(p => p.Thing == thing);
            Bags.Now.Spend(body);
            Add(1);
            return;
        }
        ChoreDeal deal = DealOf(ask.Task);
        if (deal != null && at.Room == deal.Room) Progressed(deal, ask.Seconds);
    }

    void Progressed(ChoreDeal deal, float seconds)
    {
        if (deal.IsDone || Night.Now.State.Phase is not (NightPhase.Out or NightPhase.Demon)) return;
        deal.Done += Mathf.Max(0f, seconds) / Long;
        if (deal.Done >= Whole) Finish(deal);
        Changed();
    }

    void Add(int parts)
    {
        State.Parts += parts;
        Changed();
    }

    void Finish(ChoreDeal deal)
    {
        deal.Done = 1f;
        Chore chore = all[deal.Task];
        Transform room = House.Now.Rooms[chore.Room].transform;
        Bags.Now.Lay(Good.Proof, new RoomSpot(chore.Room, room.InverseTransformPoint(chore.Drop.position), chore.Drop.eulerAngles.y - room.eulerAngles.y), State.Cases++ % LuggageKinds.All.Length);
        State.Loose.Add(new LoosePart { Task = deal.Task, Night = State.Night, Thing = Bags.Now.State.Last, Gift = deal.Gift, With = deal.With });
        Changed();
    }

    // The porter takes the proof. Gives what he owes for it.
    public LoosePart TakeProof(BagThing proof)
    {
        LoosePart owed = State.Loose.Find(p => p.Thing == proof.Id);
        State.Loose.Remove(owed);
        State.Luggage.Add(proof.Extra);
        Bags.Now.Remove(proof);
        // Somebody can have opened it himself since.
        if (owed.Gift == ChoreGift.Door && Night.Now.IsOpened(owed.With)) (owed.Gift, owed.With) = (ChoreGift.Coins, ChoreRules.Coins);
        State.Owed.Add(owed);
        Changed();
        return owed;
    }

    // Once, when the pile is complete.
    public void Spring(int coins)
    {
        State.HasSprung = true;
        Night.Now.Earn(coins);
        Changed();
    }

    public void Give(LoosePart owed, RoomSpot at)
    {
        State.Owed.Remove(owed);
        switch (owed.Gift)
        {
            case ChoreGift.Part:
                Bags.Now.Lay(Good.BombPart, at);
                State.Loose.Add(new LoosePart { Task = owed.Task, Night = owed.Night, Thing = Bags.Now.State.Last });
                break;
            case ChoreGift.Coins: Night.Now.Earn(owed.With); break;
            case ChoreGift.Thing: Bags.Now.Lay((Good)owed.With, at); break;
            case ChoreGift.Door: Night.Now.Unlock(owed.With); break;
            case ChoreGift.Calm: Night.Now.Calm(); break;
        }
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide();
        untilAsk -= Time.deltaTime;
        if (untilAsk <= 0f && worked.Count > 0)
        {
            untilAsk = Often;
            foreach ((int task, float seconds) in worked) Ask(new ChoresAsk { What = ChoreWish.Work, Task = task, Seconds = seconds });
            worked.Clear();
        }
        Watch();
    }

    // Dealt as soon as the door is shut, so that the board says it before anybody goes out, and again when somebody comes or goes. Whoever leaves later takes his share of the work along.
    void Decide()
    {
        if (Night.Now.IsLastDay)
        {
            if (State.Tonight.Count == 0) return;
            State.Tonight.Clear();
            Changed();
            return;
        }
        NightState night = Night.Now.State;
        int players = Crew.Now.Playing.Count;
        if (night.Phase is not (NightPhase.Locked or NightPhase.Home))
        {
            if (players >= State.Players) return;
            ChoreRules.Fit(State.Tonight, Open(), State.Before, players, chance);
            State.Players = players;
            Changed();
            return;
        }
        int next = night.Phase == NightPhase.Home ? night.Number + 1 : night.Number;
        if (State.Night != next) Begin(next);
        if (State.Players != players) Deal(players);
    }

    void Begin(int night)
    {
        State.Before.AddRange(State.Tonight.Select(d => d.Task));
        (State.Night, State.Players) = (night, 0);
        ClearAway();
        Changed();
    }

    // What lies somewhere for too long the cleaning lady has brought to her basket.
    void ClearAway()
    {
        State.Loose.RemoveAll(p => Thing(p) == null);
        foreach (LoosePart part in State.Loose)
        {
            BagThing thing = Thing(part);
            if (RoomOf(thing) == Night.Now.Bedroom || !ChoreRules.IsCleared(part.Night, State.Night) || !thing.IsCarried && LostBasket.Now.Holds(thing.At)) continue;
            Bags.Now.LayDown(thing, LostBasket.Now.Free());
        }

        static BagThing Thing(LoosePart part) => Bags.Now.State.Things.Find(t => t.Id == part.Thing);
    }

    public static int RoomOf(BagThing thing) => (thing.IsCarried ? Crew.Now.At(thing.Body) : thing.At).Room;

    ChoreDeal[] Open() => all.Values.Where(c => NightRing.IsThere(Night.Now.State.Order, c.Room) && NightRing.IsOpened(Night.Now.State.Opened, c.Room)).Select(c => new ChoreDeal { Task = c.Task, Room = c.Room, IsTogether = c.IsTogether, IsNew = Night.Now.IsNew(c.Room) }).ToArray();

    void Deal(int players)
    {
        int living = Crew.Now.Playing.Count(b => !Night.Now.IsDead(b));
        // Not the mouth, that eats its own tooth, and not where they have the tool already.
        int[] locked = Locks.All.Where(k => k.Room != Locks.MouthRoom && !Night.Now.IsOpened(k.Room) && !Bags.Now.State.Things.Exists(t => t.What == k.Tool)).Select(k => k.Room).ToArray();
        State.Tonight = ChoreRules.Deal(Open(), State.Before, players, living, chance);
        ChoreRules.Promise(State.Tonight, Needed - State.Parts, State.Loose.Count(p => p.Gift == ChoreGift.Part), gifts, locked, chance);
        State.Players = players;
        Changed();
    }

    // ---- What everybody sees

    // Whoever comes in later is not told what was finished before.
    protected override void Heard(ChoresState before)
    {
        if (before == null) Remember();
    }

    void Remember()
    {
        finished.Clear();
        foreach (ChoreDeal deal in State.Tonight) if (deal.IsDone) finished.Add(deal.Task);
    }

    void Watch()
    {
        foreach (ChoreDeal deal in State.Tonight)
            if (deal.IsDone && !finished.Contains(deal.Task) && Crew.Now.At(Me).Room == deal.Room && CanWork(Me)) Tell("Done. Somebody left luggage here. Carry it to the porter", Tells);
        Remember();
    }
}
