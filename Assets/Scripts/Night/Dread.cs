using System;
using System.Collections;
using System.Linq;
using UnityEngine;

// What is not right in the castle, only for whoever plays here: nothing is sent, and it changes no door, no loot and nothing about the hunter.
// It gives DreadRules its senses and does what comes out. After NightClock, which gives the lamps back what this takes.
[DefaultExecutionOrder(47)]
public class Dread : MonoBehaviour
{
    const float LookEvery = 0.25f;
    // In metres: a friend this near is company.
    const float Company = 8f;
    // In seconds: how long somebody has to walk before a step can follow, to sit in hiding, and the time after a deed in which it is whispered about.
    const float Walks = 4f, Follows = 0.42f, Hides = 5f, DeedFrom = 6f, DeedTo = 30f;
    const float Walking = 1.2f, Standing = 0.3f;
    const int Gallery = 9;
    // How far a portrait leans, and beside the picture from here on.
    const float Leans = 9f, Beside = 62f;
    const float LampOut = 4f;
    // In seconds: whoever comes into a room sees the room first.
    const float Settles = 3f;

    public static Dread Now { get; private set; }

    struct Portrait
    {
        public Transform Frame;
        public Quaternion Rest;
        public Renderer Eyes;
        public bool Leans;
    }

    DreadRules rules;
    DreadShape shape;
    Portrait[] portraits;
    float going, untilLook, walked, hidden, deedAt = float.NegativeInfinity, doorAt = float.NegativeInfinity, dark, leaningFor, inRoom;
    Vector3 way;
    int loot, doorRoom, doorPort, room;
    bool isLeaning, isAnyLeaning, isTrying, isOut;
    Light lamp;

    // Another scare asks this first, and says so when it came.
    public bool MayStartle => isOut && inRoom >= Settles && rules.IsRested && !rules.IsHushed;
    // He is near: everything holds its breath.
    public bool IsHushed => rules.IsHushed;
    public void Startled() => rules.Startled();

    void Awake()
    {
        Now = this;
        rules = new DreadRules(Environment.TickCount);
        shape = new GameObject("Dread shapes").AddComponent<DreadShape>();
    }

    void Start()
    {
        shape.Make(Crew.Now.Bodies);
        Transform[] lids = House.Now.Rooms[Gallery].GetComponentsInChildren<Stash>(true).Select(s => s.Lid).ToArray();
        portraits = House.Now.Rooms[Gallery].GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Portrait gallery sitter") && !lids.Contains(t))
            .Select(t => new Portrait { Frame = t, Rest = t.localRotation, Eyes = t.Find("Eyes").GetComponent<Renderer>() }).ToArray();
        Night.Now.Turned += Turned;
        House.Now.DoorMoved += Moved;
        Tune.Text("Night/Dread/Now", () => $"{(rules.IsHushed ? "holds its breath" : "breathes")}, ready {(rules.Ready == null ? "nothing" : rules.Ready.ToString())}, {rules.Count} tonight", this);
        Tune.Button("Night/Dread/Step after yours", LateStep, this);
        Tune.Button("Night/Dread/Breath beside you", Breathe, this);
        Tune.Button("Night/Dread/Somebody at a door", () => isTrying = Stand(), this);
        Tune.Button("Night/Dread/Portraits lean", Lean, this);
        Tune.Button("Night/Dread/Whisper", Whisper, this);
        Tune.Button("Night/Dread/Knock from the stone", () => Knock(), this);
        Tune.Button("Night/Dread/Lamp behind you", () => PutOut(), this);
        Tune.Button("Night/Dread/The last door again", () => DoorAgain(), this);
    }

    void OnDestroy()
    {
        if (Night.Now != null) Night.Now.Turned -= Turned;
        if (House.Now != null) House.Now.DoorMoved -= Moved;
        if (Now == this) Now = null;
    }

    void Turned(NightPhase phase)
    {
        rules.Begin();
        (deedAt, doorAt) = (float.NegativeInfinity, float.NegativeInfinity);
        Stop();
    }

    void Moved(int room, int port, bool isOpen)
    {
        if (!isOpen || !House.Now.IsPlaced(room) || Vector3.Distance(House.Now.World(House.Now.PortOf(room, port)), Crew.Now.Mine.transform.position) > 2.5f) return;
        (doorRoom, doorPort, doorAt) = (room, port, Time.time);
    }

    // Everything at once back as it was.
    void Stop()
    {
        shape.Go();
        (isLeaning, isTrying) = (false, false);
        for (int i = 0; i < portraits.Length; i++) Pose(i, false);
    }

    void LateUpdate()
    {
        if (!Crew.Now.IsIn) return;
        float delta = Time.deltaTime;
        inRoom = House.Now.Here == room ? inRoom + delta : 0f;
        room = House.Now.Here;
        Watch(delta);
        untilLook -= delta;
        if (untilLook <= 0f)
        {
            Look(LookEvery - untilLook);
            untilLook = LookEvery;
        }
        if (dark > 0f)
        {
            dark -= delta;
            lamp.intensity = 0f;
        }
        if (shape.IsThere) StayShape(delta);
        if (isLeaning || isAnyLeaning) StayPortraits(delta);
    }

