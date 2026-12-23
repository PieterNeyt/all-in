using System;
using System.Linq;
using UnityEngine;

public enum CarryWish : byte { Take, Give, Swap, Put, Throw, Lift, Down, Hold }

[Serializable]
public struct CarryAsk
{
    public CarryWish What;
    // With Hold it is a slot.
    public int Thing;
    public Vector3 Place, Speed;
    public float Turn;
}

// Three things for everybody, one of them in the hand, one more in the suitcase of the nerd, and the two on top of each other.
// 1 2 3 and the wheel choose, G puts down or throws, X is the suitcase.
// After Gait, so that the hands are where the things are.
[DefaultExecutionOrder(27)]
public class Carrying : Post<CarryState, CarryAsk>
{
    // Not made yet: things that land, and a hand that catches.
    const string TakeSound = "Key picked up", LandSound = "Plate", CatchSound = "Rug lifted", CaseSound = "Vent lid";
    const float Held = 0.25f, Longest = 1f, Arm = 2.2f, Near = 2.6f, Shoulder = 1.5f, CatchFrom = 0.6f, NotYet = 0.12f, Waits = 10f, TooFar = 3f, Travels = 0.4f;
    static float Weakest = 3f, Strongest = 8.5f;

    public Fixed Castle;
    public Shoulders Shoulders;
    public Transform Case; // the suitcase
    public Loose[] Things;

    // What is shown of one thing on this computer.
    class Shown
    {
        public CarryWhere Where;
        public int Throws, Leg;
        public float Flown, Turn;
    }

    CarryRules rules;
    Room[] rooms;
    Story story;
    Shown[] shown;
    int shownFalls;
    float pressed = -1f, asked, choseAt = float.NegativeInfinity;
    int chosen;
    bool hasExplained, wasAlone;

    protected override string Line => "carry";

    static readonly Do[] SlotKeys = { Do.Slot1, Do.Slot2, Do.Slot3 };

    int Mine(CarryWhere where) => State.In(Me, where);

    // ---- For the screen of whoever plays here

    // The slot in the hand. What was just chosen counts already, before the other computer has heard of it.
    public int InHand => Time.time - choseAt < Travels ? chosen : State.Held[Me];
    public bool HasCase => Me == CarryRules.CaseBody;
    // What it is called, or nothing.
    public string NameIn(int slot) => NameOf(State.In(Me, slot));
    public string NameInCase => NameOf(Mine(CarryWhere.Case));

    string NameOf(int thing) => thing < 0 ? "" : Things[thing].Name;

    // What the two have to know about going up, being up and getting off.
    public string Together
    {
        get
        {
            if (State.IsLifted)
            {
                bool isAbove = Me == Shoulders.Above;
                string who = Shoulders.Wobbling > 0.5f ? "Slower, or you both fall." : !isAbove || IsAlone ? "You steer." : "Your friend steers. You look and reach.";
                return $"{who}      {Shoulders.WayDown}  {(isAbove ? "get off" : "put down")}";
            }
            if (State.Asker == 0) return "";
            if (State.Asker == Me + 1) return "Asked. Your friend has to say yes.";
            return (Me == Shoulders.Below ? "Your friend wants to sit on your shoulders." : "Your friend offers you a seat on the shoulders.") + $"      Look at them and press  {Keys.Cap(Do.Use)}";
        }
    }

    OwnBody BodyOf(int i) => Stage.Chain.Bodies[i];

    bool IsReading(int body) => BodyOf(body).Gait.Arms == Gait.Posture.Hold;

    // Whether this hand has nothing to do. The suitcase hangs on the left.
    public bool IsFree(int body, int hand) => !IsReading(body) && (hand == 0 ? body != CarryRules.CaseBody : !State.Things.Exists(t => t.Where == CarryWhere.Hand && t.Body == body));

    void Awake()
    {
        rooms = Rooms.Of(Castle);
        story = FindAnyObjectByType<Story>();
        shown = Things.Select(_ => new Shown()).ToArray();
        foreach (Loose thing in Things)
        {
            thing.Carrying = this;
            int room = RoomAt(thing.transform.position, thing.transform.position);
            thing.transform.SetParent(rooms[room].transform, true);
            State.Things.Add(new CarryThing { Room = room, Place = thing.transform.localPosition, Turn = thing.transform.localEulerAngles.y });
        }
        rules = new CarryRules(State);
    }

