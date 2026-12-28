using System;
using UnityEngine;

[Serializable]
public class ShockState
{
    // Bodies, or -1.
    public int Sits = -1, Works = -1;
    // How far the needle is, from 0 to 1.
    public float Much;
    public bool IsCooling;
    // How often it threw somebody out, and how often nobody sat there.
    public int Thrown, Empty;
}

public enum ShockWhat { Sit, Leave, Grab, LetGo }

[Serializable]
public struct ShockAsk { public ShockWhat What; }

// The treatment chair of the torture room and the machine beside it: one of you sits down, another one turns. It does no harm. At the end of the dial the chair throws him out, and he can get up himself at any moment.
// After ChoreHands, that has the hands before.
[DefaultExecutionOrder(29)]
public class ShockChair : Post<ShockState, ShockAsk>, IHandled
{
    public const int Seat = 0, Crank = 1;
    // Seconds from nothing to all of it and back, and how long it cools down. The same key sits down and gets up, so not in one press.
    const float Rises = 4.5f, Falls = 1.4f, Cools = 4f, Least = 0.35f;
    // Metres to where it is touched, turns a second, how hard it throws, and degrees of the needle.
    const float Reach = TouchRules.Far + 1f, Turns = 1.1f, Throws = 5f, Needles = 60f;
    // Somebody up there liked it. In metres how far below the ceiling he hangs.
    const float ClapsAfter = 2.4f, ClapsEvery = 0.62f, Hangs = 3.5f;
    const int Claps = 4;

    public static ShockChair Now { get; private set; }

    public Room Room;
    public int Number;
    // StandAt is before the wheel, UpAt is where he gets up. Grip turns with the wheel, Handle is there too and does not turn.
    public Transform Chair, Towels, StandAt, UpAt, Wheel, Grip, Handle, Needle, Cage;
    public Sparks Sparks;

    ShockSitter sitter;
    int sits = -1, thrownBefore, ticked, claps, thrown = -1, empty = -1;
    float cools, turned, untilTooth, untilSpark, untilClap;
    bool hasLeft, hasScreamed, isWatched;

    protected override string Line => "shock chair";

    void Awake() => Now = this;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- Who may

    // As long as nothing worse happens here.
    bool IsCalm => Night.Now.State.Phase == NightPhase.Out && !Night.Now.IsTurning && !LastDay.Now.IsUnderway && !(Hunter.Now.IsAbout && Hunter.Now.Where.Room == Number);

    bool IsFree(int body) => Night.Now.IsLoose(body) && !Hunter.Now.Drags(body) && !LastBlow.Now.Has(body) && !Maid.Now.Has(body) && !Woods.Holds(body);

    bool MayStay(int body) => IsCalm && Crew.Now.IsPlaying(body) && IsFree(body) && !Hunter.Now.IsHidden(body) && !Trips.Now.IsTripping(body) && Crew.Now.At(body).Room == Number;

    bool IsNear(int body, Transform place)
    {
        Vector3 way = Crew.Now.At(body).At - Room.transform.InverseTransformPoint(place.position);
        return new Vector2(way.x, way.z).magnitude < Reach;
    }

    // ---- Where it is decided

    protected override void Judge(ShockAsk ask, int body)
    {
        bool mayStart = !State.IsCooling && MayStay(body) && State.Sits != body && State.Works != body;
        if (ask.What == ShockWhat.Sit && mayStart && State.Sits < 0 && !Bags.Now.IsLaden(body) && IsNear(body, Chair)) State.Sits = body;
        else if (ask.What == ShockWhat.Grab && mayStart && State.Works < 0 && IsNear(body, StandAt)) State.Works = body;
        else if (ask.What == ShockWhat.Leave && State.Sits == body) State.Sits = -1;
        else if (ask.What == ShockWhat.LetGo && State.Works == body) State.Works = -1;
        Changed();
    }