    // What this body does.
    void Watch(float delta)
    {
        Vector3 speed = Crew.Now.Mine.Speed;
        speed.y = 0f;
        bool hasStopped = false;
        going = speed.magnitude;
        if (going > Walking) (walked, way) = (walked + delta, speed / going);
        else if (going < Standing)
        {
            hasStopped = walked > Walks && rules.Ready == Fright.LateStep;
            walked = 0f;
        }
        hidden = Hunter.Now.IsHidden(Crew.Now.Me) ? hidden + delta : 0f;
        if (!hasStopped) return;
        StartCoroutine(Later(Follows, LateStep));
        rules.Happened(Fright.LateStep);
    }

    static IEnumerator Later(float seconds, Action what)
    {
        yield return new WaitForSeconds(seconds);
        what();
    }

    void Look(float delta)
    {
        int now = Loot();
        if (now > loot) deedAt = Time.time;
        loot = now;
        DreadSense sense = Sense();
        isOut = sense.IsOut;
        bool wasHushed = rules.IsHushed;
        rules.Step(delta, sense, !Settings.JumpScares.IsOn);
        if (rules.IsHushed) Mixer.Here.Hold(LookEvery * 2f);
        // Everything is back at once when he has found you.
        else if (wasHushed && sense.IsHunted) Mixer.Here.Wake();
        if ((!sense.IsOut || sense.IsHunted) && !isTrying)
        {
            shape.Go();
            isLeaning = false;
        }
        if (inRoom >= Settles && rules.Ready is Fright what && Comes(what)) rules.Happened(what);
    }

    DreadSense Sense()
    {
        Crew crew = Crew.Now;
        int me = crew.Me;
        HunterState him = Hunter.Now.State;
        bool isHidden = Hunter.Now.IsHidden(me);
        return new DreadSense
        {
            IsOut = Night.Now.State.Phase == NightPhase.Out && House.Now.Here != Night.Now.Bedroom && (crew.Mine.HasControl || isHidden) && Night.Now.IsLoose(me) && !Hunter.Now.HoldsMe && !GreatDoor.IsEnd && !Passage.IsShut,
            Far = him.Mood != HunterMood.Away && House.Now.Hear(him.At, out Vector3 from, out float length, out _) ? length + Vector3.Distance(from, crew.Mine.transform.position) : float.PositiveInfinity,
            IsHunted = him.Chased == me,
            IsBusy = him.Mood is HunterMood.Away or HunterMood.Hunts or HunterMood.Drags,
            IsHidden = isHidden,
            IsAlone = IsAlone(),
            HasDeed = HasDeed(),
            Late = LastDay.Now.IsUnderway ? 1f : Night.Now.Danger,
        };
    }

    static bool IsAlone()
    {
        Crew crew = Crew.Now;
        RoomSpot mine = crew.At(crew.Me);
        for (int i = 0; i < crew.Playing.Count; i++)
        {
            int body = crew.Playing[i];
            if (body == crew.Me || Night.Now.IsDead(body)) continue;
            RoomSpot at = crew.At(body);
            if (at.Room == mine.Room && Vector3.Distance(at.At, mine.At) < Company) return false;
        }
        return true;
    }

    // You took something, or you walk on while a friend is tied to a chair.
    bool HasDeed()
    {
        float ago = Time.time - deedAt;
        return ago > DeedFrom && ago < DeedTo || (Night.Now.State.Tied & ~(1 << Crew.Now.Me)) != 0;
    }

    static int Loot()
    {
        int count = 0;
        foreach (BagThing thing in Bags.Now.State.Things)
            if (thing.Body == Crew.Now.Me && Goods.IsLoot(thing.What)) count++;
        return count;
    }

    // Does it when its moment is there. The shape and the portraits only stand ready, and say it themselves once they are seen.
    bool Comes(Fright what)
    {
        bool isTalking = Mixer.IsTalking() || Voice.IsFriendTalking;
        switch (what)
        {
            case Fright.Breath:
                if (hidden < Hides || isTalking) return false;
                Breathe();
                return true;
            case Fright.Whisper:
                if (isTalking) return false;
                Whisper();
                return true;
            case Fright.Knock: return !isTalking && Knock();
            case Fright.Lamp: return going > Walking && PutOut();
            case Fright.DoorAgain: return !isTalking && DoorAgain();
            case Fright.Shape:
                if (Stand()) rules.Wait();
                return false;
            case Fright.Portraits:
                if (House.Now.Here == Gallery && !isLeaning) { Lean(); rules.Wait(); }
                return false;
            default: return false;
        }
    }

    // ---- Each by itself, also from the menu

