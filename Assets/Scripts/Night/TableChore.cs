using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class TableState : ChoreState
{
    // Of every chair: from which of the places it came, where it stands in the room, at which place of the table or -1, and who carries it or -1.
    public int[] From = new int[0], Place = new int[0], By = new int[0];
    public Vector3[] At = new Vector3[0];
    public float[] Turn = new float[0];
    // How many stood at the table at once.
    public int Best;
}

[Serializable]
public struct TableAsk
{
    public int Which;
    public bool IsLeaving;
}

// Chair room, together: four chairs go to the table of the judge. One carries them, the other keeps watching: a chair that nobody looks at walks back.
[DefaultExecutionOrder(30)]
public class TableChore : ChoreWork<TableState, TableAsk>
{
    public const int Count = 4;
    // In metres, and per second.
    const float Loses = 2.6f, Ahead = 0.62f, Least = 0.45f, Snaps = 0.7f, Lifted = 0.2f, Walks = 0.35f, StepsEvery = 0.1f;
    // How long a chair stays without eyes on it, together and alone.
    const float Waits = 1.5f, WaitsAlone = 3f, Weighs = 0.2f, SitsAfter = 1.2f;

    static readonly Vector3 OnSeat = new Vector3(0f, -0.055f, 0.02f);

    public Transform[] Chairs, Starts, Places;
    public GameObject[] Candles;
    public Collider[] Solids;
    public Transform Table, Guest;
    public Light Lamp;
    public ChoreLight Dim;

    readonly RaycastHit[] hits = new RaycastHit[16];
    readonly int[] shownPlace = new int[Count];
    // Where it is decided: how long nobody looked at each chair.
    readonly float[] alone = new float[Count];
    readonly bool[] wereCarried = new bool[Count];
    float untilStep, unseen;
    // Where somebody sits, or -1.
    int sits = -1;
    bool isShown, hasSat, wasSeen;

