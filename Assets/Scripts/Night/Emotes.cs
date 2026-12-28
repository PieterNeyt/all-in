using System;
using UnityEngine;

[Serializable]
public class EmoteState
{
    // By body. Times only goes up: how often he began or stopped something. Which is an Emote.
    public int[] Times = new int[Crew.Most], Which = { -1, -1, -1, -1 };
}

[Serializable]
public struct EmoteAsk
{
    public int Which;
}

// The little acts of the wheel, on every body. The host only says who plays what: each computer moves the bodies itself. They change nothing in the game.
// After everything that places a body, and before the films and the hunter, which take the view.
[DefaultExecutionOrder(34)]
public class Emotes : Post<EmoteState, EmoteAsk>
{
    // Seconds, metres and metres per second.
    const float Again = 0.3f, Rises = 0.2f, Falls = 0.35f, Moving = 0.5f, Grace = 0.25f, Shoved = 0.6f;
    const float Together = 3f, Faster = 1.35f;
    const float ViewBack = 2.4f, ViewLeast = 0.9f, ViewKeeps = 0.6f, ViewHigh = 0.35f, ViewDown = 14f, ViewGoes = 0.4f, ViewWide = 0.2f;
    static readonly float[] Turns = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };

    // When, in seconds, what and how loud.
    static readonly (float At, string Name, float Loud)[][] Sounds =
    {
        new[] { (0.42f, "Clock gears", 0.35f), (1.42f, "Little bell", 0.5f) },
        new (float, string, float)[0],
        new[] { (0.35f, "Strains", 0.5f), (2.46f, "Hung lands", 0.8f), (4.4f, "Little bell", 0.4f) },
        new[] { (0.24f, "Wood knock", 0.5f), (1.95f, "Creak", 0.4f), (2.4f, "Creak", 0.45f), (2.85f, "Creak", 0.5f), (3.55f, "Wood knock", 0.4f), (3.85f, "Wood knock", 0.4f), (4.15f, "Wood knock", 0.5f), (5.5f, "Door handle", 0.4f) },
        new[] { (0.64f, "Broom swishes", 0.5f), (1.75f, "Clock gears", 0.4f), (2.6f, "Strains", 0.5f), (3.98f, "Hung lands", 0.8f), (4.45f, "Cloth slides", 0.5f), (4.85f, "Cloth slides", 0.5f) },
        new[] { (1.45f, "Strains", 0.45f), (2.68f, "Strains", 0.6f), (3.56f, "Trip pop", 0.7f), (4.35f, "Breath", 0.5f), (6.3f, "Wet slap", 0.3f) },
    };

    // What one body does on this computer.
    class Act
    {
        public Walker Walker;
        public Gait Gait;
        public Face Face;
        public EmoteFinger Finger, Thumb;
        public Emote What = Emote.None;
        // Seconds since it began, and from 0 to 1 how much of it is seen.
        public float At, Much;
        public bool IsOver, WasOther, HasStood;
        public int Heard, Sounded, Bounced;
        public Vector3 Place;
        public Quaternion Heading;
        public readonly Stance Stood = new Stance(), From = new Stance(), Shown = new Stance();
        public EmotePoses.Look Look;
    }

    public static Emotes Now { get; private set; }

    protected override string Line => "emotes";

    readonly Act[] acts = new Act[Crew.Most];
    readonly float[] last = new float[Crew.Most];
    readonly Stance gait = new Stance(), posed = new Stance();
    EmoteWheel wheel;
    float back;
    Vector3 middle;
    bool isBack;

    static Player Mine => Crew.Now.Mine;

    void Awake()
    {
        Now = this;
        Array.Fill(last, float.NegativeInfinity);
    }

    void Start()
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            Gait of = Crew.Now.Bodies[body].GetComponentInChildren<OwnBody>(true).Gait;
            acts[body] = new Act { Gait = of, Walker = of.Walker, Face = of.Face, Finger = new EmoteFinger(of.Walker, 0), Thumb = new EmoteFinger(of.Walker, 1) };
        }
        wheel = new EmoteWheel(transform);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // What he plays now, for the trials.
    public Emote Of(int body) => acts[body].IsOver ? Emote.None : acts[body].What;

    // ---- Who may ----

    static bool Can(int body) => Crew.Now.IsPlaying(body) && Night.Now.IsLoose(body) && !Night.Now.IsTurning && Night.Now.State.Phase != NightPhase.Stare
        && !Hunter.Now.IsHidden(body) && !Hunter.Now.Drags(body) && !Maid.Now.Has(body) && !Bride.Now.Has(body) && !LastBlow.Now.Has(body) && !LordHunt.Now.IsDown(body)
        && !Bags.Now.IsLaden(body) && Bags.Now.Held(body) != Good.Suitcase && !Trips.Now.IsTripping(body) && !Woods.Holds(body) && !Ducts.Now.Holds(body)
        && House.Now.Film < 0 && !GreatDoor.IsEnd && LastDay.Now.State.Stage is not (EndStage.Flight or EndStage.Turning or EndStage.Slaughter);

    // Only this computer knows the rest of its own player.
    bool CanMine => Crew.Now.IsIn && !Passage.IsShut && Mine.HasControl && Mine.Walks && Mine.Seated == 0f && Mine.Crawls == null && !Mine.EyeAt.HasValue && !Mine.IsTied && !Mine.Works
        && Time.frameCount - Mine.FeetBracedAt > 1 && !acts[Me].Walker.IsAtWork && Can(Me);

    static bool Lets => Keys.Down(Do.Use) || Keys.Down(Do.Tool) || Keys.Down(Do.Put) || Keys.Down(Do.Skill) || Keys.Down(Do.Jump) || Keys.Down(Do.Crouch);

    protected override void Judge(EmoteAsk ask, int body)
    {
        bool isStop = ask.Which == (int)Emote.None;
        if (ask.Which < -1 || ask.Which >= Sounds.Length || !isStop && (!Can(body) || Time.time - last[body] < Again)) return;
        if (!isStop) last[body] = Time.time;
        State.Times[body]++;
        State.Which[body] = ask.Which;
        Changed();
    }

    // Whoever comes in later does not see what is over.
    protected override void Heard(EmoteState before)
    {
        if (before == null) for (int body = 0; body < Crew.Most; body++) acts[body].Heard = State.Times[body];
    }

    // ---- The wheel ----

    protected override void Update()
    {
        base.Update();
        // An arm that goes back to throw is busy, and whoever is hit stops.
        bool can = CanMine && !Keys.Held(Do.Put) && !Mine.IsStumbling;
        if (wheel.IsOpen)
        {
            Mine.HandsTurnedAt = Time.frameCount;
            wheel.Turn(Keys.IsPad ? Keys.Stick : (Vector2?)null, Keys.MouseMoved);
            if (!can) wheel.Shut();
            else if (!Keys.Held(Do.Emote)) Play(wheel.Shut());
        }
        else if (can && Keys.Down(Do.Emote)) wheel.Open();
        Act mine = acts[Me];
        if (mine.What != Emote.None && !mine.IsOver && (!can || Lets)) Stop(mine);
        for (int body = 0; body < Crew.Most; body++)
        {
            if (acts[body].Heard == State.Times[body]) continue;
            acts[body].Heard = State.Times[body];
            if (State.Which[body] == (int)Emote.None) acts[body].IsOver = true;
            else if (Can(body) && House.Now.IsPlaced(Crew.Now.At(body).Room)) Begin(body, (Emote)State.Which[body]);
        }
    }

    public void Play(Emote what)
    {
        if (what == Emote.None) return;
        if (!EmotePoses.IsArms(what))
        {
            if (Mine.Speed.magnitude > Moving || Mine.InAir || Mine.Crouched > 0.1f)
            {
                Tell("Stand still for that", 2f);
                return;
            }
            if (!Room(Me, what, out _))
            {
                Tell("No room for that here", 2f);
                return;
            }
        }
        Ask(new EmoteAsk { Which = (int)what });
    }

    // At once here, and a moment later for the others.
    void Stop(Act mine)
    {
        mine.IsOver = true;
        Ask(new EmoteAsk { Which = (int)Emote.None });
    }

    // ---- An act ----

    void Begin(int body, Emote what)
    {
        Act act = acts[body];
        act.WasOther = act.Much > 0f;
        if (act.WasOther) act.From.Mix(act.Shown, act.Shown, 0f);
        (act.What, act.At, act.Much, act.IsOver, act.Sounded, act.Bounced) = (what, 0f, 0f, false, 0, 0);
        act.Place = Crew.Now.Bodies[body].transform.position;
        Room(body, what, out act.Heading);
        // Two who thank each other do it as one.
        if (what == Emote.Thanks && With(body) is Act other) (act.At, act.Bounced) = (other.At, other.Bounced);
        act.HasStood = false;
    }

    // The way with enough free floor, the way he stands first. Without one it is the longest.
    static bool Room(int body, Emote what, out Quaternion heading)
    {
        (float legs, int side) = EmotePoses.Needs(what);
        Walker walker = Bags.Now.WalkerOf(body);
        Vector3 from = Crew.Now.Bodies[body].transform.position + Vector3.up * 0.5f;
        float needs = legs * EmotePoses.LegOf(walker) + 0.25f, best = -1f;
        heading = Quaternion.identity;
        foreach (float turn in Turns)
        {
            Quaternion now = Quaternion.Euler(0f, walker.Body.eulerAngles.y + turn, 0f);
            Vector3 way = now * Vector3.forward * side;
            float free = Physics.SphereCast(from, 0.22f, way, out RaycastHit hit, needs, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : needs;
            // Not over the edge of the stairs.
            for (float far = 0.4f; far < free; far += 0.4f)
                if (!Physics.Raycast(from + way * far, Vector3.down, out RaycastHit floor, 0.65f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.distance < 0.35f) free = far - 0.4f;
            if (free <= best) continue;
            (best, heading) = (free, now);
            if (free >= needs) return true;
        }
        return false;
    }

    // Somebody near who thanks as well.
    Act With(int body)
    {
        for (int i = 0; i < Crew.Most; i++)
            if (i != body && acts[i].What == Emote.Thanks && !acts[i].IsOver && (Crew.Now.Bodies[i].transform.position - Crew.Now.Bodies[body].transform.position).magnitude < Together) return acts[i];
        return null;
    }

    void LateUpdate()
    {
        for (int body = 0; body < Crew.Most; body++) if (acts[body].What != Emote.None) Show(body, Time.deltaTime);
        ShowView(Time.deltaTime);
    }

    void Show(int body, float delta)
    {
        Act act = acts[body];
        Player who = Crew.Now.Bodies[body];
        Vector3 shoved = who.transform.position - act.Place;
        bool isArms = EmotePoses.IsArms(act.What);
        // Something bigger has the body now.
        if (!Can(body) || !who.gameObject.activeInHierarchy || !House.Now.IsPlaced(Crew.Now.At(body).Room) || !isArms && shoved.magnitude > Shoved)
        {
            End(act);
            return;
        }
        if (who.Works || who.InAir || !isArms && (who.Crouched > 0.3f || act.At > Grace && who.Speed.magnitude > Moving) || act.At >= EmotePoses.Lasts(act.What)) act.IsOver = true;
        act.Much = Mathf.MoveTowards(act.Much, act.IsOver ? 0f : 1f, delta / (act.IsOver ? Falls : Rises));
        if (act.IsOver && act.Much <= 0f)
        {
            End(act);
            return;
        }
        act.At += delta * (act.What == Emote.Thanks && With(body) != null ? Faster : 1f);
        Pose(act, who, isArms, Held(body));
        if (!act.IsOver) Sound(act);
    }

    // Goggles that he looks through are on his head.
    static Transform Held(int body) => Tools.Now.IsWearing(body) && Bags.Now.Held(body) == Good.Goggles ? null : Bags.Now.InHand(body);

    void Pose(Act act, Player who, bool isArms, Transform item)
    {
        Walker walker = act.Walker;
        gait.Read(walker);
        Transform hand = walker.Arms[1].End;
        Vector3 at = Vector3.zero;
        Quaternion turn = Quaternion.identity;
        if (item != null) (at, turn) = (Quaternion.Inverse(hand.rotation) * (item.position - hand.position), Quaternion.Inverse(hand.rotation) * item.rotation);
        if (!act.HasStood) Stand(act);
        if (isArms)
        {
            posed.Mix(gait, gait, 0f);
            act.Look = EmotePoses.Finger(posed, walker, act.At, who.Eye.position, who.Eye.rotation);
        }
        else act.Look = EmotePoses.Show(posed, walker, act.What, act.At, act.Place, act.Heading, act.Stood);
        if (act.Much >= 1f) act.WasOther = false;
        act.Shown.Mix(act.WasOther ? act.From : gait, posed, Mathf.SmoothStep(0f, 1f, act.Much));
        act.Shown.Put(walker);
        act.Shown.Ease(walker);
        bool isMost = act.Much > 0.5f;
        Stance.Shut(walker, 0, isMost && act.Look.IsLeftShut);
        Stance.Shut(walker, 1, item != null || !isMost ? act.Gait.IsShut : act.Look.IsRightShut);
        act.Finger.Show(isMost ? act.Look.Finger : 0f);
        act.Thumb.Show(isMost && item == null ? act.Look.Thumb : 0f);
        if (item != null) item.SetPositionAndRotation(hand.position + hand.rotation * at, hand.rotation * turn);
        if (isMost) act.Face.Show(act.Look.Open, act.Look.Round, act.Look.Brows, Vector2.zero, act.Look.Blink);
    }

    // His feet as they were, turned along when he plays it another way.
    void Stand(Act act)
    {
        act.HasStood = true;
        act.Stood.Mix(gait, gait, 0f);
        Quaternion turned = act.Heading * Quaternion.Inverse(Quaternion.Euler(0f, act.Walker.Body.eulerAngles.y, 0f));
        for (int i = 0; i < 2; i++) (act.Stood.Ankles[i], act.Stood.Knees[i], act.Stood.Feet[i]) = (act.Place + turned * (gait.Ankles[i] - act.Place), turned * gait.Knees[i], turned * gait.Feet[i]);
    }

    void Sound(Act act)
    {
        Vector3 at = act.Walker.Body.position;
        (float At, string Name, float Loud)[] all = Sounds[(int)act.What];
        for (; act.Sounded < all.Length && act.At >= all[act.Sounded].At; act.Sounded++) Mixer.Here.Play(all[act.Sounded].Name, at, all[act.Sounded].Loud);
        if (act.What != Emote.Thanks) return;
        // His knees squeak at every second time down.
        int bounces = Mathf.FloorToInt(EmotePoses.Bounces(act.At) + 1f - EmotePoses.LowAt);
        if (bounces <= act.Bounced) return;
        act.Bounced = bounces;
        if (bounces % 2 == 1) Mixer.Here.Play("Trip rubber", at, 0.25f);
    }

    static void End(Act act)
    {
        (act.What, act.Much, act.IsOver) = (Emote.None, 0f, true);
        act.Finger.Show(0f);
        act.Thumb.Show(0f);
        Stance.Shut(act.Walker, 0, false);
        Stance.Shut(act.Walker, 1, act.Gait.IsShut);
    }

    // ---- The view ----

    // Who plays with his whole body sees himself from behind, and can look around himself. It only hangs on the own eye while nobody else has the view.
    void ShowView(float delta)
    {
        Act mine = acts[Me];
        Transform view = Crew.Now.View.transform, eye = Mine.Eye;
        bool isOut = mine.What != Emote.None && !EmotePoses.IsArms(mine.What);
        if (!isOut && back <= 0f) return;
        if (!isOut && !CanMine || view.parent != eye)
        {
            back = 0f;
            isBack = false;
            if (view.parent == eye) view.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return;
        }
        Vector3 wanted = mine.Walker.Body.position + Vector3.up * ViewHigh;
        middle = back <= 0f ? wanted : Vector3.Lerp(middle, wanted, 1f - Mathf.Exp(-5f * delta));
        float down = Mathf.DeltaAngle(0f, eye.eulerAngles.x);
        Quaternion turn = Quaternion.Euler(Mathf.Clamp(down + ViewDown, -20f, 75f), eye.eulerAngles.y, 0f);
        Vector3 way = turn * Vector3.back;
        float far = Physics.SphereCast(middle, ViewWide, way, out RaycastHit hit, ViewBack, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : ViewBack;
        // Another room is only drawn as it is seen from this one.
        while (far > ViewKeeps && House.Now.RoomAt(middle + way * far) != House.Now.Here) far -= 0.3f;
        isBack = far > (isBack ? ViewKeeps : ViewLeast);
        back = Mathf.MoveTowards(back, isOut && !mine.IsOver && isBack ? 1f : 0f, delta / ViewGoes);
        float much = Mathf.SmoothStep(0f, 1f, back);
        view.SetPositionAndRotation(Vector3.Lerp(eye.position, middle + way * far, much), Quaternion.Slerp(eye.rotation, turn, much));
    }
}