    void Decide(float delta)
    {
        (int sat, int worked, float was, bool wasCooling) = (State.Sits, State.Works, State.Much, State.IsCooling);
        if (State.Sits >= 0 && !MayStay(State.Sits)) State.Sits = -1;
        if (State.Works >= 0 && !(MayStay(State.Works) && IsNear(State.Works, StandAt))) State.Works = -1;
        cools -= delta;
        State.IsCooling = cools > 0f;
        State.Much = Mathf.MoveTowards(State.Much, State.Works >= 0 ? 1f : 0f, delta / (State.Works >= 0 ? Rises : Falls));
        if (State.Much >= 1f)
        {
            if (State.Sits >= 0) State.Thrown++;
            else State.Empty++;
            (State.Sits, State.Works, State.Much, State.IsCooling, cools) = (-1, -1, 0f, true, Cools);
        }
        if (State.Sits != sat || State.Works != worked || State.Much != was || State.IsCooling != wasCooling) Changed();
    }

    // ---- Whoever plays here

    public string PromptOf(int handle)
    {
        if (!IsCalm || State.Sits == Me) return "";
        if (State.IsCooling) return Prompts.No("It has to cool down");
        if (handle == Crank) return State.Works >= 0 && State.Works != Me ? Prompts.No("Somebody is turning it") : "Turn the wheel";
        return State.Sits >= 0 ? Prompts.No("Taken") : Bags.Now.IsLaden(Me) ? Prompts.No("Put that down first") : "Take a seat";
    }

    public bool IsHeldAt(int handle) => handle == Crank && !State.IsCooling && (State.Works < 0 || State.Works == Me);

    public void Use(int handle)
    {
        if (Prompts.IsRefusal(PromptOf(handle))) return;
        if (handle == Seat) hasLeft = false;
        Ask(new ShockAsk { What = handle == Seat ? ShockWhat.Sit : ShockWhat.Grab });
    }

    public void LetGo(int handle)
    {
        if (handle == Crank) Ask(new ShockAsk { What = ShockWhat.LetGo });
    }

    // At once on his own computer: he never waits for anybody to get up.
    void MayLeave()
    {
        Player mine = Crew.Now.Mine;
        if (sitter == null || !sitter.IsMine || sitter.Since < Least || !mine.HasControl) return;
        mine.Tell($"{Prompts.Key(Do.Use)} Get up");
        if (!Keys.Down(Do.Use) && !Keys.Down(Do.Jump)) return;
        hasLeft = true;
        Ask(new ShockAsk { What = ShockWhat.Leave });
    }

    // ---- On every computer

    protected override void Heard(ShockState before)
    {
        if (before == null) (thrown, empty) = (State.Thrown, State.Empty);
    }

    protected override void Update()
    {
        float delta = Time.deltaTime;
        if (Decides) Decide(delta);
        base.Update();
        if (State.Sits != Me) hasLeft = false;
        MayLeave();
        if (thrown < 0 || !House.Now.IsPlaced(Number))
        {
            (thrown, empty, claps) = (State.Thrown, State.Empty, 0);
            return;
        }
        Turn(delta);
        Buzz(delta);
        End();
        Clap(delta);
    }