    void Start()
    {
        Tune.Slider("Carry/Weakest throw (m/s)", () => Weakest, v => Weakest = v, 0f, 6f);
        Tune.Slider("Carry/Strongest throw (m/s)", () => Strongest, v => Strongest = v, 2f, 16f);
        Tune.Button("Carry/Up on the shoulders", () => { if (Decides && !State.IsLifted) Lift(true); }, this);
        Tune.Button("Carry/Fall over", () => { if (Decides && State.IsLifted) Fall(); }, this);
    }

    public string PromptFor(Loose thing)
    {
        if (State.Free(Me) >= 0) return "Take " + thing.Name;
        return HasCase && Mine(CarryWhere.Case) < 0 ? $"Put {thing.Name} in the suitcase" : $"You carry enough. {Keys.Cap(Do.Put)} puts something down.";
    }

    public string PromptFor(Player friend)
    {
        bool canLift = CanLift(), isInvited = canLift && State.Asker == 2 - Me;
        int thing = Mine(CarryWhere.Hand);
        if (thing >= 0 && !isInvited) return "Give " + Things[thing].Name;
        if (!canLift || State.Asker == Me + 1) return "";
        return Me == Shoulders.Below ? isInvited ? "Yes, climb up" : "Offer your shoulders" : isInvited ? "Yes, climb up there" : "Ask to climb up";
    }

    bool CanLift() => !State.IsLifted && Shoulders.HasRoom && (story == null || !story.State.IsHeld) && (Stage.Me.transform.position - Stage.Other.transform.position).magnitude < Shoulder;

    public void Take(Loose thing) => Ask(new CarryAsk { What = CarryWish.Take, Thing = Array.IndexOf(Things, thing) });

    public void Touch(Player friend)
    {
        if (CanLift() && State.Asker == 2 - Me) Ask(new CarryAsk { What = CarryWish.Lift });
        else if (Mine(CarryWhere.Hand) >= 0) Ask(new CarryAsk { What = CarryWish.Give });
        else if (CanLift()) Ask(new CarryAsk { What = CarryWish.Lift });
    }

    protected override void Judge(CarryAsk ask, int body)
    {
        Player who = Stage.Bodies[body];
        Vector3 at = who.transform.position;
        bool isRight = false;
        switch (ask.What)
        {
            case CarryWish.Take:
                isRight = ask.Thing >= 0 && ask.Thing < Things.Length && (Things[ask.Thing].transform.position - at).magnitude < 5f && rules.Take(body, ask.Thing);
                break;
            case CarryWish.Give:
                isRight = (Stage.Bodies[1 - body].transform.position - at).magnitude < Near && rules.Give(body);
                break;
            case CarryWish.Swap:
                isRight = rules.Swap(body);
                break;
            case CarryWish.Put:
                int room = RoomAt(ask.Place, at);
                isRight = (ask.Place - at).magnitude < 6f && rules.PutDown(body, room, rooms[room].transform.InverseTransformPoint(ask.Place), ask.Turn - rooms[room].transform.eulerAngles.y);
                break;
            case CarryWish.Throw:
                int thing = rules.In(body, CarryWhere.Hand);
                isRight = thing >= 0 && (ask.Place - at).magnitude < 4f && rules.Throw(body, CarryRules.Path(ask.Place, Vector3.ClampMagnitude(ask.Speed, 20f), Things[thing].Size, Hits));
                break;
            case CarryWish.Lift:
                if (!CanLift()) break;
                asked = 0f;
                // The computer never says no.
                if (rules.Agree(body) || IsAlone) Lift(true);
                else isRight = true;
                break;
            case CarryWish.Hold:
                isRight = rules.Hold(body, ask.Thing);
                break;
            case CarryWish.Down:
                if (State.IsLifted) Lift(false);
                break;
        }
        if (isRight) Changed();
    }

    void Lift(bool isUp)
    {
        (State.IsLifted, State.Asker) = (isUp, 0);
        if (isUp) Moments.Tell(Moment.Lifted, Stage.Bodies[Shoulders.Above].Who);
        Changed();
    }