    // One step more than you made.
    public void LateStep()
    {
        Vector3 feet = Crew.Now.Mine.transform.position, back = way == Vector3.zero ? -Crew.Now.Mine.transform.forward : -way;
        float far = Physics.Raycast(feet + Vector3.up, back, out RaycastHit hit, 2.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance - 0.3f : 2.5f;
        Mixer.Here.Step(feet + back * Mathf.Max(far, 0f), 0.6f);
    }

    public void Breathe() => AtEar("Breath beside", 0.4f);
    public void Whisper() => AtEar("Whispers behind", 0.3f);

    // At one ear; whoever turns round has it at the other.
    static void AtEar(string sound, float far)
    {
        Transform view = Crew.Now.View.transform;
        Mixer.Here.Play(sound, view.position + (view.right * (UnityEngine.Random.value < 0.5f ? -1f : 1f) - view.forward * 0.4f).normalized * far);
    }

    // At a door with nothing but stone behind it.
    public bool Knock()
    {
        int here = House.Now.Here;
        for (int port = 0; port < House.Ports(here); port++)
        {
            if (House.Now.Behind(here, port, out _) != NightRing.Stone) continue;
            Vector3 at = House.Now.World(House.Now.PortOf(here, port)) + Vector3.up * 1.3f;
            if (Vector3.Distance(at, Crew.Now.View.transform.position) is < 1.5f or > 6f) continue;
            StartCoroutine(Knocks(at));
            return true;
        }
        return false;
    }

    static IEnumerator Knocks(Vector3 at)
    {
        for (int i = 0; i < 3; i++)
        {
            Mixer.Here.Play("Wood knock", at, 0.7f).pitch = 0.8f;
            yield return new WaitForSeconds(0.62f + 0.12f * i);
        }
    }

    // The one you have just walked past. The hall has its own hand on its lamps, and the bedroom is safe.
    public bool PutOut()
    {
        int here = House.Now.Here;
        if (dark > 0f || here == NightRing.Hall || here == NightRing.Bedroom) return false;
        Transform view = Crew.Now.View.transform;
        foreach (Light one in House.Now.Rooms[here].Lamps)
        {
            Vector3 to = one.transform.position - view.position;
            if (one.intensity == 0f || to.magnitude > 7f || Vector3.Angle(view.forward, to) < 100f) continue;
            (lamp, dark) = (one, LampOut);
            return true;
        }
        return false;
    }

    // The door that you came through, while it is shut.
    public bool DoorAgain()
    {
        if (Time.time - doorAt is < 12f or > 60f || !House.Now.IsPlaced(doorRoom) || !House.Now.DoorOf(doorRoom, doorPort).IsShut) return false;
        Transform view = Crew.Now.View.transform;
        Vector3 at = House.Now.World(House.Now.PortOf(doorRoom, doorPort)) + Vector3.up * 1.1f;
        if (Vector3.Distance(at, view.position) is < 4f or > 16f || Vector3.Angle(view.forward, at - view.position) < Beside) return false;
        Mixer.Here.Play("Door handle", at);
        doorAt = float.NegativeInfinity;
        return true;
    }

    public bool Stand() => shape.Come();

    void StayShape(float delta)
    {
        bool isSeen = shape.Stay(delta, out Light covers);
        if (covers != null && dark <= 0f) (lamp, dark) = (covers, 1.6f);
        if (isSeen && !isTrying) rules.Happened(Fright.Shape);
        else if (shape.IsThere && rules.Ready == Fright.Shape) rules.Wait();
        if (!shape.IsThere) isTrying = false;
    }

    // Every head to one side, and no pupils. Each only while you do not look at it, and back in the same way.
    public void Lean() => (isLeaning, leaningFor) = (true, 0f);

    void StayPortraits(float delta)
    {
        Transform view = Crew.Now.View.transform;
        bool isIn = House.Now.Here == Gallery;
        if (!isIn) isLeaning = false;
        bool isSeen = false;
        isAnyLeaning = false;
        for (int i = 0; i < portraits.Length; i++)
        {
            Vector3 to = portraits[i].Frame.position - view.position;
            float off = Vector3.Angle(view.forward, to);
            if (portraits[i].Leans != isLeaning && (off > Beside || !isIn)) Pose(i, isLeaning);
            isAnyLeaning |= portraits[i].Leans;
            isSeen |= portraits[i].Leans && off < 25f && to.magnitude < 7f;
        }
        if (isLeaning && !isSeen && rules.Ready == Fright.Portraits) rules.Wait();
        if (isLeaning && isSeen)
        {
            if (leaningFor == 0f && rules.Ready == Fright.Portraits) rules.Happened(Fright.Portraits);
            leaningFor += delta;
            if (leaningFor > 5f) isLeaning = false;
        }
    }

    void Pose(int i, bool leans)
    {
        portraits[i].Leans = leans;
        portraits[i].Frame.localRotation = portraits[i].Rest * Quaternion.Euler(0f, 0f, leans ? Leans : 0f);
        portraits[i].Eyes.enabled = !leans;
    }
}