    void Awake()
    {
        Array.Fill(shownPlace, -1);
        Guest.gameObject.SetActive(false);
    }

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        System.Random dice = Dice();
        State.Best = Mathf.RoundToInt(progress * Count);
        State.From = Enumerable.Range(0, Starts.Length).OrderBy(_ => dice.Next()).Take(Count).ToArray();
        (State.At, State.Turn) = (Array.ConvertAll(State.From, f => InRoom(Starts[f])), Array.ConvertAll(State.From, f => Starts[f].localEulerAngles.y));
        (State.Place, State.By) = (new int[Count], new int[Count]);
        for (int i = 0; i < Count; i++) (State.Place[i], State.By[i]) = (i < State.Best ? i : -1, -1);
    }

    protected override void Decide()
    {
        for (int i = 0; i < Count; i++) if (State.By[i] >= 0) Carry(i);
        if (!IsOpen || (untilStep -= Time.deltaTime) > 0f) return;
        untilStep = StepsEvery;
        for (int i = 0; i < Count; i++) if (State.By[i] < 0) Wander(i);
    }

    void Carry(int i)
    {
        // Not from his body: that does not stand here when this room does not.
        BodyState who = RoomBody.InWorld(Crew.Now.StateOf(State.By[i]), Chore.Room);
        Pose now = Before(who.Place, Quaternion.Euler(0f, who.Turn, 0f));
        Vector3 at = Room.transform.InverseTransformPoint(now.position);
        if (!IsOpen || !CanWork(State.By[i], at, Loses))
        {
            State.By[i] = -1;
            Changed();
            return;
        }
        (State.At[i], State.Turn[i], alone[i]) = (at, now.rotation.eulerAngles.y - Room.transform.eulerAngles.y, 0f);
        Stand(i, FreePlace(at));
    }

    // Nobody looks: back to where it came from. Somebody looks: it stands still, and shuffles back when it has not gone far.
    void Wander(int i)
    {
        if (!ChoreKit.IsUnseenByAll(Chore.Room, Chairs[i].position + Vector3.up * 0.6f))
        {
            alone[i] = 0f;
            if (State.Place[i] < 0) Stand(i, FreePlace(State.At[i]));
            return;
        }
        alone[i] += StepsEvery;
        bool hasHelp = Chores.Now.NeedsTwo(Chore.Task);
        Vector3 home = InRoom(Starts[State.From[i]]);
        if (alone[i] < (hasHelp ? Waits : WaitsAlone) || State.Place[i] < 0 && Vector3.Distance(State.At[i], home) < 0.1f) return;
        if (State.Place[i] >= 0) (State.At[i], State.Turn[i], State.Place[i]) = (InRoom(Places[State.Place[i]]), Places[State.Place[i]].eulerAngles.y - Room.transform.eulerAngles.y, -1);
        State.At[i] = ChoreKit.Walk(Chore.Room, State.At[i], home, Walks * StepsEvery * (hasHelp ? 1f : 0.5f));
        Changed();
    }

    void Stand(int i, int place)
    {
        if (place < 0) return;
        (State.Place[i], State.By[i]) = (place, -1);
        int now = State.Place.Count(p => p >= 0);
        if (now > State.Best)
        {
            State.Best = now;
            Chores.Now.Work(Chore.Task, Chores.Long / Count);
        }
        Changed();
    }

    int FreePlace(Vector3 at)
    {
        int best = -1;
        float least = Snaps;
        for (int p = 0; p < Count; p++)
        {
            if (Array.IndexOf(State.Place, p) >= 0) continue;
            Vector3 way = InRoom(Places[p]) - at;
            way.y = 0f;
            if (way.magnitude < least) (least, best) = (way.magnitude, p);
        }
        return best;
    }

    protected override void Judge(TableAsk ask, int body)
    {
        if (!IsOpen) return;
        if (ask.IsLeaving && State.By[ask.Which] == body) State.By[ask.Which] = -1;
        else if (!ask.IsLeaving && State.Place[ask.Which] < 0 && State.By[ask.Which] < 0 && Array.IndexOf(State.By, body) < 0 && CanWork(body, State.At[ask.Which], Reach)) State.By[ask.Which] = body;
        else return;
        Changed();
    }

    // ---- Whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (State.Place[handle] >= 0) return Prompts.No("Nobody looks, and it walks away");
        if (State.By[handle] == Me) return "Carry it to the table";
        if (Array.IndexOf(State.By, Me) >= 0 || Bags.Now.IsLaden(Me)) return Prompts.No("Your hands are full");
        return State.By[handle] < 0 ? "Carry the chair of the judge" : "";
    }

    public override HandMove MoveOf(int handle) => !IsOpen ? HandMove.None : State.Place[handle] >= 0 ? HandMove.Watch : HandMove.Walk;

    public override bool IsHeldAt(int handle) => IsOpen && State.Place[handle] < 0 && !Bags.Now.IsLaden(Me) && (State.By[handle] == Me || State.By[handle] < 0 && Array.IndexOf(State.By, Me) < 0);

    public override void Use(int handle)
    {
        if (IsHeldAt(handle) && State.By[handle] < 0) Ask(new TableAsk { Which = handle });
    }

    public override void LetGo(int handle) => Ask(new TableAsk { Which = handle, IsLeaving = true });

    protected override void Handle(float delta) { }

    // After Bags, that says every frame how heavy the legs are.
    void LateUpdate()
    {
        if (!IsOpen || Array.IndexOf(State.By, Me) < 0) return;
        Player me = Crew.Now.Mine;
        (me.Heavy, me.HasArmsFull) = (Mathf.Max(me.Heavy, Weighs), true);
    }

    // ---- What everybody sees

    // Before whoever has it, its back to him, and never through a wall.
    Pose Before(Vector3 feet, Quaternion turn)
    {
        Vector3 ahead = turn * Vector3.forward;
        float far = Ahead;
        int count = Physics.SphereCastNonAlloc(feet + Vector3.up * 0.9f, 0.16f, ahead, hits, Ahead, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int k = 0; k < count; k++) if (hits[k].distance > 0f && !(hits[k].collider is CharacterController) && Array.IndexOf(Solids, hits[k].collider) < 0) far = Mathf.Min(far, hits[k].distance);
        return new Pose(feet + ahead * Mathf.Max(Least, far), turn);
    }

    Pose Wanted(int i, int by, int place)
    {
        if (by >= 0) return Before(Crew.Now.Bodies[by].transform.position, Crew.Now.Bodies[by].transform.rotation);
        if (place >= 0) return new Pose(Places[place].position, Places[place].rotation);
        if (i >= State.At.Length) return new Pose(Starts[i].position, Starts[i].rotation);
        return new Pose(Room.transform.TransformPoint(State.At[i]), Room.transform.rotation * Quaternion.Euler(0f, State.Turn[i], 0f));
    }

    protected override void Show(float delta)
    {
        int right = 0;
        for (int i = 0; i < Count; i++)
        {
            bool isDealt = i < State.By.Length;
            int by = isDealt ? State.By[i] : -1, place = isDealt ? State.Place[i] : -1;
            Move(i, by, place, delta);
            if (place >= 0) right++;
            if (place == shownPlace[i]) continue;
            if (shownPlace[i] >= 0) Candles[shownPlace[i]].SetActive(false);
            if (isShown) Sound("Chair scrapes", Chairs[i].position, place < 0 ? 0.35f : 0.7f);
            shownPlace[i] = place;
            if (place >= 0) Candles[place].SetActive(true);
        }
        Lamp.intensity = Mathf.MoveTowards(Lamp.intensity, 1.1f * right * (0.9f + 0.2f * Mathf.PerlinNoise(Time.time * 2.2f, 4f)), 6f * delta);
        Sit(delta);
        if (IsOpen && House.Now.Here == Chore.Room) Dim.Show(0.08f * right, new Color(0.9f, 0.8f, 1f));
        isShown = KnowsAll;
    }

    void Move(int i, int by, int place, float delta)
    {
        Pose wanted = Wanted(i, by, place);
        if (by >= 0) wanted.position += Vector3.up * Lifted;
        float near = isShown && IsHeard ? ChoreKit.Near(by >= 0 ? 16f : 9f, delta) : 1f;
        Chairs[i].SetPositionAndRotation(Vector3.Lerp(Chairs[i].position, wanted.position, near), Quaternion.Slerp(Chairs[i].rotation, wanted.rotation, near));
        if (by >= 0) Hold(i, by);
        if (wereCarried[i] == by >= 0) return;
        wereCarried[i] = by >= 0;
        // What is carried stops nobody.
        foreach (Player body in Crew.Now.Bodies) Physics.IgnoreCollision(Solids[i], body.GetComponent<CharacterController>(), by >= 0);
        if (by < 0 && place < 0) Sound("Chair scrapes", Chairs[i].position, 0.7f);
    }

    void Hold(int i, int by)
    {
        for (int hand = 0; hand < 2; hand++)
        {
            float side = hand == 0 ? -1f : 1f;
            ChoreHands.Now.Put(by, hand, Chairs[i], new Vector3(side * 0.178f, 0.75f, -0.235f), ChoreHands.Flat(hand, new Vector3(-side * 0.5f, 0.2f, 1f), Vector3.left * side), true);
        }
    }

    // Once, when he turns his back to the table: under a dust sheet somebody sits there. When he has seen it and looks away again it is gone.
    void Sit(float delta)
    {
        if (!State.IsOn) hasSat = false;
        if (sits < 0)
        {
            int free = Array.FindIndex(shownPlace, p => p >= 0);
            bool isAway = free >= 0 && !hasSat && IsHeard && ChoreKit.IsUnseen(Table.position + Vector3.up);
            unseen = isAway ? unseen + delta : 0f;
            if (unseen < SitsAfter) return;
            (sits, hasSat, wasSeen) = (shownPlace[free], true, false);
            Guest.SetPositionAndRotation(Places[sits].TransformPoint(OnSeat), Places[sits].rotation);
            Guest.gameObject.SetActive(true);
            Sound("Breath beside", Guest.position + Vector3.up * 1.2f, 0.35f);
            return;
        }
        bool isSeen = !ChoreKit.IsUnseen(Guest.position + Vector3.up);
        wasSeen |= isSeen;
        if (Array.IndexOf(shownPlace, sits) >= 0 && (isSeen || !wasSeen)) return;
        Guest.gameObject.SetActive(false);
        sits = -1;
    }

    protected override void Finished() => Sound("Gavel", Table.position + Vector3.up * 0.8f, 1f, 0.8f);
}