    void Fall()
    {
        State.IsLifted = false;
        State.Falls++;
        for (int body = 0; body < 2; body++)
        {
            // What is in the hands goes everywhere.
            int thing = rules.In(body, CarryWhere.Hand);
            Player who = Stage.Bodies[body];
            if (thing >= 0) rules.Throw(body, CarryRules.Path(who.Eye.position, who.transform.forward * 2.5f + Vector3.up * 2f + who.transform.right * (body == 0 ? 1f : -1f), Things[thing].Size, Hits));
            Moments.Tell(Moment.Fallen, who.Who);
        }
        NpcCast.Hear("bang", Stage.Bodies[Shoulders.Below].transform.position, 0.8f);
        Changed();
    }

    // Not people: whoever has a free hand catches it, and otherwise it falls past them.
    static bool Hits(Vector3 from, Vector3 to, out Vector3 place, out Vector3 normal)
    {
        Vector3 way = to - from;
        (place, normal) = (to, Vector3.up);
        float nearest = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(from, way, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!(hit.collider is CharacterController) && hit.distance < nearest) (nearest, place, normal) = (hit.distance, hit.point, hit.normal);
        return nearest < float.MaxValue;
    }

    // Between two rooms it belongs to where its owner stands, and outside of everything to the hall.
    int RoomAt(Vector3 place, Vector3 owner)
    {
        foreach (Vector3 spot in new[] { place, owner })
        {
            int room = Rooms.At(rooms, spot);
            if (room >= 0) return room;
        }
        return Array.IndexOf(rooms, Castle.First);
    }

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide();
        Press();
    }

    void Decide()
    {
        if (IsAlone && !wasAlone) Leave(1 - Me);
        wasAlone = IsAlone;
        if (State.Asker != 0)
        {
            asked += Time.deltaTime;
            if (asked > Waits || (Stage.Me.transform.position - Stage.Other.transform.position).magnitude > TooFar)
            {
                State.Asker = 0;
                Changed();
            }
        }
        if (State.IsLifted && Shoulders.IsLifted)
        {
            if (Shoulders.IsApart || story != null && story.State.IsHeld) Lift(false);
            else if (Shoulders.Wobbling >= 1f) Fall();
        }
        for (int i = 0; i < Things.Length; i++)
        {
            CarryThing thing = State.Things[i];
            // Thrown in this same moment: it is not on its way yet.
            if (thing.Where != CarryWhere.Flies || shown[i].Throws != thing.Throws) continue;
            int catcher = 1 - thing.Body;
            Vector3 chest = Stage.Bodies[catcher].Eye.position + Vector3.down * 0.35f;
            if (shown[i].Flown > NotYet && !Shoulders.IsLying && (Things[i].transform.position - chest).magnitude < CatchFrom && rules.Catch(i, catcher)) Changed();
            else if (shown[i].Flown >= CarryRules.Lasts(thing.Legs))
            {
                Vector3 floor = thing.Legs[thing.Legs.Count - 1].From + Vector3.down * Things[i].Size;
                int room = RoomAt(floor, Stage.Bodies[thing.Body].transform.position);
                rules.Lay(i, room, rooms[room].transform.InverseTransformPoint(floor + Vector3.up * Things[i].Down), shown[i].Turn - rooms[room].transform.eulerAngles.y);
                Changed();
            }
        }
    }

    // Somebody left the game: what they had lies where they stood.
    void Leave(int body)
    {
        Player who = Stage.Bodies[body];
        int room = RoomAt(who.transform.position, who.transform.position), laid = 0;
        for (int i = 0; i < Things.Length; i++)
        {
            CarryThing thing = State.Things[i];
            if (thing.Body != body || thing.Where != CarryWhere.Hand && thing.Where != CarryWhere.Pocket && thing.Where != CarryWhere.Case) continue;
            Vector3 beside = who.transform.position + Quaternion.Euler(0f, laid++ * 90f, 0f) * who.transform.forward * 0.3f;
            rules.Lay(i, room, rooms[room].transform.InverseTransformPoint(beside + Vector3.up * Things[i].Down), 0f);
            Changed();
        }
    }

    void Press()
    {
        Player me = Stage.Me;
        int thing = Mine(CarryWhere.Hand);
        if (me.HasControl && !Shoulders.IsLying)
        {
            if (State.IsLifted && Shoulders.WantsDown()) Ask(new CarryAsk { What = CarryWish.Down });
            if (Keys.Down(Do.Case) && Me == CarryRules.CaseBody) Ask(new CarryAsk { What = CarryWish.Swap });
            Choose();
            if (thing >= 0 && Keys.Down(Do.Put)) pressed = 0f;
        }
        else pressed = -1f;
        if (thing < 0) pressed = -1f;
        if (pressed < 0f) return;
        pressed += Time.deltaTime;
        if (!Keys.Up(Do.Put)) return;
        float hard = Mathf.InverseLerp(Held, Longest, pressed);
        if (pressed < Held) Ask(new CarryAsk { What = CarryWish.Put, Place = Spot(thing), Turn = me.transform.eulerAngles.y });
        else Ask(new CarryAsk { What = CarryWish.Throw, Place = me.Eye.position + me.Eye.forward * 0.2f, Speed = me.Eye.forward * Mathf.Lerp(Weakest, Strongest, hard) + Vector3.up * 1.2f + me.Speed * 0.5f });
        pressed = -1f;
    }

    // With the book open the wheel and the page keys turn its pages. A gamepad has only those.
    void Choose()
    {
        int slot = -1, held = InHand;
        for (int i = 0; i < SlotKeys.Length; i++) if (Keys.Down(SlotKeys[i])) slot = i;
        int way = Keys.Wheel < 0f || Keys.Down(Do.NextPage) ? 1 : Keys.Wheel > 0f || Keys.Down(Do.LastPage) ? -1 : 0;
        if (slot < 0 && !IsReading(Me) && way != 0) slot = way > 0 ? (held + 1) % CarryRules.Slots : (Mathf.Max(held, 0) + CarryRules.Slots - 1) % CarryRules.Slots;
        if (slot < 0) return;
        (chosen, choseAt, pressed) = (slot == held ? CarryRules.Nothing : slot, Time.time, -1f);
        Ask(new CarryAsk { What = CarryWish.Hold, Thing = chosen });
    }

    // Where you look when that is flat and close, otherwise on the floor in front of it.
    Vector3 Spot(int thing)
    {
        Transform eye = Stage.Me.Eye;
        Vector3 up = Vector3.up * Things[thing].Down;
        bool isHit = Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, Arm, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController);
        if (isHit && hit.normal.y > 0.75f) return hit.point + up;
        Vector3 end = eye.position + eye.forward * (isHit ? Mathf.Clamp(hit.distance - Things[thing].Size - 0.08f, 0f, 0.9f) : 0.9f);
        return Hits(end, end + Vector3.down * 5f, out Vector3 floor, out _) ? floor + up : Stage.Me.transform.position + up;
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        if (State.IsLifted && !Shoulders.IsLifted) Shoulders.Up();
        else if (!State.IsLifted && Shoulders.IsLifted) Shoulders.Down(State.Falls != shownFalls);
        shownFalls = State.Falls;
        Shoulders.Pose();
        HangCase();
        for (int i = 0; i < Things.Length; i++) Show(i, delta);
    }

    void Show(int i, float delta)
    {
        CarryThing now = State.Things[i];
        Shown was = shown[i];
        Loose thing = Things[i];
        // On the other computer it can be caught before it was seen to fly.
        if (now.Throws != was.Throws) (was.Throws, was.Leg, was.Flown, was.Turn) = (now.Throws, 0, 0f, thing.transform.eulerAngles.y);
        if (now.Where != was.Where) Move(i, was.Where, now);
        was.Where = now.Where;
        if (now.Where == CarryWhere.Lies)
        {
            Transform room = rooms[now.Room].transform;
            if (thing.transform.parent != room) thing.transform.SetParent(room, true);
            thing.transform.SetLocalPositionAndRotation(now.Place, Quaternion.Euler(0f, now.Turn, 0f));
        }
        else if (now.Where == CarryWhere.Hand) Hold(now.Body, thing);
        else if (now.Where == CarryWhere.Flies) Fly(i, now, delta);
    }

    void Fly(int i, CarryThing now, float delta)
    {
        Shown was = shown[i];
        was.Flown += delta;
        (int leg, Vector3 place) = CarryRules.Where(now.Legs, was.Flown);
        if (leg != was.Leg)
        {
            was.Leg = leg;
            Mixer.Here.Play(LandSound, place, Mathf.Clamp(0.7f - leg * 0.15f, 0.05f, 1f));
            if (Decides && leg == 1) NpcCast.Hear("stone", place, 0.5f);
        }
        // Tumbles until the first bounce, then it slides.
        Quaternion turn = Quaternion.Euler(0f, was.Turn, 0f) * (leg == 0 ? Quaternion.Euler(was.Flown * 400f, was.Flown * 130f, 0f) : Quaternion.identity);
        Things[i].transform.SetPositionAndRotation(place - turn * Things[i].Middle, turn);
    }

    void Move(int i, CarryWhere from, CarryThing now)
    {
        Loose thing = Things[i];
        CarryWhere to = now.Where;
        bool isLying = to == CarryWhere.Lies, isAway = to == CarryWhere.Case || to == CarryWhere.Pocket;
        Vector3 at = to == CarryWhere.Case || from == CarryWhere.Case ? Case.position : from == CarryWhere.Pocket ? Stage.Bodies[now.Body].transform.position + Vector3.up : thing.transform.position;
        thing.Solid.enabled = isLying;
        thing.gameObject.SetActive(!isAway);
        if (!isLying) thing.transform.SetParent(null, true);
        // A room that is not seen does not show what lies in it.
        foreach (Renderer part in thing.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = isLying && !rooms[now.Room].IsShown;

        if (to == CarryWhere.Case || from == CarryWhere.Case) Mixer.Here.Play(CaseSound, at, 0.35f).pitch = 1.3f;
        else if (from == CarryWhere.Pocket || from == CarryWhere.Hand && to == CarryWhere.Pocket) Mixer.Here.Play(CatchSound, at, 0.15f).pitch = 1.8f;
        else if (to == CarryWhere.Hand || to == CarryWhere.Pocket) Mixer.Here.Play(from == CarryWhere.Flies ? CatchSound : TakeSound, at, 0.4f);
        else if (to == CarryWhere.Flies) Mixer.Here.Play(CatchSound, at, 0.3f).pitch = 1.6f;
        else if (from == CarryWhere.Hand) Mixer.Here.Play(LandSound, at, 0.25f);

        if (to != CarryWhere.Hand && !isAway || now.Body != Me) return;
        if (thing.Words != "") Tell(thing.Words, 5f);
        else if (!hasExplained) Tell($"{Keys.Cap(Do.Put)}  put down      Hold {Keys.Cap(Do.Put)}  throw      {Keys.Cap(Do.Slot1)} {Keys.Cap(Do.Slot2)} {Keys.Cap(Do.Slot3)}  choose{(HasCase ? $"      {Keys.Cap(Do.Case)}  suitcase" : "")}", 6f);
        hasExplained |= thing.Words == "";
        thing.Words = "";
    }

    // In front of the chest, a little to the right, where you see it yourself. With the book open it goes under the arm.
    void Hold(int body, Loose thing)
    {
        Player who = Stage.Bodies[body];
        Walker walker = BodyOf(body).Gait.Walker;
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f);
        Vector3 place = walker.Body.TransformPoint(who.Physique.Waist + 0.1f, 0.2f, 0.02f);
        if (!IsReading(body))
        {
            // Pulled back before a throw.
            float back = body == Me ? Mathf.InverseLerp(Held, Longest, pressed) * 0.18f : 0f;
            place = who.Eye.position + heading * Quaternion.Euler(-Mathf.Clamp(who.State.Up, -30f, 25f), 0f, 0f) * new Vector3(0.24f, -0.3f + back * 0.5f, 0.5f - back);
            walker.Hand(1, place + Vector3.down * Mathf.Min(0.05f, thing.Size) + heading * new Vector3(0.03f, 0f, -0.04f), 0.7f);
        }
        thing.transform.SetPositionAndRotation(place - heading * thing.Middle, heading);
    }

    // He never lets go of it, except to read.
    void HangCase()
    {
        OwnBody nerd = BodyOf(CarryRules.CaseBody);
        Walker walker = nerd.Gait.Walker;
        Vector3 place = IsReading(CarryRules.CaseBody) && !State.IsLifted
            ? nerd.Player.transform.position - walker.transform.right * 0.45f
            : walker.Arms[0].End.position + Vector3.down * (0.09f + 0.522f * Case.localScale.y);
        Case.SetPositionAndRotation(place, walker.transform.rotation * Quaternion.Euler(0f, 90f, 0f));
        // It would hang right in front of the eyes of whoever is below.
        bool isGone = State.IsLifted && Me == Shoulders.Below;
        if (Case.gameObject.activeSelf == isGone) Case.gameObject.SetActive(!isGone);
    }
}