    void Turn(float delta)
    {
        if (State.Works >= 0) turned += Turns * delta;
        Wheel.localRotation = Quaternion.Euler(0f, 0f, -360f * turned);
        Handle.position = Grip.position;
        float shiver = State.Much > 0.05f ? 3f * Mathf.Sin(Time.time * 40f) : 0f;
        Needle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(Needles, -Needles, State.Much) + shiver);
        int tick = Mathf.FloorToInt(turned * 4f);
        if (tick != ticked) Mixer.Here.Play("Crank ticks", Wheel.position, 0.5f).pitch = 0.8f + 0.5f * State.Much;
        ticked = tick;
        if (State.Works >= 0) ChoreHands.Now.Put(State.Works, 1, Handle, Vector3.zero, Quaternion.LookRotation(Vector3.back, Vector3.up), true);
    }

    void Buzz(float delta)
    {
        if (State.Much < 0.02f)
        {
            hasScreamed = false;
            return;
        }
        Mixer.Here.Keep("Weld hiss", Chair, 0.15f + 0.5f * State.Much, 0.7f + 0.7f * State.Much);
        if ((untilSpark -= delta) < 0f)
        {
            untilSpark = Mathf.Lerp(0.5f, 0.1f, State.Much);
            Sparks.Throw(2);
        }
        if (sitter == null) return;
        if (State.Much > 0.2f && (untilTooth -= delta) < 0f)
        {
            untilTooth = Mathf.Lerp(0.3f, 0.1f, State.Much);
            Mixer.Here.Play("Teeth click", sitter.Mouth, 0.3f + 0.4f * State.Much).pitch = sitter.Pitch * 1.2f;
        }
        if (State.Much < 0.55f || hasScreamed) return;
        hasScreamed = true;
        Mixer.Here.Play("Muffled scream", sitter.Mouth, 0.9f).pitch = sitter.Pitch;
    }

    void End()
    {
        if (State.Thrown == thrown && State.Empty == empty) return;
        bool wasEmpty = State.Empty != empty;
        (thrown, empty, claps, untilClap, isWatched) = (State.Thrown, State.Empty, Claps, ClapsAfter, true);
        Sparks.Burst();
        Mixer.Here.Play("Let loose", Chair.position, 1f);
        Mixer.Here.Play("Bomb crackle", Chair.position, 1f);
        if (!wasEmpty) return;
        Mixer.Here.Play("Muffled scream", Chair.position + Vector3.up, 0.8f).pitch = 0.75f;
        if (House.Now.Here == Number) Tell("Nobody sat in it", 3f);
    }

    // The one in the cage above the chair. He hangs the other way when you look up.
    void Clap(float delta)
    {
        if (claps == 0 && !isWatched) return;
        Vector3 him = Cage.position + Vector3.down * Hangs;
        if (isWatched && ChoreKit.IsUnseen(him))
        {
            isWatched = false;
            Vector3 way = Crew.Now.View.transform.position - him;
            Cage.rotation = Quaternion.Euler(0f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0f);
        }
        if (claps == 0 || (untilClap -= delta) > 0f) return;
        (claps, untilClap) = (claps - 1, ClapsEvery);
        Mixer.Here.Play("One clap", him, 0.6f).pitch = 0.85f;
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        int who = State.Sits >= 0 && !(State.Sits == Me && hasLeft) && MayStay(State.Sits) && House.Now.IsPlaced(Number) ? State.Sits : -1;
        if (sits != who)
        {
            if (sitter != null) GetOut();
            (sits, sitter) = (who, who < 0 ? null : new ShockSitter(who));
            if (sitter != null)
            {
                thrownBefore = State.Thrown;
                Mixer.Here.Play("Cloth slides", Chair.position, 0.8f);
                Mixer.Here.Play("Chore buckle clicks", Chair.position, 0.9f);
            }
            Towels.gameObject.SetActive(sitter == null);
        }
        sitter?.Ride(Chair, State.Much, delta);
    }

    void GetOut()
    {
        bool lands = Night.Now.State.Phase == NightPhase.Out && IsFree(sits) && House.Now.Here == Number;
        float turn = Crew.Now.Bodies[sits].transform.eulerAngles.y - Room.transform.eulerAngles.y;
        sitter.GetOut(lands ? new RoomSpot(Number, Room.transform.InverseTransformPoint(UpAt.position), turn) : (RoomSpot?)null);
        Mixer.Here.Play("Chore strap slaps", Chair.position, 0.8f);
        if (!sitter.IsMine || !lands || State.Thrown == thrownBefore) return;
        Crew.Now.Mine.Nudge(Chair.forward * Throws);
        Crew.Now.Mine.Stagger(1.2f);
    }
}
